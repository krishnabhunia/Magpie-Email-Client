using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.Core.Tests;

/// <summary>
/// Design TP1 (queue 68, issue #77): tracker protection. The three signs that make a picture a tracker, each alone;
/// what is not a tracker; the user's address in every spelling; Magpie's own list (host and path); the policy for one
/// email; the link cleaner; the words; the settings. Then the five shapes of design doubt 1 through the picture
/// blocking, and stage 2: the blocking on the parsed HTML, the chip and its card in the conversation page, the
/// page's fingerprint, the quote of a reply and a forward, and the saved web page.
/// </summary>
public class Release3500Tests
{
    private static readonly string[] Mine = { "Mira@Example.com", "m.rao+news@example.org", "office@rao-traders.example" };

    private static readonly PictureFacts Banner = new("600", "120");
    private static readonly PictureFacts Pixel = new("1", "1");

    // ---- sign 1: the list (row 2) ----

    /// <summary>One "opened" address for every line of the list, by the service's name.</summary>
    private static readonly Dictionary<string, string> OpenedAddresses = new()
    {
        ["Mailchimp"] = "https://acme.us12.list-manage.com/track/open.php?u=1f&id=2a&e=3c",
        ["Mailchimp Transactional"] = "https://mandrillapp.com/track/open.php?u=30112&id=ab12",
        ["SendGrid"] = "https://u4471.ct.sendgrid.net/wf/open?upn=u001.abc",
        ["HubSpot"] = "http://track.hubspot.com/__ptq.gif?a=5512&k=14&r=x",
        ["Constant Contact"] = "https://r20.rs6.net/on.jsp?ca=11&a=22&c=33&ch=44",
        ["Salesforce Marketing Cloud"] = "http://cl.exct.net/open.aspx?ffcb10-fe8d-15737c",
        ["Amazon SES"] = "https://x7k2.r.us-east-1.awstrack.me/I0/0101018f/abc=123",
        ["Google Analytics"] = "https://www.google-analytics.com/collect?v=1&t=event&ec=email&ea=open",
        ["Mixpanel"] = "https://api.mixpanel.com/track/?data=eyJldmVudCI6Im9wZW4ifQ&img=1",
        ["Mailtrack"] = "https://mailtrack.io/trace/mail/8c1f0a.png?u=551",
        ["Streak"] = "https://mailfoogae.appspot.com/t?sender=aGVsbG8&type=zerocontent",
        ["Yesware"] = "http://t.yesware.com/t/0a1b2c/3d4e5f/spacer.gif",
    };

    [Fact]
    public void Every_line_of_the_list_names_a_known_tracker()
    {
        Assert.Equal(TrackerList.Entries.Count, OpenedAddresses.Count);
        Assert.Equal(TrackerList.Entries.Count, TrackerList.Entries.Select(e => e.Name).Distinct().Count());
        foreach (var entry in TrackerList.Entries)
        {
            var address = OpenedAddresses[entry.Name];
            Assert.Same(entry, TrackerList.Find(address));
            // The list alone is enough: a picture of ordinary size, with nobody's address in it.
            var hit = TrackerProtection.Classify(address, Banner, Mine);
            Assert.NotNull(hit);
            Assert.Equal(TrackerKind.Known, hit.Kind);
            Assert.Equal(entry.Name, hit.Service);
            Assert.EndsWith(entry.Host, hit.Host);
            Assert.Equal(entry.Host, entry.Host.ToLowerInvariant());
            Assert.True(entry.Path.Length == 0 || entry.Path.StartsWith('/'));
        }
    }

    [Theory]
    [InlineData("https://acme.us12.list-manage.com/images/logo.png")]          // the service's own ordinary picture
    [InlineData("https://acme.us12.list-manage.com/track/click.png")]
    [InlineData("https://track.hubspot.com/hub/5512/banner.png")]
    [InlineData("https://u4471.ct.sendgrid.net/wf/banner.png")]
    [InlineData("https://api.mixpanel.com/site_media/logo.png")]
    [InlineData("https://mailtrack.io/images/logo.png")]
    [InlineData("https://evil-list-manage.com/track/open.php")]                 // not the host, only its letters
    [InlineData("https://list-manage.com.example.org/track/open.php")]
    [InlineData("https://cdn.example.org/track/open.php")]                      // the path alone is not enough
    [InlineData("https://cdn.example.org/?next=https://x.list-manage.com/track/open.php")]
    public void An_ordinary_picture_of_a_listed_service_is_not_a_hit(string address)
    {
        Assert.Null(TrackerList.Find(address));
        Assert.Null(TrackerProtection.Classify(address, Banner, Mine));
    }

    [Theory]
    [InlineData("HTTPS://ACME.US12.LIST-MANAGE.COM/track/open.php?u=1")]
    [InlineData("//acme.us12.list-manage.com/track/open.php?u=1")]               // asked for over https
    [InlineData("  https://acme.us12.list-manage.com/track/open.php?u=1  ")]
    [InlineData("https:\\\\acme.us12.list-manage.com\\track\\open.php?u=1")]     // a browser reads \ as /
    [InlineData("https://acme.us12.list-\nmanage.com/track/open.php?u=1")]       // and drops line breaks
    [InlineData("https:acme.us12.list-manage.com/track/open.php?u=1")]
    [InlineData("https://acme.us12.list-manage.com./track/open.php?u=1")]
    public void The_list_reads_an_address_the_way_a_browser_does(string address)
    {
        Assert.True(TrackerProtection.IsRemote(address));
        Assert.Equal("Mailchimp", TrackerList.Find(address)?.Name);
        Assert.Equal("Mailchimp", TrackerProtection.Classify(address, Banner, null)?.Service);
    }

    // ---- sign 2: invisible (row 3) ----

    [Theory]
    [InlineData("1", "1", null, true)]
    [InlineData("2", "2", null, true)]
    [InlineData("1px", "1px", null, true)]
    [InlineData(" 1 ", "2", null, true)]
    [InlineData("0", "50", null, true)]                       // one side of 0 is enough
    [InlineData("300", "0", null, true)]
    [InlineData("0", null, null, true)]
    [InlineData(null, null, "width:1px;height:1px", true)]     // its own style
    [InlineData(null, null, "WIDTH: 1PX; HEIGHT: 2px !important", true)]
    [InlineData("600", "80", "height:0", true)]
    [InlineData("600", "80", "max-height:0;width:0px", true)]
    [InlineData("600", "80", "display:none", true)]
    [InlineData("600", "80", "color:red; DISPLAY : NONE !important", true)]
    [InlineData("600", "80", "visibility:hidden", true)]
    [InlineData("600", "80", "opacity:0", true)]
    [InlineData("600", "80", "opacity: 0.0", true)]
    [InlineData("600", "80", "display:block;display:none", true)]            // the later one counts
    [InlineData("600", "80", "display:none!important;display:block", true)]  // unless the earlier is !important
    [InlineData("1", "1", "background:url(\"a;width:600px\");border:0", true)]
    [InlineData("3", "3", null, false)]
    [InlineData("2", "3", null, false)]
    [InlineData("600", "1", null, false)]                     // a line across the email stays
    [InlineData("1", "600", null, false)]
    [InlineData("1", null, null, false)]                      // the other side is not known
    [InlineData(null, null, null, false)]                     // no size in the HTML at all
    [InlineData("100%", "1", null, false)]
    [InlineData("auto", "auto", null, false)]
    [InlineData("1", "1", "width:600px;height:80px", false)]   // the style wins over the attributes
    [InlineData("1", "1", "width:100%", false)]
    [InlineData("600", "80", "opacity:0.5", false)]
    [InlineData("600", "80", "display:block;visibility:visible", false)]
    [InlineData("600", "80", "display:block;display:none;display:inline", false)]
    public void Invisible_is_decided_from_the_size_and_the_own_style(string? width, string? height, string? style, bool invisible)
    {
        Assert.Equal(invisible, TrackerProtection.IsInvisible(width, height, style));
        Assert.Equal(invisible, TrackerProtection.IsInvisible(new PictureFacts(width, height, style)));
        var hit = TrackerProtection.Classify("https://img.northwind.example/p.gif?c=9f31", new PictureFacts(width, height, style), Mine);
        if (!invisible) { Assert.Null(hit); return; }
        Assert.Equal(new TrackerHit(TrackerKind.Invisible, "img.northwind.example"), hit);
    }

    [Theory]
    [InlineData("display:none", true)]
    [InlineData("visibility: hidden", true)]
    [InlineData("opacity:0;color:red", true)]
    [InlineData("color:red", false)]
    [InlineData("overflow:hidden", false)]
    public void A_picture_inside_something_hidden_is_invisible(string ancestorStyle, bool invisible)
    {
        var above = new[] { "margin:0", ancestorStyle, "font-size:14px" };
        Assert.Equal(invisible, TrackerProtection.IsInvisible("600", "80", "border:0", above));
        var hit = TrackerProtection.Classify("https://img.northwind.example/p.gif", new PictureFacts("600", "80", "border:0", above), Mine);
        Assert.Equal(invisible ? TrackerKind.Invisible : null, hit?.Kind);
    }

    [Theory]
    // visibility is handed down and can be taken back: the nearest element that names it decides, the picture first.
    [InlineData("visibility:visible", new[] { "visibility:hidden" }, false)]                    // the picture takes it back
    [InlineData("border:0", new[] { "visibility:visible", "visibility:hidden" }, false)]         // something nearer takes it back
    [InlineData("border:0", new[] { "padding:0", "visibility:visible", "color:red", "visibility:hidden" }, false)]
    [InlineData("border:0", new[] { "visibility:hidden", "visibility:visible" }, true)]          // hidden is the nearer one
    [InlineData("visibility:hidden", new[] { "visibility:visible" }, true)]
    [InlineData("border:0", new[] { "visibility:hidden" }, true)]
    [InlineData("visibility:inherit", new[] { "visibility:hidden" }, true)]                      // "inherit" names nothing
    [InlineData("visibility:unset", new[] { "color:red", "visibility:hidden" }, true)]
    [InlineData("visibility:nonsense", new[] { "visibility:hidden" }, true)]                     // a word CSS does not know
    [InlineData("visibility:inherit", new[] { "visibility:visible", "visibility:hidden" }, false)]
    [InlineData("visibility:initial", new[] { "visibility:hidden" }, false)]
    [InlineData("VISIBILITY: Visible !important", new[] { "margin:0", "Visibility:HIDDEN" }, false)]
    [InlineData("visibility:collapse", new string[0], true)]                                     // "collapse" hides a picture
    [InlineData("border:0", new[] { "visibility:collapse" }, true)]
    [InlineData("visibility:visible", new string[0], false)]
    // display:none and opacity:0 cannot be taken back by what is inside them.
    [InlineData("visibility:visible", new[] { "display:none" }, true)]
    [InlineData("visibility:visible;display:block;opacity:1", new[] { "visibility:visible", "opacity:0" }, true)]
    [InlineData("display:block", new[] { "visibility:visible", "display:none", "visibility:visible" }, true)]
    public void Hidden_visibility_can_be_taken_back_by_what_is_inside_but_display_and_opacity_cannot(string own, string[] above, bool invisible)
    {
        Assert.Equal(invisible, TrackerProtection.IsInvisible("600", "80", own, above));
        Assert.Equal(invisible, TrackerProtection.IsInvisible(new PictureFacts("600", "80", own, above)));
        var hit = TrackerProtection.Classify("https://img.northwind.example/p.gif", new PictureFacts("600", "80", own, above), Mine);
        Assert.Equal(invisible ? TrackerKind.Invisible : null, hit?.Kind);
    }

    [Fact]
    public void A_visible_picture_inside_something_hidden_is_shown_and_stays_in_a_saved_page()
    {
        // The pattern of a template that hides a block and shows one part of it again.
        const string shown = "https://img.northwind.example/banner.png";
        const string hidden = "https://img.northwind.example/spacer.png";
        var html = "<div style=\"visibility:hidden\"><p>Preheader</p>"
            + $"<table><tr><td style=\"visibility:visible\"><img src=\"{shown}\" width=\"600\" height=\"120\" alt=\"Lisbon\"></td></tr></table>"
            + $"<img src=\"{hidden}\" width=\"600\" height=\"20\"></div>";
        var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
        var facts = PictureFacts.Of(doc.QuerySelector("td img")!);
        Assert.Equal(new[] { "visibility:visible", "visibility:hidden" }, facts.AncestorStyles);   // the nearest first
        Assert.False(TrackerProtection.IsInvisible(facts));

        var body = HtmlRenderer.SanitizeBody(html, NoInline, Policy(pictures: true));
        Assert.Contains($" src=\"{shown}\"", body.Html);
        Assert.DoesNotContain(hidden, body.Html);                                                   // still hidden: a tracker
        Assert.Equal(new[] { TrackerKind.Invisible }, body.Trackers.Select(t => t.Kind));
        Assert.Contains($" src=\"{shown}\"", EmailSaver.HtmlOf(Mail(7), Letter(html), Policy(pictures: true)));
        // While pictures wait it is one ordinary picture that waits, not a tracker.
        var waiting = HtmlRenderer.SanitizeBody(html, NoInline, Policy(pictures: false));
        Assert.Equal(1, waiting.BlockedImages);
        Assert.Single(waiting.Trackers);
    }

    [Fact]
    public void The_facts_of_a_picture_are_read_from_the_parsed_HTML()
    {
        var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(
            "<div style=\"display:none\"><table><tr><td style=\"padding:0\"><img id=\"a\" width=\"600\" height=\"80\" style=\"border:0\" src=\"https://img.northwind.example/a.png\"></td></tr></table></div>"
            + "<p><img id=\"b\" src=\"https://img.northwind.example/b.png\" height=1 width=1></p><p><img id=\"c\" src=\"https://img.northwind.example/c.png\"></p>");
        var a = PictureFacts.Of(doc.GetElementById("a")!);
        Assert.Equal(("600", "80", "border:0", false), (a.Width, a.Height, a.Style, a.IsBackground));
        Assert.Equal(new[] { "padding:0", "display:none" }, a.AncestorStyles);
        Assert.True(TrackerProtection.IsInvisible(a));

        var b = PictureFacts.Of(doc.GetElementById("b")!);
        Assert.Equal(("1", "1", (string?)null), (b.Width, b.Height, b.Style));
        Assert.Empty(b.AncestorStyles!);
        Assert.True(TrackerProtection.IsInvisible(b));

        var c = PictureFacts.Of(doc.GetElementById("c")!);
        Assert.False(TrackerProtection.IsInvisible(c));
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/c.png", c, Mine));
    }

    // ---- sign 3: the address (row 4) ----

    [Theory]
    // plain, whatever the letter case
    [InlineData("https://img.northwind.example/o.gif?e=mira@example.com&c=4")]
    [InlineData("https://img.northwind.example/o/MIRA@EXAMPLE.COM/p.gif")]
    // percent-encoded, once and twice
    [InlineData("https://img.northwind.example/o.gif?e=mira%40example.com")]
    [InlineData("https://img.northwind.example/o.gif?e=%6dira%40example%2Ecom")]
    [InlineData("https://img.northwind.example/o.gif?next=%2Fp%3Fe%3Dmira%2540example.com")]
    // base64: standard, without the "=", with the "=" percent-encoded, in a path, of another letter case
    [InlineData("https://img.northwind.example/o.gif?d=bWlyYUBleGFtcGxlLmNvbQ==")]
    [InlineData("https://img.northwind.example/o.gif?d=bWlyYUBleGFtcGxlLmNvbQ")]
    [InlineData("https://img.northwind.example/o.gif?d=bWlyYUBleGFtcGxlLmNvbQ%3D%3D")]
    [InlineData("https://img.northwind.example/open/bWlyYUBleGFtcGxlLmNvbQ/p.gif")]
    [InlineData("https://img.northwind.example/o.gif?d=TWlyYUBFeGFtcGxlLmNvbQ==")]
    // base64 inside a longer code, wherever it starts
    [InlineData("https://img.northwind.example/o.gif?d=eyJlIjoibWlyYUBleGFtcGxlLmNvbSIsImMiOjd9")]
    [InlineData("https://img.northwind.example/o.gif?d=eG1pcmFAZXhhbXBsZS5jb20=")]
    [InlineData("https://img.northwind.example/o.gif?d=eHltaXJhQGV4YW1wbGUuY29t")]
    [InlineData("https://img.northwind.example/t/v2-eHltaXJhQGV4YW1wbGUuY29t.gif")]
    // hashes of the address in small letters, as hex in either case
    [InlineData("https://img.northwind.example/o.gif?h=a31d59291f4b506510452e705ea6cf34")]
    [InlineData("https://img.northwind.example/avatar/A31D59291F4B506510452E705EA6CF34.png")]
    [InlineData("https://img.northwind.example/o.gif?h=56f8b5253bc67e2272bb1d8956d36b210894c2cd")]
    [InlineData("https://img.northwind.example/o.gif?h=4a899fe8330eb86045488c8e2bb06ed6c3c0fddf64bbdc76bd7e36987ba1dd37")]
    public void An_address_that_holds_your_address_is_found(string address)
    {
        Assert.True(TrackerProtection.CarriesAddress(address, Mine));
        Assert.True(TrackerProtection.CarriesAddress(address, new[] { "mira@example.com" }));
        // This sign alone is enough: the picture has an ordinary size and its host is not on the list.
        Assert.Equal(new TrackerHit(TrackerKind.CarriesAddress, "img.northwind.example"), TrackerProtection.Classify(address, Banner, Mine));
        // …and a CSS background is checked for it too.
        Assert.Equal(TrackerKind.CarriesAddress, TrackerProtection.Classify(address, PictureFacts.Background, Mine)?.Kind);
    }

    [Fact]
    public void Every_account_and_alias_is_tried_in_every_spelling()
    {
        foreach (var mine in Mine)
        {
            var lower = mine.ToLowerInvariant();
            var bytes = Encoding.UTF8.GetBytes(lower);
            var standard = Convert.ToBase64String(bytes);
            var spellings = new[]
            {
                lower, mine.ToUpperInvariant(), Uri.EscapeDataString(lower), Uri.EscapeDataString(Uri.EscapeDataString(lower)),
                standard, standard.TrimEnd('='), standard.Replace('+', '-').Replace('/', '_'), standard.Replace('+', '-').Replace('/', '_').TrimEnd('='),
                Convert.ToBase64String(Encoding.UTF8.GetBytes(mine)),
                Convert.ToHexString(MD5.HashData(bytes)).ToLowerInvariant(), Convert.ToHexString(SHA1.HashData(bytes)),
                Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            };
            foreach (var spelling in spellings)
            {
                var address = "https://px.northwind.example/o.gif?u=77&r=" + spelling + "&z=1";
                Assert.True(TrackerProtection.CarriesAddress(address, Mine), $"{mine}: {spelling}");
                Assert.False(TrackerProtection.CarriesAddress(address, Mine.Where(m => m != mine)), $"others: {spelling}");
            }
        }
    }

    [Fact]
    public void Base64_is_read_in_both_alphabets()
    {
        // "id?jo~rao@example.net" needs both of the letters the two alphabets spell differently.
        var mine = new[] { "jo~rao@example.net" };
        Assert.True(TrackerProtection.CarriesAddress("https://px.example.org/o.gif?d=aWQ/am9+cmFvQGV4YW1wbGUubmV0", mine));
        Assert.True(TrackerProtection.CarriesAddress("https://px.example.org/o.gif?d=aWQ_am9-cmFvQGV4YW1wbGUubmV0", mine));
        Assert.True(TrackerProtection.CarriesAddress("https://px.example.org/o.gif?d=aWQ%2Fam9%2BcmFvQGV4YW1wbGUubmV0", mine));
        Assert.False(TrackerProtection.CarriesAddress("https://px.example.org/o.gif?d=aWQ_am9-cmFvQGV4YW1wbGUubmV0", Mine));
    }

    [Theory]
    [InlineData("https://img.northwind.example/o.gif?e=someone.else@example.com")]
    [InlineData("https://img.northwind.example/o.gif?d=c29tZW9uZS5lbHNlQGV4YW1wbGUuY29t")]       // someone else, base64
    [InlineData("https://img.northwind.example/o.gif?h=5d41402abc4b2a76b9719d911017c592")]         // another MD5
    [InlineData("https://img.northwind.example/o.gif?d=bWlyYUBleGFtcGxl")]                          // only a part of it
    [InlineData("https://example.com/mira/banner.png")]
    [InlineData("https://img.northwind.example/o.gif?c=9f31a7e0c4&u=551207")]                       // a code that is not the address
    [InlineData("")]
    public void An_address_without_your_address_is_not(string address)
    {
        Assert.False(TrackerProtection.CarriesAddress(address, Mine));
        Assert.Null(TrackerProtection.Classify(address, Banner, Mine));
    }

    [Fact]
    public void With_no_address_of_your_own_nothing_carries_it()
    {
        Assert.False(TrackerProtection.CarriesAddress("https://img.northwind.example/o.gif?e=mira@example.com", null));
        Assert.False(TrackerProtection.CarriesAddress("https://img.northwind.example/o.gif?e=mira@example.com", new[] { "", "  ", "not-an-address" }));
        Assert.False(TrackerProtection.CarriesAddress(null, Mine));
    }

    // ---- what is not a tracker (row 5), and which sign is named ----

    [Fact]
    public void An_ordinary_picture_is_not_a_tracker()
    {
        // A 600 × 1 line, a picture with a size, a picture with no size from a host Magpie does not know.
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/line.png", new PictureFacts("600", "1"), Mine));
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/hero.jpg?v=3", Banner, Mine));
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/hero.jpg", PictureFacts.None, Mine));
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/hero.jpg", null, Mine));
        // A CSS background has no size to read: a hidden or tiny one is not "invisible".
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/bg.png", PictureFacts.Background, Mine));
        Assert.Null(TrackerProtection.Classify("https://img.northwind.example/bg.png", new PictureFacts("1", "1", "display:none", new[] { "display:none" }, IsBackground: true), Mine));
        Assert.False(TrackerProtection.IsInvisible(new PictureFacts("1", "1", IsBackground: true)));
    }

    [Theory]
    [InlineData("cid:logo@northwind")]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")]
    [InlineData("images/spacer.gif")]
    [InlineData("/images/spacer.gif?e=mira@example.com")]
    [InlineData("")]
    [InlineData(null)]
    public void A_picture_inside_the_email_is_never_a_tracker(string? address)
    {
        Assert.False(TrackerProtection.IsRemote(address));
        Assert.Null(TrackerProtection.Classify(address, Pixel, Mine));
        Assert.Equal("", TrackerProtection.HostOf(address));
        Assert.Equal(new PictureVerdict(true, null), PicturePolicy.BlockAll.Judge(address, Pixel));
    }

    [Fact]
    public void One_sign_is_enough_and_the_one_that_says_most_is_named()
    {
        var known = "https://acme.us12.list-manage.com/track/open.php?e=mira@example.com";
        Assert.Equal(new TrackerHit(TrackerKind.Known, "acme.us12.list-manage.com", "Mailchimp"), TrackerProtection.Classify(known, Pixel, Mine));
        var carries = "https://img.northwind.example/o.gif?e=mira@example.com";
        Assert.Equal(TrackerKind.CarriesAddress, TrackerProtection.Classify(carries, Pixel, Mine)?.Kind);
        Assert.Equal(TrackerKind.Invisible, TrackerProtection.Classify(carries, Pixel, null)?.Kind);
        // Known and Carries your address for a background; never Invisible.
        Assert.Equal(TrackerKind.Known, TrackerProtection.Classify(known, PictureFacts.Background, null)?.Kind);
        Assert.Equal("img.northwind.example", TrackerProtection.HostOf("HTTPS://IMG.Northwind.Example:8443/o.gif?x=1"));
    }

    // ---- counting (row 9) ----

    [Fact]
    public void A_picture_used_five_times_counts_once()
    {
        var same = Enumerable.Repeat("https://img.northwind.example/o.gif?c=1", 5);
        Assert.Equal(1, TrackerProtection.CountDistinct(same));
        Assert.Equal(3, TrackerProtection.CountDistinct(new[]
        {
            "https://img.northwind.example/o.gif?c=1", "HTTPS://IMG.NORTHWIND.EXAMPLE/o.gif?c=1", "//img.northwind.example/o.gif?c=1",
            " https://img.northwind.example/o.gif?c=1 ",
            "https://img.northwind.example/o.gif?c=2", "https://img.northwind.example/O.gif?c=1", "", null,
        }));
        Assert.Equal(0, TrackerProtection.CountDistinct(null));

        var tally = new TrackerTally();
        var hit = new TrackerHit(TrackerKind.Invisible, "img.northwind.example");
        Assert.True(tally.Add("https://img.northwind.example/o.gif?c=1", hit));
        Assert.False(tally.Add("https://IMG.northwind.example/o.gif?c=1", hit));
        Assert.True(tally.Add("https://acme.us12.list-manage.com/track/open.php?u=1", new TrackerHit(TrackerKind.Known, "acme.us12.list-manage.com", "Mailchimp")));
        Assert.True(tally.Add("https://img.northwind.example/o.gif?c=2", hit));
        Assert.Equal(3, tally.Count);
        Assert.Equal(new[] { TrackerKind.Invisible, TrackerKind.Known, TrackerKind.Invisible }, tally.Hits.Select(h => h.Kind));
        Assert.Equal("3 trackers blocked", TrackerText.Chip(tally.Count));
    }

    // ---- the policy for one email (rows 7, 12, 13, 18, 22) ----

    private const string Tracker = "https://acme.us12.list-manage.com/track/open.php?u=1";
    private const string Ordinary = "https://img.northwind.example/hero.jpg";

    [Fact]
    public void Trackers_stay_blocked_when_pictures_show()
    {
        Assert.Equal((false, TrackerKind.Known), Verdict(PicturePolicy.BlockAll, Tracker));
        Assert.Equal((false, null), Verdict(PicturePolicy.BlockAll, Ordinary));

        Assert.Equal((false, TrackerKind.Known), Verdict(PicturePolicy.ShowPictures, Tracker));
        Assert.Equal((true, null), Verdict(PicturePolicy.ShowPictures, Ordinary));
        Assert.False(PicturePolicy.ShowPictures.TrackersLoad);

        // Allowed: the tracker loads and is still named, for the amber chip.
        Assert.Equal((true, TrackerKind.Known), Verdict(PicturePolicy.ShowEverything, Tracker));
        Assert.True(PicturePolicy.ShowEverything.TrackersLoad);

        // An allowed sender whose pictures do not show: nothing loads.
        var waiting = PicturePolicy.BlockAll with { AllowedSender = true };
        Assert.Equal((false, TrackerKind.Known), Verdict(waiting, Tracker));
        Assert.False(waiting.TrackersLoad);

        // "Block trackers" off: as before TP1 — nothing is looked for.
        Assert.Equal((true, null), Verdict(PicturePolicy.AsBefore(true), Tracker));
        Assert.Equal((false, null), Verdict(PicturePolicy.AsBefore(false), Tracker));
        Assert.Null(PicturePolicy.AsBefore(true).Classify(Tracker, Pixel));
    }

    private static (bool, TrackerKind?) Verdict(PicturePolicy policy, string address)
    {
        var v = policy.Judge(address, Banner);
        Assert.Equal(v.Loads, policy.Loads(v.Tracker));
        return (v.Loads, v.Tracker?.Kind);
    }

    [Fact]
    public void The_policy_knows_your_addresses()
    {
        var carries = "https://img.northwind.example/o.gif?e=mira%40example.com";
        Assert.Null(PicturePolicy.ShowPictures.Classify(carries, Banner));
        var policy = PicturePolicy.ShowPictures with { MyAddresses = Mine };
        Assert.Equal(TrackerKind.CarriesAddress, policy.Classify(carries, Banner)?.Kind);
        Assert.False(policy.Judge(carries, Banner).Loads);
        // Changing the addresses of a copy changes what it finds.
        var other = policy with { MyAddresses = new[] { "someone.else@example.com" } };
        Assert.Null(other.Classify(carries, Banner));
        Assert.Equal(TrackerKind.CarriesAddress, policy.Classify(carries, Banner)?.Kind);
        Assert.Equal(policy, PicturePolicy.ShowPictures with { MyAddresses = Mine.ToList() });
        Assert.NotEqual(policy, other);
        Assert.NotEqual(policy.Key, (policy with { AllowedSender = true }).Key);
        Assert.NotEqual(PicturePolicy.BlockAll.Key, PicturePolicy.ShowPictures.Key);
        Assert.NotEqual(PicturePolicy.AsBefore(true).Key, PicturePolicy.ShowPictures.Key);
    }

    [Fact]
    public void The_policy_of_an_email_follows_the_settings()
    {
        var settings = new TrackerSettings();
        settings.Allow("News@Northwind.example");

        var stranger = PicturePolicy.For(settings, picturesShown: true, Mine, "hello@contoso.example");
        Assert.Equal((true, true, false), (stranger.AllowPictures, stranger.BlockTrackers, stranger.AllowedSender));
        Assert.Equal(Mine, stranger.MyAddresses);

        // A sender allowed for good: their trackers load whenever their pictures load.
        var allowed = PicturePolicy.For(settings, picturesShown: true, Mine, "news@northwind.example");
        Assert.True(allowed.AllowedSender);
        Assert.True(allowed.Judge(Tracker, Pixel).Loads);
        Assert.False(PicturePolicy.For(settings, picturesShown: false, Mine, "news@northwind.example").Judge(Tracker, Pixel).Loads);

        // Allow once: pictures and trackers of the conversation, whoever sent them.
        var once = PicturePolicy.For(settings, picturesShown: false, Mine, "hello@contoso.example", allowedOnce: true);
        Assert.Equal((true, true), (once.AllowPictures, once.AllowedSender));
        Assert.Equal(new PictureVerdict(true, new TrackerHit(TrackerKind.Known, "acme.us12.list-manage.com", "Mailchimp")), once.Judge(Tracker, Pixel));

        // In Spam the sender list does not count; pictures after Load images, trackers stay out.
        var spam = PicturePolicy.For(settings, picturesShown: true, Mine, "news@northwind.example", inSpam: true);
        Assert.False(spam.AllowedSender);
        Assert.False(spam.Judge(Tracker, Pixel).Loads);
        Assert.True(spam.Judge(Ordinary, Banner).Loads);
        settings.HoldSpam = false;
        Assert.True(PicturePolicy.For(settings, picturesShown: true, Mine, "news@northwind.example", inSpam: true).AllowedSender);

        // "Block trackers" off.
        settings.Block = false;
        var off = PicturePolicy.For(settings, picturesShown: true, Mine, "hello@contoso.example");
        Assert.Equal(new PictureVerdict(true, null), off.Judge(Tracker, Pixel));
        Assert.Equal(PicturePolicy.AsBefore(true) with { MyAddresses = Mine }, off);
    }

    [Theory]
    //          setting               once   trusted spam   hold   shown
    [InlineData(RemoteImages.Ask,     false, false,  false, true,  false)]
    [InlineData(RemoteImages.Ask,     false, true,   false, true,  true)]
    [InlineData(RemoteImages.Ask,     true,  false,  false, true,  true)]
    [InlineData(RemoteImages.Always,  false, false,  false, true,  true)]
    [InlineData(RemoteImages.Never,   false, true,   false, true,  false)]
    [InlineData(RemoteImages.Never,   true,  false,  false, true,  true)]
    // In Spam nothing loads by itself, whatever "Always load" or the sender list say…
    [InlineData(RemoteImages.Always,  false, true,   true,  true,  false)]
    [InlineData(RemoteImages.Ask,     false, true,   true,  true,  false)]
    // …Load images still works for the open conversation…
    [InlineData(RemoteImages.Ask,     true,  false,  true,  true,  true)]
    [InlineData(RemoteImages.Always,  true,  false,  true,  true,  true)]
    // …and with the switch off Spam is a folder like any other.
    [InlineData(RemoteImages.Always,  false, false,  true,  false, true)]
    [InlineData(RemoteImages.Ask,     false, true,   true,  false, true)]
    public void In_Spam_pictures_show_only_after_Load_images(RemoteImages setting, bool once, bool trusted, bool spam, bool hold, bool shown) =>
        Assert.Equal(shown, TrackerProtection.PicturesShow(setting, once, trusted, spam, hold));

    // ---- addresses in CSS, for the page builder ----

    [Fact]
    public void Picture_addresses_are_found_in_CSS()
    {
        // The four shapes the sanitiser writes, and the ones a pattern over the text missed (design doubt 1).
        var css = "color: red; background: url(\"https://t1.example.net/o.gif?a=1&b=2\") no-repeat; "
            + "background-image: URL( '//t2.example.net/o.gif' ); list-style-image: url(https://t3.example.net/o(1\\).gif); "
            + "content: url(data:image/png;base64,AAAA); /* url(https://not.example/x.gif) */ "
            + "cursor: -webkit-image-set(\"https://t4.example.net/a.png\" 1x, url(\"https://t4.example.net/b.png\") 2x); font-family: \"url(x)\", 'Plex'";
        var found = TrackerProtection.CssAddresses(css);
        Assert.Equal(new[]
        {
            "https://t1.example.net/o.gif?a=1&b=2", "//t2.example.net/o.gif", "https://t3.example.net/o(1).gif",
            "data:image/png;base64,AAAA", "https://t4.example.net/a.png", "https://t4.example.net/b.png",
        }, found.Select(f => f.Address));
        Assert.Equal(new[] { true, true, true, false, true, true }, found.Select(f => TrackerProtection.IsRemote(f.Address)));
        Assert.Equal("url(\"https://t1.example.net/o.gif?a=1&b=2\")", css.Substring(found[0].Start, found[0].Length));
        Assert.Equal("URL( '//t2.example.net/o.gif' )", css.Substring(found[1].Start, found[1].Length));
        Assert.Equal("\"https://t4.example.net/a.png\"", css.Substring(found[4].Start, found[4].Length));

        // Replaced from the last one backwards, nothing of the internet is left.
        var blocked = css;
        foreach (var f in found.Reverse().Where(f => TrackerProtection.IsRemote(f.Address)))
            blocked = blocked[..f.Start] + "none" + blocked[(f.Start + f.Length)..];
        Assert.DoesNotContain("example.net", blocked);
        Assert.Contains("url(data:image/png;base64,AAAA)", blocked);
        Assert.Contains("color: red; background: none no-repeat;", blocked);

        Assert.Equal("https://t5.example.net/o.gif", Assert.Single(TrackerProtection.CssAddresses(".a { background: url(\\68ttps://t5.example.net/o.gif) }")).Address);
        Assert.Equal("https://t6.example.net/o.gif", Assert.Single(TrackerProtection.CssAddresses("background:url(https://t6.example.net/o.gif")).Address);
        Assert.Empty(TrackerProtection.CssAddresses("color: red; width: calc(100% - 2px); curl(x)"));
        Assert.Empty(TrackerProtection.CssAddresses(null));
    }

    // ---- links (rows 19–21) ----

    [Fact]
    public void Tracking_additions_are_taken_off_a_link_and_nothing_else_changes()
    {
        var link = LinkCleaner.Clean("https://shop.example.com/p/42?b=2&utm_source=news&a=1&fbclid=IwAR0x&q=caf%C3%A9+au+lait&utm_medium=email#reviews?utm_source=kept");
        Assert.Equal("https://shop.example.com/p/42?b=2&a=1&q=caf%C3%A9+au+lait#reviews?utm_source=kept", link.Url);
        Assert.Equal(new[] { "utm_source", "fbclid", "utm_medium" }, link.Removed);
        Assert.True(link.Changed);
        Assert.Equal("Opened without 3 tracking additions.", TrackerText.LinkToast(link.Removed.Count));

        // Nothing left: the "?" goes too; the part after "#" stays.
        Assert.Equal("https://shop.example.com/p/42", LinkCleaner.Clean("https://shop.example.com/p/42?utm_campaign=x").Url);
        Assert.Equal("https://shop.example.com/#top", LinkCleaner.Clean("https://shop.example.com/?gclid=1&utm_id=7#top").Url);
        Assert.Equal("HTTP://Shop.Example.com/A%20b?x=%26", LinkCleaner.Clean("HTTP://Shop.Example.com/A%20b?x=%26&MSCLKID=9").Url);
        Assert.Equal("Opened without 1 tracking addition.", TrackerText.LinkToast(LinkCleaner.Clean("https://a.example/?yclid=1").Removed.Count));
    }

    [Fact]
    public void Every_listed_addition_is_taken_off_by_its_whole_name()
    {
        Assert.Equal(15, LinkCleaner.Names.Count);
        foreach (var name in LinkCleaner.Names)
        {
            var link = LinkCleaner.Clean($"https://a.example/p?x=1&{name}=abc&y=2");
            Assert.Equal("https://a.example/p?x=1&y=2", link.Url);
            Assert.Equal(new[] { name }, link.Removed);
            Assert.Equal(new[] { name.ToUpperInvariant() }, LinkCleaner.Clean($"https://a.example/p?{name.ToUpperInvariant()}=abc").Removed);
            Assert.True(LinkCleaner.IsTracking(name));
            // A name that only contains a listed one stays.
            foreach (var near in new[] { "my" + name, name + "2", "x_" + name, name + "_id" })
            {
                Assert.False(LinkCleaner.IsTracking(near), near);
                var kept = $"https://a.example/p?{near}=abc";
                Assert.Same(kept, LinkCleaner.Clean(kept).Url);
            }
        }
        // utm_ is the start of a name: whatever follows goes.
        foreach (var name in new[] { "utm_source", "utm_medium", "utm_campaign", "utm_term", "utm_content", "utm_id", "UTM_Source", "utm_anything_new", "utm%5Fsource" })
            Assert.True(LinkCleaner.Clean($"https://a.example/?{name}=1").Changed, name);
        foreach (var name in new[] { "utm", "autm_source", "sutm_", "utmsource", "source", "" })
            Assert.False(LinkCleaner.Clean($"https://a.example/?{name}=1").Changed, name);
    }

    [Theory]
    [InlineData("mailto:mira@example.com?subject=Hi&utm_source=news")]
    [InlineData("MAILTO:mira@example.com?utm_source=news")]
    [InlineData("tel:+911234567890")]
    [InlineData("ftp://files.example.com/a?utm_source=news")]
    [InlineData("magpie://open?utm_source=news")]
    [InlineData("https://shop.example.com/p/42")]
    [InlineData("https://shop.example.com/p/42?a=1&b=2#utm_source=news")]          // after "#": not touched
    [InlineData("https://shop.example.com/utm_source=news/p?a=1")]                 // in the path: not an addition
    [InlineData("https://shop.example.com/p?a=utm_source&b=fbclid")]               // a value, not a name
    [InlineData("https://click.mailwave.example/ls/click?upn=u001.Zm9vYmFy-2Butm_source")]   // a newsletter's redirect link
    [InlineData("https://shop.example.com/p?a=1&amp;utm_source=news")]
    [InlineData("")]
    public void A_link_with_nothing_to_take_off_comes_back_as_it_was(string url)
    {
        var link = LinkCleaner.Clean(url);
        Assert.Same(url, link.Url);
        Assert.Empty(link.Removed);
        Assert.False(link.Changed);
    }

    [Fact]
    public void A_missing_link_is_an_empty_one() => Assert.Equal("", LinkCleaner.Clean(null).Url);

    // ---- the words ----

    [Fact]
    public void The_chip_counts_one_and_many()
    {
        Assert.Equal("1 tracker blocked", TrackerText.Chip(1));
        Assert.Equal("3 trackers blocked", TrackerText.Chip(3));
        Assert.Equal("3 trackers allowed", TrackerText.Chip(3, allowed: true));
        Assert.Equal("1 tracker allowed", TrackerText.Chip(1, allowed: true));
        Assert.Equal("Magpie did not load these. Click to see them.", TrackerText.ChipTip);
        Assert.Equal("3 trackers blocked. Show details.", TrackerText.Spoken(3));
        Assert.Equal("1 tracker blocked. Show details.", TrackerText.Spoken(1));
        Assert.Equal("2 trackers blocked in this conversation.", TrackerText.Bar(2));
        Assert.Equal("1 tracker blocked in this conversation.", TrackerText.Bar(1));
        Assert.Equal("Trackers blocked: 2", TrackerText.DetailsLine(2));
        Assert.Equal("Show", TrackerText.Show);
    }

    [Fact]
    public void The_card_names_the_kind_and_only_the_host()
    {
        Assert.Equal("Known tracker · Mailwave", TrackerText.Line(new TrackerHit(TrackerKind.Known, "t.mailwave.example", "Mailwave")));
        Assert.Equal("Invisible picture · img.northwind.example", TrackerText.Line(new TrackerHit(TrackerKind.Invisible, "img.northwind.example")));
        Assert.Equal("Carries your address · img.northwind.example", TrackerText.Line(new TrackerHit(TrackerKind.CarriesAddress, "img.northwind.example")));
        Assert.Equal("Known tracker · t.mailwave.example", TrackerText.Line(new TrackerHit(TrackerKind.Known, "t.mailwave.example")));
        Assert.Equal("Invisible picture", TrackerText.Line(new TrackerHit(TrackerKind.Invisible, "")));
        Assert.Equal(new[] { "Known tracker", "Invisible picture", "Carries your address" }, Enum.GetValues<TrackerKind>().Select(TrackerText.Kind));

        // A real hit: the line never holds the address with the reader's code.
        var address = "https://img.northwind.example/o.gif?e=mira%40example.com&c=9f31";
        var line = TrackerText.Line(TrackerProtection.Classify(address, Pixel, Mine)!);
        Assert.Equal("Carries your address · img.northwind.example", line);
        Assert.DoesNotContain("9f31", line);
        Assert.DoesNotContain("mira", line);

        Assert.Equal("Blocked in this email", TrackerText.CardHeading);
        Assert.Equal("Allowed in this email", TrackerText.CardHeadingAllowed);
        Assert.Equal("Decided on this computer. Nothing was looked up on the internet.", TrackerText.CardFooter);
        Assert.Equal("Allow once", TrackerText.AllowOnce);
        Assert.Equal("Block again", TrackerText.BlockAgain);
        Assert.Equal("Until you open another conversation.", TrackerText.AllowedUntil);
        Assert.Equal("Always allow trackers from Northwind News", TrackerText.AlwaysAllow("Northwind News"));
        Assert.Equal("Trackers from Northwind News are allowed from now on.", TrackerText.AllowedToast("Northwind News"));
        Assert.Equal("Undo", TrackerText.Undo);
        Assert.Equal("Tracker protection settings", TrackerText.SettingsLink);
    }

    [Fact]
    public void The_words_of_Spam_links_Settings_and_the_senders_window()
    {
        Assert.Equal("Pictures from the internet are blocked in Spam (3).", TrackerText.SpamBar(3));
        Assert.Equal("Load images", TrackerText.LoadImages);
        Assert.Equal("Opened without 2 tracking additions.", TrackerText.LinkToast(2));
        Assert.Equal("Open original link", TrackerText.OpenOriginal);

        Assert.Equal("Block trackers", TrackerText.BlockName);
        Assert.Equal("Hidden pictures that tell a sender you opened their email stay blocked, also when pictures are shown.", TrackerText.BlockCaption);
        Assert.Equal("Show blocked trackers", TrackerText.NoticeName);
        Assert.Equal(new[] { "On the email (a small chip)", "As a bar above the email", "Do not show" }, TrackerText.NoticeChoices.Select(c => c.Label));
        Assert.Equal(Enum.GetValues<TrackerNotice>(), TrackerText.NoticeChoices.Select(c => c.Value));
        foreach (var (value, label) in TrackerText.NoticeChoices) Assert.Equal(label, TrackerText.NoticeLabel(value));
        Assert.Equal("Take tracking additions off links", TrackerText.CleanLinksName);
        Assert.Equal("Removes the extra codes shops and newsletters add to a link (utm_source, fbclid and the like) before it opens. Links that go through a newsletter service first are left as they are.", TrackerText.CleanLinksCaption);
        Assert.Equal("In Spam, load nothing from the internet", TrackerText.HoldSpamName);
        Assert.Equal("Emails in Spam show their pictures only after Load images, whatever is chosen above.", TrackerText.HoldSpamCaption);
        Assert.Equal("Senders you have allowed", TrackerText.AllowedSendersName);
        Assert.Equal("Manage…", TrackerText.Manage);
        Assert.Equal("tracker tracking pixel spy opened read privacy hidden picture beacon", TrackerText.BlockKeywords);
        Assert.Equal("tracker chip bar count blocked notice show hide", TrackerText.NoticeKeywords);
        Assert.Equal("link clean tracking utm fbclid gclid url strip privacy", TrackerText.CleanLinksKeywords);
        Assert.Equal("spam junk pictures images load block", TrackerText.HoldSpamKeywords);
        Assert.Equal("trusted senders always pictures trackers allowed list remove", TrackerText.AllowedSendersKeywords);

        Assert.Equal("Senders you have allowed", TrackerText.WindowTitle);
        Assert.Equal(("Pictures always shown", "Trackers allowed", "Nobody yet.", "Remove", "Close"),
            (TrackerText.PicturesPart, TrackerText.TrackersPart, TrackerText.Nobody, TrackerText.Remove, TrackerText.Close));
        Assert.Equal(("Tracker protection settings", "Senders you have allowed", "Show blocked trackers", "Open an email with blocked trackers first."),
            (TrackerText.PaletteSettings, TrackerText.PaletteSenders, TrackerText.PaletteShow, TrackerText.PaletteShowOff));
    }

    // ---- settings ----

    [Fact]
    public void Tracker_settings_start_with_the_recommended_picks()
    {
        var s = new AppSettings().Trackers;
        Assert.True(s.Block);                               // 1-A
        Assert.Equal(TrackerNotice.Chip, s.Notice);         // 2-A
        Assert.False(s.CleanLinks);                         // 1-C is a switch, off
        Assert.True(s.HoldSpam);                            // 4-A
        Assert.Empty(s.AllowedSenders);
        Assert.Equal(500, TrackerSettings.MaxAllowedSenders);
    }

    [Fact]
    public void An_old_settings_file_loads_with_tracker_protection_on()
    {
        // settings.json from before 35.0.0: the block is simply not there.
        using var dir = new TempDir();
        File.WriteAllText(dir.File("settings.json"), "{ \"Accounts\": [], \"RemoteImages\": \"Always\", \"TrustedImageSenders\": [ \"News@Northwind.example\" ] }");
        var store = new SettingsStore(dir.File("settings.json"));
        var loaded = store.Load();
        Assert.NotNull(loaded.Trackers);
        Assert.True(loaded.Trackers.Block);
        Assert.Equal(TrackerNotice.Chip, loaded.Trackers.Notice);
        Assert.False(loaded.Trackers.CleanLinks);
        Assert.True(loaded.Trackers.HoldSpam);
        Assert.Empty(loaded.Trackers.AllowedSenders);
        // What the user had is untouched.
        Assert.Equal(RemoteImages.Always, loaded.RemoteImages);
        Assert.Equal(new[] { "News@Northwind.example" }, loaded.TrustedImageSenders);

        // A block that is null, or holds what no version wrote.
        var odd = new AppSettings { Trackers = null! };
        SettingsStore.Normalise(odd);
        Assert.True(odd.Trackers.Block);
        File.WriteAllText(dir.File("settings.json"), "{ \"Trackers\": { \"Notice\": 9, \"AllowedSenders\": null, \"Block\": false } }");
        var strange = store.Load();
        Assert.Equal(TrackerNotice.Chip, strange.Trackers.Notice);
        Assert.Empty(strange.Trackers.AllowedSenders);
        Assert.False(strange.Trackers.Block);
        File.WriteAllText(dir.File("settings.json"), "{ \"Trackers\": null }");
        Assert.True(store.Load().Trackers.HoldSpam);

        // Saved and read again, every choice is back.
        loaded.Trackers = new TrackerSettings { Block = false, Notice = TrackerNotice.Bar, CleanLinks = true, HoldSpam = false, AllowedSenders = { " News@Northwind.example ", "news@northwind.example", "" } };
        store.Save(loaded);
        var again = new SettingsStore(dir.File("settings.json")).Load().Trackers;
        Assert.Equal((false, TrackerNotice.Bar, true, false), (again.Block, again.Notice, again.CleanLinks, again.HoldSpam));
        Assert.Equal(new[] { "news@northwind.example" }, again.AllowedSenders);
        Assert.Contains("\"Notice\": \"Bar\"", File.ReadAllText(dir.File("settings.json")));
    }

    [Fact]
    public void Allowed_senders_are_kept_in_small_letters_once_each_and_at_most_500()
    {
        var s = new TrackerSettings();
        Assert.True(s.Allow(" News@Northwind.example "));
        Assert.False(s.Allow("news@northwind.EXAMPLE"));
        Assert.False(s.Allow("  "));
        Assert.False(s.Allow(null));
        Assert.Equal(new[] { "news@northwind.example" }, s.AllowedSenders);
        Assert.True(s.Allows("NEWS@northwind.example "));
        Assert.False(s.Allows("other@northwind.example"));
        Assert.False(s.Allows(""));

        // Undo of the toast, Remove in the window.
        Assert.True(s.Remove("News@Northwind.Example"));
        Assert.False(s.Remove("news@northwind.example"));
        Assert.Empty(s.AllowedSenders);

        // The 501st pushes the oldest out; the newest stay.
        for (var i = 1; i <= 500; i++) Assert.True(s.Allow($"sender{i}@example.com"));
        Assert.Equal(500, s.AllowedSenders.Count);
        Assert.True(s.Allow("Newest@Example.com"));
        Assert.Equal(500, s.AllowedSenders.Count);
        Assert.False(s.Allows("sender1@example.com"));
        Assert.True(s.Allows("sender2@example.com"));
        Assert.Equal("newest@example.com", s.AllowedSenders[^1]);

        // A longer list from a file edited by hand is cut the same way.
        var big = new TrackerSettings { AllowedSenders = Enumerable.Range(1, 620).Select(i => $"Sender{i}@Example.com").Concat(new[] { "sender620@example.com", " " }).ToList() };
        big.Normalise();
        Assert.Equal(500, big.AllowedSenders.Count);
        Assert.Equal("sender121@example.com", big.AllowedSenders[0]);
        Assert.Equal("sender620@example.com", big.AllowedSenders[^1]);

        var copy = big.Clone();
        copy.Remove("sender620@example.com");
        copy.Block = false;
        Assert.True(big.Allows("sender620@example.com"));
        Assert.True(big.Block);
    }

    [Fact]
    public void A_sender_can_be_taken_off_both_lists()
    {
        // Row 23: the window lists "Pictures always shown" (kept as typed since 1.0.0) and "Trackers allowed".
        var settings = new AppSettings { TrustedImageSenders = { "News@Northwind.example", "zoe@example.org", "news@northwind.example", "amit@example.org" } };
        settings.Trackers.Allow("news@northwind.example");
        Assert.Equal(new[] { "amit@example.org", "News@Northwind.example", "news@northwind.example", "zoe@example.org" }, SenderList.Sorted(settings.TrustedImageSenders));
        Assert.True(SenderList.Has(settings.TrustedImageSenders, " NEWS@northwind.example"));

        Assert.True(SenderList.Remove(settings.TrustedImageSenders, "news@NORTHWIND.example"));
        Assert.Equal(new[] { "zoe@example.org", "amit@example.org" }, settings.TrustedImageSenders);
        Assert.False(SenderList.Remove(settings.TrustedImageSenders, "news@northwind.example"));
        Assert.False(SenderList.Remove(null, "news@northwind.example"));
        // The other list is its own.
        Assert.True(settings.Trackers.Allows("news@northwind.example"));
        Assert.True(settings.Trackers.Remove("news@northwind.example"));

        var list = new List<string>();
        Assert.True(SenderList.Add(list, "A@Example.com"));
        Assert.False(SenderList.Add(list, "a@example.com"));
        Assert.Equal(new[] { "a@example.com" }, list);
        Assert.Equal(new[] { "b@example.com", "c@example.com" }, SenderList.Tidy(new[] { "a@example.com", "B@example.com", "b@example.com ", "", "c@example.com" }, max: 2));
        Assert.Empty(SenderList.Tidy(null));
        // The settings file holds the list (so the settings backup does), in plain sight.
        Assert.Contains("\"Trackers\"", JsonSerializer.Serialize(settings, AppSettings.Json));
    }

    // =====================================================================================================
    // Design doubt 1 (build note 13, step 1): the five shapes, through the picture blocking of the old
    // signature — HtmlRenderer.SanitizeBody(html, inlineImages, allowRemote: false).
    // Each test says what the page must be like while pictures are blocked: nothing in it asks the sender's
    // server for the picture. Run on 1 Jan 2027 against 29.0.0 (sanitiser and text patterns together): shapes
    // 3 and 4 were safe (the sanitiser takes image-set(…) out, and writes ">" in an attribute as "&gt;", so
    // the pattern found the picture); shapes 1, 2 and 5 left the address in the page, where the page's
    // content rule lets it load. Stage 2 moved the blocking to the parsed HTML, and all of them pass.
    // =====================================================================================================

    /// <summary>A blocked picture keeps its address as text in <c>data-magpie-src</c>; nothing asks for that.</summary>
    private static readonly Regex KeptAsText = new("\\sdata-magpie-src=\"[^\"]*\"", RegexOptions.Compiled);

    private static string BlockedPage(string html) =>
        KeptAsText.Replace(HtmlRenderer.SanitizeBody(html, new Dictionary<string, string>(), allowRemote: false).html, "");

    [Fact]
    public void Doubt1_shape1_a_CSS_background_whose_address_has_an_ampersand_is_blocked()
    {
        var page = BlockedPage("<div style=\"background:url('https://t1.example.net/o.gif?a=1&amp;b=2')\">Hello</div>");
        Assert.Contains("Hello", page);
        Assert.DoesNotContain("t1.example.net", page);
    }

    [Fact]
    public void Doubt1_shape2_a_CSS_address_that_starts_with_two_slashes_is_blocked()
    {
        var page = BlockedPage("<div style=\"background-image:url(//t2.example.net/o.gif)\">Hello</div>");
        Assert.Contains("Hello", page);
        Assert.DoesNotContain("t2.example.net", page);
    }

    [Fact]
    public void Doubt1_shape3_image_set_is_blocked()
    {
        foreach (var css in new[]
        {
            "background-image:image-set('https://t3.example.net/o.gif' 1x)",
            "background-image:image-set(url('https://t3.example.net/o.gif') 1x, url(//t3.example.net/p.gif) 2x)",
            "background-image:-webkit-image-set(url(https://t3.example.net/o.gif) 1x)",
        })
        {
            var page = BlockedPage($"<div style=\"{css}\">Hello</div>");
            Assert.Contains("Hello", page);
            Assert.DoesNotContain("t3.example.net", page);
        }
    }

    [Fact]
    public void Doubt1_shape4_a_picture_with_a_greater_than_sign_in_an_earlier_attribute_is_blocked()
    {
        var (html, blocked) = HtmlRenderer.SanitizeBody(
            "<p>Hello</p><img alt=\"a>b\" src=\"https://t4.example.net/o.gif\"><img title='2 > 1' width=1 height=1 src='https://t4.example.net/p.gif?x=1&amp;y=2'>",
            new Dictionary<string, string>(), allowRemote: false);
        Assert.Equal(2, blocked);
        Assert.DoesNotContain(" src=\"http", html);
        var page = KeptAsText.Replace(html, "");
        Assert.Contains("Hello", page);
        Assert.DoesNotContain("t4.example.net", page);
    }

    [Fact]
    public void Doubt1_shape5_a_background_attribute_that_starts_with_two_slashes_is_blocked()
    {
        var page = BlockedPage("<table background=\"//t5.example.net/o.gif\"><tr><td background='//t5.example.net/p.gif'>Hello</td></tr></table>");
        Assert.Contains("Hello", page);
        Assert.DoesNotContain("t5.example.net", page);
    }

    // Found on the way, not among the five: the same two shapes inside a <style> element.
    [Fact]
    public void Doubt1_the_same_shapes_in_a_style_element_are_blocked()
    {
        var page = BlockedPage("<style>.a{background:url('https://t6.example.net/o.gif?a=1&b=2')} .b{background:url(//t6.example.net/p.gif)}</style><div class=\"a b\">Hello</div>");
        Assert.Contains("Hello", page);
        Assert.DoesNotContain("t6.example.net", page);
    }

    // The shapes the old patterns knew stay blocked. The picture whose address starts with two slashes was
    // taken out without being counted before stage 2; it is counted now (4, not 3) and can be loaded later.
    [Fact]
    public void Doubt1_the_ordinary_shapes_stay_blocked_and_are_counted()
    {
        var (html, blocked) = HtmlRenderer.SanitizeBody(
            "<img src=\"https://t7.example.net/a.gif\"><img src=\"//t7.example.net/b.gif\"><div style=\"background:url('https://t7.example.net/c.gif')\">Hello</div>"
            + "<table background=\"https://t7.example.net/d.gif\"><tr><td>x</td></tr></table><img src=\"cid:x\" srcset=\"https://t7.example.net/e.gif 1x\">",
            new Dictionary<string, string>(), allowRemote: false);
        Assert.Equal(4, blocked);
        Assert.Contains("Hello", html);
        Assert.Contains(" data-magpie-src=\"//t7.example.net/b.gif\"", html);
        Assert.DoesNotContain("t7.example.net", KeptAsText.Replace(html, ""));
    }

    // =====================================================================================================
    // Stage 2: the blocking on the parsed HTML (rows 5–9)
    // =====================================================================================================

    private static readonly IReadOnlyDictionary<string, string> NoInline = new Dictionary<string, string>();

    private const string Known = "https://acme.us12.list-manage.com/track/open.php?u=1f&id=2a&e=3c9917";
    private const string Hidden = "https://img.northwind.example/px/9f31a7.gif?c=77";
    private const string Carrier = "https://img.northwind.example/o.gif?e=mira%40example.com";

    /// <summary>An email with one ordinary picture and one tracker of each kind.</summary>
    private static readonly string Newsletter =
        "<p>Dear Mira</p>"
        + $"<img src=\"{Ordinary}\" width=\"600\" height=\"120\" alt=\"Lisbon\">"
        + $"<img src=\"{Known.Replace("&", "&amp;")}\" width=\"600\" height=\"90\">"
        + $"<img src=\"{Hidden}\" width=\"1\" height=\"1\">"
        + $"<img src=\"{Carrier}\" width=\"40\" height=\"20\">"
        + "<p>Safe travels</p>";

    /// <summary>What no page, quote or saved file may hold of the three trackers: their addresses in any part.</summary>
    private static readonly string[] TrackerParts =
    {
        "list-manage.com", "/track/open.php", "u=1f", "3c9917", "/px/9f31a7", "c=77", "o.gif", "mira%40example.com",
    };

    private static void NothingOfTheTrackers(string page)
    {
        foreach (var part in TrackerParts) Assert.DoesNotContain(part, page);
    }

    private static PicturePolicy Policy(bool pictures, TrackerSettings? settings = null, bool once = false, string sender = "news@northwind.example") =>
        PicturePolicy.For(settings ?? new TrackerSettings(), pictures, Mine, sender, once);

    [Fact]
    public void Trackers_stay_out_while_ordinary_pictures_load()
    {
        var body = HtmlRenderer.SanitizeBody(Newsletter, NoInline, Policy(pictures: true));
        Assert.Equal(0, body.BlockedImages);
        Assert.Contains($" src=\"{Ordinary}\"", body.Html);
        Assert.Contains("Dear Mira", body.Html);
        Assert.Contains("Safe travels", body.Html);
        NothingOfTheTrackers(body.Html);
        Assert.DoesNotContain("data-magpie-src", body.Html);
        Assert.Equal(new[] { TrackerKind.Known, TrackerKind.Invisible, TrackerKind.CarriesAddress }, body.Trackers.Select(t => t.Kind));
        Assert.Equal("Mailchimp", body.Trackers[0].Service);
        Assert.All(body.Trackers.Skip(1), t => Assert.Equal("img.northwind.example", t.Host));
    }

    [Fact]
    public void A_blocked_ordinary_picture_keeps_its_address_and_a_tracker_never_does()
    {
        var body = HtmlRenderer.SanitizeBody(Newsletter, NoInline, Policy(pictures: false));
        // Row 8: the count is of ordinary pictures only.
        Assert.Equal(1, body.BlockedImages);
        Assert.Equal(3, body.Trackers.Count);
        Assert.Contains($" data-magpie-src=\"{Ordinary}\"", body.Html);
        Assert.Single(Regex.Matches(body.Html, "data-magpie-src"));
        Assert.DoesNotContain(" src=\"http", body.Html);
        // Row 6: nothing of a tracker's address stays, so "Load images" has nothing to put back.
        NothingOfTheTrackers(body.Html);
    }

    [Fact]
    public void An_email_whose_only_internet_picture_is_a_tracker_has_no_blocked_pictures()
    {
        foreach (var pictures in new[] { false, true })
        {
            var body = HtmlRenderer.SanitizeBody($"<p>Hello</p><img src=\"{Hidden}\" width=\"1\" height=\"1\">", NoInline, Policy(pictures));
            Assert.Equal(0, body.BlockedImages);
            Assert.Single(body.Trackers);
            NothingOfTheTrackers(body.Html);
            Assert.DoesNotContain("data-magpie-src", body.Html);
        }
    }

    [Fact]
    public void A_tracker_is_counted_once_for_each_different_address()
    {
        var twice = $"<img src=\"{Known.Replace("&", "&amp;")}\" width=\"1\" height=\"1\">";
        var body = HtmlRenderer.SanitizeBody(twice + twice + $"<div style=\"background:url('{Known.Replace("&", "&amp;")}')\">x</div>" + twice
            + "<img src=\"https://img.northwind.example/px/other.gif\" width=\"1\" height=\"1\">", NoInline, Policy(pictures: true));
        Assert.Equal(2, body.Trackers.Count);
        NothingOfTheTrackers(body.Html);
    }

    [Fact]
    public void A_tracker_in_CSS_or_a_background_stays_out_while_other_backgrounds_load()
    {
        var html = "<style>.a{background:url('https://acme.us12.list-manage.com/track/open.php?u=1f') no-repeat} .b{background:url(https://img.northwind.example/paper.png)}</style>"
            + "<div class=\"a b\" style=\"background-image:url(//acme.us12.list-manage.com/track/open.php?u=2a)\">Hello</div>"
            + "<table background=\"https://acme.us12.list-manage.com/track/open.php?u=3c9917\"><tr><td background=\"https://img.northwind.example/tile.png\">x</td></tr></table>";
        var shown = HtmlRenderer.SanitizeBody(html, NoInline, Policy(pictures: true));
        Assert.Equal(0, shown.BlockedImages);
        Assert.Equal(3, shown.Trackers.Count);
        Assert.All(shown.Trackers, t => Assert.Equal(TrackerKind.Known, t.Kind));
        Assert.Contains("https://img.northwind.example/paper.png", shown.Html);
        Assert.Contains("background=\"https://img.northwind.example/tile.png\"", shown.Html);
        Assert.Contains("Hello", shown.Html);
        NothingOfTheTrackers(shown.Html);

        var blocked = HtmlRenderer.SanitizeBody(html, NoInline, Policy(pictures: false));
        Assert.Equal(2, blocked.BlockedImages);
        Assert.Equal(3, blocked.Trackers.Count);
        Assert.DoesNotContain("northwind.example", blocked.Html);
        NothingOfTheTrackers(blocked.Html);
    }

    [Fact]
    public void A_picture_inside_the_email_and_a_planted_address_are_safe_under_every_policy()
    {
        var inline = new Dictionary<string, string> { ["logo1"] = "data:image/png;base64,AAAA" };
        var html = "<img src=\"cid:logo1\" width=\"1\" height=\"1\"><img src=\"cid:gone\">"
            + $"<img src=\"data:image/gif;base64,R0lGODlhAQABAAAAACw=\" data-magpie-src=\"{Known.Replace("&", "&amp;")}\" srcset=\"{Hidden} 2x\">";
        foreach (var policy in new[] { Policy(false), Policy(true), Policy(false, once: true), PicturePolicy.AsBefore(true), PicturePolicy.AsBefore(false) })
        {
            var body = HtmlRenderer.SanitizeBody(html, inline, policy);
            Assert.Equal(0, body.BlockedImages);
            Assert.Empty(body.Trackers);
            Assert.Contains("data:image/png;base64,AAAA", body.Html);
            Assert.DoesNotContain("cid:", body.Html);
            // An address the email itself wrote into Magpie's own attribute is never kept for "Load images".
            NothingOfTheTrackers(body.Html);
            Assert.DoesNotContain("data-magpie-src", body.Html);
        }
    }

    [Fact]
    public void An_allowed_sender_and_Allow_once_load_the_trackers_and_still_name_them()
    {
        var listed = new TrackerSettings();
        listed.Allow("News@Northwind.example");
        foreach (var policy in new[] { Policy(true, listed), Policy(false, once: true), PicturePolicy.ShowEverything with { MyAddresses = Mine } })
        {
            Assert.True(policy.TrackersLoad);
            var body = HtmlRenderer.SanitizeBody(Newsletter, NoInline, policy);
            Assert.Equal(0, body.BlockedImages);
            Assert.Equal(3, body.Trackers.Count);
            Assert.Contains($" src=\"{Known.Replace("&", "&amp;")}\"", body.Html);
            Assert.Contains($" src=\"{Hidden}\"", body.Html);
            Assert.Contains($" src=\"{Carrier}\"", body.Html);
        }
        // The list counts only while pictures show: until then everything waits, the trackers uncounted.
        var waiting = HtmlRenderer.SanitizeBody(Newsletter, NoInline, Policy(false, listed));
        Assert.Equal(1, waiting.BlockedImages);
        Assert.Equal(3, waiting.Trackers.Count);
        NothingOfTheTrackers(waiting.Html);
    }

    [Fact]
    public void The_old_signature_is_the_policy_of_before_TP1()
    {
        foreach (var allow in new[] { false, true })
        {
            var (html, blocked) = HtmlRenderer.SanitizeBody(Newsletter, NoInline, allowRemote: allow);
            var body = HtmlRenderer.SanitizeBody(Newsletter, NoInline, PicturePolicy.AsBefore(allow));
            Assert.Equal(body.Html, html);
            Assert.Equal(body.BlockedImages, blocked);
            // Row 22: nothing is looked for, so a tracker is a picture like any other.
            Assert.Empty(body.Trackers);
            Assert.Equal(allow ? 0 : 4, blocked);
            Assert.Equal(allow ? 0 : 4, Regex.Matches(html, "data-magpie-src").Count);
            Assert.Equal(allow, html.Contains($" src=\"{Hidden}\""));
        }
        // "Block trackers" off in Settings gives that same policy's page.
        var off = new TrackerSettings { Block = false };
        off.Allow("news@northwind.example");
        Assert.Equal(HtmlRenderer.SanitizeBody(Newsletter, NoInline, allowRemote: true).html, HtmlRenderer.SanitizeBody(Newsletter, NoInline, Policy(true, off)).Html);
        Assert.Equal(HtmlRenderer.SanitizeBody(Newsletter, NoInline, allowRemote: false).html, HtmlRenderer.SanitizeBody(Newsletter, NoInline, Policy(false, off)).Html);
    }

    [Fact]
    public void A_page_that_cannot_be_read_falls_back_to_text_with_nothing_counted()
    {
        var body = HtmlRenderer.SanitizeBody("", NoInline, Policy(true));
        Assert.Equal(0, body.BlockedImages);
        Assert.Empty(body.Trackers);
        Assert.Empty(SanitizedBody.Empty.Trackers);
    }

    // =====================================================================================================
    // Stage 2: the chip, the card and the page script (rows 9–14, 22, 28–31)
    // =====================================================================================================

    private static readonly DateTimeOffset Sent = new(2026, 12, 26, 9, 30, 0, TimeSpan.Zero);

    private static MessageRow Mail(long id, string name = "Northwind Travel", string address = "news@northwind.example") => new()
    {
        Id = id, AccountId = "A", FromName = name, FromAddress = address, To = "Mira Rao <mira@example.com>", Subject = "Your trip to Lisbon",
        Date = Sent, SortDate = Sent, Flags = MessageFlags.Seen, MessageId = $"m{id}@northwind.example", Preview = "Your trip",
    };

    private static RenderMessage Shown(long id, PicturePolicy? policy, string? html = null, MessageRow? row = null, bool mine = false) => new()
    {
        Row = row ?? Mail(id), Body = new MessageBody { Html = html ?? Newsletter }, Expanded = true, Policy = policy, IsMine = mine,
    };

    private static RenderResult Page(IReadOnlyList<RenderMessage> messages, TrackerNotice notice = TrackerNotice.Chip, bool settingsLink = false,
        bool allowRemote = false, bool dark = false) =>
        HtmlRenderer.BuildConversation("Your trip to Lisbon", messages, allowRemote, Sent.AddDays(1), dark, trackerNotice: notice, trackerSettings: settingsLink);

    private static RenderResult Page(RenderMessage message, TrackerNotice notice = TrackerNotice.Chip, bool settingsLink = false) =>
        Page(new[] { message }, notice, settingsLink);

    /// <summary>The page without its fixed style and script: what one conversation adds.</summary>
    private static string BodyOf(string page) => page[page.IndexOf("<body", StringComparison.Ordinal)..];

    /// <summary>Words as the page writes them (the dot between a kind and its host is written as a number).</summary>
    private static string Text(string words) => System.Net.WebUtility.HtmlEncode(words);

    private static string CardOf(string page, long id)
    {
        var start = page.IndexOf($"<div class=\"rd tp", StringComparison.Ordinal);
        Assert.True(start >= 0, "the page has no tracker card");
        Assert.Contains($" id=\"tp{id}\" hidden ", page[start..]);
        var end = page.IndexOf("<div class=\"body\">", start, StringComparison.Ordinal);
        return page[start..(end < 0 ? page.Length : end)];
    }

    [Fact]
    public void The_chip_says_how_many_trackers_were_blocked()
    {
        var many = Page(Shown(7, Policy(pictures: true)));
        var body = BodyOf(many.Html);
        Assert.Contains("<button type=\"button\" class=\"tp-c\" aria-expanded=\"false\" aria-controls=\"tp7\"", body);
        Assert.Contains($" title=\"{TrackerText.ChipTip}\" aria-label=\"3 trackers blocked. Show details.\" onclick=\"tpToggle(event,7)\">", body);
        Assert.Contains("<span>3 trackers blocked</span></button>", body);
        Assert.Single(Regex.Matches(body, "class=\"tp-c"));
        // Beside the date, on the email's own line.
        Assert.Matches("<div class=\"date\"><button type=\"button\" class=\"tp-c\".*?</button>[^<]*09:30", body);
        Assert.Equal(0, many.BlockedImages);
        Assert.Equal(3, many.TrackersBlocked);
        Assert.Equal(0, many.TrackersAllowed);
        var email = Assert.Single(many.Trackers);
        Assert.Equal(7, email.RowId);
        Assert.False(email.Allowed);
        Assert.Equal(3, email.Count);

        var one = Page(Shown(7, Policy(pictures: false), $"<p>Hi</p><img src=\"{Hidden}\" width=\"1\" height=\"1\">"));
        Assert.Contains("<span>1 tracker blocked</span></button>", one.Html);
        Assert.Contains(" aria-label=\"1 tracker blocked. Show details.\"", one.Html);
        Assert.Equal(0, one.BlockedImages);
        Assert.Equal(1, one.TrackersBlocked);
    }

    [Fact]
    public void Each_email_of_a_conversation_has_its_own_chip_and_card()
    {
        var page = Page(new[]
        {
            Shown(5, Policy(pictures: true), "<p>Please send the passes.</p>", Mail(5, "Mira Rao", "mira@example.com"), mine: true),
            Shown(6, Policy(pictures: true), $"<p>Hi</p><img src=\"{Hidden}\" width=\"1\" height=\"1\">"),
            Shown(7, Policy(pictures: false, once: true)),
        });
        var body = BodyOf(page.Html);
        Assert.Equal(2, Regex.Matches(body, "class=\"tp-c").Count);
        Assert.Equal(2, Regex.Matches(body, "<div class=\"rd tp").Count);
        Assert.DoesNotContain("tp5", body);
        Assert.Contains("aria-controls=\"tp6\"", body);
        Assert.Contains("aria-controls=\"tp7\"", body);
        Assert.Equal(new long[] { 6, 7 }, page.Trackers.Select(t => t.RowId));
        Assert.Equal(1, page.TrackersBlocked);
        Assert.Equal(3, page.TrackersAllowed);
    }

    [Fact]
    public void The_card_names_hosts_and_the_page_never_holds_a_tracker_address()
    {
        foreach (var pictures in new[] { false, true })
            foreach (var notice in new[] { TrackerNotice.Chip, TrackerNotice.Bar, TrackerNotice.None })
            {
                var page = Page(Shown(7, Policy(pictures)), notice, settingsLink: true).Html;
                var card = CardOf(page, 7);
                Assert.Contains($"<div class=\"tp-h\">{TrackerText.CardHeading}</div>", card);
                Assert.Contains($"<span>{Text("Known tracker · Mailchimp")}</span>", card);
                Assert.Contains($"<span>{Text("Invisible picture · img.northwind.example")}</span>", card);
                Assert.Contains($"<span>{Text("Carries your address · img.northwind.example")}</span>", card);
                Assert.Equal(3, Regex.Matches(card, "class=\"tp-r\"").Count);
                Assert.Contains($"<div class=\"tp-f\">{TrackerText.CardFooter}</div>", card);
                // Row 11: the whole address holds the reader's personal code; it is nowhere in the page.
                NothingOfTheTrackers(page);
            }
    }

    [Fact]
    public void A_blocked_card_offers_Allow_once_and_Always_allow_with_the_senders_address()
    {
        // "Always allow" needs the app's tracker settings (Windows): only there can a sender be taken off again.
        var card = CardOf(Page(Shown(7, Policy(pictures: true)), settingsLink: true).Html, 7);
        Assert.Contains("<button type=\"button\" class=\"tp-p tp-once\" onclick=\"tpDo(event,'tponce',7,this)\">Allow once</button>", card);
        Assert.Contains("<button type=\"button\" class=\"tp-always\" data-a=\"news@northwind.example\" data-n=\"Northwind Travel\" onclick=\"tpDo(event,'tpallow',7,this)\">"
            + "Always allow trackers from Northwind Travel</button>", card);
        Assert.DoesNotContain(TrackerText.BlockAgain, card);
        Assert.DoesNotContain("tpblock", card);
        // The card is a Details card of its own kind: the page's one script opens and closes both.
        Assert.StartsWith("<div class=\"rd tp\" id=\"tp7\" hidden role=\"group\" aria-label=\"Blocked in this email\" onclick=\"event.stopPropagation()\">", card);

        // One's own email, and an email with no sender address, have nobody to allow for good.
        var own = CardOf(Page(Shown(7, Policy(true, sender: "mira@example.com"), row: Mail(7, "Mira Rao", "mira@example.com"), mine: true), settingsLink: true).Html, 7);
        Assert.Contains("tponce", own);
        Assert.DoesNotContain("tpallow", own);
        Assert.DoesNotContain("tpallow", CardOf(Page(Shown(7, Policy(true, sender: ""), row: Mail(7, "Northwind", "")), settingsLink: true).Html, 7));

        // The Mac (no tracker settings, no window that lists the allowed senders): "Allow once" only.
        var mac = CardOf(Page(Shown(7, Policy(pictures: true))).Html, 7);
        Assert.Contains("tponce", mac);
        Assert.DoesNotContain("tpallow", mac);
        Assert.DoesNotContain("tpsettings", mac);

        // A sender's name is text, whatever is in it.
        var odd = CardOf(Page(Shown(7, Policy(true), row: Mail(7, "Tom \"<b>&</b>\" O'Neil", "tom@northwind.example")), settingsLink: true).Html, 7);
        Assert.DoesNotContain("<b>", odd);
        Assert.Contains("data-n=\"Tom &quot;&lt;b&gt;&amp;&lt;/b&gt;&quot; O&#39;Neil\"", odd);
        Assert.Contains("Always allow trackers from Tom &quot;&lt;b&gt;&amp;&lt;/b&gt;&quot; O&#39;Neil</button>", odd);
    }

    [Fact]
    public void Allowed_trackers_have_the_amber_chip_and_Block_again_only_after_Allow_once()
    {
        var once = Page(Shown(7, Policy(pictures: false, once: true)));
        var body = BodyOf(once.Html);
        Assert.Contains("<button type=\"button\" class=\"tp-c al\" aria-expanded=\"false\" aria-controls=\"tp7\"", body);
        Assert.Contains($" title=\"{TrackerText.ChipTipAllowed}\" aria-label=\"3 trackers allowed. Show details.\"", body);
        Assert.Contains("<span>3 trackers allowed</span></button>", body);
        Assert.True(Assert.Single(once.Trackers).Allowed);
        Assert.Equal(3, once.TrackersAllowed);
        Assert.Equal(0, once.TrackersBlocked);
        var card = CardOf(once.Html, 7);
        Assert.StartsWith("<div class=\"rd tp al\" id=\"tp7\" hidden role=\"group\" aria-label=\"Allowed in this email\"", card);
        Assert.Contains("<button type=\"button\" class=\"tp-p tp-again\" onclick=\"tpDo(event,'tpblock',7,this)\">Block again</button>", card);
        Assert.Contains($"<div class=\"tp-f\">{TrackerText.AllowedUntil}</div>", card);
        Assert.DoesNotContain("tponce", card);
        Assert.DoesNotContain("tpallow", card);

        // A sender on the list: allowed for good, so there is nothing to block again here — Settings has the list.
        var listed = new TrackerSettings();
        listed.Allow("news@northwind.example");
        var always = Page(Shown(7, Policy(pictures: true, listed)), settingsLink: true);
        Assert.Contains("class=\"tp-c al\"", BodyOf(always.Html));
        card = CardOf(always.Html, 7);
        Assert.Contains("<div class=\"tp-f\">Trackers from Northwind Travel are always allowed.</div>", card);
        Assert.DoesNotContain("tpblock", card);
        Assert.DoesNotContain("tponce", card);
        Assert.DoesNotContain("tpallow", card);
        Assert.Contains("tpsettings", card);

        // The same sender while pictures still wait: the trackers wait with them, and the chip says blocked.
        var waiting = Page(Shown(7, Policy(pictures: false, listed)));
        Assert.Contains("<span>3 trackers blocked</span>", waiting.Html);
        Assert.Equal(1, waiting.BlockedImages);
        card = CardOf(waiting.Html, 7);
        Assert.Contains("tponce", card);
        Assert.DoesNotContain("tpallow", card);
    }

    [Fact]
    public void As_a_bar_the_page_has_no_chip_and_the_card_opens_through_tpShow()
    {
        var page = Page(Shown(7, Policy(pictures: true)), TrackerNotice.Bar);
        var body = BodyOf(page.Html);
        Assert.DoesNotContain("class=\"tp-c", body);
        Assert.DoesNotContain("tpShow(", body);
        Assert.DoesNotContain(TrackerText.DetailsLine(3), body);
        Assert.Contains("id=\"tp7\"", CardOf(page.Html, 7));
        Assert.Equal(3, page.TrackersBlocked);
        // The function the app calls for "Show" on its bar is part of every page, also of the shell's.
        Assert.Contains("function tpShow(id){", page.Html);
        Assert.Contains("function tpShow(id){", ReaderShell.Build(false));
    }

    [Fact]
    public void Do_not_show_leaves_one_line_in_the_Details_card()
    {
        var page = Page(Shown(7, Policy(pictures: true)), TrackerNotice.None);
        var body = BodyOf(page.Html);
        Assert.DoesNotContain("class=\"tp-c", body);
        Assert.Contains("<div class=\"rd-v\">Trackers blocked: 3 <button type=\"button\" class=\"rd-g rd-tp\" onclick=\"event.stopPropagation();tpShow(7)\">Show</button></div>", body);
        Assert.Contains("id=\"tp7\"", CardOf(page.Html, 7));
        Assert.Contains("Trackers allowed: 3 <button", BodyOf(Page(Shown(7, Policy(false, once: true)), TrackerNotice.None).Html));
        // The other two ways have no such line, and an email without trackers never has one.
        Assert.DoesNotContain("rd-tp", BodyOf(Page(Shown(7, Policy(true)), TrackerNotice.Chip).Html));
        Assert.DoesNotContain("rd-tp", BodyOf(Page(Shown(7, Policy(true)), TrackerNotice.Bar).Html));
        Assert.DoesNotContain("rd-tp", BodyOf(Page(Shown(7, Policy(true), "<p>Plain</p>"), TrackerNotice.None).Html));
    }

    [Fact]
    public void The_settings_link_is_the_cards_last_line_and_only_where_the_app_asks_for_it()
    {
        var with = CardOf(Page(Shown(7, Policy(true)), settingsLink: true).Html, 7);
        Assert.EndsWith("<button type=\"button\" class=\"tp-s\" onclick=\"tpDo(event,'tpsettings',7,this)\">Tracker protection settings</button></div>", with);
        // Row 31: the Mac opens no Settings page from here, so its card has no such line.
        var without = CardOf(Page(Shown(7, Policy(true))).Html, 7);
        Assert.DoesNotContain(TrackerText.SettingsLink, without);
        Assert.DoesNotContain("tpsettings", without);
        Assert.EndsWith($"<div class=\"tp-f\">{TrackerText.CardFooter}</div></div>", without);
    }

    [Fact]
    public void With_Block_trackers_off_the_page_is_the_one_of_before_TP1()
    {
        var off = new TrackerSettings { Block = false, Notice = TrackerNotice.Chip };
        off.Allow("news@northwind.example");
        foreach (var pictures in new[] { false, true })
            foreach (var notice in new[] { TrackerNotice.Chip, TrackerNotice.Bar, TrackerNotice.None })
            {
                var before = HtmlRenderer.BuildConversation("Your trip to Lisbon", new[] { Shown(7, null) }, pictures, Sent.AddDays(1));
                var page = HtmlRenderer.BuildConversation("Your trip to Lisbon", new[] { Shown(7, Policy(pictures, off)) }, allowRemote: !pictures, Sent.AddDays(1),
                    trackerNotice: notice, trackerSettings: true);
                Assert.Equal(before.Html, page.Html);
                Assert.Equal(before.BlockedImages, page.BlockedImages);
                Assert.Equal(pictures ? 0 : 4, page.BlockedImages);
                Assert.Empty(page.Trackers);
                var body = BodyOf(page.Html);
                Assert.DoesNotContain("tp-c", body);
                Assert.DoesNotContain("class=\"rd tp", body);
                Assert.DoesNotContain("rd-tp", body);
            }
    }

    [Fact]
    public void An_email_without_trackers_shows_nothing_of_tracker_protection()
    {
        var plain = $"<p>Hello</p><img src=\"{Ordinary}\" width=\"600\" height=\"120\">";
        foreach (var notice in new[] { TrackerNotice.Chip, TrackerNotice.Bar, TrackerNotice.None })
        {
            var page = Page(Shown(7, Policy(pictures: false), plain), notice, settingsLink: true);
            Assert.Equal(1, page.BlockedImages);
            Assert.Empty(page.Trackers);
            // The same page as before TP1: the email's own policy only decides its pictures.
            Assert.Equal(HtmlRenderer.BuildConversation("Your trip to Lisbon", new[] { Shown(7, null, plain) }, false, Sent.AddDays(1)).Html, page.Html);
        }
        // An email that is still loading, or could not be downloaded, has none either.
        var loading = Page(new RenderMessage { Row = Mail(7), Body = null, Expanded = true, Policy = Policy(true) });
        Assert.Empty(loading.Trackers);
        Assert.DoesNotContain("tp-c", BodyOf(loading.Html));
    }

    [Fact]
    public void The_page_script_opens_the_tracker_card_with_the_Details_cards_own_functions()
    {
        var page = Page(Shown(7, Policy(true))).Html;
        // One machine for both cards (rows 10, 28): the card is found by its kind, the button by aria-controls.
        Assert.Contains("function rdToggle(ev,id,kind){", page);
        Assert.Contains("var c=document.getElementById((kind||'rd')+id), m=document.getElementById('m'+id); if(!c||!m) return;", page);
        Assert.Contains("function rdOpener(c){ var m=c.closest('.msg'); return m?m.querySelector('[aria-controls=\"'+c.id+'\"]'):null; }", page);
        Assert.Contains("function tpToggle(ev,id){", page);
        Assert.Contains("rdToggle(ev,id,'tp');", page);
        Assert.Contains("post({t:'tpopen',id:id,open:!c.hidden});", page);
        Assert.Contains("if(t.closest('.tp-c')) return;", page);
        // What the card's buttons tell the app: the message, the email, and for "Always allow" the sender.
        Assert.Contains("function tpDo(ev,t,id,b){", page);
        Assert.Contains("var o={t:t,id:id}; if(b&&b.dataset.a){ o.a=b.dataset.a; o.n=b.dataset.n||''; }", page);
        Assert.Single(Regex.Matches(page, "function rdCloseAll\\("));
        Assert.Single(Regex.Matches(page, "function rdToggle\\("));
        // The Details card keeps working as it did (RC1, CO1).
        Assert.Contains("onclick=\"rdToggle(event,7)\">Details</button>", page);
        Assert.Contains("post({t:'rdopen',open:open});", page);
        // The shell shows one page at a time, so its copy of the script finds cards in the visible page.
        var shell = ReaderShell.Build(true);
        Assert.Contains("function tpToggle(ev,id){", shell);
        Assert.Contains("var c=readerFind((kind||'rd')+id), m=readerFind('m'+id); if(!c||!m) return;", shell);
        Assert.Contains("if(id) c=readerFind('tp'+id);", shell);
    }

    [Fact]
    public void The_chip_and_card_follow_the_colour_rule_in_both_themes()
    {
        foreach (var dark in new[] { false, true })
        {
            var page = Page(new[] { Shown(7, Policy(true)) }, dark: dark).Html;
            // Words take --link, never the fill --accent (UX1): the blocked chip, the card's link and its icons.
            Assert.Contains(".tp-c{display:inline-flex;", page);
            Assert.Matches(@"\.tp-c\{[^}]*background:var\(--avbg\);color:var\(--link\);", page);
            Assert.Matches(@"\.tp-s\{[^}]*color:var\(--link\);font-size:12px\}", page);
            Assert.Contains(".tp-r svg{margin-top:4px;color:var(--link)}", page);
            // Amber for "allowed" is the pair the delete-date chips already use, so both themes have it.
            Assert.Contains(".tp-c.al{background:var(--ddweeksbg);color:var(--ddweeks)}", page);
            Assert.Matches(@"--ddweeks:[^;]+;", page);
            Assert.Matches(@"--ddweeksbg:[^;]+;", page);
            // The one filled button carries white words.
            Assert.Contains(".tp-x button.tp-p,.tp-x button.tp-p:hover{background:var(--accent);border-color:var(--accent);color:#fff}", page);
            Assert.DoesNotMatch(@"[{;]color:var\(--accent\)", page);
        }
    }

    // =====================================================================================================
    // Stage 2: the page's fingerprint (row 25)
    // =====================================================================================================

    private static string Fingerprint(PicturePolicy? policy, TrackerNotice notice = TrackerNotice.Chip, bool settingsLink = false, bool allow = false) =>
        ReaderPage.ContentFingerprint("Your trip to Lisbon", new[] { Shown(7, policy) }, allow, dark: false, hoverDelayMs: 600, Sent.AddDays(1),
            trackerNotice: notice, trackerSettings: settingsLink);

    [Fact]
    public void A_changed_tracker_choice_builds_the_page_again()
    {
        var listed = new TrackerSettings();
        listed.Allow("news@northwind.example");
        var prints = new[]
        {
            Fingerprint(null),
            Fingerprint(Policy(false)),
            Fingerprint(Policy(true)),
            Fingerprint(Policy(false, once: true)),                       // Allow once
            Fingerprint(Policy(true, listed)),                            // Always allow trackers from…
            Fingerprint(Policy(true, new TrackerSettings { Block = false })),   // Block trackers off
            Fingerprint(Policy(true), TrackerNotice.Bar),                 // Show blocked trackers
            Fingerprint(Policy(true), TrackerNotice.None),
            Fingerprint(Policy(true), settingsLink: true),
            Fingerprint(PicturePolicy.For(new TrackerSettings(), true, new[] { "mira@example.com" }, "news@northwind.example")),   // an address of one's own added or changed
            Fingerprint(PicturePolicy.For(new TrackerSettings(), true, new[] { "rao@example.com" }, "news@northwind.example")),
        };
        Assert.Equal(prints.Length, prints.Distinct().Count());
        // The same choices give the same page, whatever the order or the letter case of one's own addresses.
        Assert.Equal(Fingerprint(Policy(true)), Fingerprint(Policy(true)));
        Assert.Equal(Fingerprint(Policy(true)), Fingerprint(PicturePolicy.For(new TrackerSettings(), true, Mine.Reverse().Select(a => a.ToUpperInvariant()).ToArray(), "x@y.example")));
        // Block again after Allow once is the page of before.
        Assert.Equal(Fingerprint(Policy(false)), Fingerprint(Policy(false, once: false)));
        // The addresses themselves are not in the key.
        Assert.DoesNotContain("example", Policy(true).Key, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_page_remembers_the_trackers_of_its_emails()
    {
        var result = Page(new[] { Shown(6, Policy(true), $"<img src=\"{Hidden}\" width=\"1\" height=\"1\">"), Shown(7, Policy(false, once: true)) });
        var page = new ReaderPage("k", "f", result.Html, result.BlockedImages) { Trackers = result.Trackers };
        Assert.Equal(1, page.TrackersBlocked);
        Assert.Equal(3, page.TrackersAllowed);
        Assert.Equal(new long[] { 6, 7 }, page.Trackers.Select(t => t.RowId));
        var bare = new ReaderPage("k", "f", "<body></body>", 0);
        Assert.Empty(bare.Trackers);
        Assert.Equal(0, bare.TrackersBlocked + bare.TrackersAllowed);
    }

    // =====================================================================================================
    // Stage 2: the quote of a reply and a forward (row 15)
    // =====================================================================================================

    private static readonly Account Me = new() { Id = "A", Email = "mira@example.com", DisplayName = "Mira Rao" };

    [Theory]
    [InlineData(ComposeMode.Reply)]
    [InlineData(ComposeMode.ReplyAll)]
    [InlineData(ComposeMode.Forward)]
    public void A_reply_and_a_forward_leave_tracker_pictures_out_of_the_quote(ComposeMode mode)
    {
        var original = Mail(7);
        var body = new MessageBody { Html = Newsletter };
        var settings = new TrackerSettings();
        var draft = Composer.Prepare(mode, Me, original, body, Mine, null, PicturePolicy.ForQuote(settings, Mine, original.FromAddress));
        Assert.Contains("Dear Mira", draft.Html);
        Assert.Contains("Safe travels", draft.Html);
        // The ordinary picture is quoted with its own address, as before; each tracker picture is gone whole.
        Assert.Contains($"<img src=\"{Ordinary}\"", draft.Html);
        Assert.Single(Regex.Matches(draft.Html, "<img"));
        NothingOfTheTrackers(draft.Html);
        Assert.DoesNotContain("data-magpie-src", draft.Html);

        // A sender whose trackers the user allowed keeps them in the quote.
        var listed = new TrackerSettings();
        listed.Allow(original.FromAddress);
        var allowed = Composer.Prepare(mode, Me, original, body, Mine, null, PicturePolicy.ForQuote(listed, Mine, original.FromAddress));
        Assert.Equal(4, Regex.Matches(allowed.Html, "<img").Count);
        Assert.Contains("list-manage.com/track/open.php", allowed.Html);

        // "Block trackers" off, and a caller that hands no policy: the quote of before TP1.
        var before = Composer.Prepare(mode, Me, original, body, Mine, null);
        Assert.Equal(4, Regex.Matches(before.Html, "<img").Count);
        var off = Composer.Prepare(mode, Me, original, body, Mine, null, PicturePolicy.ForQuote(new TrackerSettings { Block = false }, Mine, original.FromAddress));
        Assert.Equal(Quote(before.Html), Quote(off.Html));
        Assert.Equal(Quote(before.Html), Quote(allowed.Html));
    }

    /// <summary>A draft's text from the quoted email on (what is above it holds nothing of the original).</summary>
    private static string Quote(string html) => html[html.IndexOf("Dear Mira", StringComparison.Ordinal)..];

    [Fact]
    public void The_quote_blocks_and_the_quick_reply_take_the_policy_too()
    {
        var original = Mail(7);
        var body = new MessageBody { Html = Newsletter };
        var policy = PicturePolicy.ForQuote(new TrackerSettings(), Mine, original.FromAddress);
        // Pictures are quoted whatever the reader showed: the policy of a quote never holds an ordinary picture back.
        Assert.True(policy.AllowPictures);
        Assert.False(policy.AllowedOnce);
        foreach (var quote in new[]
        {
            Composer.QuoteBlock(original, body, policy), Composer.ForwardBlock(original, body, policy),
            Composer.QuoteBlock(original, body, PicturePolicy.BlockAll with { MyAddresses = Mine }),
            Composer.QuickReply(Me, original, body, Mine, "Thanks!", policy).Html,
        })
        {
            Assert.Contains($"<img src=\"{Ordinary}\"", quote);
            Assert.Single(Regex.Matches(quote, "<img"));
            NothingOfTheTrackers(quote);
        }
        Assert.Equal(4, Regex.Matches(Composer.QuoteBlock(original, body), "<img").Count);
        Assert.Equal(4, Regex.Matches(Composer.ForwardBlock(original, body), "<img").Count);
        Assert.Equal(4, Regex.Matches(Composer.QuickReply(Me, original, body, Mine, "Thanks!").Html, "<img").Count);
        // A tracker in the quote's CSS goes too; the text around it stays.
        var css = Composer.QuoteBlock(original, new MessageBody { Html = $"<div style=\"background:url('{Known.Replace("&", "&amp;")}')\">Offer</div>" }, policy);
        Assert.Contains("Offer", css);
        NothingOfTheTrackers(css);
        // In Spam the sender list does not count (row 18).
        var listed = new TrackerSettings();
        listed.Allow(original.FromAddress);
        Assert.True(PicturePolicy.ForQuote(listed, Mine, original.FromAddress).TrackersLoad);
        Assert.False(PicturePolicy.ForQuote(listed, Mine, original.FromAddress, inSpam: true).TrackersLoad);
    }

    // =====================================================================================================
    // Stage 2: the saved web page, and so the PDF printed from it (row 16)
    // =====================================================================================================

    private static MimeKit.MimeMessage Letter(string html)
    {
        var m = new MimeKit.MimeMessage();
        m.From.Add(new MimeKit.MailboxAddress("Northwind Travel", "news@northwind.example"));
        m.To.Add(new MimeKit.MailboxAddress("Mira Rao", "mira@example.com"));
        m.Subject = "Your trip to Lisbon";
        m.Body = new MimeKit.BodyBuilder { HtmlBody = html, TextBody = "Dear Mira" }.ToMessageBody();
        return m;
    }

    [Fact]
    public void A_saved_web_page_leaves_the_trackers_out()
    {
        var page = EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), Policy(pictures: true));
        Assert.Contains("Dear Mira", page);
        Assert.Contains($" src=\"{Ordinary}\"", page);
        NothingOfTheTrackers(page);
        // While pictures wait, the saved page holds the ordinary picture's address as text only — as before.
        var waiting = EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), Policy(pictures: false));
        Assert.DoesNotContain(" src=\"http", waiting);
        NothingOfTheTrackers(waiting);
        // An allowed sender keeps them; the old signature is the page of before TP1.
        var listed = new TrackerSettings();
        listed.Allow("news@northwind.example");
        Assert.Contains("list-manage.com/track/open.php", EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), Policy(true, listed)));
        foreach (var allow in new[] { false, true })
            Assert.Equal(EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), PicturePolicy.AsBefore(allow)), EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), allowRemote: allow));
        Assert.Contains($" src=\"{Hidden}\"", EmailSaver.HtmlOf(Mail(7), Letter(Newsletter), allowRemote: true));
    }

    [Fact]
    public void A_saved_conversation_has_a_policy_for_each_email()
    {
        var listed = new TrackerSettings();
        listed.Allow("partner@agency.example");
        var emails = new[]
        {
            (Mail(6, "Agency", "partner@agency.example"), Letter("<p>From the agency</p><img src=\"https://t.agency.example/px.gif\" width=\"1\" height=\"1\">")),
            (Mail(7), Letter(Newsletter)),
        };
        var page = EmailSaver.HtmlOfConversation(emails, row => PicturePolicy.For(listed, true, Mine, row.FromAddress));
        Assert.Contains("From the agency", page);
        Assert.Contains("https://t.agency.example/px.gif", page);   // the allowed sender's
        Assert.Contains($" src=\"{Ordinary}\"", page);
        NothingOfTheTrackers(page);
        Assert.Equal(EmailSaver.HtmlOfConversation(emails, _ => PicturePolicy.AsBefore(true)), EmailSaver.HtmlOfConversation(emails, allowRemote: true));
        // One email alone is that email's page.
        Assert.Equal(EmailSaver.HtmlOf(Mail(7), emails[1].Item2, Policy(true)), EmailSaver.HtmlOfConversation(new[] { emails[1] }, _ => Policy(true)));
    }

    [Fact]
    public void The_page_Print_shows_has_a_policy_for_each_email_too()
    {
        // Designs PT1 (33.0.0) and TP1 together: the page Print shows is built from the same emails under the same policies.
        var listed = new TrackerSettings();
        listed.Allow("partner@agency.example");
        var agency = (Row: Mail(6, "Agency", "partner@agency.example"), Mime: Letter("<p>From the agency</p><img src=\"https://t.agency.example/px.gif\" width=\"1\" height=\"1\">"));
        var news = (Row: Mail(7), Mime: Letter(Newsletter));
        PicturePolicy For(MessageRow row, bool shown) => PicturePolicy.For(listed, shown, Mine, row.FromAddress);
        var page = EmailSaver.HtmlOfEmails(new[] { (agency.Row, agency.Mime, For(agency.Row, true)), (news.Row, news.Mime, For(news.Row, true)) }, "Print Trip");
        Assert.Contains("<title>Print Trip</title>", page);
        Assert.Contains("From the agency", page);
        Assert.Contains("https://t.agency.example/px.gif", page);   // the allowed sender's
        Assert.Contains($" src=\"{Ordinary}\"", page);
        NothingOfTheTrackers(page);
        Assert.Equal(2, page.Split("page-break-before:always").Length);   // each email starts a new page of paper
        // Each email for itself: the newsletter's pictures wait, the agency's are on the paper.
        var mixed = EmailSaver.HtmlOfEmails(new[] { (agency.Row, agency.Mime, For(agency.Row, true)), (news.Row, news.Mime, For(news.Row, false)) }, null);
        Assert.Contains("https://t.agency.example/px.gif", mixed);
        Assert.DoesNotContain($" src=\"{Ordinary}\"", mixed);
        NothingOfTheTrackers(mixed);
        // The page of before tracker protection is the same call with a yes or a no for each email.
        foreach (var allow in new[] { false, true })
            Assert.Equal(EmailSaver.HtmlOfEmails(new[] { (agency.Row, agency.Mime, PicturePolicy.AsBefore(allow)), (news.Row, news.Mime, PicturePolicy.AsBefore(allow)) }, "x"),
                EmailSaver.HtmlOfEmails(new[] { (agency.Row, agency.Mime, allow), (news.Row, news.Mime, allow) }, "x"));
        Assert.Contains($" src=\"{Hidden}\"", EmailSaver.HtmlOfEmails(new[] { (news.Row, news.Mime, true) }, null));
        // One email alone is that email's page, and no email is no page.
        Assert.Equal(EmailSaver.HtmlOf(news.Row, news.Mime, Policy(true)), EmailSaver.HtmlOfEmails(new[] { (news.Row, news.Mime, Policy(true)) }, null));
        Assert.Equal("", EmailSaver.HtmlOfEmails(Array.Empty<(MessageRow, MimeKit.MimeMessage, PicturePolicy)>(), "x"));
    }

    [Fact]
    public void Prints_note_about_pictures_does_not_count_a_tracker()
    {
        var trackerOnly = $"<p>Hello</p><img src=\"{Hidden}\" width=\"1\" height=\"1\">";
        Assert.True(EmailPrint.HasRemotePictures(trackerOnly));
        Assert.False(EmailPrint.PicturesLeftOut(trackerOnly, Policy(pictures: false)));        // nothing you could load: no note
        Assert.True(EmailPrint.PicturesLeftOut(Newsletter, Policy(pictures: false)));          // the ordinary picture waits
        Assert.False(EmailPrint.PicturesLeftOut(Newsletter, Policy(pictures: true)));          // shown: nothing is left out
        Assert.False(EmailPrint.PicturesLeftOut(trackerOnly, Policy(pictures: true)));
        // "Block trackers" off, and the call of before: every internet picture counts, as in 33.0.0.
        var off = new TrackerSettings { Block = false };
        Assert.True(EmailPrint.PicturesLeftOut(trackerOnly, Policy(false, off)));
        Assert.True(EmailPrint.PicturesLeftOut(trackerOnly, PicturePolicy.AsBefore(false)));
        Assert.False(EmailPrint.PicturesLeftOut(trackerOnly, PicturePolicy.AsBefore(true)));
        Assert.False(EmailPrint.PicturesLeftOut("<p>No pictures</p>", Policy(pictures: false)));
        Assert.False(EmailPrint.PicturesLeftOut(null, Policy(pictures: false)));
    }

    [Fact]
    public async Task Saving_as_a_web_page_follows_the_policy_and_an_email_file_stays_the_original()
    {
        using var dir = new TempDir();
        var page = await EmailSaver.SaveAsync(Mail(7), Letter(Newsletter), dir.File("trip.html"), SaveFormat.Html, attachmentsBeside: false, allowRemote: true,
            CancellationToken.None, pictures: Policy(pictures: true));
        var saved = await File.ReadAllTextAsync(page.Path);
        Assert.Contains($" src=\"{Ordinary}\"", saved);
        NothingOfTheTrackers(saved);
        // Without a policy the call is the one of before.
        var old = await EmailSaver.SaveAsync(Mail(7), Letter(Newsletter), dir.File("old.html"), SaveFormat.Html, false, allowRemote: true, CancellationToken.None);
        Assert.Contains($" src=\"{Hidden}\"", await File.ReadAllTextAsync(old.Path));
        // The email file is the email as it came (row 16).
        var eml = await EmailSaver.SaveAsync(Mail(7), Letter(Newsletter), dir.File("trip.eml"), SaveFormat.Eml, false, allowRemote: false, CancellationToken.None,
            pictures: Policy(pictures: false));
        using var read = File.OpenRead(eml.Path);
        var back = await MimeKit.MimeMessage.LoadAsync(read);
        Assert.Contains(Hidden, back.HtmlBody);
        Assert.Contains("list-manage.com/track/open.php", back.HtmlBody);
    }

    // =====================================================================================================
    // Stage 2: the policy from Settings, for the apps
    // =====================================================================================================

    [Fact]
    public void The_engine_makes_the_policy_of_an_email_from_Settings()
    {
        using var dir = new TempDir();
        using var engine = new MailEngine(new AppPaths(dir.Path), new FakeProtector());
        engine.Settings.Current.Accounts.Add(new Account { Id = "A", Email = "Mira@Example.com", Enabled = false });
        var inbox = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "INBOX", Name = "Inbox", Role = FolderRole.Inbox });
        var spam = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Spam", Name = "Spam", Role = FolderRole.Junk });
        var row = Mail(7);
        row.FolderId = inbox;
        var junk = Mail(8);
        junk.FolderId = spam;
        Assert.False(engine.InSpam(row));
        Assert.True(engine.InSpam(junk));

        var policy = engine.PicturePolicyFor(row, picturesShown: true);
        Assert.True(policy.AllowPictures);
        Assert.True(policy.BlockTrackers);
        Assert.False(policy.TrackersLoad);
        Assert.Equal(TrackerKind.CarriesAddress, policy.Classify(Carrier, Banner)?.Kind);
        Assert.True(engine.PicturePolicyFor(row, picturesShown: false, allowedOnce: true).AllowedOnce);
        Assert.True(engine.PicturePolicyFor(row, picturesShown: false, allowedOnce: true).TrackersLoad);

        engine.Settings.Current.Trackers.Allow(row.FromAddress);
        Assert.True(engine.PicturePolicyFor(row, true).TrackersLoad);
        Assert.True(engine.QuotePolicy(row).TrackersLoad);
        // Row 18: in Spam the list does not count.
        Assert.False(engine.PicturePolicyFor(junk, true).TrackersLoad);
        Assert.False(engine.QuotePolicy(junk).TrackersLoad);

        engine.Settings.Current.Trackers.Block = false;
        Assert.False(engine.PicturePolicyFor(row, true).BlockTrackers);
        Assert.Null(engine.PicturePolicyFor(row, true).Classify(Carrier, Banner));
        Assert.False(engine.QuotePolicy(row).BlockTrackers);
    }

    // ---- stage 3: the second lock (row 17) ----

    private const string Own = "magpie.local";
    private const string ListedOpen = "https://acme.us12.list-manage.com/track/open.php?u=1f&id=2a&e=3c";
    private const string PlainPicture = "https://img.northwind.example/banner.png";

    private static PicturePolicy PagePolicy(bool pictures, bool allowedSender = false, bool block = true) =>
        new() { AllowPictures = pictures, AllowedSender = allowedSender, BlockTrackers = block, MyAddresses = Mine };

    [Theory]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("blob:https://magpie.local/6f0c")]
    [InlineData("about:blank")]
    [InlineData("about:srcdoc")]
    [InlineData("cid:logo@northwind.example")]
    [InlineData("")]
    [InlineData(null)]
    public void The_second_lock_never_touches_an_address_that_is_not_on_the_internet(string? address)
    {
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(address, isPicture: false, Own, PageGuard.Closed));
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(address, isPicture: true, Own, null));
    }

    [Theory]
    [InlineData("https://magpie.local/reader-shell-3.html", false)]
    [InlineData("https://MAGPIE.LOCAL/favicon.ico", true)]
    [InlineData("http://magpie.local/pdf-1.html", false)]
    public void The_second_lock_never_touches_the_apps_own_page_host(string address, bool picture)
    {
        Assert.True(TrackerProtection.GuardAllows(address, picture, Own, PageGuard.Closed));
        Assert.True(TrackerProtection.GuardAllows(address, picture, " Magpie.Local ", null));
        // A host that only looks like it is the internet.
        Assert.False(TrackerProtection.GuardAllows("https://magpie.local.example.net/a.js", false, Own, PageGuard.Of(PagePolicy(true, true))));
        Assert.False(TrackerProtection.GuardAllows("https://magpie.local.example.net/a.png", true, Own, PageGuard.Closed));
        Assert.False(TrackerProtection.GuardAllows("https://example.net/magpie.local/a.js", false, Own, PageGuard.Of(PagePolicy(true, true))));
    }

    [Fact]
    public void The_second_lock_refuses_everything_from_the_internet_that_is_not_a_picture_whatever_the_page_allows()
    {
        foreach (var page in new PageGuard?[] { null, PageGuard.Closed, PageGuard.Of(PagePolicy(true)), PageGuard.Of(PagePolicy(true, allowedSender: true)), PageGuard.Of(PagePolicy(true, block: false)) })
        {
            Assert.Equal(GuardVerdict.NotAPicture, TrackerProtection.Guard("https://cdn.northwind.example/app.js", false, Own, page));
            Assert.Equal(GuardVerdict.NotAPicture, TrackerProtection.Guard("http://fonts.example.net/a.woff2", false, Own, page));
            Assert.Equal(GuardVerdict.NotAPicture, TrackerProtection.Guard(ListedOpen, false, Own, page));
        }
        // Without a known own host nothing is taken for the app's own page.
        Assert.Equal(GuardVerdict.NotAPicture, TrackerProtection.Guard("https://magpie.local/x.js", false, "", PageGuard.Closed));
        Assert.Equal(GuardVerdict.NotAPicture, TrackerProtection.Guard("https://magpie.local/x.js", false, null, PageGuard.Closed));
    }

    [Fact]
    public void The_second_lock_holds_every_picture_while_no_email_of_the_page_shows_its_pictures()
    {
        foreach (var page in new PageGuard?[] { null, PageGuard.Closed, PageGuard.Of(PagePolicy(false)), PageGuard.Of(new[] { PagePolicy(false), PagePolicy(false, block: false) }),
            PageGuard.Of(Array.Empty<PicturePolicy?>()), PageGuard.Of((IEnumerable<PicturePolicy?>?)null) })
        {
            Assert.Equal(GuardVerdict.PicturesHeld, TrackerProtection.Guard(PlainPicture, true, Own, page));
            Assert.Equal(GuardVerdict.PicturesHeld, TrackerProtection.Guard(ListedOpen, true, Own, page));
            Assert.Equal(GuardVerdict.PicturesHeld, TrackerProtection.Guard("//img.northwind.example/banner.png", true, Own, page));
        }
        Assert.Same(PageGuard.Closed, PageGuard.Of(PagePolicy(false)));
        Assert.Same(PageGuard.Closed, new ReaderPage("k", "f", "<body></body>", 0).Guard);
    }

    [Fact]
    public void With_pictures_showing_the_second_lock_refuses_only_what_its_address_makes_a_tracker()
    {
        var page = PageGuard.Of(PagePolicy(true));
        Assert.True(page.PicturesLoad);
        Assert.False(page.TrackersLoad);
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(PlainPicture, true, Own, page));
        Assert.Equal(GuardVerdict.Tracker, TrackerProtection.Guard(ListedOpen, true, Own, page));
        Assert.Equal(GuardVerdict.Tracker, TrackerProtection.Guard(Carrier, true, Own, page));
        // A size is not known to the lock: a picture from an unknown host without the user's address goes through.
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard("https://img.northwind.example/o.gif?c=1", true, Own, page));
    }

    [Fact]
    public void The_second_lock_lets_trackers_through_when_an_email_of_the_page_lets_them_load()
    {
        // An allowed sender (or "Allow once") whose pictures show.
        var allowed = PageGuard.Of(PagePolicy(true, allowedSender: true));
        Assert.True(allowed.TrackersLoad);
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(ListedOpen, true, Own, allowed));
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(Carrier, true, Own, allowed));

        // "Block trackers" off: as before TP1 — pictures follow the pictures rule, nothing is looked for.
        var off = PageGuard.Of(PagePolicy(true, block: false));
        Assert.True(off.TrackersLoad);
        Assert.Null(off.Classifier);
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(ListedOpen, true, Own, off));
        Assert.Equal(GuardVerdict.PicturesHeld, TrackerProtection.Guard(ListedOpen, true, Own, PageGuard.Of(PagePolicy(false, block: false))));

        // A conversation of two emails: a request cannot be traced to one of them, so the page goes by the most open one.
        var mixed = PageGuard.Of(new PicturePolicy?[] { PagePolicy(false), null, PagePolicy(true, allowedSender: true) });
        Assert.True(mixed.PicturesLoad && mixed.TrackersLoad);
        Assert.Equal(GuardVerdict.Allow, TrackerProtection.Guard(ListedOpen, true, Own, mixed));
        // An allowed sender whose pictures do not show lets nothing load.
        var waiting = PageGuard.Of(new PicturePolicy?[] { PagePolicy(false, allowedSender: true), PagePolicy(true) });
        Assert.True(waiting.PicturesLoad);
        Assert.False(waiting.TrackersLoad);
        Assert.Equal(GuardVerdict.Tracker, TrackerProtection.Guard(ListedOpen, true, Own, waiting));
    }

    [Fact]
    public void A_prepared_page_carries_what_the_second_lock_allows_it()
    {
        var page = new ReaderPage("A\none", "f", "<body></body>", 0) { Guard = PageGuard.Of(PagePolicy(true)) };
        Assert.True(page.Guard.PicturesLoad);
        Assert.False(page.Guard.TrackersLoad);
        Assert.Equal(page.Guard, (page with { Focus = 3 }).Guard);
        Assert.Equal(PageGuard.Of(PagePolicy(true)), PageGuard.Of(PagePolicy(true)));
        Assert.NotEqual(PageGuard.Of(PagePolicy(true)), PageGuard.Of(PagePolicy(true, allowedSender: true)));
    }
}
