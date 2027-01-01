using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Magpie.App.ViewModels;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Design DF1 (queue 54): one drag of emails out of the list. It carries Magpie's own mark, which the sidebar reads,
/// and — while "Drag an email out of Magpie" is on — the emails as files, which are only made when a program asks
/// for them (a drop on the Desktop, a folder, another app). A small label follows the pointer and says what a drop
/// would do.
/// </summary>
public static class EmailDrag
{
    /// <summary>Magpie's mark on the dragged data.</summary>
    public const string Format = "Magpie.Emails";

    public static bool Running { get; private set; }
    public static IReadOnlyList<ThreadItem> Items { get; private set; } = Array.Empty<ThreadItem>();
    /// <summary>When the last drag of emails ended: files that arrive from the reading pane right after it are that
    /// drag's own emails, never "files for a new email".</summary>
    public static DateTime EndedAt { get; private set; } = DateTime.MinValue;
    /// <summary>What the sidebar wants done once the drag has ended (a drop must not open a question inside the drag).</summary>
    public static Action? AfterDrop { get; set; }

    private static Popup? _label;
    private static TextBlock? _labelText;
    private static Visual? _source;
    private static string _text = "";

    /// <summary>A drag may start: the sidebar takes emails, or emails may leave Magpie as files.</summary>
    public static bool CanStart(DragDropSettings drops, bool dragOut) => drops.OnFolder != FolderDropMode.Nothing || dragOut;

    public static bool Has(IDataObject? data)
    {
        try { return data?.GetDataPresent(Format) == true; }
        catch { return false; }
    }

    /// <summary>The words beside the pointer: the sidebar sets them while the pointer is over it.</summary>
    public static void Say(DropVerdict? verdict)
    {
        var text = DropRules.PointerText(verdict, Items.Count);
        if (text == _text) return;
        _text = text;
        if (_labelText != null) _labelText.Text = text;
    }

    /// <summary>The words now beside the pointer (for the smoke test).</summary>
    public static string Said => _text;

    /// <summary>
    /// Runs the drag; returns when it has ended. <paramref name="files"/> makes the email files and is called at most
    /// once, and only when a program asks for them; null = emails do not leave Magpie.
    /// </summary>
    public static void Start(FrameworkElement source, IReadOnlyList<ThreadItem> items, Func<string[]>? files, Action<bool>? filesMade = null)
    {
        if (Running || items.Count == 0) return;
        var data = new LazyFiles(files);
        Items = items;
        Running = true;
        AfterDrop = null;
        _source = source;
        _text = "";
        GiveFeedbackEventHandler feedback = (_, _) => MoveLabel();
        try
        {
            ShowLabel(source);
            Say(null);
            source.GiveFeedback += feedback;
            DragDrop.DoDragDrop(source, data, files != null ? DragDropEffects.Move | DragDropEffects.Copy : DragDropEffects.Move);
        }
        catch (Exception ex) { Log.Warn("drag emails: " + ex.Message); }
        finally
        {
            source.GiveFeedback -= feedback;
            HideLabel();
            Running = false;
            EndedAt = DateTime.UtcNow;
            Items = Array.Empty<ThreadItem>();
            _source = null;
        }
        if (data.Asked) filesMade?.Invoke(data.Made > 0);
        var after = AfterDrop;
        AfterDrop = null;
        try { after?.Invoke(); }
        catch (Exception ex) { Log.Error("drop emails", ex); }
    }

    /// <summary>The data of a drag that never runs (the smoke test reads it the way another program would).</summary>
    public static IDataObject DataFor(Func<string[]>? files) => new LazyFiles(files);

    // ── the label beside the pointer ──

    private static void ShowLabel(FrameworkElement source)
    {
        try
        {
            _labelText = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.NoWrap };
            _labelText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Inverse.Text");
            var box = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 10, 6), BorderThickness = new Thickness(1), Child = _labelText };
            box.SetResourceReference(Border.BackgroundProperty, "Brush.Inverse.Background");
            box.SetResourceReference(Border.BorderBrushProperty, "Brush.Inverse.Border");
            _label = new Popup
            {
                Child = box, AllowsTransparency = true, IsHitTestVisible = false, Focusable = false, StaysOpen = true,
                Placement = PlacementMode.AbsolutePoint, PlacementTarget = source,
            };
            MoveLabel();
            _label.IsOpen = true;
        }
        catch (Exception ex)
        {
            // The design allows a drag without the label: the outline on the folder still says where a drop goes.
            Log.Warn("drag label: " + ex.Message);
            HideLabel();
        }
    }

    private static void MoveLabel()
    {
        if (_label == null || _source == null || !GetCursorPos(out var p)) return;
        var at = new Point(p.X, p.Y);
        if (PresentationSource.FromVisual(_source)?.CompositionTarget is { } target) at = target.TransformFromDevice.Transform(at);
        // Below and right of the pointer, so the pointer is never on the label (the drop goes to what is under it).
        _label.HorizontalOffset = at.X + 18;
        _label.VerticalOffset = at.Y + 22;
    }

    private static void HideLabel()
    {
        try { if (_label != null) _label.IsOpen = false; }
        catch { /* closing only */ }
        _label = null;
        _labelText = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);

    /// <summary>Magpie's mark, and the emails as files that are made the first time someone asks for them.</summary>
    private sealed class LazyFiles : IDataObject
    {
        private readonly Func<string[]>? _make;
        private string[]? _files;

        public LazyFiles(Func<string[]>? make) => _make = make;

        public bool Asked { get; private set; }
        public int Made => _files?.Length ?? 0;

        private string[] Files()
        {
            if (_files != null) return _files;
            Asked = true;
            try { _files = _make?.Invoke() ?? Array.Empty<string>(); }
            catch (Exception ex) { Log.Warn("drag email out: " + ex.Message); _files = Array.Empty<string>(); }
            return _files;
        }

        private bool IsFiles(string format) => _make != null && string.Equals(format, DataFormats.FileDrop, StringComparison.OrdinalIgnoreCase);

        public object? GetData(string format) => GetData(format, true);
        public object? GetData(Type format) => null;
        public object? GetData(string format, bool autoConvert)
        {
            if (format == Format) return Format;
            // No files to hand over (all missing or too many): null, never an empty list.
            if (IsFiles(format)) return Files() is { Length: > 0 } f ? f : null;
            return null;
        }

        public bool GetDataPresent(string format) => GetDataPresent(format, true);
        public bool GetDataPresent(Type format) => false;
        public bool GetDataPresent(string format, bool autoConvert) => format == Format || (IsFiles(format) && (_files == null || _files.Length > 0));

        public string[] GetFormats() => GetFormats(true);
        public string[] GetFormats(bool autoConvert) => _make != null ? new[] { Format, DataFormats.FileDrop } : new[] { Format };

        public void SetData(object data) { }
        public void SetData(string format, object data) { }
        public void SetData(Type format, object data) { }
        public void SetData(string format, object data, bool autoConvert) { }
    }
}
