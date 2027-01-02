namespace Magpie.Core.Mail;

/// <summary>What <see cref="LinkCleaner.Clean"/> made of a link: the address to open and the names of the tracking
/// additions that were taken off, in the order they stood in the link (empty = nothing was changed).</summary>
public sealed record CleanedLink(string Url, IReadOnlyList<string> Removed)
{
    public bool Changed => Removed.Count > 0;
}

/// <summary>
/// Design TP1 (rows 19–21; the switch "Take tracking additions off links", off by default): takes the known tracking
/// additions off a web link before it opens. It works on the text of the link, so nothing else changes — the order
/// and the spelling of what stays, and the part after "#". The caller decides which links are cleaned: never the link
/// Unsubscribe… opens and never a copied link; a redirect link of a newsletter service has none of these additions
/// and so stays exactly as it is. The words of the toast are in <see cref="TrackerText"/>.
/// </summary>
public static class LinkCleaner
{
    /// <summary>Every addition whose name starts like this goes (utm_source, utm_medium, utm_campaign, …).</summary>
    public const string Prefix = "utm_";

    /// <summary>The additions that go by their whole name (row 20). Letter case does not matter.</summary>
    public static readonly IReadOnlyList<string> Names = new[]
    {
        "fbclid", "gclid", "dclid", "gbraid", "wbraid", "msclkid", "yclid", "twclid", "igshid",
        "mc_eid", "_hsenc", "_hsmi", "vero_id", "oly_enc_id", "oly_anon_id",
    };

    /// <summary>Is this the name of a tracking addition: one of <see cref="Names"/> as a whole, or anything that
    /// starts with <see cref="Prefix"/>. A name that only contains one of them ("myfbclid") is not.</summary>
    public static bool IsTracking(string? name)
    {
        var n = (name ?? "").Trim();
        if (n.Contains('%')) { try { n = Uri.UnescapeDataString(n); } catch (UriFormatException) { } }
        return n.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) || Names.Contains(n, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The link without its tracking additions. Only http and https links are looked at; a mailto: link, any
    /// other kind and a link with nothing to take off come back as they were given.</summary>
    public static CleanedLink Clean(string? url)
    {
        var link = url ?? "";
        var none = new CleanedLink(link, Array.Empty<string>());
        var start = link.TrimStart();
        if (!start.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !start.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return none;

        var hash = link.IndexOf('#');
        var head = hash < 0 ? link : link[..hash];
        var tail = hash < 0 ? "" : link[hash..];
        var q = head.IndexOf('?');
        if (q < 0) return none;

        var kept = new List<string>();
        var removed = new List<string>();
        foreach (var part in head[(q + 1)..].Split('&'))
        {
            var eq = part.IndexOf('=');
            var name = eq < 0 ? part : part[..eq];
            if (IsTracking(name)) removed.Add(name); else kept.Add(part);
        }
        if (removed.Count == 0) return none;
        // Nothing left of the additions: the "?" goes with them.
        var query = kept.All(k => k.Length == 0) ? "" : "?" + string.Join('&', kept);
        return new CleanedLink(head[..q] + query + tail, removed);
    }
}
