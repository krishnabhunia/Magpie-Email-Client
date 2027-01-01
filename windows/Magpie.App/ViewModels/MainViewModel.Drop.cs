using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Design DF1 (queue 54): emails dropped on the folders of the sidebar. The rules and the words are Core's
/// (<see cref="DropRules"/>); this part says what each sidebar row is, and runs the drop through the list's own
/// wait with Undo.</summary>
public partial class MainViewModel
{
    public DragDropSettings DragDrop => _e.Config.DragDrop;

    /// <summary>What a sidebar row is to a dragged email.</summary>
    public DropTarget DropTargetOf(NavItem nav)
    {
        if (nav.IsFold) return new(DropRowKind.Opens, nav.Label);
        // The folder whose list is showing takes no drop — but a search from the Inbox lists every folder, so there
        // a drop on Inbox is a real move.
        var shown = string.IsNullOrWhiteSpace(SearchText) && !IsPersonView
            && Current is { Kind: NavKind.Inbox or NavKind.Important or NavKind.Other or NavKind.Role or NavKind.Folder } cur
            ? FolderIdsFor(cur) : new List<long>();
        bool Showing(IReadOnlyCollection<long> ids) => ids.Count > 0 && ids.All(shown.Contains);
        switch (nav.Kind)
        {
            case NavKind.Inbox:
                return new(DropRowKind.Inbox, "Inbox", Showing: Showing(_e.FolderIds(FolderRole.Inbox)));
            case NavKind.Role:
                return new(DropRules.KindOf(nav.Role, gmail: true), nav.Label, Showing: Showing(_e.FolderIds(nav.Role)));
            case NavKind.Folder when nav.AccountId is { } accountId && _e.Folders(accountId).FirstOrDefault(f => f.Id == nav.FolderId) is { } folder:
            {
                var account = _e.AccountById(accountId);
                return new(DropRules.KindOf(folder.Role, account?.Kind == AccountKind.Gmail), folder.Name, accountId, folder.Id,
                    DropRules.IsGmailLabel(account, folder), Showing(new[] { folder.Id }));
            }
            default:
                return new(DropRowKind.Never, nav.Label);
        }
    }

    /// <summary>What is being dragged, for the rules.</summary>
    public DragLoad DragLoadOf(IReadOnlyList<ThreadItem> items) =>
        new(items.Count, items.Select(i => i.Row.AccountId).Distinct().ToList(),
            IsTrashView ? DragFrom.Trash : IsSpamView ? DragFrom.Spam : DragFrom.Other, items.Any(i => i.IsPersonRow),
            NoTrash: items.Select(i => i.Row.AccountId).Distinct().Any(id => _e.Folders(id).All(f => f.Role != FolderRole.Trash)));

    /// <summary>What dropping these conversations on this row would do (the label beside the pointer, the outline).</summary>
    public DropVerdict DropVerdictFor(IReadOnlyList<ThreadItem> items, NavItem nav, bool ctrl) =>
        DropRules.For(DropTargetOf(nav), DragLoadOf(items), ctrl, DragDrop.OnFolder);

    /// <summary>
    /// The folders a drop takes a conversation out of, per account: those the list shows it in. A search from the
    /// Inbox reads every folder, so there it is every folder except Sent, Drafts and Gmail's All Mail, Starred and
    /// Important — the rule the Pinned and tag lists follow.
    /// </summary>
    private Dictionary<string, List<long>> DropFrom(IEnumerable<ThreadItem> items)
    {
        var wide = !string.IsNullOrWhiteSpace(SearchText) && Current?.Kind == NavKind.Inbox;
        var searched = wide ? _e.AllMailFolderIds().ToHashSet() : null;
        var map = new Dictionary<string, List<long>>();
        foreach (var accountId in items.Select(i => i.Row.AccountId).Distinct())
            map[accountId] = searched == null ? ActionFolders(accountId)
                : _e.Folders(accountId).Where(f => searched.Contains(f.Id)
                    && f.Role is not (FolderRole.Sent or FolderRole.Drafts or FolderRole.All or FolderRole.Flagged or FolderRole.Important)).Select(f => f.Id).ToList();
        // Pinned, a tag and a view of every folder name Trash and Spam too, but do not show what is in them.
        foreach (var accountId in map.Keys.ToList())
        {
            var named = map[accountId].ToHashSet();
            map[accountId] = DropRules.SourceFolders(_e.Folders(accountId).Where(f => named.Contains(f.Id)), IsBinView);
        }
        return map;
    }

    /// <summary>
    /// The drop itself. <paramref name="chosen"/> is the line picked in the menu of "Ask what to do" (Move or Label).
    /// Returns what was started: None when the row does not take the drop, Ask when the caller has to ask first.
    /// </summary>
    public async Task<DropAction> DropOn(IReadOnlyList<ThreadItem> items, NavItem nav, bool ctrl, DropAction? chosen = null)
    {
        if (items.Count == 0) return DropAction.None;
        var target = DropTargetOf(nav);
        var verdict = DropRules.For(target, DragLoadOf(items), ctrl, DragDrop.OnFolder);
        var action = verdict.Action;
        if (action == DropAction.Ask)
        {
            if (chosen is not (DropAction.Move or DropAction.Label)) return DropAction.Ask;
            action = chosen == DropAction.Label && target.GmailLabel ? DropAction.Label : DropAction.Move;
        }
        var folder = target.FolderId != 0 && target.AccountId is { } accountId ? _e.Folders(accountId).FirstOrDefault(f => f.Id == target.FolderId) : null;
        switch (action)
        {
            case DropAction.None: return DropAction.None;
            // The folders are taken now, as for a move: a search lists conversations from folders the view on
            // screen does not name, and the view can change while the wait with Undo runs.
            case DropAction.Archive: await RunOnAsync(items, "archive", null, DropFrom(items)); break;
            case DropAction.Trash: await RunOnAsync(items, "delete", null, DropFrom(items)); break;   // asks above the number set in Settings, as the button does
            case DropAction.Spam: await RunOnAsync(items, "spam", null, DropFrom(items)); break;
            case DropAction.NotSpam: await RunOnAsync(items, "notspam"); break;   // at once, as the Not spam button does
            case DropAction.Label when folder != null:
                StartPendingBulk(items, "label", folder, from: DropFrom(items));
                break;
            case DropAction.Move:
                // A top row (Inbox, Trash from the Spam list) stands for that folder in each conversation's own account.
                var role = folder == null ? target.Kind switch { DropRowKind.Inbox => FolderRole.Inbox, DropRowKind.Trash => FolderRole.Trash, _ => (FolderRole?)null } : null;
                if (folder == null && role == null) return DropAction.None;
                StartPendingBulk(items, "move", folder, role, DropFrom(items), dropped: true);
                break;
            default: return DropAction.None;
        }
        return action;
    }

    /// <summary>Design DF1: a closed part of the sidebar opens while an email is held over it, and stays open.</summary>
    public void OpenForDrop(NavItem nav)
    {
        if (nav.HasChildren && !nav.IsExpanded) ToggleFolder(nav);
    }
}
