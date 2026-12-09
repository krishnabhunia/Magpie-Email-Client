using System.Collections.ObjectModel;
using System.Windows;
using Magpie.App.Services;
using Magpie.App.Views;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Design RG10: one group chip under an empty To.</summary>
public sealed record GroupChipItem(RecipientGroup Group, string Name, string Count, string Tip);

/// <summary>
/// Designs RG3 / RG4 and RG9–RG11: the recipient group of a message being written — its chip above To (linked,
/// changed, or "Save as group"), a group added from Groups ▾ or by typing its name, the one-click chips while To is
/// empty, and the question when the people changed.
/// </summary>
public partial class ComposeViewModel
{
    /// <summary>The saved group this message is linked to; null when it is none (yet).</summary>
    public RecipientGroup? Group { get; private set; }
    /// <summary>The message was started from the group itself, so moving someone between To, Cc and Bcc is a change too.</summary>
    private bool _groupSameLines;
    private bool _groupAsked;
    /// <summary>"Not a group for this email" was chosen: the draft is not linked again by itself when it is reopened.</summary>
    private bool _groupOff;
    private Action? _groupUndo;
    /// <summary>The group last added here whose usual From is offered (RG10).</summary>
    private RecipientGroup? _groupFromOffer;

    public GroupChipState GroupState { get; private set; }
    /// <summary>The chip shows: linked, changed, or "Save as group ▾".</summary>
    public bool HasGroup => GroupState != GroupChipState.None;
    public bool GroupIsLinked => GroupState == GroupChipState.Linked;
    public bool GroupIsChanged => GroupState == GroupChipState.Changed;
    public bool GroupIsOffer => GroupState == GroupChipState.Offer;
    public string GroupChip => RecipientGroups.ChipText(GroupState, Group);
    public string GroupTip => Group == null ? "Save these people as a group, or update one" : GroupActions.Tip(Group);

    /// <summary>Design RG9 A: "Groups ▾" beside To, Cc and Bcc (a switch in Settings).</summary>
    public bool ShowGroupsButton => GroupActions.Settings.GroupsButton;

    /// <summary>"Added 3 people from “Q3 review team” · 2 were already there" / "Updated “Family”", with Undo.</summary>
    public string GroupStatus { get; private set; } = "";
    public bool HasGroupStatus => GroupStatus.Length > 0;
    public bool CanUndoGroupStatus => _groupUndo != null;

    /// <summary>Design RG10 A: the chips under To while it is empty.</summary>
    public ObservableCollection<GroupChipItem> GroupChips { get; } = new();
    public bool ShowGroupChips => GroupChips.Count > 0 && string.IsNullOrWhiteSpace(To);
    public string GroupChipsLabel => RecipientGroups.ChipRowWords(_draft.Mode);

    /// <summary>"Family usually hears from krishna.home@gmail.com" + Switch (RG10).</summary>
    public string GroupFromHint { get; private set; } = "";
    public bool HasGroupFromHint => GroupFromHint.Length > 0;

    /// <summary>The window redraws its recipient pills after To / Cc / Bcc were set from here.</summary>
    public event Action? RecipientsSet;

    /// <summary>
    /// A message started from a group (New message ▾, Contacts › Groups, Same people, Forward to group) or linked to
    /// one again when its draft is reopened. A one-off set of people that is no saved group is not a link.
    /// </summary>
    public void SetGroup(RecipientGroup group, bool sameLines = true)
    {
        Group = RecipientGroups.Find(GroupActions.Settings, group.Id);
        _groupSameLines = Group != null && sameLines;
        RefreshGroup();
    }

    /// <summary>
    /// When the window opens (design RG11): a draft gets back the group it was linked to; a reply, a forward or a
    /// prefilled message is linked by itself when its people are a saved group, as Settings says.
    /// </summary>
    private void StartGroupLink()
    {
        try
        {
            RebuildGroupChips();
            if (_e.DraftSaysNoGroup(_draft)) _groupOff = true;
            else if (_e.DraftGroup(_draft) is { } kept) { Group = kept.Group; _groupSameLines = kept.SameLines; }
            else Group = RecipientGroups.Match(GroupActions.Settings, To ?? "", Cc ?? "", Bcc ?? "");
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: link at start", ex); }
        RefreshGroup();
    }

    private void RebuildGroupChips()
    {
        GroupChips.Clear();
        foreach (var g in RecipientGroups.Chips(GroupActions.Settings))
            GroupChips.Add(new GroupChipItem(g, RecipientGroups.DisplayName(g), RecipientGroups.Count(g).ToString(), GroupActions.Tip(g)));
    }

    /// <summary>Called whenever To, Cc or Bcc changed, and after anything that touches the group.</summary>
    private void RefreshGroup()
    {
        try
        {
            var s = GroupActions.Settings;
            if (Group != null) Group = RecipientGroups.Find(s, Group.Id);   // a group deleted meanwhile is no link any more
            GroupState = RecipientGroups.ChipState(s, Group, To ?? "", Cc ?? "", Bcc ?? "", _groupSameLines);
            var usual = _groupFromOffer != null && Group?.Id == _groupFromOffer.Id
                ? RecipientGroups.UsualFrom(Group, _e.Accounts, From?.Id ?? "", SelectedSender?.Address ?? "") : null;
            GroupFromHint = usual is { } u && Group != null ? RecipientGroups.UsualFromText(Group, u.Address) : "";
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: chip", ex); }
        foreach (var name in new[] { nameof(Group), nameof(GroupState), nameof(HasGroup), nameof(GroupIsLinked), nameof(GroupIsChanged), nameof(GroupIsOffer),
                     nameof(GroupChip), nameof(GroupTip), nameof(ShowGroupChips), nameof(GroupChipsLabel), nameof(GroupFromHint), nameof(HasGroupFromHint), nameof(ShowGroupsButton) })
            OnPropertyChanged(name);
    }

    /// <summary>
    /// The group link of this message changed (linked, updated, saved as new, undone): that is an edit even when no
    /// address changed, so the draft is saved and the link goes with it.
    /// </summary>
    private void GroupLinkChanged()
    {
        RefreshGroup();
        MarkEdited();
    }

    private void SetGroupStatus(string text, Action? undo)
    {
        GroupStatus = text;
        _groupUndo = undo;
        OnPropertyChanged(nameof(GroupStatus));
        OnPropertyChanged(nameof(HasGroupStatus));
        OnPropertyChanged(nameof(CanUndoGroupStatus));
    }

    public void UndoGroupStatus()
    {
        var undo = _groupUndo;
        SetGroupStatus("", null);
        try { undo?.Invoke(); }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: undo", ex); }
        RefreshGroup();
        RecipientsSet?.Invoke();
    }

    private void SetRecipients(string to, string cc, string bcc)
    {
        To = to;
        Cc = cc;
        Bcc = bcc;
        RecipientsSet?.Invoke();
    }

    /// <summary>
    /// Design RG9: the people of <paramref name="group"/> go into this email — nobody twice, your own addresses left
    /// out, nobody removed. <paramref name="line"/> is the line whose Groups ▾ was used. A message that is no group
    /// yet becomes linked to this one; Undo puts the lines and the link back.
    /// </summary>
    public GroupMerge? AddGroup(RecipientGroup group, string line)
    {
        try
        {
            var s = GroupActions.Settings;
            var before = (To, Cc, Bcc, Group, _groupSameLines, _groupFromOffer, _groupOff);
            var merge = RecipientGroups.Merge(group, To ?? "", Cc ?? "", Bcc ?? "", line, s.Placement, _e.MyAddresses);
            SetRecipients(merge.To, merge.Cc, merge.Bcc);
            if (Group == null && RecipientGroups.Find(s, group.Id) is { } saved)
            {
                Group = saved;
                _groupSameLines = false;
                _groupFromOffer = saved;
                _groupOff = false;
            }
            SetGroupStatus(RecipientGroups.MergeText(group, merge), () =>
            {
                (Group, _groupSameLines, _groupFromOffer, _groupOff) = (before.Group, before._groupSameLines, before._groupFromOffer, before._groupOff);
                SetRecipients(before.To, before.Cc, before.Bcc);
                MarkEdited();
            });
            GroupLinkChanged();
            return merge;
        }
        catch (Exception ex)
        {
            Magpie.Core.Log.Error("recipient groups: add to an email", ex);
            return null;
        }
    }

    /// <summary>RG10: write this email from the address the group usually hears from.</summary>
    public void SwitchToGroupFrom()
    {
        if (Group == null || RecipientGroups.UsualFrom(Group, _e.Accounts, From?.Id ?? "", SelectedSender?.Address ?? "") is not { } usual) return;
        var account = Accounts.FirstOrDefault(a => a.Id == usual.Account.Id);
        if (account == null) return;
        if (!ReferenceEquals(From, account)) From = account;
        RefreshSenderIdentities(usual.Address);
        RefreshGroup();
    }

    /// <summary>What an update of <paramref name="group"/> with this email's people would change (the chip's "+1 −1").</summary>
    public GroupChanges GroupChangesFor(RecipientGroup group) =>
        RecipientGroups.LinkChanges(group, To ?? "", Cc ?? "", Bcc ?? "", ReferenceEquals(group, Group) && _groupSameLines);

    /// <summary>
    /// RG11 "Update “…”" (the linked group, at once) and "Update another group ▸" (after the window that shows what
    /// changes): the group takes this email's people and the email is linked to it. Undo puts the group back exactly.
    /// </summary>
    public void UpdateGroup(RecipientGroup group, bool ask)
    {
        var owner = OwnerWindow();
        try
        {
            var s = GroupActions.Settings;
            if (RecipientGroups.Find(s, group.Id) is not { } saved) return;
            var (to, cc, bcc) = (To ?? "", Cc ?? "", Bcc ?? "");
            if (RecipientGroups.Count(to, cc, bcc) == 0) { Ui.Error("Update group", "Add at least one person first.", owner); return; }
            if (ask && !GroupDialogs.AskUpdate(owner, saved, RecipientGroups.UpdateLines(saved, to, cc, bcc))) return;
            var problem = saved.Pinned ? RecipientGroups.EditProblem(s, saved, saved.Name, to, cc, bcc) : "";
            if (problem.Length > 0) { Ui.Error("Update group", problem, owner); return; }
            var before = saved.Clone();
            var link = (Group, _groupSameLines);
            RecipientGroups.Update(saved, to, cc, bcc);
            _e.SaveRecipientGroups();
            Group = saved;
            _groupSameLines = true;
            _groupOff = false;
            _groupAsked = true;   // the question at Send is answered
            SetGroupStatus(RecipientGroups.UpdatedText(saved), () =>
            {
                RecipientGroups.Restore(GroupActions.Settings, before);
                _e.SaveRecipientGroups();
                (Group, _groupSameLines) = link;
                _groupAsked = false;
                MarkEdited();
            });
            GroupLinkChanged();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: update from an email", ex); }
    }

    /// <summary>RG11 "Save as a new group…" / "Save these 4 people as a group…": asks the name, pins, and links this email to it.</summary>
    public void SaveGroupAsNew()
    {
        var owner = OwnerWindow();
        try
        {
            var people = new RecipientGroup { AccountId = From?.Id ?? "", SenderAddress = SelectedSender?.Address ?? "", To = To ?? "", Cc = Cc ?? "", Bcc = Bcc ?? "", LastSubject = Subject ?? "" };
            var twins = RecipientGroups.Twins(GroupActions.Settings, people);
            var link = (Group, _groupSameLines);
            if (GroupActions.SaveAs(owner, people, "Save as a new group") is not { } created) return;
            Group = created;
            _groupSameLines = true;
            _groupOff = false;
            _groupAsked = true;
            SetGroupStatus(RecipientGroups.SavedText(created), () =>
            {
                RecipientGroups.UndoSave(GroupActions.Settings, created.Id, twins);
                _e.SaveRecipientGroups();
                (Group, _groupSameLines) = link;
                _groupAsked = false;
                MarkEdited();
            });
            GroupLinkChanged();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: save from an email", ex); }
    }

    /// <summary>RG11 "Not a group for this email": the link goes; the people stay.</summary>
    public void UnlinkGroup()
    {
        Group = null;
        _groupSameLines = false;
        _groupFromOffer = null;
        _groupOff = true;
        _groupAsked = true;
        SetGroupStatus("", null);
        RefreshGroup();
        MarkEdited();
    }

    private ComposeWindow? OwnerWindow() =>
        Application.Current.Windows.OfType<ComposeWindow>().FirstOrDefault(w => ReferenceEquals(w.DataContext, this));

    /// <summary>
    /// Designs RG4 C / RG11: asked once, at Send (and when the window closes as a draft), when the recipients differ
    /// from the saved group this message is linked to — also for a reply or a forward. The email goes out whatever
    /// the answer.
    /// </summary>
    public void AskAboutGroupChanges(string to, string cc, string bcc)
    {
        var owner = OwnerWindow();
        if (_groupAsked || Group == null) return;
        try
        {
            var s = GroupActions.Settings;
            // Only a group that is saved (pinned or recent) and still there; a one-off "same people" has nothing to update.
            if (RecipientGroups.Find(s, Group.Id) is not { } saved || !saved.AskOnChange) return;
            var changes = RecipientGroups.LinkChanges(saved, to, cc, bcc, _groupSameLines);
            if (!changes.Any) return;
            _groupAsked = true;
            var (answer, dontAsk) = GroupDialogs.AskChanges(owner, saved, changes);
            if (dontAsk) saved.AskOnChange = false;
            if (answer == GroupChangeAnswer.Update) RecipientGroups.Update(saved, to, cc, bcc);
            else if (answer == GroupChangeAnswer.SaveAsNew)
            {
                var people = new RecipientGroup { AccountId = From?.Id ?? saved.AccountId, SenderAddress = SelectedSender?.Address ?? "", To = to, Cc = cc, Bcc = bcc, LastSubject = Subject };
                if (GroupActions.SaveAs(owner, people, "Save as a new group") is { } created) { Group = created; _groupSameLines = true; }
            }
            if (dontAsk || answer == GroupChangeAnswer.Update) AppServices.Engine.SaveRecipientGroups();
            RefreshGroup();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: ask about changes", ex); }
    }

    /// <summary>The same question when the window closes and the message is kept as a draft.</summary>
    public void AskAboutGroupChangesNow() => AskAboutGroupChanges(To, Cc, Bcc);

    /// <summary>The link goes with the draft (kept on this PC by the draft's Message-ID, never in the email).</summary>
    private void StampGroupLink()
    {
        _draft.GroupId = Group?.Id ?? (_groupOff ? Magpie.Core.MailEngine.NoGroupMark : "");
        _draft.GroupSameLines = Group != null && _groupSameLines;
    }

    /// <summary>The people of the message just queued, for "Email them again" on the Sent bar (RG1, RG5 place 5).</summary>
    private static RecipientGroup PeopleOf(Draft d) =>
        new() { AccountId = d.AccountId, SenderAddress = d.SenderAddress, To = RecipientGroups.Clean(d.To), Cc = RecipientGroups.Clean(d.Cc), Bcc = RecipientGroups.Clean(d.Bcc), LastSubject = d.Subject };
}
