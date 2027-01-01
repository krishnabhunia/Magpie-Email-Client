using System.Globalization;
using Magpie.Core.Settings;

namespace Magpie.Core.Storage;

/// <summary>Design FC1 (queue 59): the filter chips under the search box.</summary>
public enum ChipKind { From = 0, To = 1, Attachment = 2, Date = 3, Account = 4, Pinned = 5, Unread = 6 }

/// <param name="Lit">The box (or the open saved view) holds this chip's word.</param>
/// <param name="Label">The words on the chip.</param>
/// <param name="Locked">Lit by the saved view's own words: no ✕, a click offers Edit view….</param>
/// <param name="Problem">The word finds nothing (an account: that names no account here): the chip is amber.</param>
/// <param name="Value">The value in use — the address, the date word, the account's address.</param>
public sealed record ChipState(ChipKind Kind, bool Lit, string Label, string Tip, bool Locked = false, bool Problem = false, string Value = "");

/// <summary>What Save view… keeps: the words, and the account for the dialog's own Account field.</summary>
public sealed record ChipSave(string Words, string? AccountId, bool InboxOnly);

/// <summary>
/// Every word and rule of the filter chips. A chip writes the same word you can type, at the end of the box, and
/// takes exactly that word out again; typing the word lights the chip. Nothing here touches the screen.
/// </summary>
public static class SearchChips
{
    public const string FromName = "From", ToName = "To", AttachmentName = "Has attachment", DateName = "Date", AccountName = "Account", PinnedName = "Pinned", UnreadName = "Unread";
    public const string SaveView = "Save view…", SaveViewTip = "Save an inbox view or search on this PC";
    public const string ClearAll = "Clear all", ClearAllTip = "Empty the search box (Esc)", ClearOneTip = "Clear this filter";
    public const string FromTip = "Only emails from one person", ToTip = "Only emails to one person (To, Cc or Bcc)";
    public const string AttachmentTip = "Only emails with a file attached", PinnedTip = "Only pinned emails";
    public const string DateTip = "Only emails from a time you choose", AccountTip = "Only one of your accounts";
    public const string UnreadTip = "Show unread conversations only";
    public const string FromHeading = "Emails from", ToHeading = "Emails to (To, Cc or Bcc)", PersonHint = "Name or address", OpenSender = " · sender of the open email";
    public const string AnyTime = "Any time", Custom = "Custom…", AllAccounts = "All accounts";
    public const string RangeHeading = "Emails between", RangeFrom = "From", RangeTo = "To", RangeShow = "Show", RangeCancel = "Cancel";
    public const string NoAccountTip = "No account with this address on this PC. Nothing is found.";
    public const string EditView = "Edit view…";
    public const string TextFound = "on this PC · the text of an email is found once it has downloaded";
    public const string SettingName = "Filter chips under the search box";
    public const string SettingHelp = "From, To, Has attachment, Date, Account and Pinned. Unread stays beside the folder name.";
    public const string GoToChips = "Go to the filter chips", GoToChipsKey = "Ctrl+Shift+F";
    /// <summary>A name on a chip is cut at this width; the tip has it whole.</summary>
    public const double MaxLabelWidth = 180;

    public static readonly (FilterChipsMode Mode, string Label)[] SettingChoices = { (FilterChipsMode.Always, "Always"), (FilterChipsMode.WhileSearching, "Only while searching") };

    /// <summary>The Date menu: the word each line writes (empty = Any time, null = Custom…).</summary>
    public static readonly (string Label, string? Word)[] DateChoices =
        { (AnyTime, ""), ("Today", "today"), ("Last 7 days", "7d"), ("Last 30 days", "30d"), ("This year", "year"), (Custom, null) };

    public static string LockedTip(string view) => $"Part of the view “{view}”. Edit view… changes it.";

    /// <summary>The order of the row. Account shows only with two or more accounts; Unread is not in the row (it stays beside the folder name).</summary>
    public static IReadOnlyList<ChipKind> Row(int accounts) =>
        accounts >= 2 ? new[] { ChipKind.From, ChipKind.To, ChipKind.Attachment, ChipKind.Date, ChipKind.Account, ChipKind.Pinned }
                      : new[] { ChipKind.From, ChipKind.To, ChipKind.Attachment, ChipKind.Date, ChipKind.Pinned };

    public static string NameOf(ChipKind kind) => kind switch
    {
        ChipKind.From => FromName, ChipKind.To => ToName, ChipKind.Attachment => AttachmentName, ChipKind.Date => DateName,
        ChipKind.Account => AccountName, ChipKind.Pinned => PinnedName, _ => UnreadName,
    };

    public static string TipOf(ChipKind kind) => kind switch
    {
        ChipKind.From => FromTip, ChipKind.To => ToTip, ChipKind.Attachment => AttachmentTip, ChipKind.Date => DateTip,
        ChipKind.Account => AccountTip, ChipKind.Pinned => PinnedTip, _ => UnreadTip,
    };

    /// <summary>From ▾, To ▾, Date ▾ and Account ▾ open something; the others are one click on, one click off.</summary>
    public static bool Opens(ChipKind kind) => kind is ChipKind.From or ChipKind.To or ChipKind.Date or ChipKind.Account;

    // ───────────────────────── the words of a chip ─────────────────────────

    /// <summary>Is this word of the box one of the chip's own? Other spellings count: has:attachments, is:flagged, is:starred.</summary>
    public static bool Owns(ChipKind kind, SearchWords.Word w, DateTimeOffset? now = null) => !w.Phrase && kind switch
    {
        ChipKind.From => w.Key == "from",
        ChipKind.To => w.Key == "to",
        ChipKind.Attachment => w.Key == "has" && w.Value.StartsWith("attach", StringComparison.OrdinalIgnoreCase),
        ChipKind.Pinned => w.Key == "is" && w.Value is "pinned" or "flagged" or "starred" && w.Key == "is",
        ChipKind.Unread => w.Key == "is" && w.Value.Equals("unread", StringComparison.OrdinalIgnoreCase),
        ChipKind.Account => w.Key == "account",
        ChipKind.Date => w.Key == "date" && SearchQuery.DateStart(w.Value, now ?? DateTimeOffset.Now) != null
                         || w.Key is "after" or "before" && DateTime.TryParse(w.Value, out _),
        _ => false,
    };

    /// <summary>The word a one-click chip writes.</summary>
    public static string WordOf(ChipKind kind) => kind switch { ChipKind.Attachment => "has:attachment", ChipKind.Pinned => "is:pinned", ChipKind.Unread => "is:unread", _ => "" };

    private static string Append(string text, string word) => text.TrimEnd().Length == 0 ? word : text.TrimEnd() + " " + word;

    /// <summary>Takes exactly the chip's own words out. Everything else stays as typed.</summary>
    public static string Clear(string? text, ChipKind kind) =>
        SearchWords.Without(text, SearchWords.Split(text).Where(w => Owns(kind, w)));

    /// <summary>
    /// Sets the chip's value. A chip that was not lit writes its word at the end of the box; one that was keeps the
    /// place of its first word. <paramref name="words"/>: the full words, e.g. "from:anita@x.in" or "after:… before:…".
    /// </summary>
    public static string SetWords(string? text, ChipKind kind, string words)
    {
        var s = text ?? "";
        var own = SearchWords.Split(s).Where(w => Owns(kind, w)).ToList();
        if (own.Count == 0) return Append(s, words);
        var first = own[0];
        s = SearchWords.Without(s, own.Skip(1));
        return s.Remove(first.Start, first.Length).Insert(first.Start, words);
    }

    public static string SetPerson(string? text, ChipKind kind, string value) =>
        value.Trim().Length == 0 ? Clear(text, kind) : SetWords(text, kind, SearchWords.Write(kind == ChipKind.To ? "to" : "from", value.Trim()));

    /// <summary>A preset of the Date menu ("today", "7d", …); empty = Any time.</summary>
    public static string SetDate(string? text, string word) =>
        word.Trim().Length == 0 ? Clear(text, ChipKind.Date) : SetWords(text, ChipKind.Date, "date:" + word.Trim().ToLowerInvariant());

    /// <summary>Custom…: two days, either may be missing; the To day is included, so before: is one day on.</summary>
    public static string RangeWords(DateTime? from, DateTime? to)
    {
        var parts = new List<string>();
        if (from is { } f) parts.Add("after:" + f.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (to is { } t) parts.Add("before:" + t.Date.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return string.Join(" ", parts);
    }

    public static string SetRange(string? text, DateTime? from, DateTime? to) =>
        from == null && to == null ? Clear(text, ChipKind.Date) : SetWords(text, ChipKind.Date, RangeWords(from, to));

    public static string SetAccount(string? text, string? email) =>
        string.IsNullOrWhiteSpace(email) ? Clear(text, ChipKind.Account) : SetWords(text, ChipKind.Account, SearchWords.Write("account", email.Trim()));

    /// <summary>Has attachment, Pinned, Unread: one click on, one click off.</summary>
    public static string Toggle(string? text, ChipKind kind) =>
        SearchWords.Split(text).Any(w => Owns(kind, w)) ? Clear(text, kind) : Append(text ?? "", WordOf(kind));

    // ───────────────────────── what the chips show ─────────────────────────

    public static string PersonLabel(ChipKind kind, string value, string? name, int more = 0) =>
        NameOf(kind) + ": " + (string.IsNullOrWhiteSpace(name) ? value : name.Trim()) + (more > 0 ? " +" + more.ToString(CultureInfo.InvariantCulture) : "");

    private static string Day(DateTime d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The words on a lit Date chip.</summary>
    public static string DateLabel(SearchQuery q)
    {
        if (q.DateWord is { } word)
            return word switch
            {
                "today" => "Today", "year" => "This year",
                _ => "Last " + word[..^1] + (word == "1d" ? " day" : " days"),
            };
        var from = q.After?.LocalDateTime.Date;
        var last = q.Before?.LocalDateTime.Date.AddDays(-1);   // before: means before that day
        if (from is { } a && last is { } b)
            return a.Year == b.Year && a.Month == b.Month ? $"{a.Day} – {Day(b)}" : a.Year == b.Year ? $"{a.ToString("d MMM", CultureInfo.InvariantCulture)} – {Day(b)}" : $"{Day(a)} – {Day(b)}";
        if (from is { } since) return "Since " + Day(since);
        if (last is { } until) return "Until " + Day(until);
        return DateName;
    }

    /// <summary>
    /// The chips for what the box holds, in the order of <see cref="ChipKind"/> (Unread last). <paramref name="viewQuery"/>
    /// and <paramref name="viewAccountId"/>: the open saved view — its own words light the chips locked.
    /// </summary>
    public static IReadOnlyList<ChipState> State(string? text, IReadOnlyList<(string Id, string Email)> accounts, string? viewQuery = null, string? viewAccountId = null,
        string? viewName = null, Func<string, string?>? nameOf = null, DateTimeOffset? now = null)
    {
        var box = SearchQuery.Parse(text, accounts, now);
        var view = string.IsNullOrWhiteSpace(viewQuery) ? null : SearchQuery.Parse(viewQuery, accounts, now);
        var lockTip = LockedTip(viewName ?? "");
        var result = new List<ChipState>();
        ChipState Off(ChipKind k) => new(k, false, NameOf(k), TipOf(k));

        foreach (var kind in new[] { ChipKind.From, ChipKind.To })
        {
            List<string> Of(SearchQuery q) => kind == ChipKind.From ? q.From : q.To;
            if (Of(box).Count > 0) result.Add(new(kind, true, PersonLabel(kind, Of(box)[0], nameOf?.Invoke(Of(box)[0]), Of(box).Count - 1), Of(box)[0], Value: Of(box)[0]));
            else if (view != null && Of(view).Count > 0) result.Add(new(kind, true, PersonLabel(kind, Of(view)[0], nameOf?.Invoke(Of(view)[0]), Of(view).Count - 1), lockTip, Locked: true, Value: Of(view)[0]));
            else result.Add(Off(kind));
        }

        result.Add(box.HasAttachment ? new(ChipKind.Attachment, true, AttachmentName, AttachmentTip)
            : view?.HasAttachment == true ? new(ChipKind.Attachment, true, AttachmentName, lockTip, Locked: true) : Off(ChipKind.Attachment));

        static bool Dated(SearchQuery q) => q.After != null || q.Before != null;
        result.Add(Dated(box) ? new(ChipKind.Date, true, DateLabel(box), DateTip, Value: box.DateWord ?? "")
            : view != null && Dated(view) ? new(ChipKind.Date, true, DateLabel(view), lockTip, Locked: true, Value: view.DateWord ?? "") : Off(ChipKind.Date));

        if (box.Accounts.Count > 0)
        {
            var known = box.AccountIds.Count > 0;
            var email = known ? accounts.First(a => a.Id == box.AccountIds[0]).Email : box.Accounts[0];
            result.Add(new(ChipKind.Account, true, AccountName + ": " + email + (box.AccountIds.Count > 1 ? " +" + (box.AccountIds.Count - 1).ToString(CultureInfo.InvariantCulture) : ""),
                known ? AccountTip : NoAccountTip, Problem: !known, Value: email));
        }
        else if (view != null && (!string.IsNullOrEmpty(viewAccountId) || view.Accounts.Count > 0))
        {
            var email = accounts.FirstOrDefault(a => a.Id == (string.IsNullOrEmpty(viewAccountId) ? view.AccountIds.FirstOrDefault() : viewAccountId)).Email;
            result.Add(new(ChipKind.Account, true, AccountName + ": " + (email ?? view.Accounts.FirstOrDefault() ?? ""), email == null ? NoAccountTip : lockTip, Locked: true, Problem: email == null, Value: email ?? ""));
        }
        else result.Add(Off(ChipKind.Account));

        result.Add(box.Pinned ? new(ChipKind.Pinned, true, PinnedName, PinnedTip)
            : view?.Pinned == true ? new(ChipKind.Pinned, true, PinnedName, lockTip, Locked: true) : Off(ChipKind.Pinned));
        result.Add(box.Unread ? new(ChipKind.Unread, true, UnreadName, UnreadTip)
            : view?.Unread == true ? new(ChipKind.Unread, true, UnreadName, lockTip, Locked: true) : Off(ChipKind.Unread));
        return result;
    }

    // ───────────────────────── the row, the line under it, Save view… ─────────────────────────

    /// <summary>Add-on S: "Only while searching" shows the row while the search box or a chip has the keyboard, the box holds words, or a chip is lit.</summary>
    public static bool ShowsRow(FilterChipsMode mode, bool hasKeyboard, string? text, bool anyLit) =>
        mode == FilterChipsMode.Always || hasKeyboard || anyLit || !string.IsNullOrWhiteSpace(text);

    public enum Scope { Everywhere, Folder, View }

    /// <summary>The grey line under the row, shown only while the box holds words: where Magpie is looking.</summary>
    public static string ScopeLine(Scope scope, string name) => scope switch
    {
        Scope.Everywhere => "Looking in every folder except Trash and Spam · " + TextFound,
        Scope.View => $"Looking in the view {name} only · " + TextFound,
        _ => $"Looking in {name} only · " + TextFound,
    };

    /// <summary>
    /// The keys the chip row acts on itself while the keyboard is on a chip (the names of <c>System.Windows.Input.Key</c>):
    /// Delete and Backspace clear the chip, Esc goes back to the box, ↓ to the list. The window's mail keys must not
    /// run for them — Delete there deletes the open email.
    /// </summary>
    public static readonly IReadOnlyList<string> RowKeys = ["Delete", "Back", "Escape", "Down"];

    /// <summary>Does the chip row take this key while the keyboard is on a chip?</summary>
    public static bool RowTakes(string? key) => key != null && RowKeys.Contains(key);

    /// <summary>
    /// What Save view… keeps: the open view's own words, then the box, and is:unread when Unread is on. An account:
    /// word goes into the dialog's Account field, not into the words — unless it is the only filter: a view needs
    /// words, so an account by itself keeps its word. "Inbox folders only" starts unticked when the list was
    /// looking in every folder.
    /// </summary>
    public static ChipSave WordsToSave(string? text, IReadOnlyList<(string Id, string Email)> accounts, string? viewQuery = null, string? viewAccountId = null, bool unreadOn = false, bool lookedEverywhere = false)
    {
        var words = ((viewQuery ?? "").Trim() + " " + (text ?? "").Trim()).Trim();
        var q = SearchQuery.Parse(words, accounts);
        // The open view's own account stays: a search inside a view of one account never leaves that account,
        // so a word naming another account is kept as typed (the new view finds nothing, as the search did).
        var typed = q.AccountIds.Count == 1 ? q.AccountIds[0] : null;
        var account = string.IsNullOrEmpty(viewAccountId) ? typed : viewAccountId;
        if (unreadOn && !q.Unread) words = Append(words, WordOf(ChipKind.Unread));
        if (typed != null && typed == account && Clear(words, ChipKind.Account).Trim() is { Length: > 0 } rest) words = rest;
        return new ChipSave(words, account, !lookedEverywhere);
    }
}
