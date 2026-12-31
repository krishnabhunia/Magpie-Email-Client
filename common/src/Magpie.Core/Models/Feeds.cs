using Magpie.Core.Feeds;

namespace Magpie.Core.Models;

/// <summary>Design RS1: one item of a feed, as kept on this PC (table <c>feed_items</c>). Only its text is kept;
/// pictures stay on the site and are fetched when the item is shown, if pictures are allowed.</summary>
public sealed class FeedItem
{
    public long Id { get; set; }
    public string FeedId { get; set; } = "";
    public string Guid { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>The article on the site ("" when the feed gives none).</summary>
    public string Link { get; set; } = "";
    public string Section { get; set; } = "";
    /// <summary>The item's own text, as the feed gave it (not cleaned). Empty in a list; filled by
    /// <c>MailStore.GetFeedItem</c>.</summary>
    public string Html { get; set; } = "";
    public string Preview { get; set; } = "";
    public List<FeedFile> Files { get; set; } = new();
    /// <summary>The item's date; for an item without one, when Magpie first saw it.</summary>
    public DateTimeOffset When { get; set; }
    public DateTimeOffset FirstSeen { get; set; }
    /// <summary>False when the feed gave no date, so <see cref="When"/> is the day it was first seen.</summary>
    public bool Dated { get; set; }
    public bool IsRead { get; set; }
    public bool IsPinned { get; set; }
}

/// <summary>Design RS1: what Magpie remembers about checking one feed (table <c>feed_state</c>).</summary>
public sealed class FeedState
{
    public string FeedId { get; set; } = "";
    /// <summary>The site's own marks of the last answer, sent back with the next check ("anything new since?").</summary>
    public string Etag { get; set; } = "";
    public string Modified { get; set; } = "";
    public DateTimeOffset? LastCheck { get; set; }
    public DateTimeOffset? LastOk { get; set; }
    /// <summary>Failed checks in a row.</summary>
    public int Failures { get; set; }
    /// <summary>Why the last check failed, in plain words ("" when it worked).</summary>
    public string Error { get; set; } = "";
    /// <summary>How often the feed itself asks to be read, in minutes (0 = it does not say).</summary>
    public int PaceMinutes { get; set; }
    /// <summary>The site asked to wait until then (a "too many requests" answer).</summary>
    public DateTimeOffset? NotBefore { get; set; }
}

/// <summary>Which feed items a list shows.</summary>
public sealed class FeedQuery
{
    /// <summary>The feeds; null = every feed.</summary>
    public IReadOnlyCollection<string>? FeedIds { get; set; }
    public bool PinnedOnly { get; set; }
    public bool UnreadOnly { get; set; }
    public string? Search { get; set; }
    /// <summary>Only these items (null = no such limit): "does this one item belong in the list as asked for?"</summary>
    public IReadOnlyCollection<long>? OnlyIds { get; set; }
    public int Limit { get; set; } = 500;
}
