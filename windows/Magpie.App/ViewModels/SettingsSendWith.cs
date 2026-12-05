using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Core.SendWith;

namespace Magpie.App.ViewModels;

/// <summary>Design SM5: Settings → General → Right-click menu ("Send with Magpie" in File Explorer).</summary>
public partial class SettingsViewModel
{
    private SendWithSettings _sendWithLoaded = new();
    [ObservableProperty] private bool _sendMenuEnabled;
    [ObservableProperty] private ArchiveFormat _sendDefaultFormat;
    [ObservableProperty] private ArchiveLevel _sendLevel;
    [ObservableProperty] private string _sendFromId = "";
    [ObservableProperty] private int _sendSplitMb;
    [ObservableProperty] private bool _sendKeepStructure;
    [ObservableProperty] private bool _sendSkipSystem;
    [ObservableProperty] private bool _sendCleanLeftovers;
    [ObservableProperty] private string _sendToolsStatus = "";
    [ObservableProperty] private string _sendTempInfo = "";

    public List<Choice<ArchiveFormat>> SendFormatChoices { get; } =
        Enum.GetValues<ArchiveFormat>().Select(f => new Choice<ArchiveFormat>(f, SendWithText.FormatName(f))).ToList();
    public List<Choice<ArchiveLevel>> SendLevelChoices { get; } =
        Enum.GetValues<ArchiveLevel>().Select(l => new Choice<ArchiveLevel>(l, SendWithText.LevelName(l))).ToList();
    public List<Choice<int>> SendSplitChoices { get; } = new()
    {
        new(0, "Fit the account's limit"), new(5, "5 MB"), new(10, "10 MB"), new(15, "15 MB"), new(20, "20 MB"),
    };
    public List<Choice<string>> SendFromChoices =>
        new[] { new Choice<string>("", "First account") }.Concat(_e.Accounts.Select(a => new Choice<string>(a.Id, a.Email))).ToList();

    private void LoadSendWith(AppSettings c)
    {
        _sendWithLoaded = (c.SendWithMagpie ?? new SendWithSettings()).Clone();
        _sendMenuEnabled = _sendWithLoaded.MenuEnabled;
        _sendDefaultFormat = _sendWithLoaded.DefaultFormat;
        _sendLevel = _sendWithLoaded.Level;
        _sendFromId = _sendWithLoaded.SendFrom;
        _sendSplitMb = SendSplitChoices.Any(x => x.Value == _sendWithLoaded.SplitMb) ? _sendWithLoaded.SplitMb : 0;
        _sendKeepStructure = _sendWithLoaded.KeepFolderStructure;
        _sendSkipSystem = _sendWithLoaded.SkipSystemFiles;
        _sendCleanLeftovers = _sendWithLoaded.CleanLeftovers;
        RefreshSendStatus(recheck: false);
    }

    /// <summary>Settings → Right-click menu, as Apply would save it (fields this page doesn't show are kept).</summary>
    private SendWithSettings SendWithToSave()
    {
        var s = _sendWithLoaded.Clone();
        s.MenuEnabled = SendMenuEnabled;
        s.DefaultFormat = SendDefaultFormat;
        s.Level = SendLevel;
        s.SendFrom = SendFromId ?? "";
        s.SplitMb = SendSplitMb;
        s.KeepFolderStructure = SendKeepStructure;
        s.SkipSystemFiles = SendSkipSystem;
        s.CleanLeftovers = SendCleanLeftovers;
        return s;
    }

    private void RefreshSendStatus(bool recheck)
    {
        var tools = recheck ? SendWithMagpie.RefreshTools() : SendWithMagpie.Tools;
        SendToolsStatus = string.Join("\n", tools.StatusLines().Select(l => $"{l.Name}: {l.Status}"));
        var (files, bytes) = _e.SendTemp.Usage();
        SendTempInfo = $"Temporary folder: {_e.SendTemp.Root} · {files} {(files == 1 ? "file" : "files")}{(files > 0 ? ", " + HtmlRenderer.FormatSize(bytes) : "")}";
    }

    [RelayCommand] private void RecheckSendTools() => RefreshSendStatus(recheck: true);

    [RelayCommand]
    private void OpenSendTemp()
    {
        try
        {
            Directory.CreateDirectory(_e.SendTemp.Root);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + _e.SendTemp.Root + "\"") { UseShellExecute = true });
        }
        catch (Exception ex) { Ui.Error("Open folder", ex.Message); }
    }

    [RelayCommand]
    private void CleanSendTemp()
    {
        var open = Views.ComposeWindow.OpenTemporaryPaths();
        var removed = _e.CleanSendTempNow(folder => _e.SendTemp.Holds(folder, open));
        RefreshSendStatus(recheck: false);
        SendTempInfo += removed == 0 ? " · nothing to clean" : $" · {removed} removed";
    }
}
