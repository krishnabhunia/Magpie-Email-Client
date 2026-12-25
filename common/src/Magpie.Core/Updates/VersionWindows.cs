namespace Magpie.Core.Updates;

/// <summary>
/// Updating and downgrading share one window with ONE list (Krishna, 12 Dec 2026, design UD2 revision 4, option B;
/// it replaces revision 2 option B of 26.1.0, which he did not want). Newest first: the new versions are on top, the
/// current version is in its place and the old versions are below. Nothing folds and there are no headings: two
/// tags on every line say what it is, New / Current / Old and Release / Beta. Three filters work on the whole list.
/// Every word of the window is here so it can be tested without WPF.
/// </summary>
public static class VersionWindows
{
    /// <summary>The three filters, for the whole list. Keep the names exactly.</summary>
    public static readonly IReadOnlyList<string> Filters = ["All", "Release", "Beta"];

    public const string Title = "Magpie · Update or downgrade";
    public const string Heading = "Update or downgrade Magpie";
    /// <summary>The line above the filters.</summary>
    public const string Lead = "Newest first. The tag on each line says new, current or old.";
    /// <summary>The first tag of a line. Keep these three words exactly.</summary>
    public const string NewTag = "New";
    public const string CurrentTag = "Current";
    public const string OldTag = "Old";
    /// <summary>The one button at the bottom left: it opens the release notes of the selected line.</summary>
    public const string ChangedLink = "What's changed";
    /// <summary>The main button while the current version's own line is selected.</summary>
    public const string CurrentAction = "Current version";
    /// <summary>The main button while a line this copy cannot install is selected.</summary>
    public const string BlockedAction = "Not available";

    /// <summary>The first tag of a newer or an older version's line: New or Old.</summary>
    public static string Tag(bool older) => older ? OldTag : NewTag;

    /// <summary>The second tag of every line: Release or Beta.</summary>
    public static string ChannelTag(bool beta) => beta ? "Beta" : "Release";

    /// <summary>Only the newer (or only the older) versions, newest first, one line per version.</summary>
    public static IReadOnlyList<VersionChoice> Side(IEnumerable<VersionChoice> choices, AppVersion current, bool older) =>
        choices.Where(c => older ? c.Release.Version.CompareTo(current) < 0 : c.Release.Version.CompareTo(current) > 0)
            .OrderByDescending(c => c.Release.Version)
            .GroupBy(c => c.Release.Version.ToString()).Select(g => g.First())
            .ToList();

    /// <summary>Filter 0 is everything, 1 = releases, 2 = betas; the same for the newer and the older versions.</summary>
    public static IReadOnlyList<VersionChoice> Apply(IReadOnlyList<VersionChoice> side, int filter)
    {
        if (filter <= 0) return side;
        var betas = filter == 2;
        return side.Where(c => c.Prerelease == betas).ToList();
    }

    /// <summary>How many versions a filter shows, newer and older together. The current version is never counted.</summary>
    public static int Count(IReadOnlyList<VersionChoice> newer, IReadOnlyList<VersionChoice> older, int filter) =>
        Apply(newer, filter).Count + Apply(older, filter).Count;

    /// <summary>
    /// <paramref name="keep"/> while it is shown and can be installed (newer or older); else the newest full release
    /// among the newer versions, else the newest newer line. An older version is never selected for the user: when
    /// this returns null the window selects the current version's own line.
    /// </summary>
    public static VersionChoice? Preselect(IReadOnlyList<VersionChoice> newerShown, IReadOnlyList<VersionChoice> olderShown, AppVersion? keep = null)
    {
        if (keep is not null && newerShown.Concat(olderShown).FirstOrDefault(c => Installable(c) && c.Release.Version.CompareTo(keep) == 0) is { } kept) return kept;
        var usable = newerShown.Where(Installable).ToList();
        return usable.FirstOrDefault(c => !c.Prerelease) ?? usable.FirstOrDefault();
    }

    public static bool Installable(VersionChoice c) => c.Release.AssetAvailable && c.Compatibility.CanInstall;

    /// <summary>
    /// The newest full release this copy can install, among the newer versions only; a newer release that is blocked
    /// or has no file is not "latest", and nothing is among older versions.
    /// </summary>
    public static bool IsLatest(IReadOnlyList<VersionChoice> newer, VersionChoice choice) =>
        !choice.Prerelease && ReferenceEquals(newer.FirstOrDefault(c => !c.Prerelease && Installable(c)), choice);

    /// <summary>
    /// The main button: it updates or downgrades, following the selected line. It is off (and says why) on the
    /// current version's own line and on a line this copy cannot install.
    /// </summary>
    public static string Action(VersionChoice? selected, bool older, bool currentSelected = false)
    {
        if (currentSelected) return CurrentAction;
        if (selected is null) return "Choose a version";
        if (!Installable(selected)) return BlockedAction;
        return (older ? "Downgrade to v" : "Update to v") + selected.Release.Version;
    }

    public static string Empty(bool older, int filter) => older
        ? filter switch { 1 => "There is no older release to go back to.", 2 => "There is no older beta version to go back to.", _ => "There is no older version to go back to." }
        : filter switch { 1 => "There is no newer release.", 2 => "There is no newer beta version.", _ => "Magpie is up to date. There is no newer version." };

    /// <summary>The line under the list: what pressing the button will do for the selected version.</summary>
    /// <param name="currentSelected">True while the current version's own line is the selected one.</param>
    public static string Status(VersionChoice? selected, bool older, IReadOnlyList<VersionChoice> newerShown, IReadOnlyList<VersionChoice> olderShown,
        bool currentSelected = false)
    {
        if (currentSelected) return CurrentStatus;
        if (selected is not null && !Installable(selected)) return BlockedStatus;
        if (selected is null)
        {
            if (newerShown.Count + olderShown.Count == 0) return "";
            var blocked = newerShown.Concat(olderShown).Count(c => !Installable(c));
            return $"{newerShown.Count} newer and {olderShown.Count} older listed"
                   + (blocked == 0 ? "" : $", {blocked} not available for this copy") + ". Choose a version.";
        }
        if (older) return DowngradeWarning;
        return selected.Prerelease
            ? "A beta asks one question before it installs. The download is checked against its SHA-256 first."
            : "A release installs without a question. The download is checked against its SHA-256 before it is installed.";
    }

    public const string CurrentStatus = "This is the version you have now. Choose a newer or an older version to change it.";
    public const string BlockedStatus = "This version cannot be installed on this copy of Magpie. Its release notes can still be opened.";

    public const string DowngradeWarning =
        "Downgrading always asks first. A backup of your mail, drafts and settings is saved, and automatic checks pause until you resume them.";

    /// <summary>
    /// The question before anything is changed. A release update goes straight in; a beta and every downgrade ask.
    /// Since 27.1.0 the Windows app shows the confirm screen of <see cref="VersionPicker"/> in place of a box with
    /// these words; this is still the rule for when Magpie asks (null = no question).
    /// </summary>
    public static string? Question(AppVersion current, VersionChoice chosen, bool older)
    {
        var target = chosen.Release.Version;
        if (older)
            return $"Downgrade Magpie from v{current} to v{target}?\n\n" +
                   "A backup of your mail, drafts, settings and sign-ins is saved first.\n" +
                   "Settings made only in newer versions may not carry back.\n" +
                   "Automatic checks pause, so Magpie does not update straight back. Resume them in Settings → Updates.";
        if (chosen.Prerelease)
            return $"Install test version v{target}?\n\n" +
                   "Beta versions are test builds from an open pull request and can hold unfinished work.\n" +
                   "A backup of your mail, drafts and settings is saved first. A release version installs without this question.";
        return null;
    }

    /// <summary>The title of that question: of the box, and now of the confirm screen.</summary>
    public static string QuestionTitle(bool older) => older ? "Magpie · Downgrade" : "Magpie · Update";

    /// <summary>The words of one line, as a screen reader says them: "New · v21.0.1 · Release · Latest".</summary>
    public static string Line(VersionChoice c, bool older, bool latest) => Line(Tag(older), c.Release.Version, c.Prerelease, latest);

    /// <summary>The words of the current version's own line: "Current · v20.0.0 · Release".</summary>
    public static string CurrentLine(AppVersion current) => Line(CurrentTag, current, current.IsPrerelease, latest: false);

    private static string Line(string tag, AppVersion version, bool beta, bool latest)
    {
        var parts = new List<string> { tag, "v" + version, ChannelTag(beta) };
        if (latest) parts.Add("Latest");
        return string.Join(" · ", parts);
    }

    /// <summary>The date at the end of a line, or "" when GitHub gave none.</summary>
    public static string Date(VersionChoice c) =>
        c.Release.Published is { } at ? at.ToLocalTime().ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : "";

    /// <summary>Why a line cannot be chosen, or "" when it can.</summary>
    public static string Note(VersionChoice c) =>
        !c.Release.AssetAvailable ? "The application or its checksum is missing on this release"
        : !c.Compatibility.CanInstall ? c.Compatibility.Reason
        : "";

    /// <summary>The page of one version on GitHub (its notes), built from its tag. Used for the current version's line.</summary>
    public static string ReleasePage(AppVersion version) => UpdateClient.ReleasesPage + "/tag/v" + Uri.EscapeDataString(version.ToString());

    /// <summary>The page "What's changed" opens: the release's own page when GitHub gave one on github.com, else the page of its tag.</summary>
    public static string Page(ReleaseInfo release) =>
        release.PageUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(release.PageUrl, UpdateClient.ReleasesPage, StringComparison.OrdinalIgnoreCase)
            ? release.PageUrl
            : ReleasePage(release.Version);
}
