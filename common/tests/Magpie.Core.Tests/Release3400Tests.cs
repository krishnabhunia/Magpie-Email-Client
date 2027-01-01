using Magpie.Core.Settings;
using Magpie.Core.Storage;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 34.0.0 — Search filter chips (design FC1, Q59-a with add-on S and U-a; queue 59, issue 68): the new words date:
/// and account:, a chip's word in and out with the text around it kept letter for letter, a typed word lighting its
/// chip, the labels, a saved view's locked chips, what Save view… keeps, the line under the row and the setting.
/// </summary>
public sealed class Release3400Tests
{
    private static readonly DateTimeOffset Now = new(new DateTime(2026, 12, 26, 15, 30, 0, DateTimeKind.Local));
    private static readonly (string Id, string Email)[] Two = { ("A", "anita@northwind.example"), ("B", "me@example.in") };

    private static ChipState Chip(ChipKind kind, string text, string? view = null, string? viewAccount = null) =>
        SearchChips.State(text, Two, view, viewAccount, "Invoices", now: Now).Single(c => c.Kind == kind);

    // ───────────────────────── date: ─────────────────────────

    [Theory]
    [InlineData("today", "2026-12-26")]
    [InlineData("7d", "2026-12-19")]
    [InlineData("30d", "2026-11-26")]     // over a month end
    [InlineData("90d", "2026-09-27")]
    [InlineData("year", "2026-01-01")]
    [InlineData("TODAY", "2026-12-26")]
    public void A_date_word_moves_with_the_calendar(string word, string firstDay)
    {
        var q = SearchQuery.Parse("date:" + word, now: Now);
        Assert.Equal(DateTime.Parse(firstDay), q.After!.Value.LocalDateTime);
        Assert.Equal(word.ToLowerInvariant(), q.DateWord);
        Assert.Empty(q.Terms);
        Assert.False(q.IsEmpty);
    }

    [Fact]
    public void A_date_word_counts_over_a_year_end_and_from_midnight()
    {
        var january = new DateTimeOffset(new DateTime(2027, 1, 3, 0, 0, 5, DateTimeKind.Local));
        Assert.Equal(new DateTime(2026, 12, 27), SearchQuery.Parse("date:7d", now: january).After!.Value.LocalDateTime);
        Assert.Equal(new DateTime(2027, 1, 1), SearchQuery.Parse("date:year", now: january).After!.Value.LocalDateTime);
        Assert.Equal(new DateTime(2027, 1, 3), SearchQuery.Parse("date:today", now: january).After!.Value.LocalDateTime);
    }

    [Theory]
    [InlineData("date:soon")]
    [InlineData("date:0d")]
    [InlineData("date:-3d")]
    [InlineData("date:d")]
    [InlineData("date:")]
    public void A_date_word_magpie_does_not_know_is_a_plain_word(string text)
    {
        var q = SearchQuery.Parse(text, now: Now);
        Assert.Null(q.After);
        Assert.Null(q.DateWord);
        Assert.Equal(new[] { text }, q.Terms);
    }

    // ───────────────────────── account: ─────────────────────────

    [Fact]
    public void An_account_word_names_an_account_by_its_address_or_a_part_of_it()
    {
        Assert.Equal(new[] { "A" }, SearchQuery.Parse("account:anita@northwind.example", Two).AccountIds);
        Assert.Equal(new[] { "A" }, SearchQuery.Parse("account:ANITA@Northwind.Example", Two).AccountIds);
        Assert.Equal(new[] { "A" }, SearchQuery.Parse("account:northwind", Two).AccountIds);
        Assert.Equal(new[] { "A", "B" }, SearchQuery.Parse("account:example", Two).AccountIds);   // a part that fits both
        Assert.Equal(new[] { "B", "A" }, SearchQuery.Parse("account:me@example.in account:northwind", Two).AccountIds);   // several = any of them
        Assert.False(SearchQuery.Parse("account:northwind", Two).IsEmpty);
    }

    [Fact]
    public void An_account_word_that_names_no_account_finds_nothing_never_everything()
    {
        using var dir = new TempDir();
        var (store, inbox, _) = Rows.NewStore(dir);
        store.InsertMessages(new[] { Rows.Make("A", inbox, "t1", messageId: "1@x"), Rows.Make("A", inbox, "t2", messageId: "2@x") });
        int Count(SearchQuery q) => store.ListThreads(new ListQuery { FolderIds = new List<long> { inbox }, Search = q }, DateTimeOffset.Now).Count;

        Assert.Equal(2, Count(SearchQuery.Parse("account:a@", new[] { ("A", "a@test.local") })));
        Assert.Equal(0, Count(SearchQuery.Parse("account:old@example.in", new[] { ("A", "a@test.local") })));   // a removed account
        Assert.Equal(0, Count(SearchQuery.Parse("account:a@test.local")));                                       // nobody said which accounts there are
        Assert.Equal(0, Count(SearchQuery.Parse("account:a@", new[] { ("B", "a@other.local") })));              // another account's emails
        Assert.Equal(2, Count(SearchQuery.Parse("hello")));
    }

    // ───────────────────────── a chip's word in and out ─────────────────────────

    [Fact]
    public void A_chip_writes_its_word_at_the_end_and_takes_exactly_it_out_again()
    {
        const string typed = "  invoice   \"second  notice\" subject:tax";
        var on = SearchChips.Toggle(typed, ChipKind.Attachment);
        Assert.Equal("  invoice   \"second  notice\" subject:tax has:attachment", on);
        Assert.Equal("  invoice   \"second  notice\" subject:tax", SearchChips.Toggle(on, ChipKind.Attachment));
        Assert.Equal("has:attachment", SearchChips.Toggle("", ChipKind.Attachment));
        Assert.Equal("is:pinned", SearchChips.Toggle(null, ChipKind.Pinned));
        Assert.Equal("", SearchChips.Toggle("is:pinned", ChipKind.Pinned));
        Assert.Equal("is:unread", SearchChips.Toggle("", ChipKind.Unread));
    }

    [Fact]
    public void Turning_a_chip_off_takes_out_every_spelling_wherever_it_stands()
    {
        Assert.Equal("a  b", SearchChips.Clear("a has:attachments  b", ChipKind.Attachment));
        Assert.Equal("a b", SearchChips.Clear("is:flagged a is:starred b is:pinned", ChipKind.Pinned));
        Assert.Equal("is:unread", SearchChips.Clear("is:unread is:PINNED".Replace("PINNED", "pinned"), ChipKind.Pinned));
        Assert.Equal("report", SearchChips.Clear("from:anita report from:\"Rahul Mehta\"", ChipKind.From));
        Assert.Equal("report", SearchChips.Clear("after:2026-12-01 report before:2026-12-16 date:7d", ChipKind.Date));
        Assert.Equal("\"has:attachment\" x", SearchChips.Clear("\"has:attachment\" x", ChipKind.Attachment));   // inside quotes: plain words
        Assert.Equal("before:soon", SearchChips.Clear("before:soon", ChipKind.Date));                           // not a date: a plain word, untouched
    }

    [Fact]
    public void A_person_a_date_and_an_account_are_set_changed_in_place_and_cleared()
    {
        Assert.Equal("report from:anita.rao@northwind.example", SearchChips.SetPerson("report", ChipKind.From, "anita.rao@northwind.example"));
        Assert.Equal("from:\"Rahul Mehta\" report", SearchChips.SetPerson("from:anita report", ChipKind.From, " Rahul Mehta "));
        Assert.Equal("to:sandeep", SearchChips.SetPerson("", ChipKind.To, "sandeep"));
        Assert.Equal("report", SearchChips.SetPerson("from:anita report", ChipKind.From, ""));
        Assert.Equal("from:a x", SearchChips.SetPerson("from:b x from:c", ChipKind.From, "a"));   // one person through the chip

        Assert.Equal("x date:7d", SearchChips.SetDate("x", "7d"));
        Assert.Equal("date:today x", SearchChips.SetDate("date:30d x", "today"));
        Assert.Equal("date:year x", SearchChips.SetDate("after:2026-12-01 x before:2026-12-16", "year"));
        Assert.Equal("x", SearchChips.SetDate("date:7d x", ""));   // Any time

        Assert.Equal("x account:me@example.in", SearchChips.SetAccount("x", "me@example.in"));
        Assert.Equal("account:me@example.in x", SearchChips.SetAccount("account:anita@northwind.example x", "me@example.in"));
        Assert.Equal("x", SearchChips.SetAccount("account:anita@northwind.example x", null));   // All accounts
    }

    [Fact]
    public void A_custom_range_includes_its_last_day()
    {
        Assert.Equal("after:2026-12-01 before:2026-12-16", SearchChips.RangeWords(new DateTime(2026, 12, 1), new DateTime(2026, 12, 15)));
        Assert.Equal("after:2026-12-01", SearchChips.RangeWords(new DateTime(2026, 12, 1), null));
        Assert.Equal("before:2027-01-01", SearchChips.RangeWords(null, new DateTime(2026, 12, 31)));   // over a year end
        Assert.Equal("", SearchChips.RangeWords(null, null));
        Assert.Equal("x after:2026-12-01 before:2026-12-16", SearchChips.SetRange("x", new DateTime(2026, 12, 1), new DateTime(2026, 12, 15)));
        Assert.Equal("x", SearchChips.SetRange("x date:7d", null, null));
    }

    // ───────────────────────── a typed word lights its chip ─────────────────────────

    [Fact]
    public void Nothing_typed_lights_nothing_and_the_row_has_its_order()
    {
        var chips = SearchChips.State("", Two);
        Assert.Equal(Enum.GetValues<ChipKind>(), chips.Select(c => c.Kind));
        Assert.All(chips, c => Assert.False(c.Lit || c.Locked || c.Problem));
        Assert.Equal(new[] { "From", "To", "Has attachment", "Date", "Account", "Pinned", "Unread" }, chips.Select(c => c.Label));
        Assert.Equal(new[] { ChipKind.From, ChipKind.To, ChipKind.Attachment, ChipKind.Date, ChipKind.Account, ChipKind.Pinned }, SearchChips.Row(2));
        Assert.DoesNotContain(ChipKind.Account, SearchChips.Row(1));   // one account: no Account chip
        Assert.DoesNotContain(ChipKind.Unread, SearchChips.Row(3));    // U-a: Unread stays beside the folder name
        Assert.True(SearchChips.Opens(ChipKind.From) && SearchChips.Opens(ChipKind.Date) && SearchChips.Opens(ChipKind.Account) && SearchChips.Opens(ChipKind.To));
        Assert.False(SearchChips.Opens(ChipKind.Attachment) || SearchChips.Opens(ChipKind.Pinned));
    }

    [Theory]
    [InlineData("has:attachment", ChipKind.Attachment)]
    [InlineData("has:attachments", ChipKind.Attachment)]
    [InlineData("is:pinned", ChipKind.Pinned)]
    [InlineData("is:flagged", ChipKind.Pinned)]
    [InlineData("is:starred", ChipKind.Pinned)]
    [InlineData("is:unread", ChipKind.Unread)]
    [InlineData("IS:UNREAD", ChipKind.Unread)]
    public void Typing_the_word_lights_the_chip_in_every_spelling(string typed, ChipKind kind)
    {
        Assert.True(Chip(kind, "report " + typed).Lit);
        Assert.Equal(1, SearchChips.State("report " + typed, Two).Count(c => c.Lit));
    }

    [Fact]
    public void A_half_typed_word_or_one_inside_quotes_lights_nothing()
    {
        Assert.DoesNotContain(SearchChips.State("from: \"is:pinned\" has: account:", Two), c => c.Lit);
    }

    [Fact]
    public void The_words_on_a_lit_chip()
    {
        Assert.Equal("From: anita", Chip(ChipKind.From, "from:anita").Label);
        Assert.Equal("From: anita +1", Chip(ChipKind.From, "from:anita from:rahul").Label);
        Assert.Equal("anita", Chip(ChipKind.From, "from:anita").Value);
        Assert.Equal("To: Sandeep Kulkarni", SearchChips.State("to:sandeep@x.in", Two, nameOf: a => a == "sandeep@x.in" ? "Sandeep Kulkarni" : null).Single(c => c.Kind == ChipKind.To).Label);
        Assert.Equal("Today", Chip(ChipKind.Date, "date:today").Label);
        Assert.Equal("Last 7 days", Chip(ChipKind.Date, "date:7d").Label);
        Assert.Equal("Last 30 days", Chip(ChipKind.Date, "date:30d").Label);
        Assert.Equal("Last 90 days", Chip(ChipKind.Date, "date:90d").Label);
        Assert.Equal("Last 1 day", Chip(ChipKind.Date, "date:1d").Label);
        Assert.Equal("This year", Chip(ChipKind.Date, "date:year").Label);
        Assert.Equal("7d", Chip(ChipKind.Date, "date:7d").Value);
        Assert.Equal("1 – 15 Dec 2026", Chip(ChipKind.Date, "after:2026-12-01 before:2026-12-16").Label);
        Assert.Equal("28 Nov – 15 Dec 2026", Chip(ChipKind.Date, "after:2026-11-28 before:2026-12-16").Label);
        Assert.Equal("20 Dec 2026 – 5 Jan 2027", Chip(ChipKind.Date, "after:2026-12-20 before:2027-01-06").Label);
        Assert.Equal("Since 1 Dec 2026", Chip(ChipKind.Date, "after:2026-12-01").Label);
        Assert.Equal("Until 15 Dec 2026", Chip(ChipKind.Date, "before:2026-12-16").Label);
        Assert.Equal("Account: anita@northwind.example", Chip(ChipKind.Account, "account:northwind").Label);
        Assert.Equal("Account: anita@northwind.example +1", Chip(ChipKind.Account, "account:example").Label);
    }

    [Fact]
    public void An_account_word_that_names_no_account_turns_the_chip_amber()
    {
        var chip = Chip(ChipKind.Account, "account:old@example.in");
        Assert.True(chip.Lit && chip.Problem && !chip.Locked);
        Assert.Equal("Account: old@example.in", chip.Label);
        Assert.Equal("No account with this address on this PC. Nothing is found.", chip.Tip);
        Assert.False(Chip(ChipKind.Account, "account:me@example.in").Problem);
    }

    // ───────────────────────── a saved view ─────────────────────────

    [Fact]
    public void A_saved_views_own_words_light_the_chips_locked()
    {
        var chips = SearchChips.State("from:rahul", Two, "has:attachment date:30d subject:invoice", "B", "Invoices", now: Now);
        var file = chips.Single(c => c.Kind == ChipKind.Attachment);
        Assert.True(file.Lit && file.Locked);
        Assert.Equal("Part of the view “Invoices”. Edit view… changes it.", file.Tip);
        Assert.True(chips.Single(c => c.Kind == ChipKind.Date) is { Lit: true, Locked: true, Label: "Last 30 days" });
        Assert.True(chips.Single(c => c.Kind == ChipKind.Account) is { Lit: true, Locked: true, Label: "Account: me@example.in", Problem: false });
        Assert.True(chips.Single(c => c.Kind == ChipKind.From) is { Lit: true, Locked: false, Label: "From: rahul" });   // added in the box: yours to clear
        Assert.False(chips.Single(c => c.Kind == ChipKind.Pinned).Lit);
        // The box's own word wins over the view's for the same chip.
        Assert.False(SearchChips.State("has:attachment", Two, "has:attachment", null, "Invoices").Single(c => c.Kind == ChipKind.Attachment).Locked);
        // A view tied to an account that is no longer here.
        Assert.True(SearchChips.State("", Two, "is:pinned", "GONE", "Old").Single(c => c.Kind == ChipKind.Account) is { Lit: true, Locked: true, Problem: true });
    }

    [Fact]
    public void Save_view_keeps_everything_that_is_lit()
    {
        var kept = SearchChips.WordsToSave("from:anita account:northwind", Two, viewQuery: "has:attachment", unreadOn: true, lookedEverywhere: true);
        Assert.Equal("has:attachment from:anita is:unread", kept.Words);
        Assert.Equal("A", kept.AccountId);        // into the dialog's own Account field, not into the words
        Assert.False(kept.InboxOnly);             // the list looked in every folder

        var plain = SearchChips.WordsToSave("invoice is:unread", Two, unreadOn: true);
        Assert.Equal("invoice is:unread", plain.Words);   // not twice
        Assert.Null(plain.AccountId);
        Assert.True(plain.InboxOnly);

        Assert.Equal("B", SearchChips.WordsToSave("x", Two, viewQuery: "y", viewAccountId: "B").AccountId);   // the open view's account is kept
        Assert.Equal("x account:example", SearchChips.WordsToSave("x account:example", Two).Words);           // two accounts: the words keep it
        // The Account chip alone: a view needs words, so the word stays (and the Account field is filled too).
        var alone = SearchChips.WordsToSave("account:northwind", Two);
        Assert.Equal("account:northwind", alone.Words);
        Assert.NotNull(alone.AccountId);
        Assert.False(SearchQuery.Parse(alone.Words, Two).IsEmpty);
        Assert.Equal("is:unread", SearchChips.WordsToSave("account:northwind", Two, unreadOn: true).Words);
        Assert.Equal("", SearchChips.WordsToSave("", Two).Words);
        // Inside a view of one account, a word that names another account: the view's account stays and the word
        // is kept, so the new view finds what the search found (nothing), not the other account's emails.
        var other = SearchChips.WordsToSave("invoice account:example.in", Two, viewQuery: "has:attachment", viewAccountId: "A");
        Assert.Equal("A", other.AccountId);
        Assert.Equal("has:attachment invoice account:example.in", other.Words);
        // The same account typed again inside its own view: the word goes into the Account field as before.
        var same = SearchChips.WordsToSave("invoice account:northwind", Two, viewQuery: "has:attachment", viewAccountId: "A");
        Assert.Equal("A", same.AccountId);
        Assert.Equal("has:attachment invoice", same.Words);
    }

    [Fact]
    public void On_a_chip_the_rows_own_keys_never_reach_the_mail_shortcuts()
    {
        // Delete on a chip clears the chip; it must not delete the open email. The window asks this before its mail keys.
        foreach (var key in new[] { "Delete", "Back", "Escape", "Down" }) Assert.True(SearchChips.RowTakes(key));
        foreach (var key in new[] { "J", "K", "E", "R", "Space", "Return", "Tab", "" }) Assert.False(SearchChips.RowTakes(key));
        Assert.False(SearchChips.RowTakes(null));
    }

    // ───────────────────────── the line under the row, the setting ─────────────────────────

    [Fact]
    public void The_line_under_the_row_says_where_magpie_is_looking()
    {
        Assert.Equal("Looking in every folder except Trash and Spam · on this PC · the text of an email is found once it has downloaded", SearchChips.ScopeLine(SearchChips.Scope.Everywhere, "Inbox"));
        Assert.Equal("Looking in Receipts only · on this PC · the text of an email is found once it has downloaded", SearchChips.ScopeLine(SearchChips.Scope.Folder, "Receipts"));
        Assert.Equal("Looking in the view Invoices only · on this PC · the text of an email is found once it has downloaded", SearchChips.ScopeLine(SearchChips.Scope.View, "Invoices"));
    }

    [Fact]
    public void The_row_shows_always_or_only_while_searching()
    {
        Assert.True(SearchChips.ShowsRow(FilterChipsMode.Always, false, "", false));
        Assert.False(SearchChips.ShowsRow(FilterChipsMode.WhileSearching, false, "  ", false));
        Assert.True(SearchChips.ShowsRow(FilterChipsMode.WhileSearching, true, "", false));    // the search box has the keyboard
        Assert.True(SearchChips.ShowsRow(FilterChipsMode.WhileSearching, false, "tax", false));
        Assert.True(SearchChips.ShowsRow(FilterChipsMode.WhileSearching, false, "", true));    // a saved view's chip is lit
    }

    [Fact]
    public void An_old_settings_file_shows_the_chips_always_and_an_odd_value_is_put_right()
    {
        Assert.Equal(FilterChipsMode.Always, new Appearance().FilterChips);
        var odd = new AppSettings();
        odd.Appearance.FilterChips = (FilterChipsMode)7;
        SettingsStore.Normalise(odd);
        Assert.Equal(FilterChipsMode.Always, odd.Appearance.FilterChips);
        var kept = new AppSettings();
        kept.Appearance.FilterChips = FilterChipsMode.WhileSearching;
        SettingsStore.Normalise(kept);
        Assert.Equal(FilterChipsMode.WhileSearching, kept.Appearance.FilterChips);
        Assert.Equal(new[] { "Always", "Only while searching" }, SearchChips.SettingChoices.Select(c => c.Label));
    }

    [Fact]
    public void The_words_on_screen()
    {
        Assert.Equal(new[] { "Any time", "Today", "Last 7 days", "Last 30 days", "This year", "Custom…" }, SearchChips.DateChoices.Select(c => c.Label));
        Assert.Equal(new[] { "", "today", "7d", "30d", "year", null }, SearchChips.DateChoices.Select(c => c.Word));
        Assert.Equal("Save view…", SearchChips.SaveView);
        Assert.Equal("Clear all", SearchChips.ClearAll);
        Assert.Equal("Empty the search box (Esc)", SearchChips.ClearAllTip);
        Assert.Equal("Clear this filter", SearchChips.ClearOneTip);
        Assert.Equal("Emails from", SearchChips.FromHeading);
        Assert.Equal("Emails to (To, Cc or Bcc)", SearchChips.ToHeading);
        Assert.Equal("Name or address", SearchChips.PersonHint);
        Assert.Equal("Only emails with a file attached", SearchChips.TipOf(ChipKind.Attachment));
        Assert.Equal("Only pinned emails", SearchChips.TipOf(ChipKind.Pinned));
        Assert.Equal("Only emails from a time you choose", SearchChips.TipOf(ChipKind.Date));
        Assert.Equal("Only one of your accounts", SearchChips.TipOf(ChipKind.Account));
        Assert.Equal("Show unread conversations only", SearchChips.TipOf(ChipKind.Unread));
    }

    [Fact]
    public void The_box_is_split_into_words_each_with_its_place()
    {
        const string text = " from:\"Rahul Mehta\"  tax \"second notice\" is:pinned ";
        var words = SearchWords.Split(text);
        Assert.Equal(new[] { "from", "", "", "is" }, words.Select(w => w.Key));
        Assert.Equal(new[] { "Rahul Mehta", "tax", "second notice", "pinned" }, words.Select(w => w.Value));
        Assert.Equal(new[] { "from:\"Rahul Mehta\"", "tax", "\"second notice\"", "is:pinned" }, words.Select(w => text.Substring(w.Start, w.Length)));
        Assert.Equal(new[] { false, false, true, false }, words.Select(w => w.Phrase));
        // The same words the search itself reads.
        var q = SearchQuery.Parse(text);
        Assert.Equal(new[] { "Rahul Mehta" }, q.From);
        Assert.Equal(new[] { "tax" }, q.Terms);
        Assert.Equal(new[] { "second notice" }, q.Phrases);
        Assert.True(q.Pinned);
        Assert.Empty(SearchWords.Split("   "));
        Assert.Equal("from:\"Rahul Mehta\"", SearchWords.Write("from", "Rahul Mehta"));
        Assert.Equal("from:anita", SearchWords.Write("from", "anita"));
    }
}
