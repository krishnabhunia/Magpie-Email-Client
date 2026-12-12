using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Auth;

/// <summary>A browser found on this computer (design SI2: Open in ▾).</summary>
public sealed record BrowserInfo(string Name, string Path, bool Usual = false);

/// <summary>What happens when a sign-in link is ready: open the usual browser, open one program, or wait for a choice.</summary>
public sealed record SignInOpen(bool OpenUsual, BrowserInfo? Browser, bool Ask, string Line);

public enum StartChoice { Google, Microsoft, Yahoo, ICloud, Other }

/// <summary>One line of the first page (design SI1).</summary>
public sealed record StartButton(StartChoice Choice, string Letter, string Title, string Detail)
{
    /// <summary>Google and Microsoft open their own sign-in page; the rest go to the password form.</summary>
    public bool SignsIn => Choice is StartChoice.Google or StartChoice.Microsoft;
}

/// <summary>The browser said no (the person pressed Cancel there, or the provider refused).</summary>
public sealed class SignInRefusedException : InvalidOperationException
{
    public string Code { get; }
    public SignInRefusedException(string code, string message) : base(message) => Code = code;
}

/// <summary>
/// Designs SI1–SI4: adding an account by signing in first. Every word of the three pages (the sign-in buttons, the
/// waiting page with the link, the details page), which browser a link is opened in, and what is said when a
/// sign-in does not work. The windows of both apps only show what this class decides.
/// </summary>
public static class SignInFirst
{
    /// <summary>How long one sign-in link works (5 minutes before 27.0.0).</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    // ── SI1: the first page ──

    public const string StartHeading = "Add an account";
    public const string StartLine = "Pick where your email is. You sign in on their own page; Magpie never sees that password.";
    public const string AppPasswordLink = "Gmail with an app password instead";
    public const string NeedsSetUp = "Needs set-up";
    public const string EmailFirstLine = "Type your address. Gmail and Outlook go to their sign-in page, anything else to the password form.";
    public const string Continue = "Continue";
    public const string BackToStart = "Back";

    public static readonly StartButton[] Buttons =
    {
        new(StartChoice.Google, "G", "Sign in with Google", "Gmail, Google Workspace"),
        new(StartChoice.Microsoft, "M", "Sign in with Microsoft", "Outlook.com, Hotmail, Live, Microsoft 365"),
        new(StartChoice.Yahoo, "Y", "Yahoo Mail", "with an app password"),
        new(StartChoice.ICloud, "i", "iCloud Mail", "with an app-specific password"),
        new(StartChoice.Other, "@", "Other email", "Zoho, Rediffmail, Fastmail, work mail… (address and password)"),
    };

    public static StartButton Button(StartChoice choice) => Buttons.First(b => b.Choice == choice);

    public static AccountKind KindOf(StartChoice choice) => choice switch
    {
        StartChoice.Google => AccountKind.Gmail,
        StartChoice.Microsoft => AccountKind.Microsoft,
        _ => AccountKind.Imap,
    };

    /// <summary>What an address typed on the "email address first" page leads to.</summary>
    public static AccountKind KindOf(string email)
    {
        var probe = new Account { Email = (email ?? "").Trim() };
        return ProviderPresets.Apply(probe) ? probe.Kind : AccountKind.Imap;
    }

    public static bool OpensSignIn(AccountKind kind) => kind is AccountKind.Gmail or AccountKind.Microsoft;

    /// <summary>The line above the password form for the kinds that need a special password.</summary>
    public static string FormHint(StartChoice choice) => choice switch
    {
        StartChoice.Yahoo => "Yahoo Mail needs an app password, not your usual one: Yahoo account → Security → Generate app password.",
        StartChoice.ICloud => "iCloud Mail needs an app-specific password, not your usual one: Apple account → Sign-In and Security → App-Specific Passwords.",
        _ => "",
    };

    public static string NotSetUp(AccountKind kind) => kind == AccountKind.Microsoft
        ? "Microsoft sign-in isn't set up in this copy of Magpie: add your Microsoft client ID in Settings → Accounts → Sign-in apps (see SIGN-IN-SETUP.md)."
        : "Google sign-in isn't set up in this copy of Magpie: add your Google client ID in Settings → Accounts → Sign-in apps (see SIGN-IN-SETUP.md), or use an app password.";

    // ── SI2: the waiting page ──

    public static string Provider(AccountKind kind) => kind == AccountKind.Microsoft ? "Microsoft" : "Google";
    public static string WaitHeading(string provider) => "Sign in with " + provider;
    public const string Waiting = "Waiting for you to sign in in your browser…";
    public const string LinkLabel = "Page did not open, or you want another browser? Copy this link and paste it there:";
    public const string CopyLink = "Copy link";
    public const string Copied = "Link copied. Paste it into the address bar of a browser on this computer.";
    public const string OpenAgain = "Open again";
    public const string OpenIn = "Open in ▾";
    public const string ChooseProgram = "Choose a program…";
    public const string ShowLink = "Page did not open? Show the link";
    public const string Expired = "This sign-in link has run out.";
    public const string NewLink = "Get a new link";
    public const string UsualBrowser = "usual browser";
    public const string UseAppPassword = "Use an app password instead";
    public static string LinkRule => $"The link works on this computer only, once, for {Lifetime.TotalMinutes:0} minutes. It holds no password; still, do not send it to anyone.";

    /// <summary>What the browser shows after the sign-in (the page Magpie itself answers with).</summary>
    public const string DonePage = "<h2>You are signed in.</h2><p>Go back to Magpie; you can close this tab.</p>";
    public const string NotDonePage = "<h2>Sign-in was not completed</h2><p>Go back to Magpie and try again.</p>";

    /// <summary>"9:41 left"; empty when the time is up.</summary>
    public static string TimeLeft(TimeSpan left)
    {
        if (left <= TimeSpan.Zero) return "";
        var seconds = (int)Math.Ceiling(left.TotalSeconds);
        return $"{seconds / 60}:{seconds % 60:00} left";
    }

    /// <summary>What Magpie warns about before the browser shows it (design SI4).</summary>
    public static IReadOnlyList<string> Hints(AccountKind kind) => kind == AccountKind.Microsoft
        ? new[] { "A work or school account can be refused by its organisation: ask your IT admin, or use Other email." }
        : new[]
        {
            "Google may first show “Google hasn't verified this app”: choose Advanced, then Go to Magpie.",
            "If Google says “Access blocked”, its sign-in is still limited to invited addresses: use an app password instead.",
        };

    /// <summary>Which browser a new link goes to (design OP4), and the line the waiting page says about it.</summary>
    public static SignInOpen Plan(AddAccountSettings? settings, IReadOnlyList<BrowserInfo> browsers, string provider)
    {
        var s = settings ?? new AddAccountSettings();
        switch (s.Browser)
        {
            case SignInBrowserMode.LinkOnly:
                return new(false, null, false, "Nothing was opened. Copy the link, or choose a browser with Open in ▾.");
            case SignInBrowserMode.Ask:
                return new(false, null, true, $"Choose the browser for {provider}'s page, or copy the link.");
            case SignInBrowserMode.Chosen when !string.IsNullOrWhiteSpace(s.BrowserPath):
                var chosen = browsers.FirstOrDefault(b => SamePath(b.Path, s.BrowserPath))
                    ?? new BrowserInfo(string.IsNullOrWhiteSpace(s.BrowserName) ? NameOf(s.BrowserPath) : s.BrowserName, s.BrowserPath.Trim());
                return new(false, chosen, false, OpenedLine(provider, chosen.Name, usual: false));
            default:
                return new(true, null, false, OpenedLine(provider, browsers.FirstOrDefault(b => b.Usual)?.Name, usual: true));
        }
    }

    public static string OpenedLine(string provider, string? browser, bool usual) =>
        string.IsNullOrWhiteSpace(browser) ? $"{provider}'s page was opened in your usual browser."
        : usual ? $"{provider}'s page was opened in {browser}, your usual browser."
        : $"{provider}'s page was opened in {browser}.";

    public static string CouldNotOpen(string? browser) =>
        $"{(string.IsNullOrWhiteSpace(browser) ? "The browser" : browser)} could not be started. Copy the link and paste it into a browser instead.";

    /// <summary>Is the link on the page from the start: always when nothing opens by itself, else as the setting says.</summary>
    public static bool ShowsLinkAtOnce(AddAccountSettings? settings)
    {
        var s = settings ?? new AddAccountSettings();
        return s.Link == SignInLinkMode.Always || s.Browser is SignInBrowserMode.LinkOnly or SignInBrowserMode.Ask;
    }

    /// <summary>Only a web address goes to a browser: the sign-in link is https.</summary>
    public static bool IsSignInLink(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    // ── Browsers (Open in ▾) ──

    /// <summary>The program of a registry "open" command: "C:\…\chrome.exe" --single-argument %1 → C:\…\chrome.exe.</summary>
    public static string ExePath(string? command)
    {
        var c = (command ?? "").Trim();
        if (c.Length == 0) return "";
        if (c[0] == '"')
        {
            var end = c.IndexOf('"', 1);
            return end > 1 ? c[1..end].Trim() : c.Trim('"').Trim();
        }
        var exe = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return exe > 0 ? c[..(exe + 4)].Trim() : c;
    }

    public static bool SamePath(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim().TrimEnd('/', '\\'), (b ?? "").Trim().TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase);

    /// <summary>A name for a program picked by hand: C:\Tools\Vivaldi\vivaldi.exe → vivaldi.</summary>
    public static string NameOf(string path)
    {
        var p = (path ?? "").Trim().TrimEnd('/', '\\');
        var cut = p.LastIndexOfAny(new[] { '/', '\\' });
        var file = cut >= 0 ? p[(cut + 1)..] : p;
        var dot = file.LastIndexOf('.');
        return dot > 0 ? file[..dot] : file;
    }

    /// <summary>The list of Open in ▾: each program once, the usual browser first and marked, the rest by name.</summary>
    public static List<BrowserInfo> BrowserList(IEnumerable<(string Name, string Path)> found, string? usualPath)
    {
        var list = new List<BrowserInfo>();
        foreach (var (name, path) in found)
        {
            var p = (path ?? "").Trim();
            if (p.Length == 0 || list.Any(b => SamePath(b.Path, p))) continue;
            list.Add(new BrowserInfo(string.IsNullOrWhiteSpace(name) ? NameOf(p) : name.Trim(), p, SamePath(p, usualPath)));
        }
        return list.OrderByDescending(b => b.Usual).ThenBy(b => b.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    // ── SI3 / SI4: after the browser ──

    public const string DetailsHeading = "Almost done";
    public static string SignedInWith(string provider) => "Signed in with " + provider;
    public static string FromTag(string provider) => "from " + provider;
    public const string UseAnother = "Use another account";
    public const string AddAccount = "Add account";
    public static string Added(string email) => "Added " + email;
    public const string AddDetails = "Add your details";
    public const string MailPermission = "Magpie needs the mail permission. Sign in again and tick the Gmail box on Google's page.";
    public static string AlreadyHere(string email) => $"{email} is already in Magpie. Nothing was added; to renew its sign-in use Sign in again in Settings → Accounts.";

    /// <summary>The address of a sign-in: what the provider said, else what was typed.</summary>
    public static string EmailOf(OAuthTokens tokens, string? typed) =>
        !string.IsNullOrWhiteSpace(tokens.Email) ? tokens.Email!.Trim() : (typed ?? "").Trim();

    /// <summary>
    /// Why a sign-in that the browser finished cannot be used, or null when it can: the Gmail tick box left empty,
    /// no address, another address than the one expected, or (for a new account) an address Magpie already has.
    /// </summary>
    public static string? Problem(AccountKind kind, OAuthTokens tokens, string? expected, IEnumerable<string> existing, bool reauth)
    {
        if (kind == AccountKind.Gmail && !string.IsNullOrWhiteSpace(tokens.Scopes) && !OAuthService.Allows(tokens.Scopes, "https://mail.google.com/"))
            return MailPermission;
        var want = (expected ?? "").Trim();
        var email = EmailOf(tokens, want);
        if (email.Length == 0) return $"{Provider(kind)} did not tell Magpie your address. Try again, or use Other email.";
        if (want.Length > 0 && !email.Equals(want, StringComparison.OrdinalIgnoreCase))
            return reauth
                ? $"You signed in as {email}, but this account is {want}. Sign in with the matching account."
                : $"You signed in as {email}, but the address you typed is {want}. Sign in with that account, or start again.";
        if (!reauth && existing.Any(e => e.Equals(email, StringComparison.OrdinalIgnoreCase))) return AlreadyHere(email);
        return null;
    }

    /// <summary>A sign-in that failed, in plain words (design SI4).</summary>
    public static string Explain(Exception ex, AccountKind kind) => ex switch
    {
        TimeoutException => Expired,
        SignInRefusedException { Code: "access_denied" } => $"You did not finish on {Provider(kind)}'s page. Nothing was added.",
        _ => ex.Message,
    };

    // ── OP4: the settings ──

    public const string SettingsHeading = "ADDING AN ACCOUNT";
    public const string SettingStart = "Add account starts with";
    public const string SettingBrowser = "Open the sign-in page in";
    public const string SettingLink = "The link on the waiting page";
    public const string SettingAfter = "After the browser sign-in";
    public static readonly (AddAccountStart Value, string Label)[] StartChoices =
    {
        (AddAccountStart.Buttons, "Sign-in buttons"), (AddAccountStart.EmailFirst, "Email address first"), (AddAccountStart.FullForm, "The full form (as before)"),
    };
    public static readonly (SignInBrowserMode Value, string Label)[] BrowserChoices =
    {
        (SignInBrowserMode.Usual, "My usual browser"), (SignInBrowserMode.Ask, "Ask me each time"),
        (SignInBrowserMode.Chosen, "A browser I choose"), (SignInBrowserMode.LinkOnly, "Do not open — show the link only"),
    };
    public static readonly (SignInLinkMode Value, string Label)[] LinkChoices =
    {
        (SignInLinkMode.Always, "Always shown"), (SignInLinkMode.WhenAsked, "Only when I ask"),
    };
    public static readonly (AfterSignInMode Value, string Label)[] AfterChoices =
    {
        (AfterSignInMode.Details, "Show the details page"), (AfterSignInMode.AddAtOnce, "Add the account at once"),
    };
}
