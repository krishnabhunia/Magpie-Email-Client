using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.Services;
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
        }
        finally
        {
            QuickMenuActions.Runner = realRunner;
            ThemeManager.SetMode(wasDark ? ThemeMode.Dark : ThemeMode.Light);
        }
    }
}
