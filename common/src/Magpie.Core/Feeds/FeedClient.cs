using System.Net;
using System.Text;

namespace Magpie.Core.Feeds;

public enum FeedFetch
{
    /// <summary>The site sent the feed.</summary>
    Fresh,
    /// <summary>The site says nothing changed since last time.</summary>
    NotChanged,
    /// <summary>The site answered, but not with a feed Magpie may read.</summary>
    Failed,
    /// <summary>The site could not be reached at all (no connection, no such site, no answer in time).</summary>
    NoConnection,
}

/// <summary>What a site answered when asked for a feed.</summary>
public sealed class FeedAnswer
{
    public FeedFetch Outcome { get; init; }
    public string Text { get; init; } = "";
    /// <summary>The address the text came from, after the site sent Magpie on.</summary>
    public string Address { get; init; } = "";
    public string ContentType { get; init; } = "";
    public string Etag { get; init; } = "";
    public string Modified { get; init; } = "";
    /// <summary>Why it failed, in plain words.</summary>
    public string Problem { get; init; } = "";
    /// <summary>The site asked to wait this long before the next try.</summary>
    public TimeSpan? Wait { get; init; }
    public int Status { get; init; }
}

/// <summary>
/// Design RS1: how Magpie asks a site for a feed. Its web client keeps no cookies and sends no sign-in; a check
/// carries the site's own marks of the last answer ("anything new since last time?"), so an unchanged feed costs the
/// site almost nothing. Only https and http are read, the answer is cut off at <see cref="FeedParser.MaxChars"/>.
/// </summary>
public sealed class FeedClient
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    /// <summary>The longest wait a site may ask for.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);

    private readonly HttpClient _http;

    public FeedClient(HttpClient http) => _http = http;

    /// <summary>The web client for feeds: no cookies, no saved sign-in, a few hops at most.</summary>
    public static HttpClient NewHttp(HttpMessageHandler? handler = null)
    {
        var http = handler == null
            ? new HttpClient(new HttpClientHandler
            {
                UseCookies = false, UseDefaultCredentials = false, AllowAutoRedirect = true, MaxAutomaticRedirections = 5,
                AutomaticDecompression = DecompressionMethods.All,
            })
            : new HttpClient(handler, disposeHandler: false);
        http.Timeout = System.Threading.Timeout.InfiniteTimeSpan;   // each request has its own limit
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Magpie/1.0");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/atom+xml, application/feed+json, application/xml;q=0.9, text/xml;q=0.9, application/json;q=0.8, text/html;q=0.5, */*;q=0.1");
        return http;
    }

    public async Task<FeedAnswer> GetAsync(string address, string etag = "", string modified = "", CancellationToken ct = default)
    {
        if (!FeedBook.IsWebAddress(address)) return new FeedAnswer { Outcome = FeedFetch.Failed, Problem = FeedText.NotWeb };
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, address);
            if (etag.Length > 0) req.Headers.TryAddWithoutValidation("If-None-Match", etag);
            if (modified.Length > 0) req.Headers.TryAddWithoutValidation("If-Modified-Since", modified);
            using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            var status = (int)res.StatusCode;
            var wait = WaitOf(res);
            if (res.StatusCode == HttpStatusCode.NotModified)
                return new FeedAnswer { Outcome = FeedFetch.NotChanged, Status = status, Etag = etag, Modified = modified };
            if (!res.IsSuccessStatusCode)
                return new FeedAnswer { Outcome = FeedFetch.Failed, Status = status, Wait = wait, Problem = ProblemFor(status) };

            var final = res.RequestMessage?.RequestUri?.AbsoluteUri ?? address;
            if (!FeedBook.IsWebAddress(final)) return new FeedAnswer { Outcome = FeedFetch.Failed, Status = status, Problem = FeedText.NotWeb };
            if (res.Content.Headers.ContentLength > FeedParser.MaxChars)
                return new FeedAnswer { Outcome = FeedFetch.Failed, Status = status, Problem = FeedText.TooBig };
            var bytes = await ReadCappedAsync(res.Content, limit.Token).ConfigureAwait(false);
            if (bytes == null) return new FeedAnswer { Outcome = FeedFetch.Failed, Status = status, Problem = FeedText.TooBig };
            return new FeedAnswer
            {
                Outcome = FeedFetch.Fresh, Status = status, Address = final, Wait = wait,
                Text = Decode(bytes, res.Content.Headers.ContentType?.CharSet),
                ContentType = res.Content.Headers.ContentType?.MediaType ?? "",
                Etag = res.Headers.ETag?.ToString() ?? "",
                Modified = res.Content.Headers.TryGetValues("Last-Modified", out var lm) ? lm.FirstOrDefault() ?? "" : "",
            };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new FeedAnswer { Outcome = FeedFetch.NoConnection, Problem = FeedText.NoAnswer };
        }
        catch (HttpRequestException)
        {
            return new FeedAnswer { Outcome = FeedFetch.NoConnection, Problem = FeedText.NoAnswer };
        }
        catch (IOException)
        {
            return new FeedAnswer { Outcome = FeedFetch.NoConnection, Problem = FeedText.NoAnswer };
        }
    }

    /// <summary>The plain words for an answer that is not the feed.</summary>
    public static string ProblemFor(int status) => status switch
    {
        401 or 407 => FeedText.NeedsSignIn,
        403 => FeedText.Refused,
        404 or 410 => FeedText.NotFound,
        429 => FeedText.TooOften,
        408 or 504 => FeedText.NoAnswer,
        _ => FeedText.SiteError(status),
    };

    private static TimeSpan? WaitOf(HttpResponseMessage res)
    {
        var after = res.Headers.RetryAfter;
        TimeSpan? wait = after?.Delta ?? (after?.Date is { } d ? d - DateTimeOffset.UtcNow : null);
        if (wait == null && (int)res.StatusCode == 429) wait = TimeSpan.FromHours(1);
        if (wait == null || wait <= TimeSpan.Zero) return null;
        return wait > LongestWait ? LongestWait : wait;
    }

    private static async Task<byte[]?> ReadCappedAsync(HttpContent content, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var kept = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int n;
        while ((n = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            if (kept.Length + n > FeedParser.MaxChars) return null;
            kept.Write(buffer, 0, n);
        }
        return kept.ToArray();
    }

    /// <summary>Bytes to text: a byte-order mark first, then what the site says, then what the file itself says
    /// (<c>encoding="…"</c> in its first line), else UTF-8.</summary>
    internal static string Decode(byte[] bytes, string? charset)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        var name = (charset ?? "").Trim().Trim('"', '\'');
        if (name.Length == 0)
        {
            var head = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 200));
            var at = head.IndexOf("encoding=", StringComparison.OrdinalIgnoreCase);
            if (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && at > 0 && at + 10 < head.Length)
            {
                var quote = head[at + 9];
                var end = head.IndexOf(quote, at + 10);
                if (quote is '"' or '\'' && end > 0) name = head[(at + 10)..end];
            }
        }
        return EncodingFor(name).GetString(bytes);
    }

    private static Encoding EncodingFor(string name)
    {
        if (name.Length == 0 || name.Equals("utf-8", StringComparison.OrdinalIgnoreCase) || name.Equals("utf8", StringComparison.OrdinalIgnoreCase)) return Encoding.UTF8;
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(name);
        }
        catch (ArgumentException) { return Encoding.UTF8; }
    }
}
