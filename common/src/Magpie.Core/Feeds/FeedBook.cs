using System.Xml;
using System.Xml.Linq;
using Magpie.Core.Settings;

namespace Magpie.Core.Feeds;

/// <summary>One line of the FEEDS section: a folder, or a feed (inside a folder or on its own).</summary>
public sealed record FeedLine(bool IsFolder, string Folder, Feed? Feed, int Depth);

/// <summary>
/// Design RS1: the list of feeds and its folders (one level deep) — adding, renaming, moving, removing, the order of
/// the sidebar, and the OPML file other feed readers use. Works on <see cref="FeedSettings"/> only; the caller saves.
/// </summary>
public static class FeedBook
{
    public static bool IsWebAddress(string? address) =>
        Uri.TryCreate((address ?? "").Trim(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Length > 0;

    /// <summary>What was typed, as a web address: "example.org" gets https:// in front. Null when it is not one
    /// (only https and http are read).</summary>
    public static string? TidyAddress(string? typed)
    {
        var t = (typed ?? "").Trim();
        if (t.Length == 0 || t.Any(char.IsWhiteSpace)) return null;
        if (t.StartsWith("feed://", StringComparison.OrdinalIgnoreCase)) t = "https://" + t[7..];
        else if (t.StartsWith("feed:", StringComparison.OrdinalIgnoreCase)) t = t[5..];
        if (!t.Contains("://")) t = "https://" + t.TrimStart('/');
        if (!IsWebAddress(t)) return null;
        var u = new Uri(t);
        // "news" alone is a word, not a site; a PC's own address (localhost) is one.
        return u.Host.Contains('.') || u.IsLoopback ? u.AbsoluteUri : null;
    }

    /// <summary>Two addresses of the same feed: the scheme, a "www." and a last "/" do not tell them apart.</summary>
    public static string Key(string address)
    {
        if (!Uri.TryCreate((address ?? "").Trim(), UriKind.Absolute, out var u)) return (address ?? "").Trim().ToLowerInvariant();
        var host = u.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        return host + (u.IsDefaultPort ? "" : ":" + u.Port) + u.AbsolutePath.TrimEnd('/') + u.Query;
    }

    public static string Host(string address) =>
        Uri.TryCreate((address ?? "").Trim(), UriKind.Absolute, out var u) ? (u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host[4..] : u.Host) : "";

    /// <summary>A name for a feed that gives none: its site.</summary>
    public static string NameFromAddress(string address) => Host(address) is { Length: > 0 } h ? h : "Feed";

    public static string FileName(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var u)) return address;
        var last = Uri.UnescapeDataString(u.Segments.LastOrDefault() ?? "").Trim('/');
        return last.Length > 0 ? last : u.Host;
    }

    /// <summary>The first words of a text, cut at a word, for a preview or a title that is missing.</summary>
    public static string FirstWords(string? text, int max)
    {
        var t = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length <= max) return t;
        var cut = t.LastIndexOf(' ', max);
        return t[..(cut > max / 2 ? cut : max)].TrimEnd(' ', ',', ';', ':') + "…";
    }

    /// <summary>The letter in a feed's coloured square.</summary>
    public static string Letter(string name)
    {
        var c = (name ?? "").FirstOrDefault(char.IsLetterOrDigit);
        return c == default ? "?" : char.ToUpperInvariant(c).ToString();
    }

    private static readonly string[] Palette = { "#2563EB", "#B91C1C", "#EA580C", "#6D28D9", "#0F766E", "#A21CAF", "#334155", "#0369A1", "#15803D", "#B45309", "#BE185D", "#4338CA" };

    /// <summary>The colour of a feed's square: always the same for one feed address.</summary>
    public static string Colour(Feed feed)
    {
        uint h = 2166136261;
        foreach (var c in Key(feed.Url)) { h ^= c; h *= 16777619; }
        return Palette[(int)(h % (uint)Palette.Length)];
    }

    // ───────────────────────── the list ─────────────────────────

    public static Feed? Find(FeedSettings s, string id) => s.List.FirstOrDefault(f => f.Id == id);

    public static Feed? FindByAddress(FeedSettings s, string address)
    {
        var key = Key(address);
        return s.List.FirstOrDefault(f => Key(f.Url) == key);
    }

    /// <summary>A new feed with the starting choices of Settings → Feeds.</summary>
    public static Feed NewFeed(FeedSettings s, string url, string name, string site = "", string folder = "") => new()
    {
        Url = url.Trim(), Name = string.IsNullOrWhiteSpace(name) ? NameFromAddress(url) : name.Trim(), Site = site.Trim(), Folder = folder.Trim(),
        CheckMinutes = s.CheckMinutes, KeepDays = s.KeepDays,
    };

    /// <summary>Adds a feed at the end of its folder. Null with the reason in <paramref name="problem"/> when the
    /// address is not a web address or the feed is already there. The first feed switches the sidebar section on.</summary>
    public static Feed? Add(FeedSettings s, Feed feed, out string problem)
    {
        problem = "";
        if (!IsWebAddress(feed.Url)) { problem = FeedText.NotWeb; return null; }
        if (FindByAddress(s, feed.Url) != null) { problem = FeedText.AlreadyThere; return null; }
        if (s.List.Count == 0) s.ShowInSidebar = true;
        if (string.IsNullOrWhiteSpace(feed.Id) || Find(s, feed.Id) != null) feed.Id = Feed.NewId();
        s.List.Add(feed);
        s.Normalise();
        return feed;
    }

    public static bool Remove(FeedSettings s, string id) => s.List.RemoveAll(f => f.Id == id) > 0;

    /// <summary>Why a folder cannot have this name ("" = it can). <paramref name="except"/> = the folder being renamed.</summary>
    public static string FolderProblem(FeedSettings s, string? name, string? except = null)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) return FeedText.NameNeeded;
        return s.Folders.Any(f => f.Equals(n, StringComparison.OrdinalIgnoreCase) && !f.Equals(except ?? "", StringComparison.OrdinalIgnoreCase))
            ? FeedText.FolderExists : "";
    }

    public static bool AddFolder(FeedSettings s, string name)
    {
        if (FolderProblem(s, name).Length > 0) return false;
        s.Folders.Add(name.Trim());
        return true;
    }

    public static bool RenameFolder(FeedSettings s, string old, string name)
    {
        var at = s.Folders.FindIndex(f => f.Equals(old, StringComparison.OrdinalIgnoreCase));
        if (at < 0 || FolderProblem(s, name, old).Length > 0) return false;
        s.Folders[at] = name.Trim();
        foreach (var f in s.List.Where(f => f.Folder.Equals(old, StringComparison.OrdinalIgnoreCase))) f.Folder = name.Trim();
        return true;
    }

    /// <summary>Removes a folder; its feeds stay, outside any folder.</summary>
    public static bool RemoveFolder(FeedSettings s, string name)
    {
        if (s.Folders.RemoveAll(f => f.Equals(name, StringComparison.OrdinalIgnoreCase)) == 0) return false;
        foreach (var f in s.List.Where(f => f.Folder.Equals(name, StringComparison.OrdinalIgnoreCase))) f.Folder = "";
        return true;
    }

    public static void Move(FeedSettings s, string id, string folder)
    {
        if (Find(s, id) is not { } feed) return;
        feed.Folder = (folder ?? "").Trim();
        s.Normalise();   // a folder that is new is added to the list
    }

    public static List<Feed> In(FeedSettings s, string folder) =>
        s.List.Where(f => f.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The section as the sidebar shows it: each folder with its feeds under it, then the feeds in no folder.</summary>
    public static List<FeedLine> Lines(FeedSettings s)
    {
        var lines = new List<FeedLine>();
        foreach (var folder in s.Folders)
        {
            lines.Add(new FeedLine(true, folder, null, 0));
            lines.AddRange(In(s, folder).Select(f => new FeedLine(false, folder, f, 1)));
        }
        lines.AddRange(s.List.Where(f => f.Folder.Length == 0).Select(f => new FeedLine(false, "", f, 0)));
        return lines;
    }

    /// <summary>Moves a feed one place up or down among the feeds of its own folder (Settings → Feeds → Your feeds).</summary>
    public static bool Step(FeedSettings s, string id, int by)
    {
        if (Find(s, id) is not { } feed) return false;
        var peers = In(s, feed.Folder);
        var at = peers.IndexOf(feed);
        var to = at + by;
        if (to < 0 || to >= peers.Count) return false;
        var a = s.List.IndexOf(feed);
        var b = s.List.IndexOf(peers[to]);
        (s.List[a], s.List[b]) = (s.List[b], s.List[a]);
        return true;
    }

    // ───────────────────────── the list of feeds as a file (OPML) ─────────────────────────

    /// <summary>"Save the list of feeds…": the OPML file other feed readers read.</summary>
    public static string ToOpml(FeedSettings s, DateTimeOffset now)
    {
        XElement Outline(Feed f) => new("outline",
            new XAttribute("type", "rss"), new XAttribute("text", f.Name), new XAttribute("title", f.Name), new XAttribute("xmlUrl", f.Url),
            f.Site.Length > 0 ? new XAttribute("htmlUrl", f.Site) : null);
        var body = new XElement("body");
        foreach (var folder in s.Folders)
            body.Add(new XElement("outline", new XAttribute("text", folder), new XAttribute("title", folder), In(s, folder).Select(Outline)));
        body.Add(s.List.Where(f => f.Folder.Length == 0).Select(Outline));
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("opml", new XAttribute("version", "2.0"),
                new XElement("head", new XElement("title", "Magpie feeds"), new XElement("dateCreated", now.ToUniversalTime().ToString("r"))),
                body));
        using var w = new Utf8Writer();
        doc.Save(w);
        return w.ToString();
    }

    private sealed class Utf8Writer : StringWriter
    {
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
    }

    /// <summary>The feeds a list file names, each with the folder it sits in (folders inside folders become the
    /// outer one: Magpie's folders are one level deep). Throws <see cref="FeedFormatException"/> when the file is
    /// not a list of feeds.</summary>
    public static List<Feed> FromOpml(string text, FeedSettings s)
    {
        XDocument doc;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = FeedParser.MaxChars };
            using var reader = XmlReader.Create(new StringReader((text ?? "").TrimStart('\uFEFF', ' ', '\r', '\n', '\t')), settings);
            doc = XDocument.Load(reader);
        }
        catch (XmlException) { throw new FeedFormatException(FeedText.NotAList); }
        var body = doc.Root?.Name.LocalName == "opml" ? doc.Root.Elements().FirstOrDefault(e => e.Name.LocalName == "body") : null;
        if (body == null) throw new FeedFormatException(FeedText.NotAList);
        var feeds = new List<Feed>();
        void Walk(XElement parent, string folder)
        {
            foreach (var o in parent.Elements().Where(e => e.Name.LocalName == "outline"))
            {
                var name = ((string?)o.Attribute("text") ?? (string?)o.Attribute("title") ?? "").Trim();
                var url = ((string?)o.Attribute("xmlUrl") ?? "").Trim();
                if (url.Length > 0)
                {
                    if (TidyAddress(url) is { } whole) feeds.Add(NewFeed(s, whole, name, (string?)o.Attribute("htmlUrl") ?? "", folder));
                }
                else Walk(o, folder.Length > 0 ? folder : name);
            }
        }
        Walk(body, "");
        return feeds;
    }

    /// <summary>"Bring in a list of feeds…": adds the feeds that are not here yet. Returns how many were added and
    /// how many were already here.</summary>
    public static (List<Feed> Added, int Already) BringIn(FeedSettings s, IEnumerable<Feed> fromFile)
    {
        var added = new List<Feed>();
        var already = 0;
        foreach (var f in fromFile)
        {
            if (Add(s, f, out _) is { } feed) added.Add(feed); else already++;
        }
        return (added, already);
    }
}
