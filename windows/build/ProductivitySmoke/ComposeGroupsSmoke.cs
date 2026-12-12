using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Designs RG9–RG11 + OP3 (26.0.0): groups in the real WPF compose window — a reply all linked to a saved group by
    /// itself, the chip's three states and its menu, Groups ▾ beside To / Cc / Bcc, a group added with Undo, the chips
    /// while To is empty, the group row of the typing list, the link kept with a draft, Forward ▾ and the Settings
    /// rows. No email is sent, no dialog is opened and the editor is not started; the rules are Core's
    /// (Release2600Tests).
    /// </summary>
    private static void CheckComposeGroups(Window owner, MainViewModel vm, MailEngine engine)
    {
        var settings = GroupActions.Settings;
        settings.Groups.Clear();
        var now = DateTimeOffset.Now;
        var windows = new List<ComposeWindow>();
        SettingsWindow? settingsWindow = null;
        // These windows are never shown (no editor in this check), and WPF attaches the bindings of such a window only
        // on its last attempt, at Loaded priority — a flush at DataBind priority leaves them unattached.
        void Settle(Window w) => w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
        ComposeWindow Open(Draft d)
        {
            var w = new ComposeWindow(d, null);
            windows.Add(w);
            Settle(w);
            return w;
        }
        // The element is shown or hidden by this property of the view model: the XAML says so, and — whenever the
        // binding is attached — the element's visibility agrees with it.
        bool Follows(ComposeWindow w, string name, string property, bool shown)
        {
            if (w.FindName(name) is not FrameworkElement element) return false;
            var binding = System.Windows.Data.BindingOperations.GetBindingExpression(element, UIElement.VisibilityProperty);
            if (binding == null || binding.ParentBinding.Path.Path != property) return false;
            return binding.Status != System.Windows.Data.BindingStatus.Active || element.Visibility == (shown ? Visibility.Visible : Visibility.Collapsed);
        }
        try
        {
            var team = RecipientGroups.SaveAs(settings, "Q3 review team", new RecipientGroup
            {
                AccountId = "A", To = "Rahul Sharma <rahul@client.test>, Anita Rao <anita@client.test>, Priya S <priya@client.test>", Cc = "audit@client.test", LastUsed = now,
            }, now);
            var family = RecipientGroups.SaveAs(settings, "Family", new RecipientGroup { AccountId = "A", To = "maa@home.test, baba@home.test", LastUsed = now.AddDays(-2) }, now);
            engine.SaveRecipientGroups();

            // RG11: a reply all to exactly the team — Rahul wrote, so he is alone in To and the others are in Cc.
            var reply = Open(new Draft
            {
                AccountId = "A", Mode = ComposeMode.ReplyAll, Subject = "Re: Q3 report pack", Html = "<p><br></p>",
                To = "rahul@client.test", Cc = "anita@client.test, priya@client.test, audit@client.test",
            });
            var rvm = (ComposeViewModel)reply.DataContext;
            Assert(ReferenceEquals(rvm.Group, team) && rvm.GroupIsLinked && rvm.GroupChip == "Group: Q3 review team ▾"
                && reply.FindName("GroupChip") is Button && rvm.HasGroup && Follows(reply, "GroupChip", nameof(ComposeViewModel.HasGroup), true),
                "A reply all to exactly a saved group is linked to it by itself (" + rvm.GroupChip + ")");
            Assert(rvm.ShowGroupsButton && Follows(reply, "ToGroupsLink", nameof(ComposeViewModel.ShowGroupsButton), true)
                && Follows(reply, "CcGroupsLink", nameof(ComposeViewModel.ShowGroupsButton), true) && Follows(reply, "BccGroupsLink", nameof(ComposeViewModel.ShowGroupsButton), true),
                "Groups ▾ is beside To, Cc and Bcc");

            rvm.Cc = "anita@client.test, audit@client.test, neha@client.test";   // Priya out, Neha in
            Assert(rvm.GroupIsChanged && rvm.GroupChip == "Group: Q3 review team · changed ▾", "Adding or removing someone shows on the chip (" + rvm.GroupChip + ")");
            var chipMenu = GroupActions.ChipMenu(rvm).Items.OfType<MenuItem>().ToList();
            Assert(chipMenu.Count == 5 && chipMenu[0] is { IsEnabled: true, InputGestureText: "+1 −1" } && (string)chipMenu[0].Header == "Update “Q3 review team”"
                && (string)chipMenu[1].Header == RecipientGroups.SaveAsNewWords && (string)chipMenu[2].Header == RecipientGroups.UpdateAnotherWords
                && chipMenu[2].Items.OfType<MenuItem>().Any(i => (string)i.Header == "Family")
                && (string)chipMenu[3].Header == RecipientGroups.AddGroupWords && (string)chipMenu[4].Header == RecipientGroups.NotAGroupWords,
                "The chip's menu: Update the group (+1 −1), Save as a new group, Update another group, Add a group, Not a group for this email");

            // RG9: add a second group to the reply; the people already there are not added twice.
            var before = (rvm.To, rvm.Cc);
            reply.AddGroupNow(family, "to", focusBody: false);
            Settle(reply);
            Assert(rvm.To.Contains("maa@home.test") && rvm.To.Contains("baba@home.test") && rvm.Cc == before.Cc && ReferenceEquals(rvm.Group, team)
                && rvm.GroupStatus == "Added 2 people from “Family”" && rvm.HasGroupStatus && Follows(reply, "GroupStatusLine", nameof(ComposeViewModel.HasGroupStatus), true),
                "Adding a group puts its people in and says so (" + rvm.GroupStatus + ")");
            rvm.UndoGroupStatus();
            Settle(reply);
            Assert(rvm.To == before.To && rvm.Cc == before.Cc && !rvm.HasGroupStatus && Follows(reply, "GroupStatusLine", nameof(ComposeViewModel.HasGroupStatus), false),
                "Undo takes the added people out again");

            rvm.UnlinkGroup();
            Assert(rvm.Group == null && rvm.GroupIsOffer && rvm.GroupChip == RecipientGroups.SaveAsGroupChip, "Not a group for this email leaves the people and offers Save as group");
            var offerMenu = GroupActions.ChipMenu(rvm).Items.OfType<MenuItem>().ToList();
            Assert(offerMenu.Count == 3 && (string)offerMenu[0].Header == "Save these 4 people as a group…" && (string)offerMenu[1].Header == RecipientGroups.UpdateExistingWords,
                "People who are no group yet can be saved as one or put into an existing group");

            // RG10: a forward starts with an empty To and the one-click chips.
            var forward = Open(new Draft { AccountId = "A", Mode = ComposeMode.Forward, Subject = "Fwd: Site visit photos", Html = "<p><br></p>" });
            var fvm = (ComposeViewModel)forward.DataContext;
            Assert(fvm.ShowGroupChips && fvm.GroupChipsLabel == "Forward to" && fvm.GroupChips.Select(c => c.Name).SequenceEqual(new[] { "Q3 review team", "Family" })
                && fvm.GroupChips[0].Count == "4" && Follows(forward, "GroupChipRow", nameof(ComposeViewModel.ShowGroupChips), true) && !fvm.HasGroup
                && Follows(forward, "GroupChip", nameof(ComposeViewModel.HasGroup), false),
                "A forward shows your groups under the empty To, the one used last first");
            forward.AddGroupNow(fvm.GroupChips[1].Group, "to", focusBody: false);
            Settle(forward);
            Assert(RecipientGroups.Count(fvm.To, fvm.Cc, fvm.Bcc) == 2 && ReferenceEquals(fvm.Group, family) && fvm.GroupIsLinked && !fvm.ShowGroupChips
                && Follows(forward, "GroupChipRow", nameof(ComposeViewModel.ShowGroupChips), false) && Follows(forward, "GroupChip", nameof(ComposeViewModel.HasGroup), true),
                $"One click on a chip fills To, links the forward to the group and the chips go (To “{fvm.To}”, chip “{fvm.GroupChip}”, chips showing {fvm.ShowGroupChips})");

            // RG9 B: the typing list has a row for groups, and a group is found by its name.
            var list = (ListBox)forward.FindName("SuggestList");
            Assert(list.Resources.Contains(new DataTemplateKey(typeof(GroupSuggestion))) && list.Resources.Contains(new DataTemplateKey(typeof(ContactSuggestion)))
                && RecipientGroups.Suggest(settings, "q3") is [{ Label: "Q3 review team", Detail: "group · 4 people" }],
                "Typing a group's name offers the group, above the people");

            // RG11: the link is kept with a draft; a draft whose group is gone is no group.
            var kept = new Draft { AccountId = "A", Mode = ComposeMode.EditDraft, To = "maa@home.test, riya@home.test", Subject = "Sunday", Html = "<p>Hi</p>", GroupId = family.Id };
            var again = (ComposeViewModel)Open(kept).DataContext;
            Assert(ReferenceEquals(again.Group, family) && again.GroupIsChanged, "A draft opened again is still linked to its group, and says its people changed");
            engine.Store.RememberDraftGroup("<smoke-draft@magpie.test>", team.Id, sameLines: false);
            Assert(engine.DraftGroup(new Draft { MessageId = "<smoke-draft@magpie.test>" }) is { } link && ReferenceEquals(link.Group, team) && !link.SameLines
                && engine.DraftGroup(new Draft { MessageId = "<other@magpie.test>" }) == null,
                "The link is found again by the draft's Message-ID on this PC");

            // RG10 B: Forward ▾ only when Settings says so.
            Assert(!ToolbarButtonVm.For("forward", ButtonStyle.IconAndName).HasDropdown, "Forward has no ▾ after the update");
            settings.ForwardToGroup = true;
            var forwardButton = ToolbarButtonVm.For("forward", ButtonStyle.IconAndName);
            Assert(forwardButton.HasDropdown && forwardButton.DropdownName == "Forward options", "With the setting on, Forward gets a ▾ for Forward to group");
            settings.ForwardToGroup = false;

            // OP3: the options are in Settings → General → Writing emails, with the recommended ones on.
            settingsWindow = new SettingsWindow("General") { Owner = owner, ShowActivated = false };
            settingsWindow.Show();
            var svm = (SettingsViewModel)settingsWindow.DataContext;
            Assert(new[] { "RowGroupsWriting", "RowGroupsButton", "RowGroupNames", "RowGroupPlacement", "RowGroupChips", "RowForwardToGroup", "RowGroupLink" }.All(n => settingsWindow.FindName(n) is FrameworkElement)
                && svm is { GroupsButton: true, GroupNamesWhileTyping: true, GroupPlacement: "group", GroupChipsWhileEmpty: true, ForwardToGroup: false, GroupLink: "exact" },
                "Settings has the group options for writing, with the recommended ones chosen");
        }
        finally
        {
            foreach (var w in windows)
            {
                typeof(ComposeWindow).GetField("_forceClose", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(w, true);
                w.Close();
                ((ComposeViewModel)w.DataContext).Detach();
            }
            if (settingsWindow != null) settingsWindow.Close();
            settings.ForwardToGroup = false;
            settings.Groups.Clear();
            engine.SaveRecipientGroups();
        }
    }
}
