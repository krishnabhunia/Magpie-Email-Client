using Magpie.Core.Settings;

namespace Magpie.Core.Feeds;

/// <summary>Design RS1 (option A, queue 66): every word of the feeds part, so the tests can read them and both apps
/// would say the same.</summary>
public static class FeedText
{
    // ── the sidebar ──
    public const string Heading = "FEEDS";
    public const string HeadingTip = "Show or hide feeds";
    public const string AddTip = "Add a feed";

    // ── the three right-click menus (section 3.6 of the design; null = a dividing line) ──
    public const string CheckNow = "Check now";
    public const string MarkAllRead = "Mark all as read";
    public const string Rename = "Rename…";
    public const string MoveToFolder = "Move to folder";
    public const string NoFolder = "No folder";
    public const string EditFeed = "Edit feed…";
    public const string CopyFeedAddress = "Copy feed address";
    public const string RemoveFeed = "Remove feed…";
    public const string AddFeed = "Add a feed…";
    public const string AddFolder = "Add a folder…";
    public const string CheckAllNow = "Check all now";
    public const string MarkEverythingRead = "Mark everything as read";
    public const string BringIn = "Bring in a list of feeds…";
    public const string SaveList = "Save the list of feeds…";
    public const string FeedsSettings = "Feeds settings";
    public const string OpenInBrowser = "Open in browser";
    public const string CopyLink = "Copy link";
    public const string ShareByEmail = "Share by email";
    public const string MarkUnread = "Mark as unread";
    public const string MarkRead = "Mark as read";
    public const string Pin = "Pin";
    public const string Unpin = "Unpin";
    public const string MarkOlderRead = "Mark older items as read";
    public const string Remove = "Remove";
    public const string RemoveFolder = "Remove folder…";

    public static readonly string?[] FeedMenu = { CheckNow, MarkAllRead, null, Rename, MoveToFolder, EditFeed, CopyFeedAddress, null, RemoveFeed };
    public static readonly string?[] HeadingMenu = { AddFeed, AddFolder, null, CheckAllNow, MarkEverythingRead, null, BringIn, SaveList, null, FeedsSettings };
    public static readonly string?[] ItemMenu = { OpenInBrowser, CopyLink, ShareByEmail, null, MarkUnread, Pin, MarkOlderRead, null, Remove };
    /// <summary>Not on the canvas (design doc 8.3, doubt 5): what a folder line offers.</summary>
    public static readonly string?[] FolderMenu = { MarkAllRead, null, Rename, RemoveFolder };

    // ── the list ──
    public static string UnreadLine(int unread) => unread == 0 ? "Nothing unread" : unread + " unread";
    public const string EmptyFeed = "Nothing here yet. New items arrive when the feed is next checked.";
    public const string EmptyUnread = "Nothing unread here.";
    public const string EmptySearch = "No feed items match your search.";
    /// <summary>Under a long list: the next older items (a list starts with its newest <see cref="PageSize"/>).</summary>
    public const string ShowOlder = "Show older items";
    public const int PageSize = 500;
    public const int PinnedPageSize = 100;
    public const string SearchHint = "Search this feed's items";
    public const string PinnedTip = "Pinned: kept at hand and never cleaned up";
    public const string NoTitle = "(no title)";

    /// <summary>The line under an item's title: the feed, then the section or writer the feed names.</summary>
    public static string Source(string feedName, string section) =>
        string.IsNullOrWhiteSpace(section) || section.Equals(feedName, StringComparison.OrdinalIgnoreCase) ? feedName : feedName + " · " + section;

    // ── the reader ──
    public const string PicturesHidden = "Pictures are hidden.";
    public const string ShowPictures = "Show pictures";
    public const string AlwaysShowForFeed = "Always show for this feed";
    public static string FullArticle(string host) => host.Length == 0 ? "Read the full article" : "Read the full article on " + host;
    public const string FullArticleTip = "Opens in your browser";
    public const string FilesHeading = "Files with this item (they open in your browser)";
    public const string NoLink = "This item has no web address to open.";
    public const string PickItem = "Pick an item to read it here.";
    public const string RemoveTip = "Take this item out of Magpie for good (Del). The article on the site is untouched.";
    public const string OpenTip = "Open the article on its site in your usual browser (B, or double-click)";
    public const string ShareTip = "A new message with the title as the subject and the link and first lines as the text (F)";
    public const string PinTip = "Keep this item at hand and out of the clean-up (P)";
    public const string UnreadTip = "Mark as unread (U)";
    public const string ShareNeedsAccount = "Add an email account to share an item by email.";

    public static string Removed(int n) => n == 1 ? "1 item removed" : n + " items removed";
    public static string OpenMany(int n) => $"Open {n} articles in your browser?";
    /// <summary>The bar of ticked items opens at most this many articles at once.</summary>
    public const int MaxOpen = 10;
    public static string TooManyToOpen(int n) => $"{n} items are ticked. Magpie opens at most {MaxOpen} articles at once.";
    public static string Ticked(int n) => n == 1 ? "1 item" : n + " items";

    /// <summary>What Share by email writes: the title is the subject; the link and the first lines are the text.</summary>
    public static string ShareBody(string link, string firstLines) =>
        (link.Length > 0 ? link + "\n\n" : "") + firstLines.Trim();

    // ── checking, and why a feed fails ──
    public const string NeedsSignIn = "This feed needs a sign-in. Magpie can only read feeds that are open to everyone.";
    public const string NotAFeed = "This address is not a feed Magpie can read (RSS, Atom or JSON Feed).";
    public const string Broken = "The feed is damaged and could not be read.";
    public const string TooBig = "The feed is too big to read.";
    public const string NotFound = "The site says there is no feed at this address any more.";
    public const string Refused = "The site refused to give the feed.";
    public const string TooOften = "The site asked Magpie to check less often.";
    public const string NoAnswer = "The site did not answer.";
    public const string NotWeb = "Type a web address that starts with https:// or http://.";
    public const string NoFeedsOnPage = "This page offers no feed. Try the address of the feed itself.";
    public const string LookTooLong = "Looking for this page's feeds took too long. Try the address of the feed itself.";
    public const string AlreadyThere = "You already have this feed.";
    public const string Offline = "Magpie is offline. The feed is checked when the connection is back.";
    public static string SiteError(int status) => $"The site answered with an error ({status}).";
    public static string FailingTip(string reason, int failures) =>
        $"Could not be read {failures} times in a row: {reason} Magpie tries once a day until it works again.";
    public static string Checked(DateTimeOffset? when, DateTimeOffset now) =>
        when is { } w ? "Last checked " + Ago(w, now) : "Not checked yet";

    /// <summary>"2 days ago", "3 weeks ago" (the Add a feed window, the feed's tooltip).</summary>
    public static string Ago(DateTimeOffset when, DateTimeOffset now)
    {
        var span = now - when;
        if (span < TimeSpan.FromMinutes(1)) return "just now";
        if (span < TimeSpan.FromHours(1)) return Count((int)span.TotalMinutes, "minute");
        if (span < TimeSpan.FromDays(1)) return Count((int)span.TotalHours, "hour");
        if (span < TimeSpan.FromDays(14)) return Count((int)span.TotalDays, "day");
        if (span < TimeSpan.FromDays(60)) return Count((int)(span.TotalDays / 7), "week");
        if (span < TimeSpan.FromDays(730)) return Count((int)(span.TotalDays / 30), "month");
        return Count((int)(span.TotalDays / 365), "year");
    }

    private static string Count(int n, string unit) => n == 1 ? $"1 {unit} ago" : $"{n} {unit}s ago";

    // ── alerts ──
    public static string AlertTitle(string feedName) => feedName;
    public static string AlertText(int n, string feedName) => n == 1 ? $"1 new item in {feedName}" : $"{n} new items in {feedName}";

    // ── Add a feed / Edit feed ──
    public const string AddTitle = "Add a feed";
    public const string EditTitle = "Edit feed";
    public const string AddressLabel = "Web address of the site or of its feed";
    public const string Look = "Look";
    public const string Looking = "Looking…";
    public static string Offers(int n) => n == 1 ? "This page offers 1 feed" : $"This page offers {n} feeds";
    public static string Newest(string title, DateTimeOffset? when, DateTimeOffset now) =>
        title.Length == 0 ? "No items yet" : $"Newest: \"{title}\"" + (when is { } w ? " · " + Ago(w, now) : "");
    public const string NameLabel = "Name";
    public const string FolderLabel = "Folder";
    public const string CheckLabel = "Check every";
    public const string KeepLabel = "Keep items for";
    public const string PicturesLabel = "Pictures";
    public const string NotifyLabel = "Tell me about new items";
    public const string PrivacyNote = "The site can see when Magpie checks it, as it can when you open it in a browser. Magpie keeps no cookies from it and runs none of its scripts.";
    public const string AddButton = "Add feed";
    public const string SaveButton = "Save";
    public const string Cancel = "Cancel";
    public const string Yes = "Yes";
    public const string No = "No";
    public const string LookFirst = "Press Look to find the feed first.";

    public static string CheckChoice(int minutes) => minutes switch
    {
        15 => "15 minutes", 30 => "30 minutes", 60 => "1 hour", 180 => "3 hours", 1440 => "Once a day",
        _ => minutes + " minutes",
    };

    public static string KeepChoice(int days) => days == 0 ? "Always" : days + " days";

    /// <summary>For one feed the first choice follows Settings → Feeds; there it follows the pictures setting of emails.</summary>
    public static string PicturesChoice(FeedPictures p, bool forOneFeed) => p switch
    {
        FeedPictures.Always => "Always show",
        FeedPictures.Never => "Never show",
        _ => forOneFeed ? "As in Settings" : "As for emails",
    };

    // ── Settings → Feeds ──
    public const string SettingsPage = "Feeds";
    public const string SettingsHelp = "Read sites and blogs beside your mail. Magpie checks each feed while it is open and keeps the items on this PC.";
    public const string ShowInSidebar = "Show Feeds in the sidebar";
    public const string ShowInSidebarHelp = "Switches itself on when you add your first feed.";
    public const string CheckNewLabel = "Check new feeds every";
    public const string CheckNewHelp = "What a feed starts with when you add it. Each feed can have its own pace.";
    public const string KeepNewLabel = "Keep items for";
    public const string KeepNewHelp = "What a feed starts with when you add it. Pinned items always stay.";
    public const string PicturesSettingLabel = "Pictures in feed items";
    public const string YourFeeds = "Your feeds";
    public const string NoFeedsYet = "No feeds yet. Add the address of a site or of its feed.";
    public const string Edit = "Edit";
    public const string RemoveWord = "Remove";
    /// <summary>The words the Settings search finds the page by.</summary>
    public const string SearchWords = "feed feeds rss atom news blog subscribe opml";

    public static string RemoveFeedQuestion(string name) =>
        $"Remove the feed \"{name}\"? Its items, the pinned ones too, are taken off this PC.";
    public static string RemoveFolderQuestion(string name, int feeds) => feeds == 0
        ? $"Remove the folder \"{name}\"?"
        : $"Remove the folder \"{name}\"? Its {(feeds == 1 ? "feed stays" : feeds + " feeds stay")}, outside any folder.";
    public const string FolderNameLabel = "Name of the folder";
    public const string FolderExists = "There is already a folder with this name.";
    public const string NameNeeded = "Type a name.";

    // ── bring in / save the list (the OPML file other feed readers use) ──
    public const string ListFilter = "List of feeds (*.opml;*.xml)|*.opml;*.xml|All files (*.*)|*.*";
    public const string ListFileName = "Magpie feeds.opml";
    public static string BroughtIn(int added, int already) =>
        (added == 0 ? "No new feeds in this list" : added == 1 ? "1 feed added" : added + " feeds added")
        + (already == 0 ? "." : already == 1 ? "; 1 was already here." : $"; {already} were already here.");
    public const string NotAList = "This file is not a list of feeds.";
    public static string SavedList(int n) => n == 1 ? "1 feed saved to the list." : n + " feeds saved to the list.";

    // ── Ctrl+K ──
    public const string PaletteAdd = "Add a feed…";
    public const string PaletteCheck = "Check feeds now";
    public const string PaletteMarkAll = "Mark all feed items as read";
    public const string PaletteSettings = "Feeds settings";
    public static string PaletteGoTo(string name) => "Go to feed: " + name;
}
