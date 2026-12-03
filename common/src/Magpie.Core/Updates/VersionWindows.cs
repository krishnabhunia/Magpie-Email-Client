namespace Magpie.Core.Updates;

/// <summary>
/// Updating and downgrading are two separate windows (Krishna, 2 Dec 2026, design UD1). The Update window lists only
/// versions newer than the running one, the Downgrade window only older ones, each with its own three filters.
/// Every word of the two windows is here so it can be tested without WPF.
/// </summary>
public static class VersionWindows
{
    public static readonly IReadOnlyList<string> UpdateFilters = ["All", "New Release", "Beta Updates"];
    public static readonly IReadOnlyList<string> DowngradeFilters = ["All Older Version", "Old Beta Version", "Old Release Version"];

    public static IReadOnlyList<string> Filters(bool older) => older ? DowngradeFilters : UpdateFilters;

    /// <summary>Only the newer (or only the older) versions, newest first, one line per version.</summary>
    public static IReadOnlyList<VersionChoice> Side(IEnumerable<VersionChoice> choices, AppVersion current, bool older) =>
        choices.Where(c => older ? c.Release.Version.CompareTo(current) < 0 : c.Release.Version.CompareTo(current) > 0)
            .OrderByDescending(c => c.Release.Version)
            .GroupBy(c => c.Release.Version.ToString()).Select(g => g.First())
            .ToList();

    /// <summary>
    /// Filter 0 is everything; in the Update window 1 = releases and 2 = betas, in the Downgrade window
    /// 1 = betas and 2 = releases (the order Krishna gave the filters in).
    /// </summary>
    public static IReadOnlyList<VersionChoice> Apply(IReadOnlyList<VersionChoice> side, bool older, int filter)
    {
        if (filter <= 0) return side;
        var betas = older ? filter == 1 : filter == 2;
        return side.Where(c => c.Prerelease == betas).ToList();
    }

    /// <summary>The newest full release that can be installed, else the newest line that can; <paramref name="keep"/> while it is shown.</summary>
    public static VersionChoice? Preselect(IReadOnlyList<VersionChoice> shown, AppVersion? keep = null)
    {
        var usable = shown.Where(Installable).ToList();
        if (keep is not null && usable.FirstOrDefault(c => c.Release.Version.CompareTo(keep) == 0) is { } kept) return kept;
        return usable.FirstOrDefault(c => !c.Prerelease) ?? usable.FirstOrDefault();
    }

    public static bool Installable(VersionChoice c) => c.Release.AssetAvailable && c.Compatibility.CanInstall;

    /// <summary>
    /// The newest full release this copy can install, in the Update window only; a newer release that is blocked
    /// or has no file is not "latest", and nothing is among older versions.
    /// </summary>
    public static bool IsLatest(IReadOnlyList<VersionChoice> side, VersionChoice choice, bool older) =>
        !older && !choice.Prerelease && ReferenceEquals(side.FirstOrDefault(c => !c.Prerelease && Installable(c)), choice);

    public static string Title(bool older) => older ? "Magpie · Downgrade" : "Magpie · Update";
    public static string Heading(bool older) => older ? "Downgrade Magpie" : "Update Magpie";

    public static string Installed(AppVersion current, bool older) =>
        $"Installed: v{current} · " + (older ? "Only older versions are listed." : "Only newer versions are listed.");

    public static string Action(VersionChoice? selected, bool older) =>
        selected is null ? "Choose a version" : (older ? "Downgrade to v" : "Update to v") + selected.Release.Version;

    public static string Empty(bool older, int filter) => older
        ? filter switch { 1 => "There is no older beta version to go back to.", 2 => "There is no older release to go back to.", _ => "There is no older version to go back to." }
        : filter switch { 1 => "There is no newer release.", 2 => "There is no newer beta version.", _ => "Magpie is up to date. There is no newer version." };

    public static string Status(IReadOnlyList<VersionChoice> shown, bool older)
    {
        if (shown.Count == 0) return "";
        var blocked = shown.Count(c => !Installable(c));
        return $"{shown.Count} {(older ? "older" : "newer")} {(shown.Count == 1 ? "version" : "versions")} listed"
               + (blocked == 0 ? "" : $", {blocked} not available for this copy")
               + (older ? ". Your mail, drafts and settings are backed up first." : ". Each download is checked against its SHA-256 before it is installed.");
    }

    public const string DowngradeWarning =
        "Downgrading puts an older version back. A backup of your mail, drafts and settings is saved first, and automatic checks pause until you resume them.";

    /// <summary>The question before anything is changed. A release update goes straight in; a beta and every downgrade ask.</summary>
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

    /// <summary>The words read out for one line.</summary>
    public static string Line(VersionChoice c, bool latest)
    {
        var parts = new List<string> { "v" + c.Release.Version, c.Prerelease ? "Beta" : "Release" };
        if (latest) parts.Add("Latest");
        if (c.Release.Published is { } at) parts.Add(at.ToLocalTime().ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
        return string.Join(" · ", parts);
    }

    /// <summary>Why a line cannot be chosen, or "" when it can.</summary>
    public static string Note(VersionChoice c) =>
        !c.Release.AssetAvailable ? "The application or its checksum is missing on this release"
        : !c.Compatibility.CanInstall ? c.Compatibility.Reason
        : "";
}
