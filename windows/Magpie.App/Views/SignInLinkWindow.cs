using System.Windows;
using System.Windows.Controls;
using Magpie.App.ViewModels;

namespace Magpie.App.Views;

/// <summary>
/// Design SI2 (CN1): the sign-in waiting page as a small window of its own, for a sign-in started outside Add
/// account — the Google Drive / OneDrive sign-in of an email being written. It appears when the link is ready and
/// closes when the sign-in ends; Cancel stops the sign-in of the window that opened it.
/// </summary>
public sealed class SignInLinkWindow : Window
{
    private readonly SignInWait _wait = new();
    private readonly Action _cancel;
    private bool _finished;

    public SignInWait Wait => _wait;
    public SignInWaitView View { get; } = new();

    public SignInLinkWindow(Window? owner, string provider, Action cancel)
    {
        _cancel = cancel;
        if (owner is { IsLoaded: true }) Owner = owner;
        Title = "Magpie — Sign in";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
        if (Application.Current?.TryFindResource("Window.Dialog") is Style style) Style = style;
        View.DataContext = _wait;
        Content = new Border { Padding = new Thickness(26, 22, 26, 20), Child = View };
        _wait.Begin(provider, null, offerAppPassword: false);
        _wait.Cancelled += () => { _cancel(); Finish(); };
        Closing += (_, _) => { if (!_finished) { _finished = true; _wait.Stop(); _cancel(); } };
    }

    /// <summary>Hand this to the sign-in as its "open the browser" step: the window shows itself with the link.</summary>
    public void Offer(string url)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(() => Offer(url)); return; }
        if (_finished) return;
        if (!IsVisible) Show();
        _wait.Offer(url);
    }

    /// <summary>The sign-in ended, however it ended.</summary>
    public void Finish()
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(Finish); return; }
        if (_finished) return;
        _finished = true;
        _wait.Stop();
        if (IsVisible) Close();
    }
}
