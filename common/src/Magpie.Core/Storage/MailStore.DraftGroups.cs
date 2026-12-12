namespace Magpie.Core.Storage;

public sealed partial class MailStore
{
    public const int MaxDraftGroups = 2000;
    public const int DraftGroupRetentionDays = 180;

    /// <summary>Design RG11: created on every start; not tied to the schema number.</summary>
    private void EnsureDraftGroupSchema()
    {
        using var c = Open();
        Exec(c, """
            CREATE TABLE IF NOT EXISTS draft_groups(
              message_id TEXT PRIMARY KEY, group_id TEXT NOT NULL, same_lines INTEGER NOT NULL DEFAULT 0, updated INTEGER NOT NULL);
            """);
        Exec(c, "DELETE FROM draft_groups WHERE updated < $cutoff",
            ("$cutoff", DateTimeOffset.UtcNow.AddDays(-DraftGroupRetentionDays).ToUnixTimeMilliseconds()));
    }

    /// <summary>
    /// Design RG11: the recipient group a draft is linked to, kept on this PC by the draft's Message-ID — never in the
    /// email itself. An empty <paramref name="groupId"/> forgets the link.
    /// </summary>
    public void RememberDraftGroup(string messageId, string groupId, bool sameLines)
    {
        messageId = Magpie.Core.Mail.Threading.NormalizeId(messageId);
        if (string.IsNullOrWhiteSpace(messageId) || messageId.Length > 1024) return;
        using var c = Open();
        if (string.IsNullOrWhiteSpace(groupId)) { Exec(c, "DELETE FROM draft_groups WHERE message_id=$m", ("$m", messageId)); return; }
        Exec(c, """
            INSERT INTO draft_groups(message_id,group_id,same_lines,updated) VALUES($m,$g,$s,$u)
            ON CONFLICT(message_id) DO UPDATE SET group_id=$g, same_lines=$s, updated=$u
            """, ("$m", messageId), ("$g", groupId), ("$s", sameLines ? 1 : 0), ("$u", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        Exec(c, """
            DELETE FROM draft_groups WHERE message_id IN
              (SELECT message_id FROM draft_groups ORDER BY updated DESC,message_id DESC LIMIT -1 OFFSET $max)
            """, ("$max", MaxDraftGroups));
    }

    public (string GroupId, bool SameLines)? GetDraftGroup(string messageId)
    {
        messageId = Magpie.Core.Mail.Threading.NormalizeId(messageId);
        if (string.IsNullOrWhiteSpace(messageId)) return null;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT group_id,same_lines FROM draft_groups WHERE message_id=$m";
        cmd.Parameters.AddWithValue("$m", messageId);
        using var row = cmd.ExecuteReader();
        return row.Read() ? (row.GetString(0), row.GetInt64(1) != 0) : null;
    }
}
