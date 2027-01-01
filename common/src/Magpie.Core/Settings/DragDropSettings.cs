namespace Magpie.Core.Settings;

/// <summary>Design DF1 (queue 54): what dropping an email on a sidebar folder does.</summary>
public enum FolderDropMode
{
    /// <summary>A drop moves; Ctrl + drop on a Gmail label adds the label only (the default).</summary>
    MoveCtrlLabel,
    /// <summary>Every drop moves; Ctrl does nothing.</summary>
    AlwaysMove,
    /// <summary>A small menu asks at the drop: Move here · Add label only · Cancel.</summary>
    Ask,
    /// <summary>The sidebar takes no emails.</summary>
    Nothing,
}

/// <summary>Design DF1: Settings → General → Dragging and dropping.</summary>
public sealed class DragDropSettings
{
    public FolderDropMode OnFolder { get; set; } = FolderDropMode.MoveCtrlLabel;
    /// <summary>Files (and folders) dropped from File Explorer on the main window start a new email with them attached.</summary>
    public bool FilesOnWindow { get; set; } = true;

    public void Normalise()
    {
        if (!Enum.IsDefined(OnFolder)) OnFolder = FolderDropMode.MoveCtrlLabel;
    }
}
