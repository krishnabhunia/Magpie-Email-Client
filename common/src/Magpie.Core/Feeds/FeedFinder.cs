using AngleSharp.Html.Parser;

namespace Magpie.Core.Feeds;

/// <summary>One feed the Add a feed window can offer.</summary>
public sealed class FeedOffer
{
    public string Url { get; init; } = "";
    /// <summary>The feed's own name, else the name the page gives it, else its site.</summary>
    public string Name { get; init; } = "";
    public string Site { get; init; } = "";
    public string NewestTitle { get; init; } = "";
    public DateTimeOffset? NewestWhen { get; init; }
    public int Items { get; init; }
}

/// <summary>What Look found: the feeds, or why there are none.</summary>
public sealed class FeedLook
{
    public List<FeedOffer> Offers { get; init; } = new();
    public string Problem { get; init; } = "";
    /// <summary>True when the typed address was a page that names feeds, false when it was a feed itself.</summary>
    public bool FromPage { get; init; }
}

/// <summary>
/// Design RS1, the Look button of Add a feed: the typed address is either a feed, or a page that names its feeds
/// (<c>&lt;link rel="alternate" type="application/rss+xml"&gt;</c>). A page that names none gets the usual places tried.
/// </summary>
public static class FeedFinder
{
    /// <summary>A page may offer many feeds (one per section, one per comment thread): the window lists this many.</summary>
    public const int MaxOffers = 8;
    /// <summary>The most of a page's feed links Magpie asks for, whether they answer or not: a page full of dead
    /// links does not keep the window looking.</summary>
    public const int MaxTries = 12;
    /// <summary>The longest Magpie looks through a page's feeds, after the page itself has answered.</summary>
    public static readonly TimeSpan Budget = TimeSpan.FromSeconds(45);
    private static readonly string[] UsualPlaces = { "/feed", "/rss.xml", "/atom.xml", "/feed.xml", "/index.xml", "/rss" };

    public static async Task<FeedLook> LookAsync(FeedClient client, string? typed, CancellationToken ct = default, Func<DateTimeOffset>? clock = null)
    {
        var address = FeedBook.TidyAddress(typed);
        if (address == null) return new FeedLook { Problem = FeedText.NotWeb };
        var answer = await client.GetAsync(address, ct: ct).ConfigureAwait(false);
        if (answer.Outcome != FeedFetch.Fresh) return new FeedLook { Problem = answer.Problem.Length > 0 ? answer.Problem : FeedText.NoAnswer };

        if (FeedParser.LooksLikeFeed(answer.Text))
        {
            try { return new FeedLook { Offers = { Offer(FeedParser.Parse(answer.Text, answer.Address), answer.Address, "") } }; }
            catch (FeedFormatException ex) { return new FeedLook { Problem = ex.Message }; }
        }

        // The page named its feeds, or names none. Each is asked for in turn, so this has two ends of its own: a
        // count of the page's links asked for, and a time for all of it — a link that is being asked for when the
        // time is up is let go.
        var now = clock ?? (() => DateTimeOffset.UtcNow);
        var until = now() + Budget;
        using var time = CancellationTokenSource.CreateLinkedTokenSource(ct);
        time.CancelAfter(Budget);
        var late = false;
        async Task<FeedOffer?> Try(string url, string title)
        {
            if (late || now() >= until) { late = true; return null; }
            try { return await ReadAsync(client, url, title, time.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { late = true; return null; }
        }

        var offers = new List<FeedOffer>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var tries = 0;
        foreach (var (url, title) in LinksIn(answer.Text, answer.Address))
        {
            if (offers.Count >= MaxOffers || tries >= MaxTries || late) break;
            if (!seen.Add(FeedBook.Key(url))) continue;
            tries++;
            if (await Try(url, title).ConfigureAwait(false) is { } offer) offers.Add(offer);
        }
        if (offers.Count == 0 && Uri.TryCreate(answer.Address, UriKind.Absolute, out var page))
            foreach (var place in UsualPlaces)
            {
                if (late) break;
                var url = new Uri(page, place).AbsoluteUri;
                if (!seen.Add(FeedBook.Key(url))) continue;
                if (await Try(url, "").ConfigureAwait(false) is { } offer) { offers.Add(offer); break; }
            }
        if (offers.Count > 0) return new FeedLook { Offers = offers, FromPage = true };
        return new FeedLook { Problem = late ? FeedText.LookTooLong : FeedText.NoFeedsOnPage, FromPage = true };
    }

    private static async Task<FeedOffer?> ReadAsync(FeedClient client, string url, string pageTitle, CancellationToken ct)
    {
        var answer = await client.GetAsync(url, ct: ct).ConfigureAwait(false);
        if (answer.Outcome != FeedFetch.Fresh || !FeedParser.LooksLikeFeed(answer.Text)) return null;
        try { return Offer(FeedParser.Parse(answer.Text, answer.Address), answer.Address, pageTitle); }
        catch (FeedFormatException) { return null; }
    }

    private static FeedOffer Offer(ParsedFeed feed, string address, string pageTitle)
    {
        var newest = feed.Newest;
        return new FeedOffer
        {
            Url = address,
            Name = feed.Title.Length > 0 ? feed.Title : pageTitle.Length > 0 ? pageTitle : FeedBook.NameFromAddress(address),
            Site = feed.Site, Items = feed.Items.Count,
            NewestTitle = newest?.Title ?? "", NewestWhen = newest?.Published,
        };
    }

    /// <summary>The feeds a page names in its head, with the names it gives them, in the page's order.</summary>
    public static List<(string Url, string Title)> LinksIn(string html, string pageAddress)
    {
        var found = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(html)) return found;
        Uri.TryCreate(pageAddress, UriKind.Absolute, out var page);
        try
        {
            var doc = new HtmlParser().ParseDocument(html.Length > 2_000_000 ? html[..2_000_000] : html);
            var baseHref = doc.QuerySelector("base[href]")?.GetAttribute("href");
            if (page != null && !string.IsNullOrWhiteSpace(baseHref) && Uri.TryCreate(page, baseHref, out var b) && b.Scheme is "http" or "https") page = b;
            foreach (var link in doc.QuerySelectorAll("link[href]"))
            {
                var rel = " " + (link.GetAttribute("rel") ?? "").ToLowerInvariant() + " ";
                var type = (link.GetAttribute("type") ?? "").Trim().ToLowerInvariant();
                if (!rel.Contains(" alternate ") && !rel.Contains(" feed ")) continue;
                if (type is not ("application/rss+xml" or "application/atom+xml" or "application/feed+json" or "application/rdf+xml")
                    && !(rel.Contains(" feed ") && type.Length == 0)) continue;
                var whole = FeedParser.Whole(link.GetAttribute("href"), page);
                if (!FeedBook.IsWebAddress(whole)) continue;
                found.Add((whole, FeedParser.Plain(link.GetAttribute("title"))));
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Log.Warn("feeds: a page could not be read for its feeds: " + ex.Message); }
        return found;
    }
}
