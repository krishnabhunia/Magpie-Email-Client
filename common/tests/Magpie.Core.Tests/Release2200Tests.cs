using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>22.0.0 — separate Update and Downgrade windows (design UD1, 2 Dec 2026).</summary>
public class Release2200Tests
{
    private static VersionChoice Choice(string version, bool available = true, bool compatible = true)
    {
        var parsed = AppVersion.TryParse(version)!;
        var prefix = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/";
        var release = new ReleaseInfo
        {
            Version = parsed, Tag = "v" + version,
            Published = new DateTimeOffset(2026, 11, 24, 19, 15, 0, TimeSpan.Zero),
            ExeUrl = available ? prefix + "Magpie.exe" : "", ShaUrl = available ? prefix + "Magpie.exe.sha256" : "",
        };
        return new VersionChoice(release, parsed.IsPrerelease, new CompatibilityResult(compatible, compatible ? "Compatible." : "Cannot read the mail database."));
    }

    private static readonly VersionChoice[] Catalogue =
    [
        Choice("21.0.1"), Choice("21.0.1-beta003"), Choice("21.0.1-beta002"), Choice("21.0.0"), Choice("21.0.0-beta002"),
        Choice("20.0.0"), Choice("20.0.0-beta003"), Choice("19.0.0", compatible: false), Choice("19.0.0-beta006", available: false),
    ];

    private static readonly AppVersion Current = AppVersion.TryParse("20.0.0")!;

    private static string[] Versions(IEnumerable<VersionChoice> list) => list.Select(c => c.Release.Version.ToString()).ToArray();

    [Fact]
    public void Filter_names_are_exactly_the_approved_ones()
    {
        Assert.Equal(["All", "New Release", "Beta Updates"], VersionWindows.Filters(older: false));
        Assert.Equal(["All Older Version", "Old Beta Version", "Old Release Version"], VersionWindows.Filters(older: true));
    }

    [Fact]
    public void Update_lists_only_newer_and_downgrade_only_older()
    {
        var newer = VersionWindows.Side(Catalogue, Current, older: false);
        var older = VersionWindows.Side(Catalogue, Current, older: true);
        Assert.Equal(["21.0.1", "21.0.1-beta003", "21.0.1-beta002", "21.0.0", "21.0.0-beta002"], Versions(newer));
        Assert.Equal(["20.0.0-beta003", "19.0.0", "19.0.0-beta006"], Versions(older));
        Assert.DoesNotContain("20.0.0", Versions(newer).Concat(Versions(older)));
    }

    [Fact]
    public void Each_window_filters_releases_and_betas_in_its_own_order()
    {
        var newer = VersionWindows.Side(Catalogue, Current, false);
        Assert.Equal(["21.0.1", "21.0.0"], Versions(VersionWindows.Apply(newer, false, 1)));
        Assert.Equal(["21.0.1-beta003", "21.0.1-beta002", "21.0.0-beta002"], Versions(VersionWindows.Apply(newer, false, 2)));
        var older = VersionWindows.Side(Catalogue, Current, true);
        Assert.Equal(["20.0.0-beta003", "19.0.0-beta006"], Versions(VersionWindows.Apply(older, true, 1)));
        Assert.Equal(["19.0.0"], Versions(VersionWindows.Apply(older, true, 2)));
        Assert.Equal(3, VersionWindows.Apply(older, true, 0).Count);
    }

    [Fact]
    public void The_newest_installable_release_is_selected_and_marked_latest_only_in_update()
    {
        var newer = VersionWindows.Side(Catalogue, Current, false);
        Assert.Equal("21.0.1", VersionWindows.Preselect(newer)!.Release.Version.ToString());
        Assert.True(VersionWindows.IsLatest(newer, newer[0], older: false));
        Assert.False(VersionWindows.IsLatest(newer, newer[3], older: false));
        var older = VersionWindows.Side(Catalogue, Current, true);
        // 19.0.0 cannot be installed and 19.0.0-beta006 has no file: the beta 20.0.0-beta003 is the only choice.
        Assert.Equal("20.0.0-beta003", VersionWindows.Preselect(older)!.Release.Version.ToString());
        Assert.DoesNotContain(older, c => VersionWindows.IsLatest(older, c, older: true));
        // A newer release that cannot be installed is not the latest one.
        var blockedFirst = VersionWindows.Side([Choice("22.0.0", available: false), .. Catalogue], Current, false);
        Assert.False(VersionWindows.IsLatest(blockedFirst, blockedFirst[0], false));
        Assert.True(VersionWindows.IsLatest(blockedFirst, blockedFirst[1], false));
        Assert.Null(VersionWindows.Preselect(VersionWindows.Apply(older, true, 2)));
        Assert.Equal("21.0.0", VersionWindows.Preselect(newer, AppVersion.TryParse("21.0.0"))!.Release.Version.ToString());
    }

    [Fact]
    public void Blocked_lines_say_why()
    {
        var older = VersionWindows.Side(Catalogue, Current, true);
        Assert.Equal("Cannot read the mail database.", VersionWindows.Note(older[1]));
        Assert.Contains("missing", VersionWindows.Note(older[2]));
        Assert.Equal("", VersionWindows.Note(older[0]));
        Assert.Equal("3 older versions listed, 2 not available for this copy. Your mail, drafts and settings are backed up first.",
            VersionWindows.Status(older, true));
        Assert.Equal("", VersionWindows.Status([], false));
    }

    [Fact]
    public void A_release_update_needs_no_question_a_beta_and_a_downgrade_do()
    {
        Assert.Null(VersionWindows.Question(Current, Choice("21.0.1"), older: false));
        Assert.StartsWith("Install test version v21.0.1-beta003?", VersionWindows.Question(Current, Choice("21.0.1-beta003"), false));
        var down = VersionWindows.Question(Current, Choice("19.0.0"), true)!;
        Assert.StartsWith("Downgrade Magpie from v20.0.0 to v19.0.0?", down);
        Assert.Contains("Automatic checks pause", down);
    }

    [Fact]
    public void Texts_of_the_two_windows()
    {
        Assert.Equal("Magpie · Update", VersionWindows.Title(false));
        Assert.Equal("Magpie · Downgrade", VersionWindows.Title(true));
        Assert.Equal("Update to v21.0.1", VersionWindows.Action(Choice("21.0.1"), false));
        Assert.Equal("Downgrade to v19.0.0", VersionWindows.Action(Choice("19.0.0"), true));
        Assert.Equal("Choose a version", VersionWindows.Action(null, true));
        Assert.Equal("Magpie is up to date. There is no newer version.", VersionWindows.Empty(false, 0));
        Assert.Equal("There is no older beta version to go back to.", VersionWindows.Empty(true, 1));
        Assert.Equal("Installed: v20.0.0 · Only older versions are listed.", VersionWindows.Installed(Current, true));
        Assert.StartsWith("v21.0.1 · Release · Latest · ", VersionWindows.Line(Choice("21.0.1"), latest: true));
    }
}
