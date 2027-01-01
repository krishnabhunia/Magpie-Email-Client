using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.Core;
using Magpie.Core.Chat;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Magpie.App.Views;

/// <summary>
/// "Chat try-out" (design CH1, queue 67): the first step of option A. One window that shows Teams or Google Chat in a
/// web part of its own, to see on a real PC whether the site lets you sign in inside Magpie, whether the sign-in stays,
/// what the page title carries and whether Teams' chat link works. The chat pane itself is not built.
/// Built in code; every word and rule comes from <see cref="ChatTryout"/>. Opened from Ctrl+K.
///
/// The web part keeps its sign-in in a folder of its own (<see cref="ChatTryout.FolderName"/>), apart from the reader.
/// Magpie puts nothing into the page and reads nothing out of it but the site's name and the title; it keeps the web
/// part's own name towards the site (design CH1, 8.2 row 5).
/// </summary>
public sealed class ChatTryoutWindow : Window
{
    private static ChatTryoutWindow? _open;
    private static Task<CoreWebView2Environment>? _environment;

    private readonly CoreWebView2Environment? _given;
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly WebView2 _web = new();
    private readonly ComboBox _sites = new() { ItemsSource = ChatTryout.Sites, SelectedIndex = 0 };
    private readonly Button _openSite = new() { Content = ChatTryout.Open, MinWidth = 80, IsEnabled = false };
    private readonly TextBox _address = new() { VerticalContentAlignment = VerticalAlignment.Center, ToolTip = ChatTryout.AddressHint };
    private readonly Button _startChat = new() { Content = ChatTryout.StartChat, MinWidth = 100, IsEnabled = false, ToolTip = ChatTryout.StartChatTip };
    private readonly CheckBox _paneWidth = new() { Content = ChatTryout.PaneWidthLabel, ToolTip = ChatTryout.PaneWidthTip, Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock _siteLine = Line(ChatTryout.SiteLine(null));
    private readonly TextBlock _titleLine = Line(ChatTryout.TitleLine(null));
    private readonly TextBlock _unreadLine = Line(ChatTryout.UnreadLine(null));
    private readonly TextBlock _said = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), Text = ChatTryout.Waiting };
    private readonly TextBlock _problem = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _copy = new() { Content = ChatTryout.CopyNotes, ToolTip = ChatTryout.CopyNotesTip, Margin = new Thickness(0, 14, 0, 0) };
    private readonly Button _clear = new() { Content = ChatTryout.Clear, ToolTip = ChatTryout.ClearTip, Margin = new Thickness(0, 8, 0, 0), IsEnabled = false };
    private string _webVersion = "";
    private bool _started, _closed;

    /// <summary>What this window noted since it opened.</summary>
    public ChatTryoutNotes Notes { get; } = new();

    /// <summary>True once the web part is ready, false when it could not start. Never faults.</summary>
    public Task<bool> Ready => _ready.Task;

    public WebView2 Web => _web;

    /// <summary>The title of the page, cleaned: "" when the page has none of its own.</summary>
    public string PageTitle { get; private set; } = "";

    /// <summary>The name the web part gave itself before anything was loaded. The try-out never changes it.</summary>
    public string FirstUserAgent { get; private set; } = "";

    /// <summary>The notes as the Copy button copies them.</summary>
    public string NotesText => Notes.Text(InfoWindow.Build.Version.ToString(), _webVersion);

    /// <summary>Opens the try-out, or brings the one that is open to the front. One at a time: they would share one sign-in.</summary>
    public static ChatTryoutWindow Open()
    {
        if (_open is { _closed: false } open)
        {
            if (open.WindowState == WindowState.Minimized) open.WindowState = WindowState.Normal;
            open.Activate();
            return open;
        }
        var window = new ChatTryoutWindow();
        window.Show();
        return window;
    }

    /// <param name="environment">A web-part set-up with its own folder (the UI smoke test). Null = the try-out's own folder.</param>
    public ChatTryoutWindow(CoreWebView2Environment? environment = null)
    {
        _given = environment;
        if (environment == null) _open = this;
        Title = ChatTryout.Title;
        Width = 1240; Height = 820; MinWidth = 860; MinHeight = 520;
        WindowStartupLocation = environment == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.Manual;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());

        var root = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Content = root;

        // ── left: what this is, what to try, the controls, what the window sees ──
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = ChatTryout.Heading, FontSize = 18, FontWeight = FontWeights.SemiBold });
        var intro = new TextBlock { Text = ChatTryout.Intro, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        intro.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        left.Children.Add(intro);

        left.Children.Add(new TextBlock { Text = ChatTryout.StepsHead, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 2) });
        var steps = new StackPanel();
        for (var i = 0; i < ChatTryout.Steps.Count; i++)
            steps.Children.Add(new TextBlock { Text = (i + 1) + ". " + ChatTryout.Steps[i], TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        left.Children.Add(steps);

        left.Children.Add(Label(ChatTryout.SiteLabel, _sites));
        var siteRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        _openSite.SetResourceReference(StyleProperty, "Button.Primary");
        _openSite.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(_openSite, Dock.Right);
        siteRow.Children.Add(_openSite); siteRow.Children.Add(_sites);
        AutomationProperties.SetName(_sites, ChatTryout.SiteLabel);
        left.Children.Add(siteRow);

        left.Children.Add(Label(ChatTryout.AddressLabel, _address));
        var chatRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        _startChat.SetResourceReference(StyleProperty, "Button.Secondary");
        _startChat.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(_startChat, Dock.Right);
        chatRow.Children.Add(_startChat); chatRow.Children.Add(_address);
        AutomationProperties.SetName(_address, ChatTryout.AddressLabel);
        left.Children.Add(chatRow);

        left.Children.Add(_paneWidth);
        _siteLine.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(_siteLine); left.Children.Add(_titleLine); left.Children.Add(_unreadLine);
        _said.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent.Text");
        AutomationProperties.SetLiveSetting(_said, AutomationLiveSetting.Polite);
        left.Children.Add(_said);

        _copy.SetResourceReference(StyleProperty, "Button.Secondary");
        _clear.SetResourceReference(StyleProperty, "Button.Secondary");
        _copy.HorizontalAlignment = HorizontalAlignment.Left; _clear.HorizontalAlignment = HorizontalAlignment.Left;
        left.Children.Add(_copy); left.Children.Add(_clear);
        var close = new Button { Content = ChatTryout.Close, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
        close.SetResourceReference(StyleProperty, "Button.Secondary");
        close.Click += (_, _) => Close();
        left.Children.Add(close);

        var scroll = new ScrollViewer { Content = left, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(scroll, 0);
        root.Children.Add(scroll);

        // ── right: the site's own page ──
        var frame = new Border { BorderThickness = new Thickness(1) };
        frame.SetResourceReference(Border.BorderBrushProperty, "Brush.Divider");
        var host = new Grid();
        _web.DefaultBackgroundColor = ThemeManager.WebBackground;
        AutomationProperties.SetName(_web, "The chat site's own page");
        host.Children.Add(_web); host.Children.Add(_problem);
        frame.Child = host;
        Grid.SetColumn(frame, 2);
        root.Children.Add(frame);

        RegisterName("ChatSites", _sites);
        RegisterName("ChatOpen", _openSite);
        RegisterName("ChatAddress", _address);
        RegisterName("ChatStart", _startChat);
        RegisterName("ChatPaneWidth", _paneWidth);
        RegisterName("ChatSiteLine", _siteLine);
        RegisterName("ChatTitleLine", _titleLine);
        RegisterName("ChatUnreadLine", _unreadLine);
        RegisterName("ChatSaid", _said);
        RegisterName("ChatCopyNotes", _copy);
        RegisterName("ChatClear", _clear);
        RegisterName("ChatProblem", _problem);
        RegisterName("ChatSteps", steps);

        _openSite.Click += (_, _) => OpenSite(_sites.SelectedItem as ChatSite);
        _startChat.Click += (_, _) => StartChat(_address.Text);
        _address.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; StartChat(_address.Text); } };
        _paneWidth.Checked += (_, _) => SetPaneWidth(true);
        _paneWidth.Unchecked += (_, _) => SetPaneWidth(false);
        _copy.Click += (_, _) => CopyNotes();
        _clear.Click += async (_, _) => { if (Ui.Confirm(ChatTryout.Heading, ChatTryout.ClearAsk, this)) await ClearStoredAsync(); };
        Loaded += async (_, _) => await StartAsync();
        Closed += (_, _) =>
        {
            _closed = true;
            if (ReferenceEquals(_open, this)) _open = null;
            _ready.TrySetResult(false);
            try { _web.Dispose(); } catch { }
        };
    }

    private static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };

    private static TextBlock Label(string text, UIElement target)
    {
        var label = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0) };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text.Secondary");
        AutomationProperties.SetLabeledBy(target, label);
        return label;
    }

    private async Task StartAsync()
    {
        if (_closed || _started) return;
        _started = true;
        try
        {
            var environment = _given;
            if (environment == null)
            {
                if (!WebHost.RuntimeAvailable(out _)) { ShowProblem(ChatTryout.NoRuntime); return; }
                _environment ??= CoreWebView2Environment.CreateAsync(null, Path.Combine(WebHost.DataDir, ChatTryout.FolderName));
                environment = await _environment;
            }
            if (_closed) return;
            await _web.EnsureCoreWebView2Async(environment);
            if (_closed) return;
            _webVersion = environment.BrowserVersionString ?? "";
            var core = _web.CoreWebView2;
            FirstUserAgent = core.Settings.UserAgent;
            // The page is a guest: it gets no door into Magpie, and Magpie keeps nothing it types.
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.NavigationStarting += (_, e) =>
            {
                if (_closed) { e.Cancel = true; return; }
                if (!ChatTryout.MayOpen(e.Uri)) { e.Cancel = true; Notes.Refused(e.Uri); return; }
                Notes.Going(e.Uri);
            };
            core.LaunchingExternalUriScheme += (_, e) => { e.Cancel = true; if (!_closed) Notes.OtherApp(); };
            core.SourceChanged += (_, _) => RefreshLines();
            core.DocumentTitleChanged += (_, _) =>
            {
                if (_closed) return;
                PageTitle = ChatTryout.CleanTitle(core.DocumentTitle);
                Notes.Titled(PageTitle);
                RefreshLines();
            };
            core.NavigationCompleted += (_, e) =>
            {
                if (_closed) return;
                Notes.Loaded(core.Source, e.IsSuccess, e.WebErrorStatus.ToString(), e.HttpStatusCode);
                RefreshLines();
            };
            core.NewWindowRequested += (_, e) =>
            {
                // No second window: the pane of the design has one page. The address opens here, and the notes say so.
                e.Handled = true;
                if (_closed) return;
                var opens = ChatTryout.MayOpen(e.Uri) && ChatTryout.Host(e.Uri).Length > 0;
                Notes.NewWindow(e.Uri, opens);
                if (opens) core.Navigate(e.Uri);
            };
            core.PermissionRequested += (_, e) => { e.State = CoreWebView2PermissionState.Deny; if (!_closed) Notes.Permission(e.PermissionKind.ToString()); };
            core.DownloadStarting += (_, e) => { e.Cancel = true; e.Handled = true; if (!_closed) Notes.Download(); };
            core.ProcessFailed += (_, e) => { if (!_closed) Notes.Failed(e.ProcessFailedKind.ToString()); };
            _openSite.IsEnabled = _startChat.IsEnabled = _clear.IsEnabled = true;
            _ready.TrySetResult(true);
        }
        catch (Exception ex)
        {
            Log.Warn("Chat try-out: " + ex.GetType().Name + " " + ex.Message);
            if (_given == null) _environment = null;   // the next opening tries again
            ShowProblem(ChatTryout.NotStarted);
        }
        finally { _ready.TrySetResult(false); }
    }

    private void ShowProblem(string text)
    {
        _problem.Text = text;
        _problem.Visibility = Visibility.Visible;
        _web.Visibility = Visibility.Collapsed;
        _said.Text = text;
    }

    private void RefreshLines()
    {
        if (_closed) return;
        _siteLine.Text = ChatTryout.SiteLine(_web.CoreWebView2?.Source);   // never after Closed: see the guard above
        _titleLine.Text = ChatTryout.TitleLine(PageTitle);
        _unreadLine.Text = ChatTryout.UnreadLine(PageTitle);
    }

    /// <summary>Opens one of the chat sites in the web part.</summary>
    public bool OpenSite(ChatSite? site)
    {
        if (_closed || site == null || _web.CoreWebView2 == null) return false;
        Notes.Opened(site);
        _said.Text = "";
        return Go(site.Url);
    }

    /// <summary>Opens Teams on a chat with one address. False, with a line of help, when the text is not one address.</summary>
    public bool StartChat(string? address)
    {
        if (_closed || _web.CoreWebView2 == null) return false;
        if (ChatTryout.TeamsChatLink(address) is not { } link) { _said.Text = ChatTryout.BadAddress; return false; }
        Notes.ChatLink();
        _said.Text = "";
        return Go(link);
    }

    /// <summary>Loads an address in the web part. Only https is let through (<see cref="ChatTryout.MayOpen"/>).</summary>
    public bool Go(string url)
    {
        if (_closed || _web.CoreWebView2 is not { } core) return false;
        if (!ChatTryout.MayOpen(url)) { Notes.Refused(url); return false; }
        core.Navigate(url);
        return true;
    }

    /// <summary>Shows the page as narrow as the pane of the design, or over the whole of its side of the window.</summary>
    public void SetPaneWidth(bool narrow)
    {
        _web.Width = narrow ? ChatTryout.PaneWidth : double.NaN;
        _web.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        if (_paneWidth.IsChecked != narrow) _paneWidth.IsChecked = narrow;
        Notes.PaneWidth(narrow);
    }

    private void CopyNotes()
    {
        try { Clipboard.SetText(NotesText); _said.Text = ChatTryout.Copied; }
        catch { _said.Text = ChatTryout.NotCopied; }
    }

    /// <summary>Signs out of chat in this window: removes everything its web part stored on this PC.</summary>
    public async Task<bool> ClearStoredAsync()
    {
        if (_closed || _web.CoreWebView2 is not { } core) return false;
        try
        {
            await core.Profile.ClearBrowsingDataAsync();
            if (_closed) return true;
            core.Navigate("about:blank");
            PageTitle = "";
            Notes.Cleared();
            RefreshLines();
            _said.Text = ChatTryout.Cleared;
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn("Chat try-out, clearing: " + ex.GetType().Name);
            if (!_closed) _said.Text = ChatTryout.NotCleared;
            return false;
        }
    }
}
