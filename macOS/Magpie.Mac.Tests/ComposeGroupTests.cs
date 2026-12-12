using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;
using Magpie.Mac.Views;

namespace Magpie.Mac.Tests;

// The same test class keeps AppServices and Avalonia windows serial with the existing headless fixtures.
public partial class HeadlessTests
{
    /// <summary>
    /// Designs RG9–RG11 on the Mac: a reply all linked to a saved group, the chip and its menu, Groups ▾, a group added
    /// with Undo, the chips while To is empty, and the link kept with a draft.
    /// </summary>
    [AvaloniaFact]
    public void Mac_links_a_reply_to_a_group_adds_a_group_and_offers_groups_while_To_is_empty()
    {
        using var fixture = new MacComposeFixture();
        var settings = MacGroups.Settings;
        settings.Groups.Clear();
        var now = DateTimeOffset.Now;
        var team = RecipientGroups.SaveAs(settings, "Q3 review team", new RecipientGroup
        {
            AccountId = fixture.Account.Id, To = "Rahul Sharma <rahul@client.test>, Anita Rao <anita@client.test>, Priya S <priya@client.test>", Cc = "audit@client.test", LastUsed = now,
        }, now);
        var family = RecipientGroups.SaveAs(settings, "Family", new RecipientGroup { AccountId = fixture.Account.Id, To = "maa@home.test, baba@home.test", LastUsed = now.AddDays(-2) }, now);

        // RG11: a reply all to exactly the team; Rahul wrote, so he is alone in To.
        var (reply, rvm) = fixture.Open(new Draft
        {
            AccountId = fixture.Account.Id, Mode = ComposeMode.ReplyAll, Subject = "Re: Q3 report pack", Html = "<p><br></p>",
            To = "rahul@client.test", Cc = "anita@client.test, priya@client.test, audit@client.test",
        });
        Dispatcher.UIThread.RunJobs();
        Assert.Same(team, rvm.Group);
        Assert.Equal((GroupChipState.Linked, "Group: Q3 review team ▾"), (rvm.GroupState, rvm.GroupChip));
        Assert.True(reply.FindControl<Button>("GroupChip")!.IsEffectivelyVisible);
        Assert.True(reply.FindControl<Button>("ToGroupsButton")!.IsEffectivelyVisible);
        Assert.True(reply.FindControl<Button>("CcGroupsButton")!.IsEffectivelyVisible);   // the Cc line is showing

        rvm.Cc = "anita@client.test, audit@client.test, neha@client.test";   // Priya out, Neha in
        Assert.Equal("Group: Q3 review team · changed ▾", rvm.GroupChip);
        var lines = MacGroups.ChipMenu(rvm).Items.OfType<MenuItem>().ToList();
        Assert.Equal(new[] { "Update “Q3 review team”", RecipientGroups.SaveAsNewWords, RecipientGroups.UpdateAnotherWords, RecipientGroups.AddGroupWords, RecipientGroups.NotAGroupWords },
            lines.Select(i => i.Tag as string));
        Assert.True(lines[0].IsEnabled);
        Assert.Equal(new[] { family.Id }, lines[2].Items.OfType<MenuItem>().Select(i => i.Tag as string));

        // RG9: a second group goes in; Undo takes it out again.
        var before = (rvm.To, rvm.Cc);
        reply.AddGroupNow(family, "to", focus: false);
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("maa@home.test", rvm.To);
        Assert.Equal((before.Cc, "Added 2 people from “Family”"), (rvm.Cc, rvm.GroupStatus));
        Assert.Same(team, rvm.Group);
        Assert.True(reply.FindControl<StackPanel>("GroupStatusLine")!.IsEffectivelyVisible);
        rvm.UndoGroupStatus();
        Assert.Equal((before.To, before.Cc, false), (rvm.To, rvm.Cc, rvm.HasGroupStatus));

        rvm.UnlinkGroup();
        Assert.Null(rvm.Group);
        Assert.Equal(RecipientGroups.SaveAsGroupChip, rvm.GroupChip);
        Assert.Equal(new[] { "Save these 4 people as a group…", RecipientGroups.UpdateExistingWords, RecipientGroups.AddGroupWords }, MacGroups.ChipMenu(rvm).Items.OfType<MenuItem>().Select(i => i.Tag as string));

        // RG10: a forward starts with an empty To and the one-click chips.
        var (forward, fvm) = fixture.Open(new Draft { AccountId = fixture.Account.Id, Mode = ComposeMode.Forward, Subject = "Fwd: Site visit photos", Html = "<p><br></p>" });
        Dispatcher.UIThread.RunJobs();
        Assert.True(fvm.ShowGroupChips);
        Assert.Equal("Forward to", fvm.GroupChipsLabel);
        Assert.Equal(new[] { "Q3 review team", "Family" }, fvm.GroupChips.Select(c => c.Name));
        Assert.True(forward.FindControl<WrapPanel>("GroupChipRow")!.IsEffectivelyVisible);
        Assert.False(fvm.HasGroup);
        forward.AddGroupNow(fvm.GroupChips[1].Group, "to", focus: false);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, RecipientGroups.Count(fvm.To, fvm.Cc, fvm.Bcc));
        Assert.Same(family, fvm.Group);
        Assert.False(forward.FindControl<WrapPanel>("GroupChipRow")!.IsEffectivelyVisible);

        // The pick list of Groups ▾: the saved groups by name.
        var pick = new MenuFlyout();
        MacGroups.FillPickList(pick.Items, _ => { });
        Assert.Equal(new[] { family.Id, team.Id }, pick.Items.OfType<MenuItem>().Where(i => i.IsEnabled).Select(i => i.Tag as string));

        // RG11: the link is kept with a draft.
        var (_, again) = fixture.Open(new Draft { AccountId = fixture.Account.Id, Mode = ComposeMode.EditDraft, To = "maa@home.test, riya@home.test", Subject = "Sunday", Html = "<p>Hi</p>", GroupId = family.Id });
        Assert.Same(family, again.Group);
        Assert.Equal(GroupChipState.Changed, again.GroupState);
        var (_, off) = fixture.Open(new Draft { AccountId = fixture.Account.Id, Mode = ComposeMode.EditDraft, To = "maa@home.test, baba@home.test", Subject = "Sunday", Html = "<p>Hi</p>", GroupId = Magpie.Core.MailEngine.NoGroupMark });
        Assert.Null(off.Group);   // "Not a group for this email" stays, although the people are exactly Family

        // OP3 on the Mac: the choices are in Settings → Groups & saving.
        var window = new SettingsWindow();
        window.Show();
        window.SelectTab("Groups & saving");
        Dispatcher.UIThread.RunJobs();
        var svm = window.ViewModel;
        Assert.Equal((true, true, 0, 0), (svm.GroupsButton, svm.GroupChipsWhileEmpty, svm.GroupPlacementIndex, svm.GroupLinkIndex));
        Assert.NotNull(window.FindControl<CheckBox>("GroupsButtonBox"));
        svm.GroupLinkIndex = 2;
        svm.GroupPlacementIndex = 1;
        svm.GroupChipsWhileEmpty = false;
        Assert.Equal((GroupLinkMode.Never, GroupPlacement.ChosenLine, false), (settings.LinkMode, settings.Placement, settings.ChipsWhileEmpty));
        window.Close();
    }
}
