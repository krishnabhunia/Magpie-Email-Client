namespace Magpie.Core.Updates;

/// <summary>
/// The confirm screen of the Update or downgrade window, and the "On this PC" mark of its lines (design VP1
/// revision 2, options A + A, approved by Krishna on 25 Dec 2026; queue item 90). The first build of VP1 (14.1.0) was
/// taken out again; its two tabs do not come back, because the one list of <see cref="VersionWindows"/> replaced them.
/// What is here: the mark at the end of a line (not a third tag — every line keeps its two), and the screen that
/// stands in place of the plain Yes / No box: From → To, an amber note, and the steps in the order they really run.
/// It is shown exactly where a question was asked before: a beta and every downgrade. A release update still
/// installs without a question. Every word is here so it can be tested without WPF.
/// </summary>
public static class VersionPicker
{
    /// <summary>The mark at the end of a line whose version is saved on this PC. Plain words, not a tag.</summary>
    public const string OnThisPc = "On this PC";
    public const string FromLabel = "From";
    public const string ToLabel = "To";
    public const string StepsHeading = "What will happen";
    /// <summary>The button that goes back to the list, with the same version selected.</summary>
    public const string PickAgain = "Pick a different version";
    public const string Cancel = "Cancel";
    /// <summary>The button of the Update or downgrade window that ends the pause of a downgrade; the last step names it.</summary>
    public const string ResumeUpdates = "Resume updates";

    /// <summary>What pointing at the mark says.</summary>
    public static string OnThisPcTip(AppVersion version) =>
        $"A copy of v{version} is saved on this PC. Magpie checks it against the published file first; it downloads only if the copy no longer matches.";

    /// <summary>
    /// A line gets the mark when its version is kept on this PC and this copy can install it. The current version's
    /// own line never has it: that version is running.
    /// </summary>
    public static bool ShowsMark(VersionChoice choice, IReadOnlySet<string>? kept) =>
        kept is not null && VersionWindows.Installable(choice) && kept.Contains(choice.Release.Version.ToString());

    /// <summary>The words of a line for a screen reader, with the mark: "Old · v26.2.0 · Release · On this PC".</summary>
    public static string Spoken(string line, bool onThisPc) => onThisPc ? line + " · " + OnThisPc : line;

    /// <summary>
    /// Whether the confirm screen is shown before the change. The rule did not move: it is where
    /// <see cref="VersionWindows.Question"/> has words — a beta and every downgrade.
    /// </summary>
    public static bool Asks(AppVersion current, VersionChoice chosen, bool older) =>
        VersionWindows.Question(current, chosen, older) is not null;

    /// <summary>The window's title: the same two as the box it replaces.</summary>
    public static string Title(bool older) => VersionWindows.QuestionTitle(older);

    /// <summary>The question at the top of the screen.</summary>
    public static string Heading(VersionChoice chosen, bool older)
    {
        var to = chosen.Release.Version;
        return older ? $"Downgrade Magpie to v{to}?"
            : chosen.Prerelease ? $"Install test version v{to}?"
            : $"Update Magpie to v{to}?";
    }

    /// <summary>
    /// A beta that is newer than a release this copy could install instead skips that release: the newest such
    /// release, newer than <paramref name="current"/> and older than the beta, or null.
    /// </summary>
    public static ReleaseInfo? SkippedRelease(VersionChoice target, IEnumerable<VersionChoice> choices, AppVersion current)
    {
        if (!target.Prerelease || target.Release.Version.CompareTo(current) <= 0) return null;
        return choices
            .Where(c => !c.Prerelease && VersionWindows.Installable(c)
                        && c.Release.Version.CompareTo(current) > 0 && c.Release.Version.CompareTo(target.Release.Version) < 0)
            .Select(c => c.Release)
            .OrderByDescending(r => r.Version)
            .FirstOrDefault();
    }

    /// <summary>The amber note: its first words stand out, the rest follows. Null when there is nothing to warn about.</summary>
    public static ConfirmNote? Note(VersionChoice target, IEnumerable<VersionChoice> choices, AppVersion current)
    {
        var to = target.Release.Version;
        if (to.CompareTo(current) < 0)
            return new ConfirmNote("You are going back to an older version.",
                $"Features added after v{to} will be missing until you update again. Settings made only in newer versions may not carry back.");
        if (!target.Prerelease) return null;
        const string rest = "A test version can have faults. You can go back to a release from this window at any time.";
        return SkippedRelease(target, choices, current) is { } skipped
            ? new ConfirmNote($"This skips the latest release, v{skipped.Version}.", rest)
            : new ConfirmNote("", rest);   // no release is skipped: the note has no first sentence
    }

    /// <summary>
    /// "What will happen", in the order the Windows app really works: check, get the file, save a recovery copy,
    /// install, and what becomes of the automatic checks. Only a downgrade stays on its version and pauses them
    /// (the rule of 18.2.1); a newer version ends a pin left by an earlier downgrade.
    /// </summary>
    /// <param name="onThisPc">A copy of the version is saved on this PC, so it is tried before a download.</param>
    /// <param name="pinned">Magpie is pinned to a version now (an earlier downgrade or restore).</param>
    public static IReadOnlyList<string> Steps(AppVersion current, VersionChoice target, bool onThisPc, bool pinned = false)
    {
        var to = target.Release.Version;
        var older = to.CompareTo(current) < 0;
        return
        [
            $"Check that v{to} works with your mail, settings and installation",
            onThisPc
                ? $"Use the copy of v{to} saved on this PC. It is checked against the published file (SHA-256) and downloaded only if it no longer matches"
                : $"Download v{to} from GitHub and check it against the published file (SHA-256)",
            $"Save a recovery copy of v{current} with your mail, drafts, settings and sign-ins",
            $"Close Magpie, install exactly v{to} and start it again",
            older ? $"Stay on v{to}: automatic checks pause until you choose “{ResumeUpdates}”"
                : pinned ? "The pause from your earlier downgrade ends: automatic checks start again"
                : "Your Auto update choice stays as it is",
        ];
    }

    /// <summary>The main button: the same words as the button of the list ("Update to v…" / "Downgrade to v…").</summary>
    public static string Action(VersionChoice chosen, bool older) => VersionWindows.Action(chosen, older);

    /// <summary>The two tags of the From card: Current, then Release / Beta.</summary>
    public static IReadOnlyList<string> FromTags(AppVersion current) => [VersionWindows.CurrentTag, VersionWindows.ChannelTag(current.IsPrerelease)];

    /// <summary>The two tags of the To card: New / Old, then Release / Beta.</summary>
    public static IReadOnlyList<string> ToTags(VersionChoice chosen, bool older) => [VersionWindows.Tag(older), VersionWindows.ChannelTag(chosen.Prerelease)];

    /// <summary>The small line of a card: the date GitHub gave, then the mark. "" when there is neither.</summary>
    public static string CardLine(DateTimeOffset? published, bool onThisPc)
    {
        var parts = new List<string>(2);
        if (published is { } at) parts.Add(at.ToLocalTime().ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
        if (onThisPc) parts.Add(OnThisPc);
        return string.Join(" · ", parts);
    }

    /// <summary>What the progress window says while a saved copy is being checked instead of a download.</summary>
    public static string CheckingTitle(AppVersion version) => $"Checking the saved copy of Magpie v{version}";
    public const string CheckingDetail = "It is used only if it matches the published file. If not, the version is downloaded.";
    public const string CheckingHistory = "Checking the copy saved on this PC against the published checksum.";
}

/// <summary>The amber note of the confirm screen: <paramref name="Lead"/> stands out, <paramref name="Rest"/> follows it.</summary>
public sealed record ConfirmNote(string Lead, string Rest)
{
    public override string ToString() => Lead.Length == 0 ? Rest : Lead + " " + Rest;
}

/// <summary>
/// Versions whose application file is kept in this profile's version backups ("On this PC"). Magpie saves the running
/// application there before every version change, so these are versions this PC had installed. A kept copy only saves
/// the download: <see cref="UpdateClient.DownloadCheckedAsync"/> still checks it against the release's published
/// SHA-256 and downloads the release when it does not match.
/// </summary>
public static class KeptVersions
{
    /// <summary>The newest kept application file of <paramref name="version"/> for this installation type, or null.</summary>
    public static string? Find(AppPaths paths, AppVersion version, string installKind) =>
        Snapshots(paths)
            .Where(s => s.InstallKind == installKind && s.ApplicationKind == "file"
                        && AppVersion.TryParse(s.Version) is { } v && v.CompareTo(version) == 0)
            .OrderByDescending(s => s.Created)
            .Select(s => s.ApplicationPath)
            .FirstOrDefault(File.Exists);

    /// <summary>Every version with a kept application file for this installation type ("26.2.0", "27.1.0-beta004").</summary>
    public static IReadOnlySet<string> Versions(AppPaths paths, string installKind) =>
        Snapshots(paths)
            .Where(s => s.InstallKind == installKind && s.ApplicationKind == "file" && File.Exists(s.ApplicationPath))
            .Select(s => AppVersion.TryParse(s.Version)?.ToString())
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Puts the kept copy where the checked download looks first (<paramref name="downloadPath"/>), unless a file is
    /// already there. True when it was copied. The copy is written beside its place first, so a half-written file
    /// is never found there.
    /// </summary>
    public static bool Seed(string? keptApplication, string downloadPath)
    {
        if (keptApplication is null || !File.Exists(keptApplication) || File.Exists(downloadPath)) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(downloadPath)!);
        var part = downloadPath + ".kept";
        try
        {
            File.Copy(keptApplication, part, overwrite: true);
            File.Move(part, downloadPath, overwrite: false);
            return true;
        }
        finally
        {
            try { File.Delete(part); } catch { }
        }
    }

    private static IEnumerable<VersionSnapshot> Snapshots(AppPaths paths)
    {
        try { return VersionBackup.List(paths); }
        catch { return []; }   // an unreadable backup record never hides the list or blocks a change
    }
}
