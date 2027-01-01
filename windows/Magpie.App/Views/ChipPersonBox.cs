using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Effects;
using Magpie.Core.Models;
using Magpie.Core.Storage;

namespace Magpie.App.Views;

/// <summary>
/// Design FC1: the small box of the From ▾ and To ▾ chips — a field, and up to six people from your contacts and
/// your mail that fit what you type. Before you type, the first line is the sender of the open email. Enter with no
/// line chosen takes the words as typed; a chosen person is written as the address.
/// </summary>
public static class ChipPersonBox
{
    /// <summary>The box that is open, for the screen check.</summary>
    internal static Popup? Current { get; private set; }

    internal sealed record Line(string Text, string Address);

    /// <summary>The lines under the field: the sender of the open email first (only before you type), then who fits.</summary>
    internal static List<Line> Lines(string typed, string? openSender, Func<string, List<ContactSuggestion>> people)
    {
        var lines = new List<Line>();
        if (string.IsNullOrWhiteSpace(typed) && !string.IsNullOrWhiteSpace(openSender)) lines.Add(new Line(openSender + SearchChips.OpenSender, openSender));
        foreach (var p in people(typed.Trim()))
            if (lines.All(l => !l.Address.Equals(p.Address, StringComparison.OrdinalIgnoreCase)))
                lines.Add(new Line(string.IsNullOrWhiteSpace(p.Name) ? p.Address : p.Name + "  ·  " + p.Address, p.Address));
        return lines.Take(6).ToList();
    }

    public static void Open(FrameworkElement anchor, ChipKind kind, string value, string? openSender, Func<string, List<ContactSuggestion>> people, Action<string> picked, Action closed)
    {
        if (Current is { } old) old.IsOpen = false;
        var field = new TextBox { Text = value, MinWidth = 260, Tag = SearchChips.PersonHint };
        field.SetResourceReference(FrameworkElement.StyleProperty, "TextBox.Base");
        System.Windows.Automation.AutomationProperties.SetName(field, SearchChips.PersonHint);
        var list = new ListBox { MaxHeight = 220, Margin = new Thickness(0, 6, 0, 0), BorderThickness = new Thickness(0), DisplayMemberPath = nameof(Line.Text), Focusable = false };
        list.SetResourceReference(FrameworkElement.StyleProperty, "ListBox.Flat");
        var heading = new TextBlock { Text = kind == ChipKind.To ? SearchChips.ToHeading : SearchChips.FromHeading, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
        var hint = new TextBlock { Text = SearchChips.PersonHint, FontSize = 11, Margin = new Thickness(0, 4, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        var panel = new StackPanel();
        panel.Children.Add(heading);
        panel.Children.Add(field);
        panel.Children.Add(hint);
        panel.Children.Add(list);
        var card = new Border
        {
            Child = panel, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 12), Margin = new Thickness(8),
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Opacity = 0.18, Color = System.Windows.Media.Colors.Black },
        };
        card.SetResourceReference(Border.BackgroundProperty, "Brush.Card.Background");
        card.SetResourceReference(Border.BorderBrushProperty, "Brush.Card.Border");
        card.SetResourceReference(TextElementForeground, "Brush.Text.Primary");
        var popup = new Popup { Child = card, PlacementTarget = anchor, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade };

        void Fill() { list.ItemsSource = Lines(field.Text, openSender, people); list.Visibility = list.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible; }
        void Take(string text) { popup.IsOpen = false; picked(text.Trim()); }
        field.TextChanged += (_, _) => Fill();
        field.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { Take(list.SelectedItem is Line line ? line.Address : field.Text); e.Handled = true; }
            else if (e.Key == Key.Escape) { popup.IsOpen = false; anchor.Focus(); e.Handled = true; }
            else if (e.Key == Key.Down) { if (list.Items.Count > 0) list.SelectedIndex = Math.Min(list.SelectedIndex + 1, list.Items.Count - 1); e.Handled = true; }
            else if (e.Key == Key.Up) { list.SelectedIndex = Math.Max(list.SelectedIndex - 1, -1); e.Handled = true; }
        };
        list.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(list, source) is ListBoxItem { DataContext: Line line }) { Take(line.Address); e.Handled = true; }
        };
        popup.Closed += (_, _) => { if (ReferenceEquals(Current, popup)) Current = null; closed(); };
        Fill();
        Current = popup;
        popup.IsOpen = true;
        field.Focus();
        field.SelectAll();
    }

    private static readonly DependencyProperty TextElementForeground = System.Windows.Documents.TextElement.ForegroundProperty;
}
