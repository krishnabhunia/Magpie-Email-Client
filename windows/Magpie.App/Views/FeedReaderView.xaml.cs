using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core;

namespace Magpie.App.Views;

/// <summary>
/// Design RS1: the reader of a feed item. Its web view is made the first time an item is shown, with scripts off; a
/// click on any link (and on "Read the full article") is stopped and handed to the browser.
/// </summary>
public partial class FeedReaderView : UserControl
{
    private FeedReaderViewModel? _reader;
    private bool _starting;
    private bool _ready;
    private bool _failed;
    private string _shown = "";

    /// <summary>The smoke test reads the last page handed to the web view.</summary>
    public string LastPage { get; private set; } = "";
    /// <summary>Where a clicked link goes (the smoke test replaces it).</summary>
    public static Action<string> LinkOpener { get; set; } = Ui.OpenExternal;

    public FeedReaderView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach();
        Loaded += (_, _) => Attach();
        IsVisibleChanged += (_, _) => { if (IsVisible) Present(); };
    }

    private void Attach()
    {
        var reader = (DataContext as MainViewModel)?.FeedReader;
        if (ReferenceEquals(reader, _reader)) return;
        if (_reader != null) _reader.PageReady -= OnPage;
        _reader = reader;
        if (_reader == null) return;
        _reader.PageReady += OnPage;
        Present();
    }

    private void OnPage(string html) => Present();

    /// <summary>Shows the reader's page. The web view starts only once there is something to show on screen.</summary>
    private async void Present()
    {
        if (_reader == null) return;
        var html = _reader.Page;
        LastPage = html;
        if (html.Length == 0 || !IsVisible || _failed) return;
        if (!_ready)
        {
            if (_starting) return;
            _starting = true;
            try
            {
                if (!await WebHost.InitAsync(FeedWeb, scripts: false)) { NoRuntime(); return; }
                var core = FeedWeb.CoreWebView2;
                core.NavigationStarting += (_, e) =>
                {
                    if (WebHost.IsOwnPage(e.Uri)) return;
                    e.Cancel = true;
                    LinkOpener(e.Uri);
                };
                core.NewWindowRequested += (_, e) =>
                {
                    e.Handled = true;
                    LinkOpener(e.Uri);
                };
                core.ContextMenuRequested += (_, e) =>
                {
                    foreach (var item in e.MenuItems.ToList())
                        if (item.Name is "back" or "forward" or "reload" or "saveAs" or "print" or "inspectElement" or "other")
                            e.MenuItems.Remove(item);
                };
                _ready = true;
            }
            catch (Exception ex)
            {
                Log.Error("Feed reader: WebView2 init failed", ex);
                NoRuntime();
                return;
            }
            finally { _starting = false; }
            html = _reader.Page;   // the item may have changed while the web view started
            if (html.Length == 0) return;
        }
        if (html == _shown) return;
        _shown = html;
        try { FeedWeb.CoreWebView2.Navigate(WebHost.Publish(html, "feed")); }
        catch (Exception ex) { Log.Warn("Feed reader: " + ex.Message); }
    }

    private void NoRuntime()
    {
        _failed = true;
        FeedWeb.Visibility = Visibility.Collapsed;
        FeedNoRuntime.Visibility = Visibility.Visible;
    }
}
