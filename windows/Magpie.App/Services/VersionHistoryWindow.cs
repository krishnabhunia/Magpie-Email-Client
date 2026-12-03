using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Magpie.Core.Updates;

namespace Magpie.App.Services;

/// <summary>
/// The Update window (only newer versions; All, New Release, Beta Updates) or the Downgrade window (only older
/// versions; All Older Version, Old Beta Version, Old Release Version) — two windows and two pipelines (design UD1,
/// 2 Dec 2026). Browsing never installs: only the action button returns a version, and the caller confirms it.
/// </summary>
public sealed class VersionHistoryWindow : Window
{
    private readonly AppVersion _current;
    private readonly bool _older;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ToggleButton[] _filters = new ToggleButton[3];
    private readonly ListBox _versions = new() { MinHeight = 140, Margin = new Thickness(0, 12, 0, 6), HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _empty = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(16, 32, 16, 32) };
    private readonly TextBlock _summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _compatibility = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly Button _details = new() { Content = "What's new in this version", IsEnabled = false, MinWidth = 190, Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _select = new() { Content = "Choose a version", IsEnabled = false, MinWidth = 190 };
    private IReadOnlyList<VersionChoice> _side = [];
    private int _filter;

    public ReleaseInfo? Selection { get; private set; }
    public bool IsRollback => _older;
    public bool IsBeta { get; private set; }

    public VersionHistoryWindow(UpdateClient client, AppVersion current, UpdateProfile profile, string installKind, bool older)
        : this(current, [], older, showPin: true)
    {
        Loaded += async (_, _) => await LoadAsync(client, profile, installKind);
    }

    /// <summary>The same window with an already checked catalogue; used by the native UI smoke tests.</summary>
    public VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices, bool older)
        : this(current, choices, older, showPin: false) { }

    private VersionHistoryWindow(AppVersion current, IReadOnlyList<VersionChoice> choices, bool older, bool showPin)
    {
        _current = current;
        _older = older;
        _side = VersionWindows.Side(choices, current, older);
        Title = VersionWindows.Title(older);
        Width = 760; Height = 690; MinWidth = 620; MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());
        RegisterName("ReleaseList", _versions);
        RegisterName("ReleaseSummary", _summary);
        RegisterName("CompatibilityMessage", _compatibility);
        RegisterName("SelectVersionButton", _select);
        RegisterName("EmptyMessage", _empty);

        var root = new DockPanel { Margin = new Thickness(22) };
        Content = root;
        var actions = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, Margin = new Thickness(10, 0, 0, 0) };
        cancel.SetResourceReference(StyleProperty, "Button.Secondary");
        _details.SetResourceReference(StyleProperty, "Button.Secondary");
        _select.SetResourceReference(StyleProperty, older ? "Button.Danger" : "Button.Primary");
        cancel.Click += (_, _) => Close();
        _select.Click += (_, _) =>
        {
            if (_versions.SelectedItem is not VersionRow row || !VersionWindows.Installable(row.Choice)) return;
            Selection = row.Choice.Release;
            IsBeta = row.Choice.Prerelease;
            DialogResult = true;
        };
        _details.Click += (_, _) =>
        {
            if (_versions.SelectedItem is VersionRow row)
                new ReleaseNotesWindow(row.Choice.Release, _current.ToString()) { Owner = this }.ShowDialog();
        };
        DockPanel.SetDock(_details, Dock.Left);
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(_select, Dock.Right);
        actions.Children.Add(_details); actions.Children.Add(cancel); actions.Children.Add(_select);
        DockPanel.SetDock(actions, Dock.Bottom); root.Children.Add(actions);

        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text = VersionWindows.Heading(older), FontWeight = FontWeights.SemiBold, FontSize = 21 });
        header.Children.Add(new TextBlock { Text = VersionWindows.Installed(current, older), Margin = new Thickness(0, 6, 0, 12), TextWrapping = TextWrapping.Wrap });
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

        var filters = new WrapPanel();
        var labels = VersionWindows.Filters(older);
        for (var i = 0; i < 3; i++)
        {
            var index = i;
            var chip = new ToggleButton { Margin = new Thickness(0, 0, 8, 6), MinHeight = 34, Padding = new Thickness(14, 0, 14, 0), Tag = labels[i] };
            chip.SetResourceReference(StyleProperty, "Button.Chip");
            chip.Click += (_, _) => SelectFilter(index);
            _filters[i] = chip;
            RegisterName("Filter" + i, chip);
            filters.Children.Add(chip);
        }
        header.Children.Add(filters);
        if (older)
        {
            var warn = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 6, 0, 0), BorderThickness = new Thickness(1) };
            warn.SetResourceReference(Border.BackgroundProperty, "Brush.Warning.Subtle");
            warn.SetResourceReference(Border.BorderBrushProperty, "Brush.Warning");
            warn.Child = new TextBlock { Text = VersionWindows.DowngradeWarning, TextWrapping = TextWrapping.Wrap };
            header.Children.Add(warn);
        }

        var details = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        details.Children.Add(_message); details.Children.Add(_compatibility);
        details.Children.Add(new ScrollViewer { Content = _summary, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        DockPanel.SetDock(details, Dock.Bottom); root.Children.Add(details);
        _empty.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        var list = new Grid();
        list.Children.Add(_versions); list.Children.Add(_empty);
        _versions.DisplayMemberPath = nameof(VersionRow.Label);
        _versions.SelectionChanged += (_, _) => ShowSelection();
        root.Children.Add(list);
        Closed += (_, _) => _lifetime.Cancel();
        Refresh(null);
    }

    /// <summary>The version to select when the list first appears (the one the title-bar button named).</summary>
    public AppVersion? Prefer { get; set; }

    public void SelectFilter(int index)
    {
        _filter = Math.Clamp(index, 0, 2);
        Refresh((_versions.SelectedItem as VersionRow)?.Choice.Release.Version);
    }

    private async Task LoadAsync(UpdateClient client, UpdateProfile profile, string installKind)
    {
        _message.Text = "Loading releases and checking compatibility…";
        try
        {
            var releases = await client.ListVersionsAsync(_current, _lifetime.Token);
            var mine = releases.Where(r => _older ? r.Info.Version.CompareTo(_current) < 0 : r.Info.Version.CompareTo(_current) > 0).ToList();
            using var gate = new SemaphoreSlim(4);
            var pending = mine.Select(async release =>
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
            _side = VersionWindows.Side(await Task.WhenAll(pending), _current, _older);
            if (!_lifetime.IsCancellationRequested) Refresh(Prefer);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _message.Text = "Release history unavailable: " + ex.Message; }
    }

    private void Refresh(AppVersion? keep)
    {
        var labels = VersionWindows.Filters(_older);
        for (var i = 0; i < 3; i++)
        {
            _filters[i].Content = $"{labels[i]}   {VersionWindows.Apply(_side, _older, i).Count}";
            _filters[i].IsChecked = i == _filter;
        }
        var shown = VersionWindows.Apply(_side, _older, _filter);
        var rows = shown.Select(c => new VersionRow(c, VersionWindows.IsLatest(_side, c, _older))).ToList();
        _versions.ItemsSource = rows;
        _versions.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        _empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _empty.Text = VersionWindows.Empty(_older, _filter);
        _message.Text = VersionWindows.Status(shown, _older);
        var chosen = VersionWindows.Preselect(shown, keep);
        _versions.SelectedItem = chosen is null ? null : rows.First(r => ReferenceEquals(r.Choice, chosen));
        ShowSelection();
    }

    private void ShowSelection()
    {
        Selection = null;
        if (_versions.SelectedItem is not VersionRow row)
        {
            _select.IsEnabled = false; _details.IsEnabled = false;
            _select.Content = VersionWindows.Action(null, _older);
            _summary.Text = ""; _compatibility.Text = "";
            return;
        }
        var choice = row.Choice;
        var usable = VersionWindows.Installable(choice);
        _select.IsEnabled = usable;
        _details.IsEnabled = true;
        _select.Content = VersionWindows.Action(usable ? choice : null, _older);
        _compatibility.Text = usable ? choice.Compatibility.Reason : VersionWindows.Note(choice);
        _summary.Text = string.IsNullOrWhiteSpace(choice.Release.Notes) ? "No release notes were published."
            : choice.Release.Notes.Replace("\r", "").Replace("**", "");
    }

    private sealed record VersionRow(VersionChoice Choice, bool Latest)
    {
        public string Label
        {
            get
            {
                var note = VersionWindows.Note(Choice);
                return VersionWindows.Line(Choice, Latest) + (note.Length > 0 ? "\n" + note : "");
            }
        }
    }
}
