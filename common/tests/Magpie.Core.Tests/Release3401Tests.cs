using Magpie.Core.Feeds;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 34.0.1 — fixes to the title bar's Menu after a review of 30.0.0 (design MA1 revision 2, issue 225). The parts that
/// are Core: the order of Ctrl+K's list and the words of the Update line. The button, the keys and the keyboard are
/// checked by the on-screen test (QuickMenuSmoke.cs).
/// </summary>
public class Release3401Tests
{
    /// <summary>
    /// The three commands of Ctrl+K that "update" finds, in the order the main window adds them. The first two are
    /// written out as the main window has them (MainWindow.Productivity.cs); the on-screen test checks the real list.
    /// </summary>
    private static readonly (string Title, string Details, string Aliases)[] UpdateCommands =
    {
        (FeedText.PaletteCheck, "Asks every feed for new items now (a feed is never asked more often than it allows).", "feed feeds rss atom refresh check update new items"),
        ("Check for new mail", "Sync accounts; opening cached mail stays local.", "refresh update sync"),
        (UpdateCommand.Title, UpdateCommand.Detail, UpdateCommand.Aliases),
    };

    private static QuickMenuCommand UpdateCommand => QuickMenu.Commands.Single(c => c.Id == QuickMenu.Update);

    private static string[] Listed(string query, IEnumerable<(string Title, string Details, string Aliases)> commands) =>
        commands.Where(c => WorkspaceCommandSearch.Matches(query, c.Title, c.Details, c.Aliases))
            .OrderBy(c => WorkspaceCommandSearch.Rank(query, c.Title))
            .Select(c => c.Title).ToArray();

    [Fact]
    public void Update_and_Enter_runs_the_command_that_is_named_update()
    {
        // All three are found; in 30.0.0 the first in the list, and so the one Enter ran, was "Check feeds now".
        Assert.All(UpdateCommands, c => Assert.True(WorkspaceCommandSearch.Matches("update", c.Title, c.Details, c.Aliases)));
        var listed = Listed("update", UpdateCommands);
        Assert.Equal(UpdateCommand.Title, listed[0]);
        Assert.Equal(new[] { FeedText.PaletteCheck, "Check for new mail" }, listed[1..]);   // the rest keep their order
    }

    [Theory]
    [InlineData("update", "Update or downgrade", 0)]
    [InlineData("UPDATE", "Update or downgrade", 0)]          // letter case does not count
    [InlineData("downgrade update", "Update or downgrade", 0)] // every word, in any order
    [InlineData("date", "Update or downgrade", 0)]             // part of a word, as the search itself matches
    [InlineData("update", "Check feeds now", 1)]
    [InlineData("update version", "Update or downgrade", 1)]   // one word is not in the name
    [InlineData("", "Check feeds now", 0)]
    [InlineData("   ", "Check feeds now", 0)]
    public void A_command_is_first_when_every_typed_word_is_in_its_own_name(string query, string title, int rank)
    {
        Assert.Equal(rank, WorkspaceCommandSearch.Rank(query, title));
    }

    [Fact]
    public void With_nothing_typed_the_list_keeps_its_order()
    {
        var titles = UpdateCommands.Select(c => c.Title).ToArray();
        Assert.Equal(titles, Listed("", UpdateCommands));
    }

    [Fact]
    public void Commands_of_the_same_rank_keep_the_order_they_were_added_in()
    {
        var commands = new[]
        {
            ("Open Rules", "Filters and auto-delete", "rules"),
            ("Rules for this sender", "", ""),
            ("Filters", "Your rules", ""),
            ("Apply rules now", "", ""),
        };
        Assert.Equal(new[] { "Open Rules", "Rules for this sender", "Apply rules now", "Filters" }, Listed("rules", commands));
    }

    [Fact]
    public void New_message_finds_the_command_that_writes_one()
    {
        const string hint = "Open a new draft. Magpie saves edits on this PC.";
        Assert.True(WorkspaceCommandSearch.Matches("new message", "Compose email", hint, "new message write drafting"));
        // In 30.0.0 its other words were "new write drafting": "message" was nowhere, and only Templates was found.
        Assert.False(WorkspaceCommandSearch.Matches("new message", "Compose email", hint, "new write drafting"));
        var templates = QuickMenu.Commands.Single(c => c.Id == QuickMenu.Templates);
        Assert.True(WorkspaceCommandSearch.Matches("new message", templates.Title, templates.Detail, templates.Aliases));
        // Neither has both words in its name, so they keep the order they are added in: Compose email first.
        Assert.Equal(1, WorkspaceCommandSearch.Rank("new message", "Compose email"));
        Assert.Equal(1, WorkspaceCommandSearch.Rank("new message", templates.Title));
    }

    [Fact]
    public void The_update_line_says_why_it_cannot_open_and_offers_to_try_again()
    {
        Assert.Equal("Try again", QuickMenu.TryAgain);
        Assert.Contains("busy", QuickMenu.UpdateBusy);
        Assert.Contains("Try again", QuickMenu.UpdateBusy);   // the sentence and the link say the same thing
        // In Calendar and Contacts the line is said in a small box; its title is the command's own name.
        Assert.Equal(UpdateCommand.Title, QuickMenu.UpdateTitle);
    }
}
