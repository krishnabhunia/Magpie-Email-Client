using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core.Settings;
using Magpie.Core.Updates;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Design MA1 revision 2, option A with keys K1 (queue 68): the Menu button of the title bar and its list. The
    /// list is built, opened in Light and in Dark, and its lines and letters are run against a stand-in, so neither
    /// Settings nor the version window opens here.
    /// </summary>
    private static void CheckQuickMenu(MainWindow window)
    {
        var button = window.FindName("MenuButton") as Button;
        var gear = window.FindName("SettingsButton") as Button;
        Assert(button != null && AutomationProperties.GetName(button) == QuickMenu.ButtonName && (string)button.ToolTip == QuickMenu.ButtonTip,
            "The title bar has a Menu button named Menu with the Alt+M tooltip");
        Assert(gear != null && (string)gear.ToolTip == QuickMenu.SettingsTip && AutomationProperties.GetName(gear) == "Settings",
            "The Settings gear names its key and its right-click");
        var bar = (Panel)button!.Parent;
        Assert(ReferenceEquals(gear!.Parent, bar) && bar.Children.IndexOf(button) == bar.Children.IndexOf(gear) - 1,
            "The Menu button sits just left of the Settings gear");
        Assert(bar.Children.IndexOf((UIElement)window.FindName("UpdateHost")) > bar.Children.IndexOf(gear),
            "The green update button stays to the right of the gear");
        Assert(button.Style == gear.Style && (string)button.Content == "\uE700", "The Menu button is one more title bar button, drawn as three lines");

        Assert(MainWindow.IsQuickMenuKey(Key.System, Key.M, ModifierKeys.Alt) && MainWindow.IsQuickMenuKey(Key.M, Key.None, ModifierKeys.Alt)
            && !MainWindow.IsQuickMenuKey(Key.M, Key.None, ModifierKeys.None) && !MainWindow.IsQuickMenuKey(Key.System, Key.M, ModifierKeys.Alt | ModifierKeys.Control)
            && !MainWindow.IsQuickMenuKey(Key.System, Key.N, ModifierKeys.Alt) && !MainWindow.IsQuickMenuKey(Key.M, Key.None, ModifierKeys.Control),
            "Alt+M, and only Alt+M, opens the Menu");

        var service = new UpdateService();
        var releaseField = typeof(UpdateService).GetField("_release", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var picked = new List<string>();
        var realRunner = QuickMenuActions.Runner;
        var wasDark = ThemeManager.IsDark;
        QuickMenuActions.Runner = (id, _) => picked.Add(id);
        try
        {
            // Nothing newer: five lines, two thin lines, no tag.
            service.State = UpdateState.UpToDate;
            var menu = QuickMenuActions.Build(service);
            var lines = menu.Items.OfType<MenuItem>().ToList();
            Assert(menu.Items.Count == 7 && lines.Count == 5 && menu.Items[3] is Separator && menu.Items[5] is Separator,
                "The list has five lines with a thin line before Update or downgrade and before Settings");
            Assert(lines.Select(l => (string)l.Tag).SequenceEqual(QuickMenu.Lines.Select(l => l.Id))
                && lines.Select(l => l.InputGestureText).SequenceEqual(new[] { "R", "T", "S", "U", "Ctrl+," })
                && lines.Select(l => l.Header as string).SequenceEqual(QuickMenu.Lines.Select(l => l.Text)),
                "Each line shows its words and its key in the order of the design");
            Assert(lines.Select(l => (l.Icon as IconChip)?.Icon).SequenceEqual(new[] { "rules", "templates", "signature", "update", "general" }),
                "Each line carries the icon of its Settings page");
            Assert(lines.All(l => l.IsEnabled) && AutomationProperties.GetName(lines[3]) == "Update or downgrade, U",
                "With nothing newer the Update line is there, without a tag: the way in that is always there");

            // Light and Dark: the list opens and every line is drawn.
            foreach (var dark in new[] { false, true })
            {
                ThemeManager.SetMode(dark ? ThemeMode.Dark : ThemeMode.Light);
                var shown = QuickMenuActions.Build(service);
                shown.Placement = PlacementMode.Absolute;
                shown.HorizontalOffset = -4000;
                shown.VerticalOffset = -4000;
                shown.IsOpen = true;
                try
                {
                    shown.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                    shown.UpdateLayout();
                    var drawn = shown.Items.OfType<MenuItem>().ToList();
                    Assert(shown.IsOpen && ReferenceEquals(QuickMenuActions.Current, shown) && drawn.All(l => l.ActualHeight > 0 && l.ActualWidth > 0),
                        "The Menu list opens and draws its five lines in " + (dark ? "Dark" : "Light"));
                    Assert(drawn.All(l => Descendants(l).OfType<TextBlock>().Any(t => t.Text == l.InputGestureText)),
                        "Every line shows its key at the right in " + (dark ? "Dark" : "Light"));
                    Assert(QuickMenuActions.OnKey(shown, Key.M, ModifierKeys.Alt, service) && !shown.IsOpen, "Alt+M closes the open list again");
                }
                finally { shown.IsOpen = false; }
            }

            // The letters (keys K1) and a click.
            foreach (var (key, id) in new[] { (Key.R, QuickMenu.Rules), (Key.T, QuickMenu.Templates), (Key.S, QuickMenu.Signatures), (Key.U, QuickMenu.Update) })
            {
                picked.Clear();
                Assert(QuickMenuActions.OnKey(QuickMenuActions.Build(service), key, ModifierKeys.None, service) && picked.SequenceEqual(new[] { id }),
                    key + " picks " + id + " while the list is open");
            }
            picked.Clear();
            Assert(QuickMenuActions.OnKey(QuickMenuActions.Build(service), Key.T, ModifierKeys.Alt, service) && picked.SequenceEqual(new[] { QuickMenu.Templates }),
                "The letter also works with Alt still held from Alt+M");
            picked.Clear();
            var quiet = QuickMenuActions.Build(service);
            Assert(!QuickMenuActions.OnKey(quiet, Key.A, ModifierKeys.None, service) && !QuickMenuActions.OnKey(quiet, Key.R, ModifierKeys.Control, service)
                && !QuickMenuActions.OnKey(quiet, Key.Down, ModifierKeys.None, service) && !QuickMenuActions.OnKey(quiet, Key.OemComma, ModifierKeys.None, service)
                && !QuickMenuActions.OnKey(quiet, Key.OemComma, ModifierKeys.Control | ModifierKeys.Shift, service) && !QuickMenuActions.OnKey(quiet, Key.S, ModifierKeys.Control, service)
                && picked.Count == 0,
                "Other keys are left to the list: arrows, Enter and Esc work as in any menu");
            // Found in review: the Settings line shows Ctrl+, and the open list has the keyboard, so the key must work there too.
            Assert(QuickMenuActions.OnKey(QuickMenuActions.Build(service), Key.OemComma, ModifierKeys.Control, service) && picked.SequenceEqual(new[] { QuickMenu.Settings }),
                "Ctrl+, opens Settings while the list is open");
            picked.Clear();
            foreach (var line in quiet.Items.OfType<MenuItem>()) line.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert(picked.SequenceEqual(QuickMenu.Lines.Select(l => l.Id)), "A click on a line runs that line");

            // A newer version is out: the Update line carries New, the same moment the green button appears.
            var newer = AppVersion.TryParse((int.Parse(UpdateService.Current.ToString().Split('.')[0]) + 1) + ".0.0")!;
            releaseField.SetValue(service, new ReleaseInfo { Version = newer });
            service.State = UpdateState.Available;
            var offer = QuickMenuActions.Build(service).Items.OfType<MenuItem>().Single(l => (string)l.Tag == QuickMenu.Update);
            Assert(service.IsUpdateVisible && offer.Header is StackPanel words
                && words.Children.OfType<TextBlock>().Single().Text == "Update or downgrade…"
                && words.Children.OfType<Border>().Single().Child is TextBlock { Text: QuickMenu.NewTag }
                && AutomationProperties.GetName(offer) == "Update or downgrade, new version out, U" && offer.IsEnabled,
                "While a newer version is out the Update line carries the New tag");
            Assert(QuickMenuActions.Build(service).Items.OfType<MenuItem>().Where(l => (string)l.Tag != QuickMenu.Update).All(l => l.Header is string),
                "Only the Update line carries a tag");

            // Busy with a version: the line is greyed out and says why; its letter does nothing.
            service.State = UpdateState.Downloading;
            var busyMenu = QuickMenuActions.Build(service);
            var busy = busyMenu.Items.OfType<MenuItem>().Single(l => (string)l.Tag == QuickMenu.Update);
            picked.Clear();
            Assert(!service.CanOpenVersionWindow && !busy.IsEnabled && (string)busy.ToolTip == QuickMenu.UpdateBusy && ToolTipService.GetShowOnDisabled(busy)
                && QuickMenuActions.OnKey(busyMenu, Key.U, ModifierKeys.None, service) && picked.Count == 0,
                "While Magpie is busy with a version the Update line is greyed out and says why");
            Assert(QuickMenuActions.OnKey(busyMenu, Key.R, ModifierKeys.None, service) && picked.SequenceEqual(new[] { QuickMenu.Rules }),
                "The other lines still work while Magpie is busy with a version");

            // No update service at all (it starts a moment after the window): the list still opens, the Update line waits.
            var early = QuickMenuActions.Build(null).Items.OfType<MenuItem>().Single(l => (string)l.Tag == QuickMenu.Update);
            Assert(!early.IsEnabled, "Before updates have started the Update line waits");

            CheckQuickMenuHookUp(window, button, gear, service, picked);
        }
        finally
        {
            QuickMenuActions.Runner = realRunner;
            ThemeManager.SetMode(wasDark ? ThemeMode.Dark : ThemeMode.Light);
        }
    }

    /// <summary>
    /// The real button, the real gear and real keys (35.0.1). Found in review of 30.0.0: the checks above click no
    /// button and press no key, so the hook-up of the Menu button, the gear's right-click, Alt+M and Ctrl+, could all
    /// be taken out and every check would still pass. Here the events are raised on the real controls.
    /// </summary>
    private static void CheckQuickMenuHookUp(MainWindow window, Button button, Button gear, UpdateService service, List<string> picked)
    {
        var (realShower, realHeld, realNotice) = (QuickMenuActions.Shower, QuickMenuActions.Held, QuickMenuActions.Notice);
        var under = new List<UIElement?>();
        var held = ModifierKeys.None;
        var said = new List<(string Text, string Link, Action Run)>();
        // A key event needs a window that is on a screen to say where it came from; the main window of this test is not shown.
        var probe = new Window { Width = 40, Height = 40, ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None, Left = -3000, Top = -3000 };
        QuickMenuActions.Held = () => held;
        QuickMenuActions.Notice = (text, link, run) => said.Add((text, link, run));
        // Windows opens no list under a button that is not on a screen, so the list is put off-screen by itself. The
        // button it was opened for is noted first.
        QuickMenuActions.Shower = list =>
        {
            under.Add(list.PlacementTarget);
            list.PlacementTarget = null;
            list.Placement = PlacementMode.Absolute;
            list.HorizontalOffset = -4000;
            list.VerticalOffset = -4000;
            list.IsOpen = true;
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        };
        ContextMenu Opened(string how, UIElement anchor)
        {
            Assert(QuickMenuActions.Current is { IsOpen: true } && under.Count > 0 && ReferenceEquals(under[^1], anchor), how + " opens the list under that button");
            return QuickMenuActions.Current!;
        }
        void Click() => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        try
        {
            probe.Show();

            // A click on the Menu button, then a letter pressed in the open list.
            Click();
            var list = Opened("A click on the Menu button", button);
            picked.Clear();
            var letter = MenuKey(list, Key.R);
            list.RaiseEvent(letter);
            Assert(letter.Handled && !list.IsOpen && picked.SequenceEqual(new[] { QuickMenu.Rules }), "R pressed in the open list picks Rules and closes the list");

            // A second click on the Menu button. A press outside an open list closes it, and the press the button then
            // gets is that same press: it carries the same time, and the button leaves it alone. In 30.0.0 the click
            // opened the list again.
            Click();
            list = Opened("A click on the Menu button", button);
            const int pressedAt = 771001;
            list.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, pressedAt, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownOutsideCapturedElementEvent });
            list.IsOpen = false;   // on a PC Windows' own menu code has closed the list by now; no mouse is held here
            Assert(!QuickMenuActions.ClosedByPress(gear, pressedAt), "A press that closed the Menu button's list is not the gear's");
            var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, pressedAt, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent };
            button.RaiseEvent(press);
            Assert(press.Handled, "The press that closed the list is not taken by the Menu button: a second click closes the list and does not open it again");
            var same = new MouseButtonEventArgs(Mouse.PrimaryDevice, pressedAt, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent };
            button.RaiseEvent(same);
            var next = new MouseButtonEventArgs(Mouse.PrimaryDevice, pressedAt + 400, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent };
            button.RaiseEvent(next);
            Assert(!same.Handled && !next.Handled, "Only that one press is left alone: the next press is the button's again");

            // Alt+M in the main window opens the list under the Menu button; Alt+M again, in the open list, closes it.
            held = ModifierKeys.Alt;
            var altM = MenuKey(probe, Key.M, system: true);
            window.RaiseEvent(altM);
            list = Opened("Alt+M in the main window", button);
            Assert(altM.Handled, "Alt+M is used up by the main window");
            var lists = under.Count;
            var again = MenuKey(list, Key.M, system: true);
            list.RaiseEvent(again);
            Assert(again.Handled && !list.IsOpen && under.Count == lists, "A second Alt+M closes the list");
            // The closed list can still have the keyboard for a moment: a letter typed then picks nothing.
            picked.Clear();
            var late = MenuKey(list, Key.R);
            list.RaiseEvent(late);
            Assert(late.Handled && picked.Count == 0, "A letter that still reaches the closed list picks nothing");

            // Alt let go and pressed anew while the list is open, then M. In 30.0.0 Windows closed the list on the Alt
            // and the M opened a new one, so the list never went away.
            Click();
            list = Opened("A click on the Menu button", button);
            lists = under.Count;
            var alt = MenuKey(list, Key.LeftAlt, system: true);
            list.RaiseEvent(alt);
            Assert(alt.Handled && list.IsOpen, "Alt pressed anew leaves the list open: the M that follows must find it");
            var m = MenuKey(list, Key.M, system: true);
            list.RaiseEvent(m);
            Assert(m.Handled && !list.IsOpen && under.Count == lists, "Alt, then M, closes the list and opens no second one");

            // Alt pressed and let go with no other key closes the list, as a menu does elsewhere in Windows.
            held = ModifierKeys.None;
            Click();
            list = Opened("A click on the Menu button", button);
            list.RaiseEvent(MenuKey(list, Key.LeftAlt, system: true));
            var up = MenuKey(list, Key.LeftAlt, down: false, system: true);
            list.RaiseEvent(up);
            Assert(up.Handled && !list.IsOpen, "Alt pressed and let go closes the list");
            // Alt still held from the Alt+M that opened the list, then let go: the list stays.
            Click();
            list = Opened("A click on the Menu button", button);
            var letGo = MenuKey(list, Key.LeftAlt, down: false, system: true);
            list.RaiseEvent(letGo);
            Assert(!letGo.Handled && list.IsOpen, "Letting go of the Alt that opened the list leaves it open");
            // Alt, then a letter, then Alt let go: the letter picks its line.
            held = ModifierKeys.Alt;
            picked.Clear();
            list.RaiseEvent(MenuKey(list, Key.LeftAlt, system: true));
            list.RaiseEvent(MenuKey(list, Key.T, system: true));
            Assert(!list.IsOpen && picked.SequenceEqual(new[] { QuickMenu.Templates }), "Alt, then T, picks Templates");

            // Ctrl+, in the main window opens Settings.
            held = ModifierKeys.Control;
            picked.Clear();
            var comma = MenuKey(probe, Key.OemComma);
            window.RaiseEvent(comma);
            Assert(comma.Handled && picked.SequenceEqual(new[] { QuickMenu.Settings }), "Ctrl+, in the main window opens Settings");
            held = ModifierKeys.None;

            // Ctrl+K with the main window's own commands. In 30.0.0 "update" + Enter ran "Check feeds now", and
            // "new message" found only Templates.
            var palette = new CommandPaletteWindow(probe, window.WorkspaceCommands());
            try
            {
                var parts = ((Panel)palette.Content).Children;
                var (box, found) = (parts.OfType<TextBox>().Single(), parts.OfType<ListBox>().Single());
                string[] Titles() => found.Items.OfType<ListBoxItem>().Select(i => ((WorkspaceCommand)i.Tag).Title).ToArray();
                var all = Titles();
                Assert(all.Length > 30 && all.SequenceEqual(window.WorkspaceCommands().Select(c => c.Title)), "With nothing typed Ctrl+K lists every command in its own order");
                box.Text = "update";
                Assert(Titles().Length > 1 && Titles()[0] == QuickMenu.Commands.Single(c => c.Id == QuickMenu.Update).Title && found.SelectedIndex == 0,
                    "Ctrl+K: \"update\" and Enter reaches Update or downgrade (listed: " + string.Join(" | ", Titles()) + ")");
                box.Text = "new message";
                Assert(Titles().Length > 1 && Titles()[0] == "Compose email" && Titles().Contains(QuickMenu.Commands.Single(c => c.Id == QuickMenu.Templates).Title),
                    "Ctrl+K: \"new message\" finds Compose email first, and still Templates (listed: " + string.Join(" | ", Titles()) + ")");
                box.Text = "rules";
                Assert(Titles()[0] == QuickMenu.Commands.Single(c => c.Id == QuickMenu.Rules).Title, "Ctrl+K: \"rules\" still reaches Rules first");
            }
            finally { palette.Close(); }

            // A right-click on the gear shows the same list, under the gear.
            var right = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = UIElement.MouseRightButtonUpEvent };
            gear.RaiseEvent(right);
            list = Opened("A right-click on the gear", gear);
            Assert(right.Handled && list.Items.OfType<MenuItem>().Select(l => (string)l.Tag).SequenceEqual(QuickMenu.Lines.Select(l => l.Id)), "The gear's list is the same five lines");
            list.IsOpen = false;

            // The Update line was on when the list opened, and Magpie's own check for updates started before it was
            // picked: the version window does not open then. In 30.0.0 nothing happened and nothing was said.
            service.State = UpdateState.Downloading;
            picked.Clear();
            QuickMenuActions.RunLine(QuickMenu.Update, service);
            Assert(!service.CanOpenVersionWindow && said.Count == 1 && said[0].Text == QuickMenu.UpdateBusy && said[0].Link == QuickMenu.TryAgain,
                "Picked while Magpie is busy with a version, the Update line says why and offers Try again");
            said[0].Run();
            Assert(picked.SequenceEqual(new[] { QuickMenu.Update }), "Try again runs the Update line again");
            QuickMenuActions.RunLine(QuickMenu.Update, null);
            Assert(said.Count == 2 && said[1].Text == QuickMenu.UpdateBusy, "Before updates have started it says the same");
        }
        finally
        {
            if (QuickMenuActions.Current is { } left) left.IsOpen = false;
            (QuickMenuActions.Shower, QuickMenuActions.Held, QuickMenuActions.Notice) = (realShower, realHeld, realNotice);
            probe.Close();
        }
    }

    /// <summary>
    /// A key going down or coming up, as Windows would send it to <paramref name="from"/>'s window. With Alt held
    /// Windows hands a key over as a "system" key; only Windows' own key code can mark one, so the test asks it to.
    /// </summary>
    private static KeyEventArgs MenuKey(System.Windows.Media.Visual from, Key key, bool down = true, bool system = false)
    {
        var source = PresentationSource.FromVisual(from) ?? throw new InvalidOperationException("There is no window on a screen to raise the key in.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = down ? Keyboard.PreviewKeyDownEvent : Keyboard.PreviewKeyUpEvent };
        if (system)
            (typeof(KeyEventArgs).GetMethod("MarkSystem", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("KeyEventArgs.MarkSystem was not found.")).Invoke(args, null);
        return args;
    }

    /// <summary>
    /// The parts of the Menu fixes that need a window on a screen (35.0.1): the key column of Settings → Keyboard
    /// shortcuts, a minimised Settings window, and the keyboard after a click inside a web part.
    /// </summary>
    private static void CheckQuickMenuWindows(Window owner, MainViewModel vm)
    {
        // The busy line itself (the checks above put a stand-in where it is said). With the list of emails on screen
        // it is on the strip under that list, with its link; Calendar and Contacts hide the list and the strip with
        // it, so there it is a small box. Which of the two it is follows the view the main window shows, so the view
        // is switched here. In 34.0.0 nothing was said at all.
        var realBox = QuickMenuActions.Box;
        var boxed = new List<string>();
        QuickMenuActions.Box = boxed.Add;
        var (inContacts, inCalendar) = (vm.IsContactsView, vm.IsCalendarView);
        try
        {
            vm.IsCalendarView = false;
            vm.IsContactsView = false;
            var (lines, again) = (vm.Toasts.Count, 0);
            QuickMenuActions.Say(vm, QuickMenu.UpdateBusy, QuickMenu.TryAgain, () => again++);
            var line = vm.Toasts.LastOrDefault();
            Assert(vm.IsMailView && vm.Toasts.Count == lines + 1 && line is { NoUndo: true, HasEdit: true, EditText: QuickMenu.TryAgain } && line.Text == QuickMenu.UpdateBusy
                && vm.VisibleToasts.Contains(line) && boxed.Count == 0,
                "With the list of emails on screen the busy line is on the strip under it, with Try again");
            line!.EditAction!();
            Assert(again == 1, "Try again runs the line again");
            vm.IsContactsView = true;
            QuickMenuActions.Say(vm, QuickMenu.UpdateBusy, QuickMenu.TryAgain, () => again++);
            Assert(!vm.IsMailView && vm.Toasts.Count == lines + 1 && boxed.SequenceEqual(new[] { QuickMenu.UpdateBusy }) && again == 1,
                "In Contacts, where the list of emails and its strip are hidden, the busy line is said in a small box");
            QuickMenuActions.Say(null, QuickMenu.UpdateBusy, QuickMenu.TryAgain, () => again++);
            Assert(boxed.Count == 1, "Before there is a main window nothing is said");
        }
        finally
        {
            vm.IsContactsView = inContacts;
            vm.IsCalendarView = inCalendar;
            QuickMenuActions.Box = realBox;
        }

        // Settings → Keyboard shortcuts: every key is shown whole. In 30.0.0 the column was 160 wide and cut the end
        // off "Alt+M,  then  R  /  T  /  S  /  U".
        var keysWindow = new SettingsWindow("Keys") { Owner = owner, ShowActivated = false };
        try
        {
            keysWindow.Show();
            keysWindow.UpdateLayout();
            var grid = (Grid)keysWindow.FindName("KeysGrid");
            var keys = grid.Children.OfType<TextBlock>().Where(t => Grid.GetColumn(t) == 0).ToList();
            var column = grid.ColumnDefinitions[0].ActualWidth;
            foreach (var key in keys) key.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var widest = keys.MaxBy(k => k.DesiredSize.Width)!;
            Assert(keys.Count > 20 && keys.Any(k => k.Text == QuickMenu.KeyRows[1].Key), "Settings → Keyboard shortcuts lists the Menu's keys");
            Assert(column >= 160 && widest.DesiredSize.Width <= column + 1,
                $"Settings → Keyboard shortcuts shows every key whole: the longest, \"{widest.Text}\", needs {widest.DesiredSize.Width:0} and its column is {column:0} wide");
        }
        finally { keysWindow.Close(); }

        // Settings is open but minimised: a line of the Menu brings it back, on the page asked for. In 30.0.0 it stayed on the taskbar.
        var before = Application.Current.Windows.OfType<SettingsWindow>().ToList();
        SettingsWindow.Open("Templates");
        var settings = Application.Current.Windows.OfType<SettingsWindow>().Except(before).Single();
        try
        {
            settings.WindowState = WindowState.Minimized;
            QuickMenuActions.RunLine(QuickMenu.Rules, null);
            Assert(settings.WindowState == WindowState.Normal && ((SettingsViewModel)settings.DataContext).Page == "Rules"
                && Application.Current.Windows.OfType<SettingsWindow>().Except(before).Count() == 1,
                "A minimised Settings window comes back on the page asked for");
        }
        finally { settings.Close(); }

        CheckQuickMenuKeyboard();
    }

    /// <summary>
    /// The keyboard is inside a web part (the text of an open email): a list opened then gets the keyboard, and the web
    /// part gets it back afterwards. A small native text box stands in for the web view; like the web view, it takes
    /// the keyboard into its own window when WPF gives it the keyboard (at once; the web view does it a moment later,
    /// in its own program, which no test here can copy). This needs a session that gives a window the keyboard; where
    /// it does not, the check says so and is left out.
    /// </summary>
    private static void CheckQuickMenuKeyboard()
    {
        var anchor = new Button { Content = "Menu", Width = 44, Height = 32 };
        var other = new Button { Content = "Folder", Width = 80, Height = 32 };
        var part = new NativeTextBox { Width = 160, Height = 24 };
        var host = new Window { Content = new StackPanel { Children = { anchor, other, part } }, Width = 320, Height = 220, ShowInTaskbar = false, Left = -3000, Top = -3000 };
        var realRunner = QuickMenuActions.Runner;
        var picked = new List<string>();
        Window? opened = null;
        QuickMenuActions.Runner = (id, _) => picked.Add(id);
        static void Settle() => Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
        try
        {
            host.Show();
            host.Activate();
            host.UpdateLayout();
            Settle();
            var window = new WindowInteropHelper(host).Handle;
            SetFocus(part.Box);
            Settle();
            if (GetFocus() != part.Box)
            {
                Console.WriteLine("QUICK_MENU_KEYBOARD not checked: this session gives a test window no keyboard.");
                return;
            }
            Assert(ReferenceEquals(QuickMenuActions.WebPartWithKeyboard(host), part), "The web part that has the keyboard is found");

            // Esc: Windows' own menu code closes the list and gives the keyboard to the list's button; it goes on to the web part.
            var list = QuickMenuActions.Open(anchor, null);
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            // A list takes the keyboard only when it can also take the mouse (Windows' menu code). A session that
            // gives it none is left out too, and says so: look for "QUICK_MENU_KEYBOARD checked." in the build log.
            if (!ReferenceEquals(Mouse.Captured, list))
            {
                list.IsOpen = false;
                Console.WriteLine("QUICK_MENU_KEYBOARD not checked: this session gives a list no mouse.");
                return;
            }
            Assert(list.IsOpen && GetFocus() == window, "A list opened while the keyboard is in a web part brings the keyboard back to Magpie's own window");
            Assert(list.IsKeyboardFocusWithin, "and the list has the keyboard: its letters, the arrows and Esc work");
            list.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(list)!, 0, Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
            Settle();
            Assert(!list.IsOpen && GetFocus() == part.Box, "After Esc the web part has the keyboard again");

            // A letter: while the picked line runs, the list's button holds the keyboard and not yet the web part, so
            // that a window the line opens can take it. This line opens nothing: the web part has it back afterwards.
            list = QuickMenuActions.Open(anchor, null);
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            Assert(list.IsOpen && GetFocus() == window && list.IsKeyboardFocusWithin, "The list takes the keyboard a second time");
            var (where, onButton) = (IntPtr.Zero, false);
            QuickMenuActions.Runner = (id, _) => { picked.Add(id); where = GetFocus(); onButton = anchor.IsKeyboardFocused; };
            list.RaiseEvent(MenuKey(list, Key.T));
            Assert(picked.SequenceEqual(new[] { QuickMenu.Templates }) && where == window && onButton,
                "A letter picks its line; while the line runs the list's button holds the keyboard, not yet the web part");
            Settle();
            Assert(GetFocus() == part.Box, "and after a line that opens nothing the web part has the keyboard again");

            // The keyboard is taken somewhere else while the list is open (a click on a folder): it stays there.
            list = QuickMenuActions.Open(anchor, null);
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            Assert(list.IsOpen && list.IsKeyboardFocusWithin, "The list takes the keyboard a third time");
            other.Focus();
            Settle();
            Assert(other.IsKeyboardFocused && GetFocus() == window, "When another part of the window takes the keyboard, the web part does not pull it back");
            list.IsOpen = false;

            // The click that closes the list is on the list's own button (a left click on the gear while the gear's
            // list is open): the button is held down by then, and it keeps the keyboard. Taking the keyboard away
            // would let the button go, and Settings would not open.
            SetFocus(part.Box);
            Settle();
            Assert(GetFocus() == part.Box, "The web part has the keyboard again");
            list = QuickMenuActions.Open(anchor, null);
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            Assert(list.IsOpen && list.IsKeyboardFocusWithin, "The list takes the keyboard a fourth time");
            list.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(list)!, 0, Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
            Assert(anchor.IsKeyboardFocused && anchor.CaptureMouse(), "The list's button has the keyboard and is held down");
            Settle();
            Assert(anchor.IsKeyboardFocused && GetFocus() == window, "A button that is held down keeps the keyboard: its click is not lost");
            anchor.ReleaseMouseCapture();
            // The keyboard is taken from the button without giving it to another element (that alone would end a
            // debt): if anything were still owed, the button getting the keyboard again would send it to the web part.
            Keyboard.ClearFocus();
            anchor.Focus();
            Settle();
            Assert(anchor.IsKeyboardFocused && GetFocus() == window, "and nothing is owed afterwards: the button can take the keyboard again without sending it to the web part");

            // A line that opens a window (Settings): that window has the keyboard, and the web part has it back when
            // the window is closed and Magpie's own window is in front again.
            SetFocus(part.Box);
            Settle();
            Assert(GetFocus() == part.Box, "The web part has the keyboard once more");
            list = QuickMenuActions.Open(anchor, null);
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            Assert(list.IsOpen && list.IsKeyboardFocusWithin, "The list takes the keyboard a fifth time");
            QuickMenuActions.Runner = (id, _) =>
            {
                picked.Add(id);
                opened = new Window { Owner = host, Content = new TextBox(), Width = 200, Height = 120, ShowInTaskbar = false, Left = -3000, Top = -2700 };
                opened.Show();
                opened.Activate();
            };
            list.RaiseEvent(MenuKey(list, Key.S));
            // Whether the session brings a second window to the front is read before the hand-on can run (it waits
            // below this pump): a hand-on that paid now would bring Magpie's window back, and that must fail below.
            list.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            var secondWindow = opened is { IsActive: true };
            Settle();
            if (secondWindow)
            {
                Assert(picked.Last() == QuickMenu.Signatures && opened!.IsActive && !host.IsActive && GetFocus() != part.Box && GetFocus() != window,
                    "A window that the picked line opens keeps the keyboard: the web part does not take it from that window");
                opened!.Close();
                Settle();
                Assert(host.IsActive && GetFocus() == part.Box, "and the web part has the keyboard again when that window is closed");
            }
            Console.WriteLine(secondWindow ? "QUICK_MENU_KEYBOARD checked."
                : "QUICK_MENU_KEYBOARD checked, but not the step with a second window: this session does not bring one to the front.");
        }
        finally
        {
            if (QuickMenuActions.Current is { } left) left.IsOpen = false;
            opened?.Close();
            QuickMenuActions.GiveKeyboardBack();
            QuickMenuActions.Runner = realRunner;
            host.Close();
        }
    }

    /// <summary>A native text box inside a WPF window: the stand-in for the web view of the reading pane.</summary>
    private sealed class NativeTextBox : HwndHost
    {
        public IntPtr Box { get; private set; }

        protected override HandleRef BuildWindowCore(HandleRef hwndParent)
        {
            const int child = 0x40000000, visible = 0x10000000, border = 0x00800000;
            Box = CreateWindowEx(0, "EDIT", "", child | visible | border, 0, 0, 160, 24, hwndParent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (Box == IntPtr.Zero) throw new InvalidOperationException("The native text box could not be made.");
            return new HandleRef(this, Box);
        }

        protected override void DestroyWindowCore(HandleRef hwnd) => DestroyWindow(hwnd.Handle);

        // As the web view does: when WPF gives this part the keyboard, the keyboard goes into its own window.
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            SetFocus(Box);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string windowName, int style, int x, int y, int width, int height,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr SetFocus(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
}
