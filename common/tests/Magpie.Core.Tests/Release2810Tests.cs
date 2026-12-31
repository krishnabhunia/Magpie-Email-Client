using System.Text.Json;
using System.Text.RegularExpressions;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 28.1.0 — the deletion dates of design DD1 are a normal setting (queue item 47, issue 55; way A, 31 Dec 2026).
/// The ten looks built as a trial in 5.0.0 all stay. Settings → Appearance → Deletion dates calls each by what it
/// shows; the ids H1 … R3 are only the values saved in settings.json. Nobody's saved choice and no default changes.
/// </summary>
public sealed class Release2810Tests
{
    private static readonly ((string Value, string Label)[] Choices, string[] Ids)[] Places =
    {
        (DeleteDates.HoverChoices, DeleteDateLook.HoverIds),
        (DeleteDates.ListChoices, DeleteDateLook.ListIds),
        (DeleteDates.ReaderChoices, DeleteDateLook.ReaderIds),
    };

    [Fact]
    public void All_ten_looks_stay_and_each_has_a_name()
    {
        Assert.Equal(10, Places.Sum(p => p.Choices.Length));
        foreach (var (choices, ids) in Places)
        {
            // The same looks in the same order as the ids the settings know: none left, none added.
            Assert.Equal(ids, choices.Select(c => c.Value).ToArray());
            Assert.All(choices, c => Assert.False(string.IsNullOrWhiteSpace(c.Label)));
        }
        var names = Places.SelectMany(p => p.Choices).Select(c => c.Label).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void A_name_says_what_the_look_shows_and_never_its_id()
    {
        foreach (var (_, label) in Places.SelectMany(p => p.Choices))
        {
            Assert.DoesNotMatch(new Regex(@"\b[HLR][1-4]\b"), label);   // "H1 · A line in the date's tooltip" was the trial's way
            Assert.DoesNotContain("·", label);
            Assert.True(char.IsUpper(label[0]), label);
            Assert.False(label.EndsWith('.'), label);
        }
        Assert.Equal("A line in the date's tooltip", DeleteDates.HoverChoices[0].Label);
        Assert.Equal("Countdown pill, coloured by how soon", DeleteDates.ListChoices[0].Label);
        Assert.Equal("Banner with a countdown bar", DeleteDates.ReaderChoices[0].Label);
    }

    [Fact]
    public void The_help_line_no_longer_asks_to_try_each_look()
    {
        // Until 28.0.0 it went on: "Pick an option for each place, press Apply, and look at an email from a sender…"
        Assert.Equal("How an email with an auto-delete timer shows when it will be deleted.", DeleteDates.SettingsHelp);
    }

    [Fact]
    public void The_defaults_are_the_first_choice_of_each_list_as_before()
    {
        var look = new DeleteDateLook();
        Assert.Equal(("H1", "L1", "R1"), (look.Hover, look.List, look.Reader));
        Assert.Equal(look.Hover, DeleteDates.HoverChoices[0].Value);
        Assert.Equal(look.List, DeleteDates.ListChoices[0].Value);
        Assert.Equal(look.Reader, DeleteDates.ReaderChoices[0].Value);

        // Settings saved before 5.0.0 have no look at all: they get the same three.
        var old = JsonSerializer.Deserialize<Appearance>("{\"Theme\":0}", AppSettings.Json)!;
        old.Normalise();
        Assert.Equal("H1, L1, R1", old.DeleteDates.ToString());
    }

    [Fact]
    public void A_look_chosen_during_the_trial_is_kept_and_saved_under_the_same_id()
    {
        foreach (var hover in DeleteDateLook.HoverIds)
        foreach (var list in DeleteDateLook.ListIds)
        foreach (var reader in DeleteDateLook.ReaderIds)
        {
            var json = $"{{\"DeleteDates\":{{\"Hover\":\"{hover}\",\"List\":\"{list}\",\"Reader\":\"{reader}\"}}}}";
            var saved = JsonSerializer.Deserialize<Appearance>(json, AppSettings.Json)!;
            saved.Normalise();
            Assert.Equal($"{hover}, {list}, {reader}", saved.DeleteDates.ToString());

            // …and it has a name in the list Settings shows, so the box is never empty.
            Assert.Contains(DeleteDates.HoverChoices, c => c.Value == saved.DeleteDates.Hover);
            Assert.Contains(DeleteDates.ListChoices, c => c.Value == saved.DeleteDates.List);
            Assert.Contains(DeleteDates.ReaderChoices, c => c.Value == saved.DeleteDates.Reader);

            // What is written back is the three ids, and they read back as the same look. No Normalise() here on
            // purpose: a name written in place of an id would show as a difference and not be put right.
            var again = JsonSerializer.Serialize(saved, AppSettings.Json);
            var back = JsonSerializer.Deserialize<Appearance>(again, AppSettings.Json)!;
            Assert.Equal($"{hover}, {list}, {reader}", back.DeleteDates.ToString());
        }
    }
}
