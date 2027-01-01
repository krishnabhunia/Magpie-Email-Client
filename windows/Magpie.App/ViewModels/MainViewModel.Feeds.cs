using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Feeds;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Design RS1: the list of feed items that takes Esc or Down from the search box; None = the list of emails does.</summary>
public enum FeedSearchKeyList { None, FeedView, PinnedGroup }

/// <summary>Design RS1: one feed item in the list of a feed (or in the Pinned list).</summary>
public sealed partial class FeedRow : ObservableObject
{
    public FeedItem Item { get; }
    public Feed Feed { get; }

    public FeedRow(FeedItem item, Feed feed, DateTimeOffset now)
    {
        Item = item;
        Feed = feed;
        _isUnread = !item.IsRead;
        _isPinned = item.IsPinned;
        Title = item.Title.Length > 0 ? item.Title : FeedText.NoTitle;
        TimeText = HtmlRenderer.FriendlyDate(item.When, now);
        Source = FeedText.Source(feed.Name, item.Section);
        Letter = FeedBook.Letter(feed.Name);
        LetterBrush = Icons.Brush(FeedBook.Colour(feed));
    }

    public long Id => Item.Id;
    public string Title { get; }
    public string TimeText { get; }
    /// <summary>"Morning Brief · World": the feed, then the section or writer the feed names.</summary>
    public string Source { get; }
    public string Preview => Item.Preview;
    public bool HasPreview => Item.Preview.Length > 0;
    public string Letter { get; }
    public System.Windows.Media.Brush LetterBrush { get; }
    public bool HasLink => FeedBook.IsWebAddress(Item.Link);

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TitleWeight))] private bool _isUnread;
    [ObservableProperty] private bool _isPinned;
    /// <summary>Ticked for the bar of ticked items.</summary>
    [ObservableProperty] private bool _isTicked;
    public System.Windows.FontWeight TitleWeight => IsUnread ? System.Windows.FontWeights.Bold : System.Windows.FontWeights.Normal;
}

/// <summary>Design RS1: the reading pane of a feed item — its head, the pictures strip and the page.</summary>
public sealed partial class FeedReaderViewModel : ObservableObject
{
    private readonly Magpie.Core.MailEngine _e = AppServices.Engine;
    private bool _picturesOnce;

    /// <summary>The page to show ("" = nothing is open).</summary>
    public event Action<string>? PageReady;
    /// <summary>The last page made, for a view that attaches later.</summary>
    public string Page { get; private set; } = "";

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasItem), nameof(NoItem))] private FeedRow? _row;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _sourceLine = "";
    [ObservableProperty] private bool _picturesHidden;
    [ObservableProperty] private string _pinText = FeedText.Pin;
    [ObservableProperty] private bool _canOpen;
    public bool HasItem => Row != null;
    public bool NoItem => Row == null;
    /// <summary><see cref="FeedPage.Stamp"/> of the item the page was built from.</summary>
    private string _shown = "";
    private bool _shownPictures;

    /// <summary>Do this item's pictures show now: allowed this once, or by the feed, Settings or the rule for emails.</summary>
    private bool PicturesNow(FeedRow row) =>
        _picturesOnce || FeedPage.ShowsPictures(FeedBook.Find(_e.Config.Feeds, row.Feed.Id) ?? row.Feed, _e.Config.Feeds, _e.Config.RemoteImages);

    public void Show(FeedRow? row)
    {
        if (row == null) { Clear(); return; }
        var same = Row?.Id == row.Id;
        Row = row;
        Title = row.Title;
        SourceLine = row.Source + " · " + HtmlRenderer.FriendlyDate(row.Item.When, DateTimeOffset.Now);
        PinText = row.IsPinned ? FeedText.Unpin : FeedText.Pin;
        CanOpen = row.HasLink;
        if (same && Page.Length > 0)
        {
            // The list was read again: the open page stays as it is, unless the site changed the article meanwhile
            // or the choice for pictures (the feed's, or the one in Settings) is another one now.
            if (_e.Feeds.Item(row.Id) is { } now && FeedPage.Stamp(now) != _shown || PicturesNow(row) != _shownPictures) Render();
            return;
        }
        _picturesOnce = false;
        Render();
    }

    public void Clear()
    {
        if (Row == null && Page.Length == 0) return;
        Row = null;
        Title = "";
        SourceLine = "";
        PicturesHidden = false;
        CanOpen = false;
        Page = "";
        PageReady?.Invoke("");
    }

    /// <summary>The same item again in the colours of the theme, or after its pictures were allowed.</summary>
    public void Redraw()
    {
        if (Row != null) Render();
    }

    private void Render()
    {
        if (Row is not { } row) return;
        var item = _e.Feeds.Item(row.Id) ?? row.Item;
        _shown = FeedPage.Stamp(item);
        var pictures = PicturesNow(row);
        _shownPictures = pictures;
        var page = FeedPage.Build(item, pictures, Icons.Dark);
        PicturesHidden = !pictures && page.HiddenPictures > 0;
        Page = page.Html;
        PageReady?.Invoke(Page);
    }

    /// <summary>"Show pictures": for this item, this once.</summary>
    [RelayCommand]
    private void ShowPictures()
    {
        _picturesOnce = true;
        Render();
    }

    /// <summary>"Always show for this feed": the feed's own choice, kept.</summary>
    [RelayCommand]
    private void AlwaysShowForFeed()
    {
        if (Row is not { } row || FeedBook.Find(_e.Config.Feeds, row.Feed.Id) is not { } feed) return;
        feed.Pictures = FeedPictures.Always;
        _e.Feeds.Saved();
        Render();
    }
}

/// <summary>
/// Design RS1 (option A, queue 66): feeds in the main window. The FEEDS section of the sidebar, the list of a feed
/// (or of a folder of feeds) in the list column, and the feed reader in the reading pane. Feed items have a list and
/// a reader of their own, so nothing made for emails (reply, archive, move, tags…) ever sees one.
/// </summary>
public partial class MainViewModel
{
    /// <summary>The lines of the FEEDS section: folders, the feeds in them, then the feeds in no folder.</summary>
    public ObservableCollection<NavItem> FeedNav { get; } = new();
    /// <summary>The items of the open feed or folder of feeds.</summary>
    public ObservableCollection<FeedRow> FeedRows { get; } = new();
    /// <summary>Pinned feed items, shown at the top of the Pinned list beside the pinned emails.</summary>
    public ObservableCollection<FeedRow> PinnedFeedRows { get; } = new();
    public FeedReaderViewModel FeedReader { get; } = new();

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowFeedLines))] private bool _feedsOpen = true;
    [ObservableProperty] private FeedRow? _feedSelected;
    /// <summary>"9 unread" above the list of a feed.</summary>
    [ObservableProperty] private string _feedHeadText = "";
    [ObservableProperty] private string _feedEmptyText = "";
    /// <summary>The open feed view holds older items than the list shows ("Show older items").</summary>
    [ObservableProperty] private bool _feedHasMore;
    /// <summary>The same for the group of pinned feed items.</summary>
    [ObservableProperty] private bool _pinnedFeedHasMore;
    private int _feedLimit = FeedText.PageSize;
    private int _pinnedFeedLimit = FeedText.PinnedPageSize;
    /// <summary>Every feed's unread items together, on the FEEDS heading.</summary>
    [ObservableProperty] private string _feedsUnreadText = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasFeedTicks))] private int _feedTickedCount;
    [ObservableProperty] private string _feedTickedText = "";
    private bool _feedReloading;
    private string _feedNavShape = "";
    private int _feedPinned = -1;

    public bool ShowFeeds => _e.Config.Feeds.ShowInSidebar;
    /// <summary>The lines under the heading. Folded to icons the sidebar has no heading to open them with, so they always show there.</summary>
    public bool ShowFeedLines => ShowFeeds && (FeedsOpen || SidebarRail);
    public bool IsFeedView => Current?.IsFeedLine == true;
    public bool IsPinnedView => Current?.Kind == NavKind.Pinned;
    /// <summary>The list of emails (hidden in Scheduled and in a feed view, which have lists of their own).</summary>
    public bool ShowThreadList => !IsScheduledView && !IsFeedView;
    public bool ShowPinnedFeedRows => IsPinnedView && PinnedFeedRows.Count > 0;
    /// <summary>The feed reader takes the reading pane in a feed view, and while a pinned feed item is open.</summary>
    public bool ShowFeedReader => IsMailView && (IsFeedView || FeedSelected != null);
    public bool ShowMailReader => IsMailView && !ShowFeedReader;
    public bool HasFeedTicks => FeedTickedCount > 0;
    public string SearchHint => IsFeedView ? FeedText.SearchHint : "Search  (from:  subject:  has:attachment  is:unread)";
    public string FeedShareTip => HasAccounts ? FeedText.ShareTip : FeedText.ShareNeedsAccount;

    private void InitFeeds()
    {
        _e.Feeds.Changed += () => Ui.Post(OnFeedsChanged);
        FeedReader.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(FeedReaderViewModel.Row)) OnFeedReaderShownChanged(); };
    }

    /// <summary>The engine says feeds, items or their numbers changed.</summary>
    private void OnFeedsChanged()
    {
        if (FeedShape() != _feedNavShape) { BuildNav(); return; }   // a feed or folder was added, renamed, moved or removed
        RefreshFeedCounts();
        // The number on the Pinned line counts pinned feed items too: count again when one was pinned or unpinned.
        var pinned = _e.Feeds.PinnedCounts().Total;
        if (pinned != _feedPinned) { _feedPinned = pinned; _navRefresh.Run(RefreshCounts); }
        if (IsFeedView || IsPinnedView) _reload.Run(ReloadList);
    }

    private string FeedShape()
    {
        var book = _e.Config.Feeds;
        return book.ShowInSidebar + "|" + string.Join("|", book.Folders) + "|" + string.Join("|", _e.Config.Sidebar.ClosedFeedFolders)
            + "|" + string.Join("|", book.List.Select(f => f.Id + ":" + f.Name + ":" + f.Folder));
    }

    /// <summary>Builds the lines of the FEEDS section (called by <see cref="BuildNav"/>).</summary>
    private void BuildFeedNav()
    {
        var book = _e.Config.Feeds;
        var closed = _e.Config.Sidebar.ClosedFeedFolders;
        FeedNav.Clear();
        if (book.ShowInSidebar)
            foreach (var line in FeedBook.Lines(book))
            {
                if (line.IsFolder)
                    FeedNav.Add(new NavItem
                    {
                        Kind = NavKind.FeedFolder, Label = line.Folder, Path = line.Folder, IconKey = "folder", HasChildren = true,
                        IsExpanded = !closed.Contains(line.Folder, StringComparer.OrdinalIgnoreCase),
                    });
                else if (line.Feed is { } feed)
                    FeedNav.Add(new NavItem
                    {
                        Kind = NavKind.Feed, Label = feed.Name, Path = feed.Id, Depth = line.Depth, IconKey = "feed",
                        TagColor = FeedBook.Colour(feed), FeedLetter = FeedBook.Letter(feed.Name),
                    });
            }
        ApplyFeedVisibility();
        _feedNavShape = FeedShape();
        OnPropertyChanged(nameof(ShowFeeds));
        OnPropertyChanged(nameof(ShowFeedLines));
    }

    /// <summary>The numbers and the amber marks of the FEEDS section.</summary>
    public void RefreshFeedCounts()
    {
        if (FeedNav.Count == 0) { FeedsUnreadText = ""; return; }
        var book = _e.Config.Feeds;
        var unread = _e.Feeds.UnreadCounts();
        var states = _e.Feeds.States();
        var mode = _e.Config.Appearance.Counts == CountsMode.Off ? CountsMode.Off : CountsMode.UnreadOnly;
        var now = DateTimeOffset.Now;
        foreach (var line in FeedNav)
        {
            if (line.IsFeed)
            {
                var n = unread.GetValueOrDefault(line.Path);
                line.SetCounts(n, n, CountKind.UnreadAndTotal, mode);
                var feed = FeedBook.Find(book, line.Path);
                var state = states.GetValueOrDefault(line.Path) ?? new FeedState { FeedId = line.Path };
                line.FeedFailing = FeedService.IsFailing(state);
                line.FeedTip = line.FeedFailing
                    ? FeedText.FailingTip(state.Error, state.Failures)
                    : (feed?.Url ?? "") + "\n" + FeedText.Checked(state.LastCheck, now);
            }
            else
            {
                var n = FeedBook.In(book, line.Path).Sum(f => unread.GetValueOrDefault(f.Id));
                line.SetCounts(n, n, CountKind.UnreadAndTotal, mode);
            }
        }
        var total = book.List.Sum(f => unread.GetValueOrDefault(f.Id));
        FeedsUnreadText = total > 0 && mode != CountsMode.Off ? FolderCounts.Format(total) : "";
    }

    /// <summary>Opens or closes a folder of feeds in the sidebar (the arrow on its line).</summary>
    public void ToggleFeedFolder(NavItem folder)
    {
        if (!folder.IsFeedFolder) return;
        var closed = _e.Config.Sidebar.ClosedFeedFolders;
        closed.RemoveAll(n => n.Equals(folder.Path, StringComparison.OrdinalIgnoreCase));
        if (folder.IsExpanded) closed.Add(folder.Path);
        folder.IsExpanded = !folder.IsExpanded;
        _e.Settings.Save(notify: false);
        ApplyFeedVisibility();
        _feedNavShape = FeedShape();
    }

    /// <summary>A feed in a closed folder is hidden, except in the sidebar folded to icons: there every feed shows its
    /// letter, as the labels of a closed group do.</summary>
    private void ApplyFeedVisibility()
    {
        var book = _e.Config.Feeds;
        var closed = _e.Config.Sidebar.ClosedFeedFolders;
        foreach (var line in FeedNav.Where(l => l.IsFeed))
        {
            var folder = FeedBook.Find(book, line.Path)?.Folder ?? "";
            line.IsVisible = folder.Length == 0 || SidebarRail || !closed.Contains(folder, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>The sidebar was folded to icons or opened again (called by <c>OnSidebarRailChanged</c>).</summary>
    private void OnFeedRailChanged()
    {
        ApplyFeedVisibility();
        OnPropertyChanged(nameof(ShowFeedLines));
    }

    /// <summary>The view changed (called by <c>OnCurrentChanged</c>).</summary>
    /// <summary>"Show older items" under a list of feed items: the next page of that list.</summary>
    public void ShowOlderFeedItems(bool pinned)
    {
        if (pinned) _pinnedFeedLimit += FeedText.PinnedPageSize; else _feedLimit += FeedText.PageSize;
        ReloadList();
    }

    private void OnFeedViewChanged()
    {
        // A feed view hides the email reader. An email it still held (an Unread list lets go of an opened email but
        // keeps it open) is closed, so no command can act on an email that is not on the screen.
        if (IsFeedView && Reader.HasThread) Reader.Clear();
        _feedLimit = FeedText.PageSize;   // another view starts with its newest items again
        _pinnedFeedLimit = FeedText.PinnedPageSize;
        FeedSelected = null;
        ClearFeedTicks();
        OnPropertyChanged(nameof(IsFeedView));
        OnPropertyChanged(nameof(IsPinnedView));
        OnPropertyChanged(nameof(ShowThreadList));
        OnPropertyChanged(nameof(ShowPinnedFeedRows));
        OnPropertyChanged(nameof(SearchHint));
        OnFeedReaderShownChanged();
    }

    private void OnFeedReaderShownChanged()
    {
        OnPropertyChanged(nameof(ShowFeedReader));
        OnPropertyChanged(nameof(ShowMailReader));
    }

    /// <summary>The feeds whose items the open view lists (one feed, or the feeds of a folder).</summary>
    private List<Feed> FeedsOf(NavItem? nav)
    {
        var book = _e.Config.Feeds;
        return nav == null ? new List<Feed>()
            : nav.IsFeed ? book.List.Where(f => f.Id == nav.Path).ToList()
            : nav.IsFeedFolder ? FeedBook.In(book, nav.Path) : new List<Feed>();
    }

    /// <summary>Fills the list of a feed view. False when the open view is not one (the list of emails is read then).</summary>
    private bool ReloadFeedList(NavItem nav)
    {
        LoadPinnedFeedRows(nav);
        if (!nav.IsFeedLine)
        {
            if (FeedRows.Count > 0) FeedRows.Clear();
            FeedHasMore = false;
            return false;
        }
        Threads.Clear();
        Scheduled.Clear();
        EmptyText = "";
        var feeds = FeedsOf(nav).ToDictionary(f => f.Id, StringComparer.Ordinal);
        var search = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim();
        // One more than the page is asked for: that is how the list knows there are older items to show.
        var items = _e.Feeds.Items(new FeedQuery { FeedIds = feeds.Keys.ToList(), UnreadOnly = UnreadOnly, Search = search, Limit = _feedLimit + 1 });
        FeedHasMore = items.Count > _feedLimit;
        if (FeedHasMore) items.RemoveRange(_feedLimit, items.Count - _feedLimit);
        var keep = FeedSelected?.Id;
        // The open item stays in an "Unread" list after opening marked it read — when it is otherwise in this list
        // (a search that does not find it still leaves it out).
        if (keep is { } open && UnreadOnly && items.All(i => i.Id != open) && _e.Feeds.Item(open) is { } still && feeds.ContainsKey(still.FeedId)
            && _e.Feeds.Items(new FeedQuery { FeedIds = feeds.Keys.ToList(), Search = search, OnlyIds = new[] { open } }).Count == 1)
        {
            var at = items.FindIndex(i => i.When < still.When);
            items.Insert(at < 0 ? items.Count : at, still);
        }
        var ticked = FeedRows.Where(r => r.IsTicked).Select(r => r.Id).ToHashSet();
        var now = DateTimeOffset.Now;
        _feedReloading = true;
        try
        {
            FeedRows.Clear();
            foreach (var item in items)
                FeedRows.Add(new FeedRow(item, feeds[item.FeedId], now) { IsTicked = ticked.Contains(item.Id) });
            FeedSelected = keep == null ? null : FeedRows.FirstOrDefault(r => r.Id == keep);
        }
        finally { _feedReloading = false; }
        if (FeedSelected is { } row) FeedReader.Show(row); else FeedReader.Clear();
        OnFeedReaderShownChanged();
        var counts = _e.Feeds.UnreadCounts();
        FeedHeadText = FeedText.UnreadLine(feeds.Keys.Sum(id => counts.GetValueOrDefault(id)));
        FeedEmptyText = FeedRows.Count > 0 ? "" : search != null ? FeedText.EmptySearch : UnreadOnly ? FeedText.EmptyUnread : FeedText.EmptyFeed;
        RefreshFeedTicks();
        return true;
    }

    /// <summary>The Pinned list shows pinned feed items too, in a group of their own above the emails.</summary>
    private void LoadPinnedFeedRows(NavItem nav)
    {
        if (nav.Kind != NavKind.Pinned || _e.Config.Feeds.List.Count == 0)
        {
            if (PinnedFeedRows.Count > 0) { PinnedFeedRows.Clear(); OnPropertyChanged(nameof(ShowPinnedFeedRows)); }
            PinnedFeedHasMore = false;
            return;
        }
        var feeds = _e.Config.Feeds.List.ToDictionary(f => f.Id, StringComparer.Ordinal);
        var search = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim();
        var items = _e.Feeds.Items(new FeedQuery { FeedIds = feeds.Keys.ToList(), PinnedOnly = true, UnreadOnly = UnreadOnly, Search = search, Limit = _pinnedFeedLimit + 1 });
        PinnedFeedHasMore = items.Count > _pinnedFeedLimit;
        if (PinnedFeedHasMore) items.RemoveRange(_pinnedFeedLimit, items.Count - _pinnedFeedLimit);
        var keep = FeedSelected?.Id;
        // The open item stays in an "Unread" list after opening marked it read (as in a feed's own list).
        if (keep is { } open && UnreadOnly && items.All(i => i.Id != open) && _e.Feeds.Item(open) is { IsPinned: true } still && feeds.ContainsKey(still.FeedId)
            && _e.Feeds.Items(new FeedQuery { FeedIds = feeds.Keys.ToList(), PinnedOnly = true, Search = search, OnlyIds = new[] { open } }).Count == 1)
        {
            var at = items.FindIndex(i => i.When < still.When);
            items.Insert(at < 0 ? items.Count : at, still);
        }
        var now = DateTimeOffset.Now;
        _feedReloading = true;
        try
        {
            PinnedFeedRows.Clear();
            foreach (var item in items) PinnedFeedRows.Add(new FeedRow(item, feeds[item.FeedId], now));
            FeedSelected = keep == null ? null : PinnedFeedRows.FirstOrDefault(r => r.Id == keep);
        }
        finally { _feedReloading = false; }
        if (FeedSelected is { } row) FeedReader.Show(row); else FeedReader.Clear();
        OnPropertyChanged(nameof(ShowPinnedFeedRows));
        OnFeedReaderShownChanged();
    }

    partial void OnFeedSelectedChanged(FeedRow? value)
    {
        if (_feedReloading) return;
        if (value == null)
        {
            FeedReader.Clear();
            OnFeedReaderShownChanged();
            return;
        }
        Selected = null;   // an email and a feed item are never open together
        // The list may already have let go of an email whose reader stayed open (an Unread list after opening marked
        // it read): close that reader too, so nothing can act on an email that is no longer on the screen.
        if (Reader.HasThread) Reader.Clear();
        FeedReader.Show(value);
        OnFeedReaderShownChanged();
        if (value.IsUnread && _e.Config.MarkReadOnOpen)
        {
            value.IsUnread = false;
            _e.Feeds.MarkRead(new[] { value.Id }, true);
        }
    }

    // ───────────────────────── what can be done with items ─────────────────────────

    /// <summary>The rows on screen: the feed view's, or the pinned group's.</summary>
    private IList<FeedRow> ShownFeedRows => IsFeedView ? FeedRows : PinnedFeedRows;

    /// <summary>What an action works on: the ticked items, else the open one.</summary>
    public List<FeedRow> FeedTargets()
    {
        var ticked = FeedRows.Where(r => r.IsTicked).ToList();
        return ticked.Count > 0 ? ticked : FeedSelected is { } one ? new List<FeedRow> { one } : new List<FeedRow>();
    }

    public void RefreshFeedTicks()
    {
        FeedTickedCount = FeedRows.Count(r => r.IsTicked);
        FeedTickedText = FeedText.Ticked(FeedTickedCount);
    }

    public void ClearFeedTicks()
    {
        foreach (var r in FeedRows) r.IsTicked = false;
        RefreshFeedTicks();
    }

    /// <summary>"Open in browser" (B, double-click): the article on its site; the item counts as read.</summary>
    public void FeedOpenInBrowser(IReadOnlyList<FeedRow> rows)
    {
        var withLink = rows.Where(r => r.HasLink).ToList();
        if (withLink.Count == 0) { if (rows.Count > 0) ShowNote(FeedText.NoLink); return; }
        if (withLink.Count > FeedText.MaxOpen) { ShowNote(FeedText.TooManyToOpen(withLink.Count)); return; }
        if (withLink.Count > 1 && !Ui.Confirm(FeedText.OpenInBrowser, FeedText.OpenMany(withLink.Count))) return;
        foreach (var r in withLink) Ui.OpenExternal(r.Item.Link);
        FeedSetRead(withLink, true);
    }

    /// <summary>"Share by email" (F): a new message with the title as the subject, the link and first lines as the text.</summary>
    public void FeedShare(FeedRow? row)
    {
        if (row == null) return;
        if (_e.Accounts.Count == 0) { ShowNote(FeedText.ShareNeedsAccount); return; }
        Views.ComposeWindow.OpenShare(row.Title, FeedText.ShareBody(row.Item.Link, row.Preview));
    }

    public void FeedCopyLink(FeedRow? row)
    {
        if (row is not { HasLink: true }) return;
        try { System.Windows.Clipboard.SetText(row.Item.Link); }
        catch (System.Runtime.InteropServices.ExternalException ex) { Magpie.Core.Log.Warn("copy link: " + ex.Message); }
    }

    public void FeedSetRead(IReadOnlyList<FeedRow> rows, bool read)
    {
        if (rows.Count == 0) return;
        foreach (var r in rows) r.IsUnread = !read;
        _e.Feeds.MarkRead(rows.Select(r => r.Id).ToList(), read);
    }

    public void FeedSetPinned(IReadOnlyList<FeedRow> rows, bool pinned)
    {
        if (rows.Count == 0) return;
        foreach (var r in rows) r.IsPinned = pinned;
        if (FeedSelected != null && rows.Contains(FeedSelected)) FeedReader.PinText = pinned ? FeedText.Unpin : FeedText.Pin;
        _e.Feeds.Pin(rows.Select(r => r.Id).ToList(), pinned);
    }

    /// <summary>"Mark older items as read": everything in this view before the picked item.</summary>
    public void FeedMarkOlderRead(FeedRow? row)
    {
        if (row == null) return;
        var feeds = IsFeedView ? FeedsOf(Current).Select(f => f.Id).ToList() : new List<string> { row.Feed.Id };
        _e.Feeds.MarkAllRead(feeds, row.Item.When);
    }

    /// <summary>"Mark all as read" above the list.</summary>
    [RelayCommand]
    private void MarkFeedViewRead()
    {
        var feeds = FeedsOf(Current).Select(f => f.Id).ToList();
        if (feeds.Count > 0) _e.Feeds.MarkAllRead(feeds);
    }

    /// <summary>"Remove" (Del): the items leave Magpie and never come back from the feed. Undo for a short while.</summary>
    public void FeedRemove(IReadOnlyList<FeedRow> rows)
    {
        if (rows.Count == 0) return;
        var ids = rows.Select(r => r.Id).ToList();
        var shown = ShownFeedRows;
        if (FeedSelected is { } open && rows.Contains(open))
        {
            // The next item takes its place, so the keys keep working.
            var at = shown.IndexOf(open);
            var next = shown.Skip(at + 1).FirstOrDefault(r => !rows.Contains(r)) ?? shown.Take(Math.Max(0, at)).LastOrDefault(r => !rows.Contains(r));
            FeedSelected = next;
        }
        _e.Feeds.RemoveItems(ids);
        ShowActionToast(FeedText.Removed(ids.Count), () => _e.Feeds.Restore(ids));
    }

    /// <summary>J / K: the next or the previous item.</summary>
    public void FeedStep(int by)
    {
        var shown = ShownFeedRows;
        if (shown.Count == 0) return;
        var at = FeedSelected == null ? -1 : shown.IndexOf(FeedSelected);
        var to = Math.Clamp(at < 0 ? (by > 0 ? 0 : shown.Count - 1) : at + by, 0, shown.Count - 1);
        FeedSelected = shown[to];
    }

    /// <summary>
    /// Esc (<paramref name="down"/> false) or Down pressed in the search box: which list of feed items takes the key,
    /// or <see cref="FeedSearchKeyList.None"/> when the list of emails does. A feed view hides the list of emails, so
    /// there Esc clears the search and Down picks the first item found when none is open. In Pinned the emails keep
    /// both keys; only when the search found no pinned email does Down go to the pinned feed items above them.
    /// </summary>
    public FeedSearchKeyList FeedSearchKey(bool down)
    {
        if (IsFeedView)
        {
            if (!down) SearchText = "";
            else if (FeedSelected == null) FeedStep(1);
            return FeedSearchKeyList.FeedView;
        }
        if (down && ShowPinnedFeedRows && Threads.Count == 0)
        {
            if (FeedSelected == null) FeedStep(1);
            return FeedSearchKeyList.PinnedGroup;
        }
        return FeedSearchKeyList.None;
    }

    // ── the reader's buttons and the bar of ticked items ──

    [RelayCommand] private void FeedOpen() => FeedOpenInBrowser(FeedTargets());
    [RelayCommand] private void FeedShareOpen() => FeedShare(FeedSelected);
    [RelayCommand] private void FeedTogglePin() { if (FeedSelected is { } r) FeedSetPinned(new[] { r }, !r.IsPinned); }
    [RelayCommand] private void FeedMarkUnread() { if (FeedSelected is { } r) FeedSetRead(new[] { r }, false); }
    [RelayCommand] private void FeedRemoveOpen() { if (FeedSelected is { } r) FeedRemove(new[] { r }); }

    /// <summary>The bar of ticked items: read, unread, pin, open, remove.</summary>
    [RelayCommand]
    private void FeedBulk(string? what)
    {
        var rows = FeedRows.Where(r => r.IsTicked).ToList();
        if (rows.Count == 0) return;
        switch (what)
        {
            case "read": FeedSetRead(rows, true); break;
            case "unread": FeedSetRead(rows, false); break;
            case "pin": FeedSetPinned(rows, rows.Any(r => !r.IsPinned)); break;
            case "open": FeedOpenInBrowser(rows); return;   // the ticks stay: nothing changed in the list
            case "remove": FeedRemove(rows); break;
            default: return;
        }
        ClearFeedTicks();
    }

    [RelayCommand] private void ClearFeedSelection() => ClearFeedTicks();

    /// <summary>Builds the sidebar again at once when the list of feeds changed (the engine's own notice comes a moment later).</summary>
    public void EnsureFeedNav()
    {
        if (FeedShape() != _feedNavShape) BuildNav();
    }

    /// <summary>Opens a feed's list (Ctrl+K "Go to feed", an alert that was clicked).</summary>
    public bool GoToFeed(string feedId)
    {
        if (FeedNav.FirstOrDefault(n => n.IsFeed && n.Path == feedId) is not { } line) return false;
        NavigateCommand.Execute(line);
        return true;
    }
}
