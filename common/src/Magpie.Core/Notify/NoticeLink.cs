using System.Security.Cryptography;

namespace Magpie.Core.Notify;

/// <summary>
/// Design NB1, way A: a button of a notification is a private link that starts Magpie.exe. The link carries only a
/// random one-time code Magpie made for that notification — never an email, a folder or an address — because any
/// program or web page can make such a link.
/// </summary>
public static class NoticeLink
{
    public const string Scheme = "magpie-mail";
    /// <summary>The code of Settings → Send a test notification: a press changes nothing.</summary>
    public const string TestCode = "test";

    private static readonly (NoticeAction Action, string Name)[] Names =
    {
        (NoticeAction.Open, "open"), (NoticeAction.Archive, "archive"), (NoticeAction.Delete, "delete"), (NoticeAction.Reply, "reply"),
        (NoticeAction.MarkRead, "read"), (NoticeAction.OpenInbox, "inbox"), (NoticeAction.MarkAllRead, "allread"),
    };

    public static string NewCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    public static string Make(string code, NoticeAction action) => Scheme + ":" + Names.First(n => n.Action == action).Name + "/" + code;

    /// <summary>Reads a link as Windows hands it to Magpie.exe. Null for anything that is not exactly one of Magpie's.</summary>
    public static (string Code, NoticeAction Action)? TryParse(string? argument)
    {
        var text = (argument ?? "").Trim().Trim('"');
        if (!text.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase)) return null;
        var rest = text[(Scheme.Length + 1)..].TrimStart('/').TrimEnd('/');
        var parts = rest.Split('/');
        if (parts.Length != 2) return null;
        var name = Names.Where(n => string.Equals(n.Name, parts[0], StringComparison.OrdinalIgnoreCase)).ToList();
        if (name.Count != 1) return null;
        var code = parts[1].ToLowerInvariant();
        var ok = code == TestCode || (code.Length == 32 && code.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'));
        return ok ? (code, name[0].Action) : null;
    }

    public static (string Code, NoticeAction Action)? In(IEnumerable<string> args) =>
        args.Select(TryParse).FirstOrDefault(l => l != null);

    /// <summary>Archive, Delete and Mark read never show a window: a start for one of them is as quiet as a start with Windows.</summary>
    public static bool IsQuiet(IEnumerable<string> args) =>
        In(args) is { } link && link.Action is NoticeAction.Archive or NoticeAction.Delete or NoticeAction.MarkRead or NoticeAction.MarkAllRead;
}
