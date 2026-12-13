using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 26.2.0 — the Update or downgrade window shows ONE list with tags (design UD2 revision 4, option B, chosen by
/// Krishna on 12 Dec 2026): newest first, the current version in its place, two tags on every line, one
/// "What's changed" button for the selected line. It replaces the layout of 26.1.0 (the current version on top,
/// then two parts that folded), which he did not want.
/// </summary>
public class Release2620Tests
{
    private static VersionChoice Choice(string version, bool available = true, bool compatible = true)
    {
        var parsed = AppVersion.TryParse(version)!;
        var prefix = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/";
        var release = new ReleaseInfo
        {
            Version = parsed, Tag = "v" + version,
            Published = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.Zero),
            ExeUrl = available ? prefix + "Magpie.exe" : "", ShaUrl = available ? prefix + "Magpie.exe.sha256" : "",
        };
        return new VersionChoice(release, parsed.IsPrerelease, new CompatibilityResult(compatible, compatible ? "Compatible." : "Cannot read the mail database."));
    }

    private static readonly VersionChoice[] Catalogue =
    [
        Choice("21.0.1"), Choice("21.0.1-beta003"), Choice("21.0.0"),
        Choice("20.0.0"), Choice("20.0.0-beta003"), Choice("19.0.0", compatible: false), Choice("18.0.0"),
    ];

    private static readonly AppVersion Current = AppVersion.TryParse("20.0.0")!;
    private static IReadOnlyList<VersionChoice> Newer => VersionWindows.Side(Catalogue, Current, older: false);
    private static IReadOnlyList<VersionChoice> Older => VersionWindows.Side(Catalogue, Current, older: true);

    [Fact]
    public void The_first_tag_of_a_line_is_New_Current_or_Old_and_the_second_Release_or_Beta()
    {
        // Keep these words exactly.
        Assert.Equal(["New", "Current", "Old"], new[] { VersionWindows.NewTag, VersionWindows.CurrentTag, VersionWindows.OldTag });
        Assert.Equal("New", VersionWindows.Tag(older: false));
        Assert.Equal("Old", VersionWindows.Tag(older: true));
        Assert.Equal("Release", VersionWindows.ChannelTag(beta: false));
        Assert.Equal("Beta", VersionWindows.ChannelTag(beta: true));
    }

    [Fact]
    public void One_list_newest_first_with_the_current_version_between_the_newer_and_the_older_ones()
    {
        // The window builds its list in exactly this order: newer, the current version, older.
        var list = Newer.Select(c => c.Release.Version.ToString()).Append(Current.ToString()).Concat(Older.Select(c => c.Release.Version.ToString())).ToArray();
        Assert.Equal(["21.0.1", "21.0.1-beta003", "21.0.0", "20.0.0", "20.0.0-beta003", "19.0.0", "18.0.0"], list);
        Assert.Equal(list.OrderByDescending(v => AppVersion.TryParse(v)!).ToArray(), list);
        // The current version is never one of the choices; it gets its own line.
        Assert.DoesNotContain(Newer.Concat(Older), c => c.Release.Version.CompareTo(Current) == 0);
    }

    [Fact]
    public void The_words_of_a_line_say_both_tags()
    {
        Assert.Equal("New · v21.0.1 · Release · Latest", VersionWindows.Line(Choice("21.0.1"), older: false, latest: true));
        Assert.Equal("New · v21.0.1-beta003 · Beta", VersionWindows.Line(Choice("21.0.1-beta003"), older: false, latest: false));
        Assert.Equal("Old · v18.0.0 · Release", VersionWindows.Line(Choice("18.0.0"), older: true, latest: false));
        Assert.Equal("Current · v20.0.0 · Release", VersionWindows.CurrentLine(Current));
        Assert.Equal("Current · v21.0.1-beta003 · Beta", VersionWindows.CurrentLine(AppVersion.TryParse("21.0.1-beta003")!));
        Assert.Equal("Newest first. The tag on each line says new, current or old.", VersionWindows.Lead);
    }

    [Fact]
    public void The_current_line_can_be_selected_for_its_notes_but_the_main_button_is_off()
    {
        Assert.Equal("Current version", VersionWindows.Action(null, older: false, currentSelected: true));
        Assert.Equal(VersionWindows.CurrentAction, VersionWindows.Action(null, older: false, currentSelected: true));
        Assert.StartsWith("This is the version you have now.", VersionWindows.Status(null, false, Newer, Older, currentSelected: true));
        // Its notes are the page of its own tag.
        Assert.Equal(UpdateClient.ReleasesPage + "/tag/v20.0.0", VersionWindows.ReleasePage(Current));
    }

    [Fact]
    public void A_line_that_cannot_be_installed_shows_its_notes_but_cannot_be_installed()
    {
        var blocked = Older.Single(c => c.Release.Version.ToString() == "19.0.0");
        Assert.False(VersionWindows.Installable(blocked));
        Assert.Equal("Not available", VersionWindows.Action(blocked, older: true));
        Assert.Equal(VersionWindows.BlockedStatus, VersionWindows.Status(blocked, true, Newer, Older));
        Assert.Equal("Cannot read the mail database.", VersionWindows.Note(blocked));
        // The lines that can be installed keep their words.
        Assert.Equal("Update to v21.0.1", VersionWindows.Action(Choice("21.0.1"), older: false));
        Assert.Equal("Downgrade to v18.0.0", VersionWindows.Action(Choice("18.0.0"), older: true));
    }

    [Fact]
    public void With_nothing_newer_no_version_is_chosen_for_the_user()
    {
        // The window then selects the current version's own line; an older version is never selected for the user.
        var newest = AppVersion.TryParse("21.0.1")!;
        var older = VersionWindows.Side(Catalogue, newest, older: true);
        Assert.Empty(VersionWindows.Side(Catalogue, newest, older: false));
        Assert.Null(VersionWindows.Preselect([], older));
        // A version the user selected stays selected while it is shown.
        Assert.Equal("18.0.0", VersionWindows.Preselect([], older, AppVersion.TryParse("18.0.0"))!.Release.Version.ToString());
    }

    [Fact]
    public void Whats_changed_is_one_button_for_the_selected_line()
    {
        Assert.Equal("What's changed", VersionWindows.ChangedLink);
        Assert.Equal(UpdateClient.ReleasesPage + "/tag/v21.0.1", VersionWindows.Page(Choice("21.0.1").Release));
    }
}
