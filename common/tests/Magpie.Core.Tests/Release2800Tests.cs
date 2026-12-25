using System.Globalization;
using System.Text.RegularExpressions;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 28.0.0 — the new look, first part: the colours (design UX1 Clear desk, chosen by Krishna on 25 Dec 2026; queue
/// item 76). The pages Magpie draws itself (an open email, the compose editor) take the same colours as the app around
/// them: indigo where teal was, and the dark page has the colour of the pane it sits in. The colours of the Windows
/// app's own screens are checked by the theme-contrast check of windows/build/xaml_check.py.
/// </summary>
public sealed class Release2800Tests
{
    private static RenderMessage Msg(long id, string html) => new()
    {
        Row = new MessageRow { Id = id, FromName = "Asha", FromAddress = "asha@x.com", Subject = "S", Date = DateTimeOffset.Now, Flags = MessageFlags.Seen },
        Body = new MessageBody { Html = html },
        Expanded = true,
    };

    private static string Page(bool dark) =>
        HtmlRenderer.BuildConversation("S", new[] { Msg(1, "<p>Plain words</p>") }, allowRemote: false, DateTimeOffset.Now, dark: dark).Html;

    /// <summary>The page's own colours, by the name the page gives them (--ink, --page, …).</summary>
    private static Dictionary<string, string> Colours(string page)
    {
        var root = Regex.Match(page, @":root\{(--accent:[^}]*)\}");
        Assert.True(root.Success, "The page lists its colours once, at the top.");
        return Regex.Matches(root.Groups[1].Value, @"--([a-z]+):(#[0-9A-Fa-f]{6})").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
    }

    private static double Light(string colour)
    {
        double Part(int at)
        {
            var v = int.Parse(colour.AsSpan(at, 2), NumberStyles.HexNumber) / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Part(1) + 0.7152 * Part(3) + 0.0722 * Part(5);
    }

    /// <summary>How well one colour reads on another: 4.5 is the least for words, 7 for the main reading text.</summary>
    private static double Contrast(string words, string surface)
    {
        double a = Light(words), b = Light(surface);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // ───────────── the page of an open email ─────────────

    [Fact]
    public void The_page_of_an_email_has_the_colour_of_the_pane_it_sits_in()
    {
        Assert.Equal("#FFFFFF", HtmlRenderer.PageColour(dark: false));
        Assert.Equal("#1E2128", HtmlRenderer.PageColour(dark: true));
        Assert.Equal(HtmlRenderer.PageColour(false), Colours(Page(false))["page"]);
        Assert.Equal(HtmlRenderer.PageColour(true), Colours(Page(true))["page"]);
        Assert.Equal(HtmlRenderer.InkColour(false), Colours(Page(false))["ink"]);
        Assert.Equal(HtmlRenderer.InkColour(true), Colours(Page(true))["ink"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Every_word_on_the_page_of_an_email_can_be_read(bool dark)
    {
        var page = Page(dark);
        var c = Colours(page);

        Assert.True(Contrast(c["ink"], c["page"]) >= 7, "names and headings on the page");
        Assert.True(Contrast(c["ink"], c["bg"]) >= 7, "names and headings on a soft box");
        Assert.True(Contrast(c["muted"], c["page"]) >= 4.5, "grey words on the page");
        Assert.True(Contrast(c["muted"], c["bg"]) >= 4.5, "grey words on a soft box");
        Assert.True(Contrast(c["link"], c["page"]) >= 4.5, "links on the page");
        Assert.True(Contrast(c["link"], c["btn"]) >= 4.5, "the words of a button");
        Assert.True(Contrast(c["avfg"], c["avbg"]) >= 4.5, "the initials of a sender");
        Assert.True(Contrast(c["mefg"], c["mebg"]) >= 4.5, "your own initials");
        Assert.True(Contrast("#FFFFFF", c["accent"]) >= 4.5, "white words on a filled button");

        // The text of the email itself: its colour is written into the email's own frame.
        var body = Regex.Match(page, "color:(#[0-9A-Fa-f]{6});word-wrap");
        Assert.True(body.Success);
        Assert.True(Contrast(body.Groups[1].Value, c["page"]) >= 7, "the text of the email");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Words_take_the_colour_for_words_and_fills_take_the_colour_for_fills(bool dark)
    {
        var page = Page(dark);
        // The dark fill is too dark for words on the dark page: a note in a card is written in the link colour.
        Assert.Contains("color:var(--link);font-size:12px}", page);
        Assert.DoesNotMatch(@"[{;]color:var\(--accent\)", page);   // a border or a fill may have it, words may not
        Assert.Contains("background:var(--accent)", page);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_teal_of_the_old_look_is_gone_from_the_pages(bool dark)
    {
        string[] pages =
        [
            Page(dark), HtmlRenderer.LoadingBody("S", "Asha", "Mon", dark), HtmlRenderer.Placeholder("Nothing selected", "Pick an email", dark),
            EditorPage.Html, EditorPage.ForMac,
        ];
        foreach (var page in pages)
            foreach (var old in new[] { "#14606E", "#1F7F8C", "#6CC3CF", "#DFE9E9", "#1B2A2E", "#181C20" })
                Assert.DoesNotContain(old, page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_waiting_pages_use_the_same_colours_as_the_page_of_an_email()
    {
        Assert.Contains("background:" + HtmlRenderer.PageColour(true), HtmlRenderer.Placeholder("T", "D", dark: true));
        Assert.Contains("background:#fff", HtmlRenderer.Placeholder("T", "D"));
        Assert.Contains("background:" + HtmlRenderer.PageColour(true), HtmlRenderer.LoadingBody("S", "Asha", "Mon", dark: true));
        Assert.Contains(HtmlRenderer.InkColour(true), HtmlRenderer.LoadingBody("S", "Asha", "Mon", dark: true));
        Assert.Contains(HtmlRenderer.InkColour(false), HtmlRenderer.LoadingBody("S", "Asha", "Mon"));
    }

    // ───────────── the compose editor ─────────────

    [Fact]
    public void The_compose_editor_matches_the_page_of_an_email()
    {
        var page = EditorPage.Html;
        Assert.Contains("html.dark,html.dark body{background:" + HtmlRenderer.PageColour(true) + "}", page);
        Assert.Contains("\na{color:" + Colours(Page(false))["link"] + "}", page);
        Assert.Contains("html.dark a{color:" + Colours(Page(true))["link"] + "}", page);
        // A quoted email is shown on a white card in the dark editor, so its links keep the colour for a white page.
        Assert.Contains("html.dark .magpie-quote a{color:" + Colours(Page(false))["link"] + "}", page);
        Assert.Equal(page.Replace("e.ctrlKey && ", "(e.ctrlKey || e.metaKey) && "), EditorPage.ForMac);
    }

    [Theory]
    [InlineData("#2A303B", "#FFFFFF", 7)]      // what you write, on the white editor
    [InlineData("#D8DCE4", "#1E2128", 7)]      // what you write, on the dark editor
    [InlineData("#5A6270", "#FFFFFF", 4.5)]    // the quoted email and the signature
    [InlineData("#A3AAB6", "#1E2128", 4.5)]
    [InlineData("#3350C4", "#FFFFFF", 4.5)]    // a link
    [InlineData("#9DAEFF", "#1E2128", 4.5)]
    [InlineData("#626A79", "#FFFFFF", 4.5)]    // the hint in an empty message ("Write your message…")
    [InlineData("#8A93A2", "#1E2128", 4.5)]
    public void Every_word_in_the_compose_editor_can_be_read(string words, string surface, double least)
    {
        Assert.Contains(words, EditorPage.Html);
        Assert.True(Contrast(words, surface) >= least);
    }

    [Fact]
    public void A_signature_inside_a_quoted_email_can_be_read_on_the_white_quote_card_of_the_dark_editor()
    {
        // The dark editor shows a quoted email on a white card. A signature inside it had the light grey of the dark
        // page (2.3 to 1 on white): replying to an email written in Magpie showed it.
        var page = EditorPage.Html;
        Assert.Contains("html.dark .magpie-quote{background:#fff;", page);
        Assert.Contains("html.dark .magpie-quote .magpie-signature{color:#5A6270}", page);
        Assert.True(page.IndexOf("html.dark .magpie-quote .magpie-signature{", StringComparison.Ordinal)
            > page.IndexOf("html.dark .magpie-signature{", StringComparison.Ordinal), "the rule for the quote comes after the general one");
        Assert.True(Contrast("#5A6270", "#FFFFFF") >= 4.5);
        Assert.Contains("html.dark .magpie-quote .magpie-signature{color:#5A6270}", EditorPage.ForMac);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_link_on_the_page_has_a_colour_the_secure_message_window_can_ask_for(bool dark)
    {
        Assert.Equal(Colours(Page(dark))["link"], HtmlRenderer.LinkColour(dark));
        Assert.True(Contrast(HtmlRenderer.LinkColour(dark), HtmlRenderer.PageColour(dark)) >= 4.5);
    }

    private static string WordPage(bool dark)
    {
        using var file = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            using var part = new StreamWriter(zip.CreateEntry("word/document.xml").Open());
            part.Write("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>Hello</w:t></w:r></w:p></w:body></w:document>");
        }
        file.Position = 0;
        return OfficeDocumentPreview.ReadDocument(file, "note.docx").HtmlForTheme(dark);
    }

    [Fact]
    public void The_preview_of_a_Word_file_stands_on_the_pane_colour_in_the_dark()
    {
        // The preview window of an attachment is one more page that cannot read the theme files.
        var page = WordPage(dark: true);
        Assert.Contains(".dark body{background:" + HtmlRenderer.PageColour(true).ToLowerInvariant(), page);
        Assert.DoesNotContain("#181c20", page, StringComparison.OrdinalIgnoreCase);
        var words = Regex.Match(page, @"\.dark body\{background:#[0-9a-f]{6};color:(#[0-9a-f]{6})").Groups[1].Value;
        Assert.True(Contrast(words, HtmlRenderer.PageColour(true)) >= 7, "the text of the file on the dark page");
    }

    [Fact]
    public void The_preview_of_a_Word_file_writes_with_the_body_colour_of_the_app_in_the_light()
    {
        var page = WordPage(dark: false);
        Assert.Contains("color:#2a303b;background:#fff", page);
        Assert.DoesNotContain("#23282e", page, StringComparison.OrdinalIgnoreCase);   // the body text of the old look
    }

    // ───────────── found by the review of step 1 ─────────────

    [Fact]
    public void The_chips_for_a_delete_date_stand_on_the_soft_red_and_amber_of_the_theme()
    {
        // In Light the chips stand on the theme's soft red and amber, as in the list; in Dark on a tint of the theme's red.
        // Their words keep the page's own reds and ambers (Release500Tests).
        var light = Page(false);
        Assert.Contains("--ddsoonbg:#FCEBEA", light);
        Assert.Contains("--ddweeksbg:#FDF3DF", light);
        Assert.DoesNotContain("#FBE9E7", light, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#FDF1DC", light, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--ddsoonbg:rgba(237,125,116,.16)", Page(true));
    }

    [Theory]
    [InlineData(false, "#B3261E")]
    [InlineData(true, "#ED7D74")]
    public void Red_words_on_the_page_of_an_email_can_be_read(bool dark, string red)
    {
        var failed = new RenderMessage { Row = Msg(1, "").Row, LoadError = "The server did not answer.", Expanded = true };
        var page = HtmlRenderer.BuildConversation("S", new[] { failed }, allowRemote: false, DateTimeOffset.Now, dark: dark).Html;
        // The line "Couldn't download this message" is the page's one use of red words.
        Assert.Contains("color:" + red, page);
        if (dark) Assert.DoesNotContain("color:#E5685E", page, StringComparison.OrdinalIgnoreCase);   // too faint on a selected row
        Assert.True(Contrast(red, HtmlRenderer.PageColour(dark)) >= 4.5, "red words on the page");
    }
}
