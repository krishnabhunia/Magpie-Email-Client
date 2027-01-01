using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.Core.Notify;

public enum NoticeDo { Nothing, Open, OpenInbox, Reply, Archive, Trash, MarkRead, MarkAllRead }

/// <summary>What a press comes to. <see cref="Say"/> is shown in Magpie only when its window is open.</summary>
public sealed record NoticeOutcome(NoticeDo Do, string AccountId = "", string ThreadKey = "", IReadOnlyList<long>? Folders = null,
    string Say = "", IReadOnlyList<NoticeTarget>? Targets = null, string Subject = "", string MessageId = "");

/// <summary>
/// Design NB1: the rules between a pressed button and the engine. A code works once and for three days. Archive and
/// Delete only ever get the account's Inbox folder — never Trash or Spam, where Delete would be for good.
/// </summary>
public static class NoticeActions
{
    /// <summary>
    /// The email Reply answers: the one the notification was about — its copy in the Inbox. Later emails of the same
    /// conversation may have come since; they are not it. Only when that email is no longer in the Inbox is it the
    /// newest one there.
    /// </summary>
    public static MessageRow? ReplyTo(IEnumerable<MessageRow> copies, IReadOnlyCollection<long> inboxFolders, string messageId)
    {
        var inInbox = copies.Where(m => inboxFolders.Contains(m.FolderId)).OrderBy(m => m.Date).ToList();
        var id = Mail.Threading.NormalizeId(messageId);
        return (id.Length == 0 ? null : inInbox.LastOrDefault(m => Mail.Threading.NormalizeId(m.MessageId) == id)) ?? inInbox.LastOrDefault();
    }

    public static NoticeOutcome Resolve(MailStore store, Func<string, Account?> accountById, string code, NoticeAction action, DateTimeOffset? now = null)
    {
        if (code == NoticeLink.TestCode) return new(NoticeDo.Nothing, Say: NoticeText.TestNote);
        var targets = store.TakeNotice(code, now);
        if (targets.Count == 0) return new(NoticeDo.Nothing);   // unknown, used before, or older than three days
        if (action == NoticeAction.OpenInbox) return new(NoticeDo.OpenInbox);
        if (action == NoticeAction.MarkAllRead)
        {
            var unread = targets.Where(t => accountById(t.AccountId) != null && UnreadInInbox(store, t)).ToList();
            return unread.Count == 0 ? new(NoticeDo.Nothing) : new(NoticeDo.MarkAllRead, Targets: unread);
        }
        var target = targets[0];
        if (accountById(target.AccountId) == null) return new(NoticeDo.Nothing, Say: NoticeText.AccountGone);
        var folders = store.GetFolders(target.AccountId);
        var inbox = folders.Where(f => f.Role == FolderRole.Inbox).Select(f => f.Id).ToList();
        var copies = store.GetThreadCopies(target.AccountId, target.ThreadKey);
        var inInbox = copies.Where(m => inbox.Contains(m.FolderId)).ToList();
        var subject = (inInbox.LastOrDefault() ?? copies.LastOrDefault())?.Subject ?? "";
        if (action == NoticeAction.Open)
            return copies.Count == 0 ? new(NoticeDo.Nothing, Say: NoticeText.NotInInbox) : new(NoticeDo.Open, target.AccountId, target.ThreadKey, Subject: subject);
        if (inInbox.Count == 0) return new(NoticeDo.Nothing, Say: NoticeText.NotInInbox);
        return action switch
        {
            NoticeAction.Reply => new(NoticeDo.Reply, target.AccountId, target.ThreadKey, Subject: subject, MessageId: target.MessageId),
            NoticeAction.Archive => new(NoticeDo.Archive, target.AccountId, target.ThreadKey, inbox, Subject: subject),
            // No Trash folder: there Delete would be for good, so the button is not shown and a press does nothing.
            NoticeAction.Delete => folders.Any(f => f.Role == FolderRole.Trash)
                ? new(NoticeDo.Trash, target.AccountId, target.ThreadKey, inbox, Subject: subject) : new(NoticeDo.Nothing),
            NoticeAction.MarkRead => inInbox.Any(m => !m.Flags.HasFlag(MessageFlags.Seen))
                ? new(NoticeDo.MarkRead, target.AccountId, target.ThreadKey, Subject: subject) : new(NoticeDo.Nothing),
            _ => new(NoticeDo.Nothing),
        };
    }

    /// <summary>
    /// Notifications that no longer have anything to act on: their email was read, archived, deleted or moved — in
    /// Magpie, or elsewhere once Magpie has checked for mail — or they are older than Windows keeps one.
    /// </summary>
    public static IReadOnlyList<(string Code, string Tag)> Stale(MailStore store, DateTimeOffset? now = null)
    {
        var cutoff = (now ?? DateTimeOffset.UtcNow).AddDays(-MailStore.NoticeDays);
        return store.OutstandingNotices().GroupBy(t => t.Code)
            .Where(g => g.All(t => t.Made < cutoff || !UnreadInInbox(store, t)))
            .Select(g => (g.Key, g.First().Tag)).ToList();
    }

    private static bool UnreadInInbox(MailStore store, NoticeTarget t)
    {
        var inbox = store.GetFolders(t.AccountId).Where(f => f.Role == FolderRole.Inbox).Select(f => f.Id).ToHashSet();
        // The email the notification was about: another unread email of the same conversation does not keep it alive.
        var id = Mail.Threading.NormalizeId(t.MessageId);
        return store.GetThreadCopies(t.AccountId, t.ThreadKey).Any(m => inbox.Contains(m.FolderId) && !m.Flags.HasFlag(MessageFlags.Seen)
            && (id.Length == 0 || Mail.Threading.NormalizeId(m.MessageId) == id));
    }

    /// <summary>
    /// What "Mark all read" marks: per conversation, only the emails the notification counted. An email that came
    /// into the conversation later was never announced and stays unread. Null = the whole conversation (a notice
    /// kept without a Message-ID).
    /// </summary>
    public static IReadOnlyList<(string AccountId, string ThreadKey, IReadOnlyCollection<string>? MessageIds)> ReadTargets(IEnumerable<NoticeTarget> targets) =>
        targets.GroupBy(t => (t.AccountId, t.ThreadKey)).Select(g =>
        {
            var ids = g.Select(t => Mail.Threading.NormalizeId(t.MessageId)).ToList();
            return (g.Key.AccountId, g.Key.ThreadKey, ids.Any(i => i.Length == 0) ? null : (IReadOnlyCollection<string>?)ids.ToHashSet());
        }).ToList();
}
