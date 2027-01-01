using System.Net;
using System.Text;
using AngleSharp.Html.Parser;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Feeds;

/// <summary>The page of one feed item, and how many of its pictures were kept back.</summary>
public sealed record FeedPageResult(string Html, int HiddenPictures);

/// <summary>
/// Design RS1: one feed item as a page for the reading pane. The feed's text is cleaned the way an email is, no
/// script runs (the page forbids it, whatever the text holds), pictures load only when they are allowed, and every
/// link is a whole web address — the app opens links in the browser, nothing opens inside Magpie.
/// </summary>
public static class FeedPage
{
    /// <summary>Do this feed's pictures show: the feed's own choice, else Settings → Feeds, else the rule for emails.</summary>
    public static bool ShowsPictures(Feed feed, FeedSettings settings, RemoteImages forEmails) => feed.Pictures switch
    {
        FeedPictures.Always => true,
        FeedPictures.Never => false,
        _ => settings.Pictures switch
        {
            FeedPictures.Always => true,
            FeedPictures.Never => false,
            _ => forEmails == RemoteImages.Always,
        },
    };

    public static FeedPageResult Build(FeedItem item, bool pictures, bool dark)
    {
        var whole = MakeWhole(item.Html, item.Link);
        var (body, hidden) = HtmlRenderer.SanitizeBody(whole.Html, new Dictionary<string, string>(), pictures, logFailure: false);
        if (!pictures)
        {
            hidden = Math.Max(hidden, whole.Pictures);
            // The page is built again when pictures are shown, so it need not remember where they are.
            body = KeptAddress.Replace(body, "");
        }
        var page = HtmlRenderer.PageColour(dark);
        var ink = HtmlRenderer.InkColour(dark);
        var link = HtmlRenderer.LinkColour(dark);
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        // The lock of the page: nothing but its own styles, and pictures only when they are allowed.
        sb.Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'; img-src ")
          .Append(pictures ? "https: http: data:" : "data:").Append("; base-uri 'none'; form-action 'none'\">");
        sb.Append("<meta name=\"referrer\" content=\"no-referrer\">");
        sb.Append("<style>")
          .Append($"html{{background:{page};color-scheme:{(dark ? "dark" : "light")}}}")
          .Append($"body{{margin:0;padding:18px 26px 28px;background:{page};color:{ink};font:15px/1.6 'Segoe UI',-apple-system,system-ui,sans-serif;overflow-wrap:anywhere}}")
          .Append(".item{max-width:760px}")
          .Append($"a{{color:{link}}}")
          .Append("img,video{max-width:100%;height:auto}table{max-width:100%}pre{white-space:pre-wrap}")
          .Append($"blockquote{{margin:10px 0;padding:2px 14px;border-left:3px solid {link}55}}")
          .Append($".more{{margin-top:22px;padding-top:14px;border-top:1px solid {ink}22}}")
          .Append(".more a{font-weight:600;text-decoration:none}.more a:hover{text-decoration:underline}")
          .Append($".files{{margin-top:14px;font-size:13px}}.files p{{margin:0 0 4px;color:{ink}aa}}.files a{{display:block;margin:2px 0}}")
          .Append("</style></head><body><div class=\"item\">");
        sb.Append(body.Length > 0 ? body : "<p>" + Esc(item.Preview) + "</p>");
        if (FeedBook.IsWebAddress(item.Link))
            sb.Append("<div class=\"more\"><a id=\"full\" href=\"").Append(Esc(item.Link)).Append("\" title=\"").Append(Esc(FeedText.FullArticleTip)).Append("\">")
              .Append(Esc(FeedText.FullArticle(FeedBook.Host(item.Link)))).Append(" ↗</a></div>");
        var files = item.Files.Where(f => FeedBook.IsWebAddress(f.Url)).ToList();
        if (files.Count > 0)
        {
            sb.Append("<div class=\"files\"><p>").Append(Esc(FeedText.FilesHeading)).Append("</p>");
            foreach (var f in files)
                sb.Append("<a href=\"").Append(Esc(f.Url)).Append("\">").Append(Esc(f.Name))
                  .Append(f.Length > 0 ? " · " + Esc(HtmlRenderer.FormatSize(f.Length)) : "").Append("</a>");
            sb.Append("</div>");
        }
        sb.Append("</div></body></html>");
        return new FeedPageResult(sb.ToString(), hidden);
    }

    private static readonly System.Text.RegularExpressions.Regex KeptAddress =
        new("\\sdata-magpie-src=\"[^\"]*\"", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string Esc(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static readonly string[] NeverKept = { "script", "iframe", "frame", "object", "embed", "applet", "form", "input", "button", "link", "meta", "base", "video", "audio", "source", "track", "style", "svg", "noscript" };

    /// <summary>
    /// A short mark of what an item's page is made from (title, address, text, files). The reader keeps the page of
    /// the open item while the list is read again, and builds it anew only when this mark changed: a site that
    /// corrects an article is shown corrected at once.
    /// </summary>
    public static string Stamp(FeedItem item)
    {
        var all = string.Join("\n", new[] { item.Title, item.Link, item.Html }.Concat(item.Files.Select(f => f.Url + " " + f.Type + " " + f.Length)));
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(all)));
    }

    /// <summary>
    /// Before the cleaning: short addresses of pictures and links are made whole from the item's own address (a feed
    /// often writes "/img/a.png"), and what a feed item never needs is taken out — scripts, frames, forms, players,
    /// and the extra picture sizes a browser would fetch by itself. Also counts the pictures that sit on a site.
    /// </summary>
    internal static (string Html, int Pictures) MakeWhole(string html, string itemAddress)
    {
        if (string.IsNullOrWhiteSpace(html)) return ("", 0);
        Uri.TryCreate(itemAddress, UriKind.Absolute, out var from);
        try
        {
            var doc = new HtmlParser().ParseDocument("<!DOCTYPE html><html><body>" + html + "</body></html>");
            var body = doc.Body;
            if (body == null) return ("", 0);
            foreach (var el in body.QuerySelectorAll(string.Join(",", NeverKept)).ToList()) el.Remove();
            var pictures = 0;
            foreach (var img in body.QuerySelectorAll("img").ToList())
            {
                var src = img.GetAttribute("src") ?? img.GetAttribute("data-src") ?? "";
                img.RemoveAttribute("srcset");
                img.RemoveAttribute("sizes");
                img.RemoveAttribute("data-src");
                img.RemoveAttribute("loading");
                if (src.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) continue;
                var whole = FeedParser.Whole(src, from);
                if (!FeedBook.IsWebAddress(whole)) { img.Remove(); continue; }
                img.SetAttribute("src", whole);
                pictures++;
            }
            foreach (var a in body.QuerySelectorAll("a[href]").ToList())
            {
                var whole = FeedParser.Whole(a.GetAttribute("href"), from);
                if (FeedBook.IsWebAddress(whole) || whole.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) a.SetAttribute("href", whole);
                else a.RemoveAttribute("href");
            }
            return (body.InnerHtml, pictures);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Log.Warn("feeds: an item's text could not be read, shown as plain text: " + ex.Message);
            return (MimeText.TextToHtml(MimeText.HtmlToText(html)), 0);
        }
    }
}
