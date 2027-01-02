using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Magpie.App.Views;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Design MA1 revision 2, option A with keys K1 (queue 68): the short list under the title bar's Menu button. The
/// same list opens on a right-click of the Settings gear. The words, the order and the letters are Core
/// (<see cref="QuickMenu"/>); this class draws the list and runs a line.
/// </summary>
public static class QuickMenuActions
{
    /// <summary>What runs a line. The on-screen test puts its own in to see which line was picked.</summary>
    public static Action<string, UpdateService?> Runner { get; set; } = RunLine;

    /// <summary>Which of Ctrl, Alt and Shift are held down. The on-screen test puts its own in: it can raise a key, but it cannot hold one down.</summary>
    public static Func<ModifierKeys> Held { get; set; } = () => Keyboard.Modifiers;

    /// <summary>
    /// What puts a built list on the screen. The on-screen test puts its own in: its main window is never shown, and
    /// Windows does not open a list under a button that is not on a screen.
    /// </summary>
    public static Action<ContextMenu> Shower { get; set; } = menu => menu.IsOpen = true;

    /// <summary>What says a line with one link (<see cref="Say"/>). The on-screen test puts its own in.</summary>
    public static Action<string, string, Action> Notice { get; set; } = (text, link, run) => Say(AppServices.Main, text, link, run);

    /// <summary>What shows a line in a small box with OK. The on-screen test puts its own in: a box would wait for a click.</summary>
    public static Action<string> Box { get; set; } = text =>
        // After the key or the click that led here is through: a box that waits must not open inside the closing list's own key.
        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (Ui.ActiveWindow is { } owner) MessageBox.Show(owner, text, QuickMenu.UpdateTitle, MessageBoxButton.OK, MessageBoxImage.Information);
        }));

    /// <summary>The list that is open now, if any: a second Alt+M closes it.</summary>
    public static ContextMenu? Current { get; private set; }

    // The mouse press that closed the open list: the button that list hung under, and the time of the press.
    private static FrameworkElement? _pressedOn;
    private static int _pressedAt;

    // The keyboard was inside a web part (the text of an open email) when the list opened, and the list's button took
    // it for the list: the window it happened in, that button, the listener that watches where the keyboard goes
    // next, and the part.
    private static (Window Window, FrameworkElement Anchor, KeyboardFocusChangedEventHandler Watch, HwndHost Part)? _lent;

    /// <summary>
    /// Says a line with one link on the strip under the list of emails. Calendar and Contacts hide that list and its
    /// strip with it, so there the line is said in a small box instead — with no link: the Menu is one key away.
    /// </summary>
    public static void Say(ViewModels.MainViewModel? main, string text, string link, Action run)
    {
        if (main == null) return;
        if (main.IsMailView) main.ShowLinkToast(text, link, run);
        else Box(text);
    }

    /// <summary>Opens the list under a title bar button, its right edge in line with the button.</summary>
    public static ContextMenu Open(FrameworkElement anchor, UpdateService? updates)
    {
        if (Current is { IsOpen: true } open) Close(open);   // a list that is still open closes first
        var menu = Build(updates);
        menu.PlacementTarget = anchor;
        menu.Placement = PlacementMode.Custom;
        menu.CustomPopupPlacementCallback = (popup, target, _) => new[]
        {
            new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(0, target.Height), PopupPrimaryAxis.Horizontal),
        };
        // A press outside the open list closes it; Windows' own menu code does that. When the press is on the list's
        // own button, the click it starts would open the list again, so the press is noted for ClosedByPress.
        menu.AddHandler(Mouse.PreviewMouseDownOutsideCapturedElementEvent,
            new MouseButtonEventHandler((_, e) => { _pressedOn = anchor; _pressedAt = e.Timestamp; }), true);
        if (BorrowKeyboard(anchor) is { } owed)
            // The list is gone and a web part has the keyboard already (a click inside the email closed the list):
            // nothing is owed any more. While the list's button has the keyboard, or a window the picked line opened
            // or another program is in front, the watch stays: it gives the keyboard back when the button gets it.
            menu.Closed += (_, _) => { if (_lent is { } lent && ReferenceEquals(lent.Watch, owed) && WebPartWithKeyboard(lent.Window) != null) Settle(); };
        Shower(menu);
        return menu;
    }

    /// <summary>
    /// True when this press on a title bar button is the one that just closed the list hanging under that button. The
    /// button then leaves the press alone: a second click on the Menu button closes the list, it does not open it again.
    /// The press that closes the list and the press the button gets are one press, so they carry the same time.
    /// </summary>
    public static bool ClosedByPress(FrameworkElement anchor, int pressedAt)
    {
        if (!ReferenceEquals(_pressedOn, anchor) || _pressedAt != pressedAt) return false;
        _pressedOn = null;
        return true;
    }

    /// <summary>The web part of a window that has the keyboard now (the text of an open email, a feed item), if one has.</summary>
    public static HwndHost? WebPartWithKeyboard(Window window) =>
        (PresentationSource.FromVisual(window) as HwndSource)?.ChildKeyboardInputSinks.OfType<HwndHost>()
            .FirstOrDefault(part => ((IKeyboardInputSink)part).HasFocusWithin());

    /// <summary>
    /// After a click inside the text of an email the keyboard is inside a web part, and Windows sends every key there:
    /// a list opened then (a right-click on the gear, Alt+M) would get no letter, no arrow and no Esc. The list's
    /// button takes the keyboard first, which brings it back to Magpie's own window. When the list is gone the button
    /// has the keyboard again, and it goes on to the web part from there (<see cref="HandOn"/>).
    /// </summary>
    private static KeyboardFocusChangedEventHandler? BorrowKeyboard(FrameworkElement anchor)
    {
        Settle();   // a new list starts clean: whatever an earlier list still owed is void
        if (Window.GetWindow(anchor) is not { } window || WebPartWithKeyboard(window) is not { } part) return null;
        if (!anchor.Focus()) return null;
        KeyboardFocusChangedEventHandler watch = null!;
        watch = (_, e) =>
        {
            // Another part of the window took the keyboard (a click on a folder, say): nothing is owed any more.
            if (!ReferenceEquals(e.NewFocus, anchor)) { Settle(); return; }
            // The list's button has the keyboard: the list closed, or the window that the picked line opened was
            // closed and Magpie's window is in front again. The keyboard goes on to the web part once the key or the
            // click is through and the line that was picked has run (a picked line runs before this does).
            window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => HandOn(watch)));
        };
        window.AddHandler(Keyboard.GotKeyboardFocusEvent, watch, true);
        _lent = (window, anchor, watch, part);
        return watch;
    }

    /// <summary>
    /// The list's button has the keyboard and still owes it to the web part. It is handed on only while Magpie's
    /// window is in front and the button still holds it. A line that opens a window (Settings) leaves the keyboard
    /// with that window: the web view moves the keyboard into its own program a moment after it is asked to, and
    /// would take it away from a window that opened in between. The debt stays, and is paid when that window is
    /// closed and the button has the keyboard again.
    /// </summary>
    private static void HandOn(KeyboardFocusChangedEventHandler watch)
    {
        if (_lent is not { } lent || !ReferenceEquals(lent.Watch, watch)) return;   // paid or void meanwhile
        if (!lent.Window.IsActive || !lent.Anchor.IsKeyboardFocused) return;
        // The click that closed the list is on the list's own button, and the button is held down: it keeps the
        // keyboard. Taking it away now would let the button go, and its click would be lost (a left click on the
        // gear while the gear's list is open must still open Settings).
        if (lent.Anchor.IsMouseCaptured) { Settle(); return; }
        GiveKeyboardBack();
    }

    /// <summary>Nothing is owed any more: the listener goes.</summary>
    private static void Settle()
    {
        if (_lent is not { } lent) return;
        _lent = null;
        lent.Window.RemoveHandler(Keyboard.GotKeyboardFocusEvent, lent.Watch);
    }

    /// <summary>Gives the keyboard back to the web part the list's button took it from. Does nothing when nothing is owed.</summary>
    public static void GiveKeyboardBack()
    {
        if (_lent is not { } lent) return;
        Settle();
        lent.Part.Focus();
    }

    /// <summary>
    /// Closes the list from a key of its own. Where the keyboard is owed to a web part, the list's button takes it
    /// from the closing list, as it does when Windows closes a list; <see cref="HandOn"/> follows from there.
    /// </summary>
    private static void Close(ContextMenu menu)
    {
        menu.IsOpen = false;
        if (_lent is not { } lent) return;
        if (!lent.Anchor.IsKeyboardFocused) lent.Anchor.Focus();
        else lent.Window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => HandOn(lent.Watch)));
    }

    /// <summary>The five lines with their icons, keys and the two thin lines.</summary>
    public static ContextMenu Build(UpdateService? updates)
    {
        var menu = new ContextMenu { Tag = "QuickMenu" };
        AutomationProperties.SetName(menu, QuickMenu.ButtonName);
        foreach (var line in QuickMenu.Lines)
        {
            if (line.DividerBefore) menu.Items.Add(new Separator());
            menu.Items.Add(Line(menu, line, updates));
        }
        var altAlone = false;
        menu.PreviewKeyDown += (_, e) =>
        {
            // A list that one of its own keys has closed can still have the keyboard for a moment. It takes no key
            // then: the R typed right after the Alt+M that closed the list must not open Rules.
            if (!menu.IsOpen) { e.Handled = true; return; }
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            // Alt pressed anew while the list is open: Windows' own menu code would close the list on that key, and the
            // M of Alt+M would then open a new one. The list waits instead: Alt+M closes it, and so does letting Alt go
            // without another key (see the key-up below).
            if (e.Key == Key.System && (key is Key.LeftAlt or Key.RightAlt))
            {
                if (!e.IsRepeat) altAlone = true;
                e.Handled = true;
                return;
            }
            altAlone = false;
            var held = Held();
            // Alt+M held down repeats: the list must not close and open again while the keys are held.
            if (e.IsRepeat && key == Key.M && held == ModifierKeys.Alt) { e.Handled = true; return; }
            if (OnKey(menu, key, held, updates)) e.Handled = true;
        };
        menu.PreviewKeyUp += (_, e) =>
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (!altAlone || key is not (Key.LeftAlt or Key.RightAlt)) return;
            // Alt was pressed and let go with no other key: the list closes, as a menu does elsewhere in Windows.
            altAlone = false;
            Close(menu);
            e.Handled = true;
        };
        menu.Opened += (_, _) => Current = menu;
        menu.Closed += (_, _) => { if (ReferenceEquals(Current, menu)) Current = null; };
        return menu;
    }

    private static MenuItem Line(ContextMenu menu, QuickMenuLine line, UpdateService? updates)
    {
        var isUpdate = line.Id == QuickMenu.Update;
        var newVersion = isUpdate && updates?.IsUpdateVisible == true;
        var item = new MenuItem { Tag = line.Id, InputGestureText = line.Key, Icon = new IconChip { Icon = line.Icon, Size = 18 } };
        if (newVersion)
        {
            var words = new StackPanel { Orientation = Orientation.Horizontal };
            words.Children.Add(new TextBlock { Text = line.Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            var tag = VersionHistoryWindow.Chip(QuickMenu.NewTag, "Brush.Update.Available.Background", "Brush.Update.Available.Background", "Brush.Update.Available.Text", bold: true);
            tag.Margin = new Thickness(0);
            words.Children.Add(tag);
            item.Header = words;
            item.ToolTip = QuickMenu.UpdateNew;
        }
        else item.Header = line.Text;
        AutomationProperties.SetName(item, QuickMenu.Spoken(line, newVersion));
        // The version window does not open while Magpie is checking for, downloading or installing a version; a line
        // that would do nothing is greyed out and says why.
        if (isUpdate && (updates == null || !updates.CanOpenVersionWindow))
        {
            item.IsEnabled = false;
            item.ToolTip = QuickMenu.UpdateBusy;
            ToolTipService.SetShowOnDisabled(item, true);
        }
        item.Click += (_, _) => Runner(line.Id, updates);
        return item;
    }

    /// <summary>
    /// A key while the list is open: R, T, S or U picks its line (keys K1), Alt+M closes the list again. True when
    /// the key was used. The letter also works with Alt still held from Alt+M; with Ctrl held it is left alone.
    /// Ctrl+, opens Settings from the open list too: the list has the keyboard while it is open, so the main
    /// window's own Ctrl+, never sees the key, and the Settings line shows it.
    /// </summary>
    public static bool OnKey(ContextMenu menu, Key key, ModifierKeys modifiers, UpdateService? updates)
    {
        if (key == Key.M && modifiers == ModifierKeys.Alt) { Close(menu); return true; }
        if (key == Key.OemComma && modifiers == ModifierKeys.Control)
        {
            Close(menu);
            Runner(QuickMenu.Settings, updates);
            return true;
        }
        if (modifiers is not (ModifierKeys.None or ModifierKeys.Shift or ModifierKeys.Alt) || key < Key.A || key > Key.Z) return false;
        var line = QuickMenu.ForLetter(key.ToString());
        if (line == null) return false;
        var item = menu.Items.OfType<MenuItem>().FirstOrDefault(i => (string?)i.Tag == line.Id);
        if (item is not { IsEnabled: true }) return true;   // the letter is the line's, even while the line is greyed out
        Close(menu);
        Runner(line.Id, updates);
        return true;
    }

    /// <summary>
    /// Opens what a line stands for. Settings stays shut during a version change, as it does for the gear. The version
    /// window does not open while Magpie is busy with a version; the line is greyed out then, but Magpie's own check
    /// for updates can start while the list is already open, so a line that was on can still land here: it says why,
    /// with a link that tries again.
    /// </summary>
    public static void RunLine(string id, UpdateService? updates)
    {
        var line = QuickMenu.Find(id);
        if (line == null) return;
        if (line.Id == QuickMenu.Update)
        {
            if (updates is { CanOpenVersionWindow: true }) updates.OpenUpdateWindowCommand.Execute(null);
            else Notice(QuickMenu.UpdateBusy, QuickMenu.TryAgain, () => Runner(QuickMenu.Update, AppServices.Updates ?? updates));
            return;
        }
        SettingsWindow.Open(line.Page);
    }
}
