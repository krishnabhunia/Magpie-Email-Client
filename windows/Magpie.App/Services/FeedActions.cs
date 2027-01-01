using System.IO;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Feeds;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Design RS1 (section 3.6): the three right-click menus of feeds — on a feed, on the Feeds heading, on an item — the
/// menu of a folder of feeds, and what their lines do. The lines and their order come from <see cref="FeedText"/>, so
/// the sidebar, Settings → Feeds and Ctrl+K say the same words.
/// </summary>
public static class FeedActions
{
    private static MailEngine E => AppServices.Engine;
    private static Window? Owner => Ui.ActiveWindow ?? Application.Current.MainWindow;

    /// <summary>Fills a menu from one of the word lists of <see cref="FeedText"/>; a null word is a divider.</summary>
    private static void Fill(ItemsControl menu, IEnumerable<string?> words, Func<string, MenuItem?> line)
    {
        var divider = false;
        foreach (var word in words)
        {
            if (word == null) { divider = menu.Items.Count > 0; continue; }
            if (line(word) is not { } item) continue;
            if (divider) menu.Items.Add(new Separator());
            divider = false;
            menu.Items.Add(item);
        }
    }

    // ───────────────────────── right-click a feed ─────────────────────────

    public static void FillFeedMenu(ItemsControl menu, MainViewModel vm, Feed feed)
    {
        Fill(menu, FeedText.FeedMenu, word => word switch
        {
            FeedText.CheckNow => ReaderMenus.Item(word, () => E.Feeds.CheckNow(feed.Id)),
            FeedText.MarkAllRead => ReaderMenus.Item(word, () => E.Feeds.MarkAllRead(new[] { feed.Id })),
            FeedText.Rename => ReaderMenus.Item(word, () => RenameFeed(feed)),
            FeedText.MoveToFolder => MoveMenu(feed),
            FeedText.EditFeed => ReaderMenus.Item(word, () => FeedDialog.Edit(Owner, feed)),
            FeedText.CopyFeedAddress => ReaderMenus.Item(word, () => Copy(feed.Url)),
            FeedText.RemoveFeed => ReaderMenus.Item(word, () => RemoveFeed(feed)),
            _ => null,
        });
    }

    /// <summary>"Move to folder": No folder, every folder (the feed's own is ticked), then a new one.</summary>
    private static MenuItem MoveMenu(Feed feed)
    {
        var book = E.Config.Feeds;
        var move = new MenuItem { Header = FeedText.MoveToFolder };
        void To(string folder)
        {
            FeedBook.Move(book, feed.Id, folder);
            E.Feeds.Saved();
        }
        move.Items.Add(ReaderMenus.Item(FeedText.NoFolder, () => To(""), isChecked: feed.Folder.Length == 0));
        foreach (var folder in book.Folders)
        {
            var name = folder;
            move.Items.Add(ReaderMenus.Item(name, () => To(name), isChecked: feed.Folder.Equals(name, StringComparison.OrdinalIgnoreCase)));
        }
        move.Items.Add(new Separator());
        move.Items.Add(ReaderMenus.Item(FeedText.AddFolder, () => { if (AskFolderName("") is { } name) To(name); }));
        return move;
    }

    public static void RenameFeed(Feed feed)
    {
        if (Owner is not { } owner) return;
        var name = TextPromptDialog.Ask(owner, FeedText.Rename.TrimEnd('…'), FeedText.NameLabel, feed.Name)?.Trim();
        if (string.IsNullOrEmpty(name) || name == feed.Name) return;
        feed.Name = name;
        E.Feeds.Saved();
    }

    public static bool RemoveFeed(Feed feed)
    {
        if (ChoiceDialog.Ask(Owner, FeedText.RemoveFeed.TrimEnd('…'), FeedText.RemoveFeedQuestion(feed.Name), FeedText.RemoveFeed.TrimEnd('…')) != 0) return false;
        return E.Feeds.Remove(feed.Id);
    }

    // ───────────────────────── right-click a folder of feeds ─────────────────────────

    public static void FillFolderMenu(ItemsControl menu, MainViewModel vm, string folder)
    {
        var book = E.Config.Feeds;
        Fill(menu, FeedText.FolderMenu, word => word switch
        {
            FeedText.MarkAllRead => ReaderMenus.Item(word, () =>
            {
                var ids = FeedBook.In(book, folder).Select(f => f.Id).ToList();
                if (ids.Count > 0) E.Feeds.MarkAllRead(ids);
            }),
            FeedText.Rename => ReaderMenus.Item(word, () =>
            {
                if (AskFolderName(folder, renaming: folder) is not { } name || name == folder) return;
                if (FeedBook.RenameFolder(book, folder, name)) E.Feeds.Saved();
            }),
            FeedText.RemoveFolder => ReaderMenus.Item(word, () =>
            {
                var title = FeedText.RemoveFolder.TrimEnd('…');
                if (ChoiceDialog.Ask(Owner, title, FeedText.RemoveFolderQuestion(folder, FeedBook.In(book, folder).Count), title) != 0) return;
                if (FeedBook.RemoveFolder(book, folder)) E.Feeds.Saved();
            }),
            _ => null,
        });
    }

    /// <summary>Asks for the name of a folder until it can be used. Null when the question was closed.</summary>
    private static string? AskFolderName(string start, string? renaming = null)
    {
        if (Owner is not { } owner) return null;
        var typed = start;
        while (true)
        {
            var name = TextPromptDialog.Ask(owner, (renaming == null ? FeedText.AddFolder : FeedText.Rename).TrimEnd('…'), FeedText.FolderNameLabel, typed)?.Trim();
            if (name == null) return null;
            var problem = FeedBook.FolderProblem(E.Config.Feeds, name, renaming);
            if (problem.Length == 0) return name;
            Ui.Error(FeedText.FolderLabel, problem, owner);
            typed = name;
        }
    }

    public static void AddFolder()
    {
        if (AskFolderName("") is not { } name) return;
        if (FeedBook.AddFolder(E.Config.Feeds, name)) E.Feeds.Saved();
    }

    // ───────────────────────── right-click the Feeds heading ─────────────────────────

    public static void FillHeadingMenu(ItemsControl menu, MainViewModel vm)
    {
        var any = E.Config.Feeds.List.Count > 0;
        Fill(menu, FeedText.HeadingMenu, word => word switch
        {
            FeedText.AddFeed => ReaderMenus.Item(word, () => AddFeed(vm)),
            FeedText.AddFolder => ReaderMenus.Item(word, AddFolder),
            FeedText.CheckAllNow => ReaderMenus.Item(word, () => E.Feeds.CheckNow(), gesture: "F5", enabled: any),
            FeedText.MarkEverythingRead => ReaderMenus.Item(word, () => E.Feeds.MarkAllRead(null), enabled: any),
            FeedText.BringIn => ReaderMenus.Item(word, () => BringIn(vm)),
            FeedText.SaveList => ReaderMenus.Item(word, () => SaveList(vm), enabled: any),
            FeedText.FeedsSettings => ReaderMenus.Item(word, OpenSettings),
            _ => null,
        });
    }

    /// <summary>"Add a feed…": the window, then the new feed's list.</summary>
    public static void AddFeed(MainViewModel vm, string folder = "")
    {
        if (FeedDialog.Add(Owner, folder) is not { } added) return;
        vm.EnsureFeedNav();
        vm.GoToFeed(added.Id);
    }

    public static void OpenSettings() => SettingsWindow.OpenAt(FeedText.SettingsPage, "RowFeeds");

    /// <summary>"Bring in a list of feeds…": the OPML file other feed readers write.</summary>
    public static void BringIn(MainViewModel? vm)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = FeedText.BringIn.TrimEnd('…'), Filter = FeedText.ListFilter, CheckFileExists = true };
        if (dialog.ShowDialog(Owner) != true) return;
        try
        {
            var info = new FileInfo(dialog.FileName);
            if (info.Length > FeedParser.MaxChars) throw new FeedFormatException(FeedText.NotAList);
            var feeds = FeedBook.FromOpml(File.ReadAllText(dialog.FileName), E.Config.Feeds);
            var (added, already) = E.Feeds.BringIn(feeds);
            vm?.EnsureFeedNav();
            Note(vm, FeedText.BroughtIn(added.Count, already));
        }
        catch (FeedFormatException ex) { Ui.Error(FeedText.SettingsPage, ex.Message, Owner); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Ui.Error(FeedText.SettingsPage, "Magpie could not read this file. " + ex.Message, Owner);
        }
    }

    /// <summary>"Save the list of feeds…".</summary>
    public static void SaveList(MainViewModel? vm)
    {
        var book = E.Config.Feeds;
        var dialog = new Microsoft.Win32.SaveFileDialog { Title = FeedText.SaveList.TrimEnd('…'), Filter = FeedText.ListFilter, FileName = FeedText.ListFileName, DefaultExt = ".opml", AddExtension = true };
        if (dialog.ShowDialog(Owner) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, FeedBook.ToOpml(book, DateTimeOffset.Now), new System.Text.UTF8Encoding(false));
            Note(vm, FeedText.SavedList(book.List.Count));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Ui.Error(FeedText.SettingsPage, "Magpie could not save the list. " + ex.Message, Owner);
        }
    }

    private static void Note(MainViewModel? vm, string text)
    {
        vm ??= (Application.Current.MainWindow as MainWindow)?.DataContext as MainViewModel;
        vm?.ShowNote(text);
    }

    // ───────────────────────── right-click an item ─────────────────────────

    public static void FillItemMenu(ItemsControl menu, MainViewModel vm, FeedRow row)
    {
        var one = new[] { row };
        Fill(menu, FeedText.ItemMenu, word => word switch
        {
            FeedText.OpenInBrowser => ReaderMenus.Item(word, () => vm.FeedOpenInBrowser(one), gesture: "B", enabled: row.HasLink),
            FeedText.CopyLink => ReaderMenus.Item(word, () => vm.FeedCopyLink(row), enabled: row.HasLink),
            FeedText.ShareByEmail => ReaderMenus.Item(word, () => vm.FeedShare(row), gesture: "F", enabled: vm.HasAccounts),
            FeedText.MarkUnread => ReaderMenus.Item(row.IsUnread ? FeedText.MarkRead : FeedText.MarkUnread, () => vm.FeedSetRead(one, row.IsUnread), gesture: "U"),
            FeedText.Pin => ReaderMenus.Item(row.IsPinned ? FeedText.Unpin : FeedText.Pin, () => vm.FeedSetPinned(one, !row.IsPinned), gesture: "P"),
            FeedText.MarkOlderRead => ReaderMenus.Item(word, () => vm.FeedMarkOlderRead(row)),
            FeedText.Remove => ReaderMenus.Item(word, () => vm.FeedRemove(one), gesture: "Del"),
            _ => null,
        });
    }

    private static void Copy(string text)
    {
        try { Clipboard.SetText(text); }
        catch (System.Runtime.InteropServices.ExternalException ex) { Log.Warn("copy: " + ex.Message); }
    }
}
