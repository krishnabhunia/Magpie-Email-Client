using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;
using MimeKit;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 33.0.0 — Print an email (design PT1, Q57-a with place A and window A; queue 57, issue 66): which emails go on
/// paper, the limits and their words, when pictures from the internet are on the page, the settings, the toolbar
/// button that starts switched off, and the page itself.
/// </summary>
public sealed class Release3300Tests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static MessageRow Row(int n, string subject = "Trip to Jaipur — itinerary") => new()
    {
        Id = n, AccountId = "A", FromName = "Anita Rao", FromAddress = "anita@example.test", To = "Krishna <me@example.test>",
        Subject = n == 1 ? subject : "Re: " + subject, Date = Now.AddHours(n), MessageId = "m" + n, ThreadKey = "t",
    };

    private static MimeMessage Mime(int n, string html = "<p>See you there.</p>")
    {
        var m = new MimeMessage();
        m.From.Add(new MailboxAddress("Anita Rao", "anita@example.test"));
        m.To.Add(new MailboxAddress("Krishna", "me@example.test"));
        m.Subject = "Trip " + n;
        m.Date = Now.AddHours(n);
        var b = new BodyBuilder { TextBody = "See you there.", HtmlBody = html };
        if (n == 1) b.Attachments.Add("itinerary.pdf", new byte[] { 1, 2, 3 }, new ContentType("application", "pdf"));
        m.Body = b.ToMessageBody();
        return m;
    }

    // ───────────────────────── which emails ─────────────────────────

    [Fact]
    public void The_whole_conversation_goes_on_paper_oldest_first()
    {
        var groups = new[] { new[] { 1, 2, 3 }, new[] { 4 } };
        Assert.Equal("1 2 3|4", Flat(EmailPrint.Pick(groups, PrintScope.Conversation)));
        Assert.Equal("1 2 3|4", Flat(EmailPrint.Pick(groups, PrintScope.Ask)));   // unanswered = everything
    }

    [Fact]
    public void Only_the_newest_email_is_the_last_of_each_conversation()
    {
        var groups = new[] { new[] { 1, 2, 3 }, new[] { 4 }, Array.Empty<int>(), new[] { 5, 6 } };
        Assert.Equal("3|4|6", Flat(EmailPrint.Pick(groups, PrintScope.NewestEmail)));
    }

    [Fact]
    public void Ask_each_time_asks_only_when_a_conversation_has_two_or_more_emails()
    {
        Assert.True(EmailPrint.Asks(PrintScope.Ask, new[] { 4 }));
        Assert.True(EmailPrint.Asks(PrintScope.Ask, new[] { 1, 3 }));
        Assert.False(EmailPrint.Asks(PrintScope.Ask, new[] { 1 }));
        Assert.False(EmailPrint.Asks(PrintScope.Ask, new[] { 1, 1, 1 }));
        Assert.False(EmailPrint.Asks(PrintScope.Conversation, new[] { 4 }));
        Assert.False(EmailPrint.Asks(PrintScope.NewestEmail, new[] { 4 }));
    }

    [Fact]
    public void The_words_of_the_question()
    {
        Assert.Equal(("This email", "Whole conversation (4 emails)"), EmailPrint.AskChoices(new[] { 4 }));
        Assert.Equal(("The newest email of each (5 emails)", "Whole conversations (17 emails)"), EmailPrint.AskChoices(new[] { 4, 1, 6, 3, 3 }));
    }

    // ───────────────────────── limits, words ─────────────────────────

    [Fact]
    public void The_limits_and_their_words()
    {
        Assert.Equal(20, EmailPrint.AskAbove);
        Assert.Equal(100, EmailPrint.MaxEmails);
        Assert.Equal("Print 37 emails? Each one starts on a new page.", EmailPrint.AskManyText(37));
        Assert.Equal("Print takes up to 100 emails at a time — 137 are ticked. Tick fewer and print again.", EmailPrint.TooManyText(137));
    }

    [Fact]
    public void The_words_on_screen()
    {
        Assert.Equal("Print…", EmailPrint.PrintWords);
        Assert.Equal("Print the ticked emails…", EmailPrint.TickedWords);
        Assert.Equal("Print", EmailPrint.ButtonName);
        Assert.Equal("Print this email (Ctrl+P)", EmailPrint.ButtonTip);
        Assert.Equal("Ctrl+P", EmailPrint.Key);
        Assert.Equal("Print – Trip to Jaipur — itinerary", EmailPrint.Title(" Trip to Jaipur — itinerary ", 1, 4));
        Assert.Equal("Print – 12 emails", EmailPrint.Title("anything", 5, 12));
        Assert.Equal("Print – (no subject)", EmailPrint.Title("", 1, 1));
        Assert.Equal("This is what goes on paper.", EmailPrint.BarText(1));
        Assert.Equal("This is what goes on paper: 4 emails, each starting on a new page.", EmailPrint.BarText(4));
        Assert.Equal("Getting the whole email…", EmailPrint.GettingText(1));
        Assert.Equal("Getting 12 emails ready to print…", EmailPrint.GettingText(12));
        Assert.Equal("1 email could not be fetched — it is not on these pages.", EmailPrint.MissingText(1));
        Assert.Equal("3 emails could not be fetched — they are not on these pages.", EmailPrint.MissingText(3));
        Assert.Equal("The email could not be fetched — check the connection and try again.", EmailPrint.CouldNotFetch);
        Assert.Equal(new[] { "Every email in it", "Only the newest email", "Ask each time" }, EmailPrint.ScopeChoices.Select(c => c.Label));
        Assert.Equal(new[] { "With a preview", "Windows' own" }, EmailPrint.WindowChoices.Select(c => c.Label));
        Assert.Equal(Enum.GetValues<PrintScope>(), EmailPrint.ScopeChoices.Select(c => c.Scope));
        Assert.Equal(Enum.GetValues<PrintWindowKind>(), EmailPrint.WindowChoices.Select(c => c.Kind));
    }

    // ───────────────────────── pictures ─────────────────────────

    [Theory]
    [InlineData(RemoteImages.Always, false, false, true)]
    [InlineData(RemoteImages.Ask, true, false, true)]     // every sender is trusted
    [InlineData(RemoteImages.Ask, false, true, true)]     // Load images was pressed
    [InlineData(RemoteImages.Ask, false, false, false)]
    [InlineData(RemoteImages.Never, true, false, false)]  // trust does not beat "never"
    [InlineData(RemoteImages.Never, false, true, true)]   // but the reader shows them after Load images, so paper does
    [InlineData(RemoteImages.Never, false, false, false)]
    public void Pictures_from_the_internet_follow_the_reader(RemoteImages setting, bool trusted, bool loaded, bool expected) =>
        Assert.Equal(expected, EmailPrint.ShowsPictures(setting, trusted, loaded));

    [Theory]
    [InlineData("<p><img src=\"https://example.test/a.png\"></p>", true)]
    [InlineData("<IMG alt='x' SRC='http://example.test/a.png'>", true)]
    [InlineData("<img src=//example.test/a.png>", true)]
    [InlineData("<img src=\"cid:logo1\">", false)]
    [InlineData("<img src=\"data:image/png;base64,AAAA\">", false)]
    [InlineData("<p>https://example.test/a.png</p>", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void An_email_that_asks_for_a_picture_from_the_internet_is_known(string? html, bool expected) =>
        Assert.Equal(expected, EmailPrint.HasRemotePictures(html));

    // ───────────────────────── settings, toolbar ─────────────────────────

    [Fact]
    public void An_old_settings_file_gets_the_recommended_choices_and_odd_values_are_put_right()
    {
        var old = new AppSettings { Printing = null! };
        SettingsStore.Normalise(old);
        Assert.Equal((PrintScope.Conversation, PrintWindowKind.Preview), (old.Printing.Scope, old.Printing.Window));
        var odd = new AppSettings { Printing = new PrintSettings { Scope = (PrintScope)9, Window = (PrintWindowKind)7 } };
        SettingsStore.Normalise(odd);
        Assert.Equal((PrintScope.Conversation, PrintWindowKind.Preview), (odd.Printing.Scope, odd.Printing.Window));
        var kept = new AppSettings { Printing = new PrintSettings { Scope = PrintScope.Ask, Window = PrintWindowKind.System } };
        SettingsStore.Normalise(kept);
        Assert.Equal((PrintScope.Ask, PrintWindowKind.System), (kept.Printing.Scope, kept.Printing.Window));
        var copy = kept.Printing.Clone();
        Assert.NotSame(kept.Printing, copy);
        Assert.Equal((PrintScope.Ask, PrintWindowKind.System), (copy.Scope, copy.Window));
    }

    [Fact]
    public void Print_is_a_toolbar_button_that_starts_switched_off()
    {
        Assert.Equal("print", Appearance.ToolbarIds[^1]);
        Assert.DoesNotContain("print", Appearance.ShownWhenAdded);
        Assert.False(Appearance.DefaultToolbar().Single(b => b.Id == "print").Visible);
        // A toolbar saved before 33.0.0 gets the button appended, switched off, and keeps its own order.
        var a = new Appearance { Toolbar = new() { new ToolbarButton { Id = "delete", Visible = true }, new ToolbarButton { Id = "save", Visible = false } } };
        a.Normalise();
        Assert.Equal(new[] { "delete", "save" }, a.Toolbar.Take(2).Select(b => b.Id));
        Assert.False(a.Toolbar.Single(b => b.Id == "print").Visible);
        Assert.Equal(Appearance.ToolbarIds.Length, a.Toolbar.Count);
    }

    // ───────────────────────── the page ─────────────────────────

    [Fact]
    public void The_page_has_every_email_each_on_a_new_page_under_the_windows_title()
    {
        var page = EmailSaver.HtmlOfEmails(new[] { (Row(1), Mime(1), false), (Row(2), Mime(2), false) }, "Print – Trip to Jaipur — itinerary");
        Assert.Contains("<title>Print – Trip to Jaipur — itinerary</title>", page);
        Assert.Equal(1, Count(page, "<title>"));
        Assert.Equal(1, Count(page, "page-break-before:always"));
        Assert.Equal(2, Count(page, "<table class=\"mp-head\">"));
        Assert.True(page.IndexOf("<b>Trip to Jaipur — itinerary</b>", StringComparison.Ordinal) < page.IndexOf("<b>Re: Trip to Jaipur — itinerary</b>", StringComparison.Ordinal));
        Assert.Contains("<td class=\"l\">Attachments</td><td>itinerary.pdf</td>", page);
        Assert.Contains("Anita Rao", page);
        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("</body></html>\n", page);
    }

    [Fact]
    public void One_email_is_the_page_a_pdf_is_made_from_and_no_emails_is_no_page()
    {
        var one = EmailSaver.HtmlOfEmails(new[] { (Row(1), Mime(1), false) }, null);
        Assert.Equal(EmailSaver.HtmlOf(Row(1), Mime(1), false), one);
        Assert.Equal(EmailSaver.HtmlOfConversation(new[] { (Row(1), Mime(1)), (Row(2), Mime(2)) }, allowRemote: false),
            EmailSaver.HtmlOfEmails(new[] { (Row(1), Mime(1), false), (Row(2), Mime(2), false) }, null));
        Assert.Equal("", EmailSaver.HtmlOfEmails(Array.Empty<(MessageRow, MimeMessage, bool)>(), "x"));
    }

    [Fact]
    public void Each_email_says_for_itself_whether_its_pictures_from_the_internet_are_in()
    {
        const string html = "<p>Map:</p><img src=\"https://maps.example.test/jaipur.png\"><script>alert(1)</script>";
        var page = EmailSaver.HtmlOfEmails(new[] { (Row(1), Mime(1, html), false), (Row(2), Mime(2, html.Replace("jaipur", "agra")), true) }, "Print");
        // Blocked: the picture's place holds an empty dot, so printing never fetches it (its address stays only as a note the page does not use).
        Assert.DoesNotContain(" src=\"https://maps.example.test/jaipur.png\"", page);
        Assert.Contains("data-magpie-src=\"https://maps.example.test/jaipur.png\"", page);
        Assert.Contains("src=\"https://maps.example.test/agra.png\"", page);
        Assert.DoesNotContain("alert(1)", page);
    }

    [Fact]
    public void A_print_that_was_still_getting_its_emails_never_replaces_the_one_asked_for_later()
    {
        var requests = new PrintRequests();
        var slow = requests.Start();
        Assert.True(requests.IsLatest(slow));
        var quick = requests.Start();      // you pick another conversation and press Print again
        Assert.False(requests.IsLatest(slow));   // the first one's emails arrive: it is dropped
        Assert.True(requests.IsLatest(quick));
        Assert.NotEqual(slow, quick);
    }

    private static string Flat(List<List<int>> groups) => string.Join("|", groups.Select(g => string.Join(" ", g)));

    private static int Count(string text, string part)
    {
        var n = 0;
        for (var i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
        return n;
    }
}
