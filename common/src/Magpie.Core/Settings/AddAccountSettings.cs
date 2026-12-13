namespace Magpie.Core.Settings;

/// <summary>Design SI1: the page Add account opens on.</summary>
public enum AddAccountStart
{
    /// <summary>Sign-in buttons for Google and Microsoft, the other kinds of mailbox below.</summary>
    Buttons,
    /// <summary>One box for the address; Magpie reads it and goes on.</summary>
    EmailFirst,
    /// <summary>The whole form, as before 27.0.0.</summary>
    FullForm,
}

/// <summary>Design SI2: where the sign-in page is opened.</summary>
public enum SignInBrowserMode
{
    Usual,
    /// <summary>Nothing opens until a browser is picked on the waiting page.</summary>
    Ask,
    /// <summary>Always <see cref="AddAccountSettings.BrowserPath"/>.</summary>
    Chosen,
    /// <summary>Nothing opens; the link is shown.</summary>
    LinkOnly,
}

/// <summary>Design SI2: is the sign-in link on the waiting page from the start.</summary>
public enum SignInLinkMode { Always, WhenAsked }

/// <summary>Design SI3: what follows a browser sign-in that worked.</summary>
public enum AfterSignInMode
{
    /// <summary>The details page, with what the sign-in told Magpie already filled in.</summary>
    Details,
    AddAtOnce,
}

/// <summary>Design OP4: the other options of adding an account (Settings → Accounts → Adding an account).</summary>
public sealed class AddAccountSettings
{
    public AddAccountStart Start { get; set; } = AddAccountStart.Buttons;
    public SignInBrowserMode Browser { get; set; } = SignInBrowserMode.Usual;
    /// <summary>The program of <see cref="SignInBrowserMode.Chosen"/>: an .exe on Windows, an .app on the Mac.</summary>
    public string BrowserPath { get; set; } = "";
    public string BrowserName { get; set; } = "";
    public SignInLinkMode Link { get; set; } = SignInLinkMode.Always;
    public AfterSignInMode AfterSignIn { get; set; } = AfterSignInMode.Details;

    public void Normalise()
    {
        if (!Enum.IsDefined(Start)) Start = AddAccountStart.Buttons;
        if (!Enum.IsDefined(Browser)) Browser = SignInBrowserMode.Usual;
        if (!Enum.IsDefined(Link)) Link = SignInLinkMode.Always;
        if (!Enum.IsDefined(AfterSignIn)) AfterSignIn = AfterSignInMode.Details;
        BrowserPath = (BrowserPath ?? "").Trim();
        BrowserName = (BrowserName ?? "").Trim();
        // "A browser I choose" with no browser is the usual one.
        if (Browser == SignInBrowserMode.Chosen && BrowserPath.Length == 0) Browser = SignInBrowserMode.Usual;
    }

    public AddAccountSettings Clone() => (AddAccountSettings)MemberwiseClone();
}
