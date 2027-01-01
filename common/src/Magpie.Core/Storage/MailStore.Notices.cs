using Magpie.Core.Models;

namespace Magpie.Core.Storage;

/// <summary>Design NB1: one email a notification stands for. A summary has several under one code.</summary>
public sealed record NoticeTarget(string Code, string AccountId, string ThreadKey, string MessageId, string Tag, DateTimeOffset Made);

public sealed partial class MailStore
{
    /// <summary>Windows keeps a notification at most three days; a code is good for as long.</summary>
    public const int NoticeDays = 3;
    public const int MaxNotices = 2000;

    /// <summary>Design NB1: created on every start; not tied to the schema number.</summary>
    private void EnsureNoticeSchema()
    {
        using var c = Open();
        Exec(c, """
            CREATE TABLE IF NOT EXISTS notice_actions(
              code TEXT NOT NULL, account_id TEXT NOT NULL, thread_key TEXT NOT NULL, message_id TEXT NOT NULL,
              tag TEXT NOT NULL, made INTEGER NOT NULL, PRIMARY KEY(code, account_id, thread_key, message_id));
            """);
        Exec(c, "DELETE FROM notice_actions WHERE made < $cutoff", ("$cutoff", DateTimeOffset.UtcNow.AddDays(-NoticeDays).ToUnixTimeMilliseconds()));
    }

    /// <summary>Remembers which emails the notification with this one-time code stands for.</summary>
    public void AddNotice(string code, string tag, IEnumerable<MessageRow> rows, DateTimeOffset? now = null)
    {
        using var c = Open();
        var made = (now ?? DateTimeOffset.UtcNow).ToUnixTimeMilliseconds();
        foreach (var r in rows)
            Exec(c, "INSERT OR IGNORE INTO notice_actions(code,account_id,thread_key,message_id,tag,made) VALUES($c,$a,$t,$m,$g,$d)",
                ("$c", code), ("$a", r.AccountId), ("$t", r.ThreadKey), ("$m", r.MessageId ?? ""), ("$g", tag), ("$d", made));
        Exec(c, """
            DELETE FROM notice_actions WHERE code IN
              (SELECT code FROM notice_actions GROUP BY code ORDER BY MAX(made) DESC, code DESC LIMIT -1 OFFSET $max)
            """, ("$max", MaxNotices));
    }

    /// <summary>The emails of a code, once: the code is forgotten with the call. Empty for an unknown or too old one.</summary>
    public List<NoticeTarget> TakeNotice(string code, DateTimeOffset? now = null)
    {
        var cutoff = (now ?? DateTimeOffset.UtcNow).AddDays(-NoticeDays);
        var list = ReadNotices("WHERE code=$c", ("$c", code)).Where(t => t.Made >= cutoff).ToList();
        RemoveNotice(code);
        return list;
    }

    public List<NoticeTarget> OutstandingNotices() => ReadNotices("");

    public void RemoveNotice(string code)
    {
        using var c = Open();
        Exec(c, "DELETE FROM notice_actions WHERE code=$c", ("$c", code));
    }

    private List<NoticeTarget> ReadNotices(string where, params (string name, object? value)[] ps)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT code,account_id,thread_key,message_id,tag,made FROM notice_actions " + where + " ORDER BY made,rowid";
        foreach (var (name, value) in ps) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        using var row = cmd.ExecuteReader();
        var list = new List<NoticeTarget>();
        while (row.Read())
            list.Add(new NoticeTarget(row.GetString(0), row.GetString(1), row.GetString(2), row.GetString(3), row.GetString(4),
                DateTimeOffset.FromUnixTimeMilliseconds(row.GetInt64(5))));
        return list;
    }
}
