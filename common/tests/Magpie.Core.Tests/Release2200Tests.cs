using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 22.0.0 — Update and Downgrade (design UD1, 2 Dec 2026). The two windows became one in 26.1.0 (design UD2); the
/// rules that stayed are tested here, the one window in <see cref="Release2610Tests"/>.
/// </summary>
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
    public void Update_lists_only_newer_and_downgrade_only_older()
    {
        var newer = VersionWindows.Side(Catalogue, Current, older: false);
        var older = VersionWindows.Side(Catalogue, Current, older: true);
        Assert.Equal(["21.0.1", "21.0.1-beta003", "21.0.1-beta002", "21.0.0", "21.0.0-beta002"], Versions(newer));
        Assert.Equal(["20.0.0-beta003", "19.0.0", "19.0.0-beta006"], Versions(older));
        Assert.DoesNotContain("20.0.0", Versions(newer).Concat(Versions(older)));
    }

    [Fact]
    public void Blocked_lines_say_why()
    {
        var older = VersionWindows.Side(Catalogue, Current, true);
        Assert.Equal("Cannot read the mail database.", VersionWindows.Note(older[1]));
        Assert.Contains("missing", VersionWindows.Note(older[2]));
        Assert.Equal("", VersionWindows.Note(older[0]));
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
}
