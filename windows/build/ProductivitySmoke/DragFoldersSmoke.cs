using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows;
using System.Windows.Controls;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace ProductivitySmoke;

internal static partial class Program
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint DragQueryFileW(IntPtr drop, uint index, System.Text.StringBuilder? name, uint size);

    [DllImport("ole32.dll")]
    private static extern void ReleaseStgMedium(ref STGMEDIUM medium);

    /// <summary>
    /// Design DF1 (queue 54) in the real main window: the sidebar takes drops, the strip for files is there and
    /// hidden, a folder row draws its outline, the row under the pointer is found, and the dragged data hands its
    /// email files over only when another program asks — read here the way File Explorer reads them. A real mouse
    /// drag cannot be made in this check.
    /// </summary>
    private static void CheckDragFoldersLook(MainWindow window)
    {
        Assert(window.FindName("SidebarScroll") is ScrollViewer { AllowDrop: true }, "The sidebar takes drops");
        Assert(window.AllowDrop, "The main window takes files");
        Assert(window.FindName("FilesDropStrip") is Border { Visibility: Visibility.Collapsed, IsHitTestVisible: false },
            "The strip for dropped files is hidden until files are held over the window, and never in the way of the pointer");
        Assert(window.FindName("FilesDropText") is TextBlock { Text: DropRules.FilesStrip }, "The strip says: " + DropRules.FilesStrip);

        var nav = new NavItem { Kind = NavKind.Folder, Label = "Receipts", AccountId = "A", FolderId = 1 };
        var words = new TextBlock { Text = "Receipts" };
        var row = new RadioButton { Style = (Style)window.FindResource("Button.Folder"), DataContext = nav, Content = words };
        var other = new RadioButton { Style = (Style)window.FindResource("Button.Folder"), DataContext = window.DataContext, Content = "Calendar" };
        var space = new TextBlock { Text = "empty" };
        var host = new Window
        {
            Content = new ScrollViewer { Content = new StackPanel { Children = { row, other, space } } }, Width = 260, Height = 160,
            ShowActivated = false, ShowInTaskbar = false, Left = -3000, Top = -3000,
        };
        try
        {
            host.Show();
            row.ApplyTemplate();
            var ring = row.Template.FindName("DropRing", row) as Border;
            Assert(ring is { Visibility: Visibility.Collapsed, IsHitTestVisible: false }, "A folder row has no outline while nothing is dragged over it");
            FolderDrop.SetState(row, FolderDrop.Takes);
            host.UpdateLayout();
            Assert(ring!.Visibility == Visibility.Visible && ring.BorderThickness.Left == 2, "The row that takes the drop gets its outline");
            FolderDrop.SetState(row, "");
            host.UpdateLayout();
            Assert(ring.Visibility == Visibility.Collapsed, "The outline goes when the pointer leaves");

            var found = FolderDrop.RowAt(words);
            Assert(ReferenceEquals(found.Row, row) && ReferenceEquals(found.What, nav), "The folder under the pointer is found from the words inside its row");
            var plain = FolderDrop.RowAt(other);
            Assert(ReferenceEquals(plain.Row, other) && plain.What == null, "A sidebar button that is no folder (Calendar) is a row that takes nothing");
            Assert(FolderDrop.RowAt(space).Row == null, "Empty space of the sidebar is no row");
        }
        finally { host.Close(); }

        // The dragged data: Magpie's mark is there at once; the email files are made the first time they are asked for.
        var file = Path.Combine(Path.GetTempPath(), "magpie-drag-smoke-" + Guid.NewGuid().ToString("N") + ".eml");
        File.WriteAllText(file, "Subject: drag\r\n\r\nbody");
        try
        {
            var made = 0;
            var data = new DataObject(EmailDrag.DataFor(() => { made++; return new[] { file }; }));
            Assert(EmailDrag.Has(data) && data.GetDataPresent(DataFormats.FileDrop) && made == 0, "A drag carries Magpie's mark and offers files without making them");
            Assert(!FileDrops.Takes(data), "Emails on their way out of Magpie are never files for a new email");
            var com = (System.Runtime.InteropServices.ComTypes.IDataObject)data;
            var format = new FORMATETC { cfFormat = 15, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_HGLOBAL };   // CF_HDROP
            Assert(com.QueryGetData(ref format) == 0 && made == 0, "Another program is told that files can be had — still none made");
            com.GetData(ref format, out var medium);
            try
            {
                var name = new System.Text.StringBuilder(520);
                Assert(made == 1 && DragQueryFileW(medium.unionmember, 0xFFFFFFFF, null, 0) == 1
                    && DragQueryFileW(medium.unionmember, 0, name, 520) > 0 && name.ToString() == file,
                    "When another program asks, it gets the email file (" + name + ")");
            }
            finally { ReleaseStgMedium(ref medium); }
            Assert(data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } && made == 1, "The files are made once, however often they are asked for");

            var none = new DataObject(EmailDrag.DataFor(null));
            Assert(EmailDrag.Has(none) && !none.GetDataPresent(DataFormats.FileDrop), "With \"Drag an email out of Magpie\" off the drag carries no files");
            var outside = new DataObject(DataFormats.FileDrop, new[] { file });
            Assert(!EmailDrag.Has(outside) && FileDrops.Takes(outside), "Files from File Explorer have no mark of Magpie and are taken");
        }
        finally { File.Delete(file); }

        Assert(!EmailDrag.CanStart(new DragDropSettings { OnFolder = FolderDropMode.Nothing }, dragOut: false)
            && EmailDrag.CanStart(new DragDropSettings { OnFolder = FolderDropMode.Nothing }, dragOut: true)
            && EmailDrag.CanStart(new DragDropSettings(), dragOut: false),
            "A drag starts while the sidebar takes emails or emails may leave Magpie, and only then");
        EmailDrag.Say(null);
        Assert(EmailDrag.Said == DropRules.PointerText(null, 0) && !EmailDrag.Running, "No drag is running");
    }

    /// <summary>
    /// Design DF1 in the native view models: what each row says, a Ctrl + drop that adds the label and keeps the rows,
    /// a drop that moves with Undo, "Ask what to do", the Move menu's "Add label only", and files dropped on the window.
    /// </summary>
    private static async Task CheckDragFoldersAsync(MainViewModel vm, MailEngine engine, long inbox)
    {
        var receipts = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Receipts", Name = "Receipts" });
        var now = DateTimeOffset.Now;
        engine.Store.InsertMessages(new[]
        {
            new MessageRow { AccountId = "A", FolderId = inbox, Uid = 9701, MessageId = "drag-1@x", ThreadKey = "drag-1", FromAddress = "shop@example.test", Subject = "Receipt 1", Date = now, SortDate = now, Flags = MessageFlags.Seen },
            new MessageRow { AccountId = "A", FolderId = inbox, Uid = 9702, MessageId = "drag-2@x", ThreadKey = "drag-2", FromAddress = "shop@example.test", Subject = "Receipt 2", Date = now, SortDate = now, Flags = MessageFlags.Seen },
        });
        var undoSeconds = engine.Config.Appearance.RowActions.BulkUndoSeconds;
        var mode = engine.Config.DragDrop.OnFolder;
        var opener = FileDrops.Opener;
        var asker = FolderDrop.Asker;
        // The label-only change is Gmail's: for this check the account is a Gmail one.
        var account0 = engine.AccountById("A")!;
        var kind = account0.Kind;
        account0.Kind = AccountKind.Gmail;
        engine.Config.Appearance.RowActions.BulkUndoSeconds = 30;
        engine.Config.DragDrop.OnFolder = FolderDropMode.MoveCtrlLabel;
        void ClearOps() { foreach (var op in engine.Store.GetPendingOps("A")) engine.Store.RemovePendingOp(op.Id); }
        try
        {
            ClearOps();
            vm.BuildNav();
            vm.SearchText = "";
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));
            List<ThreadItem> Dragged() => vm.Threads.Where(t => t.Row.ThreadKey is "drag-1" or "drag-2").ToList();
            var items = Dragged();
            Assert(items.Count == 2, "The two emails to drag are in the Inbox list");
            var label = new NavItem { Kind = NavKind.Folder, Label = "Receipts", AccountId = "A", FolderId = receipts };
            var target = vm.DropTargetOf(label);
            Assert(target is { Kind: DropRowKind.Folder, GmailLabel: true, Showing: false, Name: "Receipts" }, "Receipts is a Gmail label that takes emails");

            var plain = vm.DropVerdictFor(items, label, ctrl: false);
            Assert(plain.Action == DropAction.Move && plain.Text == "Move 2 conversations to Receipts" && plain.Hint == DropRules.CtrlHint,
                "Over a Gmail label the pointer says it moves, and tells about Ctrl");
            Assert(vm.DropVerdictFor(items, label, ctrl: true) is { Action: DropAction.Label, Text: "Add the label Receipts to 2 conversations" },
                "With Ctrl the pointer says the label is added");
            Assert(vm.DropVerdictFor(items, vm.Smart.First(n => n.Kind == NavKind.Inbox), false) is { Takes: false, Text: DropRules.AlreadyHere },
                "The folder whose list is showing takes no drop");
            Assert(vm.DropVerdictFor(items, vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Sent }), false) is { Takes: false, Text: DropRules.NotHere },
                "Sent says emails can't be dropped there");
            Assert(vm.DropVerdictFor(items, vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Trash }), true) is { Action: DropAction.Trash, Text: "Move 2 conversations to Trash" },
                "Trash deletes to Trash, with or without Ctrl");
            Assert(vm.DropVerdictFor(items, vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Archive }), false) is { Action: DropAction.Archive, Text: "Archive 2 conversations" },
                "Archive archives");
            Assert(vm.DropVerdictFor(items, new NavItem { Kind = NavKind.Folder, Label = "Elsewhere", AccountId = "other", FolderId = 424242 }, false) is { Takes: false },
                "A folder that is not this account's takes nothing");
            var account = vm.AccountNodes.FirstOrDefault();
            if (account != null)
            {
                var frame = new FrameworkElement();
                Assert(FolderDrop.VerdictFor(vm, items, frame, account, false) is { Takes: false, Text: DropRules.NotHere }, "An account line is not a folder");
                var wasOpen = account.IsExpanded;
                account.IsExpanded = false;
                FolderDrop.OpenNow(account);
                Assert(account.IsExpanded, "A closed account opens while an email rests on it");
                account.IsExpanded = wasOpen;
            }
            Assert(FolderDrop.VerdictFor(vm, items, null, null, false) == null, "Over empty space nothing is said but what is dragged");

            // Ctrl + drop on the label: the rows stay, the bar waits with Undo, then one change per email is queued.
            Assert(await vm.DropOn(items, label, ctrl: true) == DropAction.Label, "Ctrl + drop on a Gmail label adds the label only");
            Assert(vm.BulkPendingText.StartsWith("Adding the label Receipts to 2 conversations · ", StringComparison.Ordinal),
                "The bar says the label is being added (" + vm.BulkPendingText + ")");
            Assert(Dragged().Count == 2, "The emails stay in the list");
            Assert(engine.Store.GetPendingOps("A").Count == 0, "Nothing is sent to the server during the wait");
            await vm.CommitPendingBulk();
            var copies = engine.Store.GetPendingOps("A");
            Assert(copies.Count == 2 && copies.All(o => o.Kind == PendingOpKind.Copy && o.Arg == receipts && o.FolderId == inbox),
                "After the wait each email has one label change waiting for the server");
            Assert(engine.Store.GetThreadCopies("A", "drag-1").Any(m => m.FolderId == inbox), "The emails are still in the Inbox");
            ClearOps();

            // A drop moves; Undo puts the rows back and nothing is queued.
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));
            items = Dragged();
            Assert(await vm.DropOn(items, label, ctrl: false) == DropAction.Move, "A drop on the label moves");
            Assert(vm.BulkPendingText.StartsWith("Moving to Receipts 2 conversations · ", StringComparison.Ordinal), "The bar says where they are moving (" + vm.BulkPendingText + ")");
            Assert(Dragged().Count == 0, "The rows leave the list at once");
            vm.UndoBulk();
            Assert(Dragged().Count == 2 && engine.Store.GetPendingOps("A").Count == 0, "Undo brings them back and nothing reached the server");

            // "Ask what to do": nothing starts at the drop; the menu has the three lines.
            engine.Config.DragDrop.OnFolder = FolderDropMode.Ask;
            items = Dragged();
            var asked = 0;
            FolderDrop.Asker = (_, _, _) => asked++;
            Assert(await FolderDrop.Run(vm, new FrameworkElement(), label, items, ctrl: false) == DropAction.Ask && asked == 1 && vm.BulkPendingText == "" && Dragged().Count == 2,
                "With \"Ask what to do\" a drop on a folder asks first");
            var menu = FolderDrop.BuildAskMenu(vm, label, items);
            Assert(menu.Items.OfType<MenuItem>().Select(m => (string)m.Header).SequenceEqual(new[] { DropRules.MoveHere, DropRules.AddLabelOnly, DropRules.Cancel })
                && menu.Items.OfType<Separator>().Count() == 1, "The menu at the drop: Move here · Add label only · Cancel");
            Assert(await vm.DropOn(items, vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Archive }), false) == DropAction.Archive,
                "Archive never asks");
            vm.UndoBulk();
            engine.Config.DragDrop.OnFolder = FolderDropMode.Nothing;
            Assert(await vm.DropOn(Dragged(), label, false) == DropAction.None && vm.BulkPendingText == "", "With \"Do nothing\" the sidebar takes no emails");
            engine.Config.DragDrop.OnFolder = FolderDropMode.MoveCtrlLabel;

            // The Move menus of a Gmail account end with "Add label only".
            var moveMenu = new ContextMenu();
            MailFolder? picked = null;
            var more = ReaderActions.AddLabelOnly(moveMenu, "A", f => picked = f);
            Assert(more is { Header: DropRules.AddLabelOnly } && moveMenu.Items[^1] == more && moveMenu.Items[^2] is Separator, "Move ends with a thin line and Add label only");
            var line = more!.Items.OfType<MenuItem>().FirstOrDefault(m => ((string)m.Header).Trim() == "Receipts");
            Assert(line != null && more.Items.OfType<MenuItem>().All(m => ((string)m.Header).Trim() is not ("Inbox" or "Trash")), "It lists the labels, not Inbox or Trash");
            line!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert(picked?.Id == receipts, "Picking a label runs the label-only change for it");

            // The drop that really moves: after the wait the emails are out of the Inbox.
            items = Dragged();
            Assert(await vm.DropOn(items, label, ctrl: false) == DropAction.Move, "A second drop moves again");
            await vm.CommitPendingBulk();
            var moves = engine.Store.GetPendingOps("A");
            Assert(moves.Count == 2 && moves.All(o => o.Kind == PendingOpKind.Move && o.Arg == receipts), "After the wait each email has its move waiting for the server");
            Assert(!engine.Store.GetThreadCopies("A", "drag-1").Any(m => m.FolderId == inbox), "The emails have left the Inbox");
            ClearOps();

            // Files dropped on the window.
            var folder = Path.Combine(Path.GetTempPath(), "magpie-drop-smoke-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "notes.txt");
            File.WriteAllText(file, "notes");
            try
            {
                var opened = new List<(int Files, int Folders)>();
                var notes = new List<string>();
                FileDrops.Opener = (files, folders) => opened.Add((files.Count, folders.Count));
                engine.Config.DragDrop.FilesOnWindow = true;
                FileDrops.Start(new[] { file, Path.Combine(folder, "gone.txt") }, notes.Add);
                Assert(opened.SequenceEqual(new[] { (1, 0) }) && notes.SequenceEqual(new[] { DropRules.FilesNotFound(1) }),
                    "A dropped file starts a new message; one that is gone is said, not attached");
                FileDrops.Start(new[] { file, folder, file }, notes.Add);
                Assert(opened.Count == 2 && opened[1] == (1, 1), "A folder in the drop is handed on with the files, each once");
                FileDrops.Start(new[] { Path.Combine(folder, "gone.txt") }, notes.Add);
                Assert(opened.Count == 2 && notes.Count == 2, "Nothing opens when none of the dropped files can be found");
                engine.Config.DragDrop.FilesOnWindow = false;
                FileDrops.Start(new[] { file }, notes.Add);
                Assert(opened.Count == 2 && !FileDrops.Takes(new DataObject(DataFormats.FileDrop, new[] { file })), "With the switch off Magpie takes no files");
            }
            finally
            {
                engine.Config.DragDrop.FilesOnWindow = true;
                Directory.Delete(folder, true);
            }
        }
        finally
        {
            FileDrops.Opener = opener;
            FolderDrop.Asker = asker;
            account0.Kind = kind;
            engine.Config.Appearance.RowActions.BulkUndoSeconds = undoSeconds;
            engine.Config.DragDrop.OnFolder = mode;
            ClearOps();
        }
    }
}
