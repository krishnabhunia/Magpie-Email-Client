using System.Text;
using System.Text.Json;
using Magpie.Core.Feeds;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Microsoft.Data.Sqlite;

namespace Magpie.Core.Storage;

/// <summary>
/// Design RS1 (option A, queue 66): the items of the feeds, kept on this PC beside the mail (tables
/// <c>feed_items</c>, <c>feed_state</c> and the search table <c>feed_items_fts</c>). The list of feeds itself is in
/// settings.json. Rules kept here: an item that was removed, or cleaned up for its age, never comes back while the
/// feed still lists it; a pinned item is never cleaned up; an item older than the keep limit never comes in.
/// </summary>
public sealed partial class MailStore
{
    /// <summary>The words of an item's text that go into the search table.</summary>
    private const int FeedSearchChars = 100_000;

    /// <summary>Created on every start (not tied to the schema number), like the contacts tables.</summary>
    private void EnsureFeedSchema()
    {
        using var c = Open();
        Exec(c, """
            CREATE TABLE IF NOT EXISTS feed_items(
              id INTEGER PRIMARY KEY AUTOINCREMENT, feed_id TEXT NOT NULL, guid TEXT NOT NULL,
              title TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', section TEXT NOT NULL DEFAULT '',
              html TEXT NOT NULL DEFAULT '', preview TEXT NOT NULL DEFAULT '', files TEXT NOT NULL DEFAULT '[]',
              published INTEGER NOT NULL DEFAULT 0, first_seen INTEGER NOT NULL DEFAULT 0, dated INTEGER NOT NULL DEFAULT 1,
              is_read INTEGER NOT NULL DEFAULT 0, pinned INTEGER NOT NULL DEFAULT 0,
              removed INTEGER NOT NULL DEFAULT 0, removed_at INTEGER NOT NULL DEFAULT 0);
            CREATE UNIQUE INDEX IF NOT EXISTS ix_feed_items_guid ON feed_items(feed_id, guid);
            CREATE INDEX IF NOT EXISTS ix_feed_items_list ON feed_items(feed_id, removed, published);
            CREATE TABLE IF NOT EXISTS feed_state(
              feed_id TEXT PRIMARY KEY, etag TEXT NOT NULL DEFAULT '', modified TEXT NOT NULL DEFAULT '',
              last_check INTEGER, last_ok INTEGER, failures INTEGER NOT NULL DEFAULT 0, error TEXT NOT NULL DEFAULT '',
              pace INTEGER NOT NULL DEFAULT 0, not_before INTEGER);
            CREATE VIRTUAL TABLE IF NOT EXISTS feed_items_fts USING fts5(title, body, tokenize='unicode61 remove_diacritics 2');
            """);
    }

    // removed: 0 = shown · 1 = removed by the user, Undo still possible · 2 = only the mark is left ("do not bring back").
    private const string FeedListColumns = "id,feed_id,guid,title,link,section,preview,files,published,first_seen,dated,is_read,pinned";

    private static FeedItem ReadFeedItem(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0), FeedId = r.GetString(1), Guid = r.GetString(2), Title = r.GetString(3), Link = r.GetString(4),
        Section = r.GetString(5), Preview = r.GetString(6), Files = FeedFiles(r.GetString(7)),
        When = DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(8)), FirstSeen = DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(9)),
        Dated = r.GetInt64(10) != 0, IsRead = r.GetInt64(11) != 0, IsPinned = r.GetInt64(12) != 0,
    };

    private static List<FeedFile> FeedFiles(string json)
    {
        try { return JsonSerializer.Deserialize<List<FeedFile>>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    /// <summary>
    /// Puts what a check brought into the store and says how many items are new. An item Magpie already has keeps its
    /// read and pin marks and takes the feed's newer words; a removed one stays removed; one older than
    /// <paramref name="keepDays"/> (0 = keep always) never comes in. An item without a date counts from now. Marks of
    /// removed items the feed no longer lists are dropped — they cannot come back any more. A feed with more items
    /// than Magpie takes in one go still lists the rest: <paramref name="alsoListed"/> names them, so their marks stay.
    /// </summary>
    public int AddFeedItems(string feedId, IReadOnlyList<FeedEntry> entries, DateTimeOffset now, int keepDays,
        IReadOnlySet<string>? alsoListed = null)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var known = new Dictionary<string, (long id, int removed)>(StringComparer.Ordinal);
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT guid,id,removed FROM feed_items WHERE feed_id=$f";
            cmd.Parameters.AddWithValue("$f", feedId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) known[r.GetString(0)] = (r.GetInt64(1), r.GetInt32(2));
        }
        var cutoff = keepDays > 0 ? now.AddDays(-keepDays) : (DateTimeOffset?)null;
        var listed = new HashSet<string>(StringComparer.Ordinal);
        var added = 0;
        foreach (var e in entries)
        {
            if (string.IsNullOrEmpty(e.Guid) || !listed.Add(e.Guid)) continue;
            var text = MimeText.HtmlToText(e.Html);
            var preview = FeedBook.FirstWords(text, 200);
            var files = JsonSerializer.Serialize(e.Files);
            if (known.TryGetValue(e.Guid, out var row))
            {
                if (row.removed != 0) continue;
                var changed = Exec(c, """
                    UPDATE feed_items SET title=$t, link=$l, section=$s, html=$h, preview=$p, files=$fi
                    WHERE id=$id AND (title<>$t OR link<>$l OR section<>$s OR html<>$h OR files<>$fi)
                    """, ("$t", e.Title), ("$l", e.Link), ("$s", e.Section), ("$h", e.Html), ("$p", preview), ("$fi", files), ("$id", row.id));
                if (changed > 0)
                    Exec(c, "UPDATE feed_items_fts SET title=$t, body=$b WHERE rowid=$id", ("$t", e.Title), ("$b", Cut(text)), ("$id", row.id));
                continue;
            }
            var when = e.Published ?? now;
            if (cutoff != null && when < cutoff) continue;
            Exec(c, """
                INSERT INTO feed_items(feed_id,guid,title,link,section,html,preview,files,published,first_seen,dated)
                VALUES($f,$g,$t,$l,$s,$h,$p,$fi,$w,$n,$d)
                """, ("$f", feedId), ("$g", e.Guid), ("$t", e.Title), ("$l", e.Link), ("$s", e.Section), ("$h", e.Html), ("$p", preview),
                ("$fi", files), ("$w", when.ToUnixTimeMilliseconds()), ("$n", now.ToUnixTimeMilliseconds()), ("$d", e.Published != null ? 1 : 0));
            var id = Convert.ToInt64(Scalar(c, "SELECT last_insert_rowid()"));
            Exec(c, "INSERT INTO feed_items_fts(rowid,title,body) VALUES($id,$t,$b)", ("$id", id), ("$t", e.Title), ("$b", Cut(text)));
            added++;
        }
        // "Do not bring back" marks are only needed while the feed still lists the item.
        foreach (var (guid, row) in known)
            if (row.removed == 2 && !listed.Contains(guid) && alsoListed?.Contains(guid) != true)
                Exec(c, "DELETE FROM feed_items WHERE id=$id", ("$id", row.id));
        tx.Commit();
        return added;

        static string Cut(string text) => text.Length <= FeedSearchChars ? text : text[..FeedSearchChars];
    }

    /// <summary>The items of a list, newest first, without their text.</summary>
    public List<FeedItem> ListFeedItems(FeedQuery q)
    {
        var list = new List<FeedItem>();
        if (q.FeedIds is { Count: 0 } || q.OnlyIds is { Count: 0 }) return list;
        using var c = Open();
        using var cmd = c.CreateCommand();
        var sql = new StringBuilder($"SELECT {FeedListColumns} FROM feed_items WHERE removed=0");
        if (q.FeedIds != null) sql.Append(" AND feed_id IN (").Append(FeedIdList(cmd, q.FeedIds)).Append(')');
        // A search may hold the filters the search box offers (is:pinned, is:unread, has:attachment) with or without words.
        var asked = string.IsNullOrWhiteSpace(q.Search) ? null : SearchQuery.Parse(q.Search);
        var fts = asked?.FtsExpression();
        var filters = asked is { } a && (a.Pinned || a.Unread || a.HasAttachment);
        if (asked != null && fts == null && !filters) return list;
        if (q.OnlyIds != null) sql.Append(" AND id IN (").Append(string.Join(",", q.OnlyIds.Distinct())).Append(')');
        if (q.PinnedOnly || asked?.Pinned == true) sql.Append(" AND pinned=1");
        if (q.UnreadOnly || asked?.Unread == true) sql.Append(" AND is_read=0");
        if (asked?.HasAttachment == true) sql.Append(" AND files NOT IN ('','[]')");
        if (fts != null)
        {
            sql.Append(" AND id IN (SELECT rowid FROM feed_items_fts WHERE feed_items_fts MATCH $q)");
            cmd.Parameters.AddWithValue("$q", fts);
        }
        sql.Append(" ORDER BY published DESC, id DESC LIMIT $n");
        cmd.Parameters.AddWithValue("$n", Math.Max(1, q.Limit));
        cmd.CommandText = sql.ToString();
        try
        {
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadFeedItem(r));
        }
        catch (SqliteException) when (fts != null) { /* words the search table cannot read: nothing found */ }
        return list;
    }

    private static string FeedIdList(SqliteCommand cmd, IEnumerable<string> ids)
    {
        var names = new List<string>();
        foreach (var id in ids.Distinct(StringComparer.Ordinal))
        {
            var n = "$fid" + names.Count;
            cmd.Parameters.AddWithValue(n, id);
            names.Add(n);
        }
        return string.Join(",", names);
    }

    /// <summary>One item with its text (null when it is gone or removed).</summary>
    public FeedItem? GetFeedItem(long id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {FeedListColumns},html FROM feed_items WHERE id=$id AND removed=0";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var item = ReadFeedItem(r);
        item.Html = r.GetString(13);
        return item;
    }

    /// <summary>Unread items of each feed that has some.</summary>
    public Dictionary<string, int> FeedUnreadCounts()
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT feed_id, COUNT(*) FROM feed_items WHERE removed=0 AND is_read=0 GROUP BY feed_id";
        using var r = cmd.ExecuteReader();
        while (r.Read()) counts[r.GetString(0)] = r.GetInt32(1);
        return counts;
    }

    /// <summary>Pinned feed items (all, and those not read yet) — for the Pinned list's number.</summary>
    public (int Total, int Unread) PinnedFeedItemCounts()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(CASE WHEN is_read=0 THEN 1 ELSE 0 END),0) FROM feed_items WHERE removed=0 AND pinned=1";
        using var r = cmd.ExecuteReader();
        return r.Read() ? (r.GetInt32(0), r.GetInt32(1)) : (0, 0);
    }

    public void SetFeedItemsRead(IEnumerable<long> ids, bool read) => ForFeedItems(ids, "UPDATE feed_items SET is_read=$v WHERE id=$id", read ? 1 : 0);

    public void SetFeedItemsPinned(IEnumerable<long> ids, bool pinned) => ForFeedItems(ids, "UPDATE feed_items SET pinned=$v WHERE id=$id", pinned ? 1 : 0);

    private void ForFeedItems(IEnumerable<long> ids, string sql, long value)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        foreach (var id in ids) Exec(c, sql, ("$v", value), ("$id", id));
        tx.Commit();
    }

    /// <summary>Marks every item of these feeds as read (null = every feed); with <paramref name="olderThan"/>, only the
    /// items before that moment. Returns how many changed.</summary>
    public int MarkFeedsRead(IReadOnlyCollection<string>? feedIds, DateTimeOffset? olderThan = null)
    {
        if (feedIds is { Count: 0 }) return 0;
        using var c = Open();
        using var cmd = c.CreateCommand();
        var sql = "UPDATE feed_items SET is_read=1 WHERE removed=0 AND is_read=0";
        if (feedIds != null) sql += " AND feed_id IN (" + FeedIdList(cmd, feedIds) + ")";
        if (olderThan != null) { sql += " AND published<$t"; cmd.Parameters.AddWithValue("$t", olderThan.Value.ToUnixTimeMilliseconds()); }
        cmd.CommandText = sql;
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Removes items. They are only hidden at first, so Undo (<see cref="RestoreFeedItems"/>) can bring them
    /// back; <see cref="CleanFeedItems"/> empties them later. A removed item never returns from the feed.</summary>
    public void RemoveFeedItems(IEnumerable<long> ids, DateTimeOffset now) =>
        ForFeedItems(ids, "UPDATE feed_items SET removed=1, removed_at=$v WHERE id=$id AND removed=0", now.ToUnixTimeMilliseconds());

    /// <summary>Undo of <see cref="RemoveFeedItems"/>: only items whose text is still there come back.</summary>
    public int RestoreFeedItems(IEnumerable<long> ids)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var n = 0;
        foreach (var id in ids) n += Exec(c, "UPDATE feed_items SET removed=0, removed_at=0 WHERE id=$id AND removed=1", ("$id", id));
        tx.Commit();
        return n;
    }

    /// <summary>
    /// The clean-up of one feed. Items older than <paramref name="keepDays"/> go (0 = keep always), pinned ones never.
    /// An item without a date leaves a mark, so the feed cannot hand it in again as new. Items removed by the user more
    /// than <paramref name="undoWait"/> ago are emptied to that mark too. Returns how many shown items went.
    /// </summary>
    public int CleanFeedItems(string feedId, int keepDays, DateTimeOffset now, TimeSpan? undoWait = null)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var before = now.Subtract(undoWait ?? TimeSpan.FromMinutes(2)).ToUnixTimeMilliseconds();
        Exec(c, "DELETE FROM feed_items_fts WHERE rowid IN (SELECT id FROM feed_items WHERE feed_id=$f AND removed=1 AND removed_at<$t)", ("$f", feedId), ("$t", before));
        Exec(c, "UPDATE feed_items SET removed=2, html='', preview='', files='[]', title='' WHERE feed_id=$f AND removed=1 AND removed_at<$t", ("$f", feedId), ("$t", before));
        var gone = 0;
        if (keepDays > 0)
        {
            var cutoff = now.AddDays(-keepDays).ToUnixTimeMilliseconds();
            const string old = "feed_id=$f AND removed=0 AND pinned=0 AND published<$c";
            Exec(c, $"DELETE FROM feed_items_fts WHERE rowid IN (SELECT id FROM feed_items WHERE {old})", ("$f", feedId), ("$c", cutoff));
            gone += Exec(c, $"UPDATE feed_items SET removed=2, html='', preview='', files='[]', title='' WHERE {old} AND dated=0", ("$f", feedId), ("$c", cutoff));
            gone += Exec(c, $"DELETE FROM feed_items WHERE {old} AND dated=1", ("$f", feedId), ("$c", cutoff));
        }
        tx.Commit();
        return gone;
    }

    /// <summary>Everything Magpie keeps of one feed: its items and what it remembers about checking it.</summary>
    public void DeleteFeed(string feedId)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        Exec(c, "DELETE FROM feed_items_fts WHERE rowid IN (SELECT id FROM feed_items WHERE feed_id=$f)", ("$f", feedId));
        Exec(c, "DELETE FROM feed_items WHERE feed_id=$f", ("$f", feedId));
        Exec(c, "DELETE FROM feed_state WHERE feed_id=$f", ("$f", feedId));
        tx.Commit();
    }

    /// <summary>Items of feeds that are no longer in the list (a feed removed, or settings put back from a backup).</summary>
    public void DeleteFeedsExcept(IReadOnlyCollection<string> keep)
    {
        var stored = new List<string>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT DISTINCT feed_id FROM feed_items UNION SELECT feed_id FROM feed_state";
            using var r = cmd.ExecuteReader();
            while (r.Read()) stored.Add(r.GetString(0));
        }
        foreach (var id in stored.Where(id => !keep.Contains(id))) DeleteFeed(id);
    }

    private static FeedState ReadFeedState(SqliteDataReader r) => new()
    {
        FeedId = r.GetString(0), Etag = r.GetString(1), Modified = r.GetString(2),
        LastCheck = r.IsDBNull(3) ? null : DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(3)),
        LastOk = r.IsDBNull(4) ? null : DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(4)),
        Failures = r.GetInt32(5), Error = r.GetString(6), PaceMinutes = r.GetInt32(7),
        NotBefore = r.IsDBNull(8) ? null : DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(8)),
    };

    /// <summary>What Magpie remembers about checking each feed.</summary>
    public Dictionary<string, FeedState> FeedStates()
    {
        var map = new Dictionary<string, FeedState>(StringComparer.Ordinal);
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT feed_id,etag,modified,last_check,last_ok,failures,error,pace,not_before FROM feed_state";
        using var r = cmd.ExecuteReader();
        while (r.Read()) { var s = ReadFeedState(r); map[s.FeedId] = s; }
        return map;
    }

    public FeedState GetFeedState(string feedId) =>
        FeedStates().TryGetValue(feedId, out var s) ? s : new FeedState { FeedId = feedId };

    public void SaveFeedState(FeedState s)
    {
        using var c = Open();
        Exec(c, """
            INSERT INTO feed_state(feed_id,etag,modified,last_check,last_ok,failures,error,pace,not_before)
            VALUES($f,$e,$m,$lc,$lo,$n,$err,$p,$nb)
            ON CONFLICT(feed_id) DO UPDATE SET etag=$e, modified=$m, last_check=$lc, last_ok=$lo, failures=$n, error=$err, pace=$p, not_before=$nb
            """, ("$f", s.FeedId), ("$e", s.Etag), ("$m", s.Modified), ("$lc", s.LastCheck?.ToUnixTimeMilliseconds()),
            ("$lo", s.LastOk?.ToUnixTimeMilliseconds()), ("$n", s.Failures), ("$err", s.Error), ("$p", s.PaceMinutes),
            ("$nb", s.NotBefore?.ToUnixTimeMilliseconds()));
    }
}
