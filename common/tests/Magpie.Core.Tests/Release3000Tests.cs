using Magpie.Core.Settings;
using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 30.0.0 — the title bar's Menu (design MA1 revision 2, option A with keys K1; queue 68, issue 79): one button
/// with a short list that opens Rules, Templates, Signatures &amp; replies, the Update or downgrade window and Settings.
/// </summary>
public class Release3000Tests
{
    [Fact]
    public void The_list_has_five_lines_in_the_order_of_the_design()
    {
        Assert.Equal(new[] { "Rules", "Templates", "Signatures & replies", "Update or downgrade…", "Settings" }, QuickMenu.Lines.Select(l => l.Text));
        Assert.Equal(new[] { QuickMenu.Rules, QuickMenu.Templates, QuickMenu.Signatures, QuickMenu.Update, QuickMenu.Settings }, QuickMenu.Lines.Select(l => l.Id));
    }

    [Fact]
    public void A_thin_line_stands_before_the_update_line_and_before_settings_only()
    {
        Assert.Equal(new[] { QuickMenu.Update, QuickMenu.Settings }, QuickMenu.Lines.Where(l => l.DividerBefore).Select(l => l.Id));
    }

    [Fact]
    public void Each_line_shows_its_key_and_settings_shows_ctrl_comma()
    {
        Assert.Equal(new[] { "R", "T", "S", "U", "Ctrl+," }, QuickMenu.Lines.Select(l => l.Key));
        Assert.Equal("Ctrl+,", QuickMenu.SettingsKey);
        Assert.Equal("Alt+M", QuickMenu.OpenKey);
        Assert.Equal("Menu (Alt+M)", QuickMenu.ButtonTip);
        Assert.Equal("Menu", QuickMenu.ButtonName);
        Assert.Contains("Ctrl+,", QuickMenu.SettingsTip);
        Assert.Contains("right-click", QuickMenu.SettingsTip);
    }

    [Fact]
    public void The_three_pages_open_their_settings_page_and_the_other_two_open_no_page()
    {
        Assert.Equal("Rules", QuickMenu.Find(QuickMenu.Rules)!.Page);
        Assert.Equal("Templates", QuickMenu.Find(QuickMenu.Templates)!.Page);
        Assert.Equal("Signatures", QuickMenu.Find(QuickMenu.Signatures)!.Page);
        Assert.Null(QuickMenu.Find(QuickMenu.Update)!.Page);     // its own window, no Settings in between
        Assert.Null(QuickMenu.Find(QuickMenu.Settings)!.Page);   // Settings as the gear opens it
        Assert.Null(QuickMenu.Find("nothing"));
        Assert.Null(QuickMenu.Find(null));
    }

    [Fact]
    public void The_icons_are_those_of_the_settings_pages()
    {
        Assert.Equal(new[] { "rules", "templates", "signature", "update", "general" }, QuickMenu.Lines.Select(l => l.Icon));
    }

    [Theory]
    [InlineData("R", QuickMenu.Rules)]
    [InlineData("r", QuickMenu.Rules)]
    [InlineData("T", QuickMenu.Templates)]
    [InlineData("S", QuickMenu.Signatures)]
    [InlineData("s", QuickMenu.Signatures)]
    [InlineData("U", QuickMenu.Update)]
    [InlineData(" u ", QuickMenu.Update)]
    public void A_letter_picks_its_line_in_either_case(string letter, string id)
    {
        Assert.Equal(id, QuickMenu.ForLetter(letter)!.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("A")]
    [InlineData(",")]
    [InlineData("RT")]
    [InlineData("Ctrl+,")]
    public void Anything_else_picks_nothing(string? letter)
    {
        Assert.Null(QuickMenu.ForLetter(letter));
    }

    [Fact]
    public void S_is_signatures_and_never_settings()
    {
        // Two lines start with S. Only Signatures & replies has the letter; Settings has Ctrl+, (design, 7.5 row 6).
        Assert.Equal("", QuickMenu.Find(QuickMenu.Settings)!.Letter);
        Assert.Single(QuickMenu.Lines, l => l.Letter == "S");
        Assert.Equal(QuickMenu.Lines.Count(l => l.Letter.Length == 1), QuickMenu.Lines.Where(l => l.Letter.Length == 1).Select(l => l.Letter).Distinct().Count());
    }

    [Fact]
    public void The_new_tag_is_the_word_of_the_version_window()
    {
        Assert.Equal(VersionWindows.NewTag, QuickMenu.NewTag);
        Assert.Equal("New", QuickMenu.NewTag);
    }

    [Fact]
    public void A_screen_reader_hears_the_line_its_key_and_a_newer_version()
    {
        var update = QuickMenu.Find(QuickMenu.Update)!;
        Assert.Equal("Update or downgrade, U", QuickMenu.Spoken(update, newVersion: false));
        Assert.Equal("Update or downgrade, new version out, U", QuickMenu.Spoken(update, newVersion: true));
        Assert.Equal("Rules, R", QuickMenu.Spoken(QuickMenu.Find(QuickMenu.Rules)!, newVersion: true));   // the tag is the update line's only
        Assert.Equal("Settings, Ctrl+,", QuickMenu.Spoken(QuickMenu.Find(QuickMenu.Settings)!, newVersion: false));
    }

    [Fact]
    public void Ctrl_K_gets_four_commands_and_settings_is_not_one_of_them()
    {
        Assert.Equal(new[] { "Rules", "Templates", "Signatures and replies", "Update or downgrade" }, QuickMenu.Commands.Select(c => c.Title));
        Assert.DoesNotContain(QuickMenu.Commands, c => c.Id == QuickMenu.Settings);
        Assert.All(QuickMenu.Commands, c => Assert.NotNull(QuickMenu.Find(c.Id)));
    }

    [Fact]
    public void Each_command_shows_the_two_steps_of_its_key()
    {
        Assert.Equal(new[] { "Alt+M, R", "Alt+M, T", "Alt+M, S", "Alt+M, U" }, QuickMenu.Commands.Select(c => c.Key));
        foreach (var c in QuickMenu.Commands) Assert.EndsWith(QuickMenu.Find(c.Id)!.Letter, c.Key);
    }

    [Fact]
    public void The_rules_command_reads_as_drawn()
    {
        Assert.Equal("Settings › Rules: filters, auto-delete and Delete emails from…", QuickMenu.Commands[0].Detail);
        Assert.All(QuickMenu.Commands, c => Assert.False(string.IsNullOrWhiteSpace(c.Detail)));
        Assert.All(QuickMenu.Commands, c => Assert.False(string.IsNullOrWhiteSpace(c.Aliases)));
    }

    [Fact]
    public void The_keyboard_shortcuts_page_gets_three_rows()
    {
        Assert.Equal(3, QuickMenu.KeyRows.Count);
        Assert.Equal("Alt+M", QuickMenu.KeyRows[0].Key);
        Assert.Contains("R  /  T  /  S  /  U", QuickMenu.KeyRows[1].Key);
        Assert.Equal(("Ctrl+,", "Settings"), QuickMenu.KeyRows[2]);
        Assert.All(QuickMenu.KeyRows, r => Assert.False(string.IsNullOrWhiteSpace(r.What)));
    }

    [Fact]
    public void The_words_for_a_busy_update_line_say_why_in_plain_words()
    {
        Assert.Contains("busy with a version", QuickMenu.UpdateBusy);
        Assert.Equal("A newer version is out.", QuickMenu.UpdateNew);
    }
}
