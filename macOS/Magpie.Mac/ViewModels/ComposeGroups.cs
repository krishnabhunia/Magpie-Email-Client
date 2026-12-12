using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.ViewModels;

/// <summary>Design RG10: one group chip under an empty To.</summary>
public sealed record GroupChipItem(RecipientGroup Group, string Name, string Count, string Tip);

/// <summary>
/// Designs RG3 / RG4 and RG9–RG11 on the Mac: the recipient group of a message being written — its chip above To
/// (linked, changed, or "Save as group"), a group added from Groups ▾, the one-click chips while To is empty, and
/// the question when the people changed.
/// </summary>
public sealed partial class ComposeViewModel
{
    /// <summary>The saved group this message is linked to; null when it is none (yet).</summary>
    public RecipientGroup? Group { get; private set; }
    /// <summary>The message was started from the group itself, so moving someone between To, Cc and Bcc is a change too.</summary>
    private bool _groupSameLines;
    private bool _groupAsked;
    /// <summary>"Not a group for this email" was chosen: the draft is not linked again by itself when it is reopened.</summary>
    private bool _groupOff;
    private Action? _groupUndo;
    private RecipientGroup? _groupFromOffer;

    public GroupChipState GroupState { get; private set; }
    public bool HasGroup => GroupState != GroupChipState.None;
    public bool GroupIsLinked => GroupState == GroupChipState.Linked;
    public bool GroupIsChanged => GroupState == GroupChipState.Changed;
    public bool GroupIsOffer => GroupState == GroupChipState.Offer;
    public string GroupChip => RecipientGroups.ChipText(GroupState, Group);
    public string GroupTip => Group == null ? "Save these people as a group, or update one" : MacGroups.Tip(Group);

    /// <summary>Design RG9 A: "Groups ▾" beside To, Cc and Bcc.</summary>
    public bool ShowGroupsButton => MacGroups.Settings.GroupsButton;
    public bool ShowGroupsButtonCcBcc => ShowGroupsButton && ShowCcBcc;

    public string GroupStatus { get; private set; } = "";
    public bool HasGroupStatus => GroupStatus.Length > 0;
    public bool CanUndoGroupStatus => _groupUndo != null;

    /// <summary>Design RG10 A: the chips under To while it is empty.</summary>
    public System.Collections.ObjectModel.ObservableCollection<GroupChipItem> GroupChips { get; } = new();
    public bool ShowGroupChips => GroupChips.Count > 0 && string.IsNullOrWhiteSpace(To);
    public string GroupChipsLabel => RecipientGroups.ChipRowWords(_draft.Mode);

    public string GroupFromHint { get; private set; } = "";
    public bool HasGroupFromHint => GroupFromHint.Length > 0;

    /// <summary>
    /// A message started from a group (New message ▾, Same people, Email them again) or linked to one again when its
    /// draft is reopened. A one-off set of people that is no saved group is not a link.
    /// </summary>
    public void SetGroup(RecipientGroup group, bool sameLines = true)
    {
        Group = RecipientGroups.Find(MacGroups.Settings, group.Id);
        _groupSameLines = Group != null && sameLines;
        RefreshGroup();
    }

    /// <summary>
    /// When the window opens (design RG11): a draft gets back the group it was linked to; a reply, a forward or a
    /// prefilled message is linked by itself when its people are a saved group, as the setting says.
    /// </summary>
    private void StartGroupLink()
    {
        try
        {
            RebuildGroupChips();
            if (_engine.DraftSaysNoGroup(_draft)) _groupOff = true;
            else if (_engine.DraftGroup(_draft) is { } kept) { Group = kept.Group; _groupSameLines = kept.SameLines; }
            else Group = RecipientGroups.Match(MacGroups.Settings, To ?? "", Cc ?? "", Bcc ?? "");
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: link at start", ex); }
        RefreshGroup();
    }

    private void RebuildGroupChips()
    {
        GroupChips.Clear();
        foreach (var g in RecipientGroups.Chips(MacGroups.Settings))
            GroupChips.Add(new GroupChipItem(g, RecipientGroups.DisplayName(g), RecipientGroups.Count(g).ToString(), MacGroups.Tip(g)));
    }

    /// <summary>Called whenever To, Cc or Bcc changed, and after anything that touches the group.</summary>
    private void RefreshGroup()
    {
        try
        {
            var s = MacGroups.Settings;
            if (Group != null) Group = RecipientGroups.Find(s, Group.Id);   // a group deleted meanwhile is no link any more
            GroupState = RecipientGroups.ChipState(s, Group, To ?? "", Cc ?? "", Bcc ?? "", _groupSameLines);
            var usual = _groupFromOffer != null && Group?.Id == _groupFromOffer.Id
                ? RecipientGroups.UsualFrom(Group, _engine.Accounts, From?.Id ?? "", SelectedSender?.Address ?? "") : null;
            GroupFromHint = usual is { } u && Group != null ? RecipientGroups.UsualFromText(Group, u.Address) : "";
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: chip", ex); }
        foreach (var name in new[] { nameof(Group), nameof(GroupState), nameof(HasGroup), nameof(GroupIsLinked), nameof(GroupIsChanged), nameof(GroupIsOffer),
                     nameof(GroupChip), nameof(GroupTip), nameof(ShowGroupChips), nameof(GroupChipsLabel), nameof(GroupFromHint), nameof(HasGroupFromHint),
                     nameof(ShowGroupsButton), nameof(ShowGroupsButtonCcBcc) })
            OnPropertyChanged(name);
    }

    /// <summary>
    /// The group link of this message changed (linked, updated, saved as new, undone): that is an edit even when no
    /// address changed, so the draft is saved and the link goes with it.
    /// </summary>
    private void GroupLinkChanged()
    {
        RefreshGroup();
        Dirty = true;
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
    }

    private void SetRecipients(string to, string cc, string bcc)
    {
        To = to;
        Cc = cc;
        Bcc = bcc;
        if (Cc.Length > 0 || Bcc.Length > 0) ShowCcBcc = true;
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
            var s = MacGroups.Settings;
            var before = (To, Cc, Bcc, Group, _groupSameLines, _groupFromOffer, _groupOff);
            var merge = RecipientGroups.Merge(group, To ?? "", Cc ?? "", Bcc ?? "", line, s.Placement, _engine.MyAddresses);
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
                Dirty = true;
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
        if (Group == null || RecipientGroups.UsualFrom(Group, _engine.Accounts, From?.Id ?? "", SelectedSender?.Address ?? "") is not { } usual) return;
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
    /// RG11 "Update “…”" (the linked group, at once) and "Update another group ▸" (after the question that shows what
    /// changes): the group takes this email's people and the email is linked to it. Undo puts the group back exactly.
    /// </summary>
    public async Task UpdateGroupAsync(RecipientGroup group, bool ask)
    {
        try
        {
            var s = MacGroups.Settings;
            if (RecipientGroups.Find(s, group.Id) is not { } saved) return;
            var (to, cc, bcc) = (To ?? "", Cc ?? "", Bcc ?? "");
            if (RecipientGroups.Count(to, cc, bcc) == 0) { await Dialogs.Info("Update group", "Add at least one person first."); return; }
            if (ask)
            {
                var text = string.Join("\n", RecipientGroups.UpdateLines(saved, to, cc, bcc).Select(l => $"{l.Kind}: {l.Text}"));
                var update = RecipientGroups.UpdateButton(saved);
                if (await Dialogs.Ask(RecipientGroups.UpdateQuestion(saved), text, new[] { "Cancel", update }) != update) return;
            }
            var problem = saved.Pinned ? RecipientGroups.EditProblem(s, saved, saved.Name, to, cc, bcc) : "";
            if (problem.Length > 0) { await Dialogs.Info("Update group", problem); return; }
            var before = saved.Clone();
            var link = (Group, _groupSameLines);
            RecipientGroups.Update(saved, to, cc, bcc);
            _engine.SaveRecipientGroups();
            Group = saved;
            _groupSameLines = true;
            _groupOff = false;
            _groupAsked = true;   // the question at Send is answered
            SetGroupStatus(RecipientGroups.UpdatedText(saved), () =>
            {
                RecipientGroups.Restore(MacGroups.Settings, before);
                _engine.SaveRecipientGroups();
                (Group, _groupSameLines) = link;
                _groupAsked = false;
                Dirty = true;
            });
            GroupLinkChanged();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: update from an email", ex); }
    }

    /// <summary>RG11 "Save as a new group…" / "Save these 4 people as a group…": asks the name, pins, and links this email to it.</summary>
    public async Task SaveGroupAsNewAsync()
    {
        try
        {
            var people = new RecipientGroup { AccountId = From?.Id ?? "", SenderAddress = SelectedSender?.Address ?? "", To = RecipientGroups.Clean(To ?? ""), Cc = RecipientGroups.Clean(Cc ?? ""), Bcc = RecipientGroups.Clean(Bcc ?? ""), LastSubject = Subject ?? "" };
            var twins = RecipientGroups.Twins(MacGroups.Settings, people);
            var link = (Group, _groupSameLines);
            if (await MacGroups.SaveAsAsync(people, null, "Save as a new group") is not { } created) return;
            Group = created;
            _groupSameLines = true;
            _groupOff = false;
            _groupAsked = true;
            SetGroupStatus(RecipientGroups.SavedText(created), () =>
            {
                RecipientGroups.UndoSave(MacGroups.Settings, created.Id, twins);
                _engine.SaveRecipientGroups();
                (Group, _groupSameLines) = link;
                _groupAsked = false;
                Dirty = true;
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
        Dirty = true;
    }

    /// <summary>The link goes with the draft (kept on this Mac by the draft's Message-ID, never in the email).</summary>
    private void StampGroupLink()
    {
        _draft.GroupId = Group?.Id ?? (_groupOff ? Magpie.Core.MailEngine.NoGroupMark : "");
        _draft.GroupSameLines = Group != null && _groupSameLines;
    }

    /// <summary>
    /// Designs RG4 C / RG11: asked once, at Send (and when the message is kept as a draft on closing), when the
    /// recipients differ from the saved group this message is linked to — also for a reply or a forward. The email
    /// goes out whatever the answer.
    /// </summary>
    public async Task AskAboutGroupChangesAsync(string to, string cc, string bcc)
    {
        if (_groupAsked || Group == null) return;
        try
        {
            var s = MacGroups.Settings;
            // Only a group that is saved (pinned or recent) and still there; a one-off "same people" has nothing to update.
            if (RecipientGroups.Find(s, Group.Id) is not { } saved || !saved.AskOnChange) return;
            var changes = RecipientGroups.LinkChanges(saved, to, cc, bcc, _groupSameLines);
            if (!changes.Any) return;
            _groupAsked = true;
            var update = RecipientGroups.UpdateButton(saved);
            const string asNew = "Save as new group…";
            var buttons = saved.Pinned ? new[] { "Don't save", asNew, update } : new[] { "Don't save", asNew };
            var text = string.Join("\n", changes.Lines().Select(l => $"{l.Kind}: {l.Text}")) + "\n\nThe email is sent whatever you choose.";
            var (answer, dontAsk) = await Dialogs.AskWithCheck(RecipientGroups.ChangeQuestion(saved), text, buttons, saved.Pinned ? "Don't ask again for this group" : null);
            if (dontAsk) saved.AskOnChange = false;
            if (answer == update && saved.Pinned) RecipientGroups.Update(saved, to, cc, bcc);
            else if (answer == asNew)
            {
                var people = new RecipientGroup { AccountId = From?.Id ?? saved.AccountId, SenderAddress = SelectedSender?.Address ?? "", To = RecipientGroups.Clean(to), Cc = RecipientGroups.Clean(cc), Bcc = RecipientGroups.Clean(bcc), LastSubject = Subject };
                if (await MacGroups.SaveAsAsync(people, null, "Save as a new group") is { } created) { Group = created; _groupSameLines = true; }
            }
            if (dontAsk || (answer == update && saved.Pinned)) AppServices.Engine.SaveRecipientGroups();
            RefreshGroup();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: ask about changes", ex); }
    }
}
