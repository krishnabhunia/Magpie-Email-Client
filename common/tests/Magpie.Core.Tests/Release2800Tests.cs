using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 28.0.0 — the Menu button of the main window's title bar (design MA1 revision 2, option A with the keys K1,
/// approved by Krishna on 26 Dec 2026; queue item 68). One list for the button, for a right-click on the Settings
/// gear and for Alt+M: Rules, Templates, Signatures and replies, Update or downgrade…, Settings. The words, the order,
/// the keys and the rule for every key press are Core's, so the list, Ctrl+K and Settings → Keyboard shortcuts say
/// the same thing; the Windows smoke test checks the list itself.
/// </summary>
public sealed class Release2800Tests
{
    private static readonly QuickMenuState Quiet = new(NewerVersionOut: false, UpdatesReady: true, UpdatesBusy: false);
    private static readonly QuickMenuState NewerOut = Quiet with { NewerVersionOut = true };
    private static readonly QuickMenuState Busy = Quiet with { UpdatesBusy = true };
    private static readonly QuickMenuState Starting = new(NewerVersionOut: false, UpdatesReady: false, UpdatesBusy: false);

    private static QuickMenuKeyStep Key(bool open, char? letter, bool comma = false, bool alt = false, bool ctrl = false, bool shift = false, bool windows = false) =>
        QuickMenu.KeyPressed(open, letter, comma, alt, ctrl, shift, windows);

    // ───────────── the list ─────────────

    [Fact]
    public void The_list_has_the_five_lines_of_the_design_in_order()
    {
        Assert.Equal(
            [
                (QuickMenuLine.Rules, "Rules", "R"),
                (QuickMenuLine.Templates, "Templates", "T"),
                (QuickMenuLine.Signatures, "Signatures & replies", "S"),
                (QuickMenuLine.Update, "Update or downgrade…", "U"),
                (QuickMenuLine.Settings, "Settings", "Ctrl+,"),
            ],
            QuickMenu.Lines.Select(line => (line.Line, line.Words, QuickMenu.KeyOnLine(line))));
        // A thin rule above the update line and above Settings, and nowhere else.
        Assert.Equal([QuickMenuLine.Update, QuickMenuLine.Settings], QuickMenu.Lines.Where(line => line.StartsGroup).Select(line => line.Line));
        Assert.Equal(Enum.GetValues<QuickMenuLine>(), QuickMenu.Lines.Select(line => line.Line));
    }

    [Fact]
    public void Each_line_opens_its_Settings_page_and_carries_that_pages_icon()
    {
        // The page ids and icon names of the Settings window (SettingsViewModel.Pages): a wrong id opens an empty page.
        Assert.Equal(
            [("Rules", "rules"), ("Templates", "templates"), ("Signatures", "signature"), (null, "update"), (null, "general")],
            QuickMenu.Lines.Select(line => (line.Page, line.Icon)));
        Assert.Same(QuickMenu.Lines[2], QuickMenu.Of(QuickMenuLine.Signatures));
    }

    [Fact]
    public void A_letter_picks_its_line_in_either_case_and_no_letter_is_used_twice()
    {
        foreach (var line in QuickMenu.Lines.Where(line => line.Letter is not null))
        {
            Assert.Same(line, QuickMenu.ByLetter(line.Letter!.Value));
            Assert.Same(line, QuickMenu.ByLetter(char.ToLowerInvariant(line.Letter.Value)));
            // The letter is the first letter of the line's words, so it can be guessed.
            Assert.Equal(line.Words[0], line.Letter.Value);
        }
        var letters = QuickMenu.Lines.Select(line => line.Letter).OfType<char>().ToList();
        Assert.Equal(letters.Count, letters.Distinct().Count());
        Assert.Equal(['R', 'T', 'S', 'U'], letters);
        // The letter that opens the list is not a line of it, and Settings has a key of its own.
        Assert.DoesNotContain(QuickMenu.OpenLetter, letters);
        Assert.Null(QuickMenu.ByLetter(QuickMenu.OpenLetter));
        Assert.Null(QuickMenu.ByLetter('x'));
        Assert.Null(QuickMenu.Of(QuickMenuLine.Settings).Letter);
    }

    [Fact]
    public void Keys_are_said_in_full_where_the_list_is_not_open_yet()
    {
        Assert.Equal(
            ["Alt+M, then R", "Alt+M, then T", "Alt+M, then S", "Alt+M, then U", "Ctrl+,"],
            QuickMenu.Lines.Select(QuickMenu.KeyInFull));
        Assert.Equal("Menu (Alt+M)", QuickMenu.ButtonTip);
        Assert.Equal("Menu", QuickMenu.ButtonName);
        Assert.Equal("Settings", QuickMenu.GearName);
        Assert.StartsWith("Settings (Ctrl+,)", QuickMenu.GearTip);
        Assert.Contains("Right-click", QuickMenu.GearTip);
        Assert.Equal(QuickMenu.OpenKey, "Alt+" + QuickMenu.OpenLetter);
    }

    // ───────────── the keys (K1) ─────────────

    [Fact]
    public void Alt_M_opens_the_list_and_Ctrl_comma_opens_Settings()
    {
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.OpenList), Key(open: false, 'M', alt: true));
        Assert.Equal(QuickMenuKey.OpenList, Key(open: false, 'm', alt: true).Key);
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.OpenSettings), Key(open: false, null, comma: true, ctrl: true));
    }

    [Theory]
    [InlineData('M', false, false, false, false, false)]   // M alone is not a key of Magpie
    [InlineData('M', false, true, true, false, false)]     // Ctrl+Alt is the AltGr key: it types a character on some keyboards
    [InlineData('M', false, true, false, true, false)]     // Alt+Shift+M
    [InlineData('M', false, true, false, false, true)]     // with the Windows key
    [InlineData('M', false, false, true, false, false)]    // Ctrl+M
    [InlineData(null, true, false, false, false, false)]   // a comma alone
    [InlineData(null, true, true, true, false, false)]     // AltGr + comma
    [InlineData(null, true, false, true, true, false)]     // Ctrl+Shift+,
    [InlineData(null, true, false, true, false, true)]     // with the Windows key
    [InlineData(null, false, false, true, false, false)]   // Ctrl with another key
    public void Nothing_else_opens_anything(char? letter, bool comma, bool alt, bool ctrl, bool shift, bool windows) =>
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.NotForMenu), Key(open: false, letter, comma, alt, ctrl, shift, windows));

    [Fact]
    public void While_the_list_is_closed_its_letters_stay_mail_keys()
    {
        // R, S and U are Reply, Snooze and Mark as unread in the list of emails; T is free. None of them is the Menu's
        // until the list is open, with or without Alt.
        foreach (var letter in "RTSUrtsu")
        {
            Assert.Equal(QuickMenuKey.NotForMenu, Key(open: false, letter).Key);
            Assert.Equal(QuickMenuKey.NotForMenu, Key(open: false, letter, alt: true).Key);
            Assert.Equal(QuickMenuKey.NotForMenu, Key(open: false, letter, shift: true).Key);
        }
    }

    [Fact]
    public void In_the_open_list_a_letter_picks_its_line_also_with_Alt_still_held()
    {
        foreach (var line in QuickMenu.Lines.Where(line => line.Letter is not null))
        foreach (var letter in new[] { line.Letter!.Value, char.ToLowerInvariant(line.Letter.Value) })
        foreach (var alt in new[] { false, true })
        {
            var step = Key(open: true, letter, alt: alt);
            Assert.Equal(QuickMenuKey.PickLine, step.Key);
            Assert.Same(line, step.Line);
        }
    }

    [Fact]
    public void In_the_open_list_Alt_M_again_does_nothing_and_other_keys_are_left_to_the_list()
    {
        // Holding Alt+M repeats the M: it must not close the list, pick a line or reach the mail keys.
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.Swallow), Key(open: true, 'M', alt: true));
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, 'M'));
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, 'X'));
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, null));              // the arrows, Enter, Esc
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, 'R', shift: true));   // Shift+R is Reply all underneath
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, 'R', ctrl: true));
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, 'U', windows: true));
        Assert.Equal(new QuickMenuKeyStep(QuickMenuKey.LeftToList), Key(open: true, null, comma: true, ctrl: true));
    }

    [Fact]
    public void No_key_pressed_in_the_open_list_reaches_the_mail_keys_or_opens_a_second_thing()
    {
        var letters = Enumerable.Range('A', 26).Select(c => (char?)(char)c).Append(null).ToList();
        foreach (var letter in letters)
        foreach (var comma in new[] { false, true })
        for (var held = 0; held < 16; held++)
        {
            var step = Key(open: true, letter, comma, alt: (held & 1) != 0, ctrl: (held & 2) != 0, shift: (held & 4) != 0, windows: (held & 8) != 0);
            Assert.Contains(step.Key, new[] { QuickMenuKey.PickLine, QuickMenuKey.Swallow, QuickMenuKey.LeftToList });
            Assert.Equal(step.Key == QuickMenuKey.PickLine, step.Line is not null);
        }
        // And with the list closed a line is never picked.
        foreach (var letter in letters)
        for (var held = 0; held < 16; held++)
        {
            var step = Key(open: false, letter, comma: letter is null, alt: (held & 1) != 0, ctrl: (held & 2) != 0, shift: (held & 4) != 0, windows: (held & 8) != 0);
            Assert.Contains(step.Key, new[] { QuickMenuKey.NotForMenu, QuickMenuKey.OpenList, QuickMenuKey.OpenSettings });
            Assert.Null(step.Line);
        }
    }

    // ───────────── the word New, and a line that is off ─────────────

    [Fact]
    public void Only_the_update_line_says_New_and_only_while_a_newer_version_is_out()
    {
        Assert.Equal("New", QuickMenu.NewWord);
        Assert.Equal(VersionWindows.NewTag, QuickMenu.NewWord);   // the same word as in the Update or downgrade window
        foreach (var line in QuickMenu.Lines)
        {
            Assert.False(QuickMenu.ShowsNew(line.Line, Quiet));
            Assert.Equal(line.Line == QuickMenuLine.Update, QuickMenu.ShowsNew(line.Line, NewerOut));
            Assert.Equal(line.Words, QuickMenu.Spoken(line, Quiet));
        }
        Assert.Equal("Update or downgrade…, New", QuickMenu.Spoken(QuickMenu.Of(QuickMenuLine.Update), NewerOut));
        Assert.Equal("Rules", QuickMenu.Spoken(QuickMenu.Of(QuickMenuLine.Rules), NewerOut));
        // A version that is being downloaded is still new: the word stays while the line is off.
        Assert.True(QuickMenu.ShowsNew(QuickMenuLine.Update, NewerOut with { UpdatesBusy = true }));
    }

    [Fact]
    public void The_update_line_is_off_while_Magpie_is_busy_and_says_why()
    {
        foreach (var line in QuickMenu.Lines)
        {
            Assert.True(QuickMenu.Enabled(line.Line, Quiet));
            Assert.Equal("", QuickMenu.OffReason(line.Line, Quiet));
            // The four Settings lines never go off.
            Assert.Equal(line.Line != QuickMenuLine.Update, QuickMenu.Enabled(line.Line, Busy));
            Assert.Equal(line.Line != QuickMenuLine.Update, QuickMenu.Enabled(line.Line, Starting));
        }
        Assert.Equal(QuickMenu.UpdateBusy, QuickMenu.OffReason(QuickMenuLine.Update, Busy));
        Assert.Equal(QuickMenu.UpdateNotReady, QuickMenu.OffReason(QuickMenuLine.Update, Starting));
        Assert.Equal(QuickMenu.UpdateNotReady, QuickMenu.OffReason(QuickMenuLine.Update, Starting with { UpdatesBusy = true }));
        Assert.True(QuickMenu.Enabled(QuickMenuLine.Update, NewerOut));
    }

    // ───────────── Ctrl+K and Settings → Keyboard shortcuts ─────────────

    [Fact]
    public void Ctrl_K_gets_four_commands_in_the_order_of_the_list()
    {
        Assert.Equal(
            [
                (QuickMenuLine.Rules, "Rules", "Alt+M, then R"),
                (QuickMenuLine.Templates, "Templates", "Alt+M, then T"),
                (QuickMenuLine.Signatures, "Signatures and replies", "Alt+M, then S"),
                (QuickMenuLine.Update, "Update or downgrade", "Alt+M, then U"),
            ],
            QuickMenu.Commands.Select(command => (command.Line, command.Title, command.Key)));
        // Settings is a command of its own already; a second one would show twice.
        Assert.DoesNotContain(QuickMenu.Commands, command => command.Line == QuickMenuLine.Settings || command.Title == "Settings");
        Assert.Equal("Settings › Rules: filters, auto-delete and Delete emails from…", QuickMenu.Commands[0].Details);
        foreach (var command in QuickMenu.Commands)
            Assert.Equal(QuickMenu.KeyInFull(QuickMenu.Of(command.Line)), command.Key);
    }

    [Theory]
    [InlineData("rules", QuickMenuLine.Rules)]
    [InlineData("filter", QuickMenuLine.Rules)]
    [InlineData("auto delete", QuickMenuLine.Rules)]
    [InlineData("templates", QuickMenuLine.Templates)]
    [InlineData("signature", QuickMenuLine.Signatures)]
    [InlineData("quick reply", QuickMenuLine.Signatures)]
    [InlineData("downgrade", QuickMenuLine.Update)]
    [InlineData("older version", QuickMenuLine.Update)]
    [InlineData("upgrade", QuickMenuLine.Update)]
    public void A_command_is_found_by_the_words_a_person_types(string typed, QuickMenuLine expected)
    {
        var found = QuickMenu.Commands.Where(command => WorkspaceCommandSearch.Matches(typed, command.Title, command.Details, command.Aliases)).ToList();
        Assert.Equal([expected], found.Select(command => command.Line));
    }

    [Fact]
    public void The_Keyboard_shortcuts_page_gets_the_keys_of_the_Menu()
    {
        Assert.Equal(
            [
                ("Alt+M", "Menu (the button beside Settings)"),
                ("Alt+M, then R", "Rules"),
                ("Alt+M, then T", "Templates"),
                ("Alt+M, then S", "Signatures and replies"),
                ("Alt+M, then U", "Update or downgrade"),
                ("Ctrl+,", "Settings"),
            ],
            QuickMenu.Shortcuts);
        Assert.Equal(QuickMenu.Shortcuts.Count, QuickMenu.Shortcuts.Select(row => row.Key).Distinct().Count());
    }

    [Fact]
    public void Every_word_is_plain()
    {
        var words = new List<string> { QuickMenu.ButtonName, QuickMenu.ButtonTip, QuickMenu.GearName, QuickMenu.GearTip, QuickMenu.NewWord, QuickMenu.UpdateBusy, QuickMenu.UpdateNotReady };
        words.AddRange(QuickMenu.Lines.Select(line => line.Words));
        foreach (var command in QuickMenu.Commands) words.AddRange([command.Title, command.Details]);
        words.AddRange(QuickMenu.Shortcuts.Select(row => row.What));
        string[] jargon = ["context menu", "popup", "pop-up", "flyout", "dropdown", "drop-down", "hamburger", "palette", "dialog", "navigate", "invoke", "toggle", "hotkey", "service", "null"];
        foreach (var text in words)
        {
            Assert.False(string.IsNullOrWhiteSpace(text));
            foreach (var word in jargon)
                Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
