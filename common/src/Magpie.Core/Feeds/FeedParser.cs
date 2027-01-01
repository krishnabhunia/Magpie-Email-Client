using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Html.Parser;
using Magpie.Core.Mail;

namespace Magpie.Core.Feeds;

/// <summary>Design RS1: the four kinds of feed Magpie reads.</summary>
public enum FeedKind { Rss2, Rss1, Atom, Json }

/// <summary>A file attached to a feed item (a podcast episode): shown as a link that opens in the browser.</summary>
public sealed class FeedFile
{
    public string Url { get; set; } = "";
    public string Type { get; set; } = "";
    public long Length { get; set; }
    /// <summary>The file's name, from its address.</summary>
    public string Name => FeedBook.FileName(Url);
}

/// <summary>One item as the feed sends it.</summary>
public sealed class FeedEntry
{
    /// <summary>What tells this item from the others of its feed: the feed's own id for it, else its address,
    /// else its title and date.</summary>
    public string Guid { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>The article on its site ("" when the feed names none).</summary>
    public string Link { get; set; } = "";
    /// <summary>The section or writer the feed names, shown after the feed's name ("News desk").</summary>
    public string Section { get; set; } = "";
    /// <summary>The text the feed sends, as HTML, not yet cleaned.</summary>
    public string Html { get; set; } = "";
    /// <summary>Null when the feed gives the item no date.</summary>
    public DateTimeOffset? Published { get; set; }
    public List<FeedFile> Files { get; set; } = new();
}

/// <summary>A feed as read from its address.</summary>
public sealed class ParsedFeed
{
    public FeedKind Kind { get; set; }
    public string Title { get; set; } = "";
    /// <summary>The site the feed belongs to.</summary>
    public string Site { get; set; } = "";
    /// <summary>The slowest pace the feed asks for, in minutes (0 = it names none). Magpie never checks faster.</summary>
    public int PaceMinutes { get; set; }
    public List<FeedEntry> Items { get; set; } = new();
    /// <summary>The identifier of every item the answer lists — also of those left out of <see cref="Items"/> because
    /// the answer lists more than <see cref="FeedParser.MaxItems"/>. "The feed no longer lists it" is asked of this.</summary>
    public HashSet<string> Listed { get; set; } = new(StringComparer.Ordinal);
    /// <summary>The newest item, by date; the first one when no item has a date.</summary>
    public FeedEntry? Newest => Items.Count == 0 ? null
        : Items.Any(i => i.Published != null) ? Items.Where(i => i.Published != null).MaxBy(i => i.Published) : Items[0];
}

/// <summary>What was fetched is not a feed Magpie can read. The message is for the user.</summary>
public sealed class FeedFormatException : Exception
{
    public FeedFormatException(string message) : base(message) { }
}

/// <summary>
/// Design RS1: reads RSS 2.0 (and the older 0.9x), RSS 1.0, Atom and JSON Feed. Feeds in the wild are often slightly
/// broken, so this forgives what it can: a mark before the first tag, HTML names like &amp;nbsp; that XML does not
/// know, characters XML forbids, dates in several shapes. Outside definitions (DTDs) are never loaded.
/// </summary>
public static class FeedParser
{
    /// <summary>The most text Magpie reads from one feed.</summary>
    public const int MaxChars = 8 * 1024 * 1024;
    /// <summary>The most items taken from one answer (the newest).</summary>
    public const int MaxItems = 500;

    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Rss1 = "http://purl.org/rss/1.0/";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Content = "http://purl.org/rss/1.0/modules/content/";
    private static readonly XNamespace Sy = "http://purl.org/rss/1.0/modules/syndication/";
    private static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    /// <summary>The longest identifier kept for an item.</summary>
    public const int MaxIdChars = 400;

    /// <summary>
    /// An item's identifier as it is kept. A very long one (often a whole address) is shortened to its start and a
    /// fingerprint of all of it, so two long identifiers that begin alike stay two items.
    /// </summary>
    internal static string ShortId(string id)
    {
        if (id.Length <= MaxIdChars) return id;
        var print = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id)));
        return id[..(MaxIdChars - print.Length - 1)] + "#" + print;
    }

    /// <summary>True when the text looks like a feed rather than a web page.</summary>
    public static bool LooksLikeFeed(string text)
    {
        var t = (text ?? "").TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        if (t.StartsWith('{')) return t.Contains("jsonfeed.org", StringComparison.OrdinalIgnoreCase);
        var head = t.Length > 2000 ? t[..2000] : t;
        // The root may carry a prefix of its own choosing (<atom:feed …>, <r:RDF …>).
        return Regex.IsMatch(head, @"<(?:[\w.-]+:)?(rss|feed|RDF)[\s>]", RegexOptions.IgnoreCase) && !Regex.IsMatch(head, @"<html[\s>]", RegexOptions.IgnoreCase);
    }

    /// <summary>Reads a feed. <paramref name="address"/> is where it came from: short addresses in it are made whole
    /// from there.</summary>
    public static ParsedFeed Parse(string text, string address)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new FeedFormatException(FeedText.NotAFeed);
        if (text.Length > MaxChars) throw new FeedFormatException(FeedText.TooBig);
        var trimmed = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        Uri.TryCreate(address, UriKind.Absolute, out var baseUri);
        var feed = trimmed.StartsWith('{') ? ParseJson(trimmed, baseUri) : ParseXml(trimmed, baseUri);
        feed.Title = Plain(feed.Title);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var items = new List<FeedEntry>();
        foreach (var i in feed.Items)
        {
            i.Title = Plain(i.Title);
            i.Section = Plain(i.Section);
            i.Link = Whole(i.Link, baseUri);
            if (i.Title.Length == 0) i.Title = FeedBook.FirstWords(MimeText.HtmlToText(i.Html), 80);
            if (i.Title.Length == 0) i.Title = FeedText.NoTitle;
            i.Guid = i.Guid.Trim();
            if (i.Guid.Length == 0) i.Guid = i.Link.Length > 0 ? i.Link : "t:" + i.Title + "|" + i.Published?.ToUnixTimeSeconds();
            i.Guid = ShortId(i.Guid);
            foreach (var f in i.Files) f.Url = Whole(f.Url, baseUri);
            i.Files = i.Files.Where(f => FeedBook.IsWebAddress(f.Url)).ToList();
            if (seen.Add(i.Guid)) items.Add(i);   // a feed that lists one item twice: the first stands
        }
        feed.Listed = seen;
        feed.Items = items.Count <= MaxItems ? items
            : items.OrderByDescending(i => i.Published ?? DateTimeOffset.MaxValue).Take(MaxItems).ToList();
        feed.Site = Whole(feed.Site, baseUri);
        if (!FeedBook.IsWebAddress(feed.Site)) feed.Site = "";
        return feed;
    }

    // ───────────────────────── XML: RSS 2.0, RSS 1.0, Atom ─────────────────────────

    private static ParsedFeed ParseXml(string text, Uri? baseUri)
    {
        var root = Load(text).Root ?? throw new FeedFormatException(FeedText.NotAFeed);
        var name = root.Name.LocalName;
        if (name.Equals("rss", StringComparison.OrdinalIgnoreCase)) return ParseRss(root, FeedKind.Rss2);
        if (name == "RDF") return ParseRss(root, FeedKind.Rss1);
        if (name == "feed") return ParseAtom(root, baseUri);
        throw new FeedFormatException(FeedText.NotAFeed);
    }

    private static XDocument Load(string text)
    {
        try { return LoadStrict(text); }
        catch (XmlException)
        {
            // The usual two faults: HTML names XML does not know (&nbsp;) and characters XML forbids.
            var mended = Forbidden.Replace(HtmlNames.Replace(text, m =>
            {
                var decoded = WebUtility.HtmlDecode(m.Value);
                return decoded == m.Value ? "&amp;" + m.Value[1..] : "&#" + char.ConvertToUtf32(decoded, 0) + ";";
            }), "");
            try { return LoadStrict(mended); }
            catch (XmlException) { throw new FeedFormatException(FeedText.Broken); }
        }
    }

    private static readonly Regex HtmlNames = new(@"&(?!(?:amp|lt|gt|quot|apos);)[A-Za-z][A-Za-z0-9]{1,30};", RegexOptions.Compiled);
    private static readonly Regex Forbidden = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F]", RegexOptions.Compiled);

    private static XDocument LoadStrict(string text)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,   // never load or expand an outside definition
            XmlResolver = null,
            MaxCharactersInDocument = MaxChars,
            MaxCharactersFromEntities = 1024,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true,
            CheckCharacters = false,
        };
        using var reader = XmlReader.Create(new StringReader(text), settings);
        return XDocument.Load(reader, LoadOptions.None);
    }

    /// <summary>A child by its plain name, whatever namespace the feed put it in (RSS 0.9x, 1.0 and 2.0 differ).</summary>
    private static XElement? Child(XElement? parent, string local) =>
        parent?.Elements().FirstOrDefault(e => e.Name.LocalName == local && e.Name.Namespace != Atom && e.Name.Namespace != Dc && e.Name.Namespace != Content);

    private static string Text(XElement? e) => e == null ? "" : e.Value.Trim();

    private static ParsedFeed ParseRss(XElement root, FeedKind kind)
    {
        var channel = Child(root, "channel") ?? throw new FeedFormatException(FeedText.NotAFeed);
        var feed = new ParsedFeed
        {
            Kind = kind,
            Title = Text(Child(channel, "title")),
            Site = Text(Child(channel, "link")),
            PaceMinutes = Pace(channel),
        };
        // RSS 2.0 keeps its items inside the channel; RSS 1.0 beside it.
        var items = channel.Elements().Where(e => e.Name.LocalName == "item")
            .Concat(root.Elements().Where(e => e.Name.LocalName == "item"));
        foreach (var item in items)
        {
            var guid = Child(item, "guid");
            var link = Text(Child(item, "link"));
            if (link.Length == 0) link = item.Elements(Atom + "link").Select(l => (string?)l.Attribute("href")).FirstOrDefault(h => !string.IsNullOrWhiteSpace(h)) ?? "";
            // A guid is the article's address unless the feed says otherwise.
            if (link.Length == 0 && guid != null && !string.Equals((string?)guid.Attribute("isPermaLink"), "false", StringComparison.OrdinalIgnoreCase)
                && FeedBook.IsWebAddress(Text(guid))) link = Text(guid);
            var encoded = Text(item.Element(Content + "encoded"));
            var entry = new FeedEntry
            {
                Guid = guid != null ? Text(guid) : (string?)item.Attribute(Rdf + "about") ?? "",
                Title = Text(Child(item, "title")),
                Link = link,
                Html = encoded.Length > 0 ? encoded : Text(Child(item, "description")),
                Published = Date(Text(Child(item, "pubDate"))) ?? Date(Text(item.Element(Dc + "date"))),
                Section = First(Text(Child(item, "category")), Text(item.Element(Dc + "creator")), Writer(Text(Child(item, "author")))),
            };
            foreach (var enc in item.Elements().Where(e => e.Name.LocalName == "enclosure"))
            {
                var url = (string?)enc.Attribute("url") ?? "";
                if (url.Length == 0) continue;
                long.TryParse((string?)enc.Attribute("length"), out var length);
                entry.Files.Add(new FeedFile { Url = url, Type = (string?)enc.Attribute("type") ?? "", Length = length });
            }
            feed.Items.Add(entry);
        }
        return feed;
    }

    /// <summary>The pace a feed asks for: RSS 2.0's ttl (minutes), or the syndication module's period and frequency.</summary>
    private static int Pace(XElement channel)
    {
        if (int.TryParse(Text(Child(channel, "ttl")), out var ttl) && ttl > 0) return Math.Min(ttl, 7 * 1440);
        var period = Text(channel.Element(Sy + "updatePeriod")).ToLowerInvariant();
        var minutes = period switch { "hourly" => 60, "daily" => 1440, "weekly" => 7 * 1440, "monthly" => 30 * 1440, "yearly" => 365 * 1440, _ => 0 };
        if (minutes == 0) return 0;
        if (!int.TryParse(Text(channel.Element(Sy + "updateFrequency")), out var times) || times < 1) times = 1;
        return Math.Min(Math.Max(1, minutes / times), 7 * 1440);
    }

    private static ParsedFeed ParseAtom(XElement root, Uri? baseUri)
    {
        var ns = root.Name.Namespace;
        var feed = new ParsedFeed
        {
            Kind = FeedKind.Atom,
            Title = AtomText(root.Element(ns + "title")),
            Site = AtomLink(root, ns, "alternate", baseUri),
        };
        foreach (var e in root.Elements(ns + "entry"))
        {
            var content = e.Element(ns + "content");
            var summary = e.Element(ns + "summary");
            var entry = new FeedEntry
            {
                Guid = Text(e.Element(ns + "id")),
                Title = AtomText(e.Element(ns + "title")),
                Link = AtomLink(e, ns, "alternate", baseUri),
                Html = AtomHasText(content) ? AtomHtml(content, baseUri) : AtomHtml(summary, baseUri),
                Published = Date(Text(e.Element(ns + "published"))) ?? Date(Text(e.Element(ns + "updated"))),
                Section = First((string?)e.Element(ns + "category")?.Attribute("label") ?? "", (string?)e.Element(ns + "category")?.Attribute("term") ?? "",
                    Text(e.Element(ns + "author")?.Element(ns + "name"))),
            };
            foreach (var l in e.Elements(ns + "link").Where(l => (string?)l.Attribute("rel") == "enclosure"))
            {
                var url = ((string?)l.Attribute("href") ?? "").Trim();
                if (url.Length == 0) continue;
                url = Whole(url, XmlBase(l, baseUri));
                long.TryParse((string?)l.Attribute("length"), out var length);
                entry.Files.Add(new FeedFile { Url = url, Type = (string?)l.Attribute("type") ?? "", Length = length });
            }
            feed.Items.Add(entry);
        }
        return feed;
    }

    /// <summary>The link of one kind; a link that names no kind is the page itself ("alternate").</summary>
    private static string AtomLink(XElement parent, XNamespace ns, string rel, Uri? baseUri)
    {
        var links = parent.Elements(ns + "link").ToList();
        var hit = links.FirstOrDefault(l => (string?)l.Attribute("rel") == rel && ((string?)l.Attribute("type") ?? "text/html").Contains("html"))
            ?? links.FirstOrDefault(l => (string?)l.Attribute("rel") == rel)
            ?? links.FirstOrDefault(l => l.Attribute("rel") == null);
        var href = ((string?)hit?.Attribute("href") ?? "").Trim();
        return href.Length == 0 || hit == null ? href : Whole(href, XmlBase(hit, baseUri));
    }

    /// <summary>
    /// Where a short address inside an element starts from: the feed's own address, changed by every xml:base on
    /// the way down to the element (a feed may say "my addresses start at the site, not at this file").
    /// </summary>
    private static Uri? XmlBase(XElement element, Uri? baseUri)
    {
        var from = baseUri;
        foreach (var e in element.AncestorsAndSelf().Reverse())
        {
            var named = ((string?)e.Attribute(XNamespace.Xml + "base") ?? "").Trim();
            if (named.Length == 0) continue;
            if (Uri.TryCreate(named, UriKind.Absolute, out var whole) && whole.Scheme is "http" or "https") from = whole;
            else if (from != null && Uri.TryCreate(from, named, out var joined) && joined.Scheme is "http" or "https") from = joined;
        }
        return from;
    }

    /// <summary>A title: plain text, or HTML whose tags are taken off later.</summary>
    private static string AtomText(XElement? e)
    {
        if (e == null) return "";
        return (string?)e.Attribute("type") == "xhtml" ? string.Concat(e.Nodes().Select(n => n.ToString(SaveOptions.DisableFormatting))) : e.Value.Trim();
    }

    /// <summary>The text of an entry as HTML: escaped HTML is taken as it is, XHTML is written out, plain text is escaped.</summary>
    /// <summary>True when an entry's content holds text of its own. Content that only points elsewhere
    /// (src="…", a picture or a film) or is empty has none: the summary is the entry's text then.</summary>
    private static bool AtomHasText(XElement? content) =>
        content != null && content.Attribute("src") == null && (content.HasElements || !string.IsNullOrWhiteSpace(content.Value));

    private static string AtomHtml(XElement? e, Uri? baseUri)
    {
        if (e == null) return "";
        var type = ((string?)e.Attribute("type") ?? "text").ToLowerInvariant();
        if (type == "xhtml")
        {
            var div = e.Elements().FirstOrDefault(x => x.Name.LocalName == "div") ?? e;
            var from = NamedBase(div, baseUri);
            // Written without the XHTML namespace, or every tag would carry an xmlns the cleaner does not want.
            foreach (var x in div.DescendantsAndSelf())
            {
                if (x.Name.Namespace == Xhtml) x.Name = x.Name.LocalName;
                x.Attributes().Where(a => a.IsNamespaceDeclaration).Remove();
            }
            return Rebase(string.Concat(div.Nodes().Select(n => n.ToString(SaveOptions.DisableFormatting))), from);
        }
        var value = e.Value.Trim();
        return type is "html" or "text/html" ? Rebase(value, NamedBase(e, baseUri)) : MimeText.TextToHtml(value);
    }

    /// <summary>The start of an element's short addresses when the feed names one (xml:base on the element or above
    /// it); null when it names none — the item's own address is the start then, as for every other kind of feed.</summary>
    private static Uri? NamedBase(XElement element, Uri? baseUri) =>
        element.AncestorsAndSelf().Any(x => x.Attribute(XNamespace.Xml + "base") != null) ? XmlBase(element, baseUri) : null;

    /// <summary>
    /// Makes the short addresses in an item's text whole from the start the feed names for that text. Without this
    /// the page would start them from the item's address, and "photo.jpg" under xml:base="…/assets/" would be looked
    /// for beside the article instead of in /assets/.
    /// </summary>
    internal static string Rebase(string html, Uri? from)
    {
        if (from == null || string.IsNullOrWhiteSpace(html)) return html;
        try
        {
            var body = new HtmlParser().ParseDocument("<!DOCTYPE html><html><body>" + html + "</body></html>").Body;
            if (body == null) return html;
            var changed = false;
            foreach (var el in body.QuerySelectorAll("[src],[href],[data-src],[poster]"))
                foreach (var name in new[] { "src", "href", "data-src", "poster" })
                {
                    var now = (el.GetAttribute(name) ?? "").Trim();
                    // A place on the same page, and anything that is whole already (https:, mailto:, data:), stays.
                    if (now.Length == 0 || now.StartsWith('#') || (!now.StartsWith('/') && Uri.TryCreate(now, UriKind.Absolute, out _))) continue;
                    var whole = Whole(now, from);
                    if (whole.Length == 0 || whole == now) continue;
                    el.SetAttribute(name, whole);
                    changed = true;
                }
            return changed ? body.InnerHtml : html;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Log.Warn("feeds: the addresses in an item's text could not be made whole: " + ex.Message);
            return html;
        }
    }

    // ───────────────────────── JSON Feed ─────────────────────────

    private static ParsedFeed ParseJson(string text, Uri? baseUri)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 32 }); }
        catch (JsonException) { throw new FeedFormatException(FeedText.Broken); }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !Str(root, "version").Contains("jsonfeed", StringComparison.OrdinalIgnoreCase)
                || !root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
                throw new FeedFormatException(FeedText.NotAFeed);
            var feed = new ParsedFeed { Kind = FeedKind.Json, Title = Str(root, "title"), Site = Str(root, "home_page_url") };
            foreach (var i in items.EnumerateArray())
            {
                if (i.ValueKind != JsonValueKind.Object) continue;
                var html = Str(i, "content_html");
                if (html.Length == 0 && Str(i, "content_text") is { Length: > 0 } plain) html = MimeText.TextToHtml(plain);
                if (html.Length == 0 && Str(i, "summary") is { Length: > 0 } sum) html = MimeText.TextToHtml(sum);
                var entry = new FeedEntry
                {
                    Guid = Str(i, "id"),
                    Title = Str(i, "title"),
                    Link = First(Str(i, "url"), Str(i, "external_url")),
                    Html = html,
                    Published = Date(Str(i, "date_published")) ?? Date(Str(i, "date_modified")),
                    Section = First(FirstOf(i, "tags"), AuthorName(i)),
                };
                if (i.TryGetProperty("attachments", out var files) && files.ValueKind == JsonValueKind.Array)
                    foreach (var f in files.EnumerateArray().Where(f => f.ValueKind == JsonValueKind.Object))
                    {
                        var url = Str(f, "url");
                        if (url.Length == 0) continue;
                        long length = f.TryGetProperty("size_in_bytes", out var size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt64(out var n) ? n : 0;
                        entry.Files.Add(new FeedFile { Url = url, Type = Str(f, "mime_type"), Length = length });
                    }
                feed.Items.Add(entry);
            }
            return feed;
        }
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) ? v.ValueKind switch
        {
            JsonValueKind.String => (v.GetString() ?? "").Trim(),
            JsonValueKind.Number => v.GetRawText(),   // some feeds number their items
            _ => "",
        } : "";

    private static string FirstOf(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").FirstOrDefault(s => s.Trim().Length > 0) ?? "" : "";

    private static string AuthorName(JsonElement item)
    {
        if (item.TryGetProperty("authors", out var many) && many.ValueKind == JsonValueKind.Array)
            foreach (var a in many.EnumerateArray().Where(a => a.ValueKind == JsonValueKind.Object))
                if (Str(a, "name") is { Length: > 0 } n) return n;
        return item.TryGetProperty("author", out var one) && one.ValueKind == JsonValueKind.Object ? Str(one, "name") : "";
    }

    // ───────────────────────── shared ─────────────────────────

    private static string First(params string[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

    /// <summary>RSS's author is "address (Name)": the name is what is shown.</summary>
    private static string Writer(string author)
    {
        var m = Regex.Match(author, @"\(([^)]+)\)");
        return m.Success ? m.Groups[1].Value.Trim() : author.Contains('@') ? "" : author;
    }

    private static readonly Regex Tags = new("<[^>]{1,2000}>", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    /// <summary>A title or name as one line of plain text: no tags, HTML names decoded (some feeds escape twice).</summary>
    internal static string Plain(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var t = WebUtility.HtmlDecode(Tags.Replace(WebUtility.HtmlDecode(s), ""));
        t = Spaces.Replace(new string(t.Where(c => !char.IsControl(c) || c is '\n' or '\t' or '\r').ToArray()), " ").Trim();
        return t.Length > 500 ? t[..500] : t;
    }

    /// <summary>A short address made whole from where the feed came from ("" when it cannot be).</summary>
    internal static string Whole(string? address, Uri? baseUri)
    {
        var a = (address ?? "").Trim();
        if (a.Length == 0) return "";
        // "/img/a.png" is a short address, though a Mac or Linux reads it as a file of the computer.
        if (!a.StartsWith('/') && Uri.TryCreate(a, UriKind.Absolute, out var whole)) return whole.Scheme is "http" or "https" ? whole.AbsoluteUri : a;
        return baseUri != null && Uri.TryCreate(baseUri, a, out var joined) && joined.Scheme is "http" or "https" ? joined.AbsoluteUri : "";
    }

    private static readonly Dictionary<string, string> Zones = new(StringComparer.OrdinalIgnoreCase)
    {
        ["UT"] = "+0000", ["UTC"] = "+0000", ["GMT"] = "+0000", ["Z"] = "+0000",
        ["EST"] = "-0500", ["EDT"] = "-0400", ["CST"] = "-0600", ["CDT"] = "-0500",
        ["MST"] = "-0700", ["MDT"] = "-0600", ["PST"] = "-0800", ["PDT"] = "-0700",
        ["BST"] = "+0100", ["CET"] = "+0100", ["CEST"] = "+0200", ["IST"] = "+0530",
    };

    private static readonly string[] Rfc822 =
    {
        "ddd, d MMM yyyy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm zzz", "d MMM yyyy HH:mm:ss zzz", "d MMM yyyy HH:mm zzz",
        "ddd, d MMM yy HH:mm:ss zzz", "d MMM yy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm:ss", "d MMM yyyy HH:mm:ss", "ddd, d MMM yyyy", "d MMM yyyy",
        "ddd, d MMMM yyyy HH:mm:ss zzz", "ddd MMM d HH:mm:ss zzz yyyy",
    };

    /// <summary>A date in the shapes feeds use: RFC 822 with a zone's letters or numbers, or ISO 8601. Null when it
    /// cannot be read, or lies outside 1990 … one day from now (a date in the future would keep an item on top).</summary>
    internal static DateTimeOffset? Date(string? text)
    {
        var s = Spaces.Replace((text ?? "").Trim(), " ");
        if (s.Length == 0) return null;
        DateTimeOffset? found = null;
        if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var iso) && LooksIso(s))
            found = iso;
        else
        {
            // "Tue, 03 Jun 2026 09:39:21 GMT" → the zone's letters become numbers; "+0530" is read as "+05:30".
            var last = s.LastIndexOf(' ');
            var zoned = last > 0 && Zones.TryGetValue(s[(last + 1)..], out var offset) ? s[..last] + " " + offset : s;
            zoned = Regex.Replace(zoned, @"([+-]\d{2})(\d{2})$", "$1:$2");
            if (DateTimeOffset.TryParseExact(zoned, Rfc822, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var rfc))
                found = rfc;
            else if (DateTimeOffset.TryParse(zoned, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var loose))
                found = loose;
        }
        if (found is not { } d) return null;
        return d.Year < 1990 || d > DateTimeOffset.UtcNow.AddDays(1) ? null : d;
    }

    private static bool LooksIso(string s) => s.Length >= 10 && char.IsDigit(s[0]) && s[4] == '-' && s[7] == '-';
}
