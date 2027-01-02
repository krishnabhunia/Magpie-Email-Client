using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.Core;
using Magpie.Core.Mail;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Magpie.App.Views;

/// <summary>
/// Magpie's Print window (design PT1): the page that goes on paper, one bar above it, and the print window of the
/// web view (with a preview) or of Windows on top. Built in code. Scripts are off on the page, a link on it goes
/// nowhere, and the page's file is deleted when the window closes. One at a time: a new Print… replaces it.
/// </summary>
public sealed class PrintWindow : Window
{
    private static PrintWindow? _current;

    /// <summary>The Print window that is open, if any.</summary>
    public static PrintWindow? Current => _current;

    private readonly WebView2 _web = new();
    private readonly TextBlock _note = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
    private readonly Button _again = new() { Content = EmailPrint.PrintWords, MinWidth = 96, IsEnabled = false, ToolTip = "Open the print window again (Ctrl+P)" };
    private readonly string _html;
    private readonly PrintWindowKind _kind;
    private readonly PageGuard? _guard;
    private readonly List<string> _notes;
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? _pageFile;
    private bool _closed;

    /// <summary>Completes when the page is laid out (true) or could not be shown (false).</summary>
    public Task<bool> Ready => _ready.Task;

    /// <summary>The page's file while the window is open (the smoke test checks that closing deletes it).</summary>
    public string? PageFile => _pageFile;

    /// <param name="guard">Design TP1 (row 17): what the page may ask the internet for while it is shown — the second
    /// lock, as on the hidden web view a PDF is made in. Left out: the page loads as it did before this lock.</param>
    public static PrintWindow Open(Window? owner, string html, string title, string bar, IReadOnlyList<string> notes, PrintWindowKind kind, PageGuard? guard = null)
    {
        _current?.Close();
        var window = new PrintWindow(owner, html, title, bar, notes, kind, guard);
        _current = window;
        window.Show();
        return window;
    }

    private PrintWindow(Window? owner, string html, string title, string bar, IReadOnlyList<string> notes, PrintWindowKind kind, PageGuard? guard)
    {
        _html = html;
        _kind = kind;
        _guard = guard;
        _notes = notes.ToList();
        if (owner is { IsLoaded: true }) Owner = owner;
        Title = title;
        Width = 900; Height = 720; MinWidth = 520; MinHeight = 360;
        WindowStartupLocation = Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());

        var close = new Button { Content = EmailPrint.CloseWords, MinWidth = 84, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        _again.SetResourceReference(StyleProperty, "Button.Primary");
        close.SetResourceReference(StyleProperty, "Button.Secondary");
        _again.Click += (_, _) => OpenPrintUi();
        close.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        buttons.Children.Add(_again);
        buttons.Children.Add(close);
        DockPanel.SetDock(buttons, Dock.Right);

        var barText = new TextBlock { Text = bar, TextWrapping = TextWrapping.Wrap, FontSize = 13.5 };
        _note.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        words.Children.Add(barText);
        words.Children.Add(_note);
        var top = new DockPanel { Margin = new Thickness(18, 12, 18, 12) };
        top.Children.Add(buttons);
        top.Children.Add(words);
        DockPanel.SetDock(top, Dock.Top);

        var root = new DockPanel();
        root.Children.Add(top);
        root.Children.Add(_web);
        Content = root;

        RegisterName("PrintBar", barText);
        RegisterName("PrintNote", _note);
        RegisterName("PrintAgainButton", _again);
        RegisterName("PrintCloseButton", close);
        RegisterName("PrintWeb", _web);
        ShowNotes();

        PreviewKeyDown += OnKey;
        Loaded += async (_, _) => await StartAsync();
        Closed += (_, _) => CleanUp();
    }

    private void ShowNotes()
    {
        _note.Text = string.Join(" ", _notes);
        _note.Visibility = _notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Say(string text)
    {
        if (!_notes.Contains(text)) _notes.Add(text);
        ShowNotes();
    }

    private async Task StartAsync()
    {
        try
        {
            if (!await WebHost.InitAsync(_web, scripts: false)) { Say(EmailPrint.NeedsRuntime); _ready.TrySetResult(false); return; }
            if (_closed) return;   // replaced by a newer Print… while the web view was starting
            var core = _web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            // The page is paper: a link on it goes nowhere and nothing opens from it.
            core.NavigationStarting += (_, a) => { if (!WebHost.IsOwnPage(a.Uri)) a.Cancel = true; };
            core.NewWindowRequested += (_, a) => a.Handled = true;
            core.NavigationCompleted += OnLaidOut;
            if (_guard != null) ReaderGuard.Attach(core, "print page").Page("print", _guard);   // design TP1 (row 17)
            var url = WebHost.Publish(_html, "print");
            _pageFile = Path.Combine(WebHost.RenderDir, url[(url.LastIndexOf('/') + 1)..]);
            core.Navigate(url);
        }
        catch (Exception ex)
        {
            Log.Warn("print window: " + ex.Message);
            Say(EmailPrint.NoPrintWindow);
            _ready.TrySetResult(false);
        }
    }

    private void OnLaidOut(object? sender, CoreWebView2NavigationCompletedEventArgs a)
    {
        if (_closed) return;
        _web.CoreWebView2.NavigationCompleted -= OnLaidOut;
        if (!a.IsSuccess) { Say(EmailPrint.NoPrintWindow); _ready.TrySetResult(false); return; }
        _again.IsEnabled = true;
        OpenPrintUi();
        _ready.TrySetResult(true);
    }

    private void OpenPrintUi()
    {
        if (_closed || !_again.IsEnabled) return;
        try { EmailPrintActions.ShowUi(this); }
        catch (Exception ex)
        {
            // A web view part too old to have a print window (before 109), or one that refused.
            Log.Warn("print window (open): " + ex.Message);
            Say(EmailPrint.NoPrintWindow);
        }
    }

    /// <summary>The print window itself: the web view's, with a preview of the pages, or Windows' own.</summary>
    public void ShowPrintDialog() =>
        _web.CoreWebView2.ShowPrintUI(_kind == PrintWindowKind.System ? CoreWebView2PrintDialogKind.System : CoreWebView2PrintDialogKind.Browser);

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None) { e.Handled = true; Close(); }
        else if (e.Key == Key.P && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; OpenPrintUi(); }
    }

    private void CleanUp()
    {
        _closed = true;
        if (ReferenceEquals(_current, this)) _current = null;
        _ready.TrySetResult(false);
        try { _web.Dispose(); } catch (Exception ex) { Log.Warn("print window (close): " + ex.Message); }
        try { if (_pageFile != null && File.Exists(_pageFile)) File.Delete(_pageFile); }
        catch (Exception ex) { Log.Warn("print page: " + ex.Message); }
    }
}

/// <summary>Design PT1, "Ask each time": this email (the newest of each) or the whole conversation(s).</summary>
public static class PrintAskDialog
{
    public static PrintScope? Ask(Window owner, string newest, string whole)
    {
        var one = new RadioButton { Content = newest, GroupName = "PrintWhat", Margin = new Thickness(0, 0, 0, 8) };
        var all = new RadioButton { Content = whole, GroupName = "PrintWhat", IsChecked = true };
        var print = new Button { Content = EmailPrint.PrintWords, MinWidth = 96, IsDefault = true };
        var cancel = new Button { Content = EmailPrint.CancelWords, MinWidth = 84, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        print.SetResourceReference(FrameworkElement.StyleProperty, "Button.Primary");
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "Button.Secondary");
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        buttons.Children.Add(print);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };
        panel.Children.Add(one);
        panel.Children.Add(all);
        panel.Children.Add(buttons);
        var dialog = new Window
        {
            Title = EmailPrint.Heading, Content = panel, SizeToContent = SizeToContent.WidthAndHeight, MinWidth = 360, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        if (owner is { IsLoaded: true }) dialog.Owner = owner;
        dialog.SetResourceReference(Control.BackgroundProperty, "Brush.Window.Background");
        dialog.SetResourceReference(Control.ForegroundProperty, "Brush.Text.Primary");
        print.Click += (_, _) => dialog.DialogResult = true;
        return dialog.ShowDialog() == true ? (one.IsChecked == true ? PrintScope.NewestEmail : PrintScope.Conversation) : null;
    }
}
