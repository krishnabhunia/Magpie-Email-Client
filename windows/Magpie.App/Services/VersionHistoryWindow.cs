using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Magpie.Core.Updates;

namespace Magpie.App.Services;

/// <summary>
/// The Update or downgrade window: one window with ONE list (design UD2 revision 4, option B, 12 Dec 2026).
/// Newest first: the new versions on top, the current version in its place (light yellow), the old versions below.
/// Nothing folds and there are no headings; two tags on every line say what it is (New / Current / Old, then
/// Release / Beta). Three filters (All, Release, Beta) work on the whole list, and one "What's changed" button at
/// the bottom left opens the release notes of the selected line.
/// A version whose copy is saved on this PC has the "On this PC" mark at the end of its line, beside the date (design
/// VP1 revision 2, option A): a mark, not a third tag.
/// Browsing never installs: only the action button returns a version, and the caller confirms it.
/// </summary>
public sealed class VersionHistoryWindow : Window
{
    /// <summary>The height of one version line. It was 48 in the two windows of design UD1; the text sizes are unchanged.</summary>
    public const double LineHeight = 36;

    private readonly AppVersion _current;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ToggleButton[] _filters = new ToggleButton[3];
    private readonly StackPanel _list = new();
    private readonly TextBlock _newerEmpty = EmptyWords();
    private readonly TextBlock _olderEmpty = EmptyWords();
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap, MinHeight = 34 };
    private readonly TextBlock _compatibility = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
    private readonly Button _select = new() { Content = "Choose a version", IsEnabled = false, MinWidth = 190 };
    private readonly Button _changes = new() { Content = VersionWindows.ChangedLink, IsEnabled = false, MinWidth = 130 };
    private readonly TextBlock _changesVersion = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
    private readonly List<Line> _lines = [];
    private readonly IReadOnlySet<string>? _kept;
    private IReadOnlyList<VersionChoice> _newer = [];
    private IReadOnlyList<VersionChoice> _older = [];
    private Line? _selected;
    private int _filter;

    public ReleaseInfo? Selection { get; private set; }
    /// <summary>True when the version the button returned is older than the running one.</summary>
    public bool IsRollback { get; private set; }
    public bool IsBeta { get; private set; }
    /// <summary>The line the button returned, with what was checked about it; the confirm screen reads it.</summary>
    public VersionChoice? SelectedChoice { get; private set; }
    /// <summary>True when the version the button returned has the "On this PC" mark.</summary>
    public bool SelectedOnThisPc { get; private set; }
    /// <summary>Every version of the list, whatever the filter shows; the current one is not among them.</summary>
    public IReadOnlyList<VersionChoice> Choices => [.. _newer, .. _older];
    /// <summary>When GitHub published the running version, if its release is in the catalogue.</summary>
    public DateTimeOffset? CurrentPublished { get; set; }

    /// <summary>Opens a release page in the browser. The smoke test replaces it, so a test never opens a browser.</summary>
    public Action<string> PageOpener { get; set; } = Ui.OpenExternal;

    /// <param name="kept">The versions saved on this PC (<see cref="KeptVersions.Versions"/>): their lines get the mark.</param>
    /// <param name="loaded">
    /// A catalogue this window already loaded and checked. "Pick a different version" opens the list again with it,
    /// so GitHub is not asked a second time for the same answer.
    /// </param>
    public VersionHistoryWindow(UpdateClient client, AppVersion current, UpdateProfile profile, string installKind,
        IReadOnlySet<string>? kept = null, IReadOnlyList<VersionChoice>? loaded = null)
        : this(current, loaded ?? [], showPin: true, kept)
    {
        if (loaded is null) Loaded += async (_, _) => await LoadAsync(client, profile, installKind);
        else Loaded += (_, _) => { if (Prefer is not null) Refresh(Prefer, keepCurrent: false); };
    }

    /// <summary>The same window with an already checked catalogue; used by the native UI smoke tests.</summary>
    public VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices, IReadOnlySet<string>? kept = null)
        : this(current, choices, showPin: false, kept) { }

    private VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices, bool showPin, IReadOnlySet<string>? kept)
    {
        _current = current;
        _kept = kept;
        _newer = VersionWindows.Side(choices, current, older: false);
        _older = VersionWindows.Side(choices, current, older: true);
        CurrentPublished = choices.FirstOrDefault(c => c.Release.Version.CompareTo(current) == 0)?.Release.Published;
        Title = VersionWindows.Title;
        Width = 760; Height = 690; MinWidth = 620; MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());
        RegisterName("CompatibilityMessage", _compatibility);
        RegisterName("StatusMessage", _message);
        RegisterName("SelectVersionButton", _select);
        RegisterName("ChangesButton", _changes);
        RegisterName("ChangesVersion", _changesVersion);
        RegisterName("VersionList", _list);
        RegisterName("NewerEmpty", _newerEmpty);
        RegisterName("OlderEmpty", _olderEmpty);

        var root = new DockPanel { Margin = new Thickness(22) };
        Content = root;
        var actions = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, Margin = new Thickness(10, 0, 0, 0) };
        cancel.SetResourceReference(StyleProperty, "Button.Secondary");
        _select.SetResourceReference(StyleProperty, "Button.Primary");
        _changes.SetResourceReference(StyleProperty, "Button.Secondary");
        _changesVersion.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        cancel.Click += (_, _) => Close();
        _select.Click += (_, _) =>
        {
            if (_selected?.Choice is not { } choice || !VersionWindows.Installable(choice)) return;
            Selection = choice.Release;
            SelectedChoice = choice;
            SelectedOnThisPc = _selected.OnThisPc;
            IsBeta = choice.Prerelease;
            IsRollback = choice.Release.Version.CompareTo(_current) < 0;
            DialogResult = true;
        };
        // One button for every line: the release notes of the selected version. It never changes the selection.
        _changes.Click += (_, _) => { if (_selected is { } line) PageOpener(line.Page); };
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(_select, Dock.Right);
        DockPanel.SetDock(_changes, Dock.Left);
        DockPanel.SetDock(_changesVersion, Dock.Left);
        actions.Children.Add(cancel); actions.Children.Add(_select); actions.Children.Add(_changes); actions.Children.Add(_changesVersion);
        DockPanel.SetDock(actions, Dock.Bottom); root.Children.Add(actions);

        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text = VersionWindows.Heading, FontWeight = FontWeights.SemiBold, FontSize = 21, Margin = new Thickness(0, 0, 0, 6) });
        var lead = new TextBlock { Text = VersionWindows.Lead, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
        lead.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        header.Children.Add(lead);
        if (showPin && UpdateService.PinnedVersion is { Length: > 0 } pinned)
        {
            var pinLabel = new TextBlock { Text = $"Pinned to v{pinned}: automatic checks are paused. Installation always needs your confirmation.",
                Margin = new Thickness(0, 0, 0, 5), TextWrapping = TextWrapping.Wrap };
            var clear = new Button { Content = VersionPicker.ResumeUpdates, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
            clear.SetResourceReference(StyleProperty, "Button.Secondary");
            clear.Click += (_, _) =>
            {
                try { UpdateService.ClearVersionPin(); pinLabel.Text = "Version pin cleared. Automatic checks can be resumed in Settings."; clear.IsEnabled = false; }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not clear version pin"); }
            };
            header.Children.Add(pinLabel); header.Children.Add(clear);
        }

        var filters = new WrapPanel();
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

        var scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 6, 0, 0), Focusable = false };
        RegisterName("VersionScroll", scroll);
        root.Children.Add(scroll);
        Closed += (_, _) => _lifetime.Cancel();
        Refresh(null, keepCurrent: false);
    }

    /// <summary>The version to select when the list first appears (the one the title-bar button named).</summary>
    public AppVersion? Prefer { get; set; }

    /// <summary>The versions shown above the current one (newer) and below it (older), top to bottom.</summary>
    public IReadOnlyList<string> NewerShown => _lines.Where(l => l is { IsCurrent: false, Older: false }).Select(l => l.Version).ToList();
    public IReadOnlyList<string> OlderShown => _lines.Where(l => l.Older).Select(l => l.Version).ToList();
    /// <summary>Every line of the list, top to bottom, the current version in its place.</summary>
    public IReadOnlyList<string> Shown => _lines.Select(l => l.Version).ToList();
    /// <summary>The version of the selected line, or null when no line is selected.</summary>
    public string? SelectedVersion => _selected?.Version;
    /// <summary>The versions whose line has the "On this PC" mark, top to bottom.</summary>
    public IReadOnlyList<string> OnThisPcShown => _lines.Where(l => l.OnThisPc).Select(l => l.Version).ToList();

    public void SelectFilter(int index)
    {
        _filter = Math.Clamp(index, 0, 2);
        Refresh(_selected?.Choice?.Release.Version, keepCurrent: _selected is { IsCurrent: true });
    }

    /// <summary>Selects the line of a version (the current one too), as a click on it does. False when the version is not shown.</summary>
    public bool SelectVersion(string version)
    {
        var line = _lines.FirstOrDefault(l => l.Version == version);
        if (line is null) return false;
        line.Pick.IsChecked = true;
        return true;
    }

    private static TextBlock EmptyWords()
    {
        var words = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(16, 8, 16, 12) };
        words.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        return words;
    }

    private async Task LoadAsync(UpdateClient client, UpdateProfile profile, string installKind)
    {
        _message.Text = "Loading releases and checking compatibility…";
        try
        {
            var releases = await client.ListVersionsAsync(_current, _lifetime.Token);
            var others = releases.Where(r => r.Info.Version.CompareTo(_current) != 0).ToList();
            CurrentPublished = releases.Where(r => r.Info.Version.CompareTo(_current) == 0).Select(r => r.Info.Published).FirstOrDefault() ?? CurrentPublished;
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
            if (!_lifetime.IsCancellationRequested) Refresh(Prefer, keepCurrent: false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _message.Text = "Release history unavailable: " + ex.Message; }
    }

    private void Refresh(AppVersion? keep, bool keepCurrent)
    {
        for (var i = 0; i < 3; i++)
        {
            _filters[i].Content = $"{VersionWindows.Filters[i]}   {VersionWindows.Count(_newer, _older, i)}";
            _filters[i].IsChecked = i == _filter;
        }
        var newerShown = VersionWindows.Apply(_newer, _filter);
        var olderShown = VersionWindows.Apply(_older, _filter);
        _lines.Clear();
        _list.Children.Clear();
        _selected = null;

        // One list, newest first: the new versions, the current version in its place, the old versions.
        foreach (var choice in newerShown) Add(new Line(this, choice, older: false, VersionWindows.IsLatest(_newer, choice)));
        if (newerShown.Count == 0) { _newerEmpty.Text = VersionWindows.Empty(false, _filter); _list.Children.Add(_newerEmpty); }
        var current = new Line(this, _current);
        Add(current);
        foreach (var choice in olderShown) Add(new Line(this, choice, older: true, latest: false));
        if (olderShown.Count == 0) { _olderEmpty.Text = VersionWindows.Empty(true, _filter); _list.Children.Add(_olderEmpty); }
        if (FindName("CurrentLine") is not null) UnregisterName("CurrentLine");
        RegisterName("CurrentLine", current.Row);

        // An older version is never selected for the user: with nothing newer to offer, the current version's line is.
        var chosen = keepCurrent ? null : VersionWindows.Preselect(newerShown, olderShown, keep);
        var line = chosen is null ? current : _lines.FirstOrDefault(l => ReferenceEquals(l.Choice, chosen)) ?? current;
        line.Pick.IsChecked = true;
        ShowSelection();
    }

    private void Add(Line line)
    {
        _lines.Add(line);
        _list.Children.Add(line.Row);
    }

    private void Select(Line line)
    {
        _selected = line;
        foreach (var other in _lines) other.Mark(ReferenceEquals(other, line));
        ShowSelection();
    }

    private void ShowSelection()
    {
        Selection = null;
        SelectedChoice = null;
        SelectedOnThisPc = false;
        var line = _selected;
        var choice = line?.Choice;
        var current = line is { IsCurrent: true };
        var older = line is { Older: true };
        var usable = choice is not null && VersionWindows.Installable(choice);
        _select.IsEnabled = usable;
        _select.Content = VersionWindows.Action(choice, older, current);
        _select.SetResourceReference(StyleProperty, usable && older ? "Button.Danger" : "Button.Primary");
        _message.Text = VersionWindows.Status(choice, older, VersionWindows.Apply(_newer, _filter), VersionWindows.Apply(_older, _filter), current);
        _compatibility.Text = choice is null ? "" : usable ? choice.Compatibility.Reason : VersionWindows.Note(choice);
        _changes.IsEnabled = line is not null;
        _changesVersion.Text = line is null ? "" : "v" + line.Version;
    }

    /// <summary>A small rounded tag: New / Current / Old, Release / Beta, Latest.</summary>
    internal static Border Chip(string words, string? background, string border, string foreground, double width = double.NaN, bool bold = false)
    {
        var text = new TextBlock { Text = words, FontSize = 12, FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        text.SetResourceReference(TextBlock.ForegroundProperty, foreground);
        var chip = new Border { Child = text, CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1), Padding = new Thickness(8, 0, 8, 1),
            MinHeight = 18, Width = width, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Tag = words };
        if (background is not null) chip.SetResourceReference(Border.BackgroundProperty, background);
        chip.SetResourceReference(Border.BorderBrushProperty, border);
        return chip;
    }

    /// <summary>The first tag of a line or a card: New (accent), Current (yellow) or Old (grey), all the same width.</summary>
    internal static Border FirstTag(string tag) =>
        tag == VersionWindows.CurrentTag
            ? Chip(tag, "Brush.Version.Current.Tag", "Brush.Version.Current.Border", "Brush.Version.Current.TagText", width: 66, bold: true)
            : tag == VersionWindows.NewTag
                ? Chip(tag, "Brush.Accent.Subtle", "Brush.Accent", "Brush.Accent.Text", width: 66, bold: true)
                : Chip(tag, null, "Brush.Text.Secondary", "Brush.Text.Secondary", width: 66, bold: true);

    /// <summary>The second tag: Release (green) or Beta (amber).</summary>
    internal static Border ChannelTag(bool beta) => beta
        ? Chip(VersionWindows.ChannelTag(true), null, "Brush.Warning", "Brush.Warning")
        : Chip(VersionWindows.ChannelTag(false), null, "Brush.Success", "Brush.Success");

    /// <summary>
    /// The "On this PC" mark: a small PC with a tick and the plain words. It is not a tag (no outline, no fill), so a
    /// line keeps its two tags. Pointing at it says what it means.
    /// </summary>
    private static StackPanel OnThisPcMark(AppVersion version)
    {
        var picture = new IconChip { Icon = "onthispc", Size = 16, Plain = true };
        picture.SetResourceReference(IconChip.StrokeProperty, "Brush.Accent.Text");
        var words = new TextBlock { Text = VersionPicker.OnThisPc, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        words.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Body");
        // A transparent background makes the whole mark answer to the pointer, not only its letters.
        var mark = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0),
            Background = System.Windows.Media.Brushes.Transparent, Tag = VersionPicker.OnThisPc, ToolTip = VersionPicker.OnThisPcTip(version) };
        ToolTipService.SetShowDuration(mark, 20000);
        mark.Children.Add(picture); mark.Children.Add(words);
        return mark;
    }

    /// <summary>
    /// One line of the list, 36 high: its round selector, two tags (New / Current / Old, then Release / Beta),
    /// the version, the "On this PC" mark when a copy is saved here, and its date. The current version's own line
    /// has no version to install.
    /// </summary>
    private sealed class Line
    {
        /// <summary>The version to install; null on the current version's line.</summary>
        public VersionChoice? Choice { get; }
        public bool IsCurrent { get; }
        public bool Older { get; }
        public string Version { get; }
        /// <summary>The page "What's changed" opens for this line.</summary>
        public string Page { get; }
        public RadioButton Pick { get; }
        public Border Row { get; }
        /// <summary>True when the line has the "On this PC" mark.</summary>
        public bool OnThisPc { get; }

        /// <summary>A newer or an older version.</summary>
        public Line(VersionHistoryWindow window, VersionChoice choice, bool older, bool latest)
            : this(window, choice.Release.Version, choice.Prerelease, VersionWindows.Tag(older), latest,
                VersionWindows.Note(choice), VersionWindows.Date(choice), VersionWindows.Line(choice, older, latest),
                VersionPicker.ShowsMark(choice, window._kept))
        {
            Choice = choice; Older = older;
            Page = VersionWindows.Page(choice.Release);
        }

        /// <summary>The current version, in its place between the newer and the older ones.</summary>
        public Line(VersionHistoryWindow window, AppVersion current)
            : this(window, current, current.IsPrerelease, VersionWindows.CurrentTag, latest: false, note: "", date: "", VersionWindows.CurrentLine(current), onThisPc: false)
        {
            IsCurrent = true;
            Page = VersionWindows.ReleasePage(current);
            Mark(false);
        }

        private Line(VersionHistoryWindow window, AppVersion version, bool beta, string tag, bool latest, string note, string date, string spoken, bool onThisPc)
        {
            Version = version.ToString();
            Page = "";
            OnThisPc = onThisPc;
            spoken = VersionPicker.Spoken(spoken, onThisPc);
            var tags = new StackPanel { Orientation = Orientation.Horizontal };
            tags.Children.Add(FirstTag(tag));
            tags.Children.Add(new TextBlock { Text = "v" + Version, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            tags.Children.Add(ChannelTag(beta));
            if (latest) tags.Children.Add(Chip("Latest", null, "Brush.Accent", "Brush.Accent.Text"));
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(tags);
            if (note.Length > 0) words.Children.Add(new TextBlock { Text = note, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 3) });
            Pick = new RadioButton { GroupName = "MagpieVersions", Content = words, VerticalContentAlignment = VerticalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 0, 0), Tag = Version };
            AutomationProperties.SetName(Pick, note.Length > 0 ? spoken + ". " + note : spoken);
            if (onThisPc) AutomationProperties.SetHelpText(Pick, VersionPicker.OnThisPcTip(version));
            Pick.SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
            Pick.Checked += (_, _) => window.Select(this);
            var when = new TextBlock { Text = date, FontSize = 13, Width = 92, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            when.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
            // The selector with the tags takes the room that is left; the mark and the date stand at the end of the line.
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(when, 2);
            row.Children.Add(when); row.Children.Add(Pick);
            if (onThisPc)
            {
                var mark = OnThisPcMark(version);
                Grid.SetColumn(mark, 1);
                row.Children.Add(mark);
            }
            Row = new Border { Child = row, MinHeight = LineHeight, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(0, 0, 0, 4), Tag = Version };
            Mark(false);
        }

        /// <summary>The selected line has the accent outline. The current version's line stays light yellow, selected or not.</summary>
        public void Mark(bool selected)
        {
            Row.SetResourceReference(Border.BorderBrushProperty, selected ? "Brush.Accent" : IsCurrent ? "Brush.Version.Current.Border" : "Brush.Card.Border");
            Row.SetResourceReference(Border.BackgroundProperty, IsCurrent ? "Brush.Version.Current.Background" : selected ? "Brush.Accent.Subtle" : "Brush.Card.Background");
        }
    }
}
