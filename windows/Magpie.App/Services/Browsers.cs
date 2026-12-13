using System.Diagnostics;
using System.IO;
using Magpie.Core;
using Magpie.Core.Auth;
using Microsoft.Win32;

namespace Magpie.App.Services;

/// <summary>
/// Design SI2: the browsers on this PC (the Open in ▾ list of the sign-in waiting page) and opening a sign-in link in
/// one of them. Which ones are listed, and which is the usual one, is read from the registry once; the rules for the
/// list are Core's (<see cref="SignInFirst.BrowserList"/>).
/// </summary>
public static class Browsers
{
    private static List<BrowserInfo>? _found;

    public static IReadOnlyList<BrowserInfo> Installed()
    {
        if (_found != null) return _found;
        var found = new List<(string Name, string Path)>();
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            foreach (var path in new[] { @"SOFTWARE\Clients\StartMenuInternet", @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet" })
            {
                try
                {
                    using var list = root.OpenSubKey(path);
                    if (list == null) continue;
                    foreach (var name in list.GetSubKeyNames())
                    {
                        using var browser = list.OpenSubKey(name);
                        using var command = browser?.OpenSubKey(@"shell\open\command");
                        var exe = SignInFirst.ExePath(command?.GetValue(null) as string);
                        if (exe.Length == 0 || !File.Exists(exe)) continue;
                        found.Add((browser?.GetValue(null) as string ?? name, exe));
                    }
                }
                catch (Exception ex) { Log.Warn("reading the browser list failed: " + ex.Message); }
            }
        return _found = SignInFirst.BrowserList(found, UsualExe());
    }

    /// <summary>The program Windows opens https links with.</summary>
    private static string UsualExe()
    {
        try
        {
            using var choice = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice");
            if (choice?.GetValue("ProgId") is not string progId || progId.Length == 0) return "";
            using var command = Registry.ClassesRoot.OpenSubKey(progId + @"\shell\open\command");
            return SignInFirst.ExePath(command?.GetValue(null) as string);
        }
        catch { return ""; }
    }

    /// <summary>Starts the browser: null = the usual one. The UI smoke test replaces it, so no browser is started there.</summary>
    public static Func<string, BrowserInfo?, bool> Opener { get; set; } = Start;

    /// <summary>Opens a sign-in link (https only) in one browser; false when that program could not be started.</summary>
    public static bool Open(string url, BrowserInfo? browser) => SignInFirst.IsSignInLink(url) && Opener(url, browser);

    private static bool Start(string url, BrowserInfo? browser)
    {
        try
        {
            if (browser == null)
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
                return true;
            }
            // The link is one argument of its own: nothing in it is read as an option of the program.
            var start = new ProcessStartInfo(browser.Path) { UseShellExecute = false };
            start.ArgumentList.Add(url);
            Process.Start(start)?.Dispose();
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn("opening the sign-in page in " + (browser?.Name ?? "the usual browser") + " failed: " + ex.Message);
            return false;
        }
    }
}
