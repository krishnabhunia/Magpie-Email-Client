using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.Views;

/// <summary>
/// "Senders you have allowed" (design TP1, row 23): the two lists of senders — whose pictures always show, and whose
/// trackers are allowed — each with Remove. The first place to take a sender off the pictures list. Removing acts at
/// once and is saved at once; the open readers build their page again (they compare
/// <see cref="ViewModels.ThreadViewModel.PictureLook"/> after each change of the settings). Built in code; every word
/// comes from <see cref="TrackerText"/>. Opened by "Manage…" in Settings → General and by Ctrl+K.
/// </summary>
public sealed class AllowedSendersDialog : Window
{
    private readonly StackPanel _pictures = new();
    private readonly StackPanel _trackers = new();
    private readonly MailEngine _e = AppServices.Engine;

    /// <summary>Opens the window over <paramref name="owner"/> and waits until it is closed.</summary>
    public static void Open(Window? owner) => new AllowedSendersDialog(owner).ShowDialog();

    public AllowedSendersDialog(Window? owner = null)
    {
        if (owner is { IsLoaded: true }) Owner = owner;
        Title = TrackerText.WindowTitle;
        Width = 520; Height = 540; MinWidth = 380; MinHeight = 320;
        ShowInTaskbar = false;
        WindowStartupLocation = Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());   // a window built in code has none, and RegisterName needs one

        var root = new DockPanel { Margin = new Thickness(22, 18, 22, 18) };
        Content = root;

        // ── bottom: Close ──
        var actions = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 14, 0, 0) };
        var close = new Button { Content = TrackerText.Close, MinWidth = 90, IsCancel = true, IsDefault = true };
        close.SetResourceReference(StyleProperty, "Button.Primary");
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        actions.Children.Add(close);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        // ── top: what the window is ──
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        head.Children.Add(new IconChip { Icon = "tracker", Size = 26, Margin = new Thickness(0, 0, 10, 0) });
        head.Children.Add(new TextBlock { Text = TrackerText.WindowTitle, FontSize = 16, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);

        // ── middle: the two lists ──
        var lists = new StackPanel();
        lists.Children.Add(PartHeading(TrackerText.PicturesPart, first: true));
        lists.Children.Add(_pictures);
        lists.Children.Add(PartHeading(TrackerText.TrackersPart, first: false));
        lists.Children.Add(_trackers);
        root.Children.Add(new ScrollViewer { Content = lists, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });

        RegisterName("AllowedPictures", _pictures);
        RegisterName("AllowedTrackers", _trackers);
        RegisterName("AllowedClose", close);

        // A sender allowed or removed somewhere else while this window is open shows here too.
        Action changed = () => Ui.Post(() => { if (IsVisible) Fill(); });
        _e.Settings.Changed += changed;
        Closed += (_, _) => _e.Settings.Changed -= changed;
        Fill();
    }

    private static TextBlock PartHeading(string words, bool first) =>
        new() { Text = words, FontWeight = FontWeights.SemiBold, FontSize = 13.5, Margin = new Thickness(0, first ? 0 : 18, 0, 6) };

    /// <summary>Both lists as they are now, sorted; "Nobody yet." for an empty one.</summary>
    private void Fill()
    {
        FillPart(_pictures, SenderList.Sorted(_e.Config.TrustedImageSenders), RemovePictures);
        FillPart(_trackers, SenderList.Sorted(_e.Config.Trackers.AllowedSenders), RemoveTrackers);
    }

    private static void FillPart(StackPanel part, IReadOnlyList<string> senders, Action<string> remove)
    {
        part.Children.Clear();
        if (senders.Count == 0)
        {
            var nobody = new TextBlock { Text = TrackerText.Nobody, Margin = new Thickness(0, 2, 0, 2) };
            nobody.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
            part.Children.Add(nobody);
            return;
        }
        foreach (var sender in senders)
        {
            var address = sender;
            var row = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 1, 0, 1) };
            var button = new Button { Content = TrackerText.Remove, Tag = address, MinHeight = 24, Padding = new Thickness(8, 2, 8, 2), VerticalAlignment = VerticalAlignment.Center };
            button.SetResourceReference(StyleProperty, "Button.Link");
            AutomationProperties.SetName(button, TrackerText.Remove + " " + address);
            button.Click += (_, _) => remove(address);
            DockPanel.SetDock(button, Dock.Right);
            row.Children.Add(button);
            row.Children.Add(new TextBlock { Text = address, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = address });
            part.Children.Add(row);
        }
    }

    /// <summary>Takes a sender off "Pictures always shown": their pictures wait for "Load images" again.</summary>
    private void RemovePictures(string address)
    {
        if (SenderList.Remove(_e.Config.TrustedImageSenders, address)) _e.Settings.Save();
        Fill();
    }

    /// <summary>Takes a sender off "Trackers allowed": their trackers are blocked again.</summary>
    private void RemoveTrackers(string address)
    {
        if (_e.Config.Trackers.Remove(address)) _e.Settings.Save();
        Fill();
    }
}
