using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Designs DR1 and SE1 (OP2): how lists are reordered, and the settings of saving emails.</summary>
public partial class SettingsViewModel
{
    // ── DR1: drag to reorder ──

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReorderArrows))]
    private ReorderStyle _reorderStyle = ReorderStyle.Grip;

    /// <summary>The ↑ ↓ buttons of the ordered lists; hidden only when the whole row is the handle.</summary>
    public bool ShowReorderArrows => Reorder.ShowsArrows(ReorderStyle);

    // The lists of this window follow the choice at once, before Save.
    partial void OnReorderStyleChanged(ReorderStyle value) => DragReorder.Style = value;

    [RelayCommand]
    private void SetReorderStyle(string? style)
    {
        if (Enum.TryParse<ReorderStyle>(style, out var s)) ReorderStyle = s;
    }

    partial void LoadMoreOptions(AppSettings c)
    {
        _reorderStyle = c.Reorder;
        DragReorder.Style = c.Reorder;
        LoadSaveEmails(c);
        LoadAddAccount(c);   // design OP4
        LoadFeeds(c);   // design RS1
        LoadDragDrop(c);   // design DF1
        LoadPrinting(c);   // design PT1
        LoadFilterChips(c);   // design FC1
        LoadTrackers(c);   // design TP1
    }

    partial void SaveMoreOptions(AppSettings c)
    {
        c.Reorder = ReorderStyle;
        SaveEmailsTo(c);
        AddAccountTo(c);   // design OP4
        FeedsTo(c);   // design RS1
        DragDropTo(c);   // design DF1
        PrintingTo(c);   // design PT1
        FilterChipsTo(c);   // design FC1
        TrackersTo(c);   // design TP1
    }

    partial void LoadSaveEmails(AppSettings c);
    partial void SaveEmailsTo(AppSettings c);
    partial void LoadAddAccount(AppSettings c);
    partial void AddAccountTo(AppSettings c);
    partial void LoadFeeds(AppSettings c);
    partial void FeedsTo(AppSettings c);
    partial void DetachFeeds();
    partial void LoadDragDrop(AppSettings c);
    partial void DragDropTo(AppSettings c);
    partial void LoadPrinting(AppSettings c);
    partial void PrintingTo(AppSettings c);
    partial void LoadFilterChips(AppSettings c);
    partial void FilterChipsTo(AppSettings c);
    partial void LoadTrackers(AppSettings c);
    partial void TrackersTo(AppSettings c);
}
