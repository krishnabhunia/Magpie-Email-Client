using System.Diagnostics;
using Avalonia.Threading;
using Magpie.Core;
using Magpie.Core.SendWith;
using Magpie.Mac.Views;

namespace Magpie.Mac.Services;

/// <summary>
/// Designs SM2–SM5 on the Mac: Finder → right-click → Quick Actions → "Send with Magpie — …" (Automator services
/// Magpie writes to ~/Library/Services), the requests they drop in send-requests, the options sheet, and a compose
/// window that gets each archive when it is ready. Nobody has run this on a Mac yet.
/// </summary>
public static class MacSendWith
{
    public const string BundleId = "com.krishnabhunia.magpie";
    private static FileSystemWatcher? _watcher;
    private static DispatcherTimer? _gather;
    private static ArchiveTools? _tools;
    private static bool? _quickActionsOn;

    private static MailEngine E => AppServices.Engine;
    private static string Inbox => SendRequests.Folder(E.Paths);
    public static SendWithSettings Settings => E.Config.SendWithMagpie ?? new SendWithSettings();
    public static string ServicesFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Services");

    /// <summary>7-Zip (7zz) inside Magpie.app when the build carried it, else Homebrew's.</summary>
    public static ArchiveTools Tools => _tools ??= ArchiveTools.Find(Path.Combine(AppContext.BaseDirectory, "7zz"));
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
            Kick();
        }
        catch (Exception ex) { Log.Error("send with magpie: watching requests", ex); }
        ApplyQuickActions();
        E.Settings.Changed += () => Dispatcher.UIThread.Post(ApplyQuickActions);
        E.TempArchivesCleaned += (_, count) => Dispatcher.UIThread.Post(() => AppServices.Main?.ShowNote(SendWithText.Cleaned(count)));
    }

    public static void Kick() => Dispatcher.UIThread.Post(() => { if (_gather == null) return; _gather.Stop(); _gather.Start(); });

    /// <summary>Writes or removes the Quick Actions to match Settings, then asks macOS to read the services again.</summary>
    public static void ApplyQuickActions()
    {
        var want = Settings.MenuEnabled;
        if (_quickActionsOn == want) return;
        try
        {
            Directory.CreateDirectory(ServicesFolder);
            var changed = MacQuickActions.Sync(ServicesFolder, want, Inbox, BundleId);
            _quickActionsOn = want;
            if (changed > 0)
            {
                Log.Info($"send with magpie: Finder Quick Actions {(want ? "written" : "removed")} ({changed})");
                try { Process.Start(new ProcessStartInfo("/System/Library/CoreServices/pbs", "-update") { UseShellExecute = false })?.Dispose(); }
                catch (Exception ex) { Log.Warn("send with magpie: pbs -update: " + ex.Message); }
            }
        }
        catch (Exception ex) { Log.Error("send with magpie: Finder Quick Actions", ex); }
    }

    private static async void ProcessInbox()
    {
        List<SendRequest> groups;
        try { groups = SendRequests.Group(SendRequests.TakeAll(Inbox)); }
        catch (Exception ex) { Log.Error("send with magpie: reading requests", ex); return; }
        foreach (var g in groups)
        {
            try { await HandleAsync(g); }
            catch (Exception ex)
            {
                Log.Error("send with magpie", ex);
                await Dialogs.Error(SendWithText.MenuTitle, ex.Message);
            }
        }
    }

    private static async Task HandleAsync(SendRequest r)
    {
        var paths = r.Paths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (paths.Count == 0) { await Dialogs.Error(SendWithText.MenuTitle, "The selected files can't be found any more."); return; }
        if (E.Accounts.Count == 0) { AddAccountWindow.Open(null); return; }
        var s = Settings;
        var account = E.AccountById(s.SendFrom) is { Enabled: true } chosen ? chosen : E.Accounts.FirstOrDefault(a => a.Enabled) ?? E.Accounts[0];
        var choices = SendPlanner.Defaults(new SendRequest { Mode = r.Mode, Paths = paths }, s, account, DateTime.Today);
        var plan = SendPlanner.Build(paths, choices, r.Mode);
        var tools = Tools;
        var missing = plan.Archives.Count > 0 && !tools.Has(choices.Format);
        if (r.Mode == SendMode.Options || missing || SendPlanner.OverLimit(SendPlanner.Estimate(plan), account))
        {
            var picked = await SendOptionsDialog.Ask(paths, choices, r.Mode, E.Accounts, tools, s);
            if (picked == null) return;
            choices = picked;
            account = E.AccountById(choices.AccountId) ?? account;
            plan = SendPlanner.Build(paths, choices, r.Mode);
        }
        if (plan.SeparateFiles.Count == 0 && plan.Archives.Count == 0)
        {
            await Dialogs.Error(SendWithText.MenuTitle, "There is nothing to send: the files are empty, hidden or gone.");
            return;
        }
        Log.Info($"send with magpie: {SendRequests.Token(r.Mode)}, {paths.Count} item(s), {plan.SeparateFiles.Count} file(s), {plan.Archives.Count} archive(s)");
        MacMenus.ShowMain();
        ComposeWindow.OpenForSendWith(account, plan, tools);
    }
}
