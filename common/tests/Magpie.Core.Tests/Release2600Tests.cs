using System.Text.Json;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Tests;

/// <summary>
/// Designs RG9–RG11 (a group added while you reply or forward, forward to a group in one click, a group saved or
/// updated from a reply), with the other options as settings (OP3).
/// </summary>
public class Release2600Tests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 1, 10, 0, TimeSpan.FromHours(5.5));

    private static RecipientGroup Team() => new()
    {
        Id = "team", Name = "Q3 review team", Pinned = true, AccountId = "work",
        To = "Rahul Mehta <rahul@client.com>, Anita Rao <anita@client.com>, Priya S <priya@client.com>, Vikram N <vikram@client.com>",
        Cc = "audit@client.com", LastUsed = Now.AddDays(-1),
    };

    private static RecipientGroup Family() => new()
    {
        Id = "family", Name = "Family", Pinned = true, AccountId = "home", SenderAddress = "krishna.home@gmail.com",
        To = "Maa <maa@home.in>, Baba <baba@home.in>, Riya <riya@home.in>", Cc = "Dada <dada@home.in>", LastUsed = Now.AddDays(-3),
    };

    private static RecipientGroupSettings Settings(params RecipientGroup[] groups)
    {
        var s = new RecipientGroupSettings();
        s.Groups.AddRange(groups);
        return s;
    }

    // ── OP3: the recommended options are the defaults ──

    [Fact]
    public void The_recommended_options_are_what_you_get_after_the_update()
    {
        var s = new RecipientGroupSettings();
        Assert.True(s.GroupsButton);
        Assert.True(s.NamesWhileTyping);
        Assert.Equal(GroupPlacement.AsInGroup, s.Placement);
        Assert.True(s.ChipsWhileEmpty);
        Assert.False(s.ForwardToGroup);
        Assert.Equal(GroupLinkMode.Exact, s.LinkMode);
    }

    [Fact]
    public void Settings_from_before_load_with_the_defaults_and_unknown_values_fall_back()
    {
        var old = JsonSerializer.Deserialize<AppSettings>("""{"RecipientGroups":{"KeepRecent":true,"Groups":[]}}""", AppSettings.Json)!;
        old.RecipientGroups.Normalise();
        Assert.True(old.RecipientGroups.GroupsButton);
        Assert.Equal(GroupLinkMode.Exact, old.RecipientGroups.LinkMode);

        var s = new RecipientGroupSettings { Placement = (GroupPlacement)9, LinkMode = (GroupLinkMode)7 };
        s.Normalise();
        Assert.Equal((GroupPlacement.AsInGroup, GroupLinkMode.Exact), (s.Placement, s.LinkMode));

        var kept = new AppSettings();
        kept.RecipientGroups.Placement = GroupPlacement.ChosenLine;
        kept.RecipientGroups.LinkMode = GroupLinkMode.Near;
        kept.RecipientGroups.ForwardToGroup = true;
        var back = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(kept, AppSettings.Json), AppSettings.Json)!;
        Assert.Equal((GroupPlacement.ChosenLine, GroupLinkMode.Near, true), (back.RecipientGroups.Placement, back.RecipientGroups.LinkMode, back.RecipientGroups.ForwardToGroup));
    }

    // ── RG9: add a group while you reply or forward ──

    [Fact]
    public void Adding_a_group_to_a_reply_adds_only_the_people_who_are_not_there_yet()
    {
        // Reply all: Rahul and Anita in To, the CFO in Cc.
        var m = RecipientGroups.Merge(Team(), "Rahul Mehta <rahul@client.com>, Anita Rao <anita@client.com>", "cfo@client.com", "", "to", GroupPlacement.AsInGroup);
        Assert.Equal((3, 2, 0), (m.Added, m.AlreadyThere, m.Own));
        Assert.Equal("Rahul Mehta <rahul@client.com>, Anita Rao <anita@client.com>, \"Priya S\" <priya@client.com>, \"Vikram N\" <vikram@client.com>".Replace("\"", ""), m.To.Replace("\"", ""));
        Assert.Equal("cfo@client.com, audit@client.com", m.Cc);
        Assert.Equal("", m.Bcc);
        Assert.Equal("Added 3 people from “Q3 review team” · 2 were already there", RecipientGroups.MergeText(Team(), m));
    }

    [Fact]
    public void Someone_already_on_another_line_stays_there_and_is_not_added_twice()
    {
        // Priya is in Cc of the reply; the group has her in To.
        var m = RecipientGroups.Merge(Team(), "rahul@client.com", "PRIYA@client.com", "", "to", GroupPlacement.AsInGroup);
        Assert.DoesNotContain("priya", m.To, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("PRIYA@client.com", m.Cc);
        Assert.Equal((3, 2), (m.Added, m.AlreadyThere));
    }

    [Fact]
    public void Your_own_addresses_are_left_out_and_nobody_is_removed()
    {
        var g = Team();
        g.Cc = "audit@client.com, me@work.com";
        var m = RecipientGroups.Merge(g, "someone.else@x.com", "", "boss@x.com", "to", GroupPlacement.AsInGroup, new[] { "ME@work.com" });
        Assert.Equal(1, m.Own);
        Assert.DoesNotContain("me@work.com", m.To + m.Cc + m.Bcc);
        Assert.StartsWith("someone.else@x.com, ", m.To);
        Assert.Equal("boss@x.com", m.Bcc);
    }

    [Fact]
    public void All_on_the_line_I_chose_puts_everyone_on_that_line()
    {
        var m = RecipientGroups.Merge(Team(), "", "", "", "bcc", GroupPlacement.ChosenLine);
        Assert.Equal(("", ""), (m.To, m.Cc));
        Assert.Equal(5, RecipientGroups.Count("", "", m.Bcc));
        // An unknown line name means To.
        Assert.Equal(5, RecipientGroups.Count(RecipientGroups.Merge(Team(), "", "", "", "subject", GroupPlacement.ChosenLine).To, "", ""));
    }

    [Fact]
    public void What_is_typed_on_a_line_stays_as_it_is_and_a_half_typed_name_is_not_a_person()
    {
        var m = RecipientGroups.Merge(Family(), "rah, ", "", "", "to", GroupPlacement.AsInGroup);
        Assert.StartsWith("rah, Maa <maa@home.in>", m.To.Replace("\"", ""));
        Assert.Equal(4, m.Added);
        // A second group goes in the same way; a group whose people are all there adds nobody.
        var again = RecipientGroups.Merge(Family(), m.To, m.Cc, m.Bcc, "to", GroupPlacement.AsInGroup);
        Assert.Equal((0, 4), (again.Added, again.AlreadyThere));
        Assert.Equal((m.To, m.Cc), (again.To, again.Cc));
        Assert.Equal("Everyone in “Family” is already in this email", RecipientGroups.MergeText(Family(), again));
        Assert.Equal("Added 1 person from “Family” · 1 was already there", RecipientGroups.MergeText(Family(), new GroupMerge("", "", "", 1, 1, 0)));
    }

    [Fact]
    public void A_pinned_group_is_found_by_its_name_and_a_recent_one_by_its_people()
    {
        var recent = new RecipientGroup { Id = "r", To = "Quentin Rao <quentin@rao.in>, Suresh <suresh@x.com>", LastUsed = Now };
        var s = Settings(Team(), Family(), recent);
        var hits = RecipientGroups.Suggest(s, "q3");
        Assert.Equal("team", Assert.Single(hits).GroupId);
        Assert.Equal(("Q3 review team", "group · 5 people", true), (hits[0].Label, hits[0].Detail, hits[0].Pinned));
        Assert.Equal("team", RecipientGroups.Suggest(s, "rev")[0].GroupId);          // a word of the name
        Assert.Equal(new[] { "r" }, RecipientGroups.Suggest(s, "quen").Select(h => h.GroupId));   // a person of a recent group
        Assert.Empty(RecipientGroups.Suggest(s, "maa"));                              // a pinned group is not found by its people
        Assert.Empty(RecipientGroups.Suggest(s, "q"));                                // one letter is too little
        s.NamesWhileTyping = false;
        Assert.Empty(RecipientGroups.Suggest(s, "q3"));
    }

    // ── RG10: forward to a group in one click ──

    [Fact]
    public void The_chips_are_the_pinned_groups_used_last_then_recent_ones_three_at_most()
    {
        var recent1 = new RecipientGroup { Id = "r1", To = "a@x.com, b@x.com", LastUsed = Now };
        var recent2 = new RecipientGroup { Id = "r2", To = "c@x.com, d@x.com", LastUsed = Now.AddHours(-1) };
        var s = Settings(Family(), recent1, Team(), recent2);
        Assert.Equal(new[] { "team", "family", "r1" }, RecipientGroups.Chips(s).Select(g => g.Id));
        Assert.Equal(new[] { "team", "family", "r1", "r2" }, RecipientGroups.Chips(s, 9).Select(g => g.Id));
        s.ChipsWhileEmpty = false;
        Assert.Empty(RecipientGroups.Chips(s));
        Assert.Equal("Forward to", RecipientGroups.ChipRowWords(ComposeMode.Forward));
        Assert.Equal("Send to", RecipientGroups.ChipRowWords(ComposeMode.New));
    }

    [Fact]
    public void A_forward_keeps_its_account_and_one_line_offers_the_groups_usual_address()
    {
        var accounts = new List<Account>
        {
            new() { Id = "work", Email = "krishna@work.com", Enabled = true },
            new() { Id = "home", Email = "krishna@gmail.com", Enabled = true, SenderAliases = { new SenderAlias { Email = "krishna.home@gmail.com", Name = "Krishna" } } },
        };
        var usual = RecipientGroups.UsualFrom(Family(), accounts, "work", "");
        Assert.Equal(("home", "krishna.home@gmail.com"), (usual!.Value.Account.Id, usual.Value.Address));
        Assert.Equal("Family usually hears from krishna.home@gmail.com", RecipientGroups.UsualFromText(Family(), usual.Value.Address));
        // Already writing from it: nothing to offer.
        Assert.Null(RecipientGroups.UsualFrom(Family(), accounts, "home", "Krishna.Home@gmail.com"));
        Assert.Null(RecipientGroups.UsualFrom(Team(), accounts, "work", ""));
        // The same account but another of its addresses is offered too.
        Assert.Equal("krishna.home@gmail.com", RecipientGroups.UsualFrom(Family(), accounts, "home", "")!.Value.Address);
        // An address the account can no longer send as: its own address is offered.
        accounts[1].SenderAliases.Clear();
        Assert.Equal("krishna@gmail.com", RecipientGroups.UsualFrom(Family(), accounts, "work", "")!.Value.Address);
        // An account that is gone or switched off cannot be switched to.
        accounts[1].Enabled = false;
        Assert.Null(RecipientGroups.UsualFrom(Family(), accounts, "work", ""));
    }

    // ── RG11: save a new group, or update one, from a reply ──

    [Fact]
    public void A_reply_all_to_exactly_a_saved_group_is_linked_by_itself_whatever_lines_they_are_on()
    {
        var s = Settings(Team(), Family());
        // The same five people, but Rahul wrote the email: he is alone in To and the rest are in Cc.
        var linked = RecipientGroups.Match(s, "rahul@client.com", "anita@client.com, priya@client.com, VIKRAM@client.com, audit@client.com", "");
        Assert.Equal("team", linked?.Id);
        Assert.Equal(GroupChipState.Linked, RecipientGroups.ChipState(s, linked, "rahul@client.com", "anita@client.com, priya@client.com, vikram@client.com, audit@client.com", "", sameLines: false));
        Assert.Equal("Group: Q3 review team ▾", RecipientGroups.ChipText(GroupChipState.Linked, linked));
        // One person fewer is not the group (the default: nothing is guessed).
        Assert.Null(RecipientGroups.Match(s, "rahul@client.com", "anita@client.com, priya@client.com, audit@client.com", ""));
        // A recent group never links by itself.
        s.Groups.Add(new RecipientGroup { Id = "r", To = "x@x.com, y@x.com", LastUsed = Now });
        Assert.Null(RecipientGroups.Match(s, "x@x.com, y@x.com", "", ""));
    }

    [Fact]
    public void Also_when_one_or_two_people_differ_and_never_by_itself_are_settings()
    {
        var s = Settings(Team(), Family());
        const string oneLess = "rahul@client.com, anita@client.com, priya@client.com, audit@client.com";
        s.LinkMode = GroupLinkMode.Near;
        Assert.Equal("team", RecipientGroups.Match(s, oneLess, "", "")?.Id);
        Assert.Equal("team", RecipientGroups.Match(s, oneLess + ", new@client.com", "", "")?.Id);                 // one out, one in
        Assert.Null(RecipientGroups.Match(s, "rahul@client.com, anita@client.com, a@x.com, b@x.com, c@x.com", "", ""));   // three differ
        Assert.Null(RecipientGroups.Match(s, "maa@home.in, x@x.com", "", ""));                                    // too little in common
        // An exact group wins over a near one.
        Assert.Equal("family", RecipientGroups.Match(s, "maa@home.in, baba@home.in, riya@home.in, dada@home.in", "", "")?.Id);
        s.LinkMode = GroupLinkMode.Never;
        Assert.Null(RecipientGroups.Match(s, Team().To, Team().Cc, ""));
    }

    [Fact]
    public void The_chip_says_changed_when_someone_is_added_or_removed()
    {
        var s = Settings(Team());
        var g = s.Groups[0];
        const string changedTo = "rahul@client.com, anita@client.com, vikram@client.com, neha@client.com";
        Assert.Equal(GroupChipState.Changed, RecipientGroups.ChipState(s, g, changedTo, "audit@client.com", "", sameLines: false));
        Assert.Equal("Group: Q3 review team · changed ▾", RecipientGroups.ChipText(GroupChipState.Changed, g));
        Assert.Equal("+1 −1", RecipientGroups.ChangeBadge(RecipientGroups.LinkChanges(g, changedTo, "audit@client.com", "", sameLines: false)));
        // Only moved between lines: a change for an email started from the group, not for a reply linked by its people.
        const string moved = "rahul@client.com, anita@client.com, priya@client.com";
        Assert.Equal(GroupChipState.Linked, RecipientGroups.ChipState(s, g, moved, "vikram@client.com, audit@client.com", "", sameLines: false));
        Assert.Equal(GroupChipState.Changed, RecipientGroups.ChipState(s, g, moved, "vikram@client.com, audit@client.com", "", sameLines: true));
    }

    [Fact]
    public void People_who_are_no_group_yet_get_save_as_group_and_one_person_gets_no_chip()
    {
        var s = Settings(Team());
        Assert.Equal(GroupChipState.Offer, RecipientGroups.ChipState(s, null, "a@x.com, b@x.com", "", "", false));
        Assert.Equal("Save as group ▾", RecipientGroups.ChipText(GroupChipState.Offer, null));
        Assert.Equal("Save these 2 people as a group…", RecipientGroups.SavePeopleWords("a@x.com, b@x.com", "", ""));
        Assert.Equal(GroupChipState.None, RecipientGroups.ChipState(s, null, "a@x.com", "", "", false));
        Assert.Equal(GroupChipState.None, RecipientGroups.ChipState(s, null, "", "", "", false));
        Assert.Equal("", RecipientGroups.ChipText(GroupChipState.None, null));
        // "Every email, also to one person" (RG8) brings the chip for one person too.
        s.RememberSingle = true;
        Assert.Equal(GroupChipState.Offer, RecipientGroups.ChipState(s, null, "a@x.com", "", "", false));
        Assert.Equal("Save this person as a group…", RecipientGroups.SavePeopleWords("a@x.com", "", ""));
    }

    [Fact]
    public void Updating_a_group_you_pick_shows_what_changes_and_undo_puts_it_back_exactly()
    {
        var s = Settings(Family(), Team());
        var family = s.Groups[0];
        family.To = "Maa <maa@home.in>, Baba <baba@home.in>, Mama <mama@home.in>";
        family.Cc = "";
        family.AskOnChange = false;
        Assert.Equal("Update “Family” with these recipients?", RecipientGroups.UpdateQuestion(family));
        var lines = RecipientGroups.UpdateLines(family, "Maa <maa@home.in>, Baba <baba@home.in>, Riya <riya@home.in>", "Dada <dada@home.in>", "");
        Assert.Equal(new[] { ("Added", "Riya, Dada"), ("Removed", "Mama"), ("Stay", "Maa, Baba") }, lines);
        // Nobody removed: no "Removed" line.
        Assert.Equal(new[] { "Added", "Stay" }, RecipientGroups.UpdateLines(family, family.To + ", new@x.com", "", "").Select(l => l.Kind));

        var before = family.Clone();
        RecipientGroups.Update(family, "maa@home.in, riya@home.in", "dada@home.in", "");
        Assert.Equal("Updated “Family”", RecipientGroups.UpdatedText(family));
        RecipientGroups.Restore(s, before);
        var back = RecipientGroups.Find(s, "family")!;
        Assert.Equal((before.To, before.Cc, before.Name, true, false), (back.To, back.Cc, back.Name, back.Pinned, back.AskOnChange));
        Assert.Equal(2, s.Groups.Count);
        // "Update another group" lists every saved group but the linked one.
        Assert.Equal(new[] { "team" }, RecipientGroups.UpdateChoices(s, back).Select(g => g.Id));
        Assert.Equal(new[] { "family", "team" }, RecipientGroups.UpdateChoices(s, null).Select(g => g.Id));
    }

    [Fact]
    public void A_drafts_group_link_is_kept_on_this_PC_by_its_message_id_and_never_in_the_email()
    {
        using var dir = new TempDir();
        var (store, _, _) = Rows.NewStore(dir);
        Assert.Null(store.GetDraftGroup("<d1@magpie>"));
        store.RememberDraftGroup("<d1@magpie>", "team", sameLines: false);
        Assert.Equal(("team", false), store.GetDraftGroup("d1@magpie"));
        store.RememberDraftGroup("<d1@magpie>", "family", sameLines: true);          // linked to another group later
        Assert.Equal(("family", true), store.GetDraftGroup("<d1@magpie>"));
        store.RememberDraftGroup("<d1@magpie>", MailEngine.NoGroupMark, false);     // "Not a group for this email" is kept too
        Assert.Equal((MailEngine.NoGroupMark, false), store.GetDraftGroup("<d1@magpie>"));
        store.RememberDraftGroup("<d1@magpie>", "", false);                          // no link at all
        Assert.Null(store.GetDraftGroup("<d1@magpie>"));

        // The link is not written into the email.
        var account = new Account { Id = "A", Email = "me@work.com", DisplayName = "Me" };
        var d = new Draft { AccountId = "A", To = "rahul@client.com", Subject = "Hello", Html = "<p>Hi</p>", GroupId = "team-id-123", GroupSameLines = true };
        var mime = System.Text.Encoding.UTF8.GetString(Composer.ToBytes(Composer.BuildForDraft(d, account)));
        Assert.DoesNotContain("team-id-123", mime);
    }
    [Fact]
    public void A_draft_rebuilt_from_its_saved_copy_keeps_its_group_link_when_it_is_saved_again()
    {
        // What the upload of an offline draft does after its window closed: the draft is rebuilt from the email kept
        // on this PC — which never holds the link — and saved again.
        using var dir = new TempDir();
        using var engine = new MailEngine(new AppPaths(dir.Path), new FakeProtector());
        engine.Config.Accounts.Add(new Account { Id = "A", Email = "me@work.com", DisplayName = "Me" });
        engine.Config.RecipientGroups.Groups.Add(Team());

        var d = new Draft { AccountId = "A", To = "rahul@client.com, anita@client.com", Subject = "Q3", Html = "<p>Hi</p>", GroupId = "team", GroupSameLines = true };
        var id = engine.SaveLocalDraft(d, pendingUpload: true);
        var rebuilt = engine.OpenLocalDraft(id)!;
        Assert.Equal(("team", true), (rebuilt.GroupId, rebuilt.GroupSameLines));
        engine.SaveLocalDraft(rebuilt, pendingUpload: true);
        Assert.Equal(("team", true), engine.Store.GetDraftGroup(d.MessageId));
        Assert.Equal("team", engine.DraftGroup(engine.OpenLocalDraft(id)!)?.Group.Id);

        // "Not a group for this email" survives the same way.
        var off = new Draft { AccountId = "A", To = Team().To, Cc = Team().Cc, Subject = "Other", Html = "<p>Hi</p>", GroupId = MailEngine.NoGroupMark };
        var offId = engine.SaveLocalDraft(off, pendingUpload: true);
        var offRebuilt = engine.OpenLocalDraft(offId)!;
        engine.SaveLocalDraft(offRebuilt, pendingUpload: true);
        Assert.True(engine.DraftSaysNoGroup(engine.OpenLocalDraft(offId)!));
        Assert.Null(engine.DraftGroup(engine.OpenLocalDraft(offId)!));

        // A window that took the link away on purpose (Undo of adding a group) still clears it.
        var cleared = engine.OpenLocalDraft(id)!;
        cleared.GroupId = "";
        cleared.GroupSameLines = false;
        engine.Store.RememberDraftGroup(cleared.MessageId, "", false);
        Assert.Null(engine.DraftGroup(engine.OpenLocalDraft(id)!));
    }
}
