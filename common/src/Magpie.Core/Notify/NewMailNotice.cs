using System.Security;
using System.Text;
using Magpie.Core.Models;

namespace Magpie.Core.Notify;

/// <summary>Design NB1 (queue 55): which buttons a new-mail notification has. <c>None</c> = the balloon of before.</summary>
public enum NotifyButtons { ArchiveDeleteReply, MarkReadArchiveDelete, None }

/// <summary>What a press on a notification asks for. <c>Open</c> and <c>OpenInbox</c> are a click on the notification itself.</summary>
public enum NoticeAction { Open, Archive, Delete, Reply, MarkRead, OpenInbox, MarkAllRead }

/// <summary>One notification: a single email, or a summary of several.</summary>
public sealed record Notice(bool Summary, string Title, IReadOnlyList<string> Lines, string AccountLine,
    IReadOnlyList<NoticeAction> Buttons, IReadOnlyList<MessageRow> Rows, bool Sound);

/// <summary>Design NB1: every word of the notifications and of their setting.</summary>
public static class NoticeText
{
    public const string AppName = "Magpie";
    public const string Archive = "Archive";
    public const string Delete = "Delete";
    public const string Reply = "Reply";
    public const string MarkRead = "Mark read";
    public const string OpenMagpie = "Open Magpie";
    public const string MarkAllRead = "Mark all read";
    public const string TestTitle = "Anita Rao (test)";
    public const string TestLine = "Lunch on Friday? — this is how a new email is announced.";
    public const string TestNote = "That was the test notification. Nothing was changed.";
    public const string NotInInbox = "That email is no longer in the Inbox.";
    public const string AccountGone = "This account is no longer in Magpie.";
    public const string WindowsOff = "Windows is set to show no notifications from Magpie. Change it in Windows Settings → System → Notifications.";
    public const string SettingName = "Buttons on the notification";
    public const string SettingHelp = "Act on a new email from its notification, without opening Magpie. Delete moves it to Trash.";
    public const string Command = "Notification settings";
    public const string CommandDetail = "Choose the buttons on a new-mail notification";
    public const int MaxPreview = 140;

    /// <summary>The choices of the setting, in the order of <see cref="NotifyButtons"/>.</summary>
    public static readonly string[] Choices = { "Archive · Delete · Reply", "Mark read · Archive · Delete", "No buttons (as before)" };

    public static string Of(NoticeAction action) => action switch
    {
        NoticeAction.Archive => Archive, NoticeAction.Delete => Delete, NoticeAction.Reply => Reply,
        NoticeAction.MarkRead => MarkRead, NoticeAction.MarkAllRead => MarkAllRead, _ => OpenMagpie,
    };

    public static string SummaryTitle(int count) => count + " new emails";
    public static string SummaryLine(MessageRow row) => row.Sender + ": " + row.Subject;

    /// <summary>"Couldn't archive "Lunch on Friday?"" — said in Magpie when a press could not be done.</summary>
    public static string CouldNot(NoticeAction action, string subject) =>
        "Couldn't " + (action switch { NoticeAction.Archive => "archive", NoticeAction.Delete => "delete", NoticeAction.MarkRead or NoticeAction.MarkAllRead => "mark as read", NoticeAction.Reply => "reply to", _ => "open" })
        + " \"" + subject + "\"";

    /// <summary>The first words of an email, on one line and not longer than a notification shows.</summary>
    public static string Preview(string text)
    {
        var one = string.Join(" ", (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return one.Length <= MaxPreview ? one : one[..(MaxPreview - 1)].TrimEnd() + "…";
    }
}

/// <summary>Design NB1: which notifications a round of new mail gives.</summary>
public static class NoticePlan
{
    /// <summary>Up to this many emails get a notification each; more get one summary.</summary>
    public const int MaxSingles = 3;

    /// <summary>The buttons of one email's notification. Delete is left out where it would delete for good (no Trash folder).</summary>
    public static IReadOnlyList<NoticeAction> ButtonsFor(NotifyButtons buttons, bool hasTrash)
    {
        var list = buttons switch
        {
            NotifyButtons.ArchiveDeleteReply => new List<NoticeAction> { NoticeAction.Archive, NoticeAction.Delete, NoticeAction.Reply },
            NotifyButtons.MarkReadArchiveDelete => new List<NoticeAction> { NoticeAction.MarkRead, NoticeAction.Archive, NoticeAction.Delete },
            _ => new List<NoticeAction>(),
        };
        if (!hasTrash) list.Remove(NoticeAction.Delete);
        return list;
    }

    /// <summary>
    /// The notifications for <paramref name="rows"/>, in the order to show them: the oldest first, so the newest
    /// ends on top. <paramref name="accountLine"/> gives the address shown with two or more accounts ("" = none).
    /// </summary>
    public static IReadOnlyList<Notice> For(IReadOnlyList<MessageRow> rows, NotifyButtons buttons, bool sound,
        Func<string, bool> hasTrash, Func<string, string> accountLine)
    {
        var list = new List<Notice>();
        if (rows.Count == 0 || buttons == NotifyButtons.None) return list;
        var newestFirst = rows.OrderByDescending(r => r.Date).ToList();
        if (newestFirst.Count > MaxSingles)
        {
            list.Add(new Notice(true, NoticeText.SummaryTitle(newestFirst.Count), newestFirst.Take(3).Select(NoticeText.SummaryLine).ToList(), "",
                new[] { NoticeAction.OpenInbox, NoticeAction.MarkAllRead }, newestFirst, sound));
            return list;
        }
        for (var i = newestFirst.Count - 1; i >= 0; i--)
        {
            var r = newestFirst[i];
            var lines = new List<string> { r.Subject };
            var preview = NoticeText.Preview(r.Preview);
            if (preview.Length > 0) lines.Add(preview);
            // One sound for a round of mail: the last one shown, which ends on top.
            list.Add(new Notice(false, r.Sender, lines, accountLine(r.AccountId) ?? "", ButtonsFor(buttons, hasTrash(r.AccountId)), new[] { r }, sound && i == 0));
        }
        return list;
    }

    /// <summary>The sample of Settings → Send a test notification, with the buttons chosen on that page.</summary>
    public static Notice Test(NotifyButtons buttons, bool sound) =>
        new(false, NoticeText.TestTitle, new[] { NoticeText.TestLine }, "", ButtonsFor(buttons, hasTrash: true), Array.Empty<MessageRow>(), sound);
}

/// <summary>Design NB1: the text Magpie hands to Windows for one notification. A plain string, so it is tested in Core.</summary>
public static class NoticeXml
{
    public static string Build(Notice notice, string code)
    {
        var sb = new StringBuilder();
        sb.Append("<toast activationType=\"protocol\" launch=\"").Append(Esc(NoticeLink.Make(code, notice.Summary ? NoticeAction.OpenInbox : NoticeAction.Open))).Append("\">");
        sb.Append("<visual><binding template=\"ToastGeneric\">");
        sb.Append("<text>").Append(Esc(notice.Title)).Append("</text>");
        foreach (var line in notice.Lines) sb.Append("<text>").Append(Esc(line)).Append("</text>");
        if (notice.AccountLine.Length > 0) sb.Append("<text placement=\"attribution\">").Append(Esc(notice.AccountLine)).Append("</text>");
        sb.Append("</binding></visual>");
        if (notice.Buttons.Count > 0)
        {
            sb.Append("<actions>");
            foreach (var b in notice.Buttons)
                sb.Append("<action activationType=\"protocol\" content=\"").Append(Esc(NoticeText.Of(b))).Append("\" arguments=\"").Append(Esc(NoticeLink.Make(code, b))).Append("\"/>");
            sb.Append("</actions>");
        }
        sb.Append(notice.Sound ? "<audio src=\"ms-winsoundevent:Notification.Mail\"/>" : "<audio silent=\"true\"/>");
        sb.Append("</toast>");
        return sb.ToString();
    }

    /// <summary>Safe inside XML text and attributes; characters XML does not allow are left out.</summary>
    internal static string Esc(string text)
    {
        text ??= "";
        var clean = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '\t' || ch == '\n' || ch == '\r') clean.Append(' ');
            // A pair (an emoji, a rarer letter of a name) is one character and stays; half a pair is left out.
            else if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) clean.Append(ch).Append(text[++i]);
            else if (ch >= ' ' && ch != '\uFFFE' && ch != '\uFFFF' && !char.IsSurrogate(ch)) clean.Append(ch);
        }
        return SecurityElement.Escape(clean.ToString()) ?? "";
    }
}
