using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Auth;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Designs SI1–SI4 + OP4 (27.0.0): the real Add account window — the sign-in buttons first, the waiting page with
    /// the link (Copy link, Open in ▾, Cancel), the details page already filled, the other first pages of the
    /// settings, Sign in again, the small sign-in window of the cloud files, and the Settings rows. No browser is
    /// started (the opener is replaced), nothing is sent to Google or Microsoft (the sign-in is cancelled, never
    /// finished) and no account is added. The rules are Core's (Release2700Tests).
    /// </summary>
    private static void CheckAddAccountSignIn(Window owner, MailEngine engine)
    {
        var opened = new List<(string Url, BrowserInfo? Browser)>();
        var opener = Browsers.Opener;
        var configFor = engine.OAuth.ConfigFor;
        var saved = engine.Config.AddAccount;
        var windows = new List<Window>();
        bool Until(Func<bool> done, int milliseconds = 8000)
        {
            var clock = Stopwatch.StartNew();
            while (!done() && clock.ElapsedMilliseconds < milliseconds)
            {
                Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                Thread.Sleep(15);
            }
            return done();
        }
        AddAccountWindow Open(Account? reauth = null)
        {
            var w = new AddAccountWindow(new AddAccountViewModel(reauth, welcome: false))
            {
                ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = -4000,
            };
            windows.Add(w);
            w.Show();
            w.UpdateLayout();
            return w;
        }
        bool Shown(Window w, string name) => w.FindName(name) is FrameworkElement { IsVisible: true };
        try
        {
            Browsers.Opener = (url, browser) => { opened.Add((url, browser)); return true; };
            engine.OAuth.ConfigFor = kind => kind == AccountKind.Microsoft ? OAuthService.Microsoft("smoke-client") : OAuthService.Google("smoke-client", "smoke-secret");
            engine.Config.AddAccount = new AddAccountSettings();

            // The list of browsers is read from this PC's registry without failing; each program once.
            var browsers = Browsers.Installed();
            Assert(browsers.Select(b => b.Path.ToLowerInvariant()).Distinct().Count() == browsers.Count && browsers.Count(b => b.Usual) <= 1,
                "The browsers of this PC are listed once each, with at most one usual browser");

            // SI1: the sign-in buttons first.
            var window = Open();
            var vm = (AddAccountViewModel)window.DataContext;
            Assert(vm.Page == AddPage.Start && Shown(window, "StartPanel") && !Shown(window, "EmailBox") && !Shown(window, "PwdBox") && !Shown(window, "NameBox"),
                "Add account opens on the sign-in buttons, not on the form");
            var titles = Descendants((ItemsControl)window.FindName("StartButtonList")).OfType<Button>().Select(b => System.Windows.Automation.AutomationProperties.GetName(b)).ToList();
            Assert(titles.SequenceEqual(new[] { "Sign in with Google", "Sign in with Microsoft", "Yahoo Mail", "iCloud Mail", "Other email" }),
                "The first page lists Google, Microsoft, Yahoo, iCloud and Other email, in that order");
            Assert(Shown(window, "RestoreLink") && Shown(window, "StartAppPassword"), "Restore a settings backup and the Gmail app password stay on the first page");

            // SI2: one click on Google goes to the waiting page; the link is there to copy.
            vm.StartCommand.Execute(StartChoice.Google);
            Assert(Until(() => vm.Wait.HasLink), "Sign in with Google produces a sign-in link");
            window.UpdateLayout();
            var view = (SignInWaitView)window.FindName("WaitView");
            var linkBox = (TextBox)view.FindName("SignInLinkBox");
            Assert(vm.Page == AddPage.Waiting && Shown(window, "WaitPanel") && !Shown(window, "StartPanel"), "The waiting page replaces the first page");
            Assert(linkBox.IsVisible && linkBox.IsReadOnly && linkBox.Text.StartsWith("https://accounts.google.com/", StringComparison.Ordinal) && linkBox.Text.Contains("redirect_uri=http%3A%2F%2F127.0.0.1"),
                "The waiting page shows the sign-in link, which returns to this PC");
            Assert(!linkBox.Text.Contains("login_hint"), "No address was typed first, so the link names none");
            Assert(opened.Count == 1 && opened[0].Url == linkBox.Text && opened[0].Browser == null, "The link is opened once, in the usual browser");
            Assert(((TextBlock)view.FindName("WaitTimeLeft")).Text.EndsWith(" left", StringComparison.Ordinal) && ((TextBlock)view.FindName("WaitOpenedLine")).Text.StartsWith("Google's page was opened in", StringComparison.Ordinal),
                "The waiting page says where the page was opened and how long the link lasts");
            Assert(((ItemsControl)view.FindName("WaitHints")).Items.Count == 2 && ((Button)view.FindName("WaitAppPassword")).IsVisible, "Google's two warnings and the app password are offered beforehand");

            ((Button)view.FindName("CopyLinkButton")).Command.Execute(null);
            Assert(vm.Wait.Said.Length > 0, "Copy link says what happened");
            var menu = view.BrowserMenu();
            Assert(menu.Items.OfType<MenuItem>().Count() == browsers.Count + 1 && (string)((MenuItem)menu.Items[^1]).Header == "Choose a program…",
                "Open in ▾ lists the browsers of this PC and Choose a program…");
            vm.Wait.OpenInCommand.Execute(new BrowserInfo("Smoke Browser", @"C:\Smoke\browser.exe"));
            Assert(opened.Count == 2 && opened[1].Browser?.Name == "Smoke Browser" && vm.Wait.OpenedLine == "Google's page was opened in Smoke Browser." && vm.Wait.CanOpenAgain,
                "Open in ▾ opens the same link in the chosen browser and says so");
            vm.Wait.OpenAgainCommand.Execute(null);
            Assert(opened.Count == 3 && opened[2].Browser?.Name == "Smoke Browser", "Open again repeats the browser used last");

            // Cancel: back on the first page, nothing added.
            var accounts = engine.Accounts.Count;
            ((Button)view.FindName("WaitCancel")).Command.Execute(null);
            Assert(Until(() => vm.Page == AddPage.Start), "Cancel on the waiting page goes back to the first page");
            Assert(engine.Accounts.Count == accounts && vm.Error.Length == 0, "A cancelled sign-in adds nothing and is not an error");

            // The link's time is up: only Get a new link and Cancel.
            vm.Wait.Begin("Google", AccountKind.Gmail, offerAppPassword: true);
            vm.Wait.Offer("https://accounts.google.com/o/oauth2/v2/auth?client_id=smoke");
            vm.Wait.RunOut();
            Assert(vm.Wait.Expired && !vm.Wait.LinkShown && !vm.Wait.Waiting && vm.Wait.TimeLeft.Length == 0, "A link that has run out is no longer offered");
            vm.Wait.Stop();

            // SI3: the sign-in worked — the details page, already filled.
            var tokens = new OAuthTokens { AccessToken = "AT", RefreshToken = "RT", Email = "smoke.signin@gmail.com", Name = "Smoke Tester", Scopes = "https://mail.google.com/ openid email profile" };
            vm.ShowSignedInAsync(AccountKind.Gmail, tokens).GetAwaiter().GetResult();
            window.UpdateLayout();
            Assert(vm.Page == AddPage.Details && Shown(window, "SignedInStrip") && ((TextBlock)window.FindName("SignedInEmail")).Text == "smoke.signin@gmail.com",
                "After the sign-in the details page names the address that signed in");
            Assert(((TextBox)window.FindName("NameBox")).Text == "Smoke Tester" && ((TextBlock)window.FindName("NameFromTag")).Text == "from Google" && ((TextBlock)window.FindName("NameFromTag")).IsVisible,
                "The name comes from the sign-in and says so");
            Assert(!Shown(window, "EmailBox") && !Shown(window, "PwdBox") && !Shown(window, "StartPanel") && Shown(window, "AddSignedInButton") && Shown(window, "DetailsBack"),
                "The details page has no address box and no password box, only Add account and Back");
            Assert(vm.EffectiveKind == AccountKind.Gmail && vm.ImapHost == "imap.gmail.com", "The account type and the servers are settled by the sign-in");
            vm.DisplayName = "Smoke T.";
            window.UpdateLayout();
            Assert(!((TextBlock)window.FindName("NameFromTag")).IsVisible, "A name typed by hand no longer says it came from Google");
            ((Button)window.FindName("UseAnotherAccount")).Command.Execute(null);
            window.UpdateLayout();
            Assert(vm.Page == AddPage.Start && vm.Email.Length == 0 && Shown(window, "StartPanel") && engine.Accounts.Count == accounts,
                "Use another account drops the sign-in and goes back to the first page");

            // SI4: a sign-in that cannot be used is said in words, on the first page.
            vm.ShowSignedInAsync(AccountKind.Gmail, new OAuthTokens { AccessToken = "AT", Email = "smoke.signin@gmail.com", Scopes = "openid email" }).GetAwaiter().GetResult();
            Assert(vm.Page == AddPage.Start && vm.Error == SignInFirst.MailPermission, "A sign-in without the mail permission is refused in plain words");

            // Yahoo, iCloud and Other email: the password form, with the line about the special password.
            vm.StartCommand.Execute(StartChoice.Yahoo);
            window.UpdateLayout();
            Assert(vm.Page == AddPage.Form && Shown(window, "EmailBox") && Shown(window, "PwdBox") && Shown(window, "FormHintLine") && Shown(window, "BackToStartLink") && vm.Error.Length == 0,
                "Yahoo Mail opens the password form with its hint and a way back");
            ((Button)window.FindName("BackToStartLink")).Command.Execute(null);
            Assert(vm.Page == AddPage.Start, "Back returns from the form to the first page");
            window.Close();

            // OP4: the other first pages.
            engine.Config.AddAccount = new AddAccountSettings { Start = AddAccountStart.EmailFirst, Link = SignInLinkMode.WhenAsked };
            window = Open();
            vm = (AddAccountViewModel)window.DataContext;
            Assert(vm.Page == AddPage.Email && Shown(window, "EmailFirstBox") && Shown(window, "EmailFirstContinue") && !Shown(window, "StartPanel"), "“Email address first” opens on one box for the address");
            vm.Email = "smoke.first@outlook.com";
            vm.ContinueWithEmailCommand.Execute(null);
            Assert(Until(() => vm.Wait.HasLink), "An Outlook address typed first goes to Microsoft's sign-in");
            window.UpdateLayout();
            view = (SignInWaitView)window.FindName("WaitView");
            Assert(vm.Wait.Link.StartsWith("https://login.microsoftonline.com/", StringComparison.Ordinal) && vm.Wait.Link.Contains("login_hint=smoke.first%40outlook.com"),
                "The link carries the address that was typed");
            Assert(!((FrameworkElement)view.FindName("WaitLinkPanel")).IsVisible && ((Button)view.FindName("ShowLinkButton")).IsVisible, "“Only when I ask” keeps the link behind Show the link");
            ((Button)view.FindName("ShowLinkButton")).Command.Execute(null);
            window.UpdateLayout();
            Assert(((FrameworkElement)view.FindName("WaitLinkPanel")).IsVisible, "Show the link shows it");
            window.Close();
            Assert(Until(() => vm.Page == AddPage.Email), "Closing the window cancels the sign-in");

            engine.Config.AddAccount = new AddAccountSettings { Start = AddAccountStart.FullForm, Browser = SignInBrowserMode.LinkOnly };
            window = Open();
            vm = (AddAccountViewModel)window.DataContext;
            Assert(vm.Page == AddPage.Form && Shown(window, "EmailBox") && !Shown(window, "BackToStartLink"), "“The full form” opens on the form, as before");
            window.Close();

            // CN1: Sign in again for a Google account goes straight to the waiting page; "show the link only" opens nothing.
            var before = opened.Count;
            var again = new Account { Id = "smoke-reauth", Email = "smoke.again@gmail.com", DisplayName = "Smoke", Kind = AccountKind.Gmail, Auth = AuthMethod.OAuth2 };
            window = Open(again);
            vm = (AddAccountViewModel)window.DataContext;
            Assert(vm.StartsWithSignIn && Until(() => vm.Wait.HasLink) && vm.Page == AddPage.Waiting, "Sign in again goes straight to the waiting page");
            Assert(opened.Count == before && vm.Wait.LinkShown && vm.Wait.OpenedLine.StartsWith("Nothing was opened.", StringComparison.Ordinal) && !vm.Wait.OfferAppPassword,
                "“Do not open — show the link only” opens no browser and shows the link");
            window.Close();
            Assert(Until(() => vm.Page == AddPage.Form), "Closing Sign in again cancels it");

            // CN1: the small sign-in window of the Drive / OneDrive sign-in.
            engine.Config.AddAccount = new AddAccountSettings();
            var cancelled = 0;
            var small = new SignInLinkWindow(null, "Google Drive", () => cancelled++) { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = -4000 };
            windows.Add(small);
            Assert(!small.IsVisible, "The cloud sign-in window waits for the link before it appears");
            small.Offer("https://accounts.google.com/o/oauth2/v2/auth?client_id=smoke-drive");
            small.UpdateLayout();
            Assert(small.IsVisible && small.Wait.LinkShown && ((TextBox)small.View.FindName("SignInLinkBox")).Text.EndsWith("smoke-drive", StringComparison.Ordinal) && small.Wait.Hints.Count == 0,
                "The cloud sign-in shows the same link page");
            small.Finish();
            Assert(!small.IsVisible && cancelled == 0, "The cloud sign-in window closes when the sign-in ends, without cancelling it");

            // OP4: the Settings rows.
            var settings = new SettingsWindow("Accounts") { Owner = owner, ShowActivated = false };
            windows.Add(settings);
            Assert(new[] { "RowAddingAccount", "RowAddStart", "RowSignInBrowser", "RowSignInLink", "RowAfterSignIn", "SignInBrowserPick" }.All(name => settings.FindName(name) is FrameworkElement),
                "Settings › Accounts has the four choices of adding an account");
            var options = (SettingsViewModel)settings.DataContext;
            Assert(options.AddStart == AddAccountStart.Buttons && options.SignInBrowser == SignInBrowserMode.Usual && options.SignInLink == SignInLinkMode.Always && options.AfterSignIn == AfterSignInMode.Details && !options.ShowSignInBrowserPick,
                "The recommended choices are the ones Settings starts with");
            options.UseSignInProgram(@"C:\Smoke\browser.exe");
            options.SignInBrowser = SignInBrowserMode.Chosen;
            Assert(options.ShowSignInBrowserPick && options.SignInBrowserPath == @"C:\Smoke\browser.exe" && options.SignInBrowsers.Any(b => b.Name == "browser"),
                "A program chosen by hand joins the list of browsers");
            settings.Close();
        }
        finally
        {
            foreach (var w in windows) try { if (w.IsLoaded) w.Close(); } catch { }
            Browsers.Opener = opener;
            engine.OAuth.ConfigFor = configFor;
            engine.Config.AddAccount = saved;
        }
    }
}
