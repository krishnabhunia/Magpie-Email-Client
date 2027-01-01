using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Models;
using Magpie.Core.Notify;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Design NB1 (queue 55): what Magpie hands to Windows for new mail, and what a press on a button does. Windows
    /// itself is replaced here — the check cannot show or press a real notification. What it does hold: one
    /// notification per email up to three and a summary after that, Delete going through the wait with Undo and
    /// taking only the Inbox copy even while Trash is on screen, a code that works once, and the setting's row.
    /// </summary>
    private static async Task CheckNotificationsAsync(Window owner, MainViewModel vm, MailEngine engine, long inbox)
    {
        var cfg = engine.Config;
        var (on, buttons, sound, undoSeconds) = (cfg.Notifications, cfg.NotificationButtons, cfg.NotificationSound, cfg.Appearance.RowActions.BulkUndoSeconds);
        var (sender, remover, shower, main, open, replier) = (NewMailNotifier.Sender, NewMailNotifier.Remover, NewMailNotifier.Shower,
            NewMailNotifier.Main, NewMailNotifier.WindowOpen, NewMailNotifier.Replier);
        var sent = new List<(XDocument Xml, string Tag)>();
        var removed = new List<string>();
        var replied = new List<MessageRow>();
        var shown = 0;
        NewMailNotifier.Sender = (xml, tag) => sent.Add((XDocument.Parse(xml), tag));
        NewMailNotifier.Remover = removed.Add;
        NewMailNotifier.Shower = () => { shown++; return null; };
        NewMailNotifier.Main = () => vm;
        NewMailNotifier.WindowOpen = () => true;
        NewMailNotifier.Replier = replied.Add;
        void ClearOps() { foreach (var op in engine.Store.GetPendingOps("A")) engine.Store.RemovePendingOp(op.Id); }
        static string CodeOf(XDocument xml) => xml.Root!.Attribute("launch")!.Value.Split('/')[^1];
        static string[] Buttons(XDocument xml) => xml.Root!.Descendants("action").Select(a => a.Attribute("content")!.Value).ToArray();
        SettingsWindow? settings = null;
        try
        {
            cfg.Notifications = true;
            cfg.NotificationButtons = NotifyButtons.ArchiveDeleteReply;
            cfg.NotificationSound = true;
            cfg.Appearance.RowActions.BulkUndoSeconds = 30;
            var trash = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Trash", Name = "Trash", Role = FolderRole.Trash });
            var now = DateTimeOffset.Now;
            var rows = engine.Store.InsertMessages(Enumerable.Range(1, 5).Select(n => new MessageRow
            {
                AccountId = "A", FolderId = inbox, Uid = 9800 + n, MessageId = "note-" + n + "@x", ThreadKey = "note-" + n, FromName = "Anita Rao",
                FromAddress = "anita@example.test", Subject = "Lunch " + n, Preview = "Are you free at 1?", Date = now.AddSeconds(n), SortDate = now.AddSeconds(n),
            }).ToArray());
            ClearOps();
            vm.SearchText = "";
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));

            // One email: one notification with the three buttons, every link with the same one-time code.
            Assert(NewMailNotifier.Show(new[] { rows[0] }) && sent.Count == 1, "A new email is handed to Windows as one notification");
            var first = sent[0].Xml;
            Assert(Buttons(first).SequenceEqual(new[] { NoticeText.Archive, NoticeText.Delete, NoticeText.Reply }), "Its buttons: Archive · Delete · Reply");
            var texts = first.Root!.Descendants("text").Select(t => t.Value).ToList();
            Assert(texts[0] == "Anita Rao" && texts[1] == "Lunch 1" && texts[2] == "Are you free at 1?", "It shows the sender, the subject and the first words");
            var code = CodeOf(first);
            Assert(code.Length == 32 && !first.ToString().Contains("note-1", StringComparison.Ordinal), "A link carries a random code, nothing of the email");
            Assert(engine.Store.OutstandingNotices().Single() is { ThreadKey: "note-1", AccountId: "A" }, "Magpie remembers which email the code stands for");

            // Five at once: one summary.
            Assert(NewMailNotifier.Show(rows) && sent.Count == 2, "Five new emails are one notification");
            var summary = sent[1].Xml;
            Assert(summary.Root!.Descendants("text").First().Value == NoticeText.SummaryTitle(5) && Buttons(summary).SequenceEqual(new[] { NoticeText.OpenMagpie, NoticeText.MarkAllRead }),
                "The summary says 5 new emails, with Open Magpie · Mark all read");

            // Delete, pressed while Trash is on screen: the wait with Undo, then only the Inbox copy moves to Trash.
            vm.NavigateCommand.Execute(vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Trash }));
            NewMailNotifier.Handle(code, NoticeAction.Delete);
            Assert(NewMailNotifier.Last is { Do: NoticeDo.Trash } && vm.BulkPendingText.StartsWith("Deleting 1 conversation · ", StringComparison.Ordinal),
                "Delete waits on the bar with Undo (" + vm.BulkPendingText + ")");
            Assert(shown == 0, "Magpie's window is not brought up for Delete");
            Assert(engine.Store.GetPendingOps("A").Count == 0, "Nothing has happened during the wait");
            await vm.CommitPendingBulk();
            var ops = engine.Store.GetPendingOps("A");
            Assert(ops.Count == 1 && ops[0].Kind == PendingOpKind.Move && ops[0].Arg == trash && ops[0].FolderId == inbox,
                "After the wait the Inbox copy is on its way to Trash — a move, never a delete for good, whatever list is showing");
            Assert(!engine.Store.GetThreadCopies("A", "note-1").Any(m => m.FolderId == inbox), "The email has left the Inbox");
            ClearOps();

            // A code works once; an unknown one does nothing.
            NewMailNotifier.Handle(code, NoticeAction.Archive);
            Assert(NewMailNotifier.Last is { Do: NoticeDo.Nothing } && vm.BulkPendingText == "", "A second press with the same code does nothing");
            NewMailNotifier.Handle(NoticeLink.NewCode(), NoticeAction.Delete);
            Assert(NewMailNotifier.Last is { Do: NoticeDo.Nothing } && vm.BulkPendingText == "" && engine.Store.GetPendingOps("A").Count == 0, "A code Magpie never made does nothing");

            // Undo: the email is back and nothing reached the server.
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));
            Assert(NewMailNotifier.Show(new[] { rows[1] }), "A notification for the second email");
            NewMailNotifier.Handle(CodeOf(sent[^1].Xml), NoticeAction.Delete);
            Assert(!vm.Threads.Any(t => t.Row.ThreadKey == "note-2"), "Its row leaves the list during the wait");
            vm.UndoBulk();
            Assert(vm.Threads.Any(t => t.Row.ThreadKey == "note-2") && engine.Store.GetPendingOps("A").Count == 0, "Undo brings it back");

            // Reply: the window comes up and the reply opens on that email.
            Assert(NewMailNotifier.Show(new[] { rows[2] }), "A notification for the third email");
            NewMailNotifier.Handle(CodeOf(sent[^1].Xml), NoticeAction.Reply);
            Assert(shown == 1 && replied.Count == 1 && replied[0].ThreadKey == "note-3", "Reply shows Magpie and opens the reply to that email");

            // Mark all read: the emails of that summary that are still unread in the Inbox.
            NewMailNotifier.Handle(CodeOf(summary), NoticeAction.MarkAllRead);
            Assert(NewMailNotifier.Last is { Do: NoticeDo.MarkAllRead } && engine.Store.GetThreadCopies("A", "note-5").All(m => m.IsSeen)
                && engine.Store.GetThreadCopies("A", "note-2").All(m => m.IsSeen), "Mark all read marks the emails of the summary as read");
            ClearOps();

            // A notification whose email is read goes away by itself.
            Assert(engine.Store.OutstandingNotices().Count == 0 || NewMailNotifier.Sweep() >= 0, "Tidying runs");
            Assert(NewMailNotifier.Show(new[] { rows[3] }), "A notification for the fourth email");
            var tag = sent[^1].Tag;
            Assert(NewMailNotifier.Sweep() == 1 && removed.Contains(tag) && engine.Store.OutstandingNotices().Count == 0,
                "A notification for an email that is already read is taken away");

            // The second choice, the test notification, and no buttons.
            Assert(NewMailNotifier.ShowTest(NotifyButtons.MarkReadArchiveDelete, sound: false), "The test notification is handed to Windows");
            var test = sent[^1].Xml;
            Assert(Buttons(test).SequenceEqual(new[] { NoticeText.MarkRead, NoticeText.Archive, NoticeText.Delete })
                && test.Root!.Element("audio")!.Attribute("silent")?.Value == "true" && CodeOf(test) == NoticeLink.TestCode,
                "It has the buttons chosen on the page and is silent with the sound off");
            NewMailNotifier.Handle(NoticeLink.TestCode, NoticeAction.Delete);
            Assert(NewMailNotifier.Last is { Do: NoticeDo.Nothing, Say: NoticeText.TestNote } && vm.BulkPendingText == "", "A press on the test changes nothing and says so");
            cfg.NotificationButtons = NotifyButtons.None;
            var before = sent.Count;
            Assert(!NewMailNotifier.Show(new[] { rows[4] }) && sent.Count == before && !NewMailNotifier.ShowTest(NotifyButtons.None, true),
                "With \"No buttons (as before)\" Magpie hands Windows nothing: the balloon is shown");
            cfg.NotificationButtons = NotifyButtons.ArchiveDeleteReply;

            // Settings → Notifications has the row, with the recommended choice first.
            settings = new SettingsWindow("Notifications") { Owner = owner, ShowActivated = false };
            settings.Show();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowNotifyButtons") is Border && settings.FindName("NotifyButtonsBox") is ComboBox { Items.Count: 3, SelectedIndex: 0 },
                "Settings → Notifications has \"Buttons on the notification\" with three choices");
            Assert(svm.NotificationButtonChoices.SequenceEqual(NoticeText.Choices) && svm.NotificationButtonsName == NoticeText.SettingName, "Its words are the design's");
            Assert(settings.FindName("NotifyWindowsOff") is TextBlock { Visibility: Visibility.Collapsed }, "The line about Windows' own settings shows only when they block Magpie");
            settings.Close();
            settings = null;
        }
        finally
        {
            settings?.Close();
            (NewMailNotifier.Sender, NewMailNotifier.Remover, NewMailNotifier.Shower, NewMailNotifier.Main, NewMailNotifier.WindowOpen, NewMailNotifier.Replier)
                = (sender, remover, shower, main, open, replier);
            (cfg.Notifications, cfg.NotificationButtons, cfg.NotificationSound, cfg.Appearance.RowActions.BulkUndoSeconds) = (on, buttons, sound, undoSeconds);
            vm.UndoBulk();
            ClearOps();
        }
    }
}
