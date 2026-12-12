using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using Magpie.Core.Updates;

namespace Magpie.App.Services;

/// <summary>
/// The Update or downgrade window: one window for both (design UD2 revision 2, option B, 12 Dec 2026). The current
/// version is on top with its badge, the newer versions come first, the older versions below; three filters
/// (All, Release, Beta) work on both parts, and every line has a "What's changed" link to its release notes.
/// Browsing never installs: only the action button returns a version, and the caller confirms it.
/// </summary>
public sealed class VersionHistoryWindow : Window
{
    /// <summary>The height of one version line. It was 48 in the two windows of design UD1; the text sizes are unchanged.</summary>
    public const double LineHeight = 36;

    private readonly AppVersion _current;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ToggleButton[] _filters = new ToggleButton[3];
    private readonly Part _newerPart;
    private readonly Part _olderPart;
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap, MinHeight = 34 };
    private readonly TextBlock _compatibility = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
    private readonly Button _select = new() { Content = "Choose a version", IsEnabled = false, MinWidth = 190 };
    private readonly List<Line> _lines = [];
    private IReadOnlyList<VersionChoice> _newer = [];
    private IReadOnlyList<VersionChoice> _older = [];
    private VersionChoice? _selected;
    private int _filter;

    public ReleaseInfo? Selection { get; private set; }
    /// <summary>True when the version the button returned is older than the running one.</summary>
    public bool IsRollback { get; private set; }
    public bool IsBeta { get; private set; }

    /// <summary>Opens a release page in the browser. The smoke test replaces it, so a test never opens a browser.</summary>
    public Action<string> PageOpener { get; set; } = Ui.OpenExternal;

    public VersionHistoryWindow(UpdateClient client, AppVersion current, UpdateProfile profile, string installKind)
        : this(current, [], showPin: true)
    {
        Loaded += async (_, _) => await LoadAsync(client, profile, installKind);
    }

    /// <summary>The same window with an already checked catalogue; used by the native UI smoke tests.</summary>
    public VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices)
        : this(current, choices, showPin: false) { }

    private VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices, bool showPin)
    {
        _current = current;
        _newer = VersionWindows.Side(choices, current, older: false);
        _older = VersionWindows.Side(choices, current, older: true);
        Title = VersionWindows.Title;
        Width = 760; Height = 690; MinWidth = 620; MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());
        RegisterName("CompatibilityMessage", _compatibility);
        RegisterName("StatusMessage", _message);
        RegisterName("SelectVersionButton", _select);

        var root = new DockPanel { Margin = new Thickness(22) };
        Content = root;
        var actions = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, Margin = new Thickness(10, 0, 0, 0) };
        cancel.SetResourceReference(StyleProperty, "Button.Secondary");
        _select.SetResourceReference(StyleProperty, "Button.Primary");
        cancel.Click += (_, _) => Close();
        _select.Click += (_, _) =>
        {
            if (_selected is not { } choice || !VersionWindows.Installable(choice)) return;
            Selection = choice.Release;
            IsBeta = choice.Prerelease;
            IsRollback = choice.Release.Version.CompareTo(_current) < 0;
            DialogResult = true;
        };
        var hint = new TextBlock { Text = "“What's changed” opens that version's release notes.", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(_select, Dock.Right);
        actions.Children.Add(cancel); actions.Children.Add(_select); actions.Children.Add(hint);
        DockPanel.SetDock(actions, Dock.Bottom); root.Children.Add(actions);

        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text = VersionWindows.Heading, FontWeight = FontWeights.SemiBold, FontSize = 21, Margin = new Thickness(0, 0, 0, 10) });
        if (showPin && UpdateService.PinnedVersion is { Length: > 0 } pinned)
        {
            var pinLabel = new TextBlock { Text = $"Pinned to v{pinned}: automatic checks are paused. Installation always needs your confirmation.",
                Margin = new Thickness(0, 0, 0, 5), TextWrapping = TextWrapping.Wrap };
            var clear = new Button { Content = "Resume updates", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
            clear.SetResourceReference(StyleProperty, "Button.Secondary");
            clear.Click += (_, _) =>
            {
                try { UpdateService.ClearVersionPin(); pinLabel.Text = "Version pin cleared. Automatic checks can be resumed in Settings."; clear.IsEnabled = false; }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not clear version pin"); }
            };
            header.Children.Add(pinLabel); header.Children.Add(clear);
        }
        header.Children.Add(CurrentCard());

        var filters = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        for (var i = 0; i < 3; i++)
        {
            var index = i;
            var chip = new ToggleButton { Margin = new Thickness(0, 0, 8, 6), MinHeight = 34, Padding = new Thickness(14, 0, 14, 0), Tag = VersionWindows.Filters[i] };
            chip.SetResourceReference(StyleProperty, "Button.Chip");
            chip.Click += (_, _) => SelectFilter(index);
            _filters[i] = chip;
            RegisterName("Filter" + i, chip);
            filters.Children.Add(chip);
        }
        header.Children.Add(filters);

        var details = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        _message.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        details.Children.Add(_message); details.Children.Add(_compatibility);
        DockPanel.SetDock(details, Dock.Bottom); root.Children.Add(details);

        _newerPart = new Part(this, older: false);
        _olderPart = new Part(this, older: true);
        var lists = new StackPanel();
        lists.Children.Add(_newerPart.Head); lists.Children.Add(_newerPart.Body);
        lists.Children.Add(_olderPart.Head); lists.Children.Add(_olderPart.Body);
        var scroll = new ScrollViewer { Content = lists, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 6, 0, 0), Focusable = false };
        RegisterName("VersionScroll", scroll);
        root.Children.Add(scroll);
        Closed += (_, _) => _lifetime.Cancel();
        Refresh(null);
    }

    /// <summary>The version to select when the list first appears (the one the title-bar button named).</summary>
    public AppVersion? Prefer { get; set; }

    /// <summary>The versions shown in the first part (newer) and in the second part (older), top to bottom.</summary>
    public IReadOnlyList<string> NewerShown => _lines.Where(l => !l.Older).Select(l => l.Choice.Release.Version.ToString()).ToList();
    public IReadOnlyList<string> OlderShown => _lines.Where(l => l.Older).Select(l => l.Choice.Release.Version.ToString()).ToList();

    public void SelectFilter(int index)
    {
        _filter = Math.Clamp(index, 0, 2);
        Refresh(_selected?.Release.Version);
    }

    /// <summary>Selects the line of a version, as a click on it does. False when the version is not shown.</summary>
    public bool SelectVersion(string version)
    {
        var line = _lines.FirstOrDefault(l => l.Choice.Release.Version.ToString() == version);
        if (line is null) return false;
        line.Pick.IsChecked = true;
        return true;
    }

    /// <summary>Opens the release notes of a shown version, as its "What's changed" link does. False when it is not shown.</summary>
    public bool OpenPage(string version)
    {
        var line = _lines.FirstOrDefault(l => l.Choice.Release.Version.ToString() == version);
        if (line is null) return false;
        PageOpener(VersionWindows.Page(line.Choice.Release));
        return true;
    }

    /// <summary>Opens the release notes of the current version, as "What's in this version" does.</summary>
    public void OpenCurrentPage() => PageOpener(VersionWindows.ReleasePage(_current));

    /// <summary>Folds or opens a part, as a click on its heading does.</summary>
    public void TogglePart(bool older) => (older ? _olderPart : _newerPart).Toggle();

    private Border CurrentCard()
    {
        var card = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), Padding = new Thickness(12, 2, 12, 2), MinHeight = LineHeight };
        card.SetResourceReference(Border.BackgroundProperty, "Brush.Card.Background");
        card.SetResourceReference(Border.BorderBrushProperty, "Brush.Text.Primary");
        var row = new DockPanel { LastChildFill = false };
        var badge = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 2, 10, 2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        badge.SetResourceReference(Border.BackgroundProperty, "Brush.Text.Primary");
        var badgeText = new TextBlock { Text = VersionWindows.CurrentBadge, FontSize = 12, FontWeight = FontWeights.Bold };
        badgeText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Window.Background");
        badge.Child = badgeText;
        var version = new TextBlock { Text = VersionWindows.Current(_current), FontSize = 15, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        var link = LinkText(VersionWindows.CurrentLink, OpenCurrentPage);
        DockPanel.SetDock(link, Dock.Right);
        row.Children.Add(link); row.Children.Add(badge); row.Children.Add(version);
        card.Child = row;
        RegisterName("CurrentCard", card);
        RegisterName("CurrentBadge", badgeText);
        RegisterName("CurrentVersionText", version);
        return card;
    }

    private static TextBlock LinkText(string words, Action open)
    {
        var link = new Hyperlink(new Run(words)) { FontWeight = FontWeights.SemiBold };
        link.SetResourceReference(TextElement.ForegroundProperty, "Brush.Accent.Text");
        link.Click += (_, _) => open();
        return new TextBlock(link) { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    }

    private async Task LoadAsync(UpdateClient client, UpdateProfile profile, string installKind)
    {
        _message.Text = "Loading releases and checking compatibility…";
        try
        {
            var releases = await client.ListVersionsAsync(_current, _lifetime.Token);
            var others = releases.Where(r => r.Info.Version.CompareTo(_current) != 0).ToList();
            using var gate = new SemaphoreSlim(4);
            var pending = others.Select(async release =>
            {
                await gate.WaitAsync(_lifetime.Token);
                try
                {
                    var manifest = release.Info.AssetAvailable ? await client.LoadCompatibilityAsync(release.Info, _lifetime.Token) : null;
                    return new VersionChoice(release.Info, release.Prerelease,
                        UpdateCompatibility.Evaluate(release.Info, manifest, profile, installKind));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    return new VersionChoice(release.Info, release.Prerelease,
                        new CompatibilityResult(false, "Compatibility could not be verified: " + ex.Message));
                }
                finally { gate.Release(); }
            });
            var choices = await Task.WhenAll(pending);
            _newer = VersionWindows.Side(choices, _current, older: false);
            _older = VersionWindows.Side(choices, _current, older: true);
            if (!_lifetime.IsCancellationRequested) Refresh(Prefer);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _message.Text = "Release history unavailable: " + ex.Message; }
    }

    private void Refresh(AppVersion? keep)
    {
        for (var i = 0; i < 3; i++)
        {
            _filters[i].Content = $"{VersionWindows.Filters[i]}   {VersionWindows.Count(_newer, _older, i)}";
            _filters[i].IsChecked = i == _filter;
        }
        var newerShown = VersionWindows.Apply(_newer, _filter);
        var olderShown = VersionWindows.Apply(_older, _filter);
        _lines.Clear();
        _selected = null;
        _newerPart.Show(newerShown);
        _olderPart.Show(olderShown);
        var chosen = VersionWindows.Preselect(newerShown, olderShown, keep);
        if (chosen is not null && _lines.FirstOrDefault(l => ReferenceEquals(l.Choice, chosen)) is { } line) line.Pick.IsChecked = true;
        ShowSelection();
    }

    private void Select(Line line)
    {
        _selected = line.Choice;
        foreach (var other in _lines) other.Mark(ReferenceEquals(other, line));
        ShowSelection();
    }

    private void ShowSelection()
    {
        Selection = null;
        var choice = _selected;
        var older = choice is not null && choice.Release.Version.CompareTo(_current) < 0;
        var usable = choice is not null && VersionWindows.Installable(choice);
        _select.IsEnabled = usable;
        _select.Content = VersionWindows.Action(usable ? choice : null, older);
        _select.SetResourceReference(StyleProperty, usable && older ? "Button.Danger" : "Button.Primary");
        _message.Text = VersionWindows.Status(usable ? choice : null, older, VersionWindows.Apply(_newer, _filter), VersionWindows.Apply(_older, _filter));
        _compatibility.Text = choice is null ? "" : usable ? choice.Compatibility.Reason : VersionWindows.Note(choice);
    }

    /// <summary>One part of the window: its heading (which folds it), its lines and the words shown when it has none.</summary>
    private sealed class Part
    {
        private readonly VersionHistoryWindow _window;
        private readonly bool _older;
        private readonly StackPanel _rows = new();
        private readonly TextBlock _empty = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(16, 8, 16, 8) };
        private readonly TextBlock _count = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _arrow = new() { Text = "▾", Width = 18, VerticalAlignment = VerticalAlignment.Center };
        private bool _folded;

        public Button Head { get; } = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, MinHeight = LineHeight, Padding = new Thickness(12, 2, 12, 2), Margin = new Thickness(0, 4, 0, 4) };
        public StackPanel Body { get; } = new();

        public Part(VersionHistoryWindow window, bool older)
        {
            _window = window; _older = older;
            var head = new DockPanel { LastChildFill = false };
            DockPanel.SetDock(_count, Dock.Right);
            head.Children.Add(_count); head.Children.Add(_arrow);
            head.Children.Add(new TextBlock { Text = VersionWindows.Section(older), FontSize = 14, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            Head.Content = head;
            Head.SetResourceReference(StyleProperty, "Button.Secondary");
            Head.Click += (_, _) => Toggle();
            _empty.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
            Body.Children.Add(_rows); Body.Children.Add(_empty);
            var name = older ? "Older" : "Newer";
            window.RegisterName(name + "Head", Head);
            window.RegisterName(name + "List", _rows);
            window.RegisterName(name + "Empty", _empty);
            window.RegisterName(name + "Count", _count);
        }

        public void Toggle()
        {
            _folded = !_folded;
            _arrow.Text = _folded ? "▸" : "▾";
            Body.Visibility = _folded ? Visibility.Collapsed : Visibility.Visible;
        }

        public void Show(IReadOnlyList<VersionChoice> shown)
        {
            _rows.Children.Clear();
            _count.Text = VersionWindows.SectionCount(shown.Count);
            foreach (var choice in shown)
            {
                var line = new Line(_window, choice, _older, !_older && VersionWindows.IsLatest(_window._newer, choice));
                _window._lines.Add(line);
                _rows.Children.Add(line.Row);
            }
            _empty.Text = VersionWindows.Empty(_older, _window._filter);
            _empty.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <summary>One version: a line 36 high with its round selector, its words, its "What's changed" link and its date.</summary>
    private sealed class Line
    {
        public VersionChoice Choice { get; }
        public bool Older { get; }
        public RadioButton Pick { get; }
        public Border Row { get; }

        public Line(VersionHistoryWindow window, VersionChoice choice, bool older, bool latest)
        {
            Choice = choice; Older = older;
            var note = VersionWindows.Note(choice);
            var words = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            words.Inlines.Add(new Run(VersionWindows.Line(choice, latest)));
            if (note.Length > 0) words.Inlines.Add(new Run("\n" + note) { FontSize = 13, FontWeight = FontWeights.Normal });
            Pick = new RadioButton { GroupName = "MagpieVersions", Content = words, VerticalContentAlignment = VerticalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 0, 0), Tag = choice.Release.Version.ToString() };
            Pick.SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
            Pick.Checked += (_, _) => window.Select(this);
            var date = new TextBlock { Text = VersionWindows.Date(choice), FontSize = 13, Width = 92, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            date.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
            var link = LinkText(VersionWindows.ChangedLink, () => window.PageOpener(VersionWindows.Page(choice.Release)));
            var row = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(date, Dock.Right);
            DockPanel.SetDock(link, Dock.Right);
            row.Children.Add(date); row.Children.Add(link); row.Children.Add(Pick);
            Row = new Border { Child = row, MinHeight = LineHeight, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(0, 0, 0, 4), Tag = choice.Release.Version.ToString() };
            Mark(false);
        }

        /// <summary>The selected line is tinted: the accent tint for a newer version, the warning tint for an older one.</summary>
        public void Mark(bool selected)
        {
            Row.SetResourceReference(Border.BorderBrushProperty, !selected ? "Brush.Card.Border" : Older ? "Brush.Warning" : "Brush.Accent");
            Row.SetResourceReference(Border.BackgroundProperty, !selected ? "Brush.Card.Background" : Older ? "Brush.Warning.Subtle" : "Brush.Accent.Subtle");
        }
    }
}
