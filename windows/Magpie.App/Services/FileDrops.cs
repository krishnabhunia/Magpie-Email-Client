using System.IO;
using System.Windows;
using System.Windows.Threading;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.SendWith;

namespace Magpie.App.Services;

/// <summary>
/// Design DF1, options D + E (queue 54): files or folders dragged from File Explorer onto the main window start a
/// new message with them attached. A strip under the title bar says so while they are held over the window. A drag
/// of Magpie's own emails is never "files for a new email", and a drop never becomes a reply.
/// </summary>
public static class FileDrops
{
    /// <summary>Starts the new message; the smoke test replaces it.</summary>
    public static Action<IReadOnlyList<string>, IReadOnlyList<string>> Opener { get; set; } = Open;

    public static bool On => AppServices.Engine.Config.DragDrop.FilesOnWindow;

    private static FrameworkElement? _strip;
    private static DispatcherTimer? _hide;

    public static void Attach(Window window, FrameworkElement strip, Action<string> note)
    {
        _strip = strip;
        window.AllowDrop = true;
        // Also when a part of the window answered first: a text box (the search box) says "no" to files and marks
        // the drag as dealt with, so a plain handler here would never hear of it.
        window.AddHandler(UIElement.DragEnterEvent, new DragEventHandler((_, e) => Over(e)), true);
        window.AddHandler(UIElement.DragOverEvent, new DragEventHandler((_, e) => Over(e)), true);
        window.DragLeave += (_, _) => HideSoon();
        window.AddHandler(UIElement.DropEvent, new DragEventHandler((_, e) =>
        {
            Show(false);
            if (!Takes(e.Data)) return;
            e.Handled = true;
            e.Effects = DragDropEffects.Copy;
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[] ?? Array.Empty<string>();
            // After the drop has been answered: File Explorer waits for that answer, and a window may open here.
            window.Dispatcher.BeginInvoke(() => Start(paths, note));
        }), true);
    }

    /// <summary>Files from outside, and not Magpie's own emails on their way out.</summary>
    public static bool Takes(IDataObject? data)
    {
        try { return On && data != null && !EmailDrag.Has(data) && data.GetDataPresent(DataFormats.FileDrop); }
        catch { return false; }
    }

    private static void Over(DragEventArgs e)
    {
        if (!Takes(e.Data))
        {
            if (e.Handled) return;   // the sidebar answered for Magpie's own emails
            // Nothing else in the window takes a drop: files while the switch is off, and Magpie's own emails
            // anywhere but on the sidebar (which answers before this does) get the "no" pointer.
            if (EmailDrag.Has(e.Data)) EmailDrag.Say(null);
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
        _hide?.Stop();
        Show(true);
    }

    private static void HideSoon()
    {
        // Moving from one part of the window to the next leaves and enters: hide only when nothing follows.
        _hide ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _hide.Tick -= OnHide;
        _hide.Tick += OnHide;
        _hide.Stop();
        _hide.Start();
    }

    private static void OnHide(object? sender, EventArgs e)
    {
        _hide?.Stop();
        Show(false);
    }

    private static void Show(bool on)
    {
        if (_strip != null) _strip.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// The dropped paths become a new message. Files only: attached as they are. With a folder: the Send with Magpie
    /// way, every file its own attachment, and its options window asks when that is too big.
    /// </summary>
    public static void Start(IEnumerable<string> dropped, Action<string>? note)
    {
        if (!On || AppServices.Updates?.IsProfileFrozen == true) return;
        var all = dropped.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var files = all.Where(File.Exists).ToList();
        var folders = all.Where(Directory.Exists).ToList();
        var missing = all.Count - files.Count - folders.Count;
        if (missing > 0) note?.Invoke(DropRules.FilesNotFound(missing));
        if (files.Count + folders.Count == 0) return;
        if (AppServices.Engine.Accounts.Count == 0) { AddAccountWindow.ShowAdd(Application.Current.MainWindow); return; }
        try { Opener(files, folders); }
        catch (Exception ex)
        {
            Log.Error("files dropped on the window", ex);
            Ui.Error(DropRules.FilesTitle, ex.Message);
        }
    }

    private static void Open(IReadOnlyList<string> files, IReadOnlyList<string> folders)
    {
        if (folders.Count > 0) SendWithMagpie.Start(SendMode.Separate, files.Concat(folders));
        else ComposeWindow.OpenWithFiles(files);
    }
}
