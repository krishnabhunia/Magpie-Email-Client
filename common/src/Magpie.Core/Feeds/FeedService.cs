using System.Collections.Concurrent;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.Core.Feeds;

/// <summary>
/// Design RS1 (option A, queue 66): the feeds part of the engine, the same shape as the calendar and contacts
/// services. It checks each feed at its own pace while Magpie is open, keeps the items in the mail store, cleans up
/// old ones, and is the one place the apps change feeds and items through (so every list hears <see cref="Changed"/>).
///
/// The rules of checking: a little after start, then each feed at its pace (15 minutes … once a day) and never faster
/// than the pace the feed itself names; a check carries the site's marks of the last answer, so an unchanged feed
/// costs the site almost nothing; with no connection a round is skipped and leaves no mark; after
/// <see cref="FailuresBeforeMark"/> failed checks in a row a feed is checked once a day until it works again.
/// </summary>
public sealed class FeedService
{
    /// <summary>Failed checks in a row before a feed's line shows the amber mark.</summary>
    public const int FailuresBeforeMark = 5;
    /// <summary>The first round waits this long, so mail is checked first.</summary>
    public static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan FailingPace = TimeSpan.FromDays(1);
    /// <summary>A feed's own pace is followed up to once a day, the slowest pace Magpie offers.</summary>
    public const int SlowestPaceMinutes = 1440;
    /// <summary>How long Undo can bring a removed item back.</summary>
    public static readonly TimeSpan UndoWait = TimeSpan.FromMinutes(2);

    private readonly MailStore _store;
    private readonly FeedClient _client;
    private readonly Func<FeedSettings> _settings;
    private readonly Action _save;
    private readonly Func<bool> _online;
    private readonly Func<DateTimeOffset> _now;
    private readonly SemaphoreSlim _wake = new(0);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ConcurrentQueue<string> _asked = new();
    private const string Everything = "*";
    private Task? _loop;
    private volatile bool _stopped;

    /// <summary>Items, counts, a feed's state or the list of feeds changed.</summary>
    public event Action? Changed;
    /// <summary>A check brought new items into a feed with "Tell me about new items" (never the feed's first check).</summary>
    public event Action<Feed, int>? NewItems;

    public FeedClient Client => _client;
    public bool IsChecking { get; private set; }

    public FeedService(MailStore store, FeedClient client, Func<FeedSettings> settings, Action save,
        Func<bool>? online = null, Func<DateTimeOffset>? now = null)
    {
        _store = store;
        _client = client;
        _settings = settings;
        _save = save;
        _online = online ?? (() => System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable());
        _now = now ?? (() => DateTimeOffset.Now);
    }

    public FeedSettings Book => _settings();

    /// <summary>Held while the list of feeds is changed here and while one feed's answer is taken in, so an answer
    /// that was on its way when its feed was removed brings nothing back.</summary>
    private readonly object _bookLock = new();

    // ───────────────────────── the loop ─────────────────────────

    public void Start(CancellationToken ct)
    {
        if (_stopped) throw new InvalidOperationException("Restart Magpie before checking feeds again.");
        if (_loop != null) return;
        Tidy();
        _loop = Task.Run(async () =>
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
            await LoopAsync(linked.Token);
        });
    }

    public async Task StopForVersionChangeAsync(CancellationToken ct = default)
    {
        _stopped = true;
        _lifetime.Cancel();
        if (_loop != null)
            try { await _loop.WaitAsync(ct); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
        await _gate.WaitAsync(ct);
        _gate.Release();
    }

    /// <summary>"Check now" for one feed, "Check all now" / F5 with no id. The feed's own pace still holds.</summary>
    public void CheckNow(string? feedId = null)
    {
        _asked.Enqueue(feedId ?? Everything);
        _wake.Release();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        try { await _wake.WaitAsync(StartDelay, ct); }
        catch (OperationCanceledException) { return; }
        while (!ct.IsCancellationRequested)
        {
            try
            {
                while (_wake.CurrentCount > 0) await _wake.WaitAsync(0, ct);
                var asked = new HashSet<string>(StringComparer.Ordinal);
                while (_asked.TryDequeue(out var id)) asked.Add(id);
                await RunAsync(asked.Contains(Everything), asked, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { Log.Error("feeds check", ex); }
            try { await _wake.WaitAsync(Tick, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>How often a feed is checked: its own choice, never faster than the pace the feed names, and once a day
    /// while it keeps failing.</summary>
    public static TimeSpan Pace(Feed feed, FeedState state)
    {
        var minutes = Math.Max(feed.CheckMinutes, Math.Min(state.PaceMinutes, SlowestPaceMinutes));
        var pace = TimeSpan.FromMinutes(Math.Max(1, minutes));
        return IsFailing(state) && pace < FailingPace ? FailingPace : pace;
    }

    public static bool IsFailing(FeedState state) => state.Failures >= FailuresBeforeMark;

    /// <summary>Is it time for the feed's own check.</summary>
    public static bool IsDue(Feed feed, FeedState state, DateTimeOffset now)
    {
        if (state.NotBefore is { } wait && wait > now) return false;
        return state.LastCheck is not { } last || now - last >= Pace(feed, state) - TimeSpan.FromSeconds(5);
    }

    /// <summary>May a check the user asked for run now: not before the site's own wait is over, and not faster than
    /// the pace the feed names.</summary>
    public static bool MayCheckNow(FeedState state, DateTimeOffset now)
    {
        if (state.NotBefore is { } wait && wait > now) return false;
        var own = Math.Min(state.PaceMinutes, SlowestPaceMinutes);
        return own <= 0 || state.LastOk is not { } ok || now - ok >= TimeSpan.FromMinutes(own) - TimeSpan.FromSeconds(5);
    }

    /// <summary>One round: checks the feeds that are due, and those asked for. Returns how many new items came in.</summary>
    public async Task<int> RunAsync(bool everything = false, IReadOnlyCollection<string>? asked = null, CancellationToken ct = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        ct = linked.Token;
        ct.ThrowIfCancellationRequested();
        await _gate.WaitAsync(ct);
        var total = 0;
        var changed = false;
        try
        {
            List<Feed> feeds;
            lock (_bookLock) feeds = Book.List.Select(f => f.Clone()).ToList();
            var states = _store.FeedStates();
            var now = _now();
            var due = feeds.Where(f =>
            {
                var s = states.GetValueOrDefault(f.Id) ?? new FeedState { FeedId = f.Id };
                return everything || asked?.Contains(f.Id) == true ? MayCheckNow(s, now) : IsDue(f, s, now);
            }).ToList();
            if (due.Count == 0 || !_online()) return 0;

            IsChecking = true;
            Changed?.Invoke();
            var answers = new List<(Feed feed, FeedState state, FeedAnswer answer)>();
            foreach (var f in due)
            {
                ct.ThrowIfCancellationRequested();
                var s = states.GetValueOrDefault(f.Id) ?? new FeedState { FeedId = f.Id };
                answers.Add((f, s, await _client.GetAsync(f.Url, s.Etag, s.Modified, ct)));
            }
            // No site could be reached at all: that is this PC's connection, not the feeds. Skipped, no mark.
            var unreached = answers.Count(a => a.answer.Outcome == FeedFetch.NoConnection);
            if (unreached == answers.Count && (unreached >= 2 || !_online())) return 0;

            foreach (var (asked1, s, a) in answers)
            {
                now = _now();
                var first = s.LastOk == null;
                Feed? f;
                int added;
                lock (_bookLock)
                {
                    // Removed while its answer was on the way: nothing of it is taken in. Changed meanwhile: the
                    // feed as it is now decides how long items are kept and whether an alert is wanted.
                    f = FeedBook.Find(Book, asked1.Id);
                    if (f == null) continue;
                    added = Apply(f, s, a, now);
                    _store.SaveFeedState(s);
                    _store.CleanFeedItems(f.Id, f.KeepDays, now, UndoWait);
                }
                total += added;
                // No alert while the Feeds section is hidden: its click would have no feed list to open.
                if (added > 0 && f.Notify && !first && Book.ShowInSidebar) NewItems?.Invoke(f, added);
            }
            changed = true;
            return total;
        }
        finally
        {
            var was = IsChecking;
            IsChecking = false;
            _gate.Release();
            if (was || changed) Changed?.Invoke();
        }
    }

    /// <summary>Takes one answer into the store and into what Magpie remembers about the feed.</summary>
    private int Apply(Feed feed, FeedState state, FeedAnswer answer, DateTimeOffset now)
    {
        state.LastCheck = now;
        state.NotBefore = answer.Wait is { } wait ? now + wait : null;
        var problem = answer.Problem;
        if (answer.Outcome == FeedFetch.NotChanged) { Worked(state, now); return 0; }
        if (answer.Outcome == FeedFetch.Fresh)
        {
            try
            {
                var parsed = FeedParser.Parse(answer.Text, answer.Address.Length > 0 ? answer.Address : feed.Url);
                var added = _store.AddFeedItems(feed.Id, parsed.Items, now, feed.KeepDays, parsed.Listed);
                state.Etag = answer.Etag;
                state.Modified = answer.Modified;
                state.PaceMinutes = Math.Max(0, parsed.PaceMinutes);
                Worked(state, now);
                return added;
            }
            catch (FeedFormatException ex) { problem = ex.Message; }
        }
        state.Failures++;
        state.Error = problem.Length > 0 ? problem : FeedText.NoAnswer;
        if (state.Failures == FailuresBeforeMark) Log.Warn($"feeds: {FeedBook.Host(feed.Url)} failed {state.Failures} times in a row: {state.Error}");
        return 0;

        static void Worked(FeedState s, DateTimeOffset when) { s.LastOk = when; s.Failures = 0; s.Error = ""; }
    }

    // ───────────────────────── the list of feeds ─────────────────────────

    /// <summary>Adds a feed and checks it at once. Null with the reason when it cannot be added.</summary>
    public Feed? Add(Feed feed, out string problem)
    {
        Feed? added;
        lock (_bookLock) added = FeedBook.Add(Book, feed, out problem);
        if (added == null) return null;
        _save();
        Changed?.Invoke();
        CheckNow(added.Id);
        return added;
    }

    /// <summary>Feeds brought in from a list file: those not here yet are added and checked.</summary>
    public (List<Feed> Added, int Already) BringIn(IEnumerable<Feed> fromFile)
    {
        (List<Feed> Added, int Already) result;
        lock (_bookLock) result = FeedBook.BringIn(Book, fromFile);
        if (result.Added.Count > 0)
        {
            _save();
            Changed?.Invoke();
            foreach (var f in result.Added) CheckNow(f.Id);
        }
        return result;
    }

    /// <summary>After the list of feeds or its folders was changed (a rename, a move, a new order, a feed edited):
    /// saves it and drops what Magpie kept of feeds that are gone.</summary>
    /// <summary>
    /// Takes out what Magpie kept of feeds that are no longer in the list (their items, pinned ones too, and their
    /// marks). Done at every start: after an older copy of the settings was restored, such items could be counted
    /// under Pinned but never be seen. Returns nothing; a list that did not change loses nothing.
    /// </summary>
    public void Tidy()
    {
        lock (_bookLock) _store.DeleteFeedsExcept(Book.List.Select(f => f.Id).ToHashSet(StringComparer.Ordinal));
    }

    public void Saved()
    {
        Book.Normalise();
        _save();
        _store.DeleteFeedsExcept(Book.List.Select(f => f.Id).ToHashSet(StringComparer.Ordinal));
        Changed?.Invoke();
    }

    /// <summary>Removes a feed with every item Magpie kept of it, pinned ones too.</summary>
    public bool Remove(string feedId)
    {
        lock (_bookLock)
        {
            if (!FeedBook.Remove(Book, feedId)) return false;
            _store.DeleteFeed(feedId);
        }
        _save();
        Changed?.Invoke();
        return true;
    }

    // ───────────────────────── items ─────────────────────────

    public List<FeedItem> Items(FeedQuery query) => _store.ListFeedItems(query);
    public FeedItem? Item(long id) => _store.GetFeedItem(id);
    public Dictionary<string, int> UnreadCounts() => _store.FeedUnreadCounts();
    public (int Total, int Unread) PinnedCounts() => _store.PinnedFeedItemCounts();
    public Dictionary<string, FeedState> States() => _store.FeedStates();
    public FeedState State(string feedId) => _store.GetFeedState(feedId);

    public void MarkRead(IEnumerable<long> ids, bool read) { _store.SetFeedItemsRead(ids, read); Changed?.Invoke(); }
    public void Pin(IEnumerable<long> ids, bool pinned) { _store.SetFeedItemsPinned(ids, pinned); Changed?.Invoke(); }

    /// <summary>"Mark all as read" for these feeds (null = every feed); with a moment, only the items before it.</summary>
    public int MarkAllRead(IReadOnlyCollection<string>? feedIds, DateTimeOffset? olderThan = null)
    {
        var n = _store.MarkFeedsRead(feedIds, olderThan);
        if (n > 0) Changed?.Invoke();
        return n;
    }

    /// <summary>Removes items; <see cref="Restore"/> brings them back for <see cref="UndoWait"/>. A removed item never
    /// returns from its feed.</summary>
    public void RemoveItems(IReadOnlyCollection<long> ids)
    {
        _store.RemoveFeedItems(ids, _now());
        Changed?.Invoke();
    }

    public int Restore(IReadOnlyCollection<long> ids)
    {
        var n = _store.RestoreFeedItems(ids);
        if (n > 0) Changed?.Invoke();
        return n;
    }
}
