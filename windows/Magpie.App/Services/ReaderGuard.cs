using System.IO;
using Magpie.Core;
using Magpie.Core.Mail;
using Microsoft.Web.WebView2.Core;

namespace Magpie.App.Services;

/// <summary>
/// Design TP1 (row 17), the second lock: a reading web view — the reading pane, an email's own window, and the hidden
/// one that prints PDFs — asks this before every request it makes. The first lock is the cleaning of an email's HTML
/// (<see cref="HtmlRenderer"/>); this one only ever says no when the cleaning missed something.
/// <para>What is refused is decided in Core (<see cref="TrackerProtection.Guard"/>): everything from the internet
/// that is not a picture, always; every picture while no email of the page shown shows its pictures; and, with
/// pictures showing and trackers blocked, a picture whose address alone makes it a tracker. The app's own page host
/// (<see cref="WebHost.Host"/>) and data:, blob: and about: addresses are never touched.</para>
/// <para>It fails open: if the filter cannot be set, or a request cannot be judged, one line goes to the log (no
/// address in it) and the page works as it did before this lock.</para>
/// </summary>
public sealed class ReaderGuard
{
    /// <summary>How long after a page was left its late requests still count as its own.</summary>
    private static readonly TimeSpan Late = TimeSpan.FromSeconds(60);

    private readonly string _what;
    private CoreWebView2Environment? _environment;
    private PageGuard _page = PageGuard.Closed;
    private string _key = "";
    private string _leftKey = "";
    private DateTime _leftAt;
    private readonly HashSet<string> _spoiled = new(StringComparer.Ordinal);
    private bool _failureLogged;
    private int _notPictures, _held, _trackers;

    private ReaderGuard(string what) => _what = what;

    /// <summary>A lock that is not set on any web view (tests; a web view whose filter could not be added).</summary>
    public static ReaderGuard Detached(string what = "page") => new(what);

    /// <summary>True when the web view asks this lock before its requests.</summary>
    public bool Attached { get; private set; }

    /// <summary>Requests refused since this lock was made — a number for the log and the tests, never an address.</summary>
    public int Refused { get; private set; }

    /// <summary>
    /// Sets the lock on a web view. Call it before the first page is loaded: a filter added later misses the
    /// requests already made. <paramref name="what"/> names the web view in the log ("reading pane").
    /// </summary>
    public static ReaderGuard Attach(CoreWebView2 core, string what)
    {
        var guard = new ReaderGuard(what);
        try
        {
            guard._environment = core.Environment;
            try
            {
                // The page and every frame in it (each email is a frame). Not the workers of other web views.
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.Document);
            }
            catch (Exception)
            {
                // An older WebView2 on this PC does not know that form; the older one covers the page and its frames too.
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            }
            core.WebResourceRequested += guard.OnRequest;
            guard.Attached = true;
        }
        catch (Exception ex)
        {
            Log.Warn($"second lock: could not be set on the {what} ({ex.GetType().Name}); it is shown without it");
        }
        return guard;
    }

    /// <summary>
    /// The page that is about to be shown, and what it may ask the internet for. Call it just before the page is
    /// handed to the web view.
    /// </summary>
    public void Page(string key, PageGuard? state)
    {
        key ??= "";
        if (key != _key)
        {
            WriteCounts();
            // Pictures of the page that is left may still be on their way; under the next page's rule they can be refused.
            if (_page.PicturesLoad) { _leftKey = _key; _leftAt = DateTime.UtcNow; }
            if (key == _leftKey) _leftKey = "";
        }
        _key = key;
        _page = state ?? PageGuard.Closed;
    }

    /// <summary>
    /// True once for a page some of whose pictures were refused after it was left (they were still loading when a
    /// page that holds pictures took its place): the copy the web view kept has gaps, so it must be sent again.
    /// </summary>
    public bool TakeSpoiled(string key) => _spoiled.Remove(key ?? "");

    /// <summary>The answer for one request of the page shown now, and the counting that goes with a refusal.</summary>
    public GuardVerdict Judge(string? address, bool isPicture)
    {
        var verdict = TrackerProtection.Guard(address, isPicture, WebHost.Host, _page);
        if (verdict == GuardVerdict.Allow) return verdict;
        Refused++;
        switch (verdict)
        {
            case GuardVerdict.NotAPicture: _notPictures++; break;
            case GuardVerdict.PicturesHeld: _held++; break;
            default: _trackers++; break;
        }
        if (verdict != GuardVerdict.NotAPicture && _leftKey.Length > 0 && DateTime.UtcNow - _leftAt < Late) _spoiled.Add(_leftKey);
        return verdict;
    }

    private void OnRequest(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        try
        {
            if (Judge(e.Request.Uri, e.ResourceContext == CoreWebView2WebResourceContext.Image) == GuardVerdict.Allow) return;
            e.Response = _environment!.CreateWebResourceResponse(Stream.Null, 403, "Blocked", "Cache-Control: no-store\r\n");
        }
        catch (Exception ex)
        {
            // Fail open: the request goes ahead as it would have without this lock. Said once, without the address.
            if (_failureLogged) return;
            _failureLogged = true;
            Log.Warn($"second lock: a request of the {_what} could not be judged ({ex.GetType().Name}); it was let through");
        }
    }

    /// <summary>One line for the page that is left, when anything was refused on it: numbers only (row 27).</summary>
    private void WriteCounts()
    {
        if (_notPictures + _held + _trackers == 0) return;
        Log.Info($"second lock: the {_what} refused {_notPictures + _held + _trackers} request(s) — not a picture {_notPictures}, pictures held {_held}, trackers {_trackers}");
        _notPictures = _held = _trackers = 0;
    }
}
