using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Magpie.Core.Auth;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Mac.Services;
using Magpie.Mac.ViewModels;
using Magpie.Mac.Views;

namespace Magpie.Mac.Tests;

// The same test class keeps AppServices and Avalonia windows serial with the existing headless fixtures.
public partial class HeadlessTests
{
    /// <summary>
    /// Designs SI1–SI4 + OP4 on the Mac: the sign-in buttons first, the waiting page with the link (Copy link,
    /// Open in ▾, Cancel), the details page already filled, the other first pages, Sign in again and the settings.
    /// No browser is started (the opener is replaced), the sign-in is cancelled, never finished, and no account is
    /// added.
    /// </summary>
    [AvaloniaFact]
    public async Task Mac_add_account_signs_in_first_shows_the_link_and_fills_the_details()
    {
        var engine = TestEngine.Ensure();
        var opened = new List<(string Url, BrowserInfo? Browser)>();
        var (opener, exists, configFor, saved) = (MacBrowsers.Opener, MacBrowsers.Exists, engine.OAuth.ConfigFor, engine.Config.AddAccount);
        var windows = new List<Window>();
        try
        {
            MacBrowsers.Opener = (url, browser) => { opened.Add((url, browser)); return true; };
            MacBrowsers.Exists = path => path is "/Applications/Safari.app" or "/Applications/Firefox.app";
            engine.OAuth.ConfigFor = kind => kind == AccountKind.Microsoft ? OAuthService.Microsoft("test-client") : OAuthService.Google("test-client", "test-secret");
            engine.Config.AddAccount = new AddAccountSettings();
            Assert.Equal(new[] { "Firefox", "Safari" }, MacBrowsers.Installed().Select(b => b.Name));

            // SI1: the sign-in buttons first.
            var window = new AddAccountWindow(null);
            windows.Add(window);
            window.Show();
            var vm = window.ViewModel;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(AddPage.Start, vm.Page);
            Assert.True(window.FindControl<StackPanel>("StartPanel")!.IsEffectivelyVisible);
            Assert.False(window.FindControl<StackPanel>("FormPanel")!.IsEffectivelyVisible);
            Assert.Equal(new[] { "Sign in with Google", "Sign in with Microsoft", "Yahoo Mail", "iCloud Mail", "Other email" }, vm.StartButtons.Select(b => b.Title));
            foreach (var name in new[] { "StartGoogle", "StartMicrosoft", "StartYahoo", "StartICloud", "StartOther", "StartAppPassword" })
                Assert.True(window.FindControl<Button>(name)!.IsEffectivelyVisible, name);

            // SI2: Google goes to the waiting page; the link is there to copy.
            var signIn = vm.StartAsync(StartChoice.Google);
            await Until(() => vm.Wait.HasLink);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(AddPage.Waiting, vm.Page);
            Assert.True(window.FindControl<StackPanel>("WaitPanel")!.IsEffectivelyVisible);
            Assert.False(window.FindControl<StackPanel>("StartPanel")!.IsEffectivelyVisible);
            var link = window.FindControl<TextBox>("SignInLinkBox")!;
            Assert.True(link.IsEffectivelyVisible && link.IsReadOnly);
            Assert.StartsWith("https://accounts.google.com/", link.Text);
            Assert.Contains("redirect_uri=http%3A%2F%2F127.0.0.1", link.Text);   // the result comes back to this Mac
            Assert.DoesNotContain("login_hint", link.Text);
            Assert.Equal((link.Text, (BrowserInfo?)null), Assert.Single(opened));
            Assert.Equal("Google's page was opened in your usual browser.", vm.Wait.OpenedLine);
            Assert.EndsWith(" left", vm.Wait.TimeLeft);
            Assert.Equal(2, vm.Wait.Hints.Count);
            Assert.True(vm.Wait.OfferAppPassword);

            await vm.Wait.CopyLinkCommand.ExecuteAsync(null);
            Assert.NotEqual("", vm.Wait.Said);
            var menu = window.BrowserMenu();
            Assert.Equal(new[] { "Firefox", "Safari", "Choose a program…" }, menu.Items.OfType<MenuItem>().Select(i => (string)i.Header!));
            vm.Wait.OpenInCommand.Execute(vm.Wait.Browsers[1]);
            Assert.Equal(2, opened.Count);
            Assert.Equal("/Applications/Safari.app", opened[1].Browser!.Path);
            Assert.Equal("Google's page was opened in Safari.", vm.Wait.OpenedLine);
            vm.Wait.OpenAgainCommand.Execute(null);
            Assert.Equal("Safari", opened[2].Browser!.Name);

            var accounts = engine.Accounts.Count;
            vm.Wait.CancelCommand.Execute(null);
            await signIn;
            Assert.Equal((AddPage.Start, "", accounts), (vm.Page, vm.Error, engine.Accounts.Count));

            // SI3: the sign-in worked — the details page, already filled.
            await vm.ShowSignedInAsync(AccountKind.Gmail, new OAuthTokens { AccessToken = "AT", Email = "mac.signin@gmail.com", Name = "Mac Tester", Scopes = "https://mail.google.com/ openid email" });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(AddPage.Details, vm.Page);
            Assert.True(window.FindControl<StackPanel>("DetailsPanel")!.IsEffectivelyVisible);
            Assert.False(window.FindControl<StackPanel>("FormPanel")!.IsEffectivelyVisible);
            Assert.Equal("mac.signin@gmail.com", window.FindControl<TextBlock>("SignedInEmail")!.Text);
            Assert.Equal("Mac Tester", window.FindControl<TextBox>("DetailsNameBox")!.Text);
            Assert.Equal("from Google", window.FindControl<TextBlock>("NameFromTag")!.Text);
            Assert.Equal((AccountKind.Gmail, "imap.gmail.com"), (vm.EffectiveKind, vm.ImapHost));
            vm.DisplayName = "Mac T.";
            Assert.False(vm.ShowNameTag);
            vm.BackToStartCommand.Execute(null);
            Assert.Equal((AddPage.Start, "", accounts), (vm.Page, vm.Email, engine.Accounts.Count));

            // SI4: a sign-in that cannot be used is said in words.
            await vm.ShowSignedInAsync(AccountKind.Gmail, new OAuthTokens { AccessToken = "AT", Email = "mac.signin@gmail.com", Scopes = "openid email" });
            Assert.Equal((AddPage.Start, SignInFirst.MailPermission), (vm.Page, vm.Error));

            // Yahoo: the password form with its hint and a way back.
            await vm.StartAsync(StartChoice.Yahoo);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(AddPage.Form, vm.Page);
            Assert.True(vm.ShowPassword && vm.ShowFormHint && vm.ShowBackToStart);
            Assert.True(window.FindControl<TextBlock>("FormHintLine")!.IsEffectivelyVisible);
            vm.BackToStartCommand.Execute(null);
            Assert.Equal(AddPage.Start, vm.Page);
            window.Close();

            // OP4: the address first, and the link only when asked.
            engine.Config.AddAccount = new AddAccountSettings { Start = AddAccountStart.EmailFirst, Link = SignInLinkMode.WhenAsked };
            window = new AddAccountWindow(null);
            windows.Add(window);
            window.Show();
            vm = window.ViewModel;
            Assert.Equal(AddPage.Email, vm.Page);
            vm.Email = "mac.first@outlook.com";
            vm.ContinueWithEmailCommand.Execute(null);
            await Until(() => vm.Wait.HasLink);
            Dispatcher.UIThread.RunJobs();
            Assert.StartsWith("https://login.microsoftonline.com/", vm.Wait.Link);
            Assert.Contains("login_hint=mac.first%40outlook.com", vm.Wait.Link);
            Assert.False(window.FindControl<StackPanel>("WaitLinkPanel")!.IsEffectivelyVisible);
            Assert.True(window.FindControl<Button>("ShowLinkButton")!.IsEffectivelyVisible);
            vm.Wait.RevealLinkCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.FindControl<StackPanel>("WaitLinkPanel")!.IsEffectivelyVisible);
            window.Close();
            await Until(() => vm.Page == AddPage.Email);   // closing the window cancels the sign-in

            // CN1: Sign in again goes straight to the waiting page; "show the link only" opens nothing.
            engine.Config.AddAccount = new AddAccountSettings { Browser = SignInBrowserMode.LinkOnly };
            var before = opened.Count;
            window = new AddAccountWindow(new Account { Id = "mac-reauth", Email = "mac.again@gmail.com", Kind = AccountKind.Gmail, Auth = AuthMethod.OAuth2 });
            windows.Add(window);
            window.Show();
            vm = window.ViewModel;
            Assert.True(vm.StartsWithSignIn);
            await Until(() => vm.Wait.HasLink);
            Assert.Equal(AddPage.Waiting, vm.Page);
            Assert.Equal(before, opened.Count);
            Assert.True(vm.Wait.LinkShown);
            Assert.StartsWith("Nothing was opened.", vm.Wait.OpenedLine);
            Assert.False(vm.Wait.OfferAppPassword);
            window.Close();
            await Until(() => vm.Page == AddPage.Form);

            // OP4: the settings, saved as they change.
            engine.Config.AddAccount = new AddAccountSettings();
            var settings = new SettingsWindow();
            windows.Add(settings);
            settings.Show();
            var options = (SettingsViewModel)settings.DataContext!;
            foreach (var name in new[] { "AddStartBox", "SignInBrowserBox", "SignInLinkBox", "AfterSignInBox" })
                Assert.NotNull(settings.FindControl<ComboBox>(name));
            Assert.Equal((0, 0, 0, 0), (options.AddStartIndex, options.SignInBrowserIndex, options.SignInLinkIndex, options.AfterSignInIndex));
            options.AddStartIndex = 1;
            options.SignInBrowserIndex = 2;   // a browser I choose: starts on the first one found
            options.SignInLinkIndex = 1;
            options.AfterSignInIndex = 1;
            var now = engine.Config.AddAccount;
            Assert.Equal((AddAccountStart.EmailFirst, SignInBrowserMode.Chosen, "/Applications/Firefox.app", SignInLinkMode.WhenAsked, AfterSignInMode.AddAtOnce),
                (now.Start, now.Browser, now.BrowserPath, now.Link, now.AfterSignIn));
            Assert.True(options.ShowSignInBrowserPick);
            settings.Close();

            // A link that is not a web link, or an "app" that is an option, is never handed to open.
            Assert.False(Shell.OpenWebIn("/Applications/Safari.app", "file:///etc/passwd"));
            Assert.False(Shell.OpenWebIn("-a", "https://accounts.google.com/"));
            Assert.False(MacBrowsers.Open("http://example.com/", null));
        }
        finally
        {
            foreach (var w in windows) try { w.Close(); } catch { }
            (MacBrowsers.Opener, MacBrowsers.Exists, engine.OAuth.ConfigFor, engine.Config.AddAccount) = (opener, exists, configFor, saved);
        }
    }
}
