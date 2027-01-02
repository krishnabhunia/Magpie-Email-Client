using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>
/// Designs OP1 / OP2: where a design had several options, the recommended one is the default and the others are
/// settings — the icon of saved groups, groups of one person, tick boxes on the Contacts page (RG6–RG8), and groups
/// in the windows you write in (OP3: RG9–RG11).
/// </summary>
public partial class SettingsViewModel
{
    /// <summary>"pin" (default), "bookmark" or "arrow" (design RG6).</summary>
    [ObservableProperty] private string _groupIcon = "pin";
    [ObservableProperty] private bool _groupIconsEverywhere = true;
    /// <summary>"two" (default) or "one": which emails are remembered as recent groups (design RG8).</summary>
    [ObservableProperty] private string _rememberWho = "two";
    [ObservableProperty] private bool _contactTickBoxes;

    // Design OP3: groups in the windows you write in (RG9–RG11).
    [ObservableProperty] private bool _groupsButton = true;
    [ObservableProperty] private bool _groupNamesWhileTyping = true;
    /// <summary>"group" (default: as in the group) or "line" (all on the line I chose).</summary>
    [ObservableProperty] private string _groupPlacement = "group";
    [ObservableProperty] private bool _groupChipsWhileEmpty = true;
    [ObservableProperty] private bool _forwardToGroup;
    /// <summary>"exact" (default), "near" or "never": when an email I write is linked to a group.</summary>
    [ObservableProperty] private string _groupLink = "exact";

    [RelayCommand] private void SetGroupPlacement(string? id) { if (!string.IsNullOrEmpty(id)) GroupPlacement = id; }
    [RelayCommand] private void SetGroupLink(string? id) { if (!string.IsNullOrEmpty(id)) GroupLink = id; }

    public string GroupsButtonText => RecipientGroups.SettingGroupsButton;
    public string GroupNamesText => RecipientGroups.SettingNamesWhileTyping;
    public string GroupPlacementHeading => RecipientGroups.SettingPlacementHeading;
    public string GroupPlacementGroupText => RecipientGroups.PlacementChoices[0].Label;
    public string GroupPlacementLineText => RecipientGroups.PlacementChoices[1].Label;
    public string GroupChipsText => RecipientGroups.SettingChips;
    public string ForwardToGroupText => RecipientGroups.SettingForwardToGroup;
    public string GroupLinkHeading => RecipientGroups.SettingLinkHeading;
    public string GroupLinkExactText => RecipientGroups.LinkChoices[0].Label;
    public string GroupLinkNearText => RecipientGroups.LinkChoices[1].Label;
    public string GroupLinkNeverText => RecipientGroups.LinkChoices[2].Label;

    [RelayCommand] private void SetGroupIcon(string? id) { if (!string.IsNullOrEmpty(id)) GroupIcon = id; }
    [RelayCommand] private void SetRememberWho(string? id) { if (!string.IsNullOrEmpty(id)) RememberWho = id; }

    public string RememberTwoText => RecipientGroups.RememberTwoWords;
    public string RememberOneText => RecipientGroups.RememberOneWords;

    private void LoadOptions(AppSettings c)
    {
        var g = c.RecipientGroups ?? new();
        _groupIcon = g.Icon;
        _groupIconsEverywhere = g.IconsEverywhere;
        _rememberWho = g.RememberSingle ? "one" : "two";
        _contactTickBoxes = g.ContactTickBoxes;
        _groupsButton = g.GroupsButton;
        _groupNamesWhileTyping = g.NamesWhileTyping;
        _groupPlacement = g.Placement == Magpie.Core.Settings.GroupPlacement.ChosenLine ? "line" : "group";
        _groupChipsWhileEmpty = g.ChipsWhileEmpty;
        _forwardToGroup = g.ForwardToGroup;
        _groupLink = g.LinkMode switch { GroupLinkMode.Near => "near", GroupLinkMode.Never => "never", _ => "exact" };
        LoadMoreOptions(c);
    }

    /// <summary>The group switches into <paramref name="g"/> (the real settings on Save, a blank copy for the change check).</summary>
    private RecipientGroupSettings GroupOptionsTo(RecipientGroupSettings g)
    {
        g.KeepRecent = KeepRecentGroups;
        g.RememberSingle = RememberWho == "one";
        g.Icon = GroupIcon;
        g.IconsEverywhere = GroupIconsEverywhere;
        g.ContactTickBoxes = ContactTickBoxes;
        g.GroupsButton = GroupsButton;
        g.NamesWhileTyping = GroupNamesWhileTyping;
        g.Placement = GroupPlacement == "line" ? Magpie.Core.Settings.GroupPlacement.ChosenLine : Magpie.Core.Settings.GroupPlacement.AsInGroup;
        g.ChipsWhileEmpty = GroupChipsWhileEmpty;
        g.ForwardToGroup = ForwardToGroup;
        g.LinkMode = GroupLink switch { "near" => GroupLinkMode.Near, "never" => GroupLinkMode.Never, _ => GroupLinkMode.Exact };
        return g;
    }

    // Filled in by the reorder and saving designs (DR1, SE1).
    partial void LoadMoreOptions(AppSettings c);
    partial void SaveMoreOptions(AppSettings c);
    private void SaveOptions(AppSettings c) => SaveMoreOptions(c);
    private void SnapshotOptions(AppSettings c)
    {
        SaveMoreOptions(c);
        // Where Save as… opened last changes as emails are saved: never a settings change.
        if (c.SaveEmails != null) c.SaveEmails.LastFolder = "";
        // Design RS1: feeds are added, edited, moved and removed at once: only the four choices are a settings change.
        if (c.Feeds != null) { c.Feeds.List = new(); c.Feeds.Folders = new(); }
        // Design TP1: a sender is allowed from a card in the reading pane and removed in "Manage…", both at once:
        // only the four choices are a settings change, never the two lists of senders.
        c.TrustedImageSenders = new();
        if (c.Trackers != null) c.Trackers.AllowedSenders = new();
    }
}
