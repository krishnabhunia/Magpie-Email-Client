using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Magpie.App.ViewModels;
using Magpie.Core.Mail;

namespace Magpie.App.Services;

/// <summary>
/// Design DF1 (queue 54): the sidebar as the place emails are dropped. One set of handlers on the sidebar's scroll
/// area finds the row under the pointer; the row gets an outline while it takes the drop (<see cref="StateProperty"/>,
/// read by the <c>Button.Folder</c> and <c>Toggle.Account</c> styles), a closed part opens after a moment, and the
/// sidebar scrolls near its top and bottom. What a drop does is decided by <see cref="MainViewModel.DropOn"/>.
/// </summary>
public static class FolderDrop
{
    public const string Takes = "Takes";

    /// <summary>"Takes" while a dragged email would be taken by this row, else empty.</summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State", typeof(string), typeof(FolderDrop), new PropertyMetadata(""));

    public static string GetState(DependencyObject o) => (string)o.GetValue(StateProperty);
    public static void SetState(DependencyObject o, string value) => o.SetValue(StateProperty, value);

    private static MainViewModel? _vm;
    private static ScrollViewer? _sidebar;
    private static FrameworkElement? _lit;
    private static object? _hovered;
    private static DispatcherTimer? _open;

    /// <summary>Opens the menu of "Ask what to do"; the smoke test replaces it.</summary>
    public static Action<FrameworkElement, NavItem, IReadOnlyList<ThreadItem>> Asker { get; set; } = AskMenu;

    public static void Attach(ScrollViewer sidebar, MainViewModel vm)
    {
        _vm = vm;
        _sidebar = sidebar;
        sidebar.AllowDrop = true;
        sidebar.DragOver += OnOver;
        sidebar.DragEnter += OnOver;
        sidebar.DragLeave += (_, e) => { if (EmailDrag.Has(e.Data)) Leave(); };
        sidebar.Drop += OnDrop;
    }

    /// <summary>The row under the pointer: a folder line (<see cref="NavItem"/>), an account line
    /// (<see cref="AccountNode"/>) or another button of the sidebar (Calendar, Contacts).</summary>
    public static (FrameworkElement? Row, object? What) RowAt(DependencyObject? from)
    {
        for (var d = from; d != null; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
        {
            if (d is ScrollViewer) break;
            if (d is ButtonBase { DataContext: NavItem or AccountNode } b) return (b, b.DataContext);
            if (d is RadioButton other) return (other, null);
        }
        return (null, null);
    }

    /// <summary>What holding <paramref name="items"/> over this row means; null = nothing is said (empty space).</summary>
    public static DropVerdict? VerdictFor(MainViewModel vm, IReadOnlyList<ThreadItem> items, FrameworkElement? row, object? what, bool ctrl)
    {
        if (row == null || items.Count == 0) return null;
        if (vm.DragDrop.OnFolder == Magpie.Core.Settings.FolderDropMode.Nothing) return DropVerdict.Quiet;
        return what switch
        {
            NavItem nav => vm.DropVerdictFor(items, nav, ctrl),
            // An account line opens while an email is held over it; it is not a folder.
            _ => new DropVerdict(DropAction.None, DropRules.NotHere),
        };
    }

    private static void OnOver(object sender, DragEventArgs e)
    {
        if (_vm == null || !EmailDrag.Has(e.Data)) return;
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        var (row, what) = RowAt(e.OriginalSource as DependencyObject);
        var ctrl = e.KeyStates.HasFlag(DragDropKeyStates.ControlKey);
        var verdict = VerdictFor(_vm, EmailDrag.Items, row, what, ctrl);
        EmailDrag.Say(verdict);
        Light(verdict is { Takes: true } ? row : null);
        if (verdict is { Takes: true })
            e.Effects = verdict.Action == DropAction.Label && e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.Move;
        Hover(what);
        Scroll(e);
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        if (_vm == null || !EmailDrag.Has(e.Data)) return;
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        var (row, what) = RowAt(e.OriginalSource as DependencyObject);
        var ctrl = e.KeyStates.HasFlag(DragDropKeyStates.ControlKey);
        var items = EmailDrag.Items.ToList();
        Leave();
        if (row == null || what is not NavItem nav || items.Count == 0) return;
        var verdict = _vm.DropVerdictFor(items, nav, ctrl);
        if (!verdict.Takes) return;
        e.Effects = verdict.Action == DropAction.Label ? DragDropEffects.Copy : DragDropEffects.Move;
        var vm = _vm;
        // After the drag has ended: Trash may ask first, and "Ask what to do" opens a menu.
        EmailDrag.AfterDrop = () => _ = Run(vm, row, nav, items, ctrl);
    }

    /// <summary>The drop itself (also what the smoke test calls: a real mouse drag cannot be made there).</summary>
    public static async Task<DropAction> Run(MainViewModel vm, FrameworkElement row, NavItem nav, IReadOnlyList<ThreadItem> items, bool ctrl)
    {
        var done = await vm.DropOn(items, nav, ctrl);
        if (done == DropAction.Ask) Asker(row, nav, items);
        return done;
    }

    private static void AskMenu(FrameworkElement row, NavItem nav, IReadOnlyList<ThreadItem> items)
    {
        if (_vm == null) return;
        var menu = BuildAskMenu(_vm, nav, items);
        menu.PlacementTarget = row;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    /// <summary>Move here · Add label only (a Gmail label) · Cancel.</summary>
    public static ContextMenu BuildAskMenu(MainViewModel vm, NavItem nav, IReadOnlyList<ThreadItem> items)
    {
        var menu = new ContextMenu();
        foreach (var line in DropRules.AskMenu(vm.DropTargetOf(nav).GmailLabel))
        {
            if (line == null) { menu.Items.Add(new Separator()); continue; }
            var chosen = line == DropRules.MoveHere ? DropAction.Move : line == DropRules.AddLabelOnly ? DropAction.Label : (DropAction?)null;
            menu.Items.Add(ReaderMenus.Item(line, () => { if (chosen != null) _ = vm.DropOn(items, nav, false, chosen); }));
        }
        return menu;
    }

    // ── outline, opening after a moment, scrolling ──

    private static void Light(FrameworkElement? row)
    {
        if (ReferenceEquals(_lit, row)) return;
        if (_lit != null) SetState(_lit, "");
        _lit = row;
        if (row != null) SetState(row, Takes);
    }

    private static void Hover(object? what)
    {
        if (ReferenceEquals(_hovered, what)) return;
        _hovered = what;
        _open?.Stop();
        var closed = what switch
        {
            AccountNode { IsExpanded: false } => true,
            NavItem { HasChildren: true, IsExpanded: false } => true,
            _ => false,
        };
        if (!closed) return;
        _open ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(DropRules.OpenAfterMs) };
        _open.Tick -= OnOpenTick;
        _open.Tick += OnOpenTick;
        _open.Start();
    }

    private static void OnOpenTick(object? sender, EventArgs e)
    {
        _open?.Stop();
        OpenNow(_hovered);
    }

    /// <summary>Opens a closed account or label group, as resting on it with an email does.</summary>
    public static void OpenNow(object? what)
    {
        switch (what)
        {
            case AccountNode account: account.IsExpanded = true; break;
            case NavItem nav: _vm?.OpenForDrop(nav); break;
        }
    }

    private static void Scroll(DragEventArgs e)
    {
        if (_sidebar == null) return;
        var y = e.GetPosition(_sidebar).Y;
        if (y < DropRules.ScrollEdge) _sidebar.ScrollToVerticalOffset(_sidebar.VerticalOffset - 12);
        else if (y > _sidebar.ActualHeight - DropRules.ScrollEdge) _sidebar.ScrollToVerticalOffset(_sidebar.VerticalOffset + 12);
    }

    private static void Leave()
    {
        Light(null);
        _hovered = null;
        _open?.Stop();
        EmailDrag.Say(null);
    }
}
