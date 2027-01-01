namespace Magpie.Core.Settings;

/// <summary>Design RS1: do the pictures of a feed item show. For one feed, <see cref="Default"/> means "As in
/// Settings" (Settings → Feeds); in Settings → Feeds it means "As for emails".</summary>
public enum FeedPictures { Default = 0, Always = 1, Never = 2 }

/// <summary>Design RS1: one feed the user reads. The list is kept in settings.json, so it is part of the settings
/// backup; the items are in the mail store on this PC and are not.</summary>
public sealed class Feed
{
    public static string NewId() => "f" + Guid.NewGuid().ToString("N")[..10];

    public string Id { get; set; } = NewId();
    /// <summary>The web address of the feed itself (https or http).</summary>
    public string Url { get; set; } = "";
    /// <summary>The site the feed belongs to, as the feed names it ("" when it names none).</summary>
    public string Site { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>The folder it sits in, one level deep ("" = none).</summary>
    public string Folder { get; set; } = "";
    /// <summary>Check every … minutes: 15, 30, 60, 180 or 1440.</summary>
    public int CheckMinutes { get; set; } = 60;
    /// <summary>Keep items for … days: 7, 30, 90, or 0 for always.</summary>
    public int KeepDays { get; set; } = 30;
    public FeedPictures Pictures { get; set; } = FeedPictures.Default;
    /// <summary>"Tell me about new items": an alert when a check brings new ones.</summary>
    public bool Notify { get; set; }

    public Feed Clone() => (Feed)MemberwiseClone();
}

/// <summary>Design RS1 (option A, queue 66): Settings → Feeds, and the list of feeds.</summary>
public sealed class FeedSettings
{
    /// <summary>Check every: 15 minutes, 30 minutes, 1 hour, 3 hours, once a day.</summary>
    public static readonly int[] CheckChoices = { 15, 30, 60, 180, 1440 };
    /// <summary>Keep items for: 7, 30 or 90 days; 0 = always.</summary>
    public static readonly int[] KeepChoices = { 7, 30, 90, 0 };

    /// <summary>The FEEDS section of the sidebar. Off until the first feed is added, which switches it on.</summary>
    public bool ShowInSidebar { get; set; }
    /// <summary>"Check new feeds every": what a newly added feed starts with.</summary>
    public int CheckMinutes { get; set; } = 60;
    /// <summary>"Keep items for": what a newly added feed starts with.</summary>
    public int KeepDays { get; set; } = 30;
    /// <summary>"Pictures in feed items": <see cref="FeedPictures.Default"/> = as for emails.</summary>
    public FeedPictures Pictures { get; set; } = FeedPictures.Default;
    /// <summary>The feeds, in the order of the sidebar.</summary>
    public List<Feed> List { get; set; } = new();
    /// <summary>The folders, in the order of the sidebar. A folder may be empty.</summary>
    public List<string> Folders { get; set; } = new();

    public void Normalise()
    {
        if (!CheckChoices.Contains(CheckMinutes)) CheckMinutes = 60;
        if (!KeepChoices.Contains(KeepDays)) KeepDays = 30;
        if (!Enum.IsDefined(Pictures)) Pictures = FeedPictures.Default;
        List = (List ?? new()).Where(f => f != null && !string.IsNullOrWhiteSpace(f.Url)).ToList();
        Folders = (Folders ?? new()).Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in List)
        {
            f.Url = f.Url.Trim();
            f.Site = (f.Site ?? "").Trim();
            f.Name = string.IsNullOrWhiteSpace(f.Name) ? Feeds.FeedBook.NameFromAddress(f.Url) : f.Name.Trim();
            f.Folder = (f.Folder ?? "").Trim();
            if (string.IsNullOrWhiteSpace(f.Id) || !ids.Add(f.Id)) { f.Id = Feed.NewId(); ids.Add(f.Id); }
            if (!CheckChoices.Contains(f.CheckMinutes)) f.CheckMinutes = CheckMinutes;
            if (!KeepChoices.Contains(f.KeepDays)) f.KeepDays = KeepDays;
            if (!Enum.IsDefined(f.Pictures)) f.Pictures = FeedPictures.Default;
            // A feed in a folder the list does not name: the folder is kept, at the end.
            if (f.Folder.Length > 0)
            {
                var known = Folders.FirstOrDefault(n => n.Equals(f.Folder, StringComparison.OrdinalIgnoreCase));
                if (known == null) Folders.Add(f.Folder); else f.Folder = known;
            }
        }
    }
}
