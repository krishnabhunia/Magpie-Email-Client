using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core.Feeds;

namespace Magpie.App;

/// <summary>Design RS1 (option A): the FEEDS section of the sidebar, its menus, and the keys of a feed view.</summary>
public partial class MainWindow
{
    private void OnAddFeed(object sender, RoutedEventArgs e) => FeedActions.AddFeed(_vm);

    /// <summary>The arrow on a folder of feeds: shows or hides its feeds (the line itself lists their items).</summary>
    private void OnFeedFolderToggle(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NavItem item }) _vm.ToggleFeedFolder(item);
        e.Handled = true;
    }

    private void OnFeedsHeadingMenuOpened(object sender, RoutedEventArgs e)
    {
        var menu = (ContextMenu)sender;
        menu.Items.Clear();
        FeedActions.FillHeadingMenu(menu, _vm);
    }

    private void OnFeedMenuOpened(object sender, RoutedEventArgs e)
    {
        var menu = (ContextMenu)sender;
        menu.Items.Clear();
        if (menu.PlacementTarget is not FrameworkElement { DataContext: NavItem item }) { menu.IsOpen = false; return; }
        if (item.IsFeedFolder) FeedActions.FillFolderMenu(menu, _vm, item.Path);
        else if (item.IsFeed && FeedBook.Find(AppServices.Engine.Config.Feeds, item.Path) is { } feed) FeedActions.FillFeedMenu(menu, _vm, feed);
        else menu.IsOpen = false;
    }

    /// <summary>An alert about new feed items was clicked: that feed's list.</summary>
    public void OpenFeed(string feedId)
    {
        _vm.IsCalendarView = false;
        _vm.IsContactsView = false;
        _vm.EnsureFeedNav();
        _vm.GoToFeed(feedId);
    }

    /// <summary>
    /// Esc or Down in the search box while a list of feed items is the one to go to (the list of emails is hidden in
    /// a feed view and cannot take the keyboard). True when a list of feed items took the key.
    /// </summary>
    public bool OnFeedSearchKey(Key key)
    {
        if (key is not (Key.Escape or Key.Down)) return false;
        switch (_vm.FeedSearchKey(key == Key.Down))
        {
            case FeedSearchKeyList.FeedView: FeedItemsView.TakeKeyboard(); return true;
            case FeedSearchKeyList.PinnedGroup: PinnedFeedList.TakeKeyboard(); return true;
            default: return false;
        }
    }

    /// <summary>
    /// The keys of a feed item (section 4.1): J / K next and previous, U read or unread, P pin, B open in the browser,
    /// F share by email, Del remove, / search. True when the key was used. R and A do nothing on a feed item: it has
    /// no sender to answer.
    /// </summary>
    private bool OnFeedKey(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _vm.HasFeedTicks) { _vm.ClearFeedTicks(); return true; }
        if (e.Key == Key.Escape && _vm.IsFeedView && _vm.SearchText.Length > 0) { _vm.SearchText = ""; return true; }   // Esc clears the search, as in a mail list
        if (Keyboard.Modifiers != ModifierKeys.None) return false;
        var open = _vm.FeedSelected;
        switch (e.Key)
        {
            case Key.OemQuestion: SearchBox.Focus(); return true;
            case Key.J: _vm.FeedStep(1); return true;
            case Key.K: _vm.FeedStep(-1); return true;
            case Key.U when open != null: _vm.FeedSetRead(new[] { open }, open.IsUnread); return true;
            case Key.P when open != null: _vm.FeedSetPinned(new[] { open }, !open.IsPinned); return true;
            case Key.B: _vm.FeedOpenInBrowser(_vm.FeedTargets()); return true;
            case Key.F when open != null: _vm.FeedShare(open); return true;
            case Key.Delete: _vm.FeedRemove(_vm.FeedTargets()); return true;
            case Key.R or Key.A or Key.E or Key.S or Key.L: return _vm.IsFeedView;   // mail keys: nothing happens in a feed view
            default: return false;
        }
    }
}
