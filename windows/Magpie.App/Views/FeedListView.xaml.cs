using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Magpie.App.Services;
using Magpie.App.ViewModels;

namespace Magpie.App.Views;

/// <summary>
/// Design RS1: the list of feed items. The selection is kept in step with <see cref="MainViewModel.FeedSelected"/> by
/// hand, not by a two-way binding: two of these views exist (the feed view's and the Pinned group's), and a list that
/// does not hold the open item must not clear it.
/// </summary>
public partial class FeedListView : UserControl
{
    public static readonly DependencyProperty PinnedProperty = DependencyProperty.Register(
        nameof(Pinned), typeof(bool), typeof(FeedListView), new PropertyMetadata(false, (d, _) => ((FeedListView)d).Apply()));
    public static readonly DependencyProperty ShowTicksProperty = DependencyProperty.Register(
        nameof(ShowTicks), typeof(bool), typeof(FeedListView), new PropertyMetadata(true));

    private MainViewModel? _vm;
    private bool _setting;

    /// <summary>True for the group of pinned feed items above the pinned emails.</summary>
    public bool Pinned { get => (bool)GetValue(PinnedProperty); set => SetValue(PinnedProperty, value); }
    public bool ShowTicks { get => (bool)GetValue(ShowTicksProperty); set => SetValue(ShowTicksProperty, value); }

    public FeedListView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach();
        Unloaded += (_, _) => { if (_vm != null) _vm.PropertyChanged -= OnVmChanged; };
        Loaded += (_, _) => Attach();
    }

    private void Attach()
    {
        if (_vm != null) _vm.PropertyChanged -= OnVmChanged;
        _vm = DataContext as MainViewModel;
        if (_vm != null) _vm.PropertyChanged += OnVmChanged;
        Apply();
    }

    private void Apply()
    {
        ShowTicks = !Pinned;
        FeedHead.Visibility = Pinned ? Visibility.Collapsed : Visibility.Visible;
        PinnedHead.Visibility = Pinned ? Visibility.Visible : Visibility.Collapsed;
        if (Pinned)
        {
            BindingOperations.ClearBinding(FeedBulkBar, VisibilityProperty);
            FeedBulkBar.Visibility = Visibility.Collapsed;
            BindingOperations.ClearBinding(FeedEmpty, TextBlock.TextProperty);
            FeedEmpty.Text = "";
        }
        FeedList.ItemsSource = _vm == null ? null : Pinned ? _vm.PinnedFeedRows : _vm.FeedRows;
        SyncMore();
        SyncSelection();
    }

    /// <summary>"Show older items" shows while this list holds more than it lists.</summary>
    private void SyncMore() =>
        FeedShowOlder.Visibility = _vm != null && (Pinned ? _vm.PinnedFeedHasMore : _vm.FeedHasMore) ? Visibility.Visible : Visibility.Collapsed;

    private void OnShowOlder(object sender, RoutedEventArgs e) => _vm?.ShowOlderFeedItems(Pinned);

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.FeedSelected)) SyncSelection();
        else if (e.PropertyName is nameof(MainViewModel.FeedHasMore) or nameof(MainViewModel.PinnedFeedHasMore)) SyncMore();
    }

    private void SyncSelection()
    {
        if (_vm == null) return;
        var want = _vm.FeedSelected;
        var mine = want != null && FeedList.Items.Contains(want) ? want : null;
        if (ReferenceEquals(FeedList.SelectedItem, mine)) return;
        _setting = true;
        try
        {
            FeedList.SelectedItem = mine;
            if (mine != null) FeedList.ScrollIntoView(mine);
        }
        finally { _setting = false; }
    }

    /// <summary>
    /// Gives this list the keyboard (Esc or Down in the search box): the row of the open item when it is listed here,
    /// else the list itself. Returns what was given it.
    /// </summary>
    public UIElement TakeKeyboard()
    {
        UIElement to = FeedList;
        if (FeedList.SelectedItem is { } open)
        {
            FeedList.ScrollIntoView(open);
            FeedList.UpdateLayout();
            if (FeedList.ItemContainerGenerator.ContainerFromItem(open) is ListBoxItem row) to = row;
        }
        to.Focus();
        return to;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_setting || _vm == null) return;
        if (FeedList.SelectedItem is FeedRow row && !ReferenceEquals(_vm.FeedSelected, row)) _vm.FeedSelected = row;
    }

    /// <summary>Double-click a row: the article in the browser (not from its tick box).</summary>
    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_vm == null || e.ChangedButton != MouseButton.Left) return;
        if (RowOf(e.OriginalSource as DependencyObject, out var onTick) is not { } row || onTick) return;
        _vm.FeedOpenInBrowser(new[] { row });
        e.Handled = true;
    }

    private static FeedRow? RowOf(DependencyObject? from, out bool onTick)
    {
        onTick = false;
        for (var d = from; d != null; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
        {
            if (d is CheckBox) onTick = true;
            if (d is ListBoxItem { DataContext: FeedRow row }) return row;
        }
        return null;
    }

    private void OnRowTick(object sender, RoutedEventArgs e) => _vm?.RefreshFeedTicks();

    private void OnRowMenuOpened(object sender, RoutedEventArgs e)
    {
        var menu = (ContextMenu)sender;
        menu.Items.Clear();
        if (_vm == null || menu.PlacementTarget is not FrameworkElement { DataContext: FeedRow row }) { menu.IsOpen = false; return; }
        FeedActions.FillItemMenu(menu, _vm, row);
    }
}
