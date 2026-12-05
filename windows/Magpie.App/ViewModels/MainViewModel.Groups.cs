using System.Windows;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Mail;

namespace Magpie.App.ViewModels;

/// <summary>Designs RG1–RG5: "Email the same people again" from the main window.</summary>
public partial class MainViewModel
{
    /// <summary>True when the open conversation has an email you sent (the Same people button and menu lines show).</summary>
    public bool CanSamePeople => IsMailView && Reader.HasThread && Selected?.LocalDraftId == null && Reader.LatestMine != null;

    /// <summary>A new email to the To / Cc / Bcc of the newest email you sent in the open conversation.</summary>
    public void SamePeople()
    {
        if (CanSamePeople && Reader.LatestMine is { } sent) GroupActions.SamePeople(sent);
    }

    /// <summary>"Save recipients as group…" for the open conversation.</summary>
    public void SaveRecipientsAsGroup(Window? owner)
    {
        if (!CanSamePeople || Reader.LatestMine is not { } sent) return;
        var people = RecipientGroups.FromMessage(sent);
        var wasPinned = GroupActions.Known(people).Pinned;
        if (GroupActions.SaveAs(owner, people) is { } saved && !wasPinned)
            ShowActionToast($"Saved the group “{saved.Name}”", () => GroupActions.Unpin(saved), seconds: 6);
    }

    /// <summary>How many people the newest email you sent in the open conversation went to (0 = none open): the words of the menu lines follow it (RG8).</summary>
    public int SamePeopleCount => CanSamePeople && Reader.LatestMine is { } sent ? RecipientGroups.Count(RecipientGroups.FromMessage(sent)) : 0;

    /// <summary>Design RG7: "New group…" — a group made from a blank start (or from ticked contacts).</summary>
    public void NewGroup(Window? owner, string to = "")
    {
        if (AppServices.Engine.Accounts.Count == 0) { ShowNote("Add an account first."); return; }
        if (GroupActions.NewGroup(owner, to) is { } saved)
            ShowActionToast($"Saved the group “{saved.Name}”", () =>
            {
                // Undo of a group made a moment ago needs no question.
                if (RecipientGroups.Delete(GroupActions.Settings, saved.Id)) AppServices.Engine.SaveRecipientGroups();
            }, seconds: 6);
    }

    /// <summary>"Manage groups…": the Contacts page on its Groups tab.</summary>
    public void ShowGroups()
    {
        ShowContactsCommand.Execute(null);
        People.Tab = "groups";
    }

    [RelayCommand] private void ToastAgain(UndoToast? toast) => toast?.AgainAction?.Invoke();
}
