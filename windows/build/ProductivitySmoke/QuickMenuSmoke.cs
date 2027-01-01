using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core.Settings;
using Magpie.Core.Updates;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>A service that says a newer version is out, as GitHub would after a check.</summary>
    private static UpdateService QuickMenuUpdates(bool newer)
    {
        var service = new UpdateService();
        if (!newer) return service;
        var next = AppVersion.TryParse((int.Parse(UpdateService.Current.ToString().Split('.')[0]) + 1) + ".0.0")!;
        typeof(UpdateService).GetField("_release", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(service, new ReleaseInfo { Version = next });
        service.State = UpdateState.Available;
        return service;
    }

    /// <summary>Everything queued for the window's thread up to "idle" has run: a line picked by its letter runs a moment later.</summary>
    private static void Settle(DispatcherObject target) => target.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>
    /// Design MA1 (revision 2, option A with the keys K1) in the real main window: the Menu button beside the Settings
    /// gear, the gear's right-click list, the five lines in Core's order with the Settings pages' icons and the keys,
    /// the word New only while a newer version is out, the update line off while Magpie is busy, and every line
    /// reaching the page it stands for. Settings and the update window are never opened: the two doors are replaced
    /// for the length of the check. Which key means what is Core's rule (Release tests); no key is pressed here.
    /// </summary>
    private static void CheckQuickMenu(MainWindow window)
    {
        var settingsDoor = QuickMenuActions.SettingsOpener;
        var updateDoor = QuickMenuActions.UpdateWindowOpener;
        var pages = new List<string?>();
        var updateWindows = 0;
        QuickMenuActions.SettingsOpener = pages.Add;
        QuickMenuActions.UpdateWindowOpener = _ => updateWindows++;
        try
        {
            // ── the two buttons of the title bar ──
            var menuButton = window.FindName("MenuButton") as Button;
            var gear = window.FindName("SettingsButton") as Button;
            Assert(menuButton != null && AutomationProperties.GetName(menuButton) == QuickMenu.ButtonName
                && menuButton.ToolTip as string == QuickMenu.ButtonTip && QuickMenu.ButtonTip.Contains(QuickMenu.OpenKey, StringComparison.Ordinal),
                "The title bar has a Menu button named Menu whose tooltip gives Alt+M");
            Assert(gear != null && AutomationProperties.GetName(gear) == QuickMenu.GearName
                && gear.ToolTip as string == QuickMenu.GearTip && QuickMenu.GearTip.Contains(QuickMenu.SettingsKey, StringComparison.Ordinal),
                "The Settings gear has a name for screen readers and a tooltip that gives Ctrl+,");
            var bar = menuButton!.Parent as Panel;
            Assert(bar != null && ReferenceEquals(gear!.Parent, bar) && bar.Children.IndexOf(menuButton) + 1 == bar.Children.IndexOf(gear),
                "The Menu button stands just left of the Settings gear");
            Assert(ReferenceEquals(menuButton.Style, gear!.Style) && menuButton.Content is string { Length: 1 },
                "The Menu button is drawn like the other title-bar buttons, with one icon");
            var list = window.FindName("QuickMenuList") as ContextMenu;
            Assert(list != null && ReferenceEquals(gear.ContextMenu, list), "A right-click on the gear shows the same list as the Menu button");

            // ── the five lines, nothing newer out ──
            var quiet = QuickMenuUpdates(newer: false);
            QuickMenuActions.Fill(list!, quiet);
            var shown = list!.Items.Cast<object>().ToList();
            var expected = new List<string>();
            foreach (var entry in QuickMenu.Lines)
            {
                if (entry.StartsGroup) expected.Add("—");
                expected.Add(entry.Words);
            }
            Assert(shown.Select(o => o is Separator ? "—" : (o as MenuItem)?.Header as string ?? "?").SequenceEqual(expected),
                "The list has Core's five lines in order, with a rule above the update line and above Settings");
            foreach (var entry in QuickMenu.Lines)
            {
                var item = QuickMenuActions.ItemOf(list, entry.Line);
                Assert(item is { IsEnabled: true, Icon: IconChip chip } && chip.Icon == entry.Icon && Icons.Has(entry.Icon),
                    entry.Words + " has the icon of its Settings page");
                Assert(item!.InputGestureText == QuickMenu.KeyOnLine(entry) && AutomationProperties.GetName(item) == entry.Words,
                    entry.Words + " shows its key and is read out by its words");
            }
            QuickMenuActions.Fill(list, quiet);
            Assert(list.Items.Count == shown.Count, "Opening the list again does not add the lines a second time");

            // ── the words, pages and icons are the Settings window's own (a wrong page name would open an empty page) ──
            var settingsPages = (Dictionary<string, (string Label, string Icon)>)typeof(SettingsViewModel)
                .GetField("Pages", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            foreach (var entry in QuickMenu.Lines.Where(line => line.Page != null))
                Assert(settingsPages.TryGetValue(entry.Page!, out var page) && page.Label == entry.Words && page.Icon == entry.Icon,
                    entry.Words + " names a real Settings page, with that page's name and icon");
            Assert(settingsPages["Updates"].Icon == QuickMenu.Of(QuickMenuLine.Update).Icon && settingsPages["General"].Icon == QuickMenu.Of(QuickMenuLine.Settings).Icon,
                "The update line has the icon of the Updates page and the Settings line the icon of the first page");

            // ── a click on each line ──
            foreach (var entry in QuickMenu.Lines)
                QuickMenuActions.ItemOf(list, entry.Line)!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert(pages.SequenceEqual(new string?[] { "Rules", "Templates", "Signatures", null }) && updateWindows == 1,
                "Rules, Templates and Signatures open their Settings page, Update or downgrade… its window, Settings as the gear does");

            // ── a line picked by its letter runs a moment later; a line that is off does not ──
            pages.Clear();
            QuickMenuActions.Press(list, QuickMenuLine.Templates);
            Assert(pages.Count == 0, "A line picked by its letter runs after the list has closed, not inside the key");
            Settle(window);
            Assert(pages.SequenceEqual(new string?[] { "Templates" }), "A line picked by its letter opens its page");

            // ── the word New, only while a newer version is out ──
            var update = QuickMenu.Of(QuickMenuLine.Update);
            QuickMenuActions.Fill(list, QuickMenuUpdates(newer: true));
            var updateItem = QuickMenuActions.ItemOf(list, QuickMenuLine.Update)!;
            var panel = updateItem.Header as Panel;
            Assert(panel != null && panel.Children.OfType<TextBlock>().Any(t => t.Text == update.Words)
                && panel.Children.OfType<Border>().Any(tag => Equals(tag.Tag, QuickMenu.NewWord) && tag.Child is TextBlock { Text: QuickMenu.NewWord }),
                "While a newer version is out the update line has the word New after its words");
            Assert(AutomationProperties.GetName(updateItem) == update.Words + ", " + QuickMenu.NewWord && updateItem.IsEnabled,
                "The word New is read out with the line");
            Assert(list.Items.OfType<MenuItem>().Count(i => i.Header is Panel) == 1, "Only the update line carries the word New");

            // ── the update line is off while Magpie is busy, and before the update part has started ──
            var busy = QuickMenuUpdates(newer: false);
            busy.State = UpdateState.Checking;
            QuickMenuActions.Fill(list, busy);
            updateItem = QuickMenuActions.ItemOf(list, QuickMenuLine.Update)!;
            Assert(!updateItem.IsEnabled && updateItem.ToolTip as string == QuickMenu.UpdateBusy && ToolTipService.GetShowOnDisabled(updateItem),
                "While Magpie checks for a version the update line is off and says why");
            Assert(list.Items.OfType<MenuItem>().Count(i => i.IsEnabled) == QuickMenu.Lines.Count - 1, "The four Settings lines stay on");
            updateWindows = 0;
            QuickMenuActions.Press(list, QuickMenuLine.Update);
            QuickMenuActions.Run(QuickMenuLine.Update, busy);
            Settle(window);
            Assert(updateWindows == 0, "A line that is off opens nothing, by a letter or otherwise");
            QuickMenuActions.Fill(list, null);
            updateItem = QuickMenuActions.ItemOf(list, QuickMenuLine.Update)!;
            Assert(!updateItem.IsEnabled && updateItem.ToolTip as string == QuickMenu.UpdateNotReady, "Before the update part has started the update line is off");

            // ── the four commands for Ctrl+K ──
            var commands = QuickMenuActions.Commands(quiet).ToList();
            Assert(commands.Select(c => (c.Title, c.Details, c.Shortcut, c.Aliases)).SequenceEqual(QuickMenu.Commands.Select(c => (c.Title, c.Details, c.Key, c.Aliases)))
                && commands.All(c => c.Enabled), "Ctrl+K gets Core's four commands with their keys");
            pages.Clear();
            updateWindows = 0;
            foreach (var command in commands) command.Run();
            Assert(pages.SequenceEqual(new string?[] { "Rules", "Templates", "Signatures" }) && updateWindows == 1, "Each command opens what its line opens");
            var off = QuickMenuActions.Commands(busy).Single(c => c.Title == QuickMenu.Commands.Last().Title);
            Assert(!off.Enabled && off.DisabledReason == QuickMenu.UpdateBusy, "The update command cannot run while Magpie is busy, and says why");
            Assert(QuickMenuActions.Commands(null).Count(c => !c.Enabled) == 1, "Without the update part only the update command is off");
        }
        finally
        {
            QuickMenuActions.SettingsOpener = settingsDoor;
            QuickMenuActions.UpdateWindowOpener = updateDoor;
        }
    }

    /// <summary>
    /// Design MA1: the list really opens, in this theme, under a button of a shown window, and draws every line with
    /// Magpie's own menu template: the icon, the words, the key, and the word New in colours that can be read.
    /// A picture of the open list is kept with the other captures. The letter of a line then closes it.
    /// </summary>
    private static void CheckQuickMenuOnScreen(Window owner, string output, string theme)
    {
        var settingsDoor = QuickMenuActions.SettingsOpener;
        var updateDoor = QuickMenuActions.UpdateWindowOpener;
        var pages = new List<string?>();
        QuickMenuActions.SettingsOpener = pages.Add;
        QuickMenuActions.UpdateWindowOpener = _ => { };
        var button = new Button { Content = QuickMenu.ButtonName, Width = 60, Height = 32, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        var list = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        var probe = new Window
        {
            Content = button, Width = 460, Height = 160, Left = -3000, Top = -3000,
            Owner = owner, ShowActivated = false, ShowInTaskbar = false,
        };
        try
        {
            probe.Show();
            probe.UpdateLayout();
            QuickMenuActions.Fill(list, QuickMenuUpdates(newer: true));
            list.IsOpen = true;
            PumpUntil(() => list.IsOpen && list.ActualWidth > 0 && list.Items.OfType<MenuItem>().All(i => i.ActualHeight > 0));
            list.UpdateLayout();
            Assert(list.IsOpen && list.Items.OfType<MenuItem>().Count() == QuickMenu.Lines.Count, theme + ": the list opens under its button with all five lines");
            foreach (var entry in QuickMenu.Lines)
            {
                var item = QuickMenuActions.ItemOf(list, entry.Line)!;
                var parts = Descendants(item).ToList();
                Assert(parts.OfType<IconChip>().Any(chip => chip.Icon == entry.Icon && chip.ActualWidth > 0), theme + ": " + entry.Words + " draws its icon");
                Assert(parts.Any(p => p is TextBlock { ActualWidth: > 0 } t && t.Text == entry.Words || p is AccessText { ActualWidth: > 0 } a && a.Text == entry.Words),
                    theme + ": " + entry.Words + " draws its words");
                Assert(parts.OfType<TextBlock>().Any(t => t.Text == QuickMenu.KeyOnLine(entry) && t.ActualWidth > 0), theme + ": " + entry.Words + " draws its key");
                Assert(parts.OfType<Border>().Any(b => b.Name == "Bd"), theme + ": " + entry.Words + " uses Magpie's menu line, not the Windows one");
            }
            var tag = Descendants(QuickMenuActions.ItemOf(list, QuickMenuLine.Update)!).OfType<Border>().Single(b => Equals(b.Tag, QuickMenu.NewWord));
            Assert(tag.ActualWidth > 0 && tag.Background is SolidColorBrush && tag.Child is TextBlock { Foreground: SolidColorBrush },
                theme + ": the word New is drawn as a small tag");
            var contrast = Contrast(((SolidColorBrush)((TextBlock)tag.Child).Foreground).Color, ((SolidColorBrush)tag.Background).Color);
            Assert(contrast >= 4.5, theme + ": the word New can be read on its tag (contrast " + contrast.ToString("0.00") + ")");
            CaptureElement(list, Path.Combine(output, theme + "-quick-menu.png"));

            QuickMenuActions.Press(list, QuickMenuLine.Rules);
            PumpUntil(() => !list.IsOpen && pages.Count == 1);
            Assert(!list.IsOpen && pages.SequenceEqual(new string?[] { "Rules" }), theme + ": the letter of a line closes the list and opens its page");
        }
        finally
        {
            list.IsOpen = false;
            probe.Close();
            QuickMenuActions.SettingsOpener = settingsDoor;
            QuickMenuActions.UpdateWindowOpener = updateDoor;
        }
    }

    /// <summary>The contrast of two colours as WCAG works it out (1 to 21).</summary>
    private static double Contrast(Color first, Color second)
    {
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        static double Light(Color c) => 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        var (a, b) = (Light(first), Light(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>A picture of one element as it is drawn now (an open menu is not the content of a window).</summary>
    private static void CaptureElement(FrameworkElement element, string path)
    {
        element.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth), (int)Math.Ceiling(element.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
