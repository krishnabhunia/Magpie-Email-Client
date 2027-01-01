using Magpie.Core.Chat;

namespace Magpie.Core.Tests;

/// <summary>
/// Design CH1 (queue 67), the first step of option A: the chat try-out. The rules that need no window: the sites, what
/// may open, the number of unread chats in a page title, Teams' chat link and what the notes hold.
/// </summary>
public class Release2910Tests
{
    [Fact]
    public void The_tryout_offers_teams_twice_and_google_chat_all_over_https()
    {
        Assert.Equal(new[] { "teams-work", "teams-personal", "google-chat" }, ChatTryout.Sites.Select(s => s.Id));
        Assert.Equal("https://teams.microsoft.com/", ChatTryout.Sites[0].Url);
        Assert.Equal("https://teams.live.com/", ChatTryout.Sites[1].Url);
        Assert.Equal("https://mail.google.com/chat/", ChatTryout.Sites[2].Url);
        Assert.All(ChatTryout.Sites, s => Assert.True(ChatTryout.MayOpen(s.Url)));
        Assert.Equal(ChatTryout.Sites.Count, ChatTryout.Sites.Select(s => s.Name).Distinct().Count());
        Assert.Equal("Google Chat", ChatTryout.Sites[2].ToString());
    }

    [Theory]
    [InlineData("https://teams.microsoft.com/", true)]
    [InlineData("https://login.microsoftonline.com/common/oauth2/v2.0/authorize?client_id=x", true)]
    [InlineData("https://sso.company.example/adfs/ls", true)]
    [InlineData("about:blank", true)]
    [InlineData("http://teams.microsoft.com/", false)]
    [InlineData("msteams://teams.microsoft.com/l/chat/0/0", false)]
    [InlineData("file:///C:/Users/me/secret.txt", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,<b>x</b>", false)]
    [InlineData("teams.microsoft.com", false)]
    [InlineData("https://", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_https_and_the_empty_page_may_open(string? uri, bool may) => Assert.Equal(may, ChatTryout.MayOpen(uri));

    [Theory]
    [InlineData("https://Teams.Microsoft.com/v2/?x=1#frag", "teams.microsoft.com")]
    [InlineData("http://example.org/a", "example.org")]
    [InlineData("about:blank", "")]
    [InlineData("msteams://x/y", "")]
    [InlineData("not an address", "")]
    [InlineData(null, "")]
    public void The_site_name_is_the_host_and_nothing_else(string? uri, string host) => Assert.Equal(host, ChatTryout.Host(uri));

    [Theory]
    [InlineData("(3) Chat | Microsoft Teams", 3)]
    [InlineData("Chat (12) - Google Chat", 12)]
    [InlineData("(99+) Chat | Microsoft Teams", 99)]
    [InlineData("Inbox (1) and more (7)", 1)]
    public void The_first_number_in_brackets_is_the_unread_count(string title, int unread) => Assert.Equal(unread, ChatTryout.UnreadFromTitle(title));

    [Theory]
    [InlineData("Chat | Microsoft Teams")]
    [InlineData("(0) Chat")]
    [InlineData("Budget (2026) review")]      // four digits: a year, not a count
    [InlineData("Plan (draft)")]
    [InlineData("3 new messages")]            // no brackets
    [InlineData("")]
    [InlineData(null)]
    [InlineData("https://login.example.com/authorize?state=(7)")]
    public void A_title_without_a_count_reads_as_no_unread_chats(string? title) => Assert.Null(ChatTryout.UnreadFromTitle(title));

    [Theory]
    [InlineData("  Chat | Microsoft Teams  ", "Chat | Microsoft Teams")]
    [InlineData("https://login.microsoftonline.com/common/oauth2/authorize?client_id=abc&state=secret", "")]
    [InlineData("login.microsoftonline.com/common/oauth2/authorize?client_id=abc", "")]
    [InlineData("accounts.google.com/signin/v2?continue=x%2Fy", "")]
    [InlineData("Sign in - see https://example.org/help", "")]
    [InlineData("about:blank", "")]
    [InlineData("Teams", "Teams")]
    [InlineData("Q&A", "Q&A")]
    [InlineData("Sales / Finance", "Sales / Finance")]
    [InlineData(null, "")]
    public void A_title_that_looks_like_an_address_is_no_title(string? title, string clean) => Assert.Equal(clean, ChatTryout.CleanTitle(title));

    [Fact]
    public void A_long_title_is_cut()
    {
        var clean = ChatTryout.CleanTitle(new string('a', 150) + " " + new string('b', 150));
        Assert.Equal(201, clean.Length);
        Assert.EndsWith("…", clean);
    }

    [Theory]
    [InlineData("meera@company.com", "https://teams.microsoft.com/l/chat/0/0?users=meera%40company.com")]
    [InlineData("  first.last+tag@sub.company.co.in ", "https://teams.microsoft.com/l/chat/0/0?users=first.last%2Btag%40sub.company.co.in")]
    public void Teams_chat_link_takes_one_address(string address, string link)
    {
        Assert.Equal(link, ChatTryout.TeamsChatLink(address));
        Assert.True(ChatTryout.MayOpen(link));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("meera")]
    [InlineData("meera@company")]
    [InlineData("meera@company.")]
    [InlineData("a@b.com, c@d.com")]
    [InlineData("a@b.com;c@d.com")]
    [InlineData("a b@c.com")]
    [InlineData("Meera <meera@company.com>")]
    [InlineData("a@b@c.com")]
    [InlineData("a@b.com&topicName=x")]   // nothing can be added to the link through the address: & is escaped, so this is one odd address
    public void Teams_chat_link_refuses_what_is_not_one_address(string? address)
    {
        var link = ChatTryout.TeamsChatLink(address);
        if (address == "a@b.com&topicName=x")
        {
            Assert.Equal("https://teams.microsoft.com/l/chat/0/0?users=a%40b.com%26topicName%3Dx", link);
            return;
        }
        Assert.Null(link);
    }

    [Fact]
    public void A_very_long_address_is_refused() => Assert.Null(ChatTryout.TeamsChatLink(new string('a', 250) + "@b.com"));

    [Fact]
    public void The_three_lines_under_the_buttons()
    {
        Assert.Equal("Site: teams.microsoft.com", ChatTryout.SiteLine("https://teams.microsoft.com/v2/"));
        Assert.Equal("Site: (no site open)", ChatTryout.SiteLine("about:blank"));
        Assert.Equal("Title: (3) Chat | Microsoft Teams", ChatTryout.TitleLine(" (3) Chat | Microsoft Teams "));
        Assert.Equal("Title: (no title yet)", ChatTryout.TitleLine("https://login.example.com/a?b=c"));
        Assert.Equal("Unread chats read from the title: 3", ChatTryout.UnreadLine("(3) Chat | Microsoft Teams"));
        Assert.Equal("Unread chats read from the title: none (the title carries no number in brackets)", ChatTryout.UnreadLine("Chat"));
    }

    [Theory]
    [InlineData("Microphone", "the microphone")]
    [InlineData("Camera", "the camera")]
    [InlineData("Notifications", "leave to show alerts")]
    [InlineData("Geolocation", "your location")]
    [InlineData("SomethingNew", "a permission (SomethingNew)")]
    [InlineData("UnknownPermission", "a permission")]
    [InlineData(null, "a permission")]
    public void What_a_page_asks_for_is_named_in_plain_words(string? kind, string words) => Assert.Equal(words, ChatTryout.PermissionName(kind));

    [Fact]
    public void The_notes_hold_site_names_and_titles_and_never_the_rest_of_an_address()
    {
        var at = new DateTimeOffset(2027, 1, 1, 12, 1, 7, TimeSpan.FromHours(5.5));
        var notes = new ChatTryoutNotes();
        notes.Add("Opened " + ChatTryout.Sites[0].Name, at);
        notes.Going("https://login.microsoftonline.com/common/oauth2/v2.0/authorize?client_id=abc&state=SECRET-STATE");
        notes.Loaded("https://login.microsoftonline.com/common/reprocess?ctx=SECRET-CTX", true, "Unknown", 200);
        notes.Loaded("https://teams.microsoft.com/v2/", false, "ConnectionAborted", 0);
        notes.Loaded("https://accounts.google.com/signin/rejected?rrk=SECRET-RRK", true, "Unknown", 403);
        notes.Titled("https://login.microsoftonline.com/common/oauth2/authorize?code=SECRET-CODE");
        notes.Titled("(2) Chat | Microsoft Teams");
        notes.Refused("msteams://teams.microsoft.com/l/chat/0/0?users=SECRET-USER");
        notes.Refused("http://plain.example.org/path?token=SECRET-TOKEN");
        notes.NewWindow("https://login.live.com/oauth20_authorize.srf?nonce=SECRET-NONCE", true);
        notes.NewWindow("about:blank", false);
        notes.Permission("Notifications");
        notes.OtherApp();
        notes.Download();
        notes.PaneWidth(true);
        notes.PaneWidth(false);
        notes.ChatLink();
        notes.Failed("RenderProcessExited");
        notes.Cleared();

        var text = notes.Text("29.1.0", "131.0.2903.86");
        Assert.StartsWith("Magpie chat try-out (design CH1), notes\nMagpie 29.1.0 · WebView2 131.0.2903.86\n", text);
        Assert.Contains("12:01:07  Opened Teams (work or school account)", text);
        Assert.Contains("Going to login.microsoftonline.com\n", text);
        Assert.Contains("login.microsoftonline.com: the page loaded\n", text);
        Assert.Contains("teams.microsoft.com: the page did not load (ConnectionAborted)", text);
        Assert.Contains("accounts.google.com: the page loaded (the site answered 403)", text);
        Assert.Contains("Title: \"(2) Chat | Microsoft Teams\" · unread chats read from it: 2", text);
        Assert.Contains("Refused an address that is not https\n", text);
        Assert.Contains("Refused an address that is not https (plain.example.org)", text);
        Assert.Contains("The page asked for a new window (login.live.com): opened in this window instead", text);
        Assert.Contains("The page asked for a new window: refused", text);
        Assert.Contains("The page asked for leave to show alerts: refused", text);
        Assert.Contains("The page asked to open another app: refused", text);
        Assert.Contains("The page started a download: stopped (the try-out saves no files)", text);
        Assert.Contains("Shown at the pane's width (330)", text);
        Assert.Contains("Shown at the window's full width", text);
        Assert.Contains("Asked Teams for a chat with one address", text);
        Assert.Contains("The web part stopped (RenderProcessExited)", text);
        Assert.Contains("Signed out and cleared what the try-out stored", text);
        Assert.DoesNotContain("SECRET", text);
        Assert.DoesNotContain("authorize", text);
        Assert.DoesNotContain("?", text.Replace("WebView2 ?", ""));
        Assert.Equal(18, notes.Lines.Count);   // the address-like title left no line
    }

    [Fact]
    public void The_notes_skip_repeats_keep_one_line_each_and_stay_short()
    {
        var notes = new ChatTryoutNotes();
        notes.Going("https://teams.microsoft.com/a");
        notes.Going("https://teams.microsoft.com/b");     // the same site again: one line
        notes.Add("  two\r\nlines\tand a tab  ");
        notes.Add("");
        notes.Add(new string('x', 400));
        Assert.Equal(3, notes.Lines.Count);
        Assert.EndsWith("two  lines and a tab", notes.Lines[1]);
        Assert.EndsWith("…", notes.Lines[2]);
        Assert.True(notes.Lines[2].Length <= 10 + 301);

        for (var i = 0; i < ChatTryoutNotes.MaxLines + 50; i++) notes.Add("line " + i);
        Assert.Equal(ChatTryoutNotes.MaxLines, notes.Lines.Count);
        Assert.EndsWith("line " + (ChatTryoutNotes.MaxLines + 49), notes.Lines[^1]);

        Assert.Contains("(nothing noted yet)", new ChatTryoutNotes().Text("", ""));
        Assert.Contains("Magpie ? · WebView2 ?", new ChatTryoutNotes().Text("", ""));
    }

    [Fact]
    public void The_words_say_what_the_tryout_is_and_what_it_never_does()
    {
        Assert.Equal(7, ChatTryout.Steps.Count);
        Assert.Contains("not built", ChatTryout.Intro);
        Assert.Contains("does not read, store or send your chat messages", ChatTryout.Intro);
        Assert.Contains("Ctrl+K", ChatTryout.Steps[2]);
        Assert.Equal(330, ChatTryout.PaneWidth);
        Assert.Contains("330", ChatTryout.PaneWidthLabel);
        Assert.Equal("ChatTryout", ChatTryout.FolderName);
        Assert.Equal("Sign out of chat and clear what it stored", ChatTryout.Clear);   // the words of the design (CH1, 5.2 row 5)
    }

    // Found in review: a number written with the digits of another script is matched by "\d" but not read as a
    // number, so the title stopped the window with an error. Such a title now simply carries no number Magpie reads.
    [Theory]
    [InlineData("Chat (٣)")]
    [InlineData("(١٢) Chat | Example")]
    [InlineData("Chat (३)")]
    [InlineData("Chat (３)")]
    public void A_number_in_another_script_is_no_number_and_never_an_error(string title)
    {
        Assert.Null(ChatTryout.UnreadFromTitle(title));
        Assert.StartsWith("Unread chats read from the title: none", ChatTryout.UnreadLine(title));
        var notes = new ChatTryoutNotes();
        notes.Titled(title);
        Assert.Single(notes.Lines);
        Assert.Contains(title, notes.Lines[0]);
    }

    [Fact]
    public void A_plain_number_after_one_in_another_script_is_still_read()
    {
        Assert.Equal(5, ChatTryout.UnreadFromTitle("Chat (٣) (5)"));
    }
}
