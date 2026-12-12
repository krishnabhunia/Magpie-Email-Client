using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Auth;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>
/// Design OP4: the other options of adding an account (designs SI1–SI3) — what Add account starts with, which
/// browser the sign-in page opens in, whether the link is shown at once, and whether the details page is shown.
/// The first choice of each is how Magpie behaves without touching them.
/// </summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private AddAccountStart _addStart;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowSignInBrowserPick))] private SignInBrowserMode _signInBrowser;
    [ObservableProperty] private string _signInBrowserPath = "";
    [ObservableProperty] private SignInLinkMode _signInLink;
    [ObservableProperty] private AfterSignInMode _afterSignIn;
    [ObservableProperty] private List<BrowserInfo> _signInBrowsers = new();

    public string AddingAccountHeading => SignInFirst.SettingsHeading;
    public string AddStartText => SignInFirst.SettingStart;
    public string SignInBrowserText => SignInFirst.SettingBrowser;
    public string SignInLinkText => SignInFirst.SettingLink;
    public string AfterSignInText => SignInFirst.SettingAfter;
    public string ChooseProgramText => SignInFirst.ChooseProgram;
    public List<Choice<AddAccountStart>> AddStartChoices { get; } = SignInFirst.StartChoices.Select(c => new Choice<AddAccountStart>(c.Value, c.Label)).ToList();
    public List<Choice<SignInBrowserMode>> SignInBrowserChoices { get; } = SignInFirst.BrowserChoices.Select(c => new Choice<SignInBrowserMode>(c.Value, c.Label)).ToList();
    public List<Choice<SignInLinkMode>> SignInLinkChoices { get; } = SignInFirst.LinkChoices.Select(c => new Choice<SignInLinkMode>(c.Value, c.Label)).ToList();
    public List<Choice<AfterSignInMode>> AfterSignInChoices { get; } = SignInFirst.AfterChoices.Select(c => new Choice<AfterSignInMode>(c.Value, c.Label)).ToList();
    /// <summary>The list of browsers, only for "A browser I choose".</summary>
    public bool ShowSignInBrowserPick => SignInBrowser == SignInBrowserMode.Chosen;

    partial void OnSignInBrowserChanged(SignInBrowserMode value)
    {
        // "A browser I choose" starts on a browser, so that it never means "none".
        if (value == SignInBrowserMode.Chosen && SignInBrowserPath.Length == 0 && SignInBrowsers.Count > 0) SignInBrowserPath = SignInBrowsers[0].Path;
    }

    /// <summary>A program picked by hand (a portable browser) joins the list and becomes the choice.</summary>
    public void UseSignInProgram(string path)
    {
        path = (path ?? "").Trim();
        if (path.Length == 0) return;
        if (!SignInBrowsers.Any(b => SignInFirst.SamePath(b.Path, path)))
            SignInBrowsers = SignInBrowsers.Append(new BrowserInfo(SignInFirst.NameOf(path), path)).ToList();
        SignInBrowserPath = SignInBrowsers.First(b => SignInFirst.SamePath(b.Path, path)).Path;
    }

    partial void LoadAddAccount(AppSettings c)
    {
        var a = c.AddAccount ?? new AddAccountSettings();
        var browsers = Browsers.Installed().ToList();
        if (a.BrowserPath.Length > 0 && !browsers.Any(b => SignInFirst.SamePath(b.Path, a.BrowserPath)))
            browsers.Add(new BrowserInfo(a.BrowserName.Length > 0 ? a.BrowserName : SignInFirst.NameOf(a.BrowserPath), a.BrowserPath));
        _signInBrowsers = browsers;
        _addStart = a.Start;
        _signInBrowser = a.Browser;
        _signInBrowserPath = browsers.FirstOrDefault(b => SignInFirst.SamePath(b.Path, a.BrowserPath))?.Path ?? "";
        _signInLink = a.Link;
        _afterSignIn = a.AfterSignIn;
    }

    partial void AddAccountTo(AppSettings c)
    {
        var chosen = SignInBrowsers.FirstOrDefault(b => SignInFirst.SamePath(b.Path, SignInBrowserPath));
        var a = new AddAccountSettings
        {
            Start = AddStart,
            Browser = SignInBrowser,
            BrowserPath = chosen?.Path ?? "",
            BrowserName = chosen?.Name ?? "",
            Link = SignInLink,
            AfterSignIn = AfterSignIn,
        };
        a.Normalise();
        c.AddAccount = a;
    }
}
