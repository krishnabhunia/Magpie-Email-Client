using Magpie.Core.Feeds;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core.Ai;
using Magpie.Core.Chat;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.App;

public partial class MainWindow
{
    /// <summary>Design FC1: Save view… keeps everything that is lit — the open view's words, the box, Unread, the account.</summary>
    private void OnSaveSearch(object sender, RoutedEventArgs e)
    {
        var keep = _vm.ChipWordsToSave();
        EditWorkspaceView(null, keep.Words, keep.AccountId, keep.InboxOnly);
    }

    private void OnCommands(object sender, RoutedEventArgs e) => OpenCommands();

    private void OpenCommands()
    {
        var palette = new CommandPaletteWindow(this, WorkspaceCommands());
        if (palette.ShowDialog() == true && palette.Picked is { Enabled: true } command)
        {
            try { command.Run(); }
            catch (Exception ex) { Ui.Error(command.Title, ex.Message); }
        }
    }

    /// <summary>Every command of Ctrl+K, in the order the list shows them with nothing typed. The on-screen test reads it.</summary>
    public IReadOnlyList<WorkspaceCommand> WorkspaceCommands()
    {
        var engine = AppServices.Engine;
        // Design RS1: never in a feed view, nor while a feed item is the open thing.
        bool MailSelected() => !_vm.IsCalendarView && !_vm.IsFeedView && _vm.FeedSelected == null && _vm.Reader.HasThread && _vm.Selected?.LocalDraftId == null && _vm.SelectedCount == 0;
        bool CanCompose() => engine.Accounts.Any(a => a.Enabled);
        const string selectedReason = "Open a conversation in Mail and clear any bulk selection first.";
        var commands = new List<WorkspaceCommand>();
        void Add(string title, string detail, string key, string aliases, Action run, Func<bool>? available = null, string reason = "")
            => commands.Add(new WorkspaceCommand(title, detail, key, aliases, run, available, reason));

        foreach (var nav in _vm.Smart.Concat(_vm.AccountNodes.SelectMany(n => n.Folders)).Concat(_vm.TagItems).Where(n => !n.IsFold))
        {
            var item = nav;
            var detail = item.SavedView is { } saved
                ? (saved.InboxOnly ? "Local inbox view: " : "Saved local search: ") + saved.Query
                : item.AccountId is { } account ? engine.AccountById(account)?.Email + " · " + item.Path : "Open " + item.Label;
            Add("Go to " + item.Label, detail ?? "", "", "navigate folder inbox view " + item.Path, () => _vm.OpenWorkspaceView(item));
        }
        // Design RS1: feeds.
        bool AnyFeed() => engine.Config.Feeds.List.Count > 0;
        Add(FeedText.PaletteAdd, "A site or blog to read beside your mail: type its address and press Look.", "", "feed feeds rss atom news blog subscribe add site", () => FeedActions.AddFeed(_vm));
        Add(FeedText.PaletteCheck, "Asks every feed for new items now (a feed is never asked more often than it allows).", "F5", "feed feeds rss atom refresh check update new items",
            () => engine.Feeds.CheckNow(), AnyFeed, "Add a feed first.");
        Add(FeedText.PaletteMarkAll, "Every item of every feed counts as read.", "", "feed feeds rss read all unread clear", () => engine.Feeds.MarkAllRead(null), AnyFeed, "Add a feed first.");
        Add(FeedText.PaletteSettings, "Settings › Feeds: the sidebar section, how often feeds are checked, how long items are kept, pictures, and your feeds.", "",
            "feed feeds rss atom settings opml list pictures keep check", FeedActions.OpenSettings);
        foreach (var f in engine.Config.Feeds.List)
        {
            var feed = f;
            Add(FeedText.PaletteGoTo(feed.Name), feed.Folder.Length > 0 ? feed.Folder + " · " + feed.Url : feed.Url, "", "navigate feed rss " + feed.Folder, () => OpenFeed(feed.Id),
                () => engine.Config.Feeds.ShowInSidebar, "Switch on \"Show Feeds in the sidebar\" in Settings › Feeds first.");
        }
        // Designs SI1–SI3: add an account by signing in first.
        Add("Add account", "Sign in with Google or Microsoft, or add Yahoo, iCloud or any other mailbox.", "", "add account new mailbox sign in login gmail outlook google microsoft yahoo icloud imap",
            () => AddAccountWindow.ShowAdd(this));
        Add("Adding an account settings", "Settings › Accounts: the first page, the browser for signing in, the link and the details page.", "", "add account sign in browser link copy details settings",
            () => SettingsWindow.OpenAt("Accounts", "RowAddingAccount"));
        // Designs SE1–SE2: save the open (or ticked) email as a file.
        Add("Save email", "The open email, or the ticked ones, as a file in your save folder.", "Ctrl+S", "save export file eml pdf download keep copy folder", () => SaveEmail(ask: false), () => CanSaveEmail, "Open an email first.");
        Add("Save email as…", "Choose the folder, the name and the type: email file, PDF, web page or text.", "Ctrl+Shift+S", "save as export file eml pdf html text choose folder", () => SaveEmail(ask: true), () => CanSaveEmail, "Open an email first.");
        Add("Saving emails settings", "Settings › General: the save folder, file type, names, sub-folders and favourite places.", "", "save folder place favourite eml pdf settings", () => SettingsWindow.OpenAt("General", "RowSaveEmails"));
        // Design PT1: print.
        Add(EmailPrint.Command, EmailPrint.CommandDetail, EmailPrint.Key, "print printer paper hard copy page pages", PrintEmail, () => CanSaveEmail, EmailPrint.CommandOff);
        Add(EmailPrint.SettingsCommand, EmailPrint.SettingsCommandDetail, "", "print printing printer paper preview window conversation settings", () => SettingsWindow.OpenAt("General", "RowPrinting"));
        // Design TP1: tracker protection.
        Add(TrackerText.PaletteSettings, "Settings › General: " + TrackerText.BlockName + ", " + TrackerText.NoticeName + ", " + TrackerText.CleanLinksName + ", " + TrackerText.HoldSpamName + ".", "",
            TrackerText.BlockKeywords + " " + TrackerText.NoticeKeywords + " settings", () => SettingsWindow.OpenAt("General", "RowTrackers"));
        Add(TrackerText.PaletteSenders, TrackerText.PicturesPart + " · " + TrackerText.TrackersPart, "", TrackerText.AllowedSendersKeywords + " manage", () => AllowedSendersDialog.Open(this));
        Add(TrackerText.PaletteShow, TrackerText.CardHeading, "", TrackerText.BlockKeywords + " " + TrackerText.NoticeKeywords + " card details",
            () => _vm.Reader.ShowTrackersCommand.Execute(null), () => MailSelected() && _vm.Reader.HasTrackers, TrackerText.PaletteShowOff);
        // Designs RG2 / RG5: recipient groups.
        Add(RecipientGroups.SamePeopleWords, "A blank email to the To, Cc and Bcc of the open email you sent.", "Ctrl+Shift+N", "group recipients again same people",
            _vm.SamePeople, () => _vm.CanSamePeople, "Open an email you sent first.");
        Add("New group", "A recipient group made from a blank start: a name and the people.", "", "group recipients create blank new", () => _vm.NewGroup(this), CanCompose, "Add an account first.");
        Add("Manage email groups", "Contacts › Groups: rename, edit, pin or delete recipient groups.", "", "group recipients pinned recent", _vm.ShowGroups);
        foreach (var g in RecipientGroups.Pinned(GroupActions.Settings).Concat(RecipientGroups.Recent(GroupActions.Settings)))
        {
            var group = g;
            Add("New email to group: " + RecipientGroups.DisplayName(group), RecipientGroups.Summary(group) + (group.Pinned ? " · pinned" : " · recent"), "",
                "group recipients same people " + group.To + " " + group.Cc, () => GroupActions.NewEmail(group), CanCompose, "Add an account first.");
        }
        Add("Search mail", "Search headers and downloaded bodies on this PC.", "Ctrl+F", "find filter", () =>
        { _vm.IsCalendarView = false; SearchBox.Focus(); SearchBox.SelectAll(); });
        Add("Find unread mail", "Search all mail folders on this PC.", "", "search filter chip", () => _vm.SearchEverywhere("is:unread"));
        Add("Find attachments", "Search mail with attachments on this PC.", "", "search filter chip files", () => _vm.SearchEverywhere("has:attachment"));
        Add("Find pinned mail", "Search pinned mail on this PC.", "", "search important filter chip", () => _vm.SearchEverywhere("is:pinned"));
        Add("Find this sender", "Search locally across mail folders for the sender of the open message.", "", "from search",
            () => _vm.SearchEverywhere("from:\"" + (_vm.Reader.SenderAddress ?? "").Replace("\"", "") + "\""), MailSelected, selectedReason);
        // Design FC1: the chips that open something, and the way into the row.
        bool ChipsShown() => !_vm.IsCalendarView && _vm.ChipsApply;
        const string chipsReason = "Open a list of emails first.";
        Add("Filter by sender…", SearchChips.FromTip + ".", "", "from chip search person who sent", () => OpenChip(ChipKind.From), ChipsShown, chipsReason);
        Add("Filter by recipient…", SearchChips.ToTip + ".", "", "to cc bcc chip search person sent to", () => OpenChip(ChipKind.To), ChipsShown, chipsReason);
        Add("Filter by date…", SearchChips.DateTip + ".", "", "date today week month year range between chip search when", () => OpenChip(ChipKind.Date), ChipsShown, chipsReason);
        Add("Filter by account…", SearchChips.AccountTip + ".", "", "account mailbox chip search which", () => OpenChip(ChipKind.Account),
            () => ChipsShown() && _vm.SearchAccounts.Count >= 2, "This needs two or more accounts.");
        Add(SearchChips.GoToChips, "From, To, Has attachment, Date, Account, Pinned.", SearchChips.GoToChipsKey, "filter chips row keyboard focus", FocusChips, ChipsShown, chipsReason);
        Add("Clear search", "Remove the current query.", "Esc in search", "reset filter", () => _vm.SearchText = "");
        Add("New inbox view", "Save a sender, domain, recipient, subject or label query on this PC.", "", "split inbox custom organize",
            () => EditWorkspaceView(null, ""));
        Add("Save current search", "Save this query as a local inbox view or search across mail folders.", "", "saved split query",
            () => EditWorkspaceView(null, _vm.SearchText), () => !string.IsNullOrWhiteSpace(_vm.SearchText), "Enter a search query first.");
        var currentView = _vm.Current?.SavedView;
        Add("Edit current saved view", "Change the name, query or account scope.", "", "split modify",
            () => EditWorkspaceView(currentView), () => currentView != null, "Open a saved view first.");
        Add("Remove current saved view", "Remove only the saved view; emails stay where they are.", "", "split remove",
            () =>
            {
                if (currentView != null && MessageBox.Show(this, "Remove saved view \"" + currentView.Name + "\"?",
                    "Remove saved view", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    _vm.RemoveWorkspaceView(currentView.Id);
            }, () => currentView != null, "Open a saved view first.");
        Add("Compose email", "Open a new draft. Magpie saves edits on this PC.", "Ctrl+N", "new message write drafting", () => _vm.ComposeCommand.Execute(null), CanCompose, "Enable an email account first.");
        Add("Draft with AI", "Open the AI draft panel. Review the preview and choose Insert; sending stays separate.", "", "write assistant prompt",
            ComposeWindow.OpenAiDraft, () => CanCompose() && engine.Ai.IsVisible(AiFeature.Draft),
            "Enable an account and turn on Draft in Settings → AI.");
        Add("AI settings", "Choose an AI provider and enable drafting or rewriting.", "", "assistant local ollama privacy", () => SettingsWindow.Open("AI"));
        Add("Reply", "Open a reply draft.", "R", "respond write", () => _vm.Reader.ReplyCommand.Execute(null), MailSelected, selectedReason);
        Add("Reply all", "Open a reply to everyone.", "Shift+R", "respond recipients", () => _vm.Reader.ReplyAllCommand.Execute(null), MailSelected, selectedReason);
        Add("Forward", "Open a forwarding draft.", "F", "share email", () => _vm.Reader.ForwardCommand.Execute(null), MailSelected, selectedReason);
        Add("Remind me", "Choose a time. If your latest message is outgoing, remind only if nobody replies.", "", "follow up waiting deadline",
            () => OnRemindMenu(ThreadList, new RoutedEventArgs()), MailSelected, selectedReason);
        Add("Snooze", "Choose when this conversation returns to the inbox.", "S", "later remind",
            () => OnSnoozeMenu(ThreadList, new RoutedEventArgs()), MailSelected, selectedReason);
        Add("Archive conversation", "Use Magpie's existing archive action.", "E", "done inbox",
            () => _vm.Reader.ArchiveCommand.Execute(null), MailSelected, selectedReason);
        Add("Move conversation to Trash", "Use Magpie's existing delete action and Undo.", "Delete", "delete",
            () => _vm.Reader.DeleteCommand.Execute(null), MailSelected, selectedReason);
        Add("Toggle pin", "Pinned inbox conversations appear in Important.", "P", "priority star important",
            () => _vm.Reader.TogglePinCommand.Execute(null), MailSelected, selectedReason);
        Add("Next conversation", "Open the next row using the prepared local reader.", "J", "navigate down",
            () => _vm.MoveSelection(1), () => !_vm.IsCalendarView && _vm.Threads.Count > 0, "Open a mail list first.");
        Add("Previous conversation", "Open the previous row using the prepared local reader.", "K", "navigate up",
            () => _vm.MoveSelection(-1), () => !_vm.IsCalendarView && _vm.Threads.Count > 0, "Open a mail list first.");
        Add("Open calendar", "Switch to the calendar workspace.", "Ctrl+2", "navigate", () => _vm.IsCalendarView = true);
        Add("Return to mail", "Switch to the mail workspace.", "Ctrl+1", "navigate", () => _vm.IsCalendarView = false);
        Add("Check for new mail", "Sync accounts; opening cached mail stays local.", "F5", "refresh update sync", () => _vm.SyncAllCommand.Execute(null));
        Add("Settings", "Open Magpie settings.", QuickMenu.SettingsKey, "preferences", () => SettingsWindow.Open(null));
        // Design DF1 (queue 54): the keyboard's way to what a drag does, and the setting.
        Add(DropRules.MoveCommand, DropRules.MoveCommandDetail, "", "move folder label drag drop file away",
            MoveFromPalette, () => !_vm.IsCalendarView && (_vm.SelectedCount > 0 || _vm.Reader.HasThread), DropRules.MoveCommandNeeds);
        Add(DropRules.SettingsCommand, DropRules.SettingsCommandDetail, "", "drag drop folder files settings mouse", () => SettingsWindow.OpenAt("General", "RowDragDrop"));
        // Design NB1 (queue 55): the buttons of a new-mail notification.
        Add(Magpie.Core.Notify.NoticeText.Command, Magpie.Core.Notify.NoticeText.CommandDetail, "", "notification buttons archive delete reply mark read alert toast",
            () => SettingsWindow.OpenAt("Notifications", "RowNotifyButtons"));
        // Design MA1 revision 2 (queue 68): the pages of the title bar's Menu are commands too.
        foreach (var c in QuickMenu.Commands)
        {
            var id = c.Id;
            var updates = UpdateHost.DataContext as UpdateService ?? AppServices.Updates;
            if (id == QuickMenu.Update)
                Add(c.Title, c.Detail, c.Key, c.Aliases, () => QuickMenuActions.Runner(id, updates), () => updates is { CanOpenVersionWindow: true }, QuickMenu.UpdateBusy);
            else Add(c.Title, c.Detail, c.Key, c.Aliases, () => QuickMenuActions.Runner(id, updates));
        }
        // Design CH1 (queue 67): the try-out that comes before the chat pane.
        Add(ChatTryout.PaletteTitle, ChatTryout.PaletteDetail, "", ChatTryout.PaletteAliases, () => ChatTryoutWindow.Open());
        return commands;
    }

    private void EditWorkspaceView(InboxView? view, string query = "", string? accountId = null, bool? inboxOnly = null)
    {
        var dialog = new InboxViewDialog(this, query, view, accountId, inboxOnly)
        {
            Save = (name, text, account, inbox) => _vm.SaveWorkspaceView(name, text, account, inbox, view?.Id)
        };
        dialog.ShowDialog();
    }

    // Letter shortcuts must not archive/delete while typing in a WPF editor or WebView.
    private bool IsMailEditing()
        => Keyboard.FocusedElement is TextBoxBase or PasswordBox || Web.IsKeyboardFocusWithin
            || Keyboard.FocusedElement is System.Windows.Controls.ComboBox { IsEditable: true };

    /// <summary>Design DF1: Ctrl+K → Move to folder… — the Move menu of the ticked conversations, else of the open one.</summary>
    private void MoveFromPalette()
    {
        if (_vm.SelectedCount > 0) _ = RunOnItemsAsync(_vm.CheckedItems, "move", ThreadList);
        else if (_vm.Reader.HasThread) ShowMenu(ThreadList, ReaderActions.MoveMenu(_vm.Reader));
    }
}
