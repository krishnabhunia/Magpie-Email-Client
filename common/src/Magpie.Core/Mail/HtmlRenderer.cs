using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using Ganss.Xss;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Mail;

public sealed class RenderMessage
{
    public MessageRow Row { get; init; } = new();
    public MessageBody? Body { get; init; }
    public Dictionary<string, string> InlineImages { get; init; } = new();
    public bool Expanded { get; init; }
    public bool IsMine { get; init; }
    /// <summary>Shown while the body is still being downloaded (design R1), e.g. "Downloading from Gmail…".</summary>
    public string LoadingText { get; init; } = "Downloading this message…";
    /// <summary>Why the body couldn't be downloaded; the page then offers "Try again".</summary>
    public string? LoadError { get; init; }
    /// <summary>Design DD1 (R3): "deletes in 3 days" on this email's header, when it has an auto-delete timer.</summary>
    public string? DeleteNote { get; init; }
    /// <summary>How close that is (red / amber / grey, as the list's tag).</summary>
    public DeleteUrgency DeleteUrgency { get; init; }
    /// <summary>Shown when pointing at the note: the full date and the rule.</summary>
    public string DeleteTip { get; init; } = "";
    /// <summary>Design AL1: "auto-deleted 21 Nov, 18:24" next to the date of an email that auto delete moved to Trash.</summary>
    public string? DeletedNote { get; init; }
    /// <summary>What pointing at that note says: the full date and time and the rule.</summary>
    public string DeletedTip { get; init; } = "";
    /// <summary>Trusted local SMTP result for a message sent on this PC; never inferred from incoming headers.</summary>
    public DeliveryReceiptResult? DeliveryReceipt { get; init; }
    /// <summary>Design RC1: where this email is kept, for its Details card ("Sent · you@gmail.com"); the row is left out when empty.</summary>
    public string KeptIn { get; init; } = "";
    /// <summary>
    /// Design TP1: what this email's page may ask the internet for — made for each email, because the sender
    /// differs (<see cref="PicturePolicy.For"/>). Null = the page's <c>allowRemote</c> as before TP1
    /// (<see cref="PicturePolicy.AsBefore"/>): nothing is looked for, no chip.
    /// </summary>
    public PicturePolicy? Policy { get; init; }
}

public sealed class RenderResult
{
    public string Html { get; init; } = "";
    /// <summary>Ordinary pictures from the internet that were held back, in all emails. Since design TP1 (row 8)
    /// a tracker is never counted: an email whose only internet picture is a tracker adds 0.</summary>
    public int BlockedImages { get; init; }
    /// <summary>Design TP1 (row 9): the emails of the page that have trackers, in the page's order; an email
    /// without any is not listed. Empty with "Block trackers" off.</summary>
    public IReadOnlyList<EmailTrackers> Trackers { get; init; } = Array.Empty<EmailTrackers>();
    /// <summary>Trackers that were kept from loading, all emails together: the number of the bar (row 29).</summary>
    public int TrackersBlocked => Trackers.Where(t => !t.Allowed).Sum(t => t.Count);
    /// <summary>Trackers that were let through (Allow once, an allowed sender), all emails together.</summary>
    public int TrackersAllowed => Trackers.Where(t => t.Allowed).Sum(t => t.Count);
}

/// <summary>Design TP1: the trackers of one email of a built page — what its chip and card say.</summary>
/// <param name="RowId">The email (<see cref="MessageRow.Id"/>): the id the page's <c>tpShow(id)</c> takes.</param>
/// <param name="Hits">One for each different address, in the order they were found. Only hosts, never an address.</param>
/// <param name="Allowed">They loaded: the chip is the amber "3 trackers allowed".</param>
public sealed record EmailTrackers(long RowId, IReadOnlyList<TrackerHit> Hits, bool Allowed)
{
    public int Count => Hits.Count;
}

/// <summary>One email body made safe under a <see cref="PicturePolicy"/> (design TP1, rows 6–9).</summary>
/// <param name="Html">Safe HTML for an iframe <c>srcdoc</c>.</param>
/// <param name="BlockedImages">Ordinary pictures from the internet that were held back; never a tracker.</param>
/// <param name="Trackers">The trackers found, one for each different address — also those the policy let load.</param>
public sealed record SanitizedBody(string Html, int BlockedImages, IReadOnlyList<TrackerHit> Trackers)
{
    public static SanitizedBody Empty { get; } = new("", 0, Array.Empty<TrackerHit>());
}

/// <summary>
/// Builds the conversation page shown in the reading pane (WebView2).
/// Each email body is sanitised (no scripts, forms, frames, event handlers) and placed in its own
/// sandboxed iframe (no allow-scripts) so its CSS cannot leak into the page or other messages.
/// Remote images are blocked unless allowed; the count is reported so the UI can offer "Load images".
/// </summary>
public static class HtmlRenderer
{
    private const string Pixel = "data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";

    private static HtmlSanitizer CreateSanitizer()
    {
        var s = new HtmlSanitizer();
        s.AllowedSchemes.Clear();
        foreach (var scheme in new[] { "http", "https", "mailto", "tel", "cid", "data" }) s.AllowedSchemes.Add(scheme);
        s.AllowedTags.Remove("form");
        s.AllowedTags.Remove("input");
        s.AllowedTags.Remove("button");
        s.AllowedTags.Remove("textarea");
        s.AllowedTags.Remove("select");
        s.AllowedTags.Add("center");
        s.AllowedTags.Add("style");
        s.AllowedTags.Add("font");
        s.AllowedAttributes.Add("bgcolor");
        s.AllowedAttributes.Add("color");
        s.AllowedAttributes.Add("face");
        s.AllowedAttributes.Add("size");
        s.AllowedAttributes.Add("background");
        s.AllowedAttributes.Add("valign");
        s.AllowedAttributes.Add("align");
        s.AllowedAttributes.Add("class");
        s.AllowedAttributes.Add("id");
        s.AllowedAttributes.Add("data-magpie-src");
        s.AllowedCssProperties.Add("display");
        s.AllowedCssProperties.Add("mso-line-height-rule");
        s.AllowedAtRules.Add(AngleSharp.Css.Dom.CssRuleType.Media);
        s.AllowedAtRules.Add(AngleSharp.Css.Dom.CssRuleType.FontFace);
        s.KeepChildNodes = true;
        return s;
    }

    [ThreadStatic] private static HtmlSanitizer? _sanitizer;
    private static HtmlSanitizer Sanitizer => _sanitizer ??= CreateSanitizer();

    private static readonly Regex Unwanted = new(@"<(script|title|template|object|embed|applet)\b[\s\S]*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Sanitises one email body and resolves/blocks images. Returns safe HTML for an iframe srcdoc.
    /// Nothing is looked for as a tracker: this is <see cref="PicturePolicy.AsBefore"/>.</summary>
    public static (string html, int blocked) SanitizeBody(string html, IReadOnlyDictionary<string, string> inlineImages, bool allowRemote, bool logFailure = true)
    {
        var body = Sanitize(html, inlineImages, PicturePolicy.AsBefore(allowRemote), logFailure, dropTrackers: false);
        return (body.Html, body.BlockedImages);
    }

    /// <summary>
    /// Design TP1 (rows 6–9): sanitises one email body under a picture policy. Pictures from the internet follow
    /// the policy; a tracker that may not load is left out of the HTML altogether — its address is nowhere in it,
    /// also not as <c>data-magpie-src</c> — and is named in <see cref="SanitizedBody.Trackers"/>, one hit for each
    /// different address. <see cref="SanitizedBody.BlockedImages"/> counts the ordinary pictures that were held
    /// back, never a tracker. The work is done on the parsed HTML the sanitiser hands over, not on its text.
    /// </summary>
    public static SanitizedBody SanitizeBody(string html, IReadOnlyDictionary<string, string> inlineImages, PicturePolicy policy, bool logFailure = true) =>
        Sanitize(html, inlineImages, policy, logFailure, dropTrackers: false);

    /// <param name="dropTrackers">A tracker picture that may not load is taken out whole (the quote of a reply or
    /// forward) instead of being swapped for the empty picture.</param>
    internal static SanitizedBody Sanitize(string html, IReadOnlyDictionary<string, string> inlineImages, PicturePolicy policy, bool logFailure, bool dropTrackers)
    {
        if (string.IsNullOrWhiteSpace(html)) return SanitizedBody.Empty;
        try
        {
            using var dom = Sanitizer.SanitizeDom(Unwanted.Replace(html, ""));
            if (dom.Body == null) return SanitizedBody.Empty;
            var pictures = new PictureFilter(policy, inlineImages, dropTrackers);
            pictures.Apply(dom.Body);
            return new SanitizedBody(dom.Body.ChildNodes.ToHtml(Sanitizer.OutputFormatter), pictures.Blocked, pictures.Trackers.Hits);
        }
        catch (Exception ex)
        {
            if (logFailure) Log.Warn("sanitizer failed, falling back to text: " + ex.Message);
            return new SanitizedBody(MimeText.TextToHtml(MimeText.HtmlToText(html)), 0, Array.Empty<TrackerHit>());
        }
    }

    /// <summary>
    /// The pictures of one sanitised email, on its parsed HTML: <c>img</c> addresses, <c>background</c> attributes,
    /// <c>style</c> attributes and <c>style</c> elements. What the policy does not let load is taken out.
    /// </summary>
    private sealed class PictureFilter
    {
        /// <summary>Attributes that can ask for a picture and that no email needs; the sanitiser drops them already.</summary>
        private static readonly string[] NeverKept = { "srcset", "lowsrc", "dynsrc", "poster" };

        private readonly PicturePolicy _policy;
        private readonly IReadOnlyDictionary<string, string> _inline;
        private readonly bool _dropTrackers;

        public PictureFilter(PicturePolicy policy, IReadOnlyDictionary<string, string> inline, bool dropTrackers)
        {
            _policy = policy;
            _inline = inline;
            _dropTrackers = dropTrackers;
        }

        /// <summary>Ordinary pictures held back (row 8: a tracker is never counted here).</summary>
        public int Blocked { get; private set; }
        public TrackerTally Trackers { get; } = new();

        public void Apply(IElement root)
        {
            foreach (var el in root.QuerySelectorAll("*").ToList())
            {
                // Only Magpie writes this attribute; one that came with the email is not kept.
                el.RemoveAttribute("data-magpie-src");
                foreach (var name in NeverKept) el.RemoveAttribute(name);
                if (el.LocalName == "style")
                {
                    var css = el.TextContent;
                    var cleaned = Css(css);
                    if (!ReferenceEquals(cleaned, css)) el.TextContent = cleaned;
                    continue;
                }
                if (el.GetAttribute("style") is { Length: > 0 } style)
                {
                    var cleaned = Css(style);
                    if (!ReferenceEquals(cleaned, style)) el.SetAttribute("style", cleaned);
                }
                if (el.GetAttribute("background") is { } background && TrackerProtection.IsRemote(background)
                    && !Loads(background, PictureFacts.Background))
                    el.RemoveAttribute("background");
                if (el.LocalName == "img") Picture(el);
                else if (el.GetAttribute("src") is { } other && TrackerProtection.IsRemote(other) && !Loads(other, PictureFacts.Background))
                    el.RemoveAttribute("src");
            }
        }

        private void Picture(IElement img)
        {
            var src = img.GetAttribute("src");
            if (src == null) return;
            var address = src.Trim();
            if (address.StartsWith("cid:", StringComparison.OrdinalIgnoreCase))
            {
                img.SetAttribute("src", _inline.TryGetValue(address[4..].Trim('<', '>'), out var data) ? data : Pixel);
                return;
            }
            if (address.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return;
            if (!TrackerProtection.IsRemote(address)) { img.SetAttribute("src", Pixel); return; }

            var verdict = _policy.Judge(address, _policy.BlockTrackers ? PictureFacts.Of(img) : null);
            if (verdict.Tracker != null) Trackers.Add(address, verdict.Tracker);
            if (verdict.Loads) return;
            if (verdict.Tracker != null)
            {
                // Row 6: nothing of a tracker's address stays, so nothing can ask for it.
                if (_dropTrackers) img.Remove();
                else img.SetAttribute("src", Pixel);
                return;
            }
            Blocked++;
            img.SetAttribute("src", Pixel);
            img.SetAttribute("data-magpie-src", address);
        }

        /// <summary>Does a picture that is not an <c>img</c> load; it is noted as a tracker or counted as blocked.</summary>
        private bool Loads(string address, PictureFacts facts)
        {
            var verdict = _policy.Judge(address, facts);
            if (verdict.Tracker != null) Trackers.Add(address, verdict.Tracker);
            else if (!verdict.Loads) Blocked++;
            return verdict.Loads;
        }

        /// <summary>A piece of CSS with every internet picture that may not load swapped for <c>none</c>; the same
        /// text (the same object) when nothing had to go.</summary>
        private string Css(string css)
        {
            if (css.IndexOf('(') < 0) return css;
            var found = TrackerProtection.CssAddresses(css);
            List<CssAddress>? gone = null;
            foreach (var f in found)
                if (TrackerProtection.IsRemote(f.Address) && !Loads(f.Address, PictureFacts.Background)) (gone ??= new()).Add(f);
            if (gone == null) return css;
            var sb = new StringBuilder(css);
            for (var i = gone.Count - 1; i >= 0; i--) sb.Remove(gone[i].Start, gone[i].Length).Insert(gone[i].Start, "none");
            return sb.ToString();
        }
    }

    private static string Esc(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static string Initials(string name)
    {
        var parts = Regex.Split(name.Trim().Trim('"'), @"[\s._@-]+").Where(p => p.Length > 0 && char.IsLetter(p[0])).ToList();
        if (parts.Count == 0) return "?";
        if (parts.Count == 1) return parts[0][..1].ToUpperInvariant();
        return (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        <= 0 => "",
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0} KB",
        _ => $"{bytes / 1024.0 / 1024.0:0.0} MB",
    };

    public static string FriendlyDate(DateTimeOffset d, DateTimeOffset now)
    {
        var local = d.ToLocalTime();
        var n = now.ToLocalTime();
        if (local.Date == n.Date) return local.ToString("HH:mm");
        if (local.Date == n.Date.AddDays(-1)) return "Yesterday " + local.ToString("HH:mm");
        if (local.Year == n.Year) return local.ToString("d MMM, HH:mm");
        return local.ToString("d MMM yyyy");
    }

    private static readonly Regex OwnColours = new(@"\b(?:bg)?color\s*=|(?<![-\w])(?:background(?:-color)?|color)\s*:|\bbackground\s*=", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// True when an email sets its own colours (a background, or text colours). In the dark theme such a message
    /// is shown on a white "paper" card so it stays readable; plain messages are drawn light-on-dark (design B1).
    /// </summary>
    public static bool HasOwnColours(string html) => !string.IsNullOrEmpty(html) && OwnColours.IsMatch(html);

    /// <summary>Page colours for the light and dark theme (design B1).</summary>
    private sealed record Palette(string Page, string Ink, string Body, string Muted, string Line, string Soft, string Border, string Button,
        string Accent, string Link, string AvBg, string AvFg, string MeBg, string MeFg, string Danger, string Scroll);

    // Design UX1 Clear desk (28.0.0): the same colours as the app around the page (Themes/Light.xaml and Dark.xaml on
    // Windows, App.axaml on the Mac). Indigo for links and marks, violet for "me"; the dark page has the pane's own colour.
    private static readonly Palette LightPalette = new("#FFFFFF", "#1B1F27", "#2A303B", "#5A6270", "#E8EBF1", "#F1F3F8", "#DFE3EA", "#FFFFFF",
        "#3B5BDB", "#3350C4", "#E7ECFB", "#3350C4", "#EDE5FB", "#5A32A3", "#B3261E", "#C2C8D4");
    private static readonly Palette DarkPalette = new("#1E2128", "#E9EBF0", "#D8DCE4", "#A3AAB6", "#2B3039", "#262A33", "#353B47", "#262A33",
        "#4760D8", "#9DAEFF", "#262C45", "#9DAEFF", "#2E2548", "#C9B8F8", "#ED7D74", "#3A404C");

    /// <summary>The page's own background, light or dark: what the host shows behind the page while it loads.</summary>
    public static string PageColour(bool dark) => (dark ? DarkPalette : LightPalette).Page;
    /// <summary>The colour of headings and names on the page.</summary>
    public static string InkColour(bool dark) => (dark ? DarkPalette : LightPalette).Ink;

    /// <summary>The colour of a link on the page, light or dark.</summary>
    public static string LinkColour(bool dark) => (dark ? DarkPalette : LightPalette).Link;

    private static string FrameStyle(Palette p) =>
        "html,body{margin:0;padding:0;overflow:hidden}body{font:13.5px/1.6 'IBM Plex Sans','Segoe UI',sans-serif;color:" + p.Body + ";word-wrap:break-word;overflow-wrap:anywhere}" +
        (p == DarkPalette ? "a{color:" + p.Link + "}" : "") + "img{max-width:100%;height:auto}blockquote{margin:0 0 0 .6em;padding-left:.8em;border-left:3px solid " + p.Border + ";color:" + p.Muted + "}" +
        "pre{white-space:pre-wrap}table{max-width:100%}";

    /// <summary>The whole conversation page. <paramref name="dark"/> = the dark theme (design B1).</summary>
    /// <param name="headersButton">True where the host opens the Headers window (design HD1; Windows): the Details
    /// card then has a Headers button that posts <c>headers</c>.</param>
    /// <param name="addressTips">False where the address card opens on hover (Windows): the browser's own tooltip
    /// with the address would cover the card (design RC1).</param>
    /// <param name="allowRemote">Do pictures from the internet show, for every email that has no
    /// <see cref="RenderMessage.Policy"/> of its own — those are built as before design TP1.</param>
    /// <param name="trackerNotice">Design TP1, "Show blocked trackers": <see cref="TrackerNotice.Chip"/> = a chip
    /// beside the date of each email that has trackers; <see cref="TrackerNotice.Bar"/> = no chip (the app shows a
    /// bar and opens the card with the page's <c>tpShow()</c>); <see cref="TrackerNotice.None"/> = no chip, one line
    /// in the Details card. The card is in the page in all three.</param>
    /// <param name="trackerSettings">True where the host opens Settings at the tracker rows (Windows): the card
    /// then ends with "Tracker protection settings", which posts <c>tpsettings</c>. Off on the Mac (row 31).</param>
    public static RenderResult BuildConversation(string subject, IReadOnlyList<RenderMessage> messages, bool allowRemote, DateTimeOffset now, bool dark = false,
        int hoverDelayMs = 600, TypographySettings? typography = null, bool addressTips = true, bool headersButton = false,
        TrackerNotice trackerNotice = TrackerNotice.Chip, bool trackerSettings = false)
    {
        var p = dark ? DarkPalette : LightPalette;
        var sb = new StringBuilder();
        int blockedTotal = 0;
        var trackers = new List<EmailTrackers>();
        sb.Append("""
            <!doctype html><html><head><meta charset="utf-8">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data: https: http:; style-src 'unsafe-inline'; script-src 'unsafe-inline'; frame-src 'self' about: data:; font-src data:">
            <style>
            """);
        sb.Append($":root{{--accent:{p.Accent};--ink:{p.Ink};--muted:{p.Muted};--line:{p.Line};--bg:{p.Soft};--page:{p.Page};--border:{p.Border};--btn:{p.Button};--link:{p.Link};--avbg:{p.AvBg};--avfg:{p.AvFg};--mebg:{p.MeBg};--mefg:{p.MeFg}}}\n");
        sb.Append(dark ? ":root{--ddsoon:#F28B82;--ddsoonbg:rgba(237,125,116,.16);--ddweeks:#F0B35A;--ddweeksbg:rgba(240,179,90,.14)}\n"
                       : ":root{--ddsoon:#B3261E;--ddsoonbg:#FCEBEA;--ddweeks:#9A5B00;--ddweeksbg:#FDF3DF}\n");
        sb.Append($"html{{scrollbar-color:{p.Scroll} {p.Page}}}\n");
        sb.Append("""
            html,body{margin:0;padding:0;background:var(--page);color:var(--ink);font:13.5px/1.55 'IBM Plex Sans','Segoe UI',system-ui,sans-serif}
            .wrap{padding:6px 22px 28px}
            .msg{border-bottom:1px solid var(--line)}
            .hdr{display:flex;flex-wrap:wrap;gap:2px 12px;align-items:flex-start;padding:14px 0 10px;cursor:pointer;user-select:none}
            .av{width:32px;height:32px;flex:0 0 32px;border-radius:50%;background:var(--avbg);color:var(--avfg);font-weight:600;font-size:12px;display:flex;align-items:center;justify-content:center}
            .av.me{background:var(--mebg);color:var(--mefg)}
            .who{flex:1;min-width:0}
            .name{font-weight:600}
            .addr{color:var(--muted);font-weight:400;font-size:12px;margin-left:6px}
            .to{flex:0 0 calc(100% - 44px);margin-left:44px;display:flex;align-items:center;min-width:0;box-sizing:border-box;color:var(--muted);font-size:12px}
            .to-t{flex:0 1 auto;min-width:0;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
            .to-c{flex:0 0 auto;white-space:nowrap}
            .to-n{color:var(--link);font-weight:600}
            .to-b{flex:0 0 auto;margin-left:8px;display:inline-flex;align-items:center;gap:4px;border:1px solid var(--link);background:var(--btn);color:var(--link);border-radius:5px;font:inherit;font-size:11.5px;font-weight:600;padding:1px 8px;cursor:pointer}
            .to-b::after{content:'';width:5px;height:5px;border-right:1.5px solid currentColor;border-bottom:1.5px solid currentColor;transform:rotate(45deg);margin:-3px 1px 0 2px}
            .to-b[aria-expanded="true"]{background:var(--accent);border-color:var(--accent);color:#fff}
            .to-b[aria-expanded="true"]::after{transform:rotate(225deg);margin-top:3px}
            .rd{margin:0 0 12px 44px;max-width:660px;box-sizing:border-box;padding:12px 14px 10px;background:var(--page);border:1px solid var(--border);border-radius:10px;box-shadow:0 8px 24px rgba(0,0,0,.16);font-size:12.5px;line-height:20px;cursor:default}
            .rd[hidden],.msg:not(.open) .rd{display:none}
            .rd-r{display:flex;gap:12px;margin-bottom:4px}
            .rd-l{flex:0 0 104px;display:flex;flex-direction:column;align-items:flex-start;gap:2px;font-weight:600;color:var(--muted)}
            .rd-l>div{line-height:24px}
            .rd-v{flex:1;min-width:0;color:var(--ink);overflow-wrap:anywhere;line-height:24px}
            .rd-a{color:var(--muted)}
            .rd-p{display:flex;align-items:flex-start;gap:6px;margin-left:-6px;padding-left:6px;border-radius:5px}
            .rd-p:hover{background:var(--bg)}
            .rd-pt{flex:1;min-width:0;padding:3px 0;line-height:18px}
            .rd-c{flex:0 0 24px;width:24px;height:24px;padding:0;display:inline-flex;align-items:center;justify-content:center;border:1px solid transparent;background:transparent;border-radius:5px;color:var(--muted);cursor:pointer}
            .rd-p:hover .rd-c,.rd-c:hover,.rd-c:focus-visible{border-color:var(--border);background:var(--btn);color:var(--ink)}
            .rd-g{display:inline-flex;align-items:center;gap:4px;border:1px solid var(--border);background:var(--btn);border-radius:5px;font:inherit;font-size:11.5px;font-weight:400;line-height:16px;padding:1px 6px;color:var(--ink);cursor:pointer;white-space:nowrap}
            .rd-g:hover{background:var(--bg)}
            .rd-id{font-family:ui-monospace,Consolas,'Cascadia Mono',monospace;font-size:12px}
            .rd svg{flex:0 0 auto}
            .rd .i-k,.rd .w-k{display:none}
            .rd .ok .i-c,.rd .ok .w-c{display:none}
            .rd .ok .i-k,.rd .ok .w-k{display:inline}
            .rd button.ok,.rd-p:hover .rd-c.ok{color:var(--link);border-color:var(--link)}
            .rd-x{display:flex;flex-wrap:wrap;gap:8px;align-items:center;padding:4px 0 0 116px}
            .rd-x button{display:inline-flex;align-items:center;gap:5px;border:1px solid var(--border);background:var(--btn);border-radius:5px;font:inherit;font-size:11.5px;padding:3px 8px;color:var(--ink);cursor:pointer}
            .rd-x button:hover{background:var(--bg)}
            @media (max-width:520px){ .rd-l{flex-basis:76px} .rd-x{padding-left:88px} }
            .rd-note{color:var(--link);font-size:12px}
            .snip{color:var(--muted);font-size:12.5px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
            .date{color:var(--muted);font-size:12px;white-space:nowrap}
            .acts{display:none;gap:4px;margin-left:8px}
            .msg.open .acts{display:flex}
            .acts button{border:1px solid var(--border);background:var(--btn);border-radius:5px;font:inherit;font-size:11.5px;padding:3px 8px;color:var(--ink);cursor:pointer}
            .acts button:hover{background:var(--bg)}
            .body{display:none;padding:0 0 16px 44px}
            .msg.open .body{display:block}
            .delivery-receipt{font-size:12px;color:var(--muted);padding:8px 10px;margin:0 0 10px;border:1px solid var(--border);border-radius:6px;white-space:pre-wrap;overflow-wrap:anywhere}
            .msg.open .snip{display:none}
            .msg:not(.open) .to{display:none}
            iframe{width:100%;border:0;display:block;min-height:40px}
            .atts{display:flex;flex-wrap:wrap;gap:8px;margin-top:12px}
            .retry{margin:6px 0 4px}.retry button{border:1px solid var(--accent);background:var(--accent);color:#fff;border-radius:6px;font:inherit;font-size:12.5px;padding:5px 12px;cursor:pointer}
            .att{border:1px solid var(--border);border-radius:6px;padding:6px 10px;font-size:12px;cursor:pointer;background:var(--btn);color:var(--ink);display:flex;gap:8px;align-items:center}
            .att:hover{background:var(--bg)}
            .att .sz{color:var(--muted)}
            .paper{background:#fff;border-radius:10px;padding:12px 14px;margin-top:2px}
            .hm-a,.hm-f{outline-offset:2px}
            .hm-a{cursor:default;border-radius:3px}
            .hm-a:hover,.hm-a.hm-on{text-decoration:underline;text-decoration-color:var(--border);text-underline-offset:3px}
            .hm{position:absolute;z-index:50;width:300px;max-width:calc(100vw - 24px);background:var(--page);color:var(--ink);border:1px solid var(--border);border-radius:10px;box-shadow:0 8px 24px rgba(0,0,0,.18);padding:6px 0;font-size:13px;cursor:default}
            .hm[hidden]{display:none}
            .hm .hm-top{display:flex;gap:10px;align-items:center;padding:8px 14px 10px;border-bottom:1px solid var(--line);margin-bottom:4px}
            .hm .hm-ic{width:30px;height:30px;flex:0 0 30px;border-radius:50%;background:var(--avbg);color:var(--avfg);font-weight:600;font-size:11.5px;display:flex;align-items:center;justify-content:center}
            .hm .hm-ic.file{border-radius:6px;font-size:10px}
            .hm .hm-t{font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
            .hm .hm-s{color:var(--muted);font-size:12px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
            .hm .hm-tx{min-width:0;flex:1}
            .hm button{display:flex;justify-content:space-between;width:100%;border:0;background:none;color:var(--ink);font:inherit;text-align:left;padding:6px 14px;cursor:pointer}
            .hm button:hover,.hm button:focus{background:var(--bg);outline:none}
            .hm button .hm-id{color:var(--muted);font-size:11px;margin-left:12px}
            .hm .hm-sep{height:1px;background:var(--line);margin:4px 0}
            .hm .hm-top.nb{border-bottom:0;margin-bottom:0;padding-bottom:8px}
            .hm .hm-tiles{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:6px;padding:0 14px 6px}
            .hm .hm-tile{background:var(--bg);border-radius:6px;padding:5px 2px;text-align:center;overflow:hidden}
            .hm .hm-tile b{display:block;font-size:15px;line-height:19px}
            .hm .hm-tile span{display:block;font-size:11.5px;line-height:15px;color:var(--muted);white-space:nowrap}
            .hm .hm-foot{color:var(--muted);font-size:12px;padding:0 14px 9px;border-bottom:1px solid var(--line);margin-bottom:4px}
            .hm button .hm-id{font-variant-numeric:tabular-nums}
            .hm .hm-note{border-top:1px solid var(--line);margin-top:4px;padding:7px 14px 3px;color:var(--link);font-size:12px}
            .hm .hm-note[hidden]{display:none}
            .dd{display:inline-block;margin-left:8px;padding:1px 8px;border-radius:9px;font-size:11.5px;font-weight:600;white-space:nowrap;vertical-align:1px}
            .dd.soon{color:var(--ddsoon);background:var(--ddsoonbg)}.dd.weeks{color:var(--ddweeks);background:var(--ddweeksbg)}.dd.later{color:var(--muted);background:var(--bg)}
            .unread .name::before{content:'';display:inline-block;width:7px;height:7px;border-radius:50%;background:var(--accent);margin-right:6px;vertical-align:1px}
            .tp-c{display:inline-flex;align-items:center;gap:4px;margin-right:8px;padding:1px 8px 1px 6px;border:1px solid transparent;border-radius:9px;background:var(--avbg);color:var(--link);font:inherit;font-size:11.5px;font-weight:600;line-height:16px;white-space:nowrap;vertical-align:1px;cursor:pointer}
            .tp-c:hover,.tp-c[aria-expanded="true"]{border-color:var(--link)}
            .tp-c:focus-visible{outline:2px solid var(--link);outline-offset:1px}
            .tp-c.al{background:var(--ddweeksbg);color:var(--ddweeks)}
            .tp-c.al:hover,.tp-c.al[aria-expanded="true"]{border-color:var(--ddweeks)}
            .tp-c.al:focus-visible{outline-color:var(--ddweeks)}
            .tp-c svg,.tp-r svg{flex:0 0 auto}
            .rd.tp{margin-left:auto;max-width:400px}
            .msg:not(.open) .rd.tp:not([hidden]){display:block}
            .tp-h{font-weight:600;color:var(--ink);margin-bottom:4px}
            .tp-l{max-height:220px;overflow:auto}
            .tp-r{display:flex;align-items:flex-start;gap:8px;color:var(--ink);overflow-wrap:anywhere}
            .tp-r svg{margin-top:4px;color:var(--link)}
            .tp.al .tp-r svg{color:var(--ddweeks)}
            .tp-x{display:flex;flex-wrap:wrap;gap:8px;margin-top:10px}
            .tp-x button{border:1px solid var(--border);background:var(--btn);border-radius:5px;font:inherit;font-size:11.5px;font-weight:600;padding:3px 10px;color:var(--ink);text-align:left;cursor:pointer}
            .tp-x button:hover{background:var(--bg)}
            .tp-x button.tp-p,.tp-x button.tp-p:hover{background:var(--accent);border-color:var(--accent);color:#fff}
            .tp-f{margin-top:8px;color:var(--muted);font-size:12px;line-height:17px}
            .tp-s{display:inline-block;margin-top:6px;padding:0;border:0;background:none;font:inherit;font-weight:600;cursor:pointer;color:var(--link);font-size:12px}
            .tp-s:hover{text-decoration:underline}
            .rd-t{align-items:center}
            </style>
            <script>
            function post(o){ try{ window.chrome.webview.postMessage(JSON.stringify(o)); }catch(e){} }
            function toggle(id){ var el=document.getElementById('m'+id); el.classList.toggle('open'); if(el.classList.contains('open')) size(document.getElementById('f'+id)); }
            function size(f){ if(!f) return; try{ var d=f.contentDocument; if(!d||!d.body) return; f.style.height=(Math.max(d.documentElement.scrollHeight,d.body.scrollHeight)+4)+'px'; }catch(e){} }
            function hook(f){
              size(f);
              try{
                var d=f.contentDocument;
                d.addEventListener('click',function(ev){ var a=ev.target.closest('a'); if(a&&a.href){ ev.preventDefault(); post({t:'link',href:a.href}); } },true);
                d.addEventListener('mousedown',function(){ rdCloseAll(); },true);
                d.addEventListener('keydown',function(ev){ if(ev.key==='Escape') rdCloseAll(); });
                new ResizeObserver(function(){ size(f); }).observe(d.body);
                Array.prototype.forEach.call(d.images,function(i){ i.addEventListener('load',function(){ size(f); }); });
              }catch(e){}
            }
            window.addEventListener('resize',function(){ document.querySelectorAll('iframe').forEach(size); hmHide(); });
            // Design HM1: resting the mouse on an address or a file (or right-click / Menu key) opens a small card of actions.
            var HM={timer:0,hide:0,target:null,ctx:null,kbd:false};
            function hmEl(n){ return n&&n.closest?n.closest('.hm-a,.hm-f'):null; }
            function hmIn(n){ return n&&n.closest?n.closest('.hm-a,.hm-f,#hm'):null; }
            function hmCtx(el){ var d=el.dataset; return el.classList.contains('hm-a')?{k:'a',a:d.a,n:d.n,m:+d.m}:{k:'f',m:+d.m,i:+d.i,f:d.f}; }
            function hmAsk(el,kbd){ clearTimeout(HM.hide); if(HM.target) HM.target.classList.remove('hm-on'); HM.target=el; HM.kbd=!!kbd; HM.ctx=hmCtx(el); el.classList.add('hm-on'); post({t:'hmopen',c:HM.ctx}); }
            function hmHide(){ clearTimeout(HM.timer); var c=document.getElementById('hm'); if(c) c.hidden=true; if(HM.target) HM.target.classList.remove('hm-on'); HM.target=null; }
            function hmText(el,cls,t){ var d=document.createElement('div'); d.className=cls; d.textContent=t; el.appendChild(d); return d; }
            function hmShow(o){
              var c=document.getElementById('hm'); if(!HM.target||!c) return;
              c.innerHTML='';
              var top=document.createElement('div'); top.className='hm-top';
              var ic=hmText(top,'hm-ic'+(o.file?' file':''),o.badge||'');
              var tx=document.createElement('div'); tx.className='hm-tx'; hmText(tx,'hm-t',o.title||''); hmText(tx,'hm-s',o.sub||''); top.appendChild(tx);
              c.appendChild(top);
              // Design PE1: how many emails there are with this address, and when the last one was.
              if(o.tiles&&o.tiles.length){
                var g=document.createElement('div'); g.className='hm-tiles';
                o.tiles.forEach(function(t){ var d=document.createElement('div'); d.className='hm-tile'; var n=document.createElement('b'); n.textContent=t.n; var l=document.createElement('span'); l.textContent=t.l; d.appendChild(n); d.appendChild(l); g.appendChild(d); });
                c.appendChild(g);
              }
              if(o.foot){ top.classList.add('nb'); hmText(c,'hm-foot',o.foot); }
              (o.items||[]).forEach(function(it){
                if(it.sep){ hmText(c,'hm-sep',''); return; }
                var b=document.createElement('button'); b.type='button'; b.setAttribute('role','menuitem');
                var l=document.createElement('span'); l.textContent=it.label; b.appendChild(l);
                if(it.count!=null&&it.count!==''){ var k=document.createElement('span'); k.className='hm-id'; k.textContent=it.count; b.appendChild(k); }
                b.onclick=function(ev){ ev.stopPropagation(); post({t:'hmdo',id:it.id,c:HM.ctx}); };
                c.appendChild(b);
              });
              var note=hmText(c,'hm-note',''); note.id='hm-note'; note.hidden=true;
              c.hidden=false;
              var r=HM.target.getBoundingClientRect(), w=c.offsetWidth, h=c.offsetHeight;
              var x=Math.max(8,Math.min(r.left,window.innerWidth-w-12)), y=r.bottom+4;
              if(y+h>window.innerHeight-8&&r.top-h-4>8) y=r.top-h-4;
              c.style.left=(x+window.scrollX)+'px'; c.style.top=(y+window.scrollY)+'px';
              if(HM.kbd){ var f=c.querySelector('button'); if(f) f.focus(); }
            }
            // Design RC1: the Details card under an email's header — every To / Cc / Bcc address.
            // Design TP1: the card of blocked trackers is such a card too (kind 'tp'; its button is the chip).
            function rdToggle(ev,id,kind){
              if(ev) ev.stopPropagation();
              var c=document.getElementById((kind||'rd')+id), m=document.getElementById('m'+id); if(!c||!m) return;
              var open=c.hidden;
              if(open) rdCloseAll(c);   // one card at a time
              c.hidden=!open;
              var b=rdOpener(c); if(b) b.setAttribute('aria-expanded',open?'true':'false');
              if(!open) rdNote(id,'');
              post({t:'rdopen',open:open});
            }
            // The button a card belongs to: the one that names it in aria-controls (Details, or the tracker chip).
            function rdOpener(c){ var m=c.closest('.msg'); return m?m.querySelector('[aria-controls="'+c.id+'"]'):null; }
            // Design CO1: a click outside the card, Esc, or another Details button closes it. The Windows app calls
            // this too, for a click elsewhere in its window. Returns the Details button of the card it closed.
            function rdCloseAll(but){
              var was=null;
              Array.prototype.forEach.call(document.querySelectorAll('.rd'),function(c){
                if(c.hidden||c===but) return;
                c.hidden=true;
                var m=c.closest('.msg'), b=rdOpener(c); if(b) b.setAttribute('aria-expanded','false');
                // A tracker card without a chip (the bar, "Do not show") gives the focus to the Details button.
                was=b||(m?m.querySelector('.to-b'):null)||c;
                var n=c.querySelector('.rd-note'); if(n) n.textContent='';
              });
              if(was&&!but) post({t:'rdopen',open:false});
              return was;
            }
            document.addEventListener('click',function(ev){
              var t=ev.target; if(!t||!t.closest) return;
              if(t.closest('.tp-c')) return;   // the tracker chip opens and closes its own card
              if(t.closest('.rd')||t.closest('.to-b')||t.closest('#hm')) return;
              if(!rdCloseAll()) return;
              // The click that closes the card must not also fold the email it belongs to.
              if(t.closest('.hdr')&&!t.closest('button,a,.att')){ ev.stopPropagation(); ev.preventDefault(); }
            },true);
            function rdNote(id,t){ var n=document.getElementById('rdn'+id); if(n) n.textContent=t; }
            // Design TP1: the chip beside an email's date opens the card of what was blocked in it. The card is
            // opened, closed (click outside, Esc, focus back on the chip) and reported by the Details card's own
            // functions above; tpopen tells the app which email's card it is.
            function tpToggle(ev,id){
              rdToggle(ev,id,'tp');
              var c=document.getElementById('tp'+id); if(c) post({t:'tpopen',id:id,open:!c.hidden});
            }
            // The card's buttons post t = tponce, tpblock, tpallow (with the sender's address a and name n) or
            // tpsettings, each with the email's id. The app builds the page again.
            function tpDo(ev,t,id,b){
              if(ev) ev.stopPropagation();
              var o={t:t,id:id}; if(b&&b.dataset.a){ o.a=b.dataset.a; o.n=b.dataset.n||''; }
              rdCloseAll();
              post(o);
            }
            // For the app ("Show" on its bar, Ctrl+K) and the Details card's "Show": tpShow(id) opens the tracker
            // card of that email; tpShow() the card of the first email of the page that has one. The card is
            // scrolled into view and its first button gets the focus. Returns false when there is no such card.
            function tpShow(id){
              var c=null;
              if(id) c=document.getElementById('tp'+id);
              else Array.prototype.some.call(document.querySelectorAll('.rd.tp'),function(x){ var m=x.closest('.msg'); if(m&&m.offsetParent!==null){ c=x; return true; } return false; });
              if(!c) return false;
              if(c.hidden) tpToggle(null,+c.id.slice(2));
              try{ c.scrollIntoView({block:'nearest'}); var b=c.querySelector('button'); if(b) b.focus(); }catch(e){}
              return true;
            }
            // Design CP1: every copy button of the card (one address, one group, all) carries its own text and words.
            var RD={last:null};
            function rdCopy(ev,id,b){
              if(ev) ev.stopPropagation();
              if(!b) return;
              var t=(b.dataset.t||'').replace(/\r?\n/g,'\r\n'), said=b.dataset.s||'Copied', ok=false;
              RD.last=b;
              try{ var a=document.createElement('textarea'); a.value=t; a.style.position='fixed'; a.style.opacity='0'; document.body.appendChild(a); a.select(); ok=document.execCommand('copy'); a.remove(); }catch(e){}
              try{ b.focus(); }catch(e){}
              if(ok) rdSaid(id,said,true);
              post({t:'rdcopy',id:id,text:t,said:said});
            }
            // Also called by the Windows app once it has put the text on the clipboard itself (or could not).
            function rdSaid(id,t,ok){
              rdNote(id,t);
              var b=RD.last; if(!b||!b.closest||b.closest('.rd')!==document.getElementById('rd'+id)) return;
              clearTimeout(b._rd);
              if(ok){ b.classList.add('ok'); b._rd=setTimeout(function(){ b.classList.remove('ok'); },2000); }
              else b.classList.remove('ok');
            }
            function hmNote(t){ var n=document.getElementById('hm-note'); if(!n) return; n.textContent=t; n.hidden=!t; }
            document.addEventListener('mouseover',function(ev){
              var t=hmEl(ev.target);
              if(t){ if(t===HM.target){ clearTimeout(HM.hide); return; } clearTimeout(HM.timer); HM.timer=setTimeout(function(){ hmAsk(t,false); },HM_DELAY); }
              else if(hmIn(ev.target)) clearTimeout(HM.hide);
            });
            document.addEventListener('mouseout',function(ev){
              if(!hmIn(ev.target)||hmIn(ev.relatedTarget)) return;
              clearTimeout(HM.timer); HM.hide=setTimeout(hmHide,300);
            });
            document.addEventListener('contextmenu',function(ev){ var t=hmEl(ev.target); if(!t) return; ev.preventDefault(); hmAsk(t,ev.button!==2); });
            document.addEventListener('keydown',function(ev){
              var c=document.getElementById('hm');
              if(ev.key==='Escape'){
                // The address card first; the Details card on the next Esc.
                if(c&&!c.hidden){ hmHide(); return; }
                var b=rdCloseAll(); if(b){ try{ b.focus(); }catch(e){} }
                return;
              }
              if(!c||c.hidden) return;
              if(ev.key==='ArrowDown'||ev.key==='ArrowUp'){
                var bs=Array.prototype.slice.call(c.querySelectorAll('button')); if(!bs.length) return;
                var i=bs.indexOf(document.activeElement); i=ev.key==='ArrowDown'?(i+1)%bs.length:(i<=0?bs.length-1:i-1); bs[i].focus(); ev.preventDefault();
              }
            });
            document.addEventListener('mousedown',function(ev){ if(!hmIn(ev.target)) hmHide(); });
            window.addEventListener('scroll',hmHide);
            </script></head><body><div class="wrap">
            """);
        sb.Insert(sb.ToString().IndexOf("function post(", StringComparison.Ordinal), $"var HM_DELAY={Math.Clamp(hoverDelayMs, 50, 1000)};\n");
        var styleEnd = sb.ToString().IndexOf("</style>", StringComparison.Ordinal);
        if (styleEnd >= 0) sb.Insert(styleEnd, TypographyCss.ReaderChrome(typography));

        foreach (var m in messages)
        {
            var row = m.Row;
            // Design TP1: each email has its own policy (the sender differs); without one it is built as before.
            var policy = m.Policy ?? PicturePolicy.AsBefore(allowRemote);
            var safe = m.LoadError != null
                ? new SanitizedBody($"<p style=\"color:{p.Danger}\">Couldn't download this message: {Esc(m.LoadError)}</p>", 0, Array.Empty<TrackerHit>())
                : m.Body == null
                    ? new SanitizedBody($"<p style=\"color:{p.Muted}\">{Esc(m.LoadingText)}</p>", 0, Array.Empty<TrackerHit>())
                    : SanitizeBody(m.Body.Html, m.InlineImages, policy);
            var bodyHtml = safe.Html;
            var hits = safe.Trackers;
            var hitsAllowed = policy.TrackersLoad;
            blockedTotal += safe.BlockedImages;
            if (hits.Count > 0) trackers.Add(new EmailTrackers(row.Id, hits, hitsAllowed));
            // Dark theme: a message with its own colours keeps them, on a white card; plain ones follow the theme.
            var paper = dark && m.Body != null && m.LoadError == null && HasOwnColours(bodyHtml);
            var frameDoc = "<!doctype html><html><head><meta charset=\"utf-8\"><base target=\"_blank\"><style>"
                + FrameStyle(paper ? LightPalette : p) + TypographyCss.ReaderBody(typography) + "</style></head><body>" + TypographyCss.ReaderContent(bodyHtml, typography) + "</body></html>";

            var cls = "msg" + (m.Expanded ? " open" : "") + (row.IsSeen ? "" : " unread");
            sb.Append($"<div class=\"{cls}\" id=\"m{row.Id}\">");
            sb.Append($"<div class=\"hdr\" onclick=\"toggle({row.Id})\">");
            sb.Append($"<div class=\"av{(m.IsMine ? " me" : "")}\">{Esc(Initials(row.Sender))}</div>");
            sb.Append("<div class=\"who\">");
            var fromAttrs = $"class=\"hm-a\" tabindex=\"0\" data-a=\"{Esc(row.FromAddress)}\" data-n=\"{Esc(row.FromName)}\" data-m=\"{row.Id}\"";
            sb.Append($"<div><span {fromAttrs}><span class=\"name\">{Esc(m.IsMine ? "Me" : row.Sender)}</span><span class=\"addr\">{Esc(row.FromAddress)}</span></span></div>");
            sb.Append($"<div class=\"snip\">{Esc(row.Preview)}</div>");
            sb.Append("</div>");
            sb.Append("<div class=\"date\">");
            if (hits.Count > 0 && trackerNotice == TrackerNotice.Chip) sb.Append(TrackerChip(row.Id, hits.Count, hitsAllowed));
            sb.Append(Esc(FriendlyDate(row.Date, now)));
            if (!string.IsNullOrEmpty(m.DeleteNote))
            {
                var level = m.DeleteUrgency switch { DeleteUrgency.Soon => "soon", DeleteUrgency.Weeks => "weeks", _ => "later" };
                sb.Append($"<span class=\"dd {level}\" title=\"{Esc(m.DeleteTip)}\">🗑 {Esc(m.DeleteNote)}</span>");
            }
            if (!string.IsNullOrEmpty(m.DeletedNote))
                sb.Append($"<span class=\"dd weeks gone\" title=\"{Esc(m.DeletedTip)}\">🗑 {Esc(m.DeletedNote)}</span>");
            sb.Append("</div>");
            sb.Append("<div class=\"acts\" onclick=\"event.stopPropagation()\">");
            sb.Append($"<button onclick=\"post({{t:'reply',id:{row.Id}}})\">Reply</button>");
            sb.Append($"<button onclick=\"post({{t:'replyall',id:{row.Id}}})\">Reply all</button>");
            sb.Append($"<button onclick=\"post({{t:'forward',id:{row.Id}}})\">Forward</button>");
            sb.Append($"<button onclick=\"post({{t:'security',id:{row.Id}}})\" title=\"Verify signatures or decrypt in an isolated reader\">Security…</button>");
            sb.Append("</div>");
            // Design RC1: the recipients get the header's whole width on a row of their own; the names may shorten in a
            // narrow pane, the counts and the Details button never do.
            var (names, counts) = RecipientParts(row, addressTips);
            sb.Append("<div class=\"to\"><span class=\"to-t\">").Append(names).Append("</span>");
            if (counts.Length > 0) sb.Append("<span class=\"to-c\">").Append(counts).Append("</span>");
            sb.Append($"<button type=\"button\" class=\"to-b\" aria-expanded=\"false\" aria-controls=\"rd{row.Id}\" title=\"Every To, Cc and Bcc address, the full date and where this email is kept\" onclick=\"rdToggle(event,{row.Id})\">Details</button>");
            sb.Append("</div></div>");
            sb.Append(DetailsCard(m, addressTips, headersButton, trackerNotice == TrackerNotice.None ? hits.Count : 0, hitsAllowed));
            if (hits.Count > 0) sb.Append(TrackerCard(m, hits, policy, trackerSettings));
            sb.Append("<div class=\"body\">");
            if (m.DeliveryReceipt is { } receipt)
                sb.Append($"<div class=\"delivery-receipt\" role=\"note\">{Esc(receipt.Detail)}</div>");
            if (m.LoadError != null)
                sb.Append("<div class=\"retry\"><button onclick=\"post({t:'retry'})\">Try again</button></div>");
            if (paper) sb.Append("<div class=\"paper\">");
            sb.Append($"<iframe id=\"f{row.Id}\" sandbox=\"allow-same-origin allow-popups allow-popups-to-escape-sandbox\" onload=\"hook(this)\" srcdoc=\"{WebUtility.HtmlEncode(frameDoc)}\"></iframe>");
            if (paper) sb.Append("</div>");
            if (m.Body?.Attachments.Count(a => !a.Inline) > 0)
            {
                sb.Append("<div class=\"atts\">");
                foreach (var a in m.Body.Attachments.Where(a => !a.Inline))
                    sb.Append($"<div class=\"att hm-f\" tabindex=\"0\" data-m=\"{row.Id}\" data-i=\"{a.Index}\" data-f=\"{Esc(a.FileName)}\" onclick=\"post({{t:'att',id:{row.Id},i:{a.Index}}})\" onkeydown=\"if(event.key==='Enter')post({{t:'att',id:{row.Id},i:{a.Index}}})\"><span aria-hidden=\"true\">📎</span> <span class=\"filename\">{Esc(a.FileName)}</span> <span class=\"sz\">{Esc(FormatSize(a.Size))}</span></div>");
                sb.Append("</div>");
            }
            sb.Append("</div></div>");
        }
        sb.Append("</div><div id=\"hm\" class=\"hm\" role=\"menu\" hidden onclick=\"event.stopPropagation()\"></div></body></html>");
        return new RenderResult { Html = sb.ToString(), BlockedImages = blockedTotal, Trackers = trackers };
    }

    /// <summary>Design HM1: each person of a To / Cc line as its own hover target ("Anita Rao, sandeep@x.in").</summary>
    internal static string People(string list, long rowId, bool addressTips = true)
    {
        var parts = Composer.ParseAddresses(list).Mailboxes.Select(mb => Person(mb.Name, mb.Address, rowId, addressTips)).ToList();
        return parts.Count > 0 ? string.Join(", ", parts) : Esc(list);
    }

    private static string Person(string? name, string address, long rowId, bool addressTips, bool withAddress = false)
    {
        var label = string.IsNullOrWhiteSpace(name) ? address : name.Trim();
        var tip = addressTips && !withAddress ? $" title=\"{Esc(address)}\"" : "";
        var shown = Esc(label) + (withAddress && !label.Equals(address, StringComparison.OrdinalIgnoreCase) ? $" <span class=\"rd-a\">{Esc(address)}</span>" : "");
        return $"<span class=\"hm-a\" tabindex=\"0\" data-a=\"{Esc(address)}\" data-n=\"{Esc(name ?? "")}\" data-m=\"{rowId}\"{tip}>{shown}</span>";
    }

    /// <summary>How many recipient names the line under the sender shows before it counts the rest (design RC1).</summary>
    internal const int RecipientNames = 3;

    /// <summary>
    /// Design RC1: the line under the sender never cuts a name in half — the first names in full, then "+5 more",
    /// "cc 4", "bcc 1"; the Details button next to it lists everyone.
    /// </summary>
    internal static string RecipientLine(MessageRow row, bool addressTips = true)
    {
        var (names, counts) = RecipientParts(row, addressTips);
        return names + counts;
    }

    /// <summary>The same line in two pieces: the names (may shorten in a narrow pane) and the counts (never cut).</summary>
    internal static (string Names, string Counts) RecipientParts(MessageRow row, bool addressTips = true)
    {
        var to = Composer.ParseAddresses(row.To).Mailboxes.ToList();
        var cc = Composer.ParseAddresses(row.Cc).Mailboxes.ToList();
        var bcc = Composer.ParseAddresses(row.Bcc).Mailboxes.ToList();
        var names = new List<string>();
        var counts = new System.Text.StringBuilder();
        var room = RecipientNames;
        string Names(List<MimeKit.MailboxAddress> list, int take) => string.Join(", ", list.Take(take).Select(mb => Person(mb.Name, mb.Address, row.Id, addressTips)));
        if (to.Count > 0)
        {
            var take = Math.Min(room, to.Count);
            room -= take;
            names.Add("to " + Names(to, take));
            if (to.Count > take) counts.Append($", <span class=\"to-n\">+{to.Count - take} more</span>");
        }
        else if (!string.IsNullOrWhiteSpace(row.To)) names.Add("to " + Esc(row.To));
        foreach (var (word, list) in new[] { ("cc", cc), ("bcc", bcc) })
        {
            if (list.Count == 0) continue;
            // Once something is counted, everything after it is counted too: names never follow a number.
            if (list.Count <= room && counts.Length == 0) { room -= list.Count; names.Add(word + " " + Names(list, list.Count)); }
            else { room = 0; counts.Append($" · {word} <span class=\"to-n\">{list.Count}</span>"); }
        }
        if (names.Count == 0 && counts.Length == 0) return ("no recipients listed", "");
        var left = string.Join(" · ", names);
        var right = counts.ToString();
        // Nothing named at all (only counts): the counts start the line.
        return left.Length == 0 ? (right.TrimStart(' ', '·', ',').TrimStart(), "") : (left, right);
    }

    /// <summary>
    /// Design RC1 (option B): the card the Details button opens — From, every To / Cc / Bcc address on its own line,
    /// the full date, the subject and where the email is kept. Each address is a hover target like in the header.
    /// </summary>
    /// <param name="trackers">Design TP1, "Do not show" (row 30): above 0, the card gets the line
    /// "Trackers blocked: 2" with "Show", which opens the email's tracker card.</param>
    internal static string DetailsCard(RenderMessage m, bool addressTips = true, bool headersButton = false, int trackers = 0, bool trackersAllowed = false)
    {
        var row = m.Row;
        var to = Composer.ParseAddresses(row.To).Mailboxes.ToList();
        var cc = Composer.ParseAddresses(row.Cc).Mailboxes.ToList();
        var bcc = Composer.ParseAddresses(row.Bcc).Mailboxes.ToList();
        var replyTo = Composer.ParseAddresses(row.ReplyTo).Mailboxes.Where(mb => !mb.Address.Equals(row.FromAddress, StringComparison.OrdinalIgnoreCase)).ToList();
        var toList = AddressCopy.Addresses(to);
        var ccList = AddressCopy.Addresses(cc);
        var bccList = AddressCopy.Addresses(bcc);
        var total = toList.Count + ccList.Count + bccList.Count;
        var sb = new StringBuilder();
        sb.Append($"<div class=\"rd\" id=\"rd{row.Id}\" hidden data-n=\"{total}\" onclick=\"event.stopPropagation()\">");
        // Design CP1 (option A): a copy button carries its text (data-t, lines as &#10;) and what it says after (data-s).
        string Copy(string css, string text, string said, string label, string words = "") =>
            $"<button type=\"button\" class=\"{css}\" data-t=\"{Esc(text).Replace("\n", "&#10;")}\" data-s=\"{Esc(said)}\"" +
            (words.Length == 0 ? $" title=\"{Esc(label)}\" aria-label=\"{Esc(label)}\"" : $" title=\"{Esc(label)}\"") +
            $" onclick=\"rdCopy(event,{row.Id},this)\">{CopyIcons}{words}</button>";
        string One(string? name, string address) =>
            "<div class=\"rd-p\"><span class=\"rd-pt\">" + Person(name, address, row.Id, addressTips, withAddress: true) + "</span>" +
            (string.IsNullOrWhiteSpace(address) ? "" : Copy("rd-c", address.Trim(), AddressCopy.SaidOne(address.Trim()), "Copy " + address.Trim())) + "</div>";
        // Labels are Magpie's own words ("To · 8"); the values are escaped by the callers.
        void Line(string label, string html, string under = "") => sb.Append($"<div class=\"rd-r\"><div class=\"rd-l\"><div>{label}</div>{under}</div><div class=\"rd-v\">{html}</div></div>");
        void People(string label, List<MimeKit.MailboxAddress> list, List<string> addresses)
        {
            if (list.Count == 0) return;
            // With one address the row's own button already copies the group.
            var group = addresses.Count < 2 ? "" : Copy("rd-g", AddressCopy.Group(addresses), AddressCopy.SaidGroup(label, addresses.Count),
                $"Copy the {addresses.Count} {label} addresses, one per line", $"<span class=\"w-c\">Copy {label}</span><span class=\"w-k\">Copied</span>");
            Line($"{label} · {list.Count}", string.Concat(list.Select(mb => One(mb.Name, mb.Address))), group);
        }
        Line("From", row.FromAddress.Length > 0 ? One(row.FromName, row.FromAddress) : Esc(row.Sender));
        People("To", to, toList);
        People("Cc", cc, ccList);
        People("Bcc", bcc, bccList);
        if (replyTo.Count > 0) Line("Reply to", string.Concat(replyTo.Select(mb => One(mb.Name, mb.Address))));
        Line("Date", Esc(row.Date.ToLocalTime().ToString("dddd, d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture)));
        Line("Subject", Esc(string.IsNullOrWhiteSpace(row.Subject) ? "(no subject)" : row.Subject));
        if (!string.IsNullOrWhiteSpace(m.KeptIn)) Line("Kept in", Esc(m.KeptIn));
        if (trackers > 0)
            sb.Append($"<div class=\"rd-r rd-t\"><div class=\"rd-l\"></div><div class=\"rd-v\">{Esc(TrackerText.DetailsLine(trackers, trackersAllowed))} " +
                $"<button type=\"button\" class=\"rd-g rd-tp\" onclick=\"event.stopPropagation();tpShow({row.Id})\">{Esc(TrackerText.Show)}</button></div></div>");
        // Design ID1: the IDs that point at this email (every provider) and at its conversation (Gmail only).
        string Id(string shown, string text, string said, string label) =>
            $"<div class=\"rd-p rd-i\"><span class=\"rd-pt\">{shown}</span>{Copy("rd-c", text, said, label)}</div>";
        var emailId = EmailReference.EmailId(row.MessageId);
        var conversationId = EmailReference.ConversationId(row.ThreadKey);
        if (emailId.Length > 0) Line("Email ID", Id($"<span class=\"rd-id\">{Esc(emailId)}</span>", emailId, EmailReference.SaidEmailId, "Copy the email ID"));
        if (conversationId.Length > 0)
            Line("Conversation ID", Id($"<span class=\"rd-id\">{Esc(conversationId)}</span> <span class=\"rd-a\">Gmail</span>", conversationId, EmailReference.SaidConversationId, "Copy the conversation ID"));
        sb.Append("<div class=\"rd-x\">");
        // One address has its own button in its row; "all" starts at two.
        if (total > 1)
            sb.Append(Copy("rd-all", AddressCopy.All(toList, ccList, bccList), AddressCopy.SaidAll(total),
                "Copy every address, one per line, under the headings To, CC and BCC", $"<span>Copy all {total} addresses</span>"));
        sb.Append(Copy("rd-ref", EmailReference.Text(row, m.KeptIn), EmailReference.SaidReference,
            "Copy the subject, sender, date and IDs of this email, one per line", "<span>Copy email reference</span>"));
        if (headersButton)
            sb.Append($"<button type=\"button\" class=\"rd-h\" title=\"Every header line of this email\" onclick=\"event.stopPropagation();post({{t:'headers',id:{row.Id}}})\">Headers</button>");
        sb.Append($"<button type=\"button\" onclick=\"rdToggle(event,{row.Id})\">Close</button>");
        sb.Append($"<span class=\"rd-note\" id=\"rdn{row.Id}\" role=\"status\"></span></div></div>");
        return sb.ToString();
    }

    // ───────────────────────── design TP1: the tracker chip and its card ─────────────────────────

    private static string TrackerIcon(string paths, int size = 13) =>
        $"<svg aria-hidden=\"true\" width=\"{size}\" height=\"{size}\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">{paths}</svg>";

    private const string ShieldPaths = "<path d=\"M12 3l7 3v5c0 4.5-2.9 8.2-7 10-4.1-1.8-7-5.5-7-10V6l7-3z\"></path><path d=\"M9 12l2.2 2.2L15.2 10\"></path>";
    private const string HiddenPaths = "<path d=\"M3 12s3.3-6 9-6c1.6 0 3 .5 4.2 1.1M21 12s-3.3 6-9 6c-1.6 0-3-.5-4.2-1.1\"></path><path d=\"M4 4l16 16\"></path>";
    private const string AddressPaths = "<circle cx=\"12\" cy=\"12\" r=\"3.6\"></circle><path d=\"M15.6 8.5v4.7c0 1.4 1 2.4 2.3 2.4 1.5 0 2.6-1.4 2.6-3.6A8.5 8.5 0 1 0 16.6 19\"></path>";

    /// <summary>
    /// Design TP1 (rows 9, 12, 28): the chip beside an email's date — "3 trackers blocked", amber "3 trackers
    /// allowed" when they loaded. A real button: Tab reaches it, Enter or Space opens the card, and a screen reader
    /// says "3 trackers blocked. Show details."
    /// </summary>
    internal static string TrackerChip(long rowId, int count, bool allowed) =>
        $"<button type=\"button\" class=\"tp-c{(allowed ? " al" : "")}\" aria-expanded=\"false\" aria-controls=\"tp{rowId}\"" +
        $" title=\"{Esc(allowed ? TrackerText.ChipTipAllowed : TrackerText.ChipTip)}\" aria-label=\"{Esc(TrackerText.Spoken(count, allowed))}\"" +
        $" onclick=\"tpToggle(event,{rowId})\">{TrackerIcon(ShieldPaths, 12)}<span>{Esc(TrackerText.Chip(count, allowed))}</span></button>";

    /// <summary>
    /// Design TP1 (rows 10–14): the card under the chip. One line for each tracker — its kind and its host or
    /// service, never the whole address, which holds the reader's personal code (row 11). Then what can be done:
    /// "Allow once" and "Always allow trackers from {who}" while they are blocked; "Block again" after Allow once;
    /// for a sender on the list only the line that says so. <paramref name="settingsLink"/> adds the last line,
    /// "Tracker protection settings". It is a Details card (<c>rd</c>) of its own kind, so the page opens and closes
    /// it with the same script.
    /// </summary>
    internal static string TrackerCard(RenderMessage m, IReadOnlyList<TrackerHit> hits, PicturePolicy policy, bool settingsLink = false)
    {
        var row = m.Row;
        var allowed = policy.TrackersLoad;
        var who = row.Sender.Trim();
        var heading = allowed ? TrackerText.CardHeadingAllowed : TrackerText.CardHeading;
        var sb = new StringBuilder();
        sb.Append($"<div class=\"rd tp{(allowed ? " al" : "")}\" id=\"tp{row.Id}\" hidden role=\"group\" aria-label=\"{Esc(heading)}\" onclick=\"event.stopPropagation()\">");
        sb.Append($"<div class=\"tp-h\">{Esc(heading)}</div><div class=\"tp-l\">");
        foreach (var hit in hits)
        {
            var icon = hit.Kind switch { TrackerKind.Known => ShieldPaths, TrackerKind.CarriesAddress => AddressPaths, _ => HiddenPaths };
            sb.Append($"<div class=\"tp-r\">{TrackerIcon(icon)}<span>{Esc(TrackerText.Line(hit))}</span></div>");
        }
        sb.Append("</div>");
        string Button(string css, string message, string words, string more = "") =>
            $"<button type=\"button\" class=\"{css}\"{more} onclick=\"tpDo(event,'{message}',{row.Id},this)\">{Esc(words)}</button>";
        string foot;
        if (!allowed)
        {
            sb.Append("<div class=\"tp-x\">").Append(Button("tp-p tp-once", "tponce", TrackerText.AllowOnce));
            // One's own emails and a sender who is on the list already need no "always". An app without the
            // tracker settings (the Mac) has no window to take a sender off the list again, so it is not offered there.
            if (settingsLink && !m.IsMine && !policy.AllowedSender && row.FromAddress.Trim().Length > 0 && who.Length > 0)
                sb.Append(Button("tp-always", "tpallow", TrackerText.AlwaysAllow(who), $" data-a=\"{Esc(row.FromAddress.Trim())}\" data-n=\"{Esc(row.FromName.Trim())}\""));
            sb.Append("</div>");
            foot = TrackerText.CardFooter;
        }
        else if (policy.AllowedOnce)
        {
            sb.Append("<div class=\"tp-x\">").Append(Button("tp-p tp-again", "tpblock", TrackerText.BlockAgain)).Append("</div>");
            foot = TrackerText.AllowedUntil;
        }
        else foot = who.Length > 0 ? TrackerText.AlwaysAllowed(who) : TrackerText.CardFooter;
        sb.Append($"<div class=\"tp-f\">{Esc(foot)}</div>");
        if (settingsLink) sb.Append(Button("tp-s", "tpsettings", TrackerText.SettingsLink));
        sb.Append("</div>");
        return sb.ToString();
    }

    /// <summary>The two pictures of a copy button: the copy sign, and the tick it turns into for two seconds.</summary>
    private const string CopyIcons =
        "<svg class=\"i-c\" aria-hidden=\"true\" width=\"13\" height=\"13\" viewBox=\"0 0 14 14\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"4.5\" y=\"4.5\" width=\"8\" height=\"8\" rx=\"1.5\"></rect><path d=\"M9.5 4.5v-2a1 1 0 0 0-1-1h-6a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2\"></path></svg>" +
        "<svg class=\"i-k\" aria-hidden=\"true\" width=\"13\" height=\"13\" viewBox=\"0 0 14 14\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M2.5 7.5 5.5 10.5 11.5 3.5\"></path></svg>";

    /// <summary>Plain page for empty/error states.</summary>
    /// <summary>
    /// What the reading pane shows the moment another conversation is picked, before its page is built:
    /// the subject and sender we already know from the list, and "Loading…". Injected into the current page
    /// (no navigation), so it appears at once instead of the previous message staying on screen.
    /// </summary>
    /// <summary>What the reading pane shows the moment another conversation is picked (Q38): its subject and sender,
    /// with "Loading…" and placeholder lines only when it has to be downloaded.</summary>
    public static string LoadingBody(string subject, string sender, string when, bool dark = false, bool downloading = true) =>
        "<style>" +
        (dark ? "html,body{background:#1E2128}" : "") +
        "@keyframes mg-pulse{0%,100%{opacity:.45}50%{opacity:1}}" +
        "@keyframes mg-spin{to{transform:rotate(360deg)}}" +
        ".mg-l{font:13px 'IBM Plex Sans','Segoe UI',sans-serif;color:" + (dark ? "#E9EBF0" : "#1B1F27") + ";padding:22px 30px;max-width:760px}" +
        ".mg-l h1{font:600 22px 'IBM Plex Serif',Georgia,serif;margin:0 0 14px}" +
        ".mg-l .who{display:flex;align-items:center;gap:10px;color:" + (dark ? "#A3AAB6" : "#5A6270") + ";margin-bottom:22px}" +
        ".mg-l .spin{width:16px;height:16px;border:2px solid " + (dark ? "#3C4A82" : "#CFD8F6") + ";border-top-color:" + (dark ? "#9DAEFF" : "#3350C4") + ";border-radius:50%;animation:mg-spin .8s linear infinite}" +
        ".mg-l .bar{height:11px;border-radius:6px;background:" + (dark ? "#2B303B" : "#E8EBF1") + ";margin:10px 0;animation:mg-pulse 1.2s ease-in-out infinite}" +
        "</style>" +
        "<div class=\"mg-l\" role=\"status\" aria-live=\"polite\">" +
        "<h1>" + Esc(subject) + "</h1>" +
        "<div class=\"who\">" + (downloading ? "<span class=\"spin\"></span>" : "") + "<span><b style=\"color:" + (dark ? "#E9EBF0" : "#1B1F27") + "\">" + Esc(sender) + "</b> · " + Esc(when) + (downloading ? " · Loading…" : "") + "</span></div>" +
        (downloading ? "<div class=\"bar\" style=\"width:92%\"></div><div class=\"bar\" style=\"width:84%\"></div><div class=\"bar\" style=\"width:88%\"></div><div class=\"bar\" style=\"width:52%\"></div>" : "") +
        "</div>";

    public static string Placeholder(string title, string detail, bool dark = false) => $$"""
        <!doctype html><html><head><meta charset="utf-8"><style>
        body{margin:0;height:100vh;display:flex;align-items:center;justify-content:center;background:{{(dark ? "#1E2128" : "#fff")}};font:13px 'IBM Plex Sans','Segoe UI',sans-serif;color:{{(dark ? "#A3AAB6" : "#5A6270")}};text-align:center}
        h2{font:600 17px 'IBM Plex Serif',Georgia,serif;color:{{(dark ? "#E9EBF0" : "#1B1F27")}};margin:0 0 6px}
        </style></head><body><div><h2>{{Esc(title)}}</h2><div>{{Esc(detail)}}</div></div></body></html>
        """;
}
