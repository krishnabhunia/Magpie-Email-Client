using System.IO;
using System.Windows;
using System.Windows.Threading;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Notify;
using Microsoft.Win32;
using WinToasts = global::Windows.UI.Notifications;
using WinXml = global::Windows.Data.Xml.Dom;

namespace Magpie.App.Services;

/// <summary>
/// Design NB1 (queue 55), way A: a new email is announced with Windows' own notification, with buttons. Each button
/// is a private link (<see cref="NoticeLink"/>) that starts Magpie.exe; that start hands the link to the running
/// Magpie. Whenever Windows does not take a notification, the balloon of before is shown instead.
/// </summary>
public static class NewMailNotifier
{
    private const string Group = "mail";
    private static MailEngine E => AppServices.Engine;
    private static bool _written;
    private static DispatcherTimer? _sweep;

    /// <summary>Hands a notification (its XML and tag) to Windows. The smoke test replaces it.</summary>
    public static Action<string, string>? Sender;
    /// <summary>Takes a notification away by its tag. The smoke test replaces it.</summary>
    public static Action<string>? Remover;
    public static Func<MainWindow?> Shower = () => (Application.Current as App)?.ShowMain();
    public static Func<MainViewModel?> Main = () => Application.Current?.MainWindow?.DataContext as MainViewModel;
    public static Func<bool> WindowOpen = () => Application.Current?.MainWindow is { IsVisible: true };
    public static Action<MessageRow> Replier = row => ComposeWindow.Open(ComposeMode.Reply, row);
    /// <summary>What the last press came to (for the smoke test).</summary>
    public static NoticeOutcome? Last { get; private set; }

    public static void Start()
    {
        Apply();
        E.Settings.Changed += () => Ui.Post(() => Apply());
        // A notification goes away by itself once its email is read, archived, deleted or moved.
        E.Changed += _ => Ui.Post(() =>
        {
            _sweep ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _sweep.Tick -= OnSweep;
            _sweep.Tick += OnSweep;
            _sweep.Stop();
            _sweep.Start();
        });
    }

    private static void OnSweep(object? sender, EventArgs e)
    {
        _sweep?.Stop();
        Sweep();
    }

    /// <summary>Takes away the notifications that have nothing left to act on.</summary>
    public static int Sweep()
    {
        try
        {
            var stale = NoticeActions.Stale(E.Store);
            foreach (var (code, tag) in stale)
            {
                Remove(tag);
                E.Store.RemoveNotice(code);
            }
            return stale.Count;
        }
        catch (Exception ex) { Log.Warn("new-mail notification: tidying: " + ex.Message); return 0; }
    }

    /// <summary>
    /// Shows the notifications for a round of new mail. False: nothing was shown (buttons are off, an email is not
    /// in its Inbox, or Windows gave an error) and the caller shows the balloon.
    /// </summary>
    public static bool Show(IReadOnlyList<MessageRow> rows)
    {
        var cfg = E.Config;
        if (!NoticeRegistration.Wanted(cfg) || rows.Count == 0) return false;
        try
        {
            // The buttons act on the Inbox only: anything announced from another folder keeps the balloon.
            var inboxes = E.Folders().Where(f => f.Role == FolderRole.Inbox).Select(f => f.Id).ToHashSet();
            if (rows.Any(r => !inboxes.Contains(r.FolderId))) return false;
            if (Sender == null && !Apply()) return false;
            var many = E.Accounts.Count > 1;
            var notices = NoticePlan.For(rows, cfg.NotificationButtons, cfg.NotificationSound,
                id => E.Folders(id).Any(f => f.Role == FolderRole.Trash), id => many ? E.AccountById(id)?.Email ?? "" : "");
            foreach (var n in notices) Send(n, NoticeLink.NewCode());
            return notices.Count > 0;
        }
        catch (Exception ex)
        {
            Log.Error("new-mail notification (the balloon is shown instead)", ex);
            return false;
        }
    }

    /// <summary>Settings → Send a test notification, with the buttons chosen on that page. A press changes nothing.</summary>
    public static bool ShowTest(NotifyButtons buttons, bool sound)
    {
        if (buttons == NotifyButtons.None) return false;
        try
        {
            if (Sender == null && !Apply(force: true)) return false;
            Send(NoticePlan.Test(buttons, sound), NoticeLink.TestCode);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("test notification (the balloon is shown instead)", ex);
            return false;
        }
    }

    private static void Send(Notice notice, string code)
    {
        var tag = NoticeLink.NewCode()[..16];
        if (notice.Rows.Count > 0) E.Store.AddNotice(code, tag, notice.Rows);
        var xml = NoticeXml.Build(notice, code);
        if (Sender != null) { Sender(xml, tag); return; }
        try { SendToWindows(xml, tag, notice); }
        catch
        {
            E.Store.RemoveNotice(code);
            throw;
        }
    }

    private static void SendToWindows(string xml, string tag, Notice notice)
    {
        var doc = new WinXml.XmlDocument();
        doc.LoadXml(xml);
        var toast = new WinToasts.ToastNotification(doc) { Tag = tag, Group = Group, ExpirationTime = DateTimeOffset.Now.AddDays(Magpie.Core.Storage.MailStore.NoticeDays) };
        // Windows may refuse a notification after taking it: the balloon then, so new mail is never announced worse than before.
        toast.Failed += (_, e) =>
        {
            Log.Warn("new-mail notification: Windows did not show it: " + e.ErrorCode?.Message);
            Ui.Post(() => AppServices.Tray?.ShowBalloon(notice.Title, string.Join("\n", notice.Lines), () => Shower()));
        };
        WinToasts.ToastNotificationManager.CreateToastNotifier(NoticeRegistration.AppId).Show(toast);
    }

    private static void Remove(string tag)
    {
        if (Remover != null) { Remover(tag); return; }
        try { WinToasts.ToastNotificationManager.History.Remove(tag, Group, NoticeRegistration.AppId); }
        catch (Exception ex) { Log.Warn("new-mail notification: removing: " + ex.Message); }
    }

    /// <summary>True when Windows' own settings show no notifications from Magpie. False when that cannot be read.</summary>
    public static bool BlockedByWindows()
    {
        try
        {
            if (!_written) return false;
            return WinToasts.ToastNotificationManager.CreateToastNotifier(NoticeRegistration.AppId).Setting != WinToasts.NotificationSetting.Enabled;
        }
        catch { return false; }
    }

    /// <summary>
    /// Writes Magpie's name and link type for Windows, or removes both (and Magpie's notifications) when the buttons
    /// are off. Cheap when nothing changed. True: the entries are there.
    /// </summary>
    public static bool Apply(bool force = false)
    {
        try
        {
            var exe = Environment.ProcessPath ?? "";
            if ((force || NoticeRegistration.Wanted(E.Config)) && exe.Length > 0)
            {
                var keys = NoticeRegistration.Keys(exe, IconFile(exe));
                if (_written && Matches(keys)) return true;
                foreach (var k in keys)
                {
                    using var key = Registry.CurrentUser.CreateSubKey(k.Path, writable: true);
                    foreach (var v in k.Values) key.SetValue(v.Name, v.Value?.ToString() ?? "", RegistryValueKind.String);
                }
                _written = true;
                Log.Info("new-mail notification: Magpie's name and link type written for Windows");
                return true;
            }
            using (var there = Registry.CurrentUser.OpenSubKey(NoticeRegistration.AppKey))
                if (there == null) { _written = false; return false; }
            try { WinToasts.ToastNotificationManager.History.Clear(NoticeRegistration.AppId); } catch { /* nothing to clear */ }
            Registry.CurrentUser.DeleteSubKeyTree(NoticeRegistration.AppKey, throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree(NoticeRegistration.LinkKey, throwOnMissingSubKey: false);
            _written = false;
            Log.Info("new-mail notification: Magpie's name and link type removed from Windows");
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("new-mail notification: Windows registration", ex);
            return false;
        }
    }

    private static bool Matches(IReadOnlyList<Magpie.Core.SendWith.MenuRegistryKey> keys)
    {
        foreach (var k in keys)
        {
            using var key = Registry.CurrentUser.OpenSubKey(k.Path);
            if (key == null) return false;
            foreach (var v in k.Values)
                if (key.GetValue(v.Name) as string != (v.Value?.ToString() ?? "")) return false;
        }
        return true;
    }

    /// <summary>Magpie's icon as a picture file for the notification; "" when it cannot be made (Windows then draws its own).</summary>
    private static string IconFile(string exe)
    {
        try
        {
            var path = Path.Combine(AppPaths.Default().LocalRoot, "notification-icon.png");
            if (File.Exists(path)) return path;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(exe);
            if (icon == null) return "";
            using var picture = icon.ToBitmap();
            picture.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            return path;
        }
        catch { return ""; }
    }

    /// <summary>A press on a notification, handed over by the second Magpie.exe Windows started for it.</summary>
    public static void Handle(string code, NoticeAction action)
    {
        NoticeOutcome outcome;
        try { outcome = NoticeActions.Resolve(E.Store, E.AccountById, code, action); }
        catch (Exception ex) { Log.Error("notification press", ex); return; }
        Last = outcome;
        void Say(string text) { if (text.Length > 0 && WindowOpen()) Main()?.ShowNote(text, 6); }
        try
        {
            switch (outcome.Do)
            {
                case NoticeDo.Nothing: Say(outcome.Say); break;
                case NoticeDo.OpenInbox:
                    Shower();
                    if (Main() is { } vm && vm.Smart.FirstOrDefault(n => n.Kind == NavKind.Inbox) is { } inbox) vm.NavigateCommand.Execute(inbox);
                    break;
                case NoticeDo.Open: Shower()?.OpenThread(outcome.AccountId, outcome.ThreadKey); break;
                case NoticeDo.Reply:
                {
                    Shower()?.OpenThread(outcome.AccountId, outcome.ThreadKey);
                    var inboxes = E.Folders(outcome.AccountId).Where(f => f.Role == FolderRole.Inbox).Select(f => f.Id).ToHashSet();
                    // The email the notification was about, not whatever came into the conversation since.
                    var row = NoticeActions.ReplyTo(E.Store.GetThreadCopies(outcome.AccountId, outcome.ThreadKey), inboxes, outcome.MessageId);
                    if (row != null) Replier(row);
                    break;
                }
                case NoticeDo.Archive: Main()?.RunFromNotification(outcome.AccountId, outcome.ThreadKey, "archive", outcome.Folders!, action, outcome.Subject); break;
                case NoticeDo.Trash: Main()?.RunFromNotification(outcome.AccountId, outcome.ThreadKey, "delete", outcome.Folders!, action, outcome.Subject); break;
                case NoticeDo.MarkRead: E.SetRead(outcome.AccountId, outcome.ThreadKey, true); break;
                case NoticeDo.MarkAllRead:
                    // Only the emails the notification counted: one that came into a conversation since stays unread.
                    foreach (var t in NoticeActions.ReadTargets(outcome.Targets!)) E.SetRead(t.AccountId, t.ThreadKey, true, t.MessageIds);
                    break;
            }
        }
        catch (Exception ex)
        {
            // No message box out of nowhere: Magpie's window may be hidden.
            Log.Error("notification " + action, ex);
            Say(NoticeText.CouldNot(action, outcome.Subject) + ". " + ex.Message);
        }
    }
}
