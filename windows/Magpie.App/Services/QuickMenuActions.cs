using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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

    /// <summary>The list that is open now, if any: a second Alt+M closes it.</summary>
    public static ContextMenu? Current { get; private set; }

    /// <summary>Opens the list under a title bar button, its right edge in line with the button.</summary>
    public static ContextMenu Open(FrameworkElement anchor, UpdateService? updates)
    {
        if (Current is { IsOpen: true } open) open.IsOpen = false;
        var menu = Build(updates);
        menu.PlacementTarget = anchor;
        menu.Placement = PlacementMode.Custom;
        menu.CustomPopupPlacementCallback = (popup, target, _) => new[]
        {
            new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(0, target.Height), PopupPrimaryAxis.Horizontal),
        };
        menu.IsOpen = true;
        return menu;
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
        menu.PreviewKeyDown += (_, e) =>
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            // Alt+M held down repeats: the list must not close and open again while the keys are held.
            if (e.IsRepeat && key == Key.M && Keyboard.Modifiers == ModifierKeys.Alt) { e.Handled = true; return; }
            if (OnKey(menu, key, Keyboard.Modifiers, updates)) e.Handled = true;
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
        if (key == Key.M && modifiers == ModifierKeys.Alt) { menu.IsOpen = false; return true; }
        if (key == Key.OemComma && modifiers == ModifierKeys.Control)
        {
            menu.IsOpen = false;
            Runner(QuickMenu.Settings, updates);
            return true;
        }
        if (modifiers is not (ModifierKeys.None or ModifierKeys.Shift or ModifierKeys.Alt) || key < Key.A || key > Key.Z) return false;
        var line = QuickMenu.ForLetter(key.ToString());
        if (line == null) return false;
        var item = menu.Items.OfType<MenuItem>().FirstOrDefault(i => (string?)i.Tag == line.Id);
        if (item is not { IsEnabled: true }) return true;   // the letter is the line's, even while the line is greyed out
        menu.IsOpen = false;
        Runner(line.Id, updates);
        return true;
    }

    /// <summary>Opens what a line stands for. Settings stays shut during a version change, as it does for the gear.</summary>
    public static void RunLine(string id, UpdateService? updates)
    {
        var line = QuickMenu.Find(id);
        if (line == null) return;
        if (line.Id == QuickMenu.Update)
        {
            if (updates is { CanOpenVersionWindow: true }) updates.OpenUpdateWindowCommand.Execute(null);
            return;
        }
        SettingsWindow.Open(line.Page);
    }
}
