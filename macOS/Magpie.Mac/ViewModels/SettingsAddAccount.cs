using Magpie.Core.Auth;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.ViewModels;

/// <summary>
/// Design OP4 on the Mac: Settings → Accounts → Adding an account. Saved as soon as it changes, as the other Mac
/// settings are. The first choice of each is how Magpie behaves without touching them.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static AddAccountSettings Adding => E.Config.AddAccount ??= new AddAccountSettings();

    public string AddingAccountHeading => "Adding an account";
    public string AddStartText => SignInFirst.SettingStart;
    public string SignInBrowserText => SignInFirst.SettingBrowser;
    public string SignInLinkText => SignInFirst.SettingLink;
    public string AfterSignInText => SignInFirst.SettingAfter;
    public List<string> AddStartNames { get; } = SignInFirst.StartChoices.Select(c => c.Label).ToList();
    public List<string> SignInBrowserNames { get; } = SignInFirst.BrowserChoices.Select(c => c.Label).ToList();
    public List<string> SignInLinkNames { get; } = SignInFirst.LinkChoices.Select(c => c.Label).ToList();
    public List<string> AfterSignInNames { get; } = SignInFirst.AfterChoices.Select(c => c.Label).ToList();
    /// <summary>The browsers in the Applications folders, for "A browser I choose".</summary>
    public List<BrowserInfo> SignInBrowsers { get; } = MacBrowsers.Installed().ToList();
    public List<string> SignInBrowserAppNames => SignInBrowsers.Select(b => b.Name).ToList();
    public bool ShowSignInBrowserPick => Adding.Browser == SignInBrowserMode.Chosen && SignInBrowsers.Count > 0;

    public int AddStartIndex
    {
        get => (int)Adding.Start;
        set { if (value < 0 || value >= AddStartNames.Count || (int)Adding.Start == value) return; Adding.Start = (AddAccountStart)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public int SignInBrowserIndex
    {
        get => (int)Adding.Browser;
        set
        {
            if (value < 0 || value >= SignInBrowserNames.Count || (int)Adding.Browser == value) return;
            var mode = (SignInBrowserMode)value;
            // "A browser I choose" starts on a browser; with none found on this Mac it stays the usual one.
            if (mode == SignInBrowserMode.Chosen && Adding.BrowserPath.Length == 0)
            {
                if (SignInBrowsers.Count == 0) { OnPropertyChanged(); return; }
                Adding.BrowserPath = SignInBrowsers[0].Path;
                Adding.BrowserName = SignInBrowsers[0].Name;
            }
            Adding.Browser = mode;
            E.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowSignInBrowserPick));
            OnPropertyChanged(nameof(SignInBrowserAppIndex));
        }
    }

    public int SignInBrowserAppIndex
    {
        get => SignInBrowsers.FindIndex(b => SignInFirst.SamePath(b.Path, Adding.BrowserPath));
        set
        {
            if (value < 0 || value >= SignInBrowsers.Count || SignInFirst.SamePath(SignInBrowsers[value].Path, Adding.BrowserPath)) return;
            Adding.BrowserPath = SignInBrowsers[value].Path;
            Adding.BrowserName = SignInBrowsers[value].Name;
            E.Settings.Save();
            OnPropertyChanged();
        }
    }

    public int SignInLinkIndex
    {
        get => (int)Adding.Link;
        set { if (value < 0 || value >= SignInLinkNames.Count || (int)Adding.Link == value) return; Adding.Link = (SignInLinkMode)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public int AfterSignInIndex
    {
        get => (int)Adding.AfterSignIn;
        set { if (value < 0 || value >= AfterSignInNames.Count || (int)Adding.AfterSignIn == value) return; Adding.AfterSignIn = (AfterSignInMode)value; E.Settings.Save(); OnPropertyChanged(); }
    }
}
