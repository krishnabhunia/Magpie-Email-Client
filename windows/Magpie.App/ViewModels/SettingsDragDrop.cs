using CommunityToolkit.Mvvm.ComponentModel;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Design DF1 (queue 54): Settings → General → Dragging and dropping.</summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private FolderDropMode _dropOnFolder = FolderDropMode.MoveCtrlLabel;
    [ObservableProperty] private bool _dropFilesOnWindow = true;

    public List<Choice<FolderDropMode>> DropOnFolderChoices { get; } = DropRules.Choices.Select(c => new Choice<FolderDropMode>(c.Mode, c.Name)).ToList();
    public string DropOnFolderName => DropRules.OnFolderName;
    public string DropOnFolderHelp => DropRules.OnFolderHelp;
    public string DropFilesName => DropRules.FilesName;
    public string DropFilesHelp => DropRules.FilesHelp;

    partial void LoadDragDrop(AppSettings c)
    {
        _dropOnFolder = c.DragDrop.OnFolder;
        _dropFilesOnWindow = c.DragDrop.FilesOnWindow;
    }

    partial void DragDropTo(AppSettings c)
    {
        c.DragDrop ??= new DragDropSettings();
        c.DragDrop.OnFolder = DropOnFolder;
        c.DragDrop.FilesOnWindow = DropFilesOnWindow;
    }
}
