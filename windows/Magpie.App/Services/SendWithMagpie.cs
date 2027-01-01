using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Models;
using Magpie.Core.SendWith;
using Microsoft.Win32;

namespace Magpie.App.Services;

/// <summary>
/// Designs SM1–SM5 on Windows: the File Explorer menu (HKCU, written at start and when Settings change), the requests
/// it drops in send-requests (gathered for a moment, since Explorer starts Magpie once per selected file), the SM3
/// dialog when asked or when the email would be too big, and a compose window that gets the archives as they finish.
/// </summary>
public static class SendWithMagpie
{
    private static FileSystemWatcher? _watcher;
    private static DispatcherTimer? _gather;
    private static ArchiveTools? _tools;
    private static bool _menuWritten;

    private static MailEngine E => AppServices.Engine;
    private static string Inbox => SendRequests.Folder(E.Paths);
    public static SendWithSettings Settings => E.Config.SendWithMagpie ?? new SendWithSettings();

    /// <summary>The 7-Zip that ships inside Magpie.exe (CI adds it), unpacked once to the local data folder.</summary>
    public static ArchiveTools Tools => _tools ??= ArchiveTools.Find(Bundled7Zip());

    /// <summary>After an install of 7-Zip or WinRAR, Settings looks again.</summary>
    public static ArchiveTools RefreshTools() { _tools = null; return Tools; }

    public static void Start()
    {
        try
        {
            Directory.CreateDirectory(Inbox);
            _gather = new DispatcherTimer { Interval = SendRequests.GatherWindow + TimeSpan.FromMilliseconds(300) };
            _gather.Tick += (_, _) => { _gather.Stop(); ProcessInbox(); };
            _watcher = new FileSystemWatcher(Inbox) { Filter = "*.*", NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite, EnableRaisingEvents = true };
            _watcher.Created += (_, _) => Kick();
            _watcher.Renamed += (_, _) => Kick();
            Kick();   // requests written while Magpie was starting
        }
        catch (Exception ex) { Log.Error("send with magpie: watching requests", ex); }
        ApplyMenu();
        E.Settings.Changed += () => Ui.Post(ApplyMenu);
        E.TempArchivesCleaned += (_, count) => Ui.Post(() =>
            (Application.Current.MainWindow?.DataContext as ViewModels.MainViewModel)?.ShowNote(SendWithText.Cleaned(count)));
    }

    /// <summary>A second launch (pipe) may carry a new request: look now.</summary>
    public static void Kick() => Ui.Post(() => { if (_gather == null) return; _gather.Stop(); _gather.Start(); });

    private static void ProcessInbox()
    {
        List<SendRequest> groups;
        try { groups = SendRequests.Group(SendRequests.TakeAll(Inbox)); }
        catch (Exception ex) { Log.Error("send with magpie: reading requests", ex); return; }
        foreach (var g in groups)
        {
            try { Handle(g); }
            catch (Exception ex)
            {
                Log.Error("send with magpie", ex);
                Ui.Error(SendWithText.MenuTitle, ex.Message);
            }
        }
    }

    /// <summary>Design DF1: files and folders dropped on the main window go the same way as a right-click in File Explorer.</summary>
    public static void Start(SendMode mode, IEnumerable<string> paths) => Handle(new SendRequest { Mode = mode, Paths = paths.ToList() });

    private static void Handle(SendRequest r)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var paths = r.Paths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (paths.Count == 0) { Ui.Error(SendWithText.MenuTitle, "The selected files can't be found any more."); return; }
        if (E.Accounts.Count == 0) { AddAccountWindow.ShowAdd(Application.Current.MainWindow); return; }
        var s = Settings;
        var account = E.AccountById(s.SendFrom) is { Enabled: true } chosen ? chosen : E.Accounts.FirstOrDefault(a => a.Enabled) ?? E.Accounts[0];
        var choices = SendPlanner.Defaults(new SendRequest { Mode = r.Mode, Paths = paths }, s, account, DateTime.Today);
        var plan = SendPlanner.Build(paths, choices, r.Mode);
        var tools = Tools;
        var missing = plan.Archives.Count > 0 && !tools.Has(choices.Format);
        var ask = r.Mode == SendMode.Options || missing || SendPlanner.OverLimit(SendPlanner.Estimate(plan), account);
        if (ask)
        {
            var owner = Application.Current.MainWindow is { IsVisible: true } m ? m : null;
            var picked = SendOptionsWindow.Ask(owner, paths, choices, r.Mode, E.Accounts, tools, s, RememberDefaults);
            if (picked == null) return;
            choices = picked;
            account = E.AccountById(choices.AccountId) ?? account;
            plan = SendPlanner.Build(paths, choices, r.Mode);
        }
        if (plan.SeparateFiles.Count == 0 && plan.Archives.Count == 0)
        {
            Ui.Error(SendWithText.MenuTitle, "There is nothing to send: the files are empty, hidden or gone.");
            return;
        }
        Log.Info($"send with magpie: {SendRequests.Token(r.Mode)}, {paths.Count} item(s), {plan.SeparateFiles.Count} file(s), {plan.Archives.Count} archive(s)");
        ComposeWindow.OpenForSendWith(account, plan, tools);
    }

    private static void RememberDefaults(SendChoices c)
    {
        var cfg = E.Config.SendWithMagpie ??= new SendWithSettings();
        cfg.DefaultFormat = c.Format;
        cfg.Level = c.Level;
        cfg.KeepFolderStructure = c.KeepFolderStructure;
        cfg.IncludeHidden = c.IncludeHidden;
        cfg.SkipSystemFiles = c.SkipSystemFiles;
        cfg.SplitWhenOverLimit = c.SplitWhenOverLimit;
        cfg.SendFrom = c.AccountId;
        E.Settings.Save();
    }

    // ───────────────────────── File Explorer menu (SM1) ─────────────────────────

    /// <summary>Writes or removes the Explorer menu to match Settings. Cheap when nothing changed.</summary>
    public static void ApplyMenu()
    {
        try
        {
            var want = Settings.MenuEnabled;
            var exe = Environment.ProcessPath ?? "";
            if (want && exe.Length > 0)
            {
                var keys = ExplorerMenu.Keys(exe, Tools);
                if (_menuWritten && MenuMatches(keys)) return;
                RemoveMenu();
                foreach (var k in keys)
                {
                    using var key = Registry.CurrentUser.CreateSubKey(k.Path, writable: true);
                    foreach (var v in k.Values)
                    {
                        if (v.Value is int i) key.SetValue(v.Name, i, RegistryValueKind.DWord);
                        else key.SetValue(v.Name, v.Value?.ToString() ?? "", RegistryValueKind.String);
                    }
                }
                _menuWritten = true;
                Log.Info("send with magpie: File Explorer menu written");
            }
            else if (!want)
            {
                if (Registry.CurrentUser.OpenSubKey(ExplorerMenu.FilesKey) != null || Registry.CurrentUser.OpenSubKey(ExplorerMenu.FoldersKey) != null)
                {
                    RemoveMenu();
                    Log.Info("send with magpie: File Explorer menu removed");
                }
                _menuWritten = false;
            }
        }
        catch (Exception ex) { Log.Error("send with magpie: File Explorer menu", ex); }
    }

    private static bool MenuMatches(IReadOnlyList<MenuRegistryKey> keys)
    {
        foreach (var k in keys)
        {
            using var key = Registry.CurrentUser.OpenSubKey(k.Path);
            if (key == null) return false;
            foreach (var v in k.Values)
                if (!Equals(key.GetValue(v.Name)?.ToString(), v.Value?.ToString())) return false;
        }
        return true;
    }

    public static void RemoveMenu()
    {
        try { Registry.CurrentUser.DeleteSubKeyTree(ExplorerMenu.FilesKey, throwOnMissingSubKey: false); } catch (Exception ex) { Log.Warn("send with magpie: " + ex.Message); }
        try { Registry.CurrentUser.DeleteSubKeyTree(ExplorerMenu.FoldersKey, throwOnMissingSubKey: false); } catch (Exception ex) { Log.Warn("send with magpie: " + ex.Message); }
    }

    // ───────────────────────── bundled 7-Zip ─────────────────────────

    /// <summary>
    /// The release build carries 7-Zip (7z.exe + 7z.dll, LGPL; 7-zip.org) as embedded resources. They are written to
    /// %LOCALAPPDATA%\Magpie\tools\7-Zip-&lt;Magpie version&gt; the first time and used from there. Null in a build without them.
    /// </summary>
    private static string? Bundled7Zip()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var names = asm.GetManifestResourceNames();
            const string exeName = "Magpie.Tools.7z.exe", dllName = "Magpie.Tools.7z.dll";
            if (!names.Contains(exeName) || !names.Contains(dllName)) return null;
            var folder = Path.Combine(E.Paths.LocalRoot, "tools", "7-Zip-" + UpdateService.Current);
            var exe = Path.Combine(folder, "7z.exe");
            var dll = Path.Combine(folder, "7z.dll");
            if (File.Exists(exe) && File.Exists(dll)) return exe;
            Directory.CreateDirectory(folder);
            foreach (var (res, file) in new[] { (exeName, exe), (dllName, dll) })
            {
                using var src = asm.GetManifestResourceStream(res)!;
                var tmp = file + ".tmp";
                using (var dst = File.Create(tmp)) src.CopyTo(dst);
                File.Move(tmp, file, overwrite: true);
            }
            return exe;
        }
        catch (Exception ex)
        {
            Log.Warn("send with magpie: bundled 7-Zip not available: " + ex.Message);
            return null;
        }
    }
}
