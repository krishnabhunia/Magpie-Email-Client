using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>26.1.0 — updating and downgrading in one window (design UD2 revision 2, option B, 12 Dec 2026).</summary>
public class Release2610Tests
{
    private static VersionChoice Choice(string version, bool available = true, bool compatible = true, string page = "")
    {
        var parsed = AppVersion.TryParse(version)!;
        var prefix = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/";
        var release = new ReleaseInfo
        {
            Version = parsed, Tag = "v" + version, PageUrl = page,
            Published = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.Zero),
            ExeUrl = available ? prefix + "Magpie.exe" : "", ShaUrl = available ? prefix + "Magpie.exe.sha256" : "",
        };
        return new VersionChoice(release, parsed.IsPrerelease, new CompatibilityResult(compatible, compatible ? "Compatible." : "Cannot read the mail database."));
    }

    private static readonly VersionChoice[] Catalogue =
    [
        Choice("21.0.1"), Choice("21.0.1-beta003"), Choice("21.0.1-beta002"), Choice("21.0.0"), Choice("21.0.0-beta002"),
        Choice("20.0.0"), Choice("20.0.0-beta003"), Choice("19.0.0", compatible: false), Choice("19.0.0-beta006", available: false), Choice("18.0.0"),
    ];

    private static readonly AppVersion Current = AppVersion.TryParse("20.0.0")!;
    private static IReadOnlyList<VersionChoice> Newer => VersionWindows.Side(Catalogue, Current, older: false);
    private static IReadOnlyList<VersionChoice> Older => VersionWindows.Side(Catalogue, Current, older: true);
    private static string[] Versions(IEnumerable<VersionChoice> list) => list.Select(c => c.Release.Version.ToString()).ToArray();

    [Fact]
    public void Three_filters_with_exactly_the_approved_names()
    {
        Assert.Equal(["All", "Release", "Beta"], VersionWindows.Filters);
    }

    [Fact]
    public void Newer_versions_first_older_below_and_the_current_one_in_neither()
    {
        Assert.Equal(["21.0.1", "21.0.1-beta003", "21.0.1-beta002", "21.0.0", "21.0.0-beta002"], Versions(Newer));
        Assert.Equal(["20.0.0-beta003", "19.0.0", "19.0.0-beta006", "18.0.0"], Versions(Older));
        Assert.DoesNotContain("20.0.0", Versions(Newer).Concat(Versions(Older)));
    }

    [Fact]
    public void A_filter_works_on_both_parts_the_same_way()
    {
        Assert.Equal(["21.0.1", "21.0.0"], Versions(VersionWindows.Apply(Newer, 1)));
        Assert.Equal(["19.0.0", "18.0.0"], Versions(VersionWindows.Apply(Older, 1)));
        Assert.Equal(["21.0.1-beta003", "21.0.1-beta002", "21.0.0-beta002"], Versions(VersionWindows.Apply(Newer, 2)));
        Assert.Equal(["20.0.0-beta003", "19.0.0-beta006"], Versions(VersionWindows.Apply(Older, 2)));
        Assert.Equal(9, VersionWindows.Count(Newer, Older, 0));
        Assert.Equal(4, VersionWindows.Count(Newer, Older, 1));
        Assert.Equal(5, VersionWindows.Count(Newer, Older, 2));
    }

    [Fact]
    public void The_newest_installable_newer_release_is_selected_and_never_an_older_version()
    {
        Assert.Equal("21.0.1", VersionWindows.Preselect(Newer, Older)!.Release.Version.ToString());
        Assert.True(VersionWindows.IsLatest(Newer, Newer[0]));
        Assert.False(VersionWindows.IsLatest(Newer, Newer[3]));
        Assert.DoesNotContain(Older, c => VersionWindows.IsLatest(Newer, c));
        // Betas only: the newest beta that can be installed.
        Assert.Equal("21.0.1-beta003", VersionWindows.Preselect(VersionWindows.Apply(Newer, 2), VersionWindows.Apply(Older, 2))!.Release.Version.ToString());
        // Nothing newer: nothing is selected, although older versions are listed.
        Assert.Null(VersionWindows.Preselect([], Older));
        // A version the user chose stays chosen while it is shown, an older one too.
        Assert.Equal("21.0.0", VersionWindows.Preselect(Newer, Older, AppVersion.TryParse("21.0.0"))!.Release.Version.ToString());
        Assert.Equal("18.0.0", VersionWindows.Preselect(Newer, Older, AppVersion.TryParse("18.0.0"))!.Release.Version.ToString());
        // A chosen version that cannot be installed, or is hidden by the filter, gives way to the newest release.
        Assert.Equal("21.0.1", VersionWindows.Preselect(Newer, Older, AppVersion.TryParse("19.0.0"))!.Release.Version.ToString());
        Assert.Equal("21.0.1", VersionWindows.Preselect(VersionWindows.Apply(Newer, 1), VersionWindows.Apply(Older, 1), AppVersion.TryParse("20.0.0-beta003"))!.Release.Version.ToString());
        // A newer release that cannot be installed is not the latest one.
        var blockedFirst = VersionWindows.Side([Choice("22.0.0", available: false), .. Catalogue], Current, false);
        Assert.False(VersionWindows.IsLatest(blockedFirst, blockedFirst[0]));
        Assert.True(VersionWindows.IsLatest(blockedFirst, blockedFirst[1]));
    }

    [Fact]
    public void One_button_follows_the_selected_version()
    {
        Assert.Equal("Update to v21.0.1", VersionWindows.Action(Choice("21.0.1"), older: false));
        Assert.Equal("Downgrade to v18.0.0", VersionWindows.Action(Choice("18.0.0"), older: true));
        Assert.Equal("Choose a version", VersionWindows.Action(null, older: false));
        Assert.Equal("Choose a version", VersionWindows.Action(null, older: true));
    }

    [Fact]
    public void The_status_line_says_what_the_button_will_do()
    {
        Assert.Equal("5 newer and 4 older listed, 2 not available for this copy. Choose a version.", VersionWindows.Status(null, false, Newer, Older));
        Assert.Equal("", VersionWindows.Status(null, false, [], []));
        Assert.StartsWith("A release installs without a question.", VersionWindows.Status(Choice("21.0.1"), false, Newer, Older));
        Assert.StartsWith("A beta asks one question", VersionWindows.Status(Choice("21.0.1-beta003"), false, Newer, Older));
        var down = VersionWindows.Status(Choice("18.0.0"), true, Newer, Older);
        Assert.StartsWith("Downgrading always asks first.", down);
        Assert.Contains("backup", down);
        Assert.Contains("pause", down);
    }

    [Fact]
    public void Words_of_the_window()
    {
        Assert.Equal("Magpie · Update or downgrade", VersionWindows.Title);
        Assert.Equal("Update or downgrade Magpie", VersionWindows.Heading);
        Assert.Equal("Current version", VersionWindows.CurrentBadge);
        Assert.Equal("v20.0.0 · Release", VersionWindows.Current(Current));
        Assert.Equal("v21.0.1-beta003 · Beta", VersionWindows.Current(AppVersion.TryParse("21.0.1-beta003")!));
        Assert.Equal("Newer versions · update", VersionWindows.Section(older: false));
        Assert.Equal("Older versions · downgrade", VersionWindows.Section(older: true));
        Assert.Equal("1 version", VersionWindows.SectionCount(1));
        Assert.Equal("4 versions", VersionWindows.SectionCount(4));
        Assert.Equal("Magpie is up to date. There is no newer version.", VersionWindows.Empty(false, 0));
        Assert.Equal("There is no newer release.", VersionWindows.Empty(false, 1));
        Assert.Equal("There is no newer beta version.", VersionWindows.Empty(false, 2));
        Assert.Equal("There is no older release to go back to.", VersionWindows.Empty(true, 1));
        Assert.Equal("There is no older beta version to go back to.", VersionWindows.Empty(true, 2));
        Assert.Equal("v21.0.1 · Release · Latest", VersionWindows.Line(Choice("21.0.1"), latest: true));
        Assert.Equal("v20.0.0-beta003 · Beta", VersionWindows.Line(Choice("20.0.0-beta003"), latest: false));
        Assert.Equal("Magpie · Downgrade", VersionWindows.QuestionTitle(older: true));
        Assert.Equal("Magpie · Update", VersionWindows.QuestionTitle(older: false));
    }

    [Fact]
    public void Whats_changed_opens_the_release_page_on_GitHub()
    {
        Assert.Equal("What's changed", VersionWindows.ChangedLink);
        Assert.Equal("What's in this version", VersionWindows.CurrentLink);
        var tagPage = UpdateClient.ReleasesPage + "/tag/v21.0.1";
        Assert.Equal(tagPage, VersionWindows.ReleasePage(AppVersion.TryParse("21.0.1")!));
        // GitHub's own link to the release is used when it is on github.com.
        var own = "https://github.com/krishnabhunia/Magpie-Email-Client/releases/tag/v21.0.1";
        Assert.Equal(own, VersionWindows.Page(Choice("21.0.1", page: own).Release));
        // No link, the list of all releases, or a link somewhere else: the page of the version's tag.
        Assert.Equal(tagPage, VersionWindows.Page(Choice("21.0.1").Release));
        Assert.Equal(tagPage, VersionWindows.Page(Choice("21.0.1", page: UpdateClient.ReleasesPage).Release));
        Assert.Equal(tagPage, VersionWindows.Page(Choice("21.0.1", page: "https://example.com/v21.0.1").Release));
        Assert.Equal(UpdateClient.ReleasesPage + "/tag/v21.0.1-beta003", VersionWindows.ReleasePage(AppVersion.TryParse("21.0.1-beta003")!));
    }

    [Fact]
    public void The_questions_are_unchanged()
    {
        Assert.Null(VersionWindows.Question(Current, Choice("21.0.1"), older: false));
        Assert.StartsWith("Install test version v21.0.1-beta003?", VersionWindows.Question(Current, Choice("21.0.1-beta003"), false));
        Assert.StartsWith("Downgrade Magpie from v20.0.0 to v18.0.0?", VersionWindows.Question(Current, Choice("18.0.0"), true));
    }
}
