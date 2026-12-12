using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Auth;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Mac.ViewModels;

/// <summary>The pages of the Mac Add account window (designs SI1–SI3), as on Windows.</summary>
public enum AddPage { Start, Email, Form, Waiting, Details }

/// <summary>One line of the first page; its second line says "Needs set-up" when this copy has no sign-in app for it.</summary>
public sealed record StartLine(StartChoice Choice, string Letter, string Title, string Detail);

/// <summary>
/// Designs SI1–SI4 on the Mac: Add account starts with the sign-in, shows the link while the browser is used, and
/// comes back with the address and the name already filled. The words, the checks after a sign-in and the choice of
/// browser are Core's (<see cref="SignInFirst"/>); this file is the order of the pages.
/// </summary>
public sealed partial class AddAccountViewModel
{
    private static AddAccountSettings Options => E.Config.AddAccount ??= new();
    private AddPage _from = AddPage.Start;
    private AccountKind _signInKind = AccountKind.Gmail;
    /// <summary>A finished sign-in waiting on the details page. Nothing of it is saved until the account is added.</summary>
    private OAuthTokens? _signedIn;
    private string _fetchedName = "";
    private bool _signingIn;
    private bool _thenAppPassword;
    private CancellationTokenSource? _userCancel;

    [ObservableProperty] private AddPage _page;
    [ObservableProperty] private string _formHint = "";

    public SignInWait Wait { get; } = new();

    public bool IsStart => Page == AddPage.Start;
    public bool IsEmailPage => Page == AddPage.Email;
    public bool IsForm => Page == AddPage.Form;
    public bool IsWaiting => Page == AddPage.Waiting;
    public bool IsDetails => Page == AddPage.Details;
    public bool ShowBackToStart => !IsReauth && Options.Start != AddAccountStart.FullForm && Page is AddPage.Form or AddPage.Email;
    public bool ShowFormHint => IsForm && FormHint.Length > 0;
    public bool ShowSubHeading => SubHeading.Length > 0;
    /// <summary>Sign in again for a Google or Microsoft account goes straight to the browser (design CN1).</summary>
    public bool StartsWithSignIn => _reauth is { Auth: AuthMethod.OAuth2, Kind: AccountKind.Gmail or AccountKind.Microsoft };

    public List<StartLine> StartButtons => SignInFirst.Buttons.Select(b => new StartLine(b.Choice, b.Letter, b.Title,
        b.SignsIn && string.IsNullOrWhiteSpace(E.OAuth.ConfigFor(SignInFirst.KindOf(b.Choice))?.ClientId) ? SignInFirst.NeedsSetUp : b.Detail)).ToList();
    public string AppPasswordLinkText => SignInFirst.AppPasswordLink;
    public string ContinueText => SignInFirst.Continue;
    public string BackText => SignInFirst.BackToStart;
    public string SignedInLine => SignInFirst.SignedInWith(SignInFirst.Provider(_signInKind));
    public string UseAnotherText => SignInFirst.UseAnother;
    public string AddAccountText => SignInFirst.AddAccount;
    public string NameTag => IsDetails && _fetchedName.Length > 0 && DisplayName.Trim() == _fetchedName ? SignInFirst.FromTag(SignInFirst.Provider(_signInKind)) : "";
    public bool ShowNameTag => NameTag.Length > 0;

    private AddPage FirstPage() => IsReauth ? AddPage.Form : Options.Start switch
    {
        AddAccountStart.EmailFirst => AddPage.Email,
        AddAccountStart.FullForm => AddPage.Form,
        _ => AddPage.Start,
    };

    private Choice<AccountChoice> ChoiceOf(AccountChoice c) => Choices.First(x => x.Value == c);

    private void StartPages()
    {
        Page = FirstPage();
        Wait.Cancelled += CancelWaiting;
        Wait.NewLinkWanted += () => _ = RunSignInAsync(_signInKind, _from);
        Wait.AppPasswordWanted += () =>
        {
            if (!_signingIn) { GmailAppPassword(); return; }
            _thenAppPassword = true;
            Cancel();
        };
    }

    partial void OnPageChanged(AddPage value)
    {
        foreach (var p in new[] { nameof(IsStart), nameof(IsEmailPage), nameof(IsForm), nameof(IsWaiting), nameof(IsDetails), nameof(ShowBackToStart), nameof(ShowFormHint),
                     nameof(Heading), nameof(SubHeading), nameof(ShowSubHeading), nameof(SignedInLine), nameof(NameTag), nameof(ShowNameTag) })
            OnPropertyChanged(p);
        Refresh();
    }

    partial void OnFormHintChanged(string value) => OnPropertyChanged(nameof(ShowFormHint));
    partial void OnDisplayNameChanged(string value) { OnPropertyChanged(nameof(NameTag)); OnPropertyChanged(nameof(ShowNameTag)); }

    [RelayCommand] private Task StartGoogle() => StartAsync(StartChoice.Google);
    [RelayCommand] private Task StartMicrosoft() => StartAsync(StartChoice.Microsoft);
    [RelayCommand] private Task StartYahoo() => StartAsync(StartChoice.Yahoo);
    [RelayCommand] private Task StartICloud() => StartAsync(StartChoice.ICloud);
    [RelayCommand] private Task StartOther() => StartAsync(StartChoice.Other);

    /// <summary>A line of the first page: Google and Microsoft open their sign-in page, the rest the password form.</summary>
    public async Task StartAsync(StartChoice choice)
    {
        Error = "";
        if (SignInFirst.Button(choice).SignsIn)
        {
            Email = "";
            await RunSignInAsync(SignInFirst.KindOf(choice), AddPage.Start);
            return;
        }
        UseAppPassword = false;
        Choice = ChoiceOf(AccountChoice.Automatic);
        FormHint = SignInFirst.FormHint(choice);
        Page = AddPage.Form;
    }

    [RelayCommand]
    private void GmailAppPassword()
    {
        Error = "";
        FormHint = "";
        Choice = ChoiceOf(AccountChoice.Google);
        UseAppPassword = true;
        Page = AddPage.Form;
    }

    [RelayCommand]
    private async Task ContinueWithEmail()
    {
        if (!ValidateEmail()) return;
        var kind = SignInFirst.KindOf(Email);
        if (SignInFirst.OpensSignIn(kind)) { await RunSignInAsync(kind, AddPage.Email); return; }
        FormHint = "";
        Choice = ChoiceOf(AccountChoice.Automatic);
        Page = AddPage.Form;
        await FillServersAsync();
    }

    /// <summary>Back, and "Use another account": a sign-in that was not added is dropped.</summary>
    [RelayCommand]
    private void BackToStart()
    {
        if (Busy) return;
        var hadSignIn = _signedIn != null;
        _signedIn = null;
        if (hadSignIn)
        {
            if (DisplayName.Trim() == _fetchedName) DisplayName = "";
            Email = "";
        }
        _fetchedName = "";
        Error = "";
        FormHint = "";
        UseAppPassword = false;
        Choice = ChoiceOf(AccountChoice.Automatic);
        Page = FirstPage();
    }

    private void CancelWaiting()
    {
        if (_signingIn) Cancel();
        else Page = _from;   // the link had run out: nothing is running any more
    }

    private async Task RunSignInAsync(AccountKind kind, AddPage from)
    {
        if (_signingIn) return;
        var cfg = E.OAuth.ConfigFor(kind);
        if (cfg == null || string.IsNullOrWhiteSpace(cfg.ClientId)) { Error = SignInFirst.NotSetUp(kind); return; }
        Error = "";
        Status = "";
        _from = from;
        _signInKind = kind;
        _thenAppPassword = false;
        var typed = from == AddPage.Start ? "" : Email.Trim();
        Wait.Begin(SignInFirst.Provider(kind), kind, offerAppPassword: kind == AccountKind.Gmail && !IsReauth);
        Page = AddPage.Waiting;
        var userCancel = new CancellationTokenSource();
        _userCancel = userCancel;
        OAuthTokens tokens;
        _signingIn = true;
        try
        {
            tokens = await E.OAuth.SignInAsync(cfg, typed.Length > 0 ? typed : null, Wait.Offer, userCancel.Token);
        }
        catch (OperationCanceledException)
        {
            Wait.Stop();
            Page = from;
            if (_thenAppPassword) GmailAppPassword();
            return;
        }
        catch (TimeoutException)
        {
            Wait.RunOut();   // stays on the waiting page: Get a new link, or Cancel
            return;
        }
        catch (Exception ex)
        {
            Wait.Stop();
            Page = from;
            Error = ex is ReauthRequiredException or InvalidOperationException ? SignInFirst.Explain(ex, kind) : Connector.Friendly(ex);
            return;
        }
        finally { _signingIn = false; }
        Wait.Stop();
        await AfterSignInAsync(kind, from, tokens, typed);
    }

    /// <summary>
    /// The browser sign-in from the first page has finished with these tokens: the checks, then the details page (or
    /// the account). The headless tests start here, because they cannot use a browser.
    /// </summary>
    public Task ShowSignedInAsync(AccountKind kind, OAuthTokens tokens)
    {
        _from = AddPage.Start;
        _signInKind = kind;
        return AfterSignInAsync(kind, AddPage.Start, tokens, "");
    }

    private async Task AfterSignInAsync(AccountKind kind, AddPage from, OAuthTokens tokens, string typed)
    {
        var expected = IsReauth ? _reauth!.Email : typed;
        if (SignInFirst.Problem(kind, tokens, expected, E.Accounts.Select(a => a.Email), IsReauth) is { } problem)
        {
            Page = from;
            Error = problem;
            return;
        }
        if (!IsReauth)
        {
            UseAppPassword = false;
            Choice = ChoiceOf(kind == AccountKind.Gmail ? AccountChoice.Google : AccountChoice.Microsoft);
            Email = SignInFirst.EmailOf(tokens, typed);
        }
        _fetchedName = (tokens.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(DisplayName) && _fetchedName.Length > 0) DisplayName = _fetchedName;
        await FillServersAsync();
        _signedIn = tokens;
        // The form was already filled in, and Sign in again has nothing to fill: no details page for those.
        if (IsReauth || from == AddPage.Form)
        {
            Page = AddPage.Form;
            await AddSignedInAsync();
            return;
        }
        Page = AddPage.Details;
        if (Options.AfterSignIn == AfterSignInMode.AddAtOnce) await AddSignedInAsync();
    }

    /// <summary>"Add account" on the details page.</summary>
    [RelayCommand]
    private Task AddSignedIn() => AddSignedInAsync();

    private async Task AddSignedInAsync()
    {
        if (_signedIn is not { } tokens || Busy) return;
        Error = "";
        Busy = true;
        Status = "Checking the mailbox…";
        _cts = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var a = BuildAccount(AuthMethod.OAuth2);
        var added = false;
        try
        {
            E.OAuth.Remember(a.Id, tokens);
            var ct = _cts.Token;
            var err = await Task.Run(() => E.Connector.TestAsync(a, null, ct), ct);
            // Cancelled (or the window closed) while the mailbox was checked: nothing is added or changed.
            if (ct.IsCancellationRequested) throw new OperationCanceledException(ct);
            if (err != null) { Error = err; return; }
            if (IsReauth) E.UpdateAccount(a, null, tokens);
            else E.AddAccount(a, null, tokens);
            added = true;
            _signedIn = null;
            Done?.Invoke();
        }
        catch (OperationCanceledException) { Error = "Cancelled or timed out."; }
        catch (Exception ex) { Error = ex is ReauthRequiredException or InvalidOperationException or TimeoutException ? ex.Message : Connector.Friendly(ex); }
        finally
        {
            if (!added && !IsReauth) E.OAuth.Forget(a.Id);
            Busy = false;
            Status = "";
        }
    }
}
