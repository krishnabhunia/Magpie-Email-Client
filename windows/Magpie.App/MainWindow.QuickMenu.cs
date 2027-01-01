using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Magpie.App.Services;
using Magpie.Core.Settings;

namespace Magpie.App;

/// <summary>
/// Design MA1 (revision 2, option A with the keys K1): the Menu button of the title bar, its list and its keys.
/// The list itself is built by <see cref="QuickMenuActions"/>; the words and the keys are Core's <see cref="QuickMenu"/>.
/// </summary>
public partial class MainWindow
{
    /// <summary>True while the list hangs under the Menu button (a click on it, or Alt+M), not at the pointer.</summary>
    private bool _quickMenuUnderButton;

    private UpdateService? QuickMenuUpdates => UpdateHost.DataContext as UpdateService;

    /// <summary>The names and tooltips of the two buttons are Core's, so they name the same keys as the list and the Keyboard shortcuts page.</summary>
    private void InitQuickMenu()
    {
        MenuButton.ToolTip = QuickMenu.ButtonTip;
        AutomationProperties.SetName(MenuButton, QuickMenu.ButtonName);
        SettingsButton.ToolTip = QuickMenu.GearTip;
        AutomationProperties.SetName(SettingsButton, QuickMenu.GearName);
        // A right-click on the gear (or the menu key on it): WPF opens the list by itself, at the pointer. The lines
        // are put in just before, so the list has its full size when Windows finds a place for it on the screen.
        SettingsButton.ContextMenuOpening += (_, _) => QuickMenuActions.Fill(QuickMenuList, QuickMenuUpdates);
    }

    private void OnMenuButton(object sender, RoutedEventArgs e) => OpenQuickMenu();

    /// <summary>The list under the Menu button, its right edge on the button's right edge.</summary>
    public void OpenQuickMenu()
    {
        if (QuickMenuList.IsOpen) return;
        QuickMenuActions.Fill(QuickMenuList, QuickMenuUpdates);
        _quickMenuUnderButton = true;
        // All three every time: a right-click on the gear leaves "at the pointer" behind on the same list.
        QuickMenuList.PlacementTarget = MenuButton;
        QuickMenuList.Placement = PlacementMode.Custom;
        QuickMenuList.CustomPopupPlacementCallback = PlaceQuickMenu;
        QuickMenuList.IsOpen = true;
    }

    /// <summary>Right-aligned under the button, which sits near the window's right edge; left-aligned when that would leave the screen.</summary>
    private static CustomPopupPlacement[] PlaceQuickMenu(Size popupSize, Size targetSize, Point offset) =>
        new[]
        {
            new CustomPopupPlacement(new Point(targetSize.Width - popupSize.Width, targetSize.Height + 4), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(0, targetSize.Height + 4), PopupPrimaryAxis.Horizontal),
        };

    private void OnQuickMenuOpened(object sender, RoutedEventArgs e)
    {
        if (!_quickMenuUnderButton) return;   // opened by a right-click on the gear: the Menu button stays as it is
        // The Menu button keeps its pointed-at look while its list hangs under it.
        MenuButton.SetResourceReference(BackgroundProperty, "Brush.TitleBar.Hover");
        MenuButton.SetResourceReference(ForegroundProperty, "Brush.TitleBar.Text");
    }

    private void OnQuickMenuClosed(object sender, RoutedEventArgs e)
    {
        _quickMenuUnderButton = false;
        MenuButton.ClearValue(BackgroundProperty);
        MenuButton.ClearValue(ForegroundProperty);
    }

    /// <summary>
    /// The keys of the Menu, before every other key of the main window; true when the key is not for the rest of
    /// the window. The rule itself is Core's <see cref="QuickMenu.KeyPressed"/>. While the list is open its letters
    /// come first: R, S and U are mail keys further down (Reply, Snooze, Mark as unread), and a key typed in an open
    /// list passes through this window before the list sees it.
    /// </summary>
    private bool HandleQuickMenuKey(KeyEventArgs e)
    {
        // With Alt held, WPF hands the letter over as a system key; from inside the open email it comes as the key itself.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var held = Keyboard.Modifiers;
        char? letter = key is >= Key.A and <= Key.Z ? (char)('A' + (key - Key.A)) : null;
        var step = QuickMenu.KeyPressed(QuickMenuList.IsOpen, letter, comma: key == Key.OemComma,
            alt: held.HasFlag(ModifierKeys.Alt), ctrl: held.HasFlag(ModifierKeys.Control),
            shift: held.HasFlag(ModifierKeys.Shift), windows: held.HasFlag(ModifierKeys.Windows));
        switch (step.Key)
        {
            case QuickMenuKey.NotForMenu:
                return false;
            case QuickMenuKey.LeftToList:
                return true;
            case QuickMenuKey.Swallow:
                e.Handled = true;
                return true;
            case QuickMenuKey.PickLine:
                e.Handled = true;
                QuickMenuActions.Press(QuickMenuList, step.Line!.Line);
                return true;
            case QuickMenuKey.OpenList:
                e.Handled = true;
                // Not inside the key itself: from an open email the key arrives while the email's browser waits for the answer.
                if (!e.IsRepeat) Dispatcher.BeginInvoke(new Action(OpenQuickMenuFromKeys), DispatcherPriority.Input);
                return true;
            default:   // OpenSettings
                e.Handled = true;
                if (!e.IsRepeat) Dispatcher.BeginInvoke(new Action(() => QuickMenuActions.Run(QuickMenuLine.Settings, QuickMenuUpdates)), DispatcherPriority.Input);
                return true;
        }
    }

    private void OpenQuickMenuFromKeys()
    {
        // The keyboard may be inside the open email, which is a browser of its own: the letter that follows would
        // then go to the email and not to the list. The Menu button takes the keyboard first.
        MenuButton.Focus();
        OpenQuickMenu();
    }
}
