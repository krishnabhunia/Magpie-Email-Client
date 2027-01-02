using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Mail;

/// <summary>A prepared page. The reader shell keeps its scripts and reuses connected, rendered DOM trees.</summary>
public sealed record ReaderPage(string Key, string Fingerprint, string Html, int BlockedImages,
    string Context = "", bool Retain = true, IReadOnlyDictionary<long, bool>? ReadStates = null, long Focus = 0, long FocusToken = 0)
{
    /// <summary>Design TP1: the emails of this page that have trackers (<see cref="RenderResult.Trackers"/>), kept
    /// with the page so a page taken from the cache still knows them — for the bar of "As a bar above the email"
    /// and for "Show blocked trackers". Set it where the page is made: <c>new ReaderPage(…) { Trackers = result.Trackers }</c>.</summary>
    public IReadOnlyList<EmailTrackers> Trackers { get; init; } = Array.Empty<EmailTrackers>();
    /// <summary>Design TP1 (row 17): what the second lock lets this page ask the internet for
    /// (<see cref="PageGuard.Of(IEnumerable{PicturePolicy?}?)"/> over its emails). A page that does not say is closed.</summary>
    public PageGuard Guard { get; init; } = PageGuard.Closed;
    /// <summary>Trackers kept from loading, all emails of the page together.</summary>
    public int TrackersBlocked => Trackers.Where(t => !t.Allowed).Sum(t => t.Count);
    /// <summary>Trackers that were let through, all emails of the page together.</summary>
    public int TrackersAllowed => Trackers.Where(t => t.Allowed).Sum(t => t.Count);

    public long Bytes => 2L * Html.Length;
    public string Style => Between(Html, "<style>", "</style>");
    public string Body => Between(Html, "<body>", "</body>");

    private static string Between(string html, string start, string end)
    {
        var first = html.IndexOf(start, StringComparison.Ordinal);
        if (first < 0) return "";
        first += start.Length;
        var last = html.LastIndexOf(end, StringComparison.Ordinal);
        return last >= first ? html[first..last] : "";
    }

    /// <summary>Content, rather than HTML length, determines whether a prepared page can be reused.</summary>
    /// <param name="trackerNotice">Design TP1 (row 25): the same two choices the page is built with
    /// (<see cref="HtmlRenderer.BuildConversation"/>). With each email's <see cref="RenderMessage.Policy"/> they are
    /// part of the fingerprint, so a cached page is built again when Allow once, an allowed sender, "Block trackers"
    /// or "Show blocked trackers" changes.</param>
    public static string ContentFingerprint(string subject, IReadOnlyList<RenderMessage> messages,
        bool allow, bool dark, int hoverDelayMs, DateTimeOffset now, Func<long, MessageBody, string?>? bodyFingerprint = null,
        TypographySettings? typography = null, TrackerNotice trackerNotice = TrackerNotice.Chip, bool trackerSettings = false)
    {
        var json = JsonSerializer.Serialize(new
        {
            subject, allow, dark, hoverDelayMs, TimeBucket = now.ToUnixTimeSeconds() / 600,
            TrackerNotice = (int)trackerNotice, trackerSettings,
            Typography = new { Chrome = TypographyCss.ReaderChrome(typography), Body = TypographyCss.ReaderBody(typography) },
            Messages = messages.Select(m => new
            {
                Row = new { m.Row.Id, m.Row.FromName, m.Row.FromAddress, m.Row.To, m.Row.Cc, m.Row.Bcc, m.Row.ReplyTo, m.Row.Subject, m.Row.Preview, m.Row.Date },
                Body = m.Body != null && bodyFingerprint?.Invoke(m.Row.Id, m.Body) is { } digest ? (object)digest : m.Body,
                ImageKeys = m.InlineImages.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase),
                Images = m.InlineImages.Where(p => m.Body == null || !m.Body.Images.TryGetValue(p.Key, out var stored) || stored != p.Value)
                    .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase),
                m.IsMine, m.LoadingText, m.LoadError, m.DeliveryReceipt, m.KeptIn, m.DeletedNote, m.DeletedTip,
                Pictures = m.Policy?.Key ?? "",
            }),
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }
}
