using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Auth;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>The pages of the Add account window (designs SI1–SI3).</summary>
public enum AddPage
{
    /// <summary>The sign-in buttons (SI1 A).</summary>
    Start,
    /// <summary>One box for the address (SI1 B).</summary>
    Email,
    /// <summary>The whole form: the password kinds, SI1 C, and Sign in again for a password account.</summary>
    Form,
    /// <summary>A sign-in is being finished in a browser (SI2).</summary>
    Waiting,
    /// <summary>The sign-in worked; the details are filled in (SI3).</summary>
    Details,
}

/// <summary>One line of the first page; its second line says "Needs set-up" when this copy has no sign-in app for it.</summary>
public sealed record StartLine(StartChoice Choice, string Letter, string Title, string Detail);

/// <summary>
/// Designs SI1–SI4: Add account starts with the sign-in, shows the link while the browser is used, and comes back
/// with the address and the name already filled. The words, the checks after a sign-in and the choice of browser
/// are Core's (<see cref="SignInFirst"/>); this file is the order of the pages.
/// </summary>
public partial class AddAccountViewModel
{
    private AddAccountSettings Options => _e.Config.AddAccount ??= new();
    /// <summary>The page a sign-in was started from, and goes back to when it is cancelled or fails.</summary>
    private AddPage _from = AddPage.Start;
    private AccountKind _signInKind = AccountKind.Gmail;
    /// <summary>A finished sign-in waiting on the details page. Nothing of it is saved until the account is added.</summary>
    private OAuthTokens? _signedIn;
    private string _fetchedName = "";
    private bool _signingIn;
    private bool _thenAppPassword;

    [ObservableProperty] private AddPage _page;
    /// <summary>The line above the form for Yahoo and iCloud (they need a special password).</summary>
    [ObservableProperty] private string _formHint = "";

    public SignInWait Wait { get; } = new();
    /// <summary>The address of an account added without the details page (the option "add at once"), for the toast.</summary>
    public string? AddedAtOnce { get; private set; }

    public bool IsStart => Page == AddPage.Start;
    public bool IsEmailPage => Page == AddPage.Email;
    public bool IsForm => Page == AddPage.Form;
    public bool IsWaiting => Page == AddPage.Waiting;
    public bool IsDetails => Page == AddPage.Details;
    public bool ShowRestore => !IsReauth && Page is AddPage.Start or AddPage.Email or AddPage.Form;
    /// <summary>Name, the optional details and the download choices: on the form of a new account and on the details page.</summary>
    public bool ShowDetailFields => IsDetails || (IsForm && !IsReauth);
    public bool ShowAccountType => IsForm && !IsReauth;
    public bool ShowBackToStart => !IsReauth && Options.Start != AddAccountStart.FullForm && Page is AddPage.Form or AddPage.Email;
    public bool ShowFormHint => IsForm && FormHint.Length > 0;
    /// <summary>Sign in again for a Google or Microsoft account goes straight to the browser (design CN1).</summary>
    public bool StartsWithSignIn => _reauth is { Auth: AuthMethod.OAuth2, Kind: AccountKind.Gmail or AccountKind.Microsoft };

    public List<StartLine> StartButtons => SignInFirst.Buttons.Select(b => new StartLine(b.Choice, b.Letter, b.Title,
        b.SignsIn && string.IsNullOrWhiteSpace(_e.OAuth.ConfigFor(SignInFirst.KindOf(b.Choice))?.ClientId) ? SignInFirst.NeedsSetUp : b.Detail)).ToList();
    public string AppPasswordLinkText => SignInFirst.AppPasswordLink;
    public string ContinueText => SignInFirst.Continue;
    public string BackText => SignInFirst.BackToStart;
    public string SignedInLine => SignInFirst.SignedInWith(SignInFirst.Provider(_signInKind));
    public string UseAnotherText => SignInFirst.UseAnother;
    public string AddAccountText => SignInFirst.AddAccount;
    /// <summary>"from Google" beside the name, while it is still the name the sign-in gave.</summary>
    public string NameTag => IsDetails && _fetchedName.Length > 0 && DisplayName.Trim() == _fetchedName ? SignInFirst.FromTag(SignInFirst.Provider(_signInKind)) : "";

    private AddPage FirstPage() => IsReauth ? AddPage.Form : Options.Start switch
    {
        AddAccountStart.EmailFirst => AddPage.Email,
        AddAccountStart.FullForm => AddPage.Form,
        _ => AddPage.Start,
    };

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
        foreach (var p in new[] { nameof(IsStart), nameof(IsEmailPage), nameof(IsForm), nameof(IsWaiting), nameof(IsDetails), nameof(ShowRestore), nameof(ShowDetailFields),
                     nameof(ShowAccountType), nameof(ShowBackToStart), nameof(ShowFormHint), nameof(Heading), nameof(SubHeading), nameof(SignedInLine), nameof(NameTag) })
            OnPropertyChanged(p);
        Refresh();
    }

    partial void OnFormHintChanged(string value) => OnPropertyChanged(nameof(ShowFormHint));
    partial void OnDisplayNameChanged(string value) => OnPropertyChanged(nameof(NameTag));

    /// <summary>A line of the first page: Google and Microsoft open their sign-in page, the rest the password form.</summary>
    [RelayCommand]
    private async Task Start(object? line)
    {
        if (line is not StartChoice choice) return;
        Error = "";
        if (SignInFirst.Button(choice).SignsIn)
        {
            Email = "";
            await RunSignInAsync(SignInFirst.KindOf(choice), AddPage.Start);
            return;
        }
        UseAppPassword = false;
        Choice = AccountChoice.Automatic;
        FormHint = SignInFirst.FormHint(choice);
        Page = AddPage.Form;
    }

    [RelayCommand]
    private void GmailAppPassword()
    {
        Error = "";
        FormHint = "";
        Choice = AccountChoice.Google;
        UseAppPassword = true;
        Page = AddPage.Form;
    }

    /// <summary>The "email address first" page: Gmail and Outlook go to their sign-in page, anything else to the form.</summary>
    [RelayCommand]
    private async Task ContinueWithEmail()
    {
        if (!ValidateEmail()) return;
        var kind = SignInFirst.KindOf(Email);
        if (SignInFirst.OpensSignIn(kind)) { await RunSignInAsync(kind, AddPage.Email); return; }
        FormHint = "";
        Choice = AccountChoice.Automatic;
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
        Choice = AccountChoice.Automatic;
        Page = FirstPage();
    }

    private void CancelWaiting()
    {
        if (_signingIn) Cancel();
        else Page = _from;   // the link had run out: nothing is running any more
    }

    /// <summary>The browser sign-in: the waiting page with the link, then the checks, then the details page or the account.</summary>
    private async Task RunSignInAsync(AccountKind kind, AddPage from)
    {
        if (_signingIn) return;
        var cfg = _e.OAuth.ConfigFor(kind);
        if (cfg == null || string.IsNullOrWhiteSpace(cfg.ClientId)) { Error = SignInFirst.NotSetUp(kind); return; }
        Error = "";
        Status = "";
        _from = from;
        _signInKind = kind;
        _thenAppPassword = false;
        var typed = from == AddPage.Start ? "" : Email.Trim();
        Wait.Begin(SignInFirst.Provider(kind), kind, offerAppPassword: kind == AccountKind.Gmail && !IsReauth);
        Page = AddPage.Waiting;
        // A little longer than the link itself, so that "the link has run out" is said by the sign-in, not by this limit.
        _cts = new CancellationTokenSource(SignInFirst.Lifetime + TimeSpan.FromMinutes(1));
        _userCancel = new CancellationTokenSource();
        var userCancel = _userCancel;
        OAuthTokens tokens;
        _signingIn = true;
        try
        {
            using var both = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token, userCancel.Token);
            tokens = await _e.WithProfileOperationAsync(ct => _e.OAuth.SignInAsync(cfg, typed.Length > 0 ? typed : null, Wait.Offer, ct), both.Token);
        }
        catch (OperationCanceledException) when (userCancel.IsCancellationRequested)
        {
            Wait.Stop();
            Page = from;
            if (_thenAppPassword) GmailAppPassword();
            return;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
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
        if (_e.IsStoppedForVersionChange || AppServices.Updates?.IsProfileFrozen == true) { Page = from; return; }
        await AfterSignInAsync(kind, from, tokens, typed);
    }

    /// <summary>
    /// The browser sign-in from the first page has finished with these tokens: the checks, then the details page (or
    /// the account). The UI smoke test starts here, because it cannot use a browser.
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
        if (SignInFirst.Problem(kind, tokens, expected, _e.Accounts.Select(a => a.Email), IsReauth) is { } problem)
        {
            Page = from;
            Error = problem;
            return;
        }
        if (!IsReauth)
        {
            UseAppPassword = false;
            Choice = kind == AccountKind.Gmail ? AccountChoice.Google : AccountChoice.Microsoft;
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
            await AddSignedInAsync(announce: false);
            return;
        }
        Page = AddPage.Details;
        if (Options.AfterSignIn == AfterSignInMode.AddAtOnce) await AddSignedInAsync(announce: true);
    }

    /// <summary>"Add account" on the details page.</summary>
    [RelayCommand]
    private Task AddSignedIn() => AddSignedInAsync(announce: false);

    private async Task AddSignedInAsync(bool announce)
    {
        if (_signedIn is not { } tokens || Busy) return;
        Error = "";
        Busy = true;
        Status = "Checking the mailbox…";
        _cts = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        _userCancel = new CancellationTokenSource();
        Account? remembered = null;
        try
        {
            await _e.WithProfileOperationAsync(async ct =>
            {
                if (_e.IsStoppedForVersionChange || AppServices.Updates?.IsProfileFrozen == true) return;
                var a = BuildAccount(AuthMethod.OAuth2);
                _e.OAuth.Remember(a.Id, tokens);
                remembered = a;
                var err = await Task.Run(() => _e.Connector.TestAsync(a, null, ct), ct);
                ct.ThrowIfCancellationRequested();
                if (err != null) { Error = err; return; }
                if (IsReauth) _e.UpdateAccount(a, null, tokens);
                else if (!await TryCopyAsync(a, null, tokens)) _e.AddAccount(a, null, tokens);
                remembered = null;
                _signedIn = null;
                AddedAtOnce = announce ? a.Email : null;
                Done?.Invoke();
            }, _cts.Token);
        }
        catch (OperationCanceledException) { Error = "Cancelled or timed out."; }
        catch (Exception ex) { Error = ex is ReauthRequiredException or InvalidOperationException or TimeoutException ? ex.Message : Connector.Friendly(ex); }
        finally
        {
            // Not added (cancelled, the check failed, or an error): its tokens don't stay behind under an id nobody uses.
            if (remembered != null && !IsReauth && _e.AccountById(remembered.Id) == null)
            {
                _e.OAuth.Forget(remembered.Id);
                _e.Vault.RemovePrefix($"account:{remembered.Id}:");   // the saved refresh token too
            }
            Busy = false;
            Status = "";
        }
    }
}
