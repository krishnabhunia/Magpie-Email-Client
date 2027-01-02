namespace Magpie.Core.Settings;

/// <summary>One line of the title bar's Menu list (design MA1 revision 2, option A with keys K1).</summary>
/// <param name="Id">rules, templates, signatures, update or settings.</param>
/// <param name="Text">The words on the line.</param>
/// <param name="Icon">The icon of the Settings page the line opens.</param>
/// <param name="Key">What the line shows at its right: the letter that picks it while the list is open, or Ctrl+, for Settings.</param>
/// <param name="Letter">The letter that picks the line while the list is open; empty for Settings.</param>
/// <param name="Page">The Settings page the line opens; null for the Update or downgrade window and for Settings itself.</param>
/// <param name="DividerBefore">A thin line is drawn above this line.</param>
public sealed record QuickMenuLine(string Id, string Text, string Icon, string Key, string Letter, string? Page, bool DividerBefore);

/// <summary>A Ctrl+K command for one page of the Menu list.</summary>
public sealed record QuickMenuCommand(string Id, string Title, string Detail, string Key, string Aliases);

/// <summary>
/// Design MA1 revision 2 (queue 68, issue 79): Rules, Templates, Signatures &amp; replies and Updates stay inside Settings;
/// the title bar gets one Menu button with a short list that opens each of them. Every word, the order of the list and
/// the keys live here. The Windows app draws the list (<c>Services/QuickMenuActions.cs</c>); the Mac has its menu bar.
/// </summary>
public static class QuickMenu
{
    public const string Rules = "rules";
    public const string Templates = "templates";
    public const string Signatures = "signatures";
    public const string Update = "update";
    public const string Settings = "settings";

    /// <summary>The button's name for a screen reader.</summary>
    public const string ButtonName = "Menu";
    /// <summary>The button's tooltip.</summary>
    public const string ButtonTip = "Menu (Alt+M)";
    /// <summary>The gear's tooltip: the key is new, and so is the right-click.</summary>
    public const string SettingsTip = "Settings (Ctrl+,)  ·  right-click for Rules, Templates, Signatures and Updates";
    /// <summary>The key that opens the list.</summary>
    public const string OpenKey = "Alt+M";
    /// <summary>The key that opens Settings.</summary>
    public const string SettingsKey = "Ctrl+,";
    /// <summary>The tag on the Update line while a newer version is out: the same word the version window uses.</summary>
    public const string NewTag = Updates.VersionWindows.NewTag;
    /// <summary>
    /// The tooltip of the Update line while Magpie is checking for, downloading or installing a version. Also the line
    /// Magpie says when the Update line was picked just as that started (the list was already open).
    /// </summary>
    public const string UpdateBusy = "Magpie is busy with a version right now. Try again in a moment.";
    /// <summary>The link beside <see cref="UpdateBusy"/> when Magpie says it: it opens the version window if Magpie is free by then.</summary>
    public const string TryAgain = "Try again";
    /// <summary>The title of the small box that says <see cref="UpdateBusy"/> in Calendar and Contacts, where the list of emails and its strip are hidden.</summary>
    public const string UpdateTitle = "Update or downgrade";
    /// <summary>The tooltip of the Update line while a newer version is out.</summary>
    public const string UpdateNew = "A newer version is out.";

    /// <summary>The list, in the order it is shown: three pages, a thin line, the version window, a thin line, Settings.</summary>
    public static IReadOnlyList<QuickMenuLine> Lines { get; } = new[]
    {
        new QuickMenuLine(Rules, "Rules", "rules", "R", "R", "Rules", false),
        new QuickMenuLine(Templates, "Templates", "templates", "T", "T", "Templates", false),
        new QuickMenuLine(Signatures, "Signatures & replies", "signature", "S", "S", "Signatures", false),
        new QuickMenuLine(Update, "Update or downgrade…", "update", "U", "U", null, true),
        new QuickMenuLine(Settings, "Settings", "general", SettingsKey, "", null, true),
    };

    public static QuickMenuLine? Find(string? id) => Lines.FirstOrDefault(l => l.Id == id);

    /// <summary>
    /// The line a letter picks while the list is open: R, T, S or U, in either case. Anything else picks nothing —
    /// Settings has Ctrl+, and no letter, so S is Signatures &amp; replies only.
    /// </summary>
    public static QuickMenuLine? ForLetter(string? letter)
    {
        var l = (letter ?? "").Trim();
        return l.Length == 1 ? Lines.FirstOrDefault(x => x.Letter.Length == 1 && string.Equals(x.Letter, l, StringComparison.OrdinalIgnoreCase)) : null;
    }

    /// <summary>The words a screen reader says for a line: its text, the tag when it shows, and its key.</summary>
    public static string Spoken(QuickMenuLine line, bool newVersion) =>
        line.Text.TrimEnd('…') + (line.Id == Update && newVersion ? ", " + NewTag.ToLowerInvariant() + " version out" : "") + ", " + line.Key;

    /// <summary>
    /// The four new Ctrl+K commands. Settings is in that list already. "Signatures and replies" is written out there,
    /// as in the design.
    /// </summary>
    public static IReadOnlyList<QuickMenuCommand> Commands { get; } = new[]
    {
        new QuickMenuCommand(Rules, "Rules", "Settings › Rules: filters, auto-delete and Delete emails from…", OpenKey + ", R", "rules filters sort move automatic auto delete settings menu"),
        new QuickMenuCommand(Templates, "Templates", "Settings › Templates: text you insert often in a new message.", OpenKey + ", T", "templates canned text snippets settings menu"),
        new QuickMenuCommand(Signatures, "Signatures and replies", "Settings › Signatures & replies: a signature for each account, and quick replies.", OpenKey + ", S", "signature signatures quick replies sign off settings menu"),
        new QuickMenuCommand(Update, "Update or downgrade", "Choose a newer or an older version of Magpie.", OpenKey + ", U", "update upgrade downgrade version older newer roll back release beta menu"),
    };

    /// <summary>The rows for Settings → Keyboard shortcuts.</summary>
    public static IReadOnlyList<(string Key, string What)> KeyRows { get; } = new[]
    {
        (OpenKey, "Menu: Rules, Templates, Signatures & replies, Update or downgrade"),
        (OpenKey + ",  then  R  /  T  /  S  /  U", "Rules / Templates / Signatures & replies / Update or downgrade"),
        (SettingsKey, "Settings"),
    };
}
