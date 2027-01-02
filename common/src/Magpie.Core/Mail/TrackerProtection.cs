using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Magpie.Core.Settings;

namespace Magpie.Core.Mail;

/// <summary>Design TP1 (row 1): the three signs that make a picture from the internet a tracker. One is enough.</summary>
public enum TrackerKind
{
    /// <summary>Its host — and where the list says so its path — is a line of <see cref="TrackerList"/>.</summary>
    Known,
    /// <summary>Nobody could see it: 2 × 2 or smaller, a side of 0, or hidden by a style.</summary>
    Invisible,
    /// <summary>Its address holds one of the user's own email addresses.</summary>
    CarriesAddress,
}

/// <summary>
/// One tracker found in an email. Only the host is kept, never the whole address — that holds the reader's personal
/// code (row 11). <paramref name="Service"/> is the service's name for <see cref="TrackerKind.Known"/>, "" otherwise.
/// </summary>
public sealed record TrackerHit(TrackerKind Kind, string Host, string Service = "");

/// <summary>One line of <see cref="TrackerList"/>: the host (it and everything under it), the start of the path
/// ("" = any picture from that host) and the name shown on the card.</summary>
public sealed record TrackerService(string Host, string Path, string Name)
{
    /// <summary>Does a picture at this host and path belong to the line. Host and path are both checked, so the
    /// service's ordinary pictures still show.</summary>
    public bool Matches(string host, string path)
    {
        var h = (host ?? "").Trim().TrimEnd('.');
        if (!h.Equals(Host, StringComparison.OrdinalIgnoreCase) && !h.EndsWith("." + Host, StringComparison.OrdinalIgnoreCase)) return false;
        return Path.Length == 0 || (path ?? "").StartsWith(Path, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Design TP1, question 3 option A: a short list written for Magpie — the "opened" picture addresses of well-known
/// newsletter and sales-mail services, one line each. It is not copied from any public list (their licences, design
/// doubt 5) and nothing is looked up on the internet: the list comes with a release. A line names a path wherever the
/// host serves other pictures too. What the list misses is left to the other two signs.
/// </summary>
public static class TrackerList
{
    public static readonly IReadOnlyList<TrackerService> Entries = new TrackerService[]
    {
        new("list-manage.com", "/track/open.php", "Mailchimp"),
        new("mandrillapp.com", "/track/open.php", "Mailchimp Transactional"),
        new("sendgrid.net", "/wf/open", "SendGrid"),
        new("track.hubspot.com", "/__ptq.gif", "HubSpot"),
        new("rs6.net", "/on.jsp", "Constant Contact"),
        new("exct.net", "/open.aspx", "Salesforce Marketing Cloud"),
        new("awstrack.me", "", "Amazon SES"),
        new("google-analytics.com", "", "Google Analytics"),
        new("api.mixpanel.com", "/track", "Mixpanel"),
        new("mailtrack.io", "/trace/", "Mailtrack"),
        new("mailfoogae.appspot.com", "", "Streak"),
        new("t.yesware.com", "", "Yesware"),
    };

    /// <summary>The line a host and path belong to, or null.</summary>
    public static TrackerService? Find(string host, string path) => Entries.FirstOrDefault(e => e.Matches(host, path));

    /// <summary>The line a picture's address belongs to, or null (also for an address that is not on the internet).</summary>
    public static TrackerService? Find(string? address) =>
        TrackerProtection.TryParse(address, out var uri) ? Find(uri.IdnHost, uri.AbsolutePath) : null;
}

/// <summary>
/// What the email's HTML says about one picture, as plain text — no parsed-HTML types, so it can be filled from any
/// reader of the HTML (<see cref="Of"/> fills it from a parsed element). Sizes are the attributes as written
/// ("1", "1px", "100%"); styles are the text of <c>style</c> attributes.
/// </summary>
/// <param name="Width">The picture's <c>width</c> attribute, or null.</param>
/// <param name="Height">The picture's <c>height</c> attribute, or null.</param>
/// <param name="Style">The picture's own <c>style</c> attribute, or null.</param>
/// <param name="AncestorStyles">The <c>style</c> attributes of everything the picture sits inside, the nearest first
/// (the order matters for <c>visibility</c>, which something nearer can take back).</param>
/// <param name="IsBackground">A CSS background (or a <c>background</c> attribute): it has no size to read, so it is
/// never "invisible" — only the list and the address are checked (row 6).</param>
public sealed record PictureFacts(string? Width = null, string? Height = null, string? Style = null,
    IReadOnlyList<string>? AncestorStyles = null, bool IsBackground = false)
{
    /// <summary>A picture the HTML says nothing about.</summary>
    public static PictureFacts None { get; } = new();
    /// <summary>A CSS background picture.</summary>
    public static PictureFacts Background { get; } = new(IsBackground: true);

    /// <summary>Reads a parsed picture element: its width, height and style, and the styles of what it sits inside.</summary>
    public static PictureFacts Of(AngleSharp.Dom.IElement element)
    {
        var above = new List<string>();
        for (var p = element.ParentElement; p != null; p = p.ParentElement)
        {
            var style = p.GetAttribute("style");
            if (!string.IsNullOrWhiteSpace(style)) above.Add(style);
        }
        return new PictureFacts(element.GetAttribute("width"), element.GetAttribute("height"), element.GetAttribute("style"), above);
    }
}

/// <summary>What is done with one picture: does the page ask for it, and the tracker it is (null = an ordinary picture).</summary>
public readonly record struct PictureVerdict(bool Loads, TrackerHit? Tracker);

/// <summary>
/// Design TP1: what one email's page may ask the internet for. Made for each email (the sender differs) and handed to
/// the code that builds the page. A picture that is not a tracker follows <see cref="AllowPictures"/>; a tracker
/// loads only when pictures load AND its sender is allowed (rows 7, 12, 13). With <see cref="BlockTrackers"/> off
/// nothing is looked for and everything is as before TP1 (row 22).
/// </summary>
public sealed record PicturePolicy
{
    private readonly IReadOnlyCollection<string> _mine = Array.Empty<string>();
    private OwnAddresses? _own;

    /// <summary>Pictures from the internet show (Load images, a trusted sender, "Always load").</summary>
    public bool AllowPictures { get; init; }
    /// <summary>The setting "Block trackers": trackers are looked for and named.</summary>
    public bool BlockTrackers { get; init; } = true;
    /// <summary>Every address of the user — all accounts and aliases (<c>MailEngine.MyAddresses</c>).</summary>
    public IReadOnlyCollection<string> MyAddresses
    {
        get => _mine;
        init { _mine = value ?? Array.Empty<string>(); _own = null; }
    }
    /// <summary>This sender's trackers are allowed: the sender is on the list, or "Allow once" was clicked for the
    /// conversation. They are still found and named, so the chip can say "3 trackers allowed".</summary>
    public bool AllowedSender { get; init; }
    /// <summary>"Allow once" was clicked for the open conversation (it sets <see cref="AllowPictures"/> and
    /// <see cref="AllowedSender"/> too): the card then offers "Block again".</summary>
    public bool AllowedOnce { get; init; }

    /// <summary>Nothing from the internet: pictures wait, trackers are blocked.</summary>
    public static PicturePolicy BlockAll { get; } = new();
    /// <summary>Pictures show, trackers stay blocked.</summary>
    public static PicturePolicy ShowPictures { get; } = new() { AllowPictures = true };
    /// <summary>Pictures and trackers show ("Allow once", or an allowed sender whose pictures show).</summary>
    public static PicturePolicy ShowEverything { get; } = new() { AllowPictures = true, AllowedSender = true };
    /// <summary>As before TP1 ("Block trackers" off): pictures as asked, nothing is looked for.</summary>
    public static PicturePolicy AsBefore(bool allowPictures) => new() { AllowPictures = allowPictures, BlockTrackers = false };

    /// <summary>
    /// The policy for one email from the settings. <paramref name="picturesShown"/> is the reader's own answer
    /// (see <see cref="TrackerProtection.PicturesShow"/>); <paramref name="allowedOnce"/> is "Allow once", which
    /// shows pictures and trackers alike. In Spam, with "In Spam, load nothing from the internet" on, the sender
    /// list does not count (row 18).
    /// </summary>
    public static PicturePolicy For(TrackerSettings settings, bool picturesShown, IReadOnlyCollection<string>? myAddresses,
        string? sender, bool allowedOnce = false, bool inSpam = false) => new()
    {
        AllowPictures = picturesShown || allowedOnce,
        BlockTrackers = settings.Block,
        MyAddresses = myAddresses ?? Array.Empty<string>(),
        AllowedSender = allowedOnce || (!(inSpam && settings.HoldSpam) && settings.Allows(sender)),
        AllowedOnce = allowedOnce,
    };

    /// <summary>
    /// The policy for the email that a reply or a forward quotes (row 15): its pictures stay as they are for the
    /// people the draft goes to, its trackers are left out — unless this sender's trackers are allowed for good, or
    /// "Block trackers" is off (then the quote is as before TP1).
    /// </summary>
    public static PicturePolicy ForQuote(TrackerSettings settings, IReadOnlyCollection<string>? myAddresses, string? sender, bool inSpam = false) =>
        For(settings, picturesShown: true, myAddresses, sender, allowedOnce: false, inSpam);

    /// <summary>Trackers load with the pictures: the chip is the amber "allowed" one.</summary>
    public bool TrackersLoad => AllowPictures && (AllowedSender || !BlockTrackers);

    /// <summary>The tracker a picture is, or null. Always null with <see cref="BlockTrackers"/> off.</summary>
    public TrackerHit? Classify(string? address, PictureFacts? facts = null) =>
        BlockTrackers ? TrackerProtection.ClassifyWith(address, facts, _own ??= new OwnAddresses(_mine)) : null;

    /// <summary>Does the page ask for a picture from the internet that is this tracker (null = an ordinary picture).</summary>
    public bool Loads(TrackerHit? tracker) => AllowPictures && (tracker == null || !BlockTrackers || AllowedSender);

    /// <summary>Both answers for one picture. A picture that is not from the internet always loads and is never a tracker.</summary>
    public PictureVerdict Judge(string? address, PictureFacts? facts = null)
    {
        if (!TrackerProtection.IsRemote(address)) return new PictureVerdict(true, null);
        var hit = Classify(address, facts);
        return new PictureVerdict(Loads(hit), hit);
    }

    /// <summary>The choices as a few letters, for a page's fingerprint: a page built under another policy is built again (row 25).</summary>
    public string Key => $"tp{(AllowPictures ? 1 : 0)}{(BlockTrackers ? 1 : 0)}{(AllowedSender ? 1 : 0)}{(AllowedOnce ? 1 : 0)}.{_mine.Count}.{MineSum():x}";

    /// <summary>The user's addresses as one number — the same in every run and whatever their order or letter
    /// case — so a changed alias builds the page again too. The addresses themselves are not in the key.</summary>
    private uint MineSum()
    {
        uint sum = 0;
        foreach (var address in _mine)
        {
            uint h = 2166136261;
            foreach (var c in (address ?? "").Trim().ToLowerInvariant()) h = (h ^ c) * 16777619;
            sum += h;
        }
        return sum;
    }

    public bool Equals(PicturePolicy? other) =>
        other != null && AllowPictures == other.AllowPictures && BlockTrackers == other.BlockTrackers && AllowedSender == other.AllowedSender
        && AllowedOnce == other.AllowedOnce && _mine.SequenceEqual(other._mine, StringComparer.OrdinalIgnoreCase);

    public override int GetHashCode() => HashCode.Combine(AllowPictures, BlockTrackers, AllowedSender, AllowedOnce, _mine.Count);
}

/// <summary>
/// Design TP1 (row 9): the trackers of one email, counted by their different addresses — a picture used five times
/// counts once. The addresses themselves are only compared, never given out.
/// </summary>
public sealed class TrackerTally
{
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly List<TrackerHit> _hits = new();

    /// <summary>Notes a tracker. False when a picture with the same address was counted already.</summary>
    public bool Add(string? address, TrackerHit hit)
    {
        if (!_seen.Add(TrackerProtection.AddressKey(address))) return false;
        _hits.Add(hit);
        return true;
    }

    /// <summary>One hit for each different address, in the order they were found: the lines of the card.</summary>
    public IReadOnlyList<TrackerHit> Hits => _hits;
    /// <summary>The number on the chip.</summary>
    public int Count => _hits.Count;
}

/// <summary>Design TP1 (row 17): what the second lock said about one request.</summary>
public enum GuardVerdict
{
    /// <summary>The request goes ahead.</summary>
    Allow,
    /// <summary>Refused: from the internet, and not a picture.</summary>
    NotAPicture,
    /// <summary>Refused: a picture from the internet while no email of the page shows its pictures.</summary>
    PicturesHeld,
    /// <summary>Refused: a picture whose address makes it a tracker, while trackers are blocked.</summary>
    Tracker,
}

/// <summary>
/// Design TP1 (row 17): what the second lock needs to know about the page that is shown — made from the policies of
/// its emails (<see cref="Of"/>) and kept with the page (<see cref="ReaderPage.Guard"/>). A request cannot be traced
/// back to one email, so the lock goes by the page: pictures load when any of its emails shows its pictures, and
/// trackers are refused only while none of its emails lets trackers load.
/// </summary>
/// <param name="PicturesLoad">An email of the page shows its pictures from the internet.</param>
/// <param name="TrackersLoad">An email of the page lets trackers load (an allowed sender, "Allow once", or "Block trackers" off).</param>
/// <param name="Classifier">A policy of the page that looks for trackers (it knows the user's addresses); null when none does.</param>
public sealed record PageGuard(bool PicturesLoad, bool TrackersLoad, PicturePolicy? Classifier = null)
{
    /// <summary>Nothing from the internet: a page with no email, or one whose pictures all wait.</summary>
    public static PageGuard Closed { get; } = new(false, false);

    /// <summary>The state of a page from the policies of its emails.</summary>
    public static PageGuard Of(IEnumerable<PicturePolicy?>? policies)
    {
        bool pictures = false, trackers = false;
        PicturePolicy? classifier = null;
        foreach (var policy in policies ?? Array.Empty<PicturePolicy?>())
        {
            if (policy == null) continue;
            pictures |= policy.AllowPictures;
            trackers |= policy.TrackersLoad;
            if (policy.BlockTrackers) classifier ??= policy;
        }
        return pictures ? new PageGuard(true, trackers, classifier) : Closed;
    }

    /// <summary>The state of one email's page (a saved PDF of one email).</summary>
    public static PageGuard Of(PicturePolicy? policy) => Of(new[] { policy });
}

/// <summary>An address found in CSS by <see cref="TrackerProtection.CssAddresses"/>: the address as the browser
/// would read it, and where its <c>url(…)</c> (or quoted text) stands in the CSS.</summary>
public readonly record struct CssAddress(string Address, int Start, int Length);

/// <summary>
/// Design TP1 (queue 68, issue #77): tells a tracker from a picture. Everything is decided on this computer from the
/// email's own HTML and the user's own addresses; nothing is looked up. Not a tracker (row 5): a picture inside the
/// email, an ordinary picture with a size (a 600 × 1 line stays), and a picture with no size in the HTML from a host
/// that is not on the list and without the user's address — its size cannot be known without asking for it.
/// </summary>
public static class TrackerProtection
{
    /// <summary>
    /// Is the address one the page would ask the internet for: http, https, or one that starts with "//" (the
    /// reading page is served over https, so that is asked for over https). Read as a browser reads it — spaces
    /// around it, line breaks inside it and "\" for "/" do not hide it. cid:, data: and anything else is not.
    /// </summary>
    public static bool IsRemote(string? address)
    {
        var a = Tidy(address);
        return a.StartsWith("//", StringComparison.Ordinal)
            || a.StartsWith("http:", StringComparison.OrdinalIgnoreCase) || a.StartsWith("https:", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The host of a picture's address in small letters — all the card ever shows of it. "" when it has none.</summary>
    public static string HostOf(string? address) => TryParse(address, out var uri) ? uri.IdnHost.ToLowerInvariant() : "";

    /// <summary>
    /// Row 1: the tracker a picture is, or null. One sign is enough; when several fit, the one that says most is
    /// named — the list first, then the user's address, then "invisible". An address that is not on the internet is
    /// never a tracker. <paramref name="facts"/> null = nothing is known about the element.
    /// </summary>
    public static TrackerHit? Classify(string? address, PictureFacts? facts, IEnumerable<string>? myAddresses) =>
        ClassifyWith(address, facts, new OwnAddresses(myAddresses));

    internal static TrackerHit? ClassifyWith(string? address, PictureFacts? facts, OwnAddresses own)
    {
        if (!IsRemote(address)) return null;
        var host = HostOf(address);
        if (TrackerList.Find(address) is { } service) return new TrackerHit(TrackerKind.Known, host, service.Name);
        if (own.In(address)) return new TrackerHit(TrackerKind.CarriesAddress, host);
        facts ??= PictureFacts.None;
        if (!facts.IsBackground && IsInvisible(facts.Width, facts.Height, facts.Style, facts.AncestorStyles))
            return new TrackerHit(TrackerKind.Invisible, host);
        return null;
    }

    /// <summary>
    /// Row 3: nobody could see the picture. Its width and height are both 2 or less, or one of them is 0 — read from
    /// the attributes or, where its own style names a size, from the style — or it, or anything it sits inside, is
    /// hidden by a style (display:none, visibility:hidden, opacity:0). A size that is not in pixels ("100%", "auto")
    /// is not known, so it is never small. Rules in the email's stylesheet are not read (left out of the first build).
    /// <para>The three styles are read the way a browser reads them. display:none and opacity:0 hide everything
    /// inside them, whatever the picture says. visibility is handed down and can be taken back: the nearest element
    /// that names it decides, the picture itself first — a picture that says "visible" inside something hidden is
    /// seen, so it is not a tracker for that. <paramref name="ancestorStyles"/> must be the nearest first.</para>
    /// </summary>
    public static bool IsInvisible(string? width, string? height, string? style = null, IEnumerable<string?>? ancestorStyles = null)
    {
        var own = Declarations(style);
        var above = (ancestorStyles ?? Array.Empty<string?>()).Select(Declarations).ToList();
        if (Removes(own) || above.Any(Removes)) return true;
        if (HiddenByVisibility(above.Prepend(own))) return true;
        var w = own.TryGetValue("width", out var styleWidth) ? Pixels(styleWidth, attribute: false) : Pixels(width, attribute: true);
        var h = own.TryGetValue("height", out var styleHeight) ? Pixels(styleHeight, attribute: false) : Pixels(height, attribute: true);
        return w == 0 || h == 0 || (w <= 2 && h <= 2);
    }

    /// <inheritdoc cref="IsInvisible(string?, string?, string?, IEnumerable{string?}?)"/>
    public static bool IsInvisible(PictureFacts facts) =>
        !facts.IsBackground && IsInvisible(facts.Width, facts.Height, facts.Style, facts.AncestorStyles);

    /// <summary>
    /// Row 4: the picture's address holds one of the user's addresses — plain, percent-encoded, as base64 (the
    /// standard or the web-safe letters, with or without the "=" at the end, on its own or inside a longer code), or
    /// as the MD5, SHA-1 or SHA-256 of the address in small letters, written in hex. Every address is tried; letter
    /// case does not matter.
    /// </summary>
    public static bool CarriesAddress(string? pictureAddress, IEnumerable<string>? myAddresses) =>
        new OwnAddresses(myAddresses).In(pictureAddress);

    /// <summary>Row 9: how many different addresses — the number on the chip. Host and http / https are compared
    /// without regard to letter case; the rest letter for letter.</summary>
    public static int CountDistinct(IEnumerable<string?>? addresses) =>
        (addresses ?? Array.Empty<string?>()).Select(AddressKey).Where(k => k.Length > 0).Distinct(StringComparer.Ordinal).Count();

    /// <summary>
    /// Row 18 on top of the rule pictures have had since 1.0.0: do an email's pictures show without asking. "Load
    /// images" for the open conversation always works. Otherwise "Always load", or "Ask" with every sender of the
    /// conversation trusted — but never in Spam while "In Spam, load nothing from the internet" is on.
    /// </summary>
    public static bool PicturesShow(RemoteImages setting, bool loadedOnce, bool everySenderTrusted, bool inSpam, bool holdSpam) =>
        loadedOnce || (!(inSpam && holdSpam) && (setting == RemoteImages.Always || (setting == RemoteImages.Ask && everySenderTrusted)));

    /// <summary>
    /// Row 17, the second lock: may the reading page ask for this address. Asked for every request the page makes,
    /// after the HTML has already been cleaned — so it only ever says no when the cleaning missed something.
    /// <list type="bullet">
    /// <item>An address that is not http or https (data:, blob:, about:), and the app's own page host
    /// (<paramref name="ownHost"/>), are never refused.</item>
    /// <item>Anything from the internet that is not a picture is refused, always: the page has no use for it.</item>
    /// <item>A picture from the internet is refused while no email of the page shows its pictures.</item>
    /// <item>With pictures showing and trackers blocked, a picture is refused when its address alone makes it a
    /// tracker — it is on Magpie's list or carries one of the user's addresses. A size cannot be known here, so an
    /// "invisible picture" is left to the cleaning.</item>
    /// </list>
    /// <paramref name="page"/> null = nothing is known about the page: as <see cref="PageGuard.Closed"/>.
    /// </summary>
    public static GuardVerdict Guard(string? address, bool isPicture, string? ownHost, PageGuard? page)
    {
        if (!IsRemote(address)) return GuardVerdict.Allow;
        var host = HostOf(address);
        if (host.Length > 0 && !string.IsNullOrWhiteSpace(ownHost) && string.Equals(host, ownHost.Trim(), StringComparison.OrdinalIgnoreCase))
            return GuardVerdict.Allow;
        if (!isPicture) return GuardVerdict.NotAPicture;
        page ??= PageGuard.Closed;
        if (!page.PicturesLoad) return GuardVerdict.PicturesHeld;
        if (!page.TrackersLoad && page.Classifier?.Classify(address, PictureFacts.Background) != null) return GuardVerdict.Tracker;
        return GuardVerdict.Allow;
    }

    /// <inheritdoc cref="Guard"/>
    public static bool GuardAllows(string? address, bool isPicture, string? ownHost, PageGuard? page) =>
        Guard(address, isPicture, ownHost, page) == GuardVerdict.Allow;

    /// <summary>
    /// The picture addresses in a piece of CSS — a <c>style</c> attribute (already HTML-decoded) or the text of a
    /// <c>style</c> element, as the sanitiser writes it: every <c>url(…)</c>, quoted or not, and every quoted
    /// address inside <c>image-set(…)</c>. Every kind of address is given (check <see cref="IsRemote"/>); Start and
    /// Length cover the whole <c>url(…)</c>, so a caller can replace from the last one backwards.
    /// </summary>
    public static IReadOnlyList<CssAddress> CssAddresses(string? css)
    {
        var found = new List<CssAddress>();
        if (string.IsNullOrEmpty(css)) return found;
        var inSet = new List<bool>();   // one for each open bracket: is it image-set(
        int i = 0, n = css.Length;
        while (i < n)
        {
            var c = css[i];
            if (c == '/' && i + 1 < n && css[i + 1] == '*')
            {
                var end = css.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? n : end + 2;
            }
            else if (c is '"' or '\'')
            {
                var start = i;
                var text = ReadCssString(css, ref i);
                if (inSet.Count > 0 && inSet[^1]) found.Add(new CssAddress(text.Trim(), start, i - start));
            }
            else if (c == '(')
            {
                if (EndsWithName(css, i, "url", allowPrefix: false))
                {
                    var start = i - 3;
                    i++;
                    while (i < n && char.IsWhiteSpace(css[i])) i++;
                    string text;
                    if (i < n && css[i] is '"' or '\'') text = ReadCssString(css, ref i);
                    else
                    {
                        var sb = new StringBuilder();
                        while (i < n && css[i] != ')' && !char.IsWhiteSpace(css[i])) sb.Append(ReadCssChar(css, ref i));
                        text = sb.ToString();
                    }
                    while (i < n && css[i] != ')') i++;
                    if (i < n) i++;
                    found.Add(new CssAddress(text.Trim(), start, i - start));
                }
                else
                {
                    inSet.Add(EndsWithName(css, i, "image-set", allowPrefix: true));
                    i++;
                }
            }
            else
            {
                if (c == ')' && inSet.Count > 0) inSet.RemoveAt(inSet.Count - 1);
                i++;
            }
        }
        return found;
    }

    // ---- addresses ----

    /// <summary>An address as a browser reads it before anything else: no spaces around it, no tabs or line breaks
    /// inside it, and "\" before the "?" taken as "/".</summary>
    internal static string Tidy(string? address)
    {
        var a = (address ?? "").Trim();
        if (a.Length == 0) return "";
        if (a.IndexOfAny(new[] { '\t', '\r', '\n' }) >= 0) a = a.Replace("\t", "").Replace("\r", "").Replace("\n", "");
        if (a.Contains('\\'))
        {
            var stop = a.IndexOfAny(new[] { '?', '#' });
            a = stop < 0 ? a.Replace('\\', '/') : a[..stop].Replace('\\', '/') + a[stop..];
        }
        return a;
    }

    /// <summary>The address as a full http / https address, when it is one on the internet.</summary>
    internal static bool TryParse(string? address, out Uri uri)
    {
        uri = null!;
        if (!IsRemote(address)) return false;
        var a = Tidy(address);
        // "//host/…" is asked for over https; "https:host", "https:/host" and "https:///host" all mean "https://host".
        var colon = a.StartsWith("//", StringComparison.Ordinal) ? -1 : a.IndexOf(':');
        var scheme = colon < 0 ? "https" : a[..colon].ToLowerInvariant();
        var rest = a[(colon + 1)..].TrimStart('/');
        if (!Uri.TryCreate(scheme + "://" + rest, UriKind.Absolute, out var parsed) || parsed.Host.Length == 0) return false;
        uri = parsed;
        return true;
    }

    /// <summary>What two spellings of one address share, for counting: the full address with host and scheme in
    /// small letters; the tidied text when it cannot be read as an address.</summary>
    internal static string AddressKey(string? address) => TryParse(address, out var uri) ? uri.AbsoluteUri : Tidy(address);

    // ---- styles and sizes ----

    /// <summary>The declarations of a style attribute by name; a later one wins unless an earlier one is !important.</summary>
    internal static Dictionary<string, string> Declarations(string? style)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(style)) return found;
        var important = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Take(string declaration)
        {
            var colon = declaration.IndexOf(':');
            if (colon <= 0) return;
            var name = declaration[..colon].Trim();
            var value = declaration[(colon + 1)..].Trim();
            var bang = value.LastIndexOf('!');
            var strong = bang >= 0 && value[(bang + 1)..].Trim().Equals("important", StringComparison.OrdinalIgnoreCase);
            if (strong) value = value[..bang].Trim();
            if (name.Length == 0 || (important.Contains(name) && !strong)) return;
            if (strong) important.Add(name);
            found[name] = value;
        }

        int depth = 0, start = 0;
        var quote = '\0';
        for (var i = 0; i < style.Length; i++)
        {
            var c = style[i];
            if (quote != '\0') { if (c == '\\') i++; else if (c == quote) quote = '\0'; }
            else if (c is '"' or '\'') quote = c;
            else if (c == '(') depth++;
            else if (c == ')') { if (depth > 0) depth--; }
            else if (c == ';' && depth == 0) { Take(style[start..i]); start = i + 1; }
        }
        if (start < style.Length) Take(style[start..]);
        return found;
    }

    /// <summary>display:none or opacity:0: nothing inside such an element is seen, and nothing inside can change that.</summary>
    private static bool Removes(Dictionary<string, string> style) =>
        (style.TryGetValue("display", out var display) && display.Equals("none", StringComparison.OrdinalIgnoreCase))
        || (style.TryGetValue("opacity", out var opacity) && Number(opacity, out _) == 0);

    /// <summary>
    /// visibility for a picture, from its own style and the styles above it, the nearest first. The first that names
    /// a value decides: "hidden" (and "collapse", which is "hidden" for everything but table rows and columns) hides,
    /// "visible" and "initial" show. "inherit", "unset", "revert" and a word CSS does not know name nothing, so what
    /// is further out decides; with nothing named the picture is seen.
    /// </summary>
    private static bool HiddenByVisibility(IEnumerable<Dictionary<string, string>> nearestFirst)
    {
        foreach (var style in nearestFirst)
        {
            if (!style.TryGetValue("visibility", out var value)) continue;
            switch (value.Trim().ToLowerInvariant())
            {
                case "hidden" or "collapse": return true;
                case "visible" or "initial": return false;
            }
        }
        return false;
    }

    /// <summary>A size in pixels, or null when it is not known. 0 is 0 in any unit; a number with no unit or "px" is
    /// pixels; an attribute is read the way HTML reads it ("2x" is 2), except a percentage.</summary>
    internal static double? Pixels(string? value, bool attribute)
    {
        var n = Number(value, out var unit);
        if (n == null || n < 0) return null;
        if (n == 0 || unit.Length == 0 || unit == "px") return n;
        return attribute && !unit.StartsWith('%') ? n : null;
    }

    private static double? Number(string? value, out string unit)
    {
        unit = "";
        var v = (value ?? "").Trim().ToLowerInvariant();
        var i = v.Length > 0 && v[0] is '+' or '-' ? 1 : 0;
        var digits = i;
        while (i < v.Length && (char.IsAsciiDigit(v[i]) || v[i] == '.')) i++;
        if (i == digits || !double.TryParse(v[..i], NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) return null;
        unit = v[i..].Trim();
        return n;
    }

    // ---- CSS text ----

    private static bool EndsWithName(string css, int bracket, string name, bool allowPrefix)
    {
        var start = bracket - name.Length;
        if (start < 0 || string.Compare(css, start, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) != 0) return false;
        if (start == 0) return true;
        var before = css[start - 1];
        return allowPrefix ? !(char.IsLetterOrDigit(before) || before == '_') : !(char.IsLetterOrDigit(before) || before is '_' or '-');
    }

    /// <summary>Reads a quoted CSS text from its opening quote; leaves <paramref name="i"/> after the closing one.</summary>
    private static string ReadCssString(string css, ref int i)
    {
        var quote = css[i++];
        var sb = new StringBuilder();
        while (i < css.Length && css[i] != quote) sb.Append(ReadCssChar(css, ref i));
        if (i < css.Length) i++;
        return sb.ToString();
    }

    /// <summary>One character of CSS text, with "\2f " and "\)" escapes worked out.</summary>
    private static string ReadCssChar(string css, ref int i)
    {
        var c = css[i++];
        if (c != '\\' || i >= css.Length) return c.ToString();
        var hex = 0;
        while (hex < 6 && i + hex < css.Length && Uri.IsHexDigit(css[i + hex])) hex++;
        if (hex == 0)
        {
            var next = css[i++];
            return next is '\n' or '\r' ? "" : next.ToString();
        }
        var code = int.Parse(css.AsSpan(i, hex), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        i += hex;
        if (i < css.Length && char.IsWhiteSpace(css[i])) i++;
        return code is > 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? char.ConvertFromUtf32(code) : "\uFFFD";
    }
}

/// <summary>The user's addresses, made ready once for looking them up in many picture addresses (row 4).</summary>
internal sealed class OwnAddresses
{
    private readonly string[] _plain;    // as bytes read one letter each, so a decoded code can be searched
    private readonly string[] _hashes;   // hex, small letters

    public OwnAddresses(IEnumerable<string>? addresses)
    {
        var mine = (addresses ?? Array.Empty<string>()).Select(a => (a ?? "").Trim().ToLowerInvariant())
            .Where(a => a.Length >= 3 && a.Contains('@')).Distinct(StringComparer.Ordinal).ToList();
        _plain = mine.Select(a => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(a))).Concat(mine).Distinct(StringComparer.Ordinal).ToArray();
        _hashes = mine.SelectMany(a =>
        {
            var bytes = Encoding.UTF8.GetBytes(a);
            return new[] { Hex(MD5.HashData(bytes)), Hex(SHA1.HashData(bytes)), Hex(SHA256.HashData(bytes)) };
        }).ToArray();
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    /// <summary>Does the picture's address hold one of the addresses, in any of the ways of row 4.</summary>
    public bool In(string? pictureAddress)
    {
        if (_plain.Length == 0 || string.IsNullOrEmpty(pictureAddress)) return false;
        var form = pictureAddress;
        // As written, then percent-decoded — twice more, for an address that was encoded twice.
        for (var round = 0; round < 3; round++)
        {
            if (Holds(form)) return true;
            if (!form.Contains('%')) break;
            string decoded;
            try { decoded = Uri.UnescapeDataString(form); } catch (UriFormatException) { break; }
            if (decoded == form) break;
            form = decoded;
        }
        return false;
    }

    private bool Holds(string text)
    {
        foreach (var a in _plain) if (text.Contains(a, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var h in _hashes) if (text.Contains(h, StringComparison.OrdinalIgnoreCase)) return true;
        // Base64: every run of its letters is decoded from each of the four places a code can start at.
        var i = 0;
        while (i < text.Length)
        {
            if (!IsBase64(text[i])) { i++; continue; }
            var start = i;
            while (i < text.Length && IsBase64(text[i])) i++;
            if (i - start < 8) continue;
            for (var offset = 0; offset < 4; offset++)
            {
                var decoded = Decode(text.AsSpan(start + offset, i - start - offset));
                foreach (var a in _plain) if (decoded.Contains(a, StringComparison.OrdinalIgnoreCase)) return true;
            }
        }
        return false;
    }

    private static bool IsBase64(char c) => char.IsAsciiLetterOrDigit(c) || c is '+' or '/' or '-' or '_';

    private static int Six(char c) => c switch
    {
        >= 'A' and <= 'Z' => c - 'A',
        >= 'a' and <= 'z' => c - 'a' + 26,
        >= '0' and <= '9' => c - '0' + 52,
        '+' or '-' => 62,
        _ => 63,
    };

    /// <summary>Base64 in either alphabet to text, one letter for each byte; what is left over at the end is dropped.</summary>
    private static string Decode(ReadOnlySpan<char> run)
    {
        var sb = new StringBuilder(run.Length * 3 / 4 + 1);
        int bits = 0, have = 0;
        foreach (var c in run)
        {
            bits = (bits << 6) | Six(c);
            have += 6;
            if (have < 8) continue;
            have -= 8;
            sb.Append((char)((bits >> have) & 0xFF));
        }
        return sb.ToString();
    }
}

/// <summary>
/// Design TP1: every word the user reads about trackers — the chip, its card, the bars, the toasts, Settings, the
/// "Senders you have allowed" window and Ctrl+K. The words never promise more than "trackers blocked" (design doubt 2).
/// </summary>
public static class TrackerText
{
    // ---- the three kinds, and a line of the card (rows 2–4, 11) ----
    public const string Known = "Known tracker";
    public const string Invisible = "Invisible picture";
    public const string CarriesAddress = "Carries your address";

    public static string Kind(TrackerKind kind) => kind switch
    {
        TrackerKind.Known => Known,
        TrackerKind.CarriesAddress => CarriesAddress,
        _ => Invisible,
    };

    /// <summary>"Known tracker · Mailchimp" · "Invisible picture · img.northwind.example": the kind, then the
    /// service's name or the host. Never the whole address.</summary>
    public static string Line(TrackerHit hit)
    {
        var what = hit.Kind == TrackerKind.Known && hit.Service.Length > 0 ? hit.Service : hit.Host;
        return what.Length == 0 ? Kind(hit.Kind) : $"{Kind(hit.Kind)} · {what}";
    }

    // ---- the chip (rows 9, 12, 28) ----
    /// <summary>"1 tracker blocked" · "3 trackers blocked"; after Allow once or for an allowed sender "3 trackers allowed".</summary>
    public static string Chip(int count, bool allowed = false) => $"{Counted(count)} {(allowed ? "allowed" : "blocked")}";
    public const string ChipTip = "Magpie did not load these. Click to see them.";
    /// <summary>The tip of the amber chip. Not in the design's table; it follows <see cref="ChipTip"/>.</summary>
    public const string ChipTipAllowed = "Magpie loaded these. Click to see them.";
    /// <summary>What a screen reader says for the chip: "3 trackers blocked. Show details."</summary>
    public static string Spoken(int count, bool allowed = false) => $"{Chip(count, allowed)}. Show details.";

    // ---- the card (rows 10, 12–14) ----
    public const string CardHeading = "Blocked in this email";
    public const string CardHeadingAllowed = "Allowed in this email";
    public const string CardFooter = "Decided on this computer. Nothing was looked up on the internet.";
    public const string AllowOnce = "Allow once";
    public const string BlockAgain = "Block again";
    /// <summary>Under "Block again", while the conversation is allowed once.</summary>
    public const string AllowedUntil = "Until you open another conversation.";
    public static string AlwaysAllow(string who) => $"Always allow trackers from {who}";
    /// <summary>The card's line for a sender who is on the list, where "Block again" would stand after Allow once.
    /// Not in the design's table; it follows <see cref="AllowedToast"/>.</summary>
    public static string AlwaysAllowed(string who) => $"Trackers from {who} are always allowed.";
    public static string AllowedToast(string who) => $"Trackers from {who} are allowed from now on.";
    public const string Undo = "Undo";
    public const string SettingsLink = "Tracker protection settings";

    // ---- "As a bar above the email" (row 29) and "Do not show" (row 30) ----
    /// <summary>"2 trackers blocked in this conversation." The "allowed" form is not in the design's table; it follows the chip.</summary>
    public static string Bar(int count, bool allowed = false) => $"{Chip(count, allowed)} in this conversation.";
    public const string Show = "Show";
    /// <summary>The line of the Details card: "Trackers blocked: 2". The "allowed" form follows the chip.</summary>
    public static string DetailsLine(int count, bool allowed = false) => $"Trackers {(allowed ? "allowed" : "blocked")}: {count}";

    // ---- Spam (row 18) ----
    /// <summary>The pictures bar in Spam; it has "Load images" and no "Always from this sender".</summary>
    public static string SpamBar(int pictures) => $"Pictures from the internet are blocked in Spam ({pictures}).";
    public const string LoadImages = "Load images";

    // ---- links (row 19) ----
    /// <summary>"Opened without 2 tracking additions."</summary>
    public static string LinkToast(int removed) => $"Opened without {removed} tracking {(removed == 1 ? "addition" : "additions")}.";
    public const string OpenOriginal = "Open original link";

    // ---- Settings → General, under "Pictures from the internet" (section 7) ----
    public const string BlockName = "Block trackers";
    public const string BlockCaption = "Hidden pictures that tell a sender you opened their email stay blocked, also when pictures are shown.";
    public const string BlockKeywords = "tracker tracking pixel spy opened read privacy hidden picture beacon";

    public const string NoticeName = "Show blocked trackers";
    public const string NoticeChip = "On the email (a small chip)";
    public const string NoticeBar = "As a bar above the email";
    public const string NoticeNone = "Do not show";
    public const string NoticeKeywords = "tracker chip bar count blocked notice show hide";
    /// <summary>The choices of "Show blocked trackers", in the order of the list.</summary>
    public static readonly IReadOnlyList<(TrackerNotice Value, string Label)> NoticeChoices = new[]
    {
        (TrackerNotice.Chip, NoticeChip), (TrackerNotice.Bar, NoticeBar), (TrackerNotice.None, NoticeNone),
    };
    public static string NoticeLabel(TrackerNotice notice) => notice switch
    {
        TrackerNotice.Bar => NoticeBar,
        TrackerNotice.None => NoticeNone,
        _ => NoticeChip,
    };

    public const string CleanLinksName = "Take tracking additions off links";
    public const string CleanLinksCaption = "Removes the extra codes shops and newsletters add to a link (utm_source, fbclid and the like) before it opens. Links that go through a newsletter service first are left as they are.";
    public const string CleanLinksKeywords = "link clean tracking utm fbclid gclid url strip privacy";

    public const string HoldSpamName = "In Spam, load nothing from the internet";
    public const string HoldSpamCaption = "Emails in Spam show their pictures only after Load images, whatever is chosen above.";
    public const string HoldSpamKeywords = "spam junk pictures images load block";

    public const string AllowedSendersName = "Senders you have allowed";
    public const string Manage = "Manage…";
    public const string AllowedSendersKeywords = "trusted senders always pictures trackers allowed list remove";

    // ---- the window "Senders you have allowed" (row 23) ----
    public const string WindowTitle = AllowedSendersName;
    public const string PicturesPart = "Pictures always shown";
    public const string TrackersPart = "Trackers allowed";
    public const string Nobody = "Nobody yet.";
    public const string Remove = "Remove";
    public const string Close = "Close";

    // ---- Ctrl+K (section 6) ----
    public const string PaletteSettings = SettingsLink;
    public const string PaletteSenders = AllowedSendersName;
    public const string PaletteShow = "Show blocked trackers";
    /// <summary>Why "Show blocked trackers" is greyed.</summary>
    public const string PaletteShowOff = "Open an email with blocked trackers first.";

    private static string Counted(int count) => count == 1 ? "1 tracker" : $"{count} trackers";
}
