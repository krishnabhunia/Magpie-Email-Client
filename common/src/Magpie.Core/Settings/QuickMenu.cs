using Magpie.Core.Updates;

namespace Magpie.Core.Settings;

/// <summary>The five lines of the Menu list, in the order they are shown.</summary>
public enum QuickMenuLine { Rules, Templates, Signatures, Update, Settings }

/// <summary>
/// One line of the Menu list. <paramref name="Icon"/> is the icon of the Settings page the line stands for.
/// <paramref name="Page"/> is the Settings page a click opens; null means Settings as it stands (the Settings line)
/// or no Settings page at all (the Update or downgrade window). <paramref name="Letter"/> picks the line while the
/// list is open; the Settings line has none, because it has a key of its own. A line that
/// <paramref name="StartsGroup"/> has a thin rule above it.
/// </summary>
public sealed record QuickMenuEntry(QuickMenuLine Line, string Words, string Icon, string? Page, char? Letter, bool StartsGroup);

/// <summary>One of the four commands the Menu adds to the Ctrl+K command list.</summary>
public sealed record QuickMenuCommand(QuickMenuLine Line, string Title, string Details, string Key, string Aliases);

/// <summary>What a key pressed in the main window means for the Menu.</summary>
public enum QuickMenuKey
{
    /// <summary>Not a key of the Menu: the main window goes on with its own keys.</summary>
    NotForMenu,
    /// <summary>Alt+M: open the list under the Menu button.</summary>
    OpenList,
    /// <summary>Ctrl+,: open Settings.</summary>
    OpenSettings,
    /// <summary>A letter of the open list: close the list and open that line.</summary>
    PickLine,
    /// <summary>The list is open and the key is the M of Alt+M again: nothing happens, and nothing else gets the key.</summary>
    Swallow,
    /// <summary>The list is open and the key is not one of its letters: the list gets it (arrows, Enter, Esc) and the mail keys do not.</summary>
    LeftToList,
}

/// <summary>The answer of <see cref="QuickMenu.KeyPressed"/>; <paramref name="Line"/> is set for <see cref="QuickMenuKey.PickLine"/> only.</summary>
public readonly record struct QuickMenuKeyStep(QuickMenuKey Key, QuickMenuEntry? Line = null);

/// <summary>
/// What decides how the list looks at the moment it opens: is a newer version out (exactly while the title bar shows
/// "Update to vx.y.z"), is the update part of Magpie there yet, and is it in the middle of a check or a download.
/// </summary>
public readonly record struct QuickMenuState(bool NewerVersionOut, bool UpdatesReady, bool UpdatesBusy);

/// <summary>
/// The Menu button of the main window's title bar (design MA1 revision 2, option A with the keys K1; Krishna,
/// 26 Dec 2026; queue item 68). Rules, Templates, Signatures and Updates stay inside Settings: the button, a
/// right-click on the Settings gear, Alt+M and Ctrl+K are only shorter ways to them. Every word, the order of the
/// lines and every key is here, so the list, the command list and the Keyboard shortcuts page cannot drift apart,
/// and so all of it can be tested without WPF.
/// </summary>
public static class QuickMenu
{
    /// <summary>The name of the button, for screen readers.</summary>
    public const string ButtonName = "Menu";
    /// <summary>The letter that opens the list together with Alt.</summary>
    public const char OpenLetter = 'M';
    /// <summary>Opens the list; one letter then picks a line.</summary>
    public const string OpenKey = "Alt+M";
    /// <summary>Opens Settings, as the gear does.</summary>
    public const string SettingsKey = "Ctrl+,";
    public const string ButtonTip = ButtonName + " (" + OpenKey + ")";
    /// <summary>The name of the Settings gear, for screen readers. It had none before.</summary>
    public const string GearName = "Settings";
    public const string GearTip = GearName + " (" + SettingsKey + "). Right-click: the same list as " + ButtonName;

    /// <summary>The lines, top to bottom. The words are the names of the Settings pages and of the button in Settings → Updates.</summary>
    public static readonly IReadOnlyList<QuickMenuEntry> Lines =
    [
        new(QuickMenuLine.Rules, "Rules", "rules", "Rules", 'R', StartsGroup: false),
        new(QuickMenuLine.Templates, "Templates", "templates", "Templates", 'T', StartsGroup: false),
        new(QuickMenuLine.Signatures, "Signatures & replies", "signature", "Signatures", 'S', StartsGroup: false),
        new(QuickMenuLine.Update, "Update or downgrade…", "update", null, 'U', StartsGroup: true),
        new(QuickMenuLine.Settings, "Settings", "general", null, null, StartsGroup: true),
    ];

    public static QuickMenuEntry Of(QuickMenuLine line) => Lines.First(entry => entry.Line == line);

    /// <summary>The line a letter picks while the list is open, in either case; null for a letter no line has.</summary>
    public static QuickMenuEntry? ByLetter(char letter)
    {
        var upper = char.ToUpperInvariant(letter);
        return Lines.FirstOrDefault(entry => entry.Letter == upper);
    }

    /// <summary>
    /// The keys K1, as one rule for the main window. <paramref name="letter"/> is the letter key pressed (A to Z in
    /// either case) or null for any other key; <paramref name="comma"/> says the key is the comma key.
    /// <para>List closed: exactly Alt+M opens it and exactly Ctrl+, opens Settings. Alt together with Ctrl is the
    /// AltGr key, which types a character on some keyboards, so it opens nothing.</para>
    /// <para>List open: a letter alone, or with Alt still held down from Alt+M, picks its line. The M of Alt+M
    /// repeats while the keys are held: it is swallowed. Every other key is left to the list, and none reaches the
    /// mail keys underneath, where R, S and U mean Reply, Snooze and Mark as unread.</para>
    /// </summary>
    public static QuickMenuKeyStep KeyPressed(bool listOpen, char? letter, bool comma, bool alt, bool ctrl, bool shift, bool windows)
    {
        var upper = letter is { } typed ? char.ToUpperInvariant(typed) : (char?)null;
        var plain = !ctrl && !shift && !windows;
        if (listOpen)
        {
            if (upper is not { } pressed || !plain) return new(QuickMenuKey.LeftToList);
            if (pressed == OpenLetter && alt) return new(QuickMenuKey.Swallow);
            return ByLetter(pressed) is { } line ? new(QuickMenuKey.PickLine, line) : new(QuickMenuKey.LeftToList);
        }
        if (upper == OpenLetter && alt && plain) return new(QuickMenuKey.OpenList);
        if (comma && ctrl && !alt && !shift && !windows) return new(QuickMenuKey.OpenSettings);
        return new(QuickMenuKey.NotForMenu);
    }

    /// <summary>The key shown at the end of a line. The list is open by then, so the letter alone is enough.</summary>
    public static string KeyOnLine(QuickMenuEntry line) => line.Letter is { } letter ? letter.ToString() : SettingsKey;

    /// <summary>The key from the start, as Ctrl+K and Settings → Keyboard shortcuts say it.</summary>
    public static string KeyInFull(QuickMenuEntry line) => line.Letter is { } letter ? OpenKey + ", then " + letter : SettingsKey;

    /// <summary>The word beside Update or downgrade… while a newer version is out: the same word as in the update window.</summary>
    public const string NewWord = VersionWindows.NewTag;

    /// <summary>Only the update line carries the word, and only while a newer version is out.</summary>
    public static bool ShowsNew(QuickMenuLine line, QuickMenuState state) => line == QuickMenuLine.Update && state.NewerVersionOut;

    /// <summary>What a screen reader says for a line: its words, and the word New when it is shown.</summary>
    public static string Spoken(QuickMenuEntry line, QuickMenuState state) =>
        ShowsNew(line.Line, state) ? line.Words + ", " + NewWord : line.Words;

    /// <summary>
    /// The update line is off while Magpie checks for a version or downloads one, exactly as the button in
    /// Settings → Updates is. The four Settings lines are always on.
    /// </summary>
    public static bool Enabled(QuickMenuLine line, QuickMenuState state) =>
        line != QuickMenuLine.Update || state is { UpdatesReady: true, UpdatesBusy: false };

    /// <summary>Why a line is off, shown when the pointer rests on it; empty for a line that is on.</summary>
    public static string OffReason(QuickMenuLine line, QuickMenuState state) =>
        Enabled(line, state) ? "" : state.UpdatesReady ? UpdateBusy : UpdateNotReady;

    public const string UpdateBusy = "Magpie is checking for a version or downloading one. Try again in a moment.";
    public const string UpdateNotReady = "Magpie is still starting. Try again in a moment.";

    /// <summary>
    /// The four commands for Ctrl+K, in the order of the list. Settings is a command there already. The key column
    /// of the command list shows the key in full; the last words of each line are what else finds it.
    /// </summary>
    public static readonly IReadOnlyList<QuickMenuCommand> Commands =
    [
        new(QuickMenuLine.Rules, "Rules", "Settings › Rules: filters, auto-delete and Delete emails from…",
            KeyInFull(Of(QuickMenuLine.Rules)), "rule filter sort move automatic auto delete menu alt m"),
        new(QuickMenuLine.Templates, "Templates", "Settings › Templates: text you insert often in a new message.",
            KeyInFull(Of(QuickMenuLine.Templates)), "template ready text insert often menu alt m"),
        new(QuickMenuLine.Signatures, "Signatures and replies", "Settings › Signatures & replies: a signature for each account, and short replies you send with one click.",
            KeyInFull(Of(QuickMenuLine.Signatures)), "signature sign off quick reply answers menu alt m"),
        new(QuickMenuLine.Update, "Update or downgrade", "Choose the version of Magpie to install: a newer one, or an older one.",
            KeyInFull(Of(QuickMenuLine.Update)), "update upgrade downgrade version older newer go back beta menu alt m"),
    ];

    /// <summary>The new rows of Settings → Keyboard shortcuts: the key, then what it does.</summary>
    public static IReadOnlyList<(string Key, string What)> Shortcuts { get; } = BuildShortcuts();

    private static IReadOnlyList<(string Key, string What)> BuildShortcuts()
    {
        var rows = new List<(string Key, string What)> { (OpenKey, ButtonName + " (the button beside Settings)") };
        foreach (var command in Commands) rows.Add((command.Key, command.Title));
        rows.Add((SettingsKey, Of(QuickMenuLine.Settings).Words));
        return rows;
    }
}
