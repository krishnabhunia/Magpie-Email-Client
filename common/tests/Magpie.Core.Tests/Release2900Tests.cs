using System.Net;
using System.Text;
using Magpie.Core.Feeds;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.Core.Tests;

/// <summary>
/// Design RS1, option A (queue 66): feeds in the sidebar. The reader of the four kinds of feed, the list of feeds and
/// its folders, the items on this PC (what stays, what goes, what never comes back), the polite check, the page of an
/// item and the words.
/// </summary>
public class Release2900Tests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.FromHours(5.5));

    private const string Rss2 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:content="http://purl.org/rss/1.0/modules/content/">
          <channel>
            <title>Morning Brief</title>
            <link>https://brief.example.org/</link>
            <ttl>120</ttl>
            <item>
              <title>Ports reopen after the storm</title>
              <link>/world/ports</link>
              <guid isPermaLink="false">brief-1001</guid>
              <category>World</category>
              <pubDate>Thu, 31 Dec 2026 02:40:00 GMT</pubDate>
              <description>Short words.</description>
              <content:encoded><![CDATA[<p>Ships are moving again.</p><img src="/img/port.jpg"><script>alert(1)</script>]]></content:encoded>
              <enclosure url="https://brief.example.org/audio/ports.mp3" type="audio/mpeg" length="2048"/>
            </item>
            <item>
              <title>Rates &amp; you</title>
              <link>https://brief.example.org/money/rates</link>
              <dc:creator>A. Rao</dc:creator>
              <pubDate>Wed, 30 Dec 2026 18:00:00 +0530</pubDate>
              <description>&lt;p&gt;What changes in January.&lt;/p&gt;</description>
            </item>
          </channel>
        </rss>
        """;

    private const string Atom = """
        <?xml version="1.0" encoding="utf-8"?>
        <feed xmlns="http://www.w3.org/2005/Atom" xml:base="https://blog.example.net/">
          <title>The Workshop</title>
          <link rel="self" href="https://blog.example.net/atom.xml"/>
          <link rel="alternate" type="text/html" href="https://blog.example.net/"/>
          <entry>
            <id>tag:blog.example.net,2026:plane</id>
            <title type="html">Sharpening a &lt;em&gt;plane&lt;/em&gt;</title>
            <link rel="alternate" href="posts/plane"/>
            <updated>2026-12-29T09:15:00Z</updated>
            <author><name>Mira</name></author>
            <content type="xhtml"><div xmlns="http://www.w3.org/1999/xhtml"><p>Start with the <b>back</b>.</p></div></content>
          </entry>
        </feed>
        """;

    private const string Rdf = """
        <?xml version="1.0"?>
        <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns="http://purl.org/rss/1.0/"
                 xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:sy="http://purl.org/rss/1.0/modules/syndication/">
          <channel rdf:about="https://old.example.com/rss">
            <title>Old Site</title>
            <link>https://old.example.com/</link>
            <sy:updatePeriod>daily</sy:updatePeriod>
            <sy:updateFrequency>2</sy:updateFrequency>
          </channel>
          <item rdf:about="https://old.example.com/a">
            <title>First</title>
            <link>https://old.example.com/a</link>
            <dc:date>2026-12-28T10:00:00+00:00</dc:date>
            <description>Plain words here.</description>
          </item>
        </rdf:RDF>
        """;

    private const string JsonFeed = """
        {
          "version": "https://jsonfeed.org/version/1.1",
          "title": "Field Notes",
          "home_page_url": "https://notes.example.io/",
          "items": [
            { "id": "n-7", "url": "https://notes.example.io/7", "title": "Seven", "content_text": "Line one.\nLine two.",
              "date_published": "2026-12-30T08:00:00+05:30", "tags": ["Garden"],
              "attachments": [ { "url": "https://notes.example.io/7.pdf", "mime_type": "application/pdf", "size_in_bytes": 900 } ] },
            { "id": "n-6", "url": "https://notes.example.io/6", "content_html": "<p>No title on this one, only words.</p>" }
          ]
        }
        """;

    // ───────────────────────── reading the four kinds ─────────────────────────

    [Fact]
    public void An_rss_feed_gives_its_name_its_pace_and_its_items_with_whole_addresses()
    {
        var feed = FeedParser.Parse(Rss2, "https://brief.example.org/feed.xml");
        Assert.Equal(FeedKind.Rss2, feed.Kind);
        Assert.Equal("Morning Brief", feed.Title);
        Assert.Equal("https://brief.example.org/", feed.Site);
        Assert.Equal(120, feed.PaceMinutes);
        Assert.Equal(2, feed.Items.Count);

        var first = feed.Items[0];
        Assert.Equal("brief-1001", first.Guid);
        Assert.Equal("Ports reopen after the storm", first.Title);
        Assert.Equal("https://brief.example.org/world/ports", first.Link);   // "/world/ports" made whole
        Assert.Equal("World", first.Section);
        Assert.Contains("Ships are moving again", first.Html);               // the full text wins over the short one
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 2, 40, 0, TimeSpan.Zero), first.Published);
        var file = Assert.Single(first.Files);
        Assert.Equal("ports.mp3", file.Name);
        Assert.Equal(2048, file.Length);

        var second = feed.Items[1];
        Assert.Equal("Rates & you", second.Title);
        Assert.Equal("A. Rao", second.Section);                              // no category: the writer
        Assert.Equal("https://brief.example.org/money/rates", second.Guid);  // no guid: the link
        Assert.Contains("What changes in January", second.Html);
        Assert.Same(first, feed.Newest);
    }

    [Fact]
    public void An_atom_feed_reads_html_titles_xhtml_text_and_addresses_from_its_base()
    {
        var feed = FeedParser.Parse(Atom, "https://blog.example.net/atom.xml");
        Assert.Equal(FeedKind.Atom, feed.Kind);
        Assert.Equal("The Workshop", feed.Title);
        Assert.Equal("https://blog.example.net/", feed.Site);
        var entry = Assert.Single(feed.Items);
        Assert.Equal("Sharpening a plane", entry.Title);
        Assert.Equal("https://blog.example.net/posts/plane", entry.Link);
        Assert.Equal("Mira", entry.Section);
        Assert.Contains("<b>back</b>", entry.Html);
        Assert.Equal(new DateTimeOffset(2026, 12, 29, 9, 15, 0, TimeSpan.Zero), entry.Published);
    }

    [Fact]
    public void An_rss_1_feed_and_a_json_feed_are_read_too()
    {
        var rdf = FeedParser.Parse(Rdf, "https://old.example.com/rss");
        Assert.Equal(FeedKind.Rss1, rdf.Kind);
        Assert.Equal("Old Site", rdf.Title);
        Assert.Equal(720, rdf.PaceMinutes);   // twice a day
        Assert.Equal("First", Assert.Single(rdf.Items).Title);

        var json = FeedParser.Parse(JsonFeed, "https://notes.example.io/feed.json");
        Assert.Equal(FeedKind.Json, json.Kind);
        Assert.Equal("Field Notes", json.Title);
        Assert.Equal(2, json.Items.Count);
        Assert.Equal("Garden", json.Items[0].Section);
        Assert.Contains("Line one.", json.Items[0].Html);
        Assert.Equal("7.pdf", Assert.Single(json.Items[0].Files).Name);
        Assert.StartsWith("No title on this one", json.Items[1].Title);   // a title made from the first words
        Assert.Null(json.Items[1].Published);
    }

    [Fact]
    public void What_is_not_a_feed_is_refused_in_plain_words_and_a_damaged_one_is_read_where_it_can_be()
    {
        Assert.False(FeedParser.LooksLikeFeed("<!DOCTYPE html><html><head><title>A page</title></head><body></body></html>"));
        Assert.True(FeedParser.LooksLikeFeed(Rss2));
        Assert.True(FeedParser.LooksLikeFeed(JsonFeed));
        Assert.Equal(FeedText.NotAFeed, Assert.Throws<FeedFormatException>(() => FeedParser.Parse("<html><body>Hello</body></html>", "https://x.example.com/")).Message);
        Assert.Equal(FeedText.Broken, Assert.Throws<FeedFormatException>(() => FeedParser.Parse("<rss version=\"2.0\"><channel><title>Cut off", "https://x.example.com/")).Message);

        // Names HTML knows and XML does not (&nbsp; &mdash;) are common in feeds: still read.
        var loose = "<rss version=\"2.0\"><channel><title>Caf&eacute;&nbsp;News</title><item><title>One &mdash; two</title><link>https://c.example.com/1</link></item></channel></rss>";
        var feed = FeedParser.Parse(loose, "https://c.example.com/rss");
        Assert.Equal("Café News", feed.Title);
        Assert.Equal("One — two", Assert.Single(feed.Items).Title);
    }

    [Fact]
    public void A_feed_cannot_make_Magpie_read_a_file_of_this_PC_or_another_site()
    {
        var sneaky = """
            <?xml version="1.0"?>
            <!DOCTYPE rss [ <!ENTITY secret SYSTEM "file:///C:/Windows/win.ini"> ]>
            <rss version="2.0"><channel><title>T</title><item><title>a&secret;b</title><link>https://s.example.com/1</link></item></channel></rss>
            """;
        try
        {
            var feed = FeedParser.Parse(sneaky, "https://s.example.com/rss");
            Assert.All(feed.Items, i => Assert.DoesNotContain("[", i.Title));   // nothing of a file ever lands in an item
        }
        catch (FeedFormatException) { /* refusing the feed is as good */ }
    }

    [Fact]
    public void Dates_are_read_in_the_shapes_feeds_use_and_a_date_in_the_future_is_not_believed()
    {
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 8, 10, 0, TimeSpan.FromHours(-5)), FeedParser.Date("Thu, 31 Dec 2026 08:10:00 EST"));
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 8, 10, 0, TimeSpan.FromHours(5.5)), FeedParser.Date("2026-12-31T08:10:00+05:30"));
        Assert.NotNull(FeedParser.Date("31 Dec 2026 08:10 +0000"));
        Assert.Null(FeedParser.Date("soon"));
        Assert.Null(FeedParser.Date("Mon, 01 Jan 2068 00:00:00 GMT"));
        Assert.Null(FeedParser.Date("Thu, 01 Jan 1970 00:00:00 GMT"));
    }

    // ───────────────────────── the list of feeds and its folders ─────────────────────────

    [Fact]
    public void A_typed_address_is_tidied_and_two_spellings_of_one_feed_are_the_same_feed()
    {
        Assert.Equal("https://example.org/", FeedBook.TidyAddress(" example.org "));
        Assert.Equal("https://example.org/feed", FeedBook.TidyAddress("feed://example.org/feed"));
        Assert.Equal("http://example.org/rss", FeedBook.TidyAddress("feed:http://example.org/rss"));
        Assert.Null(FeedBook.TidyAddress("news"));
        Assert.Null(FeedBook.TidyAddress("ftp://example.org/x"));
        Assert.Null(FeedBook.TidyAddress("two words"));
        Assert.Equal(FeedBook.Key("https://www.example.org/feed/"), FeedBook.Key("http://example.org/feed"));
        Assert.NotEqual(FeedBook.Key("https://example.org/feed?a=1"), FeedBook.Key("https://example.org/feed?a=2"));
    }

    [Fact]
    public void The_first_feed_switches_the_sidebar_section_on_and_a_feed_is_never_added_twice()
    {
        var s = new FeedSettings { CheckMinutes = 180, KeepDays = 90 };
        Assert.False(s.ShowInSidebar);
        var feed = FeedBook.Add(s, FeedBook.NewFeed(s, "https://brief.example.org/feed.xml", "Morning Brief"), out var problem);
        Assert.NotNull(feed);
        Assert.Equal("", problem);
        Assert.True(s.ShowInSidebar);
        Assert.Equal(180, feed!.CheckMinutes);   // the starting choices of Settings → Feeds
        Assert.Equal(90, feed.KeepDays);

        Assert.Null(FeedBook.Add(s, FeedBook.NewFeed(s, "http://www.brief.example.org/feed.xml/", "Again"), out problem));
        Assert.Equal(FeedText.AlreadyThere, problem);
        Assert.Null(FeedBook.Add(s, FeedBook.NewFeed(s, "not an address", "X"), out problem));
        Assert.Equal(FeedText.NotWeb, problem);
        Assert.Single(s.List);

        // A feed without a name gets its site's.
        Assert.Equal("blog.example.net", FeedBook.NewFeed(s, "https://www.blog.example.net/atom.xml", " ").Name);
    }

    [Fact]
    public void Folders_are_one_level_deep_and_removing_one_keeps_its_feeds()
    {
        var s = new FeedSettings();
        var a = FeedBook.Add(s, FeedBook.NewFeed(s, "https://a.example.com/rss", "Alpha"), out _)!;
        var b = FeedBook.Add(s, FeedBook.NewFeed(s, "https://b.example.com/rss", "Beta"), out _)!;
        var c = FeedBook.Add(s, FeedBook.NewFeed(s, "https://c.example.com/rss", "Gamma"), out _)!;
        Assert.True(FeedBook.AddFolder(s, "News"));
        Assert.False(FeedBook.AddFolder(s, "news"));
        Assert.Equal(FeedText.FolderExists, FeedBook.FolderProblem(s, " NEWS "));
        Assert.Equal(FeedText.NameNeeded, FeedBook.FolderProblem(s, "  "));
        FeedBook.Move(s, a.Id, "News");
        FeedBook.Move(s, c.Id, "Tech");   // a folder that is new is made

        var lines = FeedBook.Lines(s);
        Assert.Equal(new[] { "News", "Alpha", "Tech", "Gamma", "Beta" }, lines.Select(l => l.IsFolder ? l.Folder : l.Feed!.Name));
        Assert.Equal(new[] { 0, 1, 0, 1, 0 }, lines.Select(l => l.Depth));

        Assert.True(FeedBook.RenameFolder(s, "News", "World"));
        Assert.Equal("World", a.Folder);
        Assert.False(FeedBook.RenameFolder(s, "World", "Tech"));
        Assert.True(FeedBook.RemoveFolder(s, "World"));
        Assert.Equal("", a.Folder);
        Assert.Equal(3, s.List.Count);

        // The order among the feeds of one folder.
        Assert.True(FeedBook.Step(s, b.Id, -1));
        Assert.Equal(new[] { "Beta", "Alpha" }, FeedBook.In(s, "").Select(f => f.Name));
        Assert.False(FeedBook.Step(s, b.Id, -1));
    }

    [Fact]
    public void Old_settings_load_and_a_damaged_list_of_feeds_is_put_right()
    {
        var s = new FeedSettings
        {
            CheckMinutes = 7, KeepDays = -3, Pictures = (FeedPictures)9,
            List = { new Feed { Id = "same", Url = " https://a.example.com/rss ", Name = "", Folder = "Tech", CheckMinutes = 11 },
                     new Feed { Id = "same", Url = "https://b.example.com/rss", Name = "B", KeepDays = 5 },
                     new Feed { Url = "  " } },
            Folders = { "News", "news", " " },
        };
        s.Normalise();
        Assert.Equal(60, s.CheckMinutes);
        Assert.Equal(30, s.KeepDays);
        Assert.Equal(FeedPictures.Default, s.Pictures);
        Assert.Equal(2, s.List.Count);
        Assert.NotEqual(s.List[0].Id, s.List[1].Id);
        Assert.Equal("a.example.com", s.List[0].Name);
        Assert.Equal(60, s.List[0].CheckMinutes);
        Assert.Equal(30, s.List[1].KeepDays);
        Assert.Equal(new[] { "News", "Tech" }, s.Folders);

        // settings.json from a version before feeds: the block is simply not there.
        using var dir = new TempDir();
        File.WriteAllText(dir.File("settings.json"), "{ \"Accounts\": [] }");
        var loaded = new SettingsStore(dir.File("settings.json")).Load();
        Assert.NotNull(loaded.Feeds);
        Assert.Empty(loaded.Feeds.List);
        Assert.False(loaded.Feeds.ShowInSidebar);
        Assert.True(loaded.Sidebar.FeedsOpen);
        Assert.Empty(loaded.Sidebar.ClosedFeedFolders);
    }

    [Fact]
    public void The_list_of_feeds_goes_out_and_comes_back_as_the_file_other_readers_use()
    {
        var s = new FeedSettings();
        var a = FeedBook.Add(s, FeedBook.NewFeed(s, "https://a.example.com/rss", "Alpha & Co", "https://a.example.com/"), out _)!;
        FeedBook.Add(s, FeedBook.NewFeed(s, "https://b.example.com/rss", "Beta"), out _);
        FeedBook.Move(s, a.Id, "News");
        var file = FeedBook.ToOpml(s, Now);
        Assert.Contains("<opml version=\"2.0\">", file);
        Assert.Contains("xmlUrl=\"https://a.example.com/rss\"", file);
        Assert.Contains("Alpha &amp; Co", file);

        var other = new FeedSettings { CheckMinutes = 30 };
        FeedBook.Add(other, FeedBook.NewFeed(other, "https://b.example.com/rss", "Mine already"), out _);
        var (added, already) = FeedBook.BringIn(other, FeedBook.FromOpml(file, other));
        Assert.Equal("Alpha & Co", Assert.Single(added).Name);
        Assert.Equal(1, already);
        Assert.Equal("News", added[0].Folder);
        Assert.Contains("News", other.Folders);
        Assert.Equal(30, added[0].CheckMinutes);
        Assert.Equal("1 feed added; 1 was already here.", FeedText.BroughtIn(added.Count, already));

        // A folder inside a folder becomes the outer one.
        var nested = "<opml version=\"1.0\"><body><outline text=\"Outer\"><outline text=\"Inner\"><outline text=\"Deep\" xmlUrl=\"https://d.example.com/rss\"/></outline></outline></body></opml>";
        Assert.Equal("Outer", Assert.Single(FeedBook.FromOpml(nested, new FeedSettings())).Folder);
        Assert.Equal(FeedText.NotAList, Assert.Throws<FeedFormatException>(() => FeedBook.FromOpml("<html/>", s)).Message);
        Assert.Equal(FeedText.NotAList, Assert.Throws<FeedFormatException>(() => FeedBook.FromOpml("not a file", s)).Message);
    }

    // ───────────────────────── the items on this PC ─────────────────────────

    private static FeedEntry Entry(string guid, string title, DateTimeOffset? when, string html = "<p>Words of the item.</p>") =>
        new() { Guid = guid, Title = title, Link = "https://x.example.com/" + guid, Section = "World", Html = html, Published = when };

    [Fact]
    public void New_items_come_in_unread_and_an_item_older_than_the_keep_limit_never_does()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        var entries = new[]
        {
            Entry("a", "Today", Now.AddHours(-2)),
            Entry("b", "Last week", Now.AddDays(-6)),
            Entry("c", "Too old", Now.AddDays(-40)),
            Entry("d", "No date", null),
        };
        Assert.Equal(3, store.AddFeedItems("f1", entries, Now, keepDays: 30));
        var list = store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" } });
        Assert.Equal(new[] { "No date", "Today", "Last week" }, list.Select(i => i.Title));   // an item without a date counts from when it was first seen
        Assert.All(list, i => Assert.False(i.IsRead));
        Assert.False(list[0].Dated);
        Assert.Equal("Words of the item.", list[1].Preview);
        Assert.Equal("", list[1].Html);                                   // a list carries no text
        Assert.Contains("Words of the item", store.GetFeedItem(list[1].Id)!.Html);
        Assert.Equal(3, store.FeedUnreadCounts()["f1"]);

        // The same check again brings nothing new, and keeps what was read and pinned.
        store.SetFeedItemsRead(new[] { list[1].Id }, true);
        store.SetFeedItemsPinned(new[] { list[2].Id }, true);
        Assert.Equal(0, store.AddFeedItems("f1", entries, Now.AddHours(1), 30));
        list = store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" } });
        Assert.True(list.Single(i => i.Title == "Today").IsRead);
        Assert.True(list.Single(i => i.Title == "Last week").IsPinned);
        Assert.Equal((1, 1), store.PinnedFeedItemCounts());

        // The feed corrects a title: the item takes the new words and stays read.
        entries[0].Title = "Today, corrected";
        Assert.Equal(0, store.AddFeedItems("f1", entries, Now.AddHours(2), 30));
        var corrected = store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" } }).Single(i => i.Guid == "a");
        Assert.Equal("Today, corrected", corrected.Title);
        Assert.True(corrected.IsRead);

        // "Keep always" lets the old one in.
        Assert.Equal(1, store.AddFeedItems("f2", new[] { Entry("c", "Too old", Now.AddDays(-400)) }, Now, keepDays: 0));
    }

    [Fact]
    public void A_removed_item_never_returns_and_Undo_brings_it_back_only_for_a_while()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        var entries = new[] { Entry("a", "One", Now.AddHours(-3)), Entry("b", "Two", Now.AddHours(-2)), Entry("c", "Three", Now.AddHours(-1)) };
        store.AddFeedItems("f1", entries, Now, 30);
        var ids = store.ListFeedItems(new FeedQuery()).ToDictionary(i => i.Guid, i => i.Id);

        store.RemoveFeedItems(new[] { ids["a"], ids["b"] }, Now);
        Assert.Equal("Three", Assert.Single(store.ListFeedItems(new FeedQuery())).Title);
        Assert.Null(store.GetFeedItem(ids["a"]));
        Assert.Equal(1, store.FeedUnreadCounts()["f1"]);

        Assert.Equal(1, store.RestoreFeedItems(new[] { ids["a"] }));      // Undo
        Assert.Equal(2, store.ListFeedItems(new FeedQuery()).Count);

        Assert.Equal(0, store.AddFeedItems("f1", entries, Now.AddMinutes(30), 30));   // the feed still lists "Two": it stays away
        store.CleanFeedItems("f1", 30, Now.AddMinutes(31), TimeSpan.FromMinutes(2));
        Assert.Equal(0, store.RestoreFeedItems(new[] { ids["b"] }));     // too late for Undo
        Assert.Equal(0, store.AddFeedItems("f1", entries, Now.AddHours(2), 30));
        Assert.DoesNotContain(store.ListFeedItems(new FeedQuery()), i => i.Guid == "b");
        Assert.Empty(store.ListFeedItems(new FeedQuery { Search = "Two" }));

        // Once the feed stops listing it the mark is dropped; if the feed lists it again one day, it is a new item.
        store.AddFeedItems("f1", new[] { entries[2] }, Now.AddHours(3), 30);
        Assert.Equal(1, store.AddFeedItems("f1", new[] { entries[1], entries[2] }, Now.AddHours(4), 30));
    }

    [Fact]
    public void The_clean_up_takes_old_items_but_never_a_pinned_one()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        var entries = new[] { Entry("new", "New", Now.AddDays(-1)), Entry("old", "Old", Now.AddDays(-6)), Entry("kept", "Old but pinned", Now.AddDays(-6)), Entry("nd", "No date", null) };
        store.AddFeedItems("f1", entries, Now, keepDays: 7);
        var ids = store.ListFeedItems(new FeedQuery()).ToDictionary(i => i.Guid, i => i.Id);
        store.SetFeedItemsPinned(new[] { ids["kept"] }, true);

        var later = Now.AddDays(3);   // "old" and "kept" are 9 days old now
        Assert.Equal(1, store.CleanFeedItems("f1", keepDays: 7, later));
        Assert.Equal(new[] { "kept", "nd", "new" }, store.ListFeedItems(new FeedQuery()).Select(i => i.Guid).OrderBy(g => g));
        Assert.Equal(0, store.CleanFeedItems("f1", keepDays: 0, later.AddDays(300)));   // keep always

        // The feed still lists the old one: it does not come back (it is older than the limit).
        Assert.Equal(0, store.AddFeedItems("f1", entries, later, 7));

        // An item without a date counts from the day it was first seen, and cannot be handed in again as new.
        var muchLater = Now.AddDays(9);
        Assert.Equal(2, store.CleanFeedItems("f1", 7, muchLater));   // "new" (10 days) and "nd" (9 days since first seen)
        Assert.Equal(0, store.AddFeedItems("f1", new[] { entries[3] }, muchLater, 7));
        Assert.Equal("kept", Assert.Single(store.ListFeedItems(new FeedQuery())).Guid);
    }

    [Fact]
    public void A_feed_view_lists_unread_pinned_and_searched_items_and_marks_them_read()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        store.AddFeedItems("f1", new[] { Entry("a", "Harbour traffic", Now.AddHours(-5), "<p>Cranes and <b>containers</b>.</p>"), Entry("b", "Rates", Now.AddHours(-1)) }, Now, 30);
        store.AddFeedItems("f2", new[] { Entry("a", "Garden notes", Now.AddHours(-3), "<p>Tomatoes in the harbour town.</p>") }, Now, 30);

        Assert.Equal(new[] { "Rates", "Garden notes", "Harbour traffic" }, store.ListFeedItems(new FeedQuery()).Select(i => i.Title));
        Assert.Equal(new[] { "Garden notes" }, store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f2" } }).Select(i => i.Title));
        Assert.Empty(store.ListFeedItems(new FeedQuery { FeedIds = Array.Empty<string>() }));
        Assert.Equal(2, store.ListFeedItems(new FeedQuery { Search = "harbour" }).Count);            // title and text, every feed
        Assert.Equal("Harbour traffic", Assert.Single(store.ListFeedItems(new FeedQuery { Search = "contain", FeedIds = new[] { "f1" } })).Title);
        Assert.Empty(store.ListFeedItems(new FeedQuery { Search = "\"" }));
        Assert.Single(store.ListFeedItems(new FeedQuery { Limit = 1 }));

        // "Mark older items as read": only what is before the picked item.
        Assert.Equal(1, store.MarkFeedsRead(new[] { "f1" }, olderThan: Now.AddHours(-2)));
        Assert.Equal(new[] { "Rates", "Garden notes" }, store.ListFeedItems(new FeedQuery { UnreadOnly = true }).Select(i => i.Title));
        Assert.Equal(1, store.MarkFeedsRead(new[] { "f1" }));
        Assert.False(store.FeedUnreadCounts().ContainsKey("f1"));
        Assert.Equal(1, store.MarkFeedsRead(null));   // "Mark everything as read"
        Assert.Empty(store.FeedUnreadCounts());

        // A feed that is removed takes its items along; feeds no longer in the list are cleared out.
        store.SaveFeedState(new FeedState { FeedId = "f1", Etag = "\"v1\"", Failures = 2, Error = "x", LastCheck = Now });
        store.DeleteFeedsExcept(new HashSet<string> { "f2" });
        Assert.Equal("Garden notes", Assert.Single(store.ListFeedItems(new FeedQuery())).Title);
        Assert.Empty(store.FeedStates());
        Assert.Empty(store.ListFeedItems(new FeedQuery { Search = "cranes" }));
    }

    // ───────────────────────── checking ─────────────────────────

    /// <summary>A site for the tests: answers the feed, or "nothing changed" when asked with its own mark.</summary>
    private sealed class Site
    {
        public FakeHttp Http { get; } = new();
        public Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> Pages { get; } = new();
        public Site() => Http.Respond = (req, _) =>
            Pages.TryGetValue(req.RequestUri!.AbsoluteUri, out var page) ? page(req) : new HttpResponseMessage(HttpStatusCode.NotFound);

        public static HttpResponseMessage Feed(HttpRequestMessage req, string text, string etag = "", string type = "application/rss+xml")
        {
            if (etag.Length > 0 && req.Headers.TryGetValues("If-None-Match", out var marks) && marks.Contains(etag))
                return new HttpResponseMessage(HttpStatusCode.NotModified);
            var res = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, type) };
            if (etag.Length > 0) res.Headers.TryAddWithoutValidation("ETag", etag);
            return res;
        }
    }

    private sealed class Clock { public DateTimeOffset Now = Release2900Tests.Now; }

    private static (FeedService service, MailStore store, FeedSettings book, Site site, Clock clock) NewService(TempDir dir, Func<bool>? online = null)
    {
        var store = new MailStore(dir.File("mail.db"));
        var book = new FeedSettings();
        var site = new Site();
        var clock = new Clock();
        var service = new FeedService(store, new FeedClient(FeedClient.NewHttp(site.Http)), () => book, () => { }, online ?? (() => true), () => clock.Now);
        return (service, store, book, site, clock);
    }

    [Fact]
    public async Task A_check_asks_whether_anything_is_new_and_an_unchanged_feed_costs_almost_nothing()
    {
        using var dir = new TempDir();
        var (service, store, book, site, clock) = NewService(dir);
        const string url = "https://brief.example.org/feed.xml";
        site.Pages[url] = req => Site.Feed(req, Rss2, "\"v1\"");
        var feed = FeedBook.Add(book, FeedBook.NewFeed(book, url, "Morning Brief"), out _)!;
        var alerts = new List<int>();
        service.NewItems += (_, n) => alerts.Add(n);
        feed.Notify = true;

        Assert.Equal(2, await service.RunAsync());
        var state = store.GetFeedState(feed.Id);
        Assert.Equal("\"v1\"", state.Etag);
        Assert.Equal(120, state.PaceMinutes);
        Assert.Equal(0, state.Failures);
        Assert.Empty(alerts);                                  // never an alert for a feed's first check
        Assert.DoesNotContain(site.Http.Requests[0].req.Headers, h => h.Key is "Cookie" or "Authorization");

        // Not due yet: nothing is asked. The feed says "every 2 hours", so 1 hour (its line's pace) is too soon.
        clock.Now = Now.AddMinutes(61);
        Assert.Equal(0, await service.RunAsync());
        Assert.Single(site.Http.Requests);
        // Nor does "Check now" beat the pace the feed itself names.
        Assert.Equal(0, await service.RunAsync(everything: true));
        Assert.Single(site.Http.Requests);

        clock.Now = Now.AddMinutes(121);
        Assert.Equal(0, await service.RunAsync());
        Assert.Equal(2, site.Http.Requests.Count);
        Assert.Equal("\"v1\"", site.Http.Requests[1].req.Headers.GetValues("If-None-Match").Single());
        Assert.Equal(clock.Now, store.GetFeedState(feed.Id).LastOk);

        // A new item arrives: one alert, for the one item.
        var at = Rss2.IndexOf("<item>", StringComparison.Ordinal);
        var more = Rss2[..at] + "<item><title>Fresh</title><link>https://brief.example.org/fresh</link><guid>fresh-1</guid><pubDate>Thu, 31 Dec 2026 08:00:00 GMT</pubDate></item>" + Rss2[at..];
        site.Pages[url] = req => Site.Feed(req, more, "\"v2\"");
        clock.Now = Now.AddMinutes(250);
        Assert.Equal(1, await service.RunAsync());
        Assert.Equal(1, Assert.Single(alerts));
        Assert.Contains(store.ListFeedItems(new FeedQuery()), i => i.Title == "Fresh");
    }

    [Fact]
    public async Task Five_failed_checks_mark_a_feed_and_slow_it_to_once_a_day_until_it_works_again()
    {
        using var dir = new TempDir();
        var (service, store, book, site, clock) = NewService(dir);
        const string url = "https://gone.example.org/rss";
        var feed = FeedBook.Add(book, FeedBook.NewFeed(book, url, "Gone"), out _)!;
        feed.CheckMinutes = 15;

        for (var i = 1; i <= FeedService.FailuresBeforeMark; i++)
        {
            await service.RunAsync();
            Assert.Equal(i, store.GetFeedState(feed.Id).Failures);
            clock.Now = clock.Now.AddMinutes(15);
        }
        var state = store.GetFeedState(feed.Id);
        Assert.True(FeedService.IsFailing(state));
        Assert.Equal(FeedText.NotFound, state.Error);
        Assert.Contains("5 times in a row", FeedText.FailingTip(state.Error, state.Failures));
        Assert.Equal(FeedService.FailingPace, FeedService.Pace(feed, state));
        var asked = site.Http.Requests.Count;
        clock.Now = clock.Now.AddHours(5);
        await service.RunAsync();
        Assert.Equal(asked, site.Http.Requests.Count);          // once a day now

        site.Pages[url] = req => Site.Feed(req, Rss2);
        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(2, await service.RunAsync());
        state = store.GetFeedState(feed.Id);
        Assert.Equal(0, state.Failures);
        Assert.Equal("", state.Error);
        Assert.False(FeedService.IsFailing(state));
    }

    [Fact]
    public async Task Without_a_connection_a_round_is_skipped_and_leaves_no_mark()
    {
        using var dir = new TempDir();
        var online = true;
        var (service, store, book, site, clock) = NewService(dir, () => online);
        var a = FeedBook.Add(book, FeedBook.NewFeed(book, "https://a.example.org/rss", "A"), out _)!;
        var b = FeedBook.Add(book, FeedBook.NewFeed(book, "https://b.example.org/rss", "B"), out _)!;

        online = false;
        Assert.Equal(0, await service.RunAsync());
        Assert.Empty(site.Http.Requests);
        Assert.Null(store.GetFeedState(a.Id).LastCheck);

        // Windows says "connected", but no site can be reached: still this PC's connection, not the feeds.
        online = true;
        site.Http.Respond = (_, _) => throw new HttpRequestException("No such host is known.");
        Assert.Equal(0, await service.RunAsync());
        Assert.Equal(0, store.GetFeedState(a.Id).Failures);
        Assert.Equal(0, store.GetFeedState(b.Id).Failures);

        // One site answers, the other cannot be reached: that one is a failed check.
        site.Http.Respond = (req, _) => req.RequestUri!.Host == "a.example.org" ? Site.Feed(req, Rss2) : throw new HttpRequestException("refused");
        Assert.Equal(2, await service.RunAsync());
        Assert.Equal(0, store.GetFeedState(a.Id).Failures);
        Assert.Equal(1, store.GetFeedState(b.Id).Failures);
        Assert.Equal(FeedText.NoAnswer, store.GetFeedState(b.Id).Error);
    }

    [Fact]
    public async Task What_a_site_answers_is_told_in_plain_words_and_its_asked_wait_is_kept()
    {
        Assert.Equal(FeedText.NeedsSignIn, FeedClient.ProblemFor(401));
        Assert.Equal(FeedText.Refused, FeedClient.ProblemFor(403));
        Assert.Equal(FeedText.NotFound, FeedClient.ProblemFor(410));
        Assert.Equal(FeedText.TooOften, FeedClient.ProblemFor(429));
        Assert.Equal("The site answered with an error (503).", FeedClient.ProblemFor(503));

        using var dir = new TempDir();
        var (service, store, book, site, clock) = NewService(dir);
        const string url = "https://busy.example.org/rss";
        var feed = FeedBook.Add(book, FeedBook.NewFeed(book, url, "Busy"), out _)!;
        feed.CheckMinutes = 15;
        site.Pages[url] = _ =>
        {
            var res = new HttpResponseMessage((HttpStatusCode)429);
            res.Headers.TryAddWithoutValidation("Retry-After", "7200");
            return res;
        };
        await service.RunAsync();
        var state = store.GetFeedState(feed.Id);
        Assert.Equal(FeedText.TooOften, state.Error);
        Assert.Equal(clock.Now.AddHours(2), state.NotBefore);
        clock.Now = clock.Now.AddMinutes(90);
        await service.RunAsync(everything: true);              // not even "Check now" asks before the wait is over
        Assert.Single(site.Http.Requests);

        // A page that is not a feed, and a feed behind a sign-in.
        var client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://locked.example.org/rss"] = _ => new HttpResponseMessage(HttpStatusCode.Unauthorized);
        var locked = await client.GetAsync("https://locked.example.org/rss");
        Assert.Equal(FeedFetch.Failed, locked.Outcome);
        Assert.Equal(FeedText.NeedsSignIn, locked.Problem);
        Assert.Equal(FeedText.NotWeb, (await client.GetAsync("file:///C:/feed.xml")).Problem);

        // The text of a feed in an older letter set is read with the set the file names.
        var latin = Encoding.Latin1.GetBytes("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?><rss version=\"2.0\"><channel><title>Caf\u00e9</title></channel></rss>");
        Assert.Contains("Café", FeedClient.Decode(latin, null));
        Assert.Contains("Café", FeedClient.Decode(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("Café")).ToArray(), "iso-8859-1"));
    }

    [Fact]
    public async Task Look_finds_the_feeds_a_page_offers_or_reads_the_feed_itself()
    {
        var site = new Site();
        var client = new FeedClient(FeedClient.NewHttp(site.Http));
        const string page = """
            <html><head><title>Brief</title>
              <link rel="stylesheet" href="/site.css">
              <link rel="alternate" type="application/rss+xml" title="All news" href="/feed.xml">
              <link rel="alternate" type="application/atom+xml" title="The blog" href="https://blog.example.net/atom.xml">
              <link rel="alternate" type="application/rss+xml" title="Broken" href="/missing.xml">
              <link rel="alternate" type="text/html" hreflang="de" href="/de/">
            </head><body>Hello</body></html>
            """;
        site.Pages["https://brief.example.org/"] = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(page, Encoding.UTF8, "text/html") };
        site.Pages["https://brief.example.org/feed.xml"] = req => Site.Feed(req, Rss2);
        site.Pages["https://blog.example.net/atom.xml"] = req => Site.Feed(req, Atom, type: "application/atom+xml");

        var look = await FeedFinder.LookAsync(client, "brief.example.org");
        Assert.Equal("", look.Problem);
        Assert.True(look.FromPage);
        Assert.Equal(2, look.Offers.Count);                       // the one that cannot be read is not offered
        Assert.Equal("This page offers 2 feeds", FeedText.Offers(look.Offers.Count));
        Assert.Equal("Morning Brief", look.Offers[0].Name);
        Assert.Equal("https://brief.example.org/feed.xml", look.Offers[0].Url);
        Assert.Equal("Ports reopen after the storm", look.Offers[0].NewestTitle);
        Assert.Equal("The Workshop", look.Offers[1].Name);
        Assert.Equal("Newest: \"Sharpening a plane\" · 1 day ago", FeedText.Newest(look.Offers[1].NewestTitle, look.Offers[1].NewestWhen, Now));

        var direct = await FeedFinder.LookAsync(client, "https://blog.example.net/atom.xml");
        Assert.False(direct.FromPage);
        Assert.Equal("The Workshop", Assert.Single(direct.Offers).Name);

        // A page that names no feed: the usual places are tried.
        site.Pages["https://plain.example.com/"] = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html><body>Hi</body></html>", Encoding.UTF8, "text/html") };
        Assert.Equal(FeedText.NoFeedsOnPage, (await FeedFinder.LookAsync(client, "plain.example.com")).Problem);
        site.Pages["https://plain.example.com/rss.xml"] = req => Site.Feed(req, Rdf);
        Assert.Equal("Old Site", Assert.Single((await FeedFinder.LookAsync(client, "plain.example.com")).Offers).Name);

        Assert.Equal(FeedText.NotWeb, (await FeedFinder.LookAsync(client, "just words")).Problem);
        Assert.Equal(FeedText.NotFound, (await FeedFinder.LookAsync(client, "https://nowhere.example.com/x")).Problem);
    }

    [Fact]
    public void Adding_and_removing_a_feed_through_the_service_tells_the_lists_and_clears_its_items()
    {
        using var dir = new TempDir();
        var (service, store, book, _, _) = NewService(dir);
        var changes = 0;
        service.Changed += () => changes++;
        var feed = service.Add(FeedBook.NewFeed(book, "https://a.example.org/rss", "A"), out var problem);
        Assert.NotNull(feed);
        Assert.Equal("", problem);
        Assert.True(changes > 0);
        Assert.Null(service.Add(FeedBook.NewFeed(book, "https://a.example.org/rss", "A again"), out problem));
        Assert.Equal(FeedText.AlreadyThere, problem);

        store.AddFeedItems(feed!.Id, new[] { Entry("a", "One", Now), Entry("b", "Two", Now) }, Now, 30);
        var ids = service.Items(new FeedQuery()).Select(i => i.Id).ToList();
        service.Pin(ids.Take(1), true);
        service.RemoveItems(ids.Skip(1).ToList());
        Assert.Single(service.Items(new FeedQuery()));
        Assert.Equal(1, service.Restore(ids.Skip(1).ToList()));
        Assert.Equal(2, service.MarkAllRead(new[] { feed.Id }));
        Assert.Equal((1, 0), service.PinnedCounts());

        Assert.True(service.Remove(feed.Id));
        Assert.Empty(book.List);
        Assert.Empty(service.Items(new FeedQuery()));              // pinned ones too
        Assert.False(service.Remove(feed.Id));
    }

    // ───────────────────────── the page of an item ─────────────────────────

    [Fact]
    public void An_item_runs_no_script_and_its_pictures_load_only_when_they_are_allowed()
    {
        var item = new FeedItem
        {
            Title = "Ports", Link = "https://brief.example.org/world/ports",
            Html = "<p onclick=\"x()\">Ships <a href=\"/more\">move</a> <a href=\"javascript:alert(1)\">bad</a>.</p><img src=\"/img/port.jpg\" srcset=\"/img/port@2x.jpg 2x\">"
                 + "<script>alert(1)</script><iframe src=\"https://ads.example.com/\"></iframe><form action=\"https://x.example.com/\"><input name=\"q\"></form>",
            Files = { new FeedFile { Url = "https://brief.example.org/audio/ports.mp3", Length = 2048 } },
        };
        var hidden = FeedPage.Build(item, pictures: false, dark: false);
        Assert.Equal(1, hidden.HiddenPictures);
        Assert.Contains("default-src 'none'", hidden.Html);
        Assert.Contains("img-src data:;", hidden.Html);
        Assert.DoesNotContain("<script", hidden.Html);
        Assert.DoesNotContain("<iframe", hidden.Html);
        Assert.DoesNotContain("<form", hidden.Html);
        Assert.DoesNotContain("onclick", hidden.Html);
        Assert.DoesNotContain("javascript:", hidden.Html);
        Assert.DoesNotContain("srcset", hidden.Html);
        Assert.DoesNotContain("port.jpg", hidden.Html);   // not even the address of a hidden picture
        Assert.Contains("href=\"https://brief.example.org/more\"", hidden.Html);               // a short link made whole
        Assert.Contains("Read the full article on brief.example.org", hidden.Html);
        Assert.Contains("ports.mp3", hidden.Html);

        var shown = FeedPage.Build(item, pictures: true, dark: true);
        Assert.Equal(0, shown.HiddenPictures);
        Assert.Contains("src=\"https://brief.example.org/img/port.jpg\"", shown.Html);
        Assert.Contains("img-src https: http: data:;", shown.Html);
        Assert.DoesNotContain("<script", shown.Html);
        Assert.Contains(Magpie.Core.Mail.HtmlRenderer.PageColour(true), shown.Html);

        // An item with no text of its own still shows its first words; one without a link has no article line.
        var bare = FeedPage.Build(new FeedItem { Title = "T", Preview = "Only <these> words." }, false, false);
        Assert.Contains("Only &lt;these&gt; words.", bare.Html);
        Assert.DoesNotContain("id=\"full\"", bare.Html);
    }

    [Fact]
    public void Pictures_follow_the_feed_then_Settings_then_the_rule_for_emails()
    {
        var s = new FeedSettings();
        var feed = new Feed();
        Assert.False(FeedPage.ShowsPictures(feed, s, RemoteImages.Ask));
        Assert.True(FeedPage.ShowsPictures(feed, s, RemoteImages.Always));
        s.Pictures = FeedPictures.Never;
        Assert.False(FeedPage.ShowsPictures(feed, s, RemoteImages.Always));
        feed.Pictures = FeedPictures.Always;                        // "Always show for this feed"
        Assert.True(FeedPage.ShowsPictures(feed, s, RemoteImages.Never));
        feed.Pictures = FeedPictures.Never;
        s.Pictures = FeedPictures.Always;
        Assert.False(FeedPage.ShowsPictures(feed, s, RemoteImages.Always));
    }

    // ───────────────────────── the words ─────────────────────────

    [Fact]
    public void The_menus_and_the_words_are_the_ones_of_the_design()
    {
        Assert.Equal("FEEDS", FeedText.Heading);
        Assert.Equal(new[] { "Check now", "Mark all as read", null, "Rename…", "Move to folder", "Edit feed…", "Copy feed address", null, "Remove feed…" }, FeedText.FeedMenu);
        Assert.Equal(new[] { "Add a feed…", "Add a folder…", null, "Check all now", "Mark everything as read", null, "Bring in a list of feeds…", "Save the list of feeds…", null, "Feeds settings" }, FeedText.HeadingMenu);
        Assert.Equal(new[] { "Open in browser", "Copy link", "Share by email", null, "Mark as unread", "Pin", "Mark older items as read", null, "Remove" }, FeedText.ItemMenu);
        Assert.Equal(new[] { "Mark all as read", null, "Rename…", "Remove folder…" }, FeedText.FolderMenu);

        Assert.Equal("9 unread", FeedText.UnreadLine(9));
        Assert.Equal("Morning Brief · World", FeedText.Source("Morning Brief", "World"));
        Assert.Equal("Morning Brief", FeedText.Source("Morning Brief", ""));
        Assert.Equal("Read the full article on brief.example.org", FeedText.FullArticle("brief.example.org"));
        Assert.Equal("This feed needs a sign-in. Magpie can only read feeds that are open to everyone.", FeedText.NeedsSignIn);
        Assert.Equal("3 new items in Morning Brief", FeedText.AlertText(3, "Morning Brief"));
        Assert.Equal("1 new item in Morning Brief", FeedText.AlertText(1, "Morning Brief"));
        Assert.Equal(new[] { "15 minutes", "30 minutes", "1 hour", "3 hours", "Once a day" }, FeedSettings.CheckChoices.Select(FeedText.CheckChoice));
        Assert.Equal(new[] { "7 days", "30 days", "90 days", "Always" }, FeedSettings.KeepChoices.Select(FeedText.KeepChoice));
        Assert.Equal("As in Settings", FeedText.PicturesChoice(FeedPictures.Default, forOneFeed: true));
        Assert.Equal("As for emails", FeedText.PicturesChoice(FeedPictures.Default, forOneFeed: false));
        Assert.Equal("https://x.example.com/a\n\nFirst lines.", FeedText.ShareBody("https://x.example.com/a", " First lines. "));
        Assert.Equal("3 weeks ago", FeedText.Ago(Now.AddDays(-22), Now));
        Assert.Equal("just now", FeedText.Ago(Now.AddSeconds(-20), Now));
        foreach (var word in new[] { "feed", "rss", "atom", "news", "blog", "subscribe" }) Assert.Contains(word, FeedText.SearchWords);
        Assert.Equal("M", FeedBook.Letter("morning Brief"));
        var feed = new Feed { Id = "f123", Name = "X" };
        Assert.Equal(FeedBook.Colour(feed), FeedBook.Colour(feed));   // a feed keeps its colour
        Assert.Matches("^#[0-9A-Fa-f]{6}$", FeedBook.Colour(feed));
    }

    // ───────────────────────── found by the review of the first build ─────────────────────────

    [Fact]
    public void An_atom_feed_whose_base_is_not_its_own_folder_gets_its_addresses_from_that_base()
    {
        // The feed file sits in /feeds/, but it says its addresses start at the site (and one entry names its own start).
        const string text = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom" xml:base="https://example.org/">
              <title>Based</title>
              <link rel="alternate" href="home"/>
              <entry>
                <id>e1</id><title>One</title><updated>2026-12-29T09:15:00Z</updated>
                <link href="posts/1"/>
                <link rel="enclosure" href="audio/1.mp3" type="audio/mpeg" length="10"/>
              </entry>
              <entry xml:base="archive/2025/">
                <id>e2</id><title>Two</title><updated>2026-12-28T09:15:00Z</updated>
                <link href="two"/>
              </entry>
              <entry xml:base="file:///C:/Windows/">
                <id>e3</id><title>Three</title><updated>2026-12-27T09:15:00Z</updated>
                <link href="three"/>
              </entry>
            </feed>
            """;
        var feed = FeedParser.Parse(text, "https://example.org/feeds/atom.xml");
        Assert.Equal("https://example.org/home", feed.Site);
        Assert.Equal("https://example.org/posts/1", feed.Items[0].Link);
        Assert.Equal("https://example.org/audio/1.mp3", Assert.Single(feed.Items[0].Files).Url);
        Assert.Equal("https://example.org/archive/2025/two", feed.Items[1].Link);
        // A base that is not a web address is not believed: the one above it stands.
        Assert.Equal("https://example.org/three", feed.Items[2].Link);

        // Without any base in the feed, addresses still start where the feed was read from.
        var plain = FeedParser.Parse(text.Replace(" xml:base=\"https://example.org/\"", ""), "https://example.org/feeds/atom.xml");
        Assert.Equal("https://example.org/feeds/posts/1", plain.Items[0].Link);
    }

    [Fact]
    public async Task A_feed_whose_first_tag_has_a_prefix_is_still_a_feed()
    {
        const string atom = """
            <?xml version="1.0"?>
            <atom:feed xmlns:atom="http://www.w3.org/2005/Atom">
              <atom:title>Prefixed</atom:title>
              <atom:entry><atom:id>p1</atom:id><atom:title>Hello</atom:title><atom:link href="https://p.example.org/1"/><atom:updated>2026-12-29T09:15:00Z</atom:updated></atom:entry>
            </atom:feed>
            """;
        Assert.True(FeedParser.LooksLikeFeed(atom));
        Assert.True(FeedParser.LooksLikeFeed(Rdf.Replace("rdf:", "r:").Replace("xmlns:rdf", "xmlns:r")));
        Assert.True(FeedParser.LooksLikeFeed(Rss2) && FeedParser.LooksLikeFeed(Atom) && FeedParser.LooksLikeFeed(Rdf));
        Assert.False(FeedParser.LooksLikeFeed("<html><body><p>The word feed, and &lt;rss&gt; in the text.</p></body></html>"));
        Assert.False(FeedParser.LooksLikeFeed("<?xml version=\"1.0\"?><svg:svg xmlns:svg=\"http://www.w3.org/2000/svg\"/>"));

        var site = new Site();
        var client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://p.example.org/atom.xml"] = req => Site.Feed(req, atom, type: "application/atom+xml");
        var look = await FeedFinder.LookAsync(client, "https://p.example.org/atom.xml");
        Assert.Equal("", look.Problem);
        Assert.Equal("Prefixed", Assert.Single(look.Offers).Name);
    }

    [Fact]
    public async Task A_feed_removed_while_its_answer_is_on_the_way_brings_nothing_back()
    {
        using var dir = new TempDir();
        var (service, store, book, site, clock) = NewService(dir);
        const string gone = "https://brief.example.org/feed.xml";
        const string stays = "https://blog.example.net/atom.xml";
        var leaving = FeedBook.Add(book, FeedBook.NewFeed(book, gone, "Morning Brief"), out _)!;
        var staying = FeedBook.Add(book, FeedBook.NewFeed(book, stays, "The Workshop"), out _)!;
        leaving.Notify = true;
        var alerts = new List<string>();
        service.NewItems += (f, _) => alerts.Add(f.Name);
        // The user removes the feed while the site is still answering.
        site.Pages[gone] = req => { Assert.True(service.Remove(leaving.Id)); return Site.Feed(req, Rss2, "\"v1\""); };
        site.Pages[stays] = req => Site.Feed(req, Atom, type: "application/atom+xml");

        Assert.Equal(1, await service.RunAsync());
        Assert.Equal("Sharpening a plane", Assert.Single(store.ListFeedItems(new FeedQuery())).Title);
        Assert.False(store.FeedStates().ContainsKey(leaving.Id));
        Assert.True(store.FeedStates().ContainsKey(staying.Id));
        Assert.Empty(alerts);
        Assert.Equal(staying.Id, Assert.Single(book.List).Id);

        // A feed changed while its answer was on the way is taken in as it is now (here: kept for 7 days only).
        clock.Now = Now.AddDays(2);
        var late = FeedBook.Add(book, FeedBook.NewFeed(book, gone, "Morning Brief"), out _)!;
        site.Pages[gone] = req => { late.KeepDays = 7; return Site.Feed(req, Rss2.Replace("Thu, 31 Dec 2026", "Sun, 20 Dec 2026"), "\"v2\""); };   // one item 13 days old, one 3
        await service.RunAsync(asked: new[] { late.Id });
        Assert.Equal("Rates & you", Assert.Single(store.ListFeedItems(new FeedQuery { FeedIds = new[] { late.Id } })).Title);
    }

    [Fact]
    public void The_search_box_filters_work_on_feed_items_with_or_without_words()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        var withFile = Entry("a", "Harbour traffic", Now.AddHours(-5));
        withFile.Files.Add(new FeedFile { Url = "https://x.example.com/a.mp3", Type = "audio/mpeg", Length = 5 });
        store.AddFeedItems("f1", new[] { withFile, Entry("b", "Harbour rates", Now.AddHours(-1)), Entry("c", "Garden notes", Now.AddHours(-3)) }, Now, 30);
        var ids = store.ListFeedItems(new FeedQuery()).ToDictionary(i => i.Title, i => i.Id);
        store.SetFeedItemsPinned(new[] { ids["Harbour rates"], ids["Garden notes"] }, true);
        store.SetFeedItemsRead(new[] { ids["Garden notes"] }, true);

        IEnumerable<string> Found(string search) => store.ListFeedItems(new FeedQuery { Search = search }).Select(i => i.Title);
        Assert.Equal(new[] { "Harbour rates", "Garden notes" }, Found("is:pinned"));            // the Pinned button on an empty search
        Assert.Equal(new[] { "Harbour rates" }, Found("harbour is:pinned"));
        Assert.Equal(new[] { "Harbour traffic" }, Found("has:attachment"));                      // the Attachments button
        Assert.Empty(Found("garden has:attachment"));
        Assert.Equal(new[] { "Harbour rates", "Harbour traffic" }, Found("is:unread"));
        Assert.Equal(new[] { "Harbour rates" }, Found("is:unread is:pinned"));
        Assert.Empty(Found("\""));                                                               // still nothing for a search with no words and no filter
        Assert.Equal(3, store.ListFeedItems(new FeedQuery()).Count);
    }

    [Fact]
    public void A_long_list_can_be_read_a_page_at_a_time()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        store.AddFeedItems("f1", Enumerable.Range(0, 7).Select(n => Entry("g" + n, "Item " + n, Now.AddMinutes(-n))).ToArray(), Now, 30);
        // The list asks for one more than its page: that is how it knows to offer "Show older items".
        Assert.Equal(4, store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, Limit = 3 + 1 }).Count);
        Assert.Equal(7, store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, Limit = 6 + 1 }).Count);
        Assert.Equal(7, store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, Limit = 9 + 1 }).Count);
        Assert.Equal("Show older items", FeedText.ShowOlder);
        Assert.True(FeedText.PageSize >= 100 && FeedText.PinnedPageSize >= 50);
    }

    [Fact]
    public void Two_very_long_identifiers_that_begin_alike_stay_two_items()
    {
        var start = "https://long.example.org/" + new string('a', 420);
        var text = $"""
            <?xml version="1.0"?>
            <rss version="2.0"><channel><title>Long</title><link>https://long.example.org/</link>
              <item><title>First</title><link>{start}/one</link></item>
              <item><title>Second</title><link>{start}/two</link></item>
              <item><title>Short</title><guid>s-1</guid></item>
            </channel></rss>
            """;
        var feed = FeedParser.Parse(text, "https://long.example.org/feed.xml");
        Assert.Equal(new[] { "First", "Second", "Short" }, feed.Items.Select(i => i.Title));
        Assert.Equal(3, feed.Items.Select(i => i.Guid).Distinct().Count());
        Assert.All(feed.Items, i => Assert.True(i.Guid.Length <= FeedParser.MaxIdChars));
        Assert.Equal("s-1", feed.Items[2].Guid);                                   // a short identifier is kept as it is
        // The same feed read again gives the same identifiers: the items are known, not new.
        Assert.Equal(feed.Items.Select(i => i.Guid), FeedParser.Parse(text, "https://long.example.org/feed.xml").Items.Select(i => i.Guid));

        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        Assert.Equal(3, store.AddFeedItems("f1", feed.Items, Now, 0));
        Assert.Equal(0, store.AddFeedItems("f1", FeedParser.Parse(text, "https://long.example.org/feed.xml").Items, Now, 0));
    }

    [Fact]
    public async Task No_alert_is_raised_while_the_Feeds_section_is_hidden()
    {
        using var dir = new TempDir();
        var (service, store, book, site, clock) = NewService(dir);
        const string url = "https://brief.example.org/feed.xml";
        site.Pages[url] = req => Site.Feed(req, Rss2, "\"v1\"");
        var feed = FeedBook.Add(book, FeedBook.NewFeed(book, url, "Morning Brief"), out _)!;
        feed.Notify = true;
        var alerts = new List<int>();
        service.NewItems += (_, n) => alerts.Add(n);
        await service.RunAsync();

        string With(string title, string guid) => Rss2.Insert(Rss2.IndexOf("<item>", StringComparison.Ordinal),
            $"<item><title>{title}</title><link>https://brief.example.org/{guid}</link><guid>{guid}</guid><pubDate>Thu, 31 Dec 2026 08:00:00 GMT</pubDate></item>");
        // Hidden: the feed is still checked and its item comes in, but nothing is announced (a click would have nowhere to go).
        book.ShowInSidebar = false;
        site.Pages[url] = req => Site.Feed(req, With("Quiet one", "q-1"), "\"v2\"");
        clock.Now = Now.AddMinutes(130);
        Assert.Equal(1, await service.RunAsync());
        Assert.Empty(alerts);
        Assert.Contains(store.ListFeedItems(new FeedQuery()), i => i.Title == "Quiet one");

        // Shown again: the next new item is announced.
        book.ShowInSidebar = true;
        site.Pages[url] = req => Site.Feed(req, With("Loud one", "l-1"), "\"v3\"");
        clock.Now = Now.AddMinutes(260);
        Assert.Equal(1, await service.RunAsync());
        Assert.Equal(1, Assert.Single(alerts));
    }

    [Fact]
    public void What_was_kept_of_feeds_no_longer_in_the_list_is_cleared_at_the_start()
    {
        using var dir = new TempDir();
        var (service, store, book, _, _) = NewService(dir);
        var here = FeedBook.Add(book, FeedBook.NewFeed(book, "https://brief.example.org/feed.xml", "Morning Brief"), out _)!;
        store.AddFeedItems(here.Id, new[] { Entry("a", "Stays", Now.AddHours(-1)) }, Now, 30);
        // An older copy of the settings was restored: a feed added after it is not in the list, but its items are still kept.
        store.AddFeedItems("ghost", new[] { Entry("g", "Ghost item", Now.AddHours(-2)) }, Now, 30);
        store.SetFeedItemsPinned(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "ghost" } }).Select(i => i.Id), true);
        store.SaveFeedState(new FeedState { FeedId = "ghost", LastCheck = Now });
        Assert.Equal(1, service.PinnedCounts().Total);          // counted under Pinned, yet no list would show it

        service.Tidy();
        Assert.Equal(0, service.PinnedCounts().Total);
        Assert.Equal("Stays", Assert.Single(store.ListFeedItems(new FeedQuery())).Title);
        Assert.False(store.FeedStates().ContainsKey("ghost"));
        service.Tidy();                                          // nothing more to take
        Assert.Single(store.ListFeedItems(new FeedQuery()));
    }

    [Fact]
    public void The_mark_of_an_items_page_changes_only_when_the_article_does()
    {
        var item = new FeedItem { Id = 7, Title = "Rates", Link = "https://x.example.com/rates", Html = "<p>Old words.</p>", IsRead = false, IsPinned = false };
        var before = FeedPage.Stamp(item);
        item.IsRead = true;
        item.IsPinned = true;                                    // reading or pinning is not a change of the article
        Assert.Equal(before, FeedPage.Stamp(item));
        item.Html = "<p>Corrected words.</p>";
        var corrected = FeedPage.Stamp(item);
        Assert.NotEqual(before, corrected);
        item.Link = "https://x.example.com/rates-2";
        Assert.NotEqual(corrected, FeedPage.Stamp(item));
        var withLink = FeedPage.Stamp(item);
        item.Files.Add(new FeedFile { Url = "https://x.example.com/rates.pdf", Type = "application/pdf", Length = 9 });
        Assert.NotEqual(withLink, FeedPage.Stamp(item));
    }

    [Fact]
    public void An_atom_entry_whose_content_is_elsewhere_or_empty_uses_its_summary()
    {
        const string text = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
              <title>Photos</title>
              <entry><id>p1</id><title>Harbour at dawn</title><updated>2026-12-29T09:15:00Z</updated>
                <summary>Cranes against the first light.</summary>
                <content type="image/jpeg" src="https://example.org/photo.jpg"/></entry>
              <entry><id>p2</id><title>Empty content</title><updated>2026-12-28T09:15:00Z</updated>
                <summary type="html">&lt;p&gt;Only the summary has words.&lt;/p&gt;</summary>
                <content type="html">   </content></entry>
              <entry><id>p3</id><title>Both</title><updated>2026-12-27T09:15:00Z</updated>
                <summary>Short.</summary>
                <content type="html">&lt;p&gt;The whole text.&lt;/p&gt;</content></entry>
              <entry><id>p4</id><title>Neither</title><updated>2026-12-26T09:15:00Z</updated></entry>
            </feed>
            """;
        var feed = FeedParser.Parse(text, "https://example.org/atom.xml");
        Assert.Contains("Cranes against the first light.", feed.Items[0].Html);
        Assert.Contains("Only the summary has words.", feed.Items[1].Html);
        Assert.Contains("The whole text.", feed.Items[2].Html);
        Assert.DoesNotContain("Short.", feed.Items[2].Html);
        Assert.Equal("", Magpie.Core.Mail.MimeText.HtmlToText(feed.Items[3].Html).Trim());
    }

    [Fact]
    public void A_list_can_be_asked_whether_one_item_belongs_in_it()
    {
        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        store.AddFeedItems("f1", new[] { Entry("a", "Harbour traffic", Now.AddHours(-5)), Entry("b", "Garden notes", Now.AddHours(-1)) }, Now, 30);
        var ids = store.ListFeedItems(new FeedQuery()).ToDictionary(i => i.Title, i => i.Id);
        var harbour = new[] { ids["Harbour traffic"] };
        store.SetFeedItemsRead(harbour, true);                   // it was opened in an Unread list

        // Read now, so an Unread list leaves it out; the list keeps it open only while it is otherwise in the list.
        Assert.DoesNotContain(store.ListFeedItems(new FeedQuery { UnreadOnly = true }), i => i.Id == harbour[0]);
        Assert.Single(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, OnlyIds = harbour }));
        Assert.Single(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, OnlyIds = harbour, Search = "harbour" }));
        Assert.Empty(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, OnlyIds = harbour, Search = "garden" }));      // a search that does not find it
        Assert.Empty(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, OnlyIds = harbour, Search = "is:pinned" }));   // nor a filter it does not pass
        Assert.Empty(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f1" }, OnlyIds = harbour, PinnedOnly = true }));
        Assert.Empty(store.ListFeedItems(new FeedQuery { FeedIds = new[] { "f2" }, OnlyIds = harbour }));
        Assert.Empty(store.ListFeedItems(new FeedQuery { OnlyIds = Array.Empty<long>() }));
        Assert.Equal(2, store.ListFeedItems(new FeedQuery { OnlyIds = ids.Values.ToList() }).Count);
    }

    [Fact]
    public async Task Looking_through_a_page_of_dead_feed_links_has_an_end()
    {
        static string PageOf(int links, string extra = "") => "<html><head>"
            + string.Concat(Enumerable.Range(1, links).Select(n => $"<link rel=\"alternate\" type=\"application/rss+xml\" href=\"/dead{n}.xml\">"))
            + extra + "</head><body>Hello</body></html>";
        static HttpResponseMessage Html(string page) => new(HttpStatusCode.OK) { Content = new StringContent(page, Encoding.UTF8, "text/html") };

        // Forty dead links: only the first twelve are asked for, then the six usual places, and the answer says so.
        var site = new Site();
        var client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://dead.example.org/"] = _ => Html(PageOf(40));
        var look = await FeedFinder.LookAsync(client, "dead.example.org");
        Assert.Empty(look.Offers);
        Assert.Equal(FeedText.NoFeedsOnPage, look.Problem);
        var asked = site.Http.Requests.Select(r => r.req.RequestUri!.AbsolutePath).ToList();
        Assert.Equal(1 + FeedFinder.MaxTries + 6, asked.Count);
        Assert.Contains("/dead12.xml", asked);
        Assert.DoesNotContain("/dead13.xml", asked);
        Assert.Contains("/rss.xml", asked);

        // The usual places are still tried after the dead links, so a feed at one of them is found.
        site = new Site();
        client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://dead.example.org/"] = _ => Html(PageOf(40));
        site.Pages["https://dead.example.org/feed"] = req => Site.Feed(req, Rss2);
        look = await FeedFinder.LookAsync(client, "dead.example.org");
        Assert.Equal("https://dead.example.org/feed", Assert.Single(look.Offers).Url);

        // A feed the page names among the first twelve is offered; the links after the twelfth are not asked for.
        site = new Site();
        client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://dead.example.org/"] = _ => Html(PageOf(40));
        site.Pages["https://dead.example.org/dead3.xml"] = req => Site.Feed(req, Rss2);
        look = await FeedFinder.LookAsync(client, "dead.example.org");
        Assert.Equal("https://dead.example.org/dead3.xml", Assert.Single(look.Offers).Url);
        Assert.Equal(1 + FeedFinder.MaxTries, site.Http.Requests.Count);

        // Time: each answer takes 20 seconds by the clock, so after three the time is up — what was found by then
        // is offered, and with nothing found the window says that looking took too long.
        var clock = new Clock();
        site = new Site();
        client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://slow.example.org/"] = _ => Html(PageOf(10));
        var inner = site.Http.Respond;
        site.Http.Respond = (req, body) => { if (req.RequestUri!.AbsolutePath != "/") clock.Now = clock.Now.AddSeconds(20); return inner(req, body); };
        look = await FeedFinder.LookAsync(client, "slow.example.org", default, () => clock.Now);
        Assert.Empty(look.Offers);
        Assert.Equal(FeedText.LookTooLong, look.Problem);
        Assert.Equal(1 + 3, site.Http.Requests.Count);

        clock = new Clock();
        site = new Site();
        client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://slow.example.org/"] = _ => Html(PageOf(10));
        site.Pages["https://slow.example.org/dead2.xml"] = req => Site.Feed(req, Rss2);
        inner = site.Http.Respond;
        site.Http.Respond = (req, body) => { if (req.RequestUri!.AbsolutePath != "/") clock.Now = clock.Now.AddSeconds(20); return inner(req, body); };
        look = await FeedFinder.LookAsync(client, "slow.example.org", default, () => clock.Now);
        Assert.Equal("https://slow.example.org/dead2.xml", Assert.Single(look.Offers).Url);
        Assert.Equal("", look.Problem);

        // Stopping the look by hand is still a stop, not "took too long".
        using var stop = new CancellationTokenSource();
        site = new Site();
        client = new FeedClient(FeedClient.NewHttp(site.Http));
        site.Pages["https://dead.example.org/"] = _ => { stop.Cancel(); return Html(PageOf(5)); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => FeedFinder.LookAsync(client, "dead.example.org", stop.Token));
    }

    [Fact]
    public void The_text_of_an_atom_entry_starts_its_short_addresses_where_the_feed_says()
    {
        const string text = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
              <title>Based</title>
              <entry><id>b1</id><title>Escaped text with its own start</title><updated>2026-12-29T09:15:00Z</updated>
                <link href="https://example.org/posts/1"/>
                <content type="html" xml:base="https://example.org/assets/">&lt;p&gt;&lt;img src="photo.jpg"&gt; &lt;a href="more.html"&gt;More&lt;/a&gt;
                  &lt;a href="#top"&gt;Top&lt;/a&gt; &lt;a href="https://other.example.net/x"&gt;Elsewhere&lt;/a&gt; &lt;a href="mailto:desk@example.org"&gt;Write&lt;/a&gt;&lt;/p&gt;</content></entry>
              <entry xml:base="/archive/2026/"><id>b2</id><title>Written-out text, start on the entry</title><updated>2026-12-28T09:15:00Z</updated>
                <link href="two.html"/>
                <content type="xhtml"><div xmlns="http://www.w3.org/1999/xhtml"><p><img src="chart.png"/> <a href="/about">About</a></p></div></content></entry>
              <entry><id>b3</id><title>No start named</title><updated>2026-12-27T09:15:00Z</updated>
                <link href="https://example.org/posts/3"/>
                <content type="html">&lt;p&gt;&lt;img src="photo.jpg"&gt;&lt;/p&gt;</content></entry>
              <entry><id>b4</id><title>Summary with its own start</title><updated>2026-12-26T09:15:00Z</updated>
                <link href="https://example.org/posts/4"/>
                <summary type="html" xml:base="https://cdn.example.net/s/">&lt;img src="small.png"&gt;</summary></entry>
            </feed>
            """;
        var feed = FeedParser.Parse(text, "https://example.org/feeds/atom.xml");

        var one = feed.Items[0].Html;
        Assert.Contains("src=\"https://example.org/assets/photo.jpg\"", one);
        Assert.Contains("href=\"https://example.org/assets/more.html\"", one);
        Assert.Contains("href=\"#top\"", one);                                   // a place on the same page stays
        Assert.Contains("href=\"https://other.example.net/x\"", one);
        Assert.Contains("href=\"mailto:desk@example.org\"", one);
        // The page then has nothing left to guess: the picture is where the feed said, not beside the article.
        var page = FeedPage.MakeWhole(one, feed.Items[0].Link).Html;
        Assert.Contains("https://example.org/assets/photo.jpg", page);
        Assert.DoesNotContain("https://example.org/posts/photo.jpg", page);

        Assert.Equal("https://example.org/archive/2026/two.html", feed.Items[1].Link);
        Assert.Contains("src=\"https://example.org/archive/2026/chart.png\"", feed.Items[1].Html);
        Assert.Contains("href=\"https://example.org/about\"", feed.Items[1].Html);

        // A feed that names no start is left exactly as it was: the page starts from the item's own address.
        Assert.Contains("src=\"photo.jpg\"", feed.Items[2].Html);
        Assert.Contains("https://example.org/posts/photo.jpg", FeedPage.MakeWhole(feed.Items[2].Html, feed.Items[2].Link).Html);

        Assert.Contains("src=\"https://cdn.example.net/s/small.png\"", feed.Items[3].Html);
    }

    [Fact]
    public void A_removed_item_stays_away_in_a_feed_longer_than_one_reading()
    {
        // A feed without dates lists 503 items: Magpie takes 500 of them, but knows all 503 are listed.
        static string Long(IEnumerable<int> order) => "<rss version=\"2.0\"><channel><title>Long</title>"
            + string.Concat(order.Select(n => $"<item><guid>g{n}</guid><title>Item {n}</title></item>")) + "</channel></rss>";
        var first = FeedParser.Parse(Long(Enumerable.Range(0, 503)), "https://long.example.org/feed.xml");
        Assert.Equal(FeedParser.MaxItems, first.Items.Count);
        Assert.Equal(503, first.Listed.Count);
        Assert.Contains("g0", first.Items.Select(i => i.Guid));
        Assert.DoesNotContain("g502", first.Items.Select(i => i.Guid));
        Assert.Contains("g502", first.Listed);

        using var dir = new TempDir();
        var store = new MailStore(dir.File("mail.db"));
        store.AddFeedItems("f1", first.Items, Now, 0, first.Listed);
        var gone = store.ListFeedItems(new FeedQuery { Search = "\"Item 0\"" }).Single(i => i.Guid == "g0");
        store.RemoveFeedItems(new[] { gone.Id }, Now);
        store.CleanFeedItems("f1", 0, Now.AddHours(1), TimeSpan.FromMinutes(2));          // too late for Undo: only its mark is kept

        // The feed puts its items in another order, so the removed one is among the three Magpie does not take.
        var second = FeedParser.Parse(Long(Enumerable.Range(0, 503).Reverse()), "https://long.example.org/feed.xml");
        Assert.DoesNotContain("g0", second.Items.Select(i => i.Guid));
        Assert.Contains("g0", second.Listed);
        store.AddFeedItems("f1", second.Items, Now.AddHours(2), 0, second.Listed);

        // Back in the first order: it is still listed, so it is still removed — not a new, unread item.
        Assert.Equal(0, store.AddFeedItems("f1", first.Items, Now.AddHours(3), 0, first.Listed));
        Assert.DoesNotContain(store.ListFeedItems(new FeedQuery { Limit = 1000 }), i => i.Guid == "g0");

        // Once the feed stops listing it altogether the mark goes, as before.
        var third = FeedParser.Parse(Long(Enumerable.Range(1, 502)), "https://long.example.org/feed.xml");
        store.AddFeedItems("f1", third.Items, Now.AddHours(4), 0, third.Listed);
        Assert.Equal(1, store.AddFeedItems("f1", first.Items, Now.AddHours(5), 0, first.Listed));
    }
}
