using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Mail;
using Magpie.Core.SendWith;
using Magpie.Mac.Services;
using Magpie.Mac.Views;

namespace Magpie.Mac.ViewModels;

/// <summary>Design SM5 on the Mac: Settings → Right-click (Finder Quick Actions). Saved as soon as it changes.</summary>
public sealed partial class SettingsViewModel
{
    public List<string> SendFormatNames { get; } = Enum.GetValues<ArchiveFormat>().Select(SendWithText.FormatName).ToList();
    public List<string> SendLevelNames { get; } = Enum.GetValues<ArchiveLevel>().Select(SendWithText.LevelName).ToList();
    [ObservableProperty] private string _sendToolsStatus = "";
    [ObservableProperty] private string _sendTempInfo = "";

    private static SendWithSettings Send => E.Config.SendWithMagpie ??= new SendWithSettings();

    public bool SendMenuEnabled
    {
        get => Send.MenuEnabled;
        set { if (Send.MenuEnabled == value) return; Send.MenuEnabled = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public int SendFormatIndex
    {
        get => (int)Send.DefaultFormat;
        set { if (value < 0 || (int)Send.DefaultFormat == value) return; Send.DefaultFormat = (ArchiveFormat)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public int SendLevelIndex
    {
        get => (int)Send.Level;
        set { if (value < 0 || (int)Send.Level == value) return; Send.Level = (ArchiveLevel)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public bool SendKeepStructure
    {
        get => Send.KeepFolderStructure;
        set { if (Send.KeepFolderStructure == value) return; Send.KeepFolderStructure = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public bool SendCleanLeftovers
    {
        get => Send.CleanLeftovers;
        set { if (Send.CleanLeftovers == value) return; Send.CleanLeftovers = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    [RelayCommand]
    private void RefreshSendStatus()
    {
        var tools = MacSendWith.RefreshTools();
        SendToolsStatus = string.Join("\n", tools.StatusLines().Select(l => $"{l.Name}: {l.Status}"));
        var (files, bytes) = E.SendTemp.Usage();
        SendTempInfo = $"{files} temporary {(files == 1 ? "archive" : "archives")}{(files > 0 ? ", " + HtmlRenderer.FormatSize(bytes) : "")} in {E.SendTemp.Root}";
    }

    [RelayCommand]
    private void CleanSendTemp()
    {
        var open = ComposeWindow.OpenTemporaryPaths();
        var removed = E.CleanSendTempNow(folder => E.SendTemp.Holds(folder, open));
        RefreshSendStatus();
        SendTempInfo += removed == 0 ? " · nothing to clean" : $" · {removed} removed";
    }
}
