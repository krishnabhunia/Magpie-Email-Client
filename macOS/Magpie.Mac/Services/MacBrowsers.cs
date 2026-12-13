using Magpie.Core.Auth;

namespace Magpie.Mac.Services;

/// <summary>
/// Design SI2 on the Mac: the browsers in the Applications folders (the Open in ▾ list of the sign-in waiting page)
/// and opening a sign-in link in one of them. Which app is the Mac's usual browser is not read: that one is opened
/// with a plain <c>open</c>, as before.
/// </summary>
public static class MacBrowsers
{
    private static readonly (string Name, string App)[] Known =
    {
        ("Safari", "Safari.app"), ("Google Chrome", "Google Chrome.app"), ("Firefox", "Firefox.app"), ("Microsoft Edge", "Microsoft Edge.app"),
        ("Brave", "Brave Browser.app"), ("Arc", "Arc.app"), ("Opera", "Opera.app"), ("Vivaldi", "Vivaldi.app"), ("DuckDuckGo", "DuckDuckGo.app"),
    };

    /// <summary>Is this app there: replaced by the tests.</summary>
    public static Func<string, bool> Exists { get; set; } = Directory.Exists;

    public static IReadOnlyList<BrowserInfo> Installed()
    {
        var folders = new[] { "/Applications", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications") };
        var found = new List<(string Name, string Path)>();
        foreach (var (name, app) in Known)
            foreach (var folder in folders)
            {
                var path = Path.Combine(folder, app);
                if (Exists(path)) found.Add((name, path));
            }
        return SignInFirst.BrowserList(found, null);
    }

    /// <summary>Starts the browser: null = the usual one. The tests replace it, so no browser is started there.</summary>
    public static Func<string, BrowserInfo?, bool> Opener { get; set; } = Start;

    /// <summary>Opens a sign-in link (https only); false when that app could not be asked to.</summary>
    public static bool Open(string url, BrowserInfo? browser) => SignInFirst.IsSignInLink(url) && Opener(url, browser);

    private static bool Start(string url, BrowserInfo? browser)
    {
        if (browser != null) return Shell.OpenWebIn(browser.Path, url);
        Shell.OpenWeb(url);
        return true;
    }
}
