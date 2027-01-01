using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Magpie.App.Views;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Design MA1 (revision 2, option A with the keys K1): the Menu list of the main window's title bar. One list for
/// the Menu button, for a right-click on the Settings gear and for Alt+M; the same four lines are commands in Ctrl+K.
/// Rules, Templates, Signatures and Updates stay inside Settings: a line only opens the page (or the Update or
/// downgrade window). The words, the order and the keys are <see cref="QuickMenu"/>'s.
/// </summary>
public static class QuickMenuActions
{
    /// <summary>Opens Settings on a page; null opens it as the gear does. The on-screen test puts its own in.</summary>
    public static Action<string?> SettingsOpener { get; set; } = SettingsWindow.Open;

    /// <summary>Opens the Update or downgrade window, as the button in Settings → Updates does. The on-screen test puts its own in.</summary>
    public static Action<UpdateService> UpdateWindowOpener { get; set; } = updates => updates.OpenUpdateWindowCommand.Execute(null);

    /// <summary>Read each time the list opens, so the word New comes and goes with the title bar's "Update to vx.y.z" button.</summary>
    public static QuickMenuState StateOf(UpdateService? updates) =>
        new(NewerVersionOut: updates?.IsUpdateVisible == true, UpdatesReady: updates != null, UpdatesBusy: updates?.IsBusy == true);

    /// <summary>What a line does. A line that is off does nothing.</summary>
    public static void Run(QuickMenuLine line, UpdateService? updates)
    {
        if (!QuickMenu.Enabled(line, StateOf(updates))) return;
        if (line == QuickMenuLine.Update) UpdateWindowOpener(updates!);
        else SettingsOpener(QuickMenu.Of(line).Page);
    }

    /// <summary>The five lines, with a thin rule above the update line and above Settings. Empties the menu first.</summary>
    public static void Fill(ContextMenu menu, UpdateService? updates)
    {
        menu.Items.Clear();
        var state = StateOf(updates);
        foreach (var entry in QuickMenu.Lines)
        {
            if (entry.StartsGroup) menu.Items.Add(new Separator());
            menu.Items.Add(Line(entry, state, updates));
        }
    }

    private static MenuItem Line(QuickMenuEntry entry, QuickMenuState state, UpdateService? updates)
    {
        var item = ReaderActions.IconItem(entry.Words, entry.Icon, () => Run(entry.Line, updates), QuickMenu.KeyOnLine(entry));
        item.Tag = entry.Line;
        AutomationProperties.SetName(item, QuickMenu.Spoken(entry, state));
        if (QuickMenu.ShowsNew(entry.Line, state)) item.Header = WordsWithNew(entry.Words);
        if (QuickMenu.OffReason(entry.Line, state) is { Length: > 0 } reason)
        {
            item.IsEnabled = false;
            item.ToolTip = reason;
            ToolTipService.SetShowOnDisabled(item, true);
        }
        return item;
    }

    /// <summary>The words of the update line with the word New after them: green on light green, no outline.</summary>
    private static StackPanel WordsWithNew(string words)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(new TextBlock { Text = words, VerticalAlignment = VerticalAlignment.Center });
        var tag = VersionHistoryWindow.Chip(QuickMenu.NewWord, "Brush.Success.Subtle", "Brush.Success.Subtle", "Brush.Success");
        tag.Margin = new Thickness(8, 0, 0, 0);
        panel.Children.Add(tag);
        return panel;
    }

    /// <summary>The line of the list that stands for <paramref name="line"/>; null before the list was filled.</summary>
    public static MenuItem? ItemOf(ContextMenu menu, QuickMenuLine line) =>
        menu.Items.OfType<MenuItem>().FirstOrDefault(item => item.Tag is QuickMenuLine tagged && tagged == line);

    /// <summary>
    /// A line picked by its letter while the list is open: the list closes and the line runs, as after a click.
    /// A line that is off stays as it is, and so does the list.
    /// </summary>
    public static void Press(ContextMenu menu, QuickMenuLine line)
    {
        if (ItemOf(menu, line) is not { IsEnabled: true } item) return;
        menu.IsOpen = false;
        // After the list has closed, as a click on a line does: the page that opens then takes the keyboard cleanly.
        menu.Dispatcher.BeginInvoke(new Action(() => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent))), DispatcherPriority.Input);
    }

    /// <summary>The four commands for Ctrl+K. The update command is unavailable exactly while its line in the list is off.</summary>
    public static IEnumerable<WorkspaceCommand> Commands(UpdateService? updates)
    {
        foreach (var command in QuickMenu.Commands)
        {
            var line = command.Line;
            yield return new WorkspaceCommand(command.Title, command.Details, command.Key, command.Aliases, () => Run(line, updates),
                () => QuickMenu.Enabled(line, StateOf(updates)), updates == null ? QuickMenu.UpdateNotReady : QuickMenu.UpdateBusy);
        }
    }
}
