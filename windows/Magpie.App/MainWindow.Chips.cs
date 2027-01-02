using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core.Storage;

namespace Magpie.App;

/// <summary>
/// Design FC1 (queue 59): the filter chips under the search box. A chip writes the word you could type and takes
/// exactly it out again; typing the word lights the chip. The rules and every word are Core's (<see cref="SearchChips"/>).
/// </summary>
public partial class MainWindow
{
    /// <summary>A menu or box of a chip is open: the row stays while "Only while searching" is chosen.</summary>
    private bool _chipBoxOpen;

    /// <summary>The Custom… box of the Date chip. The screen check replaces it: it cannot answer a dialog.</summary>
    public static Func<Window, DateTime?, DateTime?, (DateTime? From, DateTime? To)?> ChipRangeAsker = (owner, from, to) => ChipDateBox.Ask(owner, from, to);

    private IEnumerable<(ChipKind Kind, ToggleButton Button)> ChipButtons() => new[]
    {
        (ChipKind.From, ChipFrom), (ChipKind.To, ChipTo), (ChipKind.Attachment, ChipAttachment),
        (ChipKind.Date, ChipDate), (ChipKind.Account, ChipAccount), (ChipKind.Pinned, ChipPinned),
    };

    private void InitChips()
    {
        _vm.PropertyChanged += OnChipSource;
        AppServices.Engine.Settings.Changed += () => Dispatcher.BeginInvoke(RefreshChips);
        SearchBox.IsKeyboardFocusWithinChanged += (_, _) => RefreshChips();
        FilterChipRow.IsKeyboardFocusWithinChanged += (_, _) => RefreshChips();
        RefreshChips();
    }

    private void OnChipSource(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.SearchText) or nameof(MainViewModel.Current) or nameof(MainViewModel.UnreadOnly)
            or nameof(MainViewModel.IsPersonView) or nameof(MainViewModel.IsFeedView) or nameof(MainViewModel.IsScheduledView))
            RefreshChips();
    }

    /// <summary>Draws the row from what the search box and the open view hold. Cheap: six buttons.</summary>
    public void RefreshChips()
    {
        var states = _vm.ChipStates();
        var row = _vm.ChipRow;
        foreach (var (kind, button) in ChipButtons())
        {
            var state = states.First(s => s.Kind == kind);
            button.Visibility = row.Contains(kind) || state.Lit ? Visibility.Visible : Visibility.Collapsed;
            button.IsChecked = state.Lit;
            button.Content = ChipFace(state);
            button.ToolTip = state.Locked || state.Problem ? state.Tip : state.Lit && SearchChips.Opens(kind) ? state.Label : SearchChips.TipOf(kind);
            System.Windows.Automation.AutomationProperties.SetName(button, state.Label);
            button.Opacity = state.Locked ? 0.72 : 1;   // a saved view's own chips: a lighter fill
            if (state.Problem)
            {
                button.SetResourceReference(BackgroundProperty, "Brush.Warning.Subtle");
                button.SetResourceReference(BorderBrushProperty, "Brush.Warning");
                button.SetResourceReference(ForegroundProperty, "Brush.Warning");
            }
            else
            {
                button.ClearValue(BackgroundProperty);
                button.ClearValue(BorderBrushProperty);
                button.ClearValue(ForegroundProperty);
            }
        }
        UnreadChip.SetCurrentValue(ToggleButton.IsCheckedProperty, _vm.UnreadLit);
        var lit = states.Any(s => s.Lit && s.Kind != ChipKind.Unread);
        var keyboard = _chipBoxOpen || SearchBox.IsKeyboardFocusWithin || FilterChipRow.IsKeyboardFocusWithin;
        FilterChipRow.Visibility = _vm.ChipRowShown(keyboard, lit) ? Visibility.Visible : Visibility.Collapsed;
        ClearChipsLink.Visibility = string.IsNullOrWhiteSpace(_vm.SearchText) ? Visibility.Collapsed : Visibility.Visible;
        var line = _vm.ChipScopeLine;
        SearchScopeLine.Text = line;
        SearchScopeLine.Visibility = line.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>The words on a chip: "From ▾", or "From: Anita Rao" with its own ✕ — two places to click.</summary>
    private object ChipFace(ChipState state)
    {
        var opens = SearchChips.Opens(state.Kind);
        if (!state.Lit) return state.Label + (opens ? " ▾" : "");
        var words = new TextBlock { Text = state.Label, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = SearchChips.MaxLabelWidth, VerticalAlignment = VerticalAlignment.Center };
        if (state.Locked || !opens) return words;
        var clear = new Button
        {
            Content = "✕", Tag = state.Kind, ToolTip = SearchChips.ClearOneTip, Focusable = false, Padding = new Thickness(5, 0, 0, 0), MinHeight = 0, MinWidth = 0,
            FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0),
        };
        clear.SetResourceReference(StyleProperty, "Button.Link");
        clear.SetBinding(ForegroundProperty, new System.Windows.Data.Binding(nameof(Foreground)) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ToggleButton), 1) });
        System.Windows.Automation.AutomationProperties.SetName(clear, SearchChips.ClearOneTip);
        clear.Click += (_, e) => { _vm.ClearChip(state.Kind); e.Handled = true; };
        var face = new StackPanel { Orientation = Orientation.Horizontal };
        face.Children.Add(words);
        face.Children.Add(clear);
        return face;
    }

    private ChipState ChipOf(ChipKind kind) => _vm.ChipStates().First(s => s.Kind == kind);

    private void OnChip(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: string tag } || !Enum.TryParse<ChipKind>(tag, out var kind)) return;
        var state = ChipOf(kind);
        if (state.Locked) ShowChipMenu(kind, new[] { ReaderMenus.Item(SearchChips.EditView, () => EditWorkspaceView(_vm.Current?.SavedView)) });
        else if (SearchChips.Opens(kind)) OpenChip(kind);
        else _vm.ToggleChip(kind);
        RefreshChips();   // the button turned itself; the search box decides
    }

    private void OnUnreadChip(object sender, RoutedEventArgs e)
    {
        _vm.ToggleUnread();
        UnreadChip.SetCurrentValue(ToggleButton.IsCheckedProperty, _vm.UnreadLit);   // a click turned the button by itself; the binding stays
    }

    private void OnClearChips(object sender, RoutedEventArgs e) { _vm.SearchText = ""; SearchBox.Focus(); }

    private ToggleButton ChipButton(ChipKind kind) => ChipButtons().First(c => c.Kind == kind).Button;

    /// <summary>Opens what a chip opens: the person box, the Date menu, the Account menu. Also from Ctrl+K.</summary>
    public void OpenChip(ChipKind kind)
    {
        var state = ChipOf(kind);
        switch (kind)
        {
            case ChipKind.From or ChipKind.To:
                _chipBoxOpen = true;
                RefreshChips();
                var sender = kind == ChipKind.From && _vm.Reader.HasThread ? _vm.Reader.SenderAddress : null;
                ChipPersonBox.Open(ChipButton(kind), kind, state.Lit && !state.Locked ? state.Value : "", sender, _vm.ChipPeople,
                    value => _vm.SetChipPerson(kind, value), () => { _chipBoxOpen = false; RefreshChips(); });
                break;
            case ChipKind.Date:
                ShowChipMenu(kind, SearchChips.DateChoices.Select(choice => ReaderMenus.Item(choice.Label, () =>
                {
                    if (choice.Word != null) { _vm.SetChipDate(choice.Word); return; }
                    var now = Magpie.Core.Storage.SearchQuery.Parse(_vm.SearchText, _vm.SearchAccounts);
                    var custom = now.DateWord == null;
                    if (ChipRangeAsker(this, custom ? now.After?.LocalDateTime.Date : null, custom ? now.Before?.LocalDateTime.Date.AddDays(-1) : null) is { } range)
                        _vm.SetChipRange(range.From, range.To);
                }, isChecked: choice.Word == null ? state.Lit && !state.Locked && state.Value.Length == 0 : choice.Word.Length == 0 ? !state.Lit : state.Lit && !state.Locked && state.Value == choice.Word)));
                break;
            case ChipKind.Account:
                var accounts = _vm.SearchAccounts;
                var items = new List<MenuItem> { ReaderMenus.Item(SearchChips.AllAccounts, () => _vm.SetChipAccount(null), isChecked: !state.Lit) };
                items.AddRange(accounts.Select(a => ReaderMenus.Item(a.Email, () => _vm.SetChipAccount(a.Email), isChecked: state.Lit && !state.Locked && state.Value.Equals(a.Email, StringComparison.OrdinalIgnoreCase))));
                ShowChipMenu(kind, items);
                break;
        }
    }

    private void ShowChipMenu(ChipKind kind, IEnumerable<MenuItem> items)
    {
        var anchor = kind == ChipKind.Unread ? (FrameworkElement)UnreadChip : ChipButton(kind);
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        foreach (var item in items) menu.Items.Add(item);
        _chipBoxOpen = true;
        menu.Closed += (_, _) => { _chipBoxOpen = false; RefreshChips(); };
        LastChipMenu = menu;
        ChipMenuShower(menu);
    }

    /// <summary>The menu a chip opened last; the screen check reads its lines.</summary>
    public ContextMenu? LastChipMenu { get; private set; }

    /// <summary>Shows a chip's menu. The screen check replaces it: it reads the lines and presses one itself.</summary>
    public static Action<ContextMenu> ChipMenuShower = menu => menu.IsOpen = true;

    /// <summary>Ctrl+Shift+F: the keyboard goes to the first chip.</summary>
    private void FocusChips()
    {
        if (!_vm.ChipsApply) return;
        _vm.IsCalendarView = false;
        _chipBoxOpen = true;   // "Only while searching": the row has to be there to take the keyboard
        RefreshChips();
        Dispatcher.BeginInvoke(() =>
        {
            ChipButtons().Select(c => c.Button).FirstOrDefault(b => b.Visibility == Visibility.Visible)?.Focus();
            _chipBoxOpen = false;
            RefreshChips();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>In the row: Delete or Backspace clears a lit chip, Esc goes back to the search box, ↓ to the list.</summary>
    private void OnChipRowKey(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is not ToggleButton { Tag: string tag } || !Enum.TryParse<ChipKind>(tag, out var kind)) return;
        if (e.Key is Key.Delete or Key.Back)
        {
            var state = ChipOf(kind);
            if (state.Lit && !state.Locked) _vm.ClearChip(kind);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape) { SearchBox.Focus(); e.Handled = true; }
        else if (e.Key == Key.Down) { ThreadList.Focus(); if (_vm.Threads.Count > 0) _vm.Selected ??= _vm.Threads[0]; e.Handled = true; }
    }
}
