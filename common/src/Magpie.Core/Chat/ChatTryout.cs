using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Magpie.Core.Chat;

/// <summary>One chat site the try-out offers.</summary>
public sealed record ChatSite(string Id, string Name, string Url)
{
    public override string ToString() => Name;
}

/// <summary>
/// Design CH1 (queue 67, issue 76), the first step of option A: a try-out window that shows Teams or Google Chat inside
/// Magpie, to see on a real PC whether the site lets you sign in there. The pane itself is not built. This class holds
/// the words and the rules that need no window: the sites, what may open, the number of unread chats a page title
/// carries, and the Teams address that starts a chat with one person.
/// </summary>
public static partial class ChatTryout
{
    public const string Title = "Chat try-out — Magpie";
    public const string Heading = "Chat try-out";
    public const string PaletteTitle = "Chat try-out";
    public const string PaletteDetail = "Shows Teams or Google Chat inside Magpie, to see whether the site lets you sign in here. First step of the chat pane; the pane is not built.";
    public const string PaletteAliases = "chat teams google chat pane try test sign in message";

    /// <summary>The folder, beside the reader's own, where the try-out keeps its sign-in. Nothing else uses it.</summary>
    public const string FolderName = "ChatTryout";

    public const string Intro =
        "This window shows Teams or Google Chat inside Magpie, to find out whether the site lets you sign in here. "
        + "It is the first step of the chat pane: the pane itself is not built yet. "
        + "Magpie does not read, store or send your chat messages. It reads only the site's name and the page's title.";

    public const string StepsHead = "What to try";

    public static IReadOnlyList<string> Steps { get; } = new[]
    {
        "Choose the chat you use and press Open. Sign in on the site's own page.",
        "If the site refuses the sign-in, that is the answer for that site. Note what it says.",
        "Signed in? Close this window, open it again (Ctrl+K, then Chat try-out) and see whether you are still signed in.",
        "With an unread chat waiting, look at the Title line: does it carry the number of unread chats?",
        "Tick Show at the pane's width to see the site as narrow as the chat pane would be.",
        "Teams only: type a colleague's email address and press Start a chat, to see whether Teams opens a chat with that person.",
        "Press Copy the notes and send them with what you saw.",
    };

    /// <summary>The width of the chat pane in the design (CH1, 3.1).</summary>
    public const int PaneWidth = 330;
    public const string PaneWidthLabel = "Show at the pane's width (330)";
    public const string PaneWidthTip = "Shows the site as narrow as the chat pane of the design would be";

    public const string Open = "Open";
    public const string SiteLabel = "Chat site";
    public const string AddressLabel = "Email address of the person to chat with in Teams";
    public const string AddressHint = "A colleague's email address";
    public const string StartChat = "Start a chat";
    public const string StartChatTip = "Teams only: opens Teams on a chat with this address";
    public const string BadAddress = "Type one email address, for example name@company.com.";
    public const string CopyNotes = "Copy the notes";
    public const string CopyNotesTip = "Copies what this window noted: site names, page titles and what the page asked for. Nothing from inside a page.";
    public const string Copied = "Copied. Read the notes before you send them: a page title can name a chat or a person.";
    public const string NotCopied = "The notes could not be copied. Try again.";
    public const string Clear = "Sign out of chat and clear what it stored";
    public const string ClearTip = "Removes the sign-in and everything else this window stored on this PC";
    public const string ClearAsk = "Sign out of chat in this window and remove everything it stored on this PC? Your mail and your browser are not touched.";
    public const string Cleared = "Signed out. What this window stored is removed.";
    public const string NotCleared = "What this window stored could not be removed. Close the window and try again.";
    public const string Close = "Close";
    public const string NoRuntime = "The web part of Windows (WebView2) is missing on this PC, so the try-out cannot show a chat site.";
    public const string NotStarted = "The try-out could not start its web part. Close the window and open it again.";
    public const string Waiting = "Choose a chat site and press Open.";
    public const string NoTitle = "(no title yet)";
    public const string NoSite = "(no site open)";

    /// <summary>The chat sites the try-out opens. Teams has one address for work or school accounts and one for personal ones.</summary>
    public static IReadOnlyList<ChatSite> Sites { get; } = new[]
    {
        new ChatSite("teams-work", "Teams (work or school account)", "https://teams.microsoft.com/"),
        new ChatSite("teams-personal", "Teams (personal account)", "https://teams.live.com/"),
        new ChatSite("google-chat", "Google Chat", "https://mail.google.com/chat/"),
    };

    /// <summary>
    /// What the try-out window may load: pages over https, and the empty page. A sign-in can pass through the site of
    /// an organisation, so the site is not limited to a list; everything that is not https is refused.
    /// </summary>
    public static bool MayOpen(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri)) return false;
        if (string.Equals(uri, "about:blank", StringComparison.OrdinalIgnoreCase)) return true;
        return Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && u.Host.Length > 0;
    }

    /// <summary>The site's name in an address ("teams.microsoft.com"), or "" when there is none. Never the rest of the address.</summary>
    public static string Host(string? uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
            ? u.Host.ToLowerInvariant() : "";

    /// <summary>
    /// A page title as it may be shown and noted. A page without a title of its own gets its address as the title, and a
    /// sign-in address can carry secrets: anything that looks like an address becomes "" (no title).
    /// </summary>
    public static string CleanTitle(string? title)
    {
        var t = title?.Trim() ?? "";
        if (t.Length == 0 || t.Equals("about:blank", StringComparison.OrdinalIgnoreCase) || t.Contains("://", StringComparison.Ordinal)) return "";
        if (!t.Any(char.IsWhiteSpace) && t.IndexOfAny(new[] { '/', '?', '=', '%' }) >= 0) return "";
        return t.Length > 200 ? t[..200] + "…" : t;
    }

    /// <summary>What a page asked leave for, in plain words (the kind is the web part's own name for it).</summary>
    public static string PermissionName(string? kind) => kind switch
    {
        "Microphone" => "the microphone",
        "Camera" => "the camera",
        "Geolocation" => "your location",
        "Notifications" => "leave to show alerts",
        "ClipboardRead" => "leave to read what you copied",
        "MultipleAutomaticDownloads" => "leave to download several files",
        "FileReadWrite" => "leave to read and change files",
        "LocalFonts" => "the list of fonts on this PC",
        "WindowManagement" => "leave to place windows",
        null or "" or "UnknownPermission" => "a permission",
        _ => "a permission (" + kind + ")",
    };

    // 0 to 9 only. "\d" would also take the digits of other scripts, which the number reader below does not read:
    // a title such as "Chat (٣)" then stopped the window with an error instead of showing the title.
    [GeneratedRegex(@"\(([0-9]{1,3})\+?\)")]
    private static partial Regex UnreadNumber();

    /// <summary>
    /// The number of unread chats a page title carries: the first number in round brackets, as in "(3) Chat | Microsoft Teams".
    /// Null when the title has none, or says 0. Whether either site writes this number into its title is what the try-out is for.
    /// </summary>
    public static int? UnreadFromTitle(string? title)
    {
        title = CleanTitle(title);
        if (title.Length == 0) return null;
        var m = UnreadNumber().Match(title);
        if (!m.Success) return null;
        return int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : null;
    }

    [GeneratedRegex(@"^[^\s@<>(),;:""]+@[^\s@<>(),;:""]+\.[^\s@<>(),;:"".]+$")]
    private static partial Regex OneAddress();

    /// <summary>
    /// Teams' own web address that opens a chat with one person, by their work or school sign-in name (usually the email
    /// address). Null when the text is not one email address.
    /// </summary>
    public static string? TeamsChatLink(string? address)
    {
        var a = address?.Trim() ?? "";
        if (a.Length is 0 or > 254 || !OneAddress().IsMatch(a)) return null;
        return "https://teams.microsoft.com/l/chat/0/0?users=" + Uri.EscapeDataString(a);
    }

    public static string SiteLine(string? uri)
    {
        var host = Host(uri);
        return "Site: " + (host.Length > 0 ? host : NoSite);
    }

    public static string TitleLine(string? title) => "Title: " + (CleanTitle(title) is { Length: > 0 } t ? t : NoTitle);

    public static string UnreadLine(string? title) =>
        UnreadFromTitle(title) is { } n
            ? "Unread chats read from the title: " + n.ToString(CultureInfo.InvariantCulture)
            : "Unread chats read from the title: none (the title carries no number in brackets)";
}

/// <summary>
/// What the try-out window noted, for the person to copy and send: site names, page titles and what the page asked the
/// window for. Never the rest of a web address (a sign-in address can carry secrets) and never anything from inside a page.
/// </summary>
public sealed class ChatTryoutNotes
{
    public const int MaxLines = 200;
    private readonly List<string> _lines = new();
    private string _last = "";

    public IReadOnlyList<string> Lines => _lines;

    public void Add(string text, DateTimeOffset? at = null)
    {
        text = OneLine(text);
        if (text.Length == 0 || text == _last) return;
        _last = text;
        _lines.Add((at ?? DateTimeOffset.Now).ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text);
        if (_lines.Count > MaxLines) _lines.RemoveAt(0);
    }

    public void Opened(ChatSite site) => Add("Opened " + site.Name);
    public void ChatLink() => Add("Asked Teams for a chat with one address");
    public void Going(string? uri) { if (ChatTryout.Host(uri) is { Length: > 0 } host) Add("Going to " + host); }
    public void Loaded(string? uri, bool ok, string error, int status)
    {
        var host = ChatTryout.Host(uri);
        if (host.Length == 0) return;
        Add(ok ? host + ": the page loaded" + (status >= 400 ? " (the site answered " + status.ToString(CultureInfo.InvariantCulture) + ")" : "")
               : host + ": the page did not load (" + error + ")");
    }
    public void Titled(string? title)
    {
        title = ChatTryout.CleanTitle(title);
        if (title.Length == 0) return;
        Add("Title: \"" + title + "\" · unread chats read from it: "
            + (ChatTryout.UnreadFromTitle(title)?.ToString(CultureInfo.InvariantCulture) ?? "none"));
    }
    public void Refused(string? uri) => Add("Refused an address that is not https" + (ChatTryout.Host(uri) is { Length: > 0 } host ? " (" + host + ")" : ""));
    public void NewWindow(string? uri, bool opened) =>
        Add("The page asked for a new window" + (ChatTryout.Host(uri) is { Length: > 0 } host ? " (" + host + ")" : "")
            + (opened ? ": opened in this window instead" : ": refused"));
    public void Permission(string? kind) => Add("The page asked for " + ChatTryout.PermissionName(kind) + ": refused");
    public void OtherApp() => Add("The page asked to open another app: refused");
    public void PaneWidth(bool narrow) => Add(narrow ? "Shown at the pane's width (" + ChatTryout.PaneWidth.ToString(CultureInfo.InvariantCulture) + ")" : "Shown at the window's full width");
    public void Download() => Add("The page started a download: stopped (the try-out saves no files)");
    public void Failed(string kind) => Add("The web part stopped (" + kind + ")");
    public void Cleared() => Add("Signed out and cleared what the try-out stored");

    /// <summary>The notes as text: two lines that say what they are, then one line per thing noted.</summary>
    public string Text(string magpieVersion, string webViewVersion)
    {
        var sb = new StringBuilder();
        sb.Append("Magpie chat try-out (design CH1), notes\n");
        sb.Append("Magpie ").Append(magpieVersion.Length > 0 ? magpieVersion : "?").Append(" · WebView2 ").Append(webViewVersion.Length > 0 ? webViewVersion : "?").Append('\n');
        sb.Append("Only site names, page titles and what the page asked this window for. Nothing from inside a page, and no web address beyond the site's name.\n");
        sb.Append("A page title can name a chat or a person: read the notes before you send them.\n\n");
        if (_lines.Count == 0) sb.Append("(nothing noted yet)\n");
        foreach (var line in _lines) sb.Append(line).Append('\n');
        return sb.ToString();
    }

    private static string OneLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var sb = new StringBuilder(text.Length);
        foreach (var c in text) sb.Append(char.IsControl(c) ? ' ' : c);
        var s = sb.ToString().Trim();
        return s.Length > 300 ? s[..300] + "…" : s;
    }
}
