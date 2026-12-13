using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Auth;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>
/// Design SI2: the page Magpie shows while a sign-in is finished in a browser — the link (Copy link), Open again,
/// Open in ▾, the time left and "Get a new link". Used by Add account, Sign in again and the Drive / OneDrive sign-in.
/// Every word and the choice of browser are Core's (<see cref="SignInFirst"/>); the sign-in itself is the caller's.
/// </summary>
public partial class SignInWait : ObservableObject
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTimeOffset _until;
    private BrowserInfo? _last;
    private string _provider = "Google";

    [ObservableProperty] private string _heading = "";
    [ObservableProperty] private string _link = "";
    [ObservableProperty] private string _openedLine = "";
    [ObservableProperty] private string _timeLeft = "";
    [ObservableProperty] private string _said = "";
    [ObservableProperty] private bool _offerAppPassword;
    [ObservableProperty] private bool _canOpenAgain;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(LinkShown), nameof(RevealShown))] private bool _hasLink;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(LinkShown), nameof(RevealShown))] private bool _reveal;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(LinkShown), nameof(RevealShown), nameof(Waiting))] private bool _expired;

    public ObservableCollection<string> Hints { get; } = new();
    public bool Waiting => !Expired;
    /// <summary>The link box with Copy link.</summary>
    public bool LinkShown => HasLink && Reveal && !Expired;
    /// <summary>"Page did not open? Show the link" (the option "only when I ask").</summary>
    public bool RevealShown => HasLink && !Reveal && !Expired;

    public string WaitingText => SignInFirst.Waiting;
    public string LinkLabel => SignInFirst.LinkLabel;
    public string LinkRule => SignInFirst.LinkRule;
    public string CopyLinkText => SignInFirst.CopyLink;
    public string OpenAgainText => SignInFirst.OpenAgain;
    public string OpenInText => SignInFirst.OpenIn;
    public string ShowLinkText => SignInFirst.ShowLink;
    public string ExpiredText => SignInFirst.Expired;
    public string NewLinkText => SignInFirst.NewLink;
    public string AppPasswordText => SignInFirst.UseAppPassword;

    public IReadOnlyList<BrowserInfo> Browsers => Services.Browsers.Installed();
    private static AddAccountSettings Options => AppServices.Engine.Config.AddAccount ??= new();

    public event Action? Cancelled;
    public event Action? NewLinkWanted;
    public event Action? AppPasswordWanted;
    /// <summary>"Ask me each time": the page opens its list of browsers.</summary>
    public event Action? AskBrowser;
    /// <summary>"Choose a program…": the view's file dialog; null = nothing chosen.</summary>
    public Func<string?>? PickProgram { get; set; }

    public SignInWait() => _clock.Tick += (_, _) => Tick();

    /// <summary>A new sign-in starts: the clock runs, the link is still to come.</summary>
    public void Begin(string provider, AccountKind? kind, bool offerAppPassword)
    {
        _provider = provider;
        _last = null;
        Heading = SignInFirst.WaitHeading(provider);
        Link = ""; HasLink = false; Expired = false; Said = ""; OpenedLine = ""; CanOpenAgain = false;
        Reveal = SignInFirst.ShowsLinkAtOnce(Options);
        Hints.Clear();
        if (kind is { } k) foreach (var hint in SignInFirst.Hints(k)) Hints.Add(hint);
        OfferAppPassword = offerAppPassword;
        _until = DateTimeOffset.Now + SignInFirst.Lifetime;
        Tick();
        _clock.Start();
    }

    /// <summary>The sign-in link is ready (called by the sign-in, from any thread): show it and open it as the setting says.</summary>
    public void Offer(string url)
    {
        var ui = Application.Current?.Dispatcher;
        if (ui != null && !ui.CheckAccess()) { ui.BeginInvoke(() => Offer(url)); return; }
        Link = url;
        HasLink = true;
        var plan = SignInFirst.Plan(Options, Browsers, _provider);
        OpenedLine = plan.Line;
        if (plan.OpenUsual) OpenWith(null);
        else if (plan.Browser != null) OpenWith(plan.Browser);
        else if (plan.Ask) AskBrowser?.Invoke();
    }

    private void OpenWith(BrowserInfo? browser)
    {
        if (!HasLink || Expired) return;
        if (Services.Browsers.Open(Link, browser))
        {
            _last = browser;
            CanOpenAgain = true;
            Said = "";
            OpenedLine = browser == null
                ? SignInFirst.OpenedLine(_provider, Browsers.FirstOrDefault(b => b.Usual)?.Name, usual: true)
                : SignInFirst.OpenedLine(_provider, browser.Name, browser.Usual);
        }
        else Said = SignInFirst.CouldNotOpen(browser?.Name);
    }

    /// <summary>The sign-in ended (it worked, failed or was cancelled).</summary>
    public void Stop() => _clock.Stop();

    /// <summary>The link's time is up: only "Get a new link" and Cancel are left.</summary>
    public void RunOut()
    {
        _clock.Stop();
        TimeLeft = "";
        Expired = true;
    }

    private void Tick() => TimeLeft = SignInFirst.TimeLeft(_until - DateTimeOffset.Now);

    [RelayCommand]
    private void CopyLink()
    {
        if (!HasLink) return;
        try { Clipboard.SetText(Link); Said = SignInFirst.Copied; }
        catch (Exception ex) { Said = "The link could not be copied: " + ex.Message; }
    }

    [RelayCommand] private void OpenAgain() => OpenWith(_last);
    [RelayCommand] private void OpenIn(BrowserInfo? browser) { if (browser != null) OpenWith(browser); }

    [RelayCommand]
    private void ChooseProgram()
    {
        if (PickProgram?.Invoke() is { Length: > 0 } path) OpenWith(new BrowserInfo(SignInFirst.NameOf(path), path));
    }

    [RelayCommand] private void RevealLink() => Reveal = true;
    [RelayCommand] private void Cancel() => Cancelled?.Invoke();
    [RelayCommand] private void NewLink() => NewLinkWanted?.Invoke();
    [RelayCommand] private void AppPassword() => AppPasswordWanted?.Invoke();
}
