using System.Xml.Linq;
using Magpie.Core.Models;
using Magpie.Core.Notify;
using Magpie.Core.Settings;
using Magpie.Core.Storage;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 32.0.0 — buttons on the new-mail notification (design NB1, Q55-a with way A; queue 55, issue 64): which
/// notifications a round of mail gives, the text handed to Windows, the one-time links, and the rules between a
/// pressed button and the engine — above all that Delete never gets a Trash or Spam folder.
/// </summary>
public sealed class Release3200Tests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static MessageRow Mail(int n, string account = "A", string preview = "Are you free at 1?") => new()
    {
        AccountId = account, FolderId = 1, Uid = n, MessageId = "m" + n + "@x", ThreadKey = "t" + n, FromName = "Anita Rao",
        FromAddress = "anita@example.test", Subject = "Lunch " + n, Preview = preview, Date = Now.AddMinutes(n), SortDate = Now.AddMinutes(n),
    };

    private static IReadOnlyList<Notice> Plan(int count, NotifyButtons buttons = NotifyButtons.ArchiveDeleteReply, bool sound = true,
        bool trash = true, string account = "") =>
        NoticePlan.For(Enumerable.Range(1, count).Select(n => Mail(n)).ToList(), buttons, sound, _ => trash, _ => account);

    // ───────────────────────── the plan ─────────────────────────

    [Fact]
    public void One_email_gets_one_notification_with_sender_subject_and_first_words()
    {
        var n = Assert.Single(Plan(1));
        Assert.False(n.Summary);
        Assert.Equal("Anita Rao", n.Title);
        Assert.Equal(new[] { "Lunch 1", "Are you free at 1?" }, n.Lines);
        Assert.Equal(new[] { NoticeAction.Archive, NoticeAction.Delete, NoticeAction.Reply }, n.Buttons);
        Assert.Equal("", n.AccountLine);
        Assert.True(n.Sound);
    }

    [Fact]
    public void Up_to_three_emails_get_one_each_and_the_newest_is_shown_last_so_it_ends_on_top()
    {
        var list = Plan(3);
        Assert.Equal(3, list.Count);
        Assert.Equal(new[] { "Lunch 1", "Lunch 2", "Lunch 3" }, list.Select(n => n.Lines[0]));
        Assert.Equal(new[] { false, false, true }, list.Select(n => n.Sound));   // one sound for the round
    }

    [Theory]
    [InlineData(4)]
    [InlineData(12)]
    public void Four_or_more_get_one_summary_with_two_buttons(int count)
    {
        var n = Assert.Single(Plan(count));
        Assert.True(n.Summary);
        Assert.Equal(count + " new emails", n.Title);
        Assert.Equal(3, n.Lines.Count);
        Assert.Equal("Anita Rao: Lunch " + count, n.Lines[0]);   // the newest first
        Assert.Equal(new[] { NoticeAction.OpenInbox, NoticeAction.MarkAllRead }, n.Buttons);
        Assert.Equal(count, n.Rows.Count);
    }

    [Fact]
    public void The_second_choice_has_mark_read_and_no_reply()
    {
        Assert.Equal(new[] { NoticeAction.MarkRead, NoticeAction.Archive, NoticeAction.Delete }, Plan(1, NotifyButtons.MarkReadArchiveDelete)[0].Buttons);
    }

    [Fact]
    public void No_buttons_means_no_notification_of_this_kind_at_all()
    {
        Assert.Empty(Plan(2, NotifyButtons.None));
        Assert.Empty(NoticePlan.For(Array.Empty<MessageRow>(), NotifyButtons.ArchiveDeleteReply, true, _ => true, _ => ""));
    }

    [Fact]
    public void An_account_without_a_trash_folder_gets_no_delete_button()
    {
        Assert.Equal(new[] { NoticeAction.Archive, NoticeAction.Reply }, Plan(1, trash: false)[0].Buttons);
        Assert.Equal(new[] { NoticeAction.MarkRead, NoticeAction.Archive }, Plan(1, NotifyButtons.MarkReadArchiveDelete, trash: false)[0].Buttons);
    }

    [Fact]
    public void An_email_whose_text_is_not_here_yet_has_no_third_line()
    {
        var n = NoticePlan.For(new[] { Mail(1, preview: "") }, NotifyButtons.ArchiveDeleteReply, false, _ => true, _ => "me@example.test")[0];
        Assert.Equal(new[] { "Lunch 1" }, n.Lines);
        Assert.Equal("me@example.test", n.AccountLine);
        Assert.False(n.Sound);
    }

    [Fact]
    public void The_first_words_are_one_line_and_not_too_long()
    {
        Assert.Equal("a b c", NoticeText.Preview(" a\r\n b\t c "));
        var cut = NoticeText.Preview(new string('x', 400));
        Assert.Equal(NoticeText.MaxPreview, cut.Length);
        Assert.EndsWith("…", cut);
        Assert.Equal("", NoticeText.Preview(null!));
    }

    [Fact]
    public void The_words()
    {
        Assert.Equal(new[] { "Archive · Delete · Reply", "Mark read · Archive · Delete", "No buttons (as before)" }, NoticeText.Choices);
        Assert.Equal(Enum.GetValues<NotifyButtons>().Length, NoticeText.Choices.Length);
        Assert.Equal("Buttons on the notification", NoticeText.SettingName);
        Assert.Equal("Act on a new email from its notification, without opening Magpie. Delete moves it to Trash.", NoticeText.SettingHelp);
        Assert.Equal("That was the test notification. Nothing was changed.", NoticeText.TestNote);
        Assert.Equal("That email is no longer in the Inbox.", NoticeText.NotInInbox);
        Assert.Equal("Couldn't archive \"Lunch\"", NoticeText.CouldNot(NoticeAction.Archive, "Lunch"));
        Assert.Equal("Couldn't delete \"Lunch\"", NoticeText.CouldNot(NoticeAction.Delete, "Lunch"));
        Assert.Equal("Open Magpie", NoticeText.Of(NoticeAction.OpenInbox));
        Assert.Equal("Mark all read", NoticeText.Of(NoticeAction.MarkAllRead));
    }

    // ───────────────────────── what Windows is handed ─────────────────────────

    [Fact]
    public void The_notification_text_has_the_lines_the_buttons_and_only_links_with_the_code()
    {
        var code = NoticeLink.NewCode();
        var xml = XDocument.Parse(NoticeXml.Build(Plan(1, account: "me@example.test")[0], code));
        var toast = xml.Root!;
        Assert.Equal("protocol", toast.Attribute("activationType")!.Value);
        Assert.Equal("magpie-mail:open/" + code, toast.Attribute("launch")!.Value);
        var texts = toast.Descendants("text").ToList();
        Assert.Equal(new[] { "Anita Rao", "Lunch 1", "Are you free at 1?", "me@example.test" }, texts.Select(t => t.Value));
        Assert.Equal("attribution", texts[3].Attribute("placement")!.Value);
        var actions = toast.Descendants("action").ToList();
        Assert.Equal(new[] { "Archive", "Delete", "Reply" }, actions.Select(a => a.Attribute("content")!.Value));
        Assert.Equal(new[] { "archive", "delete", "reply" }.Select(a => "magpie-mail:" + a + "/" + code), actions.Select(a => a.Attribute("arguments")!.Value));
        Assert.All(actions, a => Assert.Equal("protocol", a.Attribute("activationType")!.Value));
        Assert.Equal("ms-winsoundevent:Notification.Mail", toast.Element("audio")!.Attribute("src")!.Value);
        // Privacy: nothing of the email's ids is in a link.
        Assert.DoesNotContain("m1@x", xml.ToString());
        Assert.DoesNotContain("t1", string.Concat(actions.Select(a => a.Attribute("arguments")!.Value)));
    }

    [Fact]
    public void Sound_off_is_a_silent_notification_and_a_summary_opens_the_inbox()
    {
        var xml = XDocument.Parse(NoticeXml.Build(Plan(5, sound: false)[0], "c0de"));
        Assert.Equal("true", xml.Root!.Element("audio")!.Attribute("silent")!.Value);
        Assert.Equal("magpie-mail:inbox/c0de", xml.Root.Attribute("launch")!.Value);
        Assert.Equal(new[] { "Open Magpie", "Mark all read" }, xml.Root.Descendants("action").Select(a => a.Attribute("content")!.Value));
    }

    [Fact]
    public void Odd_characters_in_a_subject_cannot_break_the_text_handed_to_windows()
    {
        var row = Mail(1);
        row.Subject = "<b>\"5 > 3\" & 'so' on\u0001\u0000\r\nnext</b>";
        row.FromName = "A <a@b> & \"C\"";
        var notice = NoticePlan.For(new[] { row }, NotifyButtons.ArchiveDeleteReply, true, _ => true, _ => "")[0];
        var xml = XDocument.Parse(NoticeXml.Build(notice, NoticeLink.NewCode()));
        var texts = xml.Root!.Descendants("text").Select(t => t.Value).ToList();
        Assert.Equal("A <a@b> & \"C\"", texts[0]);
        Assert.Equal("<b>\"5 > 3\" & 'so' on  next</b>", texts[1]);
    }

    [Fact]
    public void Emoji_and_rarer_letters_of_a_name_stay_in_the_text_and_half_a_pair_is_left_out()
    {
        var row = Mail(1);
        row.Subject = "Launch \U0001F680 — \U00020BB7田";
        row.FromName = "\U00020BB7田 \uD83D broken \uDE80 halves \uD83D";
        var notice = NoticePlan.For(new[] { row }, NotifyButtons.ArchiveDeleteReply, true, _ => true, _ => "")[0];
        var xml = XDocument.Parse(NoticeXml.Build(notice, NoticeLink.NewCode()));
        var texts = xml.Root!.Descendants("text").Select(t => t.Value).ToList();
        Assert.Equal("\U00020BB7田  broken  halves ", texts[0]);
        Assert.Equal("Launch \U0001F680 — \U00020BB7田", texts[1]);
        Assert.Equal("a\U0001F680b", NoticeXml.Esc("a\U0001F680b"));
        Assert.Equal("ab", NoticeXml.Esc("a\uDE80\uD83Db"));   // the two halves the wrong way round
    }

    [Fact]
    public void The_test_notification_has_the_chosen_buttons_and_the_test_code()
    {
        var notice = NoticePlan.Test(NotifyButtons.MarkReadArchiveDelete, sound: false);
        Assert.Equal("Anita Rao (test)", notice.Title);
        Assert.Equal(new[] { "Lunch on Friday? — this is how a new email is announced." }, notice.Lines);
        Assert.Equal(new[] { NoticeAction.MarkRead, NoticeAction.Archive, NoticeAction.Delete }, notice.Buttons);
        Assert.Empty(notice.Rows);
        Assert.Contains("magpie-mail:archive/test", NoticeXml.Build(notice, NoticeLink.TestCode));
    }

    // ───────────────────────── the links ─────────────────────────

    [Fact]
    public void A_link_made_is_read_back()
    {
        var code = NoticeLink.NewCode();
        Assert.Equal(32, code.Length);
        Assert.NotEqual(code, NoticeLink.NewCode());
        foreach (var action in Enum.GetValues<NoticeAction>())
            Assert.Equal((code, action), NoticeLink.TryParse(NoticeLink.Make(code, action)));
        Assert.Equal((code, NoticeAction.Archive), NoticeLink.TryParse("\"MAGPIE-MAIL://Archive/" + code.ToUpperInvariant() + "/\""));
        Assert.Equal((NoticeLink.TestCode, NoticeAction.Delete), NoticeLink.TryParse("magpie-mail:delete/test"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("mailto:someone@example.test")]
    [InlineData("magpie-mail:")]
    [InlineData("magpie-mail:archive")]
    [InlineData("magpie-mail:archive/")]
    [InlineData("magpie-mail:archive/short")]
    [InlineData("magpie-mail:archive/zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    [InlineData("magpie-mail:empty/0123456789abcdef0123456789abcdef")]
    [InlineData("magpie-mail:archive/0123456789abcdef0123456789abcdef/INBOX")]
    [InlineData("magpie-mail:archive/0123456789abcdef0123456789abcdef?folder=Trash")]
    [InlineData("--send-with-magpie")]
    public void Anything_that_is_not_exactly_one_of_magpies_links_is_refused(string argument)
    {
        Assert.Null(NoticeLink.TryParse(argument));
        Assert.Null(NoticeLink.TryParse(null));
    }

    [Fact]
    public void Archive_delete_and_mark_read_start_quietly_open_and_reply_do_not()
    {
        var code = NoticeLink.NewCode();
        string[] Args(NoticeAction a) => new[] { NoticeLink.Make(code, a) };
        Assert.True(NoticeLink.IsQuiet(Args(NoticeAction.Archive)));
        Assert.True(NoticeLink.IsQuiet(Args(NoticeAction.Delete)));
        Assert.True(NoticeLink.IsQuiet(Args(NoticeAction.MarkRead)));
        Assert.True(NoticeLink.IsQuiet(Args(NoticeAction.MarkAllRead)));
        Assert.False(NoticeLink.IsQuiet(Args(NoticeAction.Open)));
        Assert.False(NoticeLink.IsQuiet(Args(NoticeAction.Reply)));
        Assert.False(NoticeLink.IsQuiet(Args(NoticeAction.OpenInbox)));
        Assert.False(NoticeLink.IsQuiet(new[] { "--tray" }));
        Assert.False(NoticeLink.IsQuiet(Array.Empty<string>()));
        Assert.Equal((code, NoticeAction.Reply), NoticeLink.In(new[] { "--activate", NoticeLink.Make(code, NoticeAction.Reply) }));
    }

    // ───────────────────────── a press ─────────────────────────

    private sealed class Box : IDisposable
    {
        public readonly TempDir Dir = new();
        public readonly MailStore Store;
        public readonly long Inbox, Trash, Spam, Archive;
        public Account? Account = new() { Id = "A", Email = "me@example.test" };

        public Box(bool withTrash = true)
        {
            (Store, Inbox, _) = Rows.NewStore(Dir);
            if (withTrash) Trash = Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Trash", Name = "Trash", Role = FolderRole.Trash });
            Spam = Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Spam", Name = "Spam", Role = FolderRole.Junk });
            Archive = Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Archive", Name = "Archive", Role = FolderRole.Archive });
        }

        public MessageRow Add(string thread, long folder, bool read = false)
        {
            var row = Rows.Make("A", folder, thread, subject: "Lunch on Friday?");
            if (read) row.Flags |= MessageFlags.Seen;
            Store.InsertMessages(new[] { row });
            return Store.GetThreadCopies("A", thread).First(m => m.FolderId == folder);
        }

        public string Notice(params MessageRow[] rows)
        {
            var code = NoticeLink.NewCode();
            Store.AddNotice(code, "tag-" + code[..6], rows, Now);
            return code;
        }

        public NoticeOutcome Press(string code, NoticeAction action, DateTimeOffset? at = null) =>
            NoticeActions.Resolve(Store, id => Account?.Id == id ? Account : null, code, action, at ?? Now.AddMinutes(1));

        public void Dispose() => Dir.Dispose();
    }

    [Fact]
    public void Archive_and_delete_get_the_inbox_and_never_trash_or_spam()
    {
        using var b = new Box();
        var row = b.Add("t1", b.Inbox);
        b.Add("t1", b.Trash);   // another copy of the conversation sits in Trash
        b.Add("t1", b.Spam);

        var archive = b.Press(b.Notice(row), NoticeAction.Archive);
        Assert.Equal(NoticeDo.Archive, archive.Do);
        Assert.Equal(new[] { b.Inbox }, archive.Folders);
        Assert.Equal("Lunch on Friday?", archive.Subject);

        var delete = b.Press(b.Notice(row), NoticeAction.Delete);
        Assert.Equal(NoticeDo.Trash, delete.Do);
        Assert.Equal(new[] { b.Inbox }, delete.Folders);
        Assert.DoesNotContain(b.Trash, delete.Folders!);
        Assert.DoesNotContain(b.Spam, delete.Folders!);
        Assert.Equal(("A", "t1"), (delete.AccountId, delete.ThreadKey));
    }

    [Fact]
    public void Reply_answers_the_email_the_notification_was_about_not_a_later_one()
    {
        using var b = new Box();
        var first = Rows.Make("A", b.Inbox, "t1", subject: "Lunch on Friday?", messageId: "first@x", date: Now.AddMinutes(-10));
        var later = Rows.Make("A", b.Inbox, "t1", subject: "Re: Lunch on Friday?", messageId: "later@x", date: Now.AddMinutes(-2));
        b.Store.InsertMessages(new[] { first, later });
        var copies = b.Store.GetThreadCopies("A", "t1");
        var told = copies.Single(m => m.MessageId.Contains("first@x"));

        var reply = b.Press(b.Notice(told), NoticeAction.Reply);
        Assert.Equal(NoticeDo.Reply, reply.Do);
        Assert.Contains("first@x", reply.MessageId);
        Assert.Contains("first@x", NoticeActions.ReplyTo(copies, new[] { b.Inbox }, reply.MessageId)!.MessageId);

        // That email has left the Inbox, or the notification names none: the newest one in the Inbox.
        Assert.Contains("later@x", NoticeActions.ReplyTo(copies, new[] { b.Inbox }, "<gone@x>")!.MessageId);
        Assert.Contains("later@x", NoticeActions.ReplyTo(copies, new[] { b.Inbox }, "")!.MessageId);
        Assert.Null(NoticeActions.ReplyTo(copies, new[] { b.Trash }, reply.MessageId));   // nothing of it in the Inbox
    }

    [Fact]
    public void A_code_works_once()
    {
        using var b = new Box();
        var code = b.Notice(b.Add("t1", b.Inbox));
        Assert.Equal(NoticeDo.Archive, b.Press(code, NoticeAction.Archive).Do);
        var again = b.Press(code, NoticeAction.Delete);
        Assert.Equal(NoticeDo.Nothing, again.Do);
        Assert.Equal("", again.Say);
        Assert.Empty(b.Store.OutstandingNotices());
    }

    [Fact]
    public void An_unknown_code_or_one_older_than_three_days_does_nothing()
    {
        using var b = new Box();
        var row = b.Add("t1", b.Inbox);
        Assert.Equal(NoticeDo.Nothing, b.Press(NoticeLink.NewCode(), NoticeAction.Delete).Do);
        var old = b.Notice(row);
        Assert.Equal(NoticeDo.Nothing, b.Press(old, NoticeAction.Delete, Now.AddDays(3).AddMinutes(1)).Do);
        var fresh = b.Notice(row);
        Assert.Equal(NoticeDo.Trash, b.Press(fresh, NoticeAction.Delete, Now.AddDays(3).AddMinutes(-1)).Do);
    }

    [Fact]
    public void The_test_code_changes_nothing_and_says_so()
    {
        using var b = new Box();
        b.Add("t1", b.Inbox);
        foreach (var action in Enum.GetValues<NoticeAction>())
        {
            var o = b.Press(NoticeLink.TestCode, action);
            Assert.Equal(NoticeDo.Nothing, o.Do);
            Assert.Equal(NoticeText.TestNote, o.Say);
        }
    }

    [Fact]
    public void An_email_that_left_the_inbox_is_not_touched()
    {
        using var b = new Box();
        var inTrash = b.Add("gone", b.Trash);   // deleted meanwhile: its only copy is in Trash
        foreach (var action in new[] { NoticeAction.Archive, NoticeAction.Delete, NoticeAction.Reply, NoticeAction.MarkRead })
        {
            var o = b.Press(b.Notice(inTrash), action);
            Assert.Equal(NoticeDo.Nothing, o.Do);
            Assert.Equal(NoticeText.NotInInbox, o.Say);
            Assert.Null(o.Folders);
        }
        // A click on the notification itself still opens the conversation where it is.
        Assert.Equal(NoticeDo.Open, b.Press(b.Notice(inTrash), NoticeAction.Open).Do);
        var nowhere = new MessageRow { AccountId = "A", ThreadKey = "never", MessageId = "n@x" };
        Assert.Equal(NoticeText.NotInInbox, b.Press(b.Notice(nowhere), NoticeAction.Open).Say);
    }

    [Fact]
    public void A_removed_account_does_nothing()
    {
        using var b = new Box();
        var code = b.Notice(b.Add("t1", b.Inbox));
        b.Account = null;
        var o = b.Press(code, NoticeAction.Delete);
        Assert.Equal(NoticeDo.Nothing, o.Do);
        Assert.Equal(NoticeText.AccountGone, o.Say);
    }

    [Fact]
    public void Without_a_trash_folder_delete_does_nothing_because_it_would_be_for_good()
    {
        using var b = new Box(withTrash: false);
        var row = b.Add("t1", b.Inbox);
        Assert.Equal(NoticeDo.Nothing, b.Press(b.Notice(row), NoticeAction.Delete).Do);
        Assert.Equal(NoticeDo.Archive, b.Press(b.Notice(row), NoticeAction.Archive).Do);
    }

    [Fact]
    public void Mark_read_only_for_an_unread_email_and_reply_opens_the_reply()
    {
        using var b = new Box();
        var unread = b.Add("t1", b.Inbox);
        var read = b.Add("t2", b.Inbox, read: true);
        Assert.Equal(NoticeDo.MarkRead, b.Press(b.Notice(unread), NoticeAction.MarkRead).Do);
        Assert.Equal(NoticeDo.Nothing, b.Press(b.Notice(read), NoticeAction.MarkRead).Do);
        Assert.Equal(NoticeDo.Archive, b.Press(b.Notice(read), NoticeAction.Archive).Do);   // read or not, Archive works
        var reply = b.Press(b.Notice(unread), NoticeAction.Reply);
        Assert.Equal((NoticeDo.Reply, "A", "t1"), (reply.Do, reply.AccountId, reply.ThreadKey));
    }

    [Fact]
    public void The_summary_opens_the_inbox_or_marks_only_its_own_emails_read()
    {
        using var b = new Box();
        var rows = Enumerable.Range(1, 4).Select(n => b.Add("s" + n, b.Inbox, read: n == 4)).ToArray();
        b.Add("other", b.Inbox);   // arrived later: not counted in the summary
        Assert.Equal(NoticeDo.OpenInbox, b.Press(b.Notice(rows), NoticeAction.OpenInbox).Do);
        var all = b.Press(b.Notice(rows), NoticeAction.MarkAllRead);
        Assert.Equal(NoticeDo.MarkAllRead, all.Do);
        Assert.Equal(new[] { "s1", "s2", "s3" }, all.Targets!.Select(t => t.ThreadKey));
    }

    [Fact]
    public void A_notification_follows_its_own_email_not_the_rest_of_the_conversation()
    {
        using var b = new Box();
        var first = b.Add("t9", b.Inbox, read: true);                      // read on another device
        b.Store.InsertMessages(new[] { Rows.Make("A", b.Inbox, "t9", subject: "Re: Lunch", messageId: "later@x") });   // still unread
        var code = b.Notice(first);
        Assert.False(string.IsNullOrEmpty(first.MessageId));
        Assert.Contains(code, NoticeActions.Stale(b.Store, Now.AddMinutes(5)).Select(s => s.Code));

        // Mark all read marks the emails the notification counted, not one that came later.
        var targets = new[]
        {
            new NoticeTarget("c", "A", "t1", "<one@x>", "tag", Now), new NoticeTarget("c", "A", "t1", "<two@x>", "tag", Now),
            new NoticeTarget("c", "A", "t2", "", "tag", Now),
        };
        var read = NoticeActions.ReadTargets(targets);
        Assert.Equal(2, read.Count);
        Assert.Equal(new[] { Magpie.Core.Mail.Threading.NormalizeId("<one@x>"), Magpie.Core.Mail.Threading.NormalizeId("<two@x>") }.OrderBy(i => i), read[0].MessageIds!.OrderBy(i => i));
        Assert.Null(read[1].MessageIds);                                    // kept without a Message-ID: the whole conversation
    }

    [Fact]
    public void A_notification_is_stale_once_its_email_is_read_moved_or_three_days_old()
    {
        using var b = new Box();
        var unread = b.Add("t1", b.Inbox);
        var read = b.Add("t2", b.Inbox, read: true);
        var moved = b.Add("t3", b.Archive);
        var keep = b.Notice(unread);
        var readCode = b.Notice(read);
        var movedCode = b.Notice(moved);
        var stale = NoticeActions.Stale(b.Store, Now.AddMinutes(5));
        Assert.Equal(new[] { readCode, movedCode }.OrderBy(c => c), stale.Select(s => s.Code).OrderBy(c => c));
        Assert.All(stale, s => Assert.StartsWith("tag-", s.Tag));
        Assert.Contains(keep, NoticeActions.Stale(b.Store, Now.AddDays(4)).Select(s => s.Code));
    }

    // ───────────────────────── Windows registration, settings ─────────────────────────

    [Fact]
    public void Two_entries_for_windows_the_name_and_the_link_type()
    {
        var keys = NoticeRegistration.Keys(@"C:\Apps\Magpie.exe", @"C:\Data\icon.png");
        Assert.Equal(new[] { @"Software\Classes\AppUserModelId\Magpie.Mail", @"Software\Classes\magpie-mail", @"Software\Classes\magpie-mail\shell\open\command" }, keys.Select(k => k.Path));
        Assert.Contains(keys[0].Values, v => v.Name == "DisplayName" && (string)v.Value == "Magpie");
        Assert.Contains(keys[0].Values, v => v.Name == "IconUri" && (string)v.Value == @"C:\Data\icon.png");
        Assert.Contains(keys[1].Values, v => v.Name == "URL Protocol" && (string)v.Value == "");
        Assert.Equal("\"C:\\Apps\\Magpie.exe\" \"%1\"", keys[2].Values.Single().Value);
        Assert.DoesNotContain(NoticeRegistration.Keys(@"C:\Apps\Magpie.exe", "")[0].Values, v => v.Name == "IconUri");
    }

    [Fact]
    public void Nothing_is_written_while_notifications_or_their_buttons_are_off()
    {
        Assert.True(NoticeRegistration.Wanted(new AppSettings()));
        Assert.False(NoticeRegistration.Wanted(new AppSettings { Notifications = false }));
        Assert.False(NoticeRegistration.Wanted(new AppSettings { NotificationButtons = NotifyButtons.None }));
    }

    [Fact]
    public void An_old_settings_file_gets_the_default_buttons_and_an_odd_value_is_put_right()
    {
        var old = new AppSettings();
        SettingsStore.Normalise(old);
        Assert.Equal(NotifyButtons.ArchiveDeleteReply, old.NotificationButtons);
        var odd = new AppSettings { NotificationButtons = (NotifyButtons)42 };
        SettingsStore.Normalise(odd);
        Assert.Equal(NotifyButtons.ArchiveDeleteReply, odd.NotificationButtons);
        var none = new AppSettings { NotificationButtons = NotifyButtons.None };
        SettingsStore.Normalise(none);
        Assert.Equal(NotifyButtons.None, none.NotificationButtons);
    }
}
