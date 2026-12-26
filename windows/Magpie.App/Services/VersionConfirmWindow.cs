using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Magpie.Core.Updates;
using Arrow = System.Windows.Shapes.Path;

namespace Magpie.App.Services;

/// <summary>
/// The confirm screen of the Update or downgrade window (design VP1 revision 2, option A; queue item 90). It stands
/// where the plain Yes / No box stood: before a beta and before every downgrade. It shows From → To, an amber note
/// (going back to an older version, or a beta that skips a newer release), and the numbered steps in the order they
/// really run. Nothing is checked, downloaded or installed before the main button is pressed.
/// "Pick a different version" closes it with <see cref="PickAgain"/> set, and the caller opens the list again.
/// Every word comes from <see cref="VersionPicker"/>.
/// </summary>
public sealed class VersionConfirmWindow : Window
{
    /// <summary>True when the user chose "Pick a different version".</summary>
    public bool PickAgain { get; private set; }

    /// <param name="current">The running version.</param>
    /// <param name="currentPublished">When GitHub published the running version, if known.</param>
    /// <param name="target">The version chosen in the list.</param>
    /// <param name="choices">Every version of the list: a beta is checked against the releases it would skip.</param>
    /// <param name="onThisPc">A copy of the chosen version is saved on this PC.</param>
    /// <param name="pinned">Magpie is pinned to a version now (an earlier downgrade or restore).</param>
    public VersionConfirmWindow(AppVersion current, DateTimeOffset? currentPublished, VersionChoice target,
        IReadOnlyList<VersionChoice> choices, bool onThisPc, bool pinned)
    {
        var to = target.Release.Version;
        var older = to.CompareTo(current) < 0;
        Title = VersionPicker.Title(older);
        Width = 640; SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());

        var root = new StackPanel { Margin = new Thickness(22) };
        Content = root;
        var heading = new TextBlock { Text = VersionPicker.Heading(target, older), FontSize = 21, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
        RegisterName("ConfirmHeading", heading);
        root.Children.Add(heading);

        // From → To: the current version looks like its line in the list (light yellow), the chosen one has the accent outline.
        var cards = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        cards.ColumnDefinitions.Add(new ColumnDefinition());
        cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
        cards.ColumnDefinitions.Add(new ColumnDefinition());
        var from = Card(VersionPicker.FromLabel, current, VersionPicker.FromTags(current)[0], current.IsPrerelease,
            VersionPicker.CardLine(currentPublished, onThisPc: false), isCurrent: true);
        var arrow = new Arrow { Data = Geometry.Parse("M8 10 H27 M21 4 L27 10 L21 16"), StrokeThickness = 1.8, Width = 36, Height = 20,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        arrow.SetResourceReference(Shape.StrokeProperty, "Brush.Text.Secondary");
        AutomationProperties.SetName(arrow, "to");
        var toCard = Card(VersionPicker.ToLabel, to, VersionPicker.ToTags(target, older)[0], target.Prerelease,
            VersionPicker.CardLine(target.Release.Published, onThisPc), isCurrent: false);
        Grid.SetColumn(arrow, 1); Grid.SetColumn(toCard, 2);
        cards.Children.Add(from); cards.Children.Add(arrow); cards.Children.Add(toCard);
        RegisterName("ConfirmFrom", from);
        RegisterName("ConfirmTo", toCard);
        root.Children.Add(cards);

        // The amber note: its first words stand out.
        if (VersionPicker.Note(target, choices, current) is { } note)
        {
            var words = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13.5, LineHeight = 19.5, VerticalAlignment = VerticalAlignment.Center };
            words.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Body");
            if (note.Lead.Length > 0)
            {
                var lead = new Run(note.Lead) { FontWeight = FontWeights.Bold };
                lead.SetResourceReference(TextElement.ForegroundProperty, "Brush.Warning");
                words.Inlines.Add(lead);
                words.Inlines.Add(new Run(" "));
            }
            words.Inlines.Add(new Run(note.Rest));
            AutomationProperties.SetName(words, note.ToString());
            RegisterName("ConfirmNote", words);
            var sign = new IconChip { Icon = "warn", Size = 18, Plain = true, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 10, 0) };
            sign.SetResourceReference(IconChip.StrokeProperty, "Brush.Warning");
            var line = new DockPanel();
            DockPanel.SetDock(sign, Dock.Left);
            line.Children.Add(sign); line.Children.Add(words);
            var box = new Border { Child = line, CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(0, 0, 0, 14) };
            box.SetResourceReference(Border.BackgroundProperty, "Brush.Warning.Subtle");
            root.Children.Add(box);
        }

        // What will happen, numbered, in the order the steps really run.
        root.Children.Add(new TextBlock { Text = VersionPicker.StepsHeading, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 10) });
        var steps = new StackPanel();
        RegisterName("ConfirmSteps", steps);
        var number = 0;
        foreach (var step in VersionPicker.Steps(current, target, onThisPc, pinned)) steps.Children.Add(Step(++number, step));
        root.Children.Add(steps);

        // The same order as the list window: the main button, then Cancel, at the right. The way back is at the left.
        var actions = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
        var cancel = new Button { Content = VersionPicker.Cancel, IsCancel = true, MinWidth = 90, Margin = new Thickness(10, 0, 0, 0), TabIndex = 2 };
        cancel.SetResourceReference(StyleProperty, "Button.Secondary");
        cancel.Click += (_, _) => Close();
        var go = new Button { Content = VersionPicker.Action(target, older), MinWidth = 190, TabIndex = 1 };
        go.SetResourceReference(StyleProperty, "Button.Primary");
        go.Click += (_, _) => DialogResult = true;
        var back = new Button { Content = VersionPicker.PickAgain, TabIndex = 0 };
        back.SetResourceReference(StyleProperty, "Button.Secondary");
        back.Click += (_, _) => { PickAgain = true; DialogResult = false; };
        RegisterName("PickAgainButton", back);
        RegisterName("ConfirmButton", go);
        RegisterName("ConfirmCancel", cancel);
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(go, Dock.Right);
        DockPanel.SetDock(back, Dock.Left);
        actions.Children.Add(cancel); actions.Children.Add(go); actions.Children.Add(back);
        root.Children.Add(actions);

        // Like the box this screen replaces, Enter does not install: the keyboard starts on Cancel.
        Loaded += (_, _) => Keyboard.Focus(cancel);
    }

    /// <summary>The numbered steps, top to bottom, as the smoke test reads them.</summary>
    public IReadOnlyList<string> StepWords =>
        ((StackPanel)FindName("ConfirmSteps")).Children.OfType<FrameworkElement>().Select(e => (string)e.Tag).ToList();

    /// <summary>One card: its small label, the version, the two tags and the date line.</summary>
    private static Border Card(string label, AppVersion version, string firstTag, bool beta, string detail, bool isCurrent)
    {
        var stack = new StackPanel();
        // On the yellow card of the current version the grey for small words is too faint in Dark (4.2); the body colour reads.
        var quiet = isCurrent ? "Brush.Text.Body" : "Brush.Text.Secondary";
        var small = new TextBlock { Text = label, FontSize = 12.5 };
        small.SetResourceReference(TextBlock.ForegroundProperty, quiet);
        stack.Children.Add(small);
        stack.Children.Add(new TextBlock { Text = "v" + version, FontSize = 20, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 5, 0, 6) });
        var tags = new StackPanel { Orientation = Orientation.Horizontal };
        tags.Children.Add(VersionHistoryWindow.FirstTag(firstTag));
        tags.Children.Add(VersionHistoryWindow.ChannelTag(beta));
        stack.Children.Add(tags);
        if (detail.Length > 0)
        {
            var sub = new TextBlock { Text = detail, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
            sub.SetResourceReference(TextBlock.ForegroundProperty, quiet);
            stack.Children.Add(sub);
        }
        var card = new Border { Child = stack, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(16, 14, 16, 14),
            Tag = version.ToString() };
        card.SetResourceReference(Border.BackgroundProperty, isCurrent ? "Brush.Version.Current.Background" : "Brush.Card.Background");
        card.SetResourceReference(Border.BorderBrushProperty, isCurrent ? "Brush.Version.Current.Border" : "Brush.Accent");
        AutomationProperties.SetName(card, string.Join(", ", new[] { label, "v" + version, firstTag, VersionWindows.ChannelTag(beta), detail }.Where(w => w.Length > 0)));
        return card;
    }

    /// <summary>One numbered step: the number in a small round badge, then the words.</summary>
    private static Grid Step(int number, string words)
    {
        var digit = new TextBlock { Text = number.ToString(System.Globalization.CultureInfo.InvariantCulture), FontSize = 12, FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        digit.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent.Text");
        var badge = new Border { Child = digit, Width = 22, Height = 22, CornerRadius = new CornerRadius(11), VerticalAlignment = VerticalAlignment.Top };
        badge.SetResourceReference(Border.BackgroundProperty, "Brush.Accent.Subtle");
        var text = new TextBlock { Text = words, FontSize = 13.5, LineHeight = 19.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 1, 0, 0) };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Body");
        var step = new Grid { Margin = new Thickness(0, 0, 0, 9), Tag = words };
        step.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        step.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(text, 1);
        step.Children.Add(badge); step.Children.Add(text);
        AutomationProperties.SetName(step, $"{number}. {words}");
        return step;
    }
}
