using System.Text.Json;
using MailKit.Net.Imap;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 31.0.0 — drag emails onto folders, drop files on Magpie (design DF1, options a + D + E + F; queue 54, issue 63):
/// what each sidebar row does with a drop, every word of the label at the pointer, the label-only change and the
/// move out of Trash.
/// </summary>
public sealed class Release3100Tests
{
    private static readonly string[] OneAccount = { "A" };
    private static readonly string[] TwoAccounts = { "A", "B" };

    private static DragLoad Load(int n = 2, DragFrom from = DragFrom.Other, bool single = false, string[]? accounts = null) =>
        new(n, accounts ?? OneAccount, from, single);

    private static DropTarget Folder(string name = "Receipts", bool gmail = false, string account = "A", bool showing = false) =>
        new(DropRowKind.Folder, name, account, 7, gmail, showing);

    private static DropVerdict For(DropTarget t, DragLoad? l = null, bool ctrl = false, FolderDropMode mode = FolderDropMode.MoveCtrlLabel) =>
        DropRules.For(t, l ?? Load(), ctrl, mode);

    private static MailEngine Engine(TempDir dir, out long inbox, out long receipts, out long trash, AccountKind kind = AccountKind.Gmail)
    {
        var e = new MailEngine(new AppPaths(dir.Path), new FakeProtector());
        e.Settings.Current.Accounts.Add(new Account { Id = "A", Email = "me@test.local", Enabled = false, Kind = kind });
        inbox = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "INBOX", Name = "Inbox", Role = FolderRole.Inbox });
        receipts = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Receipts", Name = "Receipts" });
        trash = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "[Gmail]/Trash", Name = "Trash", Role = FolderRole.Trash });
        return e;
    }

    // ── the rules: what a row does with a drop ──

    [Fact]
    public void A_drop_on_a_folder_moves_and_the_pointer_says_so()
    {
        var v = For(Folder());
        Assert.Equal(DropAction.Move, v.Action);
        Assert.Equal("Move 2 conversations to Receipts", v.Text);
        Assert.Equal("", v.Hint);
        Assert.Equal("Move 1 conversation to Receipts", For(Folder(), Load(1)).Text);
        Assert.Equal("Move 1,200 conversations to Receipts", For(Folder(), Load(1200)).Text);
    }

    [Fact]
    public void A_gmail_label_moves_and_tells_about_ctrl_and_ctrl_adds_the_label_only()
    {
        var plain = For(Folder(gmail: true));
        Assert.Equal(DropAction.Move, plain.Action);
        Assert.Equal("Hold Ctrl to add the label and keep them here", plain.Hint);
        Assert.Equal("Move 2 conversations to Receipts\nHold Ctrl to add the label and keep them here", DropRules.PointerText(plain, 2));

        var ctrl = For(Folder(gmail: true), ctrl: true);
        Assert.Equal(DropAction.Label, ctrl.Action);
        Assert.Equal("Add the label Receipts to 2 conversations", ctrl.Text);
        Assert.Equal("", ctrl.Hint);
    }

    [Fact]
    public void Ctrl_on_a_folder_that_is_no_gmail_label_is_a_plain_move()
    {
        var v = For(Folder(), ctrl: true);
        Assert.Equal(DropAction.Move, v.Action);
        Assert.Equal("", v.Hint);
    }

    [Theory]
    [InlineData(DropRowKind.Archive, DragFrom.Other, DropAction.Archive, "Archive 2 conversations")]
    [InlineData(DropRowKind.Trash, DragFrom.Other, DropAction.Trash, "Move 2 conversations to Trash")]
    [InlineData(DropRowKind.Trash, DragFrom.Spam, DropAction.Move, "Move 2 conversations to Trash")]
    [InlineData(DropRowKind.Spam, DragFrom.Other, DropAction.Spam, "Move 2 conversations to Spam")]
    [InlineData(DropRowKind.Inbox, DragFrom.Other, DropAction.Move, "Move 2 conversations to Inbox")]
    [InlineData(DropRowKind.Inbox, DragFrom.Trash, DropAction.Move, "Move 2 conversations to Inbox")]
    [InlineData(DropRowKind.Inbox, DragFrom.Spam, DropAction.NotSpam, "Not spam: move 2 conversations to Inbox")]
    public void Archive_trash_spam_and_inbox_do_their_own_action(DropRowKind kind, DragFrom from, DropAction action, string text)
    {
        foreach (var ctrl in new[] { false, true })
            foreach (var mode in new[] { FolderDropMode.MoveCtrlLabel, FolderDropMode.AlwaysMove, FolderDropMode.Ask })
            {
                var v = DropRules.For(new DropTarget(kind, kind.ToString()), Load(from: from, accounts: TwoAccounts), ctrl, mode);
                Assert.Equal(action, v.Action);      // never asked about, Ctrl changes nothing, several accounts are fine
                Assert.Equal(text, v.Text);
                Assert.Equal("", v.Hint);
            }
    }

    [Fact]
    public void Rows_that_cannot_take_the_drop_say_why()
    {
        Assert.Equal((DropAction.None, "Emails can't be dropped here"), Said(For(new DropTarget(DropRowKind.Never, "Sent"))));
        Assert.Equal((DropAction.None, "This folder belongs to another account"), Said(For(Folder(account: "B"))));
        Assert.Equal((DropAction.None, "Pick conversations from one account at a time to move them."), Said(For(Folder(), Load(accounts: TwoAccounts))));
        Assert.Equal((DropAction.None, "Already in this folder"), Said(For(Folder(showing: true))));
        Assert.Equal((DropAction.None, "Already in this folder"), Said(For(new DropTarget(DropRowKind.Inbox, "Inbox", Showing: true))));
        Assert.Equal((DropAction.None, "Open the email and use Move — this list shows single emails"), Said(For(Folder(), Load(single: true))));
        // "Can't be dropped here" comes first: a row that never takes emails says that, whatever is dragged.
        Assert.Equal("Emails can't be dropped here", For(new DropTarget(DropRowKind.Never, "Sent"), Load(single: true, accounts: TwoAccounts)).Text);
        Assert.False(For(Folder(account: "B")).Takes);

        static (DropAction, string) Said(DropVerdict v) => (v.Action, v.Text);
    }

    [Fact]
    public void A_row_that_only_opens_and_the_setting_do_nothing_stay_quiet()
    {
        var opens = For(new DropTarget(DropRowKind.Opens, "Labels"));
        Assert.Equal((DropAction.None, ""), (opens.Action, opens.Text));
        Assert.Equal("2 conversations", DropRules.PointerText(opens, 2));      // the label keeps saying what is dragged
        foreach (var t in new[] { Folder(), Folder(gmail: true), new DropTarget(DropRowKind.Trash, "Trash"), new DropTarget(DropRowKind.Never, "Sent") })
            Assert.Same(DropVerdict.Quiet, DropRules.For(t, Load(), false, FolderDropMode.Nothing));
        Assert.Same(DropVerdict.Quiet, For(Folder(), Load(0)));
    }

    [Fact]
    public void The_other_two_settings_always_move_or_ask()
    {
        var always = For(Folder(gmail: true), ctrl: true, mode: FolderDropMode.AlwaysMove);
        Assert.Equal((DropAction.Move, ""), (always.Action, always.Hint));
        var ask = For(Folder(gmail: true), mode: FolderDropMode.Ask);
        Assert.Equal(DropAction.Ask, ask.Action);
        Assert.Equal("Move 2 conversations to Receipts", ask.Text);
        Assert.Equal("Drop to choose what to do", ask.Hint);
        Assert.Equal(new string?[] { "Move here", "Add label only", null, "Cancel" }, DropRules.AskMenu(gmailLabel: true));
        Assert.Equal(new string?[] { "Move here", null, "Cancel" }, DropRules.AskMenu(gmailLabel: false));
    }

    [Fact]
    public void Over_nothing_the_pointer_says_what_is_dragged()
    {
        Assert.Equal("1 conversation", DropRules.PointerText(null, 1));
        Assert.Equal("2 conversations", DropRules.PointerText(null, 2));
        Assert.Equal("Emails can't be dropped here", DropRules.PointerText(For(new DropTarget(DropRowKind.Never, "Drafts")), 2));
    }

    [Theory]
    [InlineData(FolderRole.Inbox, true, DropRowKind.Inbox)]
    [InlineData(FolderRole.Archive, false, DropRowKind.Archive)]
    [InlineData(FolderRole.All, true, DropRowKind.Archive)]      // Gmail's All Mail is its Archive
    [InlineData(FolderRole.All, false, DropRowKind.Never)]
    [InlineData(FolderRole.Trash, true, DropRowKind.Trash)]
    [InlineData(FolderRole.Junk, false, DropRowKind.Spam)]
    [InlineData(FolderRole.Sent, true, DropRowKind.Never)]
    [InlineData(FolderRole.Drafts, false, DropRowKind.Never)]
    [InlineData(FolderRole.Flagged, true, DropRowKind.Never)]
    [InlineData(FolderRole.Important, true, DropRowKind.Never)]
    [InlineData(FolderRole.Other, false, DropRowKind.Folder)]
    public void Each_kind_of_folder_is_the_row_the_design_says(FolderRole role, bool gmail, DropRowKind kind) =>
        Assert.Equal(kind, DropRules.KindOf(role, gmail));

    [Fact]
    public void Only_a_label_of_a_gmail_account_can_be_added_without_moving()
    {
        var gmail = new Account { Kind = AccountKind.Gmail };
        Assert.True(DropRules.IsGmailLabel(gmail, new MailFolder { Path = "Receipts" }));
        Assert.True(DropRules.IsGmailLabel(gmail, new MailFolder { Path = "Work/Clients" }));
        Assert.False(DropRules.IsGmailLabel(gmail, new MailFolder { Path = "INBOX", Role = FolderRole.Inbox }));
        Assert.False(DropRules.IsGmailLabel(gmail, new MailFolder { Path = "[Gmail]/Chats" }));
        Assert.False(DropRules.IsGmailLabel(gmail, new MailFolder { Path = "[Google Mail]/Bin", Role = FolderRole.Trash }));
        Assert.False(DropRules.IsGmailLabel(new Account { Kind = AccountKind.Imap }, new MailFolder { Path = "Receipts" }));
        Assert.False(DropRules.IsGmailLabel(null, new MailFolder { Path = "Receipts" }));
    }

    [Fact]
    public void The_words_after_a_drop_are_those_of_the_design()
    {
        Assert.Equal("Adding the label Receipts to", DropRules.AddingLabel("Receipts"));
        Assert.Equal("Added the label Receipts to 2 conversations.", DropRules.Added("Receipts", 2));
        Assert.Equal("Added the label Receipts to 1 conversation.", DropRules.Added("Receipts", 1));
        Assert.Equal("1 conversation was already in Receipts.", DropRules.AlreadyIn("Receipts", 1));
        Assert.Equal("3 conversations were already in Receipts.", DropRules.AlreadyIn("Receipts", 3));
        Assert.Equal("One dropped file could not be found.", DropRules.FilesNotFound(1));
        Assert.Equal("3 dropped files could not be found.", DropRules.FilesNotFound(3));
        Assert.Equal("Drop to start a new email with these files", DropRules.FilesStrip);
        Assert.Equal("This account has no Spam folder.", DropRules.NoSpamFolder);
        Assert.Equal(700, DropRules.OpenAfterMs);
        Assert.Equal(24, DropRules.ScrollEdge);
    }

    // ── settings ──

    [Fact]
    public void Settings_of_before_load_with_the_defaults_and_a_bad_value_is_put_right()
    {
        var old = JsonSerializer.Deserialize<AppSettings>("{}")!;
        SettingsStore.Normalise(old);
        Assert.Equal(FolderDropMode.MoveCtrlLabel, old.DragDrop.OnFolder);
        Assert.True(old.DragDrop.FilesOnWindow);

        var bad = JsonSerializer.Deserialize<AppSettings>("{\"DragDrop\":null}")!;
        SettingsStore.Normalise(bad);
        Assert.NotNull(bad.DragDrop);

        var odd = new AppSettings { DragDrop = new DragDropSettings { OnFolder = (FolderDropMode)99, FilesOnWindow = false } };
        SettingsStore.Normalise(odd);
        Assert.Equal(FolderDropMode.MoveCtrlLabel, odd.DragDrop.OnFolder);
        Assert.False(odd.DragDrop.FilesOnWindow);
    }

    [Fact]
    public void The_four_choices_are_named_as_in_the_design()
    {
        Assert.Equal(new[]
        {
            "Move it — hold Ctrl to add a Gmail label only", "Always move it", "Ask what to do", "Do nothing",
        }, DropRules.Choices.Select(c => c.Name));
        Assert.Equal(Enum.GetValues<FolderDropMode>(), DropRules.Choices.Select(c => c.Mode));
        Assert.Equal("Dropping an email on a folder", DropRules.OnFolderName);
        Assert.Equal("Drop files on Magpie to start a new email", DropRules.FilesName);
        Assert.Equal("Move to folder…", DropRules.MoveCommand);
        Assert.Equal("Dragging and dropping settings", DropRules.SettingsCommand);
    }

    // ── the label only ──

    [Fact]
    public void The_new_queued_change_is_the_last_kind_so_older_numbers_keep_their_meaning()
    {
        Assert.Equal(7, (int)PendingOpKind.Copy);
        Assert.Equal(6, (int)PendingOpKind.EmptyFolder);
        Assert.Equal(PendingOpKind.Copy, Enum.GetValues<PendingOpKind>().Max());
    }

    [Fact]
    public void Add_label_queues_one_change_for_each_email_and_leaves_the_emails_where_they_are()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out var receipts, out _);
        e.Store.InsertMessages(new[]
        {
            Rows.Make("A", inbox, "t", messageId: "one@x"),
            Rows.Make("A", inbox, "t", messageId: "two@x"),
        });
        var label = e.Folders("A").Single(f => f.Id == receipts);

        Assert.Equal(2, e.AddLabel("A", "t", new[] { inbox }, label));

        var ops = e.Store.GetPendingOps("A");
        Assert.Equal(2, ops.Count);
        Assert.All(ops, o => Assert.Equal((PendingOpKind.Copy, receipts, inbox), (o.Kind, o.Arg, o.FolderId)));
        Assert.Equal(2, e.Store.GetThreadCopies("A", "t").Count(m => m.FolderId == inbox));      // nothing left the Inbox
        Assert.Empty(e.Store.PendingRemovals("A"));                                               // and nothing is hidden as "about to go"
    }

    [Fact]
    public void Add_label_skips_an_email_that_is_in_the_label_or_has_the_change_waiting()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out var receipts, out _);
        e.Store.InsertMessages(new[]
        {
            Rows.Make("A", inbox, "t", messageId: "one@x"),
            Rows.Make("A", receipts, "t", messageId: "one@x"),      // already has the label
            Rows.Make("A", inbox, "t", messageId: "two@x"),
        });
        var label = e.Folders("A").Single(f => f.Id == receipts);

        Assert.Equal(1, e.AddLabel("A", "t", new[] { inbox }, label));
        Assert.Equal("two@x", Assert.Single(e.Store.GetPendingOps("A")).MessageId);
        Assert.Equal(0, e.AddLabel("A", "t", new[] { inbox }, label));      // a second time: nothing new
        Assert.Single(e.Store.GetPendingOps("A"));
    }

    [Fact]
    public void An_archived_gmail_email_dropped_on_inbox_or_a_label_gets_that_label_instead_of_a_move()
    {
        var gmail = new Account { Kind = AccountKind.Gmail };
        Assert.True(DropRules.LabelsInsteadOfMoving(gmail, new MailFolder { Path = "Receipts" }));
        Assert.True(DropRules.LabelsInsteadOfMoving(gmail, new MailFolder { Path = "INBOX", Role = FolderRole.Inbox }));
        Assert.False(DropRules.LabelsInsteadOfMoving(gmail, new MailFolder { Path = "[Gmail]/Trash", Role = FolderRole.Trash }));
        Assert.False(DropRules.LabelsInsteadOfMoving(gmail, new MailFolder { Path = "[Gmail]/Spam", Role = FolderRole.Junk }));
        Assert.False(DropRules.LabelsInsteadOfMoving(new Account { Kind = AccountKind.Imap }, new MailFolder { Path = "INBOX", Role = FolderRole.Inbox }));
        Assert.False(DropRules.LabelsInsteadOfMoving(null, new MailFolder { Path = "INBOX", Role = FolderRole.Inbox }));

        // The drop itself: nothing to move (the email is only in All Mail), so its copy there is given Inbox.
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out _, out _);
        var all = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "[Gmail]/All Mail", Name = "All Mail", Role = FolderRole.All });
        e.Store.InsertMessages(new[] { Rows.Make("A", all, "archived", messageId: "a@x") });
        var box = e.Folders("A").Single(f => f.Id == inbox);
        Assert.Equal(0, e.MoveDropped("A", "archived", new[] { inbox }, box, out var there));
        Assert.Equal(0, there);
        Assert.Equal(1, e.AddLabel("A", "archived", new[] { all }, box));
        var op = Assert.Single(e.Store.GetPendingOps("A"));
        Assert.Equal((PendingOpKind.Copy, all, inbox), (op.Kind, op.FolderId, op.Arg));
        Assert.Single(e.Store.GetThreadCopies("A", "archived"));   // it stays in All Mail
        Assert.Equal(0, e.AddLabel("A", "archived", new[] { all }, box));   // a second drop: already waiting
    }

    [Fact]
    public void In_an_archived_conversation_each_email_gets_the_label_by_itself()
    {
        // Two archived emails, one of them in the label already: a drop found by a search gives the other one the label.
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out _, out _);
        var all = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "[Gmail]/All Mail", Name = "All Mail", Role = FolderRole.All });
        var labelId = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Receipts", Name = "Receipts" });
        e.Store.InsertMessages(new[]
        {
            Rows.Make("A", all, "two", messageId: "one@x"), Rows.Make("A", all, "two", messageId: "two@x"),
            Rows.Make("A", labelId, "two", messageId: "one@x"),
        });
        var label = e.Folders("A").Single(f => f.Id == labelId);
        Assert.Equal(1, e.AddLabel("A", "two", new[] { inbox }, label));
        var op = Assert.Single(e.Store.GetPendingOps("A"));
        Assert.Equal((PendingOpKind.Copy, all, labelId), (op.Kind, op.FolderId, op.Arg));
        Assert.Contains("two@x", op.MessageId);
        Assert.Equal(0, e.AddLabel("A", "two", new[] { inbox }, label));   // now both have it, or have it waiting
    }

    [Fact]
    public void A_drop_never_deletes_for_good()
    {
        foreach (var ctrl in new[] { false, true })
            foreach (var mode in new[] { FolderDropMode.MoveCtrlLabel, FolderDropMode.AlwaysMove, FolderDropMode.Ask })
            {
                // From the Trash list — also while a search in it shows the row as not the one on screen.
                var back = DropRules.For(new DropTarget(DropRowKind.Trash, "Trash", Showing: false), Load(from: DragFrom.Trash), ctrl, mode);
                Assert.Equal((DropAction.None, DropRules.AlreadyHere), (back.Action, back.Text));
                var spam = DropRules.For(new DropTarget(DropRowKind.Spam, "Spam", Showing: false), Load(from: DragFrom.Spam), ctrl, mode);
                Assert.Equal((DropAction.None, DropRules.AlreadyHere), (spam.Action, spam.Text));
                // An account with no Trash folder: there Delete removes the email for good, so the drop is refused.
                var none = DropRules.For(new DropTarget(DropRowKind.Trash, "Trash"), new DragLoad(2, OneAccount, NoTrash: true), ctrl, mode);
                Assert.Equal((DropAction.None, "This account has no Trash folder — use Delete on the email instead"), (none.Action, none.Text));
                Assert.False(none.Takes);
                var fromSpam = DropRules.For(new DropTarget(DropRowKind.Trash, "Trash"), new DragLoad(2, OneAccount, DragFrom.Spam, NoTrash: true), ctrl, mode);
                Assert.Equal(DropAction.None, fromSpam.Action);
            }
        // Outside the Trash and Spam lists a drop never takes a copy out of Trash or Spam (Pinned and tag lists name every folder).
        var folders = new[]
        {
            new MailFolder { Id = 1, Role = FolderRole.Inbox }, new MailFolder { Id = 2 },
            new MailFolder { Id = 3, Role = FolderRole.Trash }, new MailFolder { Id = 4, Role = FolderRole.Junk },
        };
        Assert.Equal(new long[] { 1, 2 }, DropRules.SourceFolders(folders, fromBinList: false));
        Assert.Equal(new long[] { 1, 2, 3, 4 }, DropRules.SourceFolders(folders, fromBinList: true));
        // An archived conversation a search listed is only in All Mail: a drop on Trash or Spam takes it from there.
        var withAll = folders.Append(new MailFolder { Id = 5, Role = FolderRole.All }).ToList();
        var archived = new[] { Rows.Make("A", 5, "t", messageId: "one@x") };
        Assert.Equal(new long[] { 5 }, DropRules.BinSource(archived, new List<long> { 1, 2 }, withAll));
        Assert.Equal(new long[] { 1, 2 }, DropRules.BinSource(new[] { Rows.Make("A", 2, "t", messageId: "two@x") }, new List<long> { 1, 2 }, withAll));
        Assert.Equal(new long[] { 1, 2 }, DropRules.BinSource(archived, new List<long> { 1, 2 }, folders));   // no All Mail: nothing else is touched
        // Other rows are not touched by the missing Trash folder.
        Assert.Equal(DropAction.Archive, DropRules.For(new DropTarget(DropRowKind.Archive, "Archive"), new DragLoad(2, OneAccount, NoTrash: true), false, FolderDropMode.MoveCtrlLabel).Action);
        Assert.Equal(DropAction.Move, DropRules.For(new DropTarget(DropRowKind.Trash, "Trash"), Load(from: DragFrom.Spam), false, FolderDropMode.MoveCtrlLabel).Action);
    }

    [Fact]
    public void Add_label_reaches_an_email_listed_from_elsewhere_but_never_one_in_trash()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out var receipts, out var trash);
        var all = e.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "[Gmail]/All Mail", Name = "All Mail", Role = FolderRole.All });
        e.Store.InsertMessages(new[]
        {
            Rows.Make("A", all, "archived", messageId: "a@x"),
            Rows.Make("A", trash, "binned", messageId: "b@x"),
        });
        var label = e.Folders("A").Single(f => f.Id == receipts);

        Assert.Equal(1, e.AddLabel("A", "archived", new[] { inbox }, label));      // not in the Inbox: its copy in All Mail gets the label
        Assert.Equal(all, Assert.Single(e.Store.GetPendingOps("A")).FolderId);
        Assert.Equal(0, e.AddLabel("A", "binned", new[] { inbox }, label));
        Assert.Equal(0, e.AddLabel("A", "archived", new[] { inbox }, new MailFolder { Id = 99, AccountId = "B", Path = "X", Name = "X" }));
    }

    [Fact]
    public void A_server_that_speaks_gmails_extensions_gets_the_label_and_any_other_a_copy()
    {
        Assert.True(AccountSync.UsesGmailLabels(ImapCapabilities.IMAP4rev1 | ImapCapabilities.GMailExt1));
        Assert.False(AccountSync.UsesGmailLabels(ImapCapabilities.IMAP4rev1 | ImapCapabilities.Move | ImapCapabilities.UidPlus));
    }

    // ── a move made by a drop ──

    [Fact]
    public void A_dropped_move_skips_what_is_already_in_the_folder_and_says_how_many()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out var receipts, out _);
        e.Store.InsertMessages(new[]
        {
            Rows.Make("A", inbox, "t", messageId: "one@x"),
            Rows.Make("A", receipts, "t", messageId: "one@x"),
            Rows.Make("A", inbox, "t", messageId: "two@x"),
            Rows.Make("A", receipts, "there", messageId: "three@x"),
        });
        var dest = e.Folders("A").Single(f => f.Id == receipts);

        Assert.Equal(1, e.MoveDropped("A", "t", new[] { inbox }, dest, out var already));
        Assert.Equal(1, already);
        var move = Assert.Single(e.Store.GetPendingOps("A"));
        Assert.Equal((PendingOpKind.Move, receipts, "two@x"), (move.Kind, move.Arg, move.MessageId));
        Assert.Equal("one@x", Assert.Single(e.Store.GetThreadCopies("A", "t"), m => m.FolderId == inbox).MessageId);      // left alone

        Assert.Equal(0, e.MoveDropped("A", "there", new[] { inbox }, dest, out already));      // only in the folder it was dropped on
        Assert.Equal(1, already);
        Assert.Single(e.Store.GetPendingOps("A"));
    }

    [Fact]
    public void An_email_moved_out_of_trash_is_kept_from_the_rule_that_put_it_there()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out _, out var receipts, out var trash);
        var row = Rows.Make("A", trash, "t", from: "offers@shop.test", messageId: "old@shop");
        var stays = Rows.Make("A", trash, "other", from: "offers@shop.test", messageId: "other@shop");
        e.Store.InsertMessages(new[] { row, stays });
        e.Store.RecordTrashed(new[] { row, stays }, DateTimeOffset.Now, _ => ("r1", "Rule: offers@shop.test after 30 days"));
        Assert.False(e.Store.IsKeptRestored("A", "old@shop"));
        var dest = e.Folders("A").Single(f => f.Id == receipts);

        e.MoveTo("A", "t", new[] { trash }, dest);

        Assert.True(e.Store.IsKeptRestored("A", "old@shop"));                   // the rule leaves it alone from now on
        Assert.Empty(e.Store.TrashNotes("A", new[] { "old@shop" }));           // and it is no longer "auto-deleted"
        Assert.False(e.Store.IsKeptRestored("A", "other@shop"));
        Assert.Single(e.Store.TrashNotes("A", new[] { "other@shop" }));
    }

    [Fact]
    public void A_drop_out_of_trash_is_kept_from_the_rule_too_and_a_move_into_trash_is_not()
    {
        using var dir = new TempDir();
        using var e = Engine(dir, out var inbox, out var receipts, out var trash);
        var binned = Rows.Make("A", trash, "t", from: "offers@shop.test", messageId: "old@shop");
        e.Store.InsertMessages(new[] { binned, Rows.Make("A", inbox, "fresh", messageId: "fresh@x") });
        e.Store.RecordTrashed(new[] { binned }, DateTimeOffset.Now, _ => ("r1", "Rule: offers@shop.test after 30 days"));

        Assert.Equal(1, e.MoveDropped("A", "t", new[] { trash }, e.Folders("A").Single(f => f.Id == receipts), out _));
        Assert.True(e.Store.IsKeptRestored("A", "old@shop"));

        e.MoveTo("A", "fresh", new[] { inbox }, e.Folders("A").Single(f => f.Id == trash));
        Assert.False(e.Store.IsKeptRestored("A", "fresh@x"));
    }

    // ── the reading pane's page ──

    [Fact]
    public void The_reading_panes_script_never_lets_a_dropped_file_open_and_hands_it_over_only_when_asked()
    {
        var js = DropRules.ReaderScript;
        Assert.Contains("preventDefault", js);
        Assert.Contains("'dropFiles'", js);
        Assert.Contains("__magpieFiles", js);
        Assert.Contains("IFRAME", js);      // emails are shown in frames of their own: those are covered too
        Assert.Equal("window.__magpieFiles=true;", DropRules.ReaderSwitch(true));
        Assert.Equal("window.__magpieFiles=false;", DropRules.ReaderSwitch(false));
    }
}
