using System.Net;
using System.Text;
using System.Text.Json;
using Magpie.Core.Auth;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Tests;

/// <summary>
/// Designs SI1–SI4 with the options of OP4: Add account starts with sign-in buttons, the waiting page shows a link
/// that can be copied into any browser on this computer, and the details page comes already filled.
/// </summary>
public class Release2700Tests
{
    private static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string IdToken(string email, string name) => B64("{}") + "." + B64(JsonSerializer.Serialize(new { email, name })) + ".";

    private static readonly List<BrowserInfo> Browsers = SignInFirst.BrowserList(new[]
    {
        ("Microsoft Edge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
        ("Google Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe"),
        ("Firefox", @"C:\Program Files\Mozilla Firefox\firefox.exe"),
    }, @"c:\program files\google\chrome\application\CHROME.EXE");

    // ── SI1 ──

    [Fact]
    public void The_first_page_lists_the_two_sign_ins_then_the_password_kinds()
    {
        Assert.Equal(new[] { StartChoice.Google, StartChoice.Microsoft, StartChoice.Yahoo, StartChoice.ICloud, StartChoice.Other },
            SignInFirst.Buttons.Select(b => b.Choice));
        Assert.Equal(new[] { true, true, false, false, false }, SignInFirst.Buttons.Select(b => b.SignsIn));
        Assert.Equal(AccountKind.Gmail, SignInFirst.KindOf(StartChoice.Google));
        Assert.Equal(AccountKind.Microsoft, SignInFirst.KindOf(StartChoice.Microsoft));
        Assert.Equal(AccountKind.Imap, SignInFirst.KindOf(StartChoice.Yahoo));
        Assert.Contains("app password", SignInFirst.FormHint(StartChoice.Yahoo));
        Assert.Contains("app-specific password", SignInFirst.FormHint(StartChoice.ICloud));
        Assert.Equal("", SignInFirst.FormHint(StartChoice.Other));
    }

    [Theory]
    [InlineData("krishna@gmail.com", AccountKind.Gmail, true)]
    [InlineData("krishna@outlook.com", AccountKind.Microsoft, true)]
    [InlineData("krishna@zoho.com", AccountKind.Imap, false)]
    [InlineData("krishna@my-company.example", AccountKind.Imap, false)]
    public void An_address_typed_first_leads_to_the_sign_in_page_or_the_password_form(string email, AccountKind kind, bool signsIn)
    {
        Assert.Equal(kind, SignInFirst.KindOf(email));
        Assert.Equal(signsIn, SignInFirst.OpensSignIn(SignInFirst.KindOf(email)));
    }

    // ── SI2 ──

    [Fact]
    public void The_browser_list_has_each_program_once_with_the_usual_one_first()
    {
        var list = SignInFirst.BrowserList(new[]
        {
            ("Firefox", @"C:\Program Files\Mozilla Firefox\firefox.exe"),
            ("Google Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe"),
            ("Chrome (again)", @"c:\program files\google\chrome\application\chrome.exe"),
            ("Nothing", ""),
            ("", @"D:\Portable\Vivaldi\vivaldi.exe"),
        }, @"C:\Program Files\Google\Chrome\Application\chrome.exe");
        Assert.Equal(new[] { "Google Chrome", "Firefox", "vivaldi" }, list.Select(b => b.Name));
        Assert.True(list[0].Usual);
        Assert.Single(list, b => b.Usual);
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe\" --single-argument %1", "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe")]
    [InlineData("C:\\Tools\\Brave\\brave.exe -- \"%1\"", "C:\\Tools\\Brave\\brave.exe")]
    [InlineData("\"C:\\Program Files\\Mozilla Firefox\\firefox.exe\" -osint -url \"%1\"", "C:\\Program Files\\Mozilla Firefox\\firefox.exe")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void The_program_is_read_out_of_a_registry_command(string? command, string exe) =>
        Assert.Equal(exe, SignInFirst.ExePath(command));

    [Fact]
    public void A_new_link_opens_in_the_usual_browser_unless_the_setting_says_otherwise()
    {
        var usual = SignInFirst.Plan(new AddAccountSettings(), Browsers, "Google");
        Assert.True(usual.OpenUsual);
        Assert.Null(usual.Browser);
        Assert.Equal("Google's page was opened in Google Chrome, your usual browser.", usual.Line);
        Assert.Equal("Microsoft's page was opened in your usual browser.", SignInFirst.Plan(null, Array.Empty<BrowserInfo>(), "Microsoft").Line);

        var ask = SignInFirst.Plan(new AddAccountSettings { Browser = SignInBrowserMode.Ask }, Browsers, "Google");
        Assert.True(ask.Ask);
        Assert.False(ask.OpenUsual);
        Assert.Null(ask.Browser);

        var linkOnly = SignInFirst.Plan(new AddAccountSettings { Browser = SignInBrowserMode.LinkOnly }, Browsers, "Google");
        Assert.False(linkOnly.OpenUsual || linkOnly.Ask);
        Assert.Null(linkOnly.Browser);
        Assert.StartsWith("Nothing was opened.", linkOnly.Line);

        var chosen = SignInFirst.Plan(new AddAccountSettings { Browser = SignInBrowserMode.Chosen, BrowserPath = @"C:\Program Files\Mozilla Firefox\FIREFOX.EXE" }, Browsers, "Google");
        Assert.False(chosen.OpenUsual);
        Assert.Equal("Firefox", chosen.Browser!.Name);
        Assert.Equal("Google's page was opened in Firefox.", chosen.Line);

        // A program picked by hand that is not in the list still opens, under its own name.
        var portable = SignInFirst.Plan(new AddAccountSettings { Browser = SignInBrowserMode.Chosen, BrowserPath = @"D:\Portable\Vivaldi\vivaldi.exe" }, Browsers, "Google");
        Assert.Equal(@"D:\Portable\Vivaldi\vivaldi.exe", portable.Browser!.Path);
        Assert.Equal("vivaldi", portable.Browser.Name);
    }

    [Fact]
    public void The_link_is_on_the_page_at_once_unless_it_is_asked_for_and_a_browser_opens_by_itself()
    {
        Assert.True(SignInFirst.ShowsLinkAtOnce(null));
        Assert.False(SignInFirst.ShowsLinkAtOnce(new AddAccountSettings { Link = SignInLinkMode.WhenAsked }));
        // Nothing opens by itself: without the link there would be nothing to do.
        Assert.True(SignInFirst.ShowsLinkAtOnce(new AddAccountSettings { Link = SignInLinkMode.WhenAsked, Browser = SignInBrowserMode.LinkOnly }));
        Assert.True(SignInFirst.ShowsLinkAtOnce(new AddAccountSettings { Link = SignInLinkMode.WhenAsked, Browser = SignInBrowserMode.Ask }));
    }

    [Fact]
    public void The_time_left_counts_down_and_a_link_lasts_ten_minutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), SignInFirst.Lifetime);
        Assert.Equal("10:00 left", SignInFirst.TimeLeft(SignInFirst.Lifetime));
        Assert.Equal("9:41 left", SignInFirst.TimeLeft(TimeSpan.FromSeconds(581)));
        Assert.Equal("0:01 left", SignInFirst.TimeLeft(TimeSpan.FromMilliseconds(200)));
        Assert.Equal("", SignInFirst.TimeLeft(TimeSpan.Zero));
        Assert.Contains("10 minutes", SignInFirst.LinkRule);
        Assert.Contains("this computer only", SignInFirst.LinkRule);
    }

    [Fact]
    public void Only_an_https_link_is_handed_to_a_browser()
    {
        Assert.True(SignInFirst.IsSignInLink("https://accounts.google.com/o/oauth2/v2/auth?client_id=x"));
        Assert.False(SignInFirst.IsSignInLink("file:///C:/Windows/System32/calc.exe"));
        Assert.False(SignInFirst.IsSignInLink("http://example.com/"));
        Assert.False(SignInFirst.IsSignInLink(""));
        Assert.False(SignInFirst.IsSignInLink(null));
    }

    [Fact]
    public async Task A_copied_link_finishes_the_sign_in_from_any_browser_on_this_computer_and_brings_the_address_and_name()
    {
        var http = new FakeHttp
        {
            Respond = (_, _) => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    access_token = "AT", refresh_token = "RT", expires_in = 3600,
                    scope = "https://mail.google.com/ openid email profile",
                    id_token = IdToken("krishna.bhunia@gmail.com", "Krishna Bhunia"),
                })),
            },
        };
        var svc = new OAuthService(new HttpClient(http), _ => null, (_, _) => { });
        string? link = null;
        // No address is typed first (design SI1): the link carries no login hint.
        var signIn = svc.SignInAsync(OAuthService.Google("client-1", "secret-1"), null, url => link = url, CancellationToken.None);
        for (var i = 0; i < 100 && link == null; i++) await Task.Delay(20);
        Assert.True(SignInFirst.IsSignInLink(link));
        var q = System.Web.HttpUtility.ParseQueryString(new Uri(link!).Query);
        Assert.Null(q["login_hint"]);
        var back = new Uri(q["redirect_uri"]!);
        Assert.Equal("127.0.0.1", back.Host);   // the result comes back to this computer: the link cannot work on another one

        // "Another browser": any program that follows the link's way back.
        using (var other = new HttpClient())
            Assert.Contains("You are signed in.", await other.GetStringAsync($"{back}?code=C1&state={q["state"]}"));

        var tokens = await signIn;
        Assert.Equal("krishna.bhunia@gmail.com", tokens.Email);
        Assert.Equal("Krishna Bhunia", tokens.Name);
        Assert.Null(SignInFirst.Problem(AccountKind.Gmail, tokens, null, Array.Empty<string>(), reauth: false));
        Assert.Equal("krishna.bhunia@gmail.com", SignInFirst.EmailOf(tokens, null));
    }

    [Fact]
    public async Task Cancel_in_Magpie_is_a_cancel_and_Cancel_in_the_browser_is_said_in_plain_words()
    {
        var svc = new OAuthService(new HttpClient(new FakeHttp()), _ => null, (_, _) => { });
        using var cancel = new CancellationTokenSource();
        var waiting = svc.SignInAsync(OAuthService.Google("client-1", "secret-1"), null, _ => { }, cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);   // not "the link has run out"

        string? link = null;
        var refused = svc.SignInAsync(OAuthService.Google("client-1", "secret-1"), null, url => link = url, CancellationToken.None);
        for (var i = 0; i < 100 && link == null; i++) await Task.Delay(20);
        var q = System.Web.HttpUtility.ParseQueryString(new Uri(link!).Query);
        using (var browser = new HttpClient())
            Assert.Contains("not completed", await browser.GetStringAsync($"{q["redirect_uri"]}?error=access_denied&state={q["state"]}"));
        var ex = await Assert.ThrowsAsync<SignInRefusedException>(() => refused);
        Assert.Equal("You did not finish on Google's page. Nothing was added.", SignInFirst.Explain(ex, AccountKind.Gmail));
        Assert.Equal(SignInFirst.Expired, SignInFirst.Explain(new TimeoutException("x"), AccountKind.Gmail));
        Assert.Equal("Something else", SignInFirst.Explain(new InvalidOperationException("Something else"), AccountKind.Microsoft));
    }

    // ── SI3 / SI4 ──

    [Fact]
    public void A_finished_sign_in_is_refused_for_a_missing_mail_permission_a_wrong_address_or_an_address_already_here()
    {
        OAuthTokens T(string? email, string scopes = "https://mail.google.com/ openid") => new() { AccessToken = "AT", Email = email, Name = "K", Scopes = scopes };
        var here = new[] { "old@gmail.com" };

        Assert.Null(SignInFirst.Problem(AccountKind.Gmail, T("new@gmail.com"), null, here, false));
        // Microsoft says nothing about what was allowed: no permission check there.
        Assert.Null(SignInFirst.Problem(AccountKind.Microsoft, T("k@outlook.com", ""), null, here, false));

        Assert.Equal(SignInFirst.MailPermission,
            SignInFirst.Problem(AccountKind.Gmail, T("new@gmail.com", "openid email https://www.googleapis.com/auth/contacts"), null, here, false));
        Assert.Contains("did not tell Magpie your address", SignInFirst.Problem(AccountKind.Gmail, T(null), null, here, false));
        // The address typed first stands in when the provider names none.
        Assert.Null(SignInFirst.Problem(AccountKind.Microsoft, T(null, ""), "typed@outlook.com", here, false));
        Assert.Equal("typed@outlook.com", SignInFirst.EmailOf(T(null, ""), " typed@outlook.com "));

        Assert.Equal("OLD@gmail.com is already in Magpie. Nothing was added; to renew its sign-in use Sign in again in Settings → Accounts.",
            SignInFirst.Problem(AccountKind.Gmail, T("OLD@gmail.com"), null, here, false));
        // Sign in again is exactly that address: fine.
        Assert.Null(SignInFirst.Problem(AccountKind.Gmail, T("OLD@gmail.com"), "old@gmail.com", here, true));
        Assert.Equal("You signed in as other@gmail.com, but this account is old@gmail.com. Sign in with the matching account.",
            SignInFirst.Problem(AccountKind.Gmail, T("other@gmail.com"), "old@gmail.com", here, true));
        Assert.StartsWith("You signed in as other@gmail.com, but the address you typed is new@gmail.com.",
            SignInFirst.Problem(AccountKind.Gmail, T("other@gmail.com"), "new@gmail.com", here, false));
    }

    [Fact]
    public void Google_gets_the_two_warnings_before_the_browser_shows_them()
    {
        Assert.Equal(2, SignInFirst.Hints(AccountKind.Gmail).Count);
        Assert.Contains("hasn't verified this app", SignInFirst.Hints(AccountKind.Gmail)[0]);
        Assert.Contains("Access blocked", SignInFirst.Hints(AccountKind.Gmail)[1]);
        Assert.Contains("organisation", Assert.Single(SignInFirst.Hints(AccountKind.Microsoft)));
    }

    // ── OP4 ──

    [Fact]
    public void The_recommended_options_are_the_defaults_and_old_settings_still_load()
    {
        var fresh = new AddAccountSettings();
        Assert.Equal((AddAccountStart.Buttons, SignInBrowserMode.Usual, SignInLinkMode.Always, AfterSignInMode.Details),
            (fresh.Start, fresh.Browser, fresh.Link, fresh.AfterSignIn));
        // The first choice of each setting is the default one.
        Assert.Equal(fresh.Start, SignInFirst.StartChoices[0].Value);
        Assert.Equal(fresh.Browser, SignInFirst.BrowserChoices[0].Value);
        Assert.Equal(fresh.Link, SignInFirst.LinkChoices[0].Value);
        Assert.Equal(fresh.AfterSignIn, SignInFirst.AfterChoices[0].Value);

        // A settings.json from before 27.0.0 has no such block.
        var old = JsonSerializer.Deserialize<AppSettings>("{}", AppSettings.Json)!;
        old.AddAccount = null!;
        SettingsStore.Normalise(old);
        Assert.Equal(AddAccountStart.Buttons, old.AddAccount.Start);

        var odd = new AddAccountSettings { Start = (AddAccountStart)9, Browser = SignInBrowserMode.Chosen, BrowserPath = "  ", Link = (SignInLinkMode)7, AfterSignIn = (AfterSignInMode)5 };
        odd.Normalise();
        Assert.Equal((AddAccountStart.Buttons, SignInBrowserMode.Usual, SignInLinkMode.Always, AfterSignInMode.Details), (odd.Start, odd.Browser, odd.Link, odd.AfterSignIn));

        var kept = new AddAccountSettings { Start = AddAccountStart.EmailFirst, Browser = SignInBrowserMode.Chosen, BrowserPath = @" C:\b\brave.exe ", BrowserName = " Brave ", Link = SignInLinkMode.WhenAsked, AfterSignIn = AfterSignInMode.AddAtOnce };
        var round = JsonSerializer.Deserialize<AddAccountSettings>(JsonSerializer.Serialize(kept, AppSettings.Json), AppSettings.Json)!;
        round.Normalise();
        Assert.Equal((AddAccountStart.EmailFirst, SignInBrowserMode.Chosen, @"C:\b\brave.exe", "Brave", SignInLinkMode.WhenAsked, AfterSignInMode.AddAtOnce),
            (round.Start, round.Browser, round.BrowserPath, round.BrowserName, round.Link, round.AfterSignIn));
    }
}
