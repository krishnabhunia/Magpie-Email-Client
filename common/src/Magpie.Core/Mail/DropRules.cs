using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Mail;

/// <summary>Design DF1 (queue 54): what a drop on a sidebar row does.</summary>
public enum DropAction { None, Move, Label, Archive, Trash, Spam, NotSpam, Ask }

/// <summary>The kinds of sidebar row a dragged email can be held over.</summary>
public enum DropRowKind
{
    Inbox, Archive, Trash, Spam,
    /// <summary>A folder or label with a list of its own.</summary>
    Folder,
    /// <summary>A row that only opens and closes: a label that groups others, "Labels" / "Folders", "More labels".</summary>
    Opens,
    /// <summary>A row that never takes emails: Sent, Drafts, Starred, tags, saved views, Calendar…</summary>
    Never,
}

/// <summary>The row under the pointer. <paramref name="AccountId"/> is null for the top rows, which stand for that
/// folder in every account. <paramref name="Showing"/>: its list is the one on screen.</summary>
public sealed record DropTarget(DropRowKind Kind, string Name, string? AccountId = null, long FolderId = 0, bool GmailLabel = false, bool Showing = false);

/// <summary>Where the dragged emails are listed: it changes what Inbox and Trash do with them.</summary>
public enum DragFrom { Other, Trash, Spam }

/// <summary>What is being dragged. <paramref name="SingleEmails"/>: the "Emails with …" list while it shows single emails.</summary>
/// <param name="NoTrash">An account of the dragged emails has no Trash folder: there "to Trash" would delete for good.</param>
public sealed record DragLoad(int Count, IReadOnlyCollection<string> AccountIds, DragFrom From = DragFrom.Other, bool SingleEmails = false, bool NoTrash = false);

/// <summary>What a drop would do, in the words of the label that follows the pointer.</summary>
public sealed record DropVerdict(DropAction Action, string Text, string Hint = "")
{
    public bool Takes => Action != DropAction.None;
    public static readonly DropVerdict Quiet = new(DropAction.None, "");
}

/// <summary>Design DF1: the rules and every word of dragging emails onto folders and dropping files on the main window.</summary>
public static class DropRules
{
    public const string OtherAccount = "This folder belongs to another account";
    public const string OneAccountAtATime = "Pick conversations from one account at a time to move them.";
    public const string AlreadyHere = "Already in this folder";
    public const string NoTrashFolder = "This account has no Trash folder — use Delete on the email instead";
    public const string NotHere = "Emails can't be dropped here";
    public const string SingleEmailsList = "Open the email and use Move — this list shows single emails";
    public const string CtrlHint = "Hold Ctrl to add the label and keep them here";
    public const string AskHint = "Drop to choose what to do";
    public const string MoveHere = "Move here";
    public const string AddLabelOnly = "Add label only";
    public const string Cancel = "Cancel";
    public const string NoSpamFolder = "This account has no Spam folder.";
    public const string FilesStrip = "Drop to start a new email with these files";
    public const string FilesTitle = "Attach files";
    public const string NoFolders = "Folders can't be attached. Drop the files inside the folder instead.";

    /// <summary>A part of the sidebar that is closed opens after the pointer rests on it this long.</summary>
    public const int OpenAfterMs = 700;
    /// <summary>The sidebar scrolls while the pointer is this near its top or bottom.</summary>
    public const double ScrollEdge = 24;

    // Settings → General → Dragging and dropping
    public const string SettingsTitle = "Dragging and dropping";
    public const string OnFolderName = "Dropping an email on a folder";
    public const string OnFolderHelp = "What happens when you drag emails from the list onto a folder or label in the sidebar. Archive, Trash, Spam and Inbox always do their own action, and every drop waits a few seconds with Undo.";
    public const string FilesName = "Drop files on Magpie to start a new email";
    public const string FilesHelp = "Files or folders dragged from File Explorer onto the main window open a new message with them attached.";

    public static readonly IReadOnlyList<(FolderDropMode Mode, string Name)> Choices = new[]
    {
        (FolderDropMode.MoveCtrlLabel, "Move it — hold Ctrl to add a Gmail label only"),
        (FolderDropMode.AlwaysMove, "Always move it"),
        (FolderDropMode.Ask, "Ask what to do"),
        (FolderDropMode.Nothing, "Do nothing"),
    };

    // Ctrl+K
    public const string MoveCommand = "Move to folder…";
    public const string MoveCommandDetail = "Pick a folder for the open or ticked conversations.";
    public const string MoveCommandNeeds = "Open or tick a conversation first.";
    public const string SettingsCommand = "Dragging and dropping settings";
    public const string SettingsCommandDetail = "Choose what a drop on a folder does, and whether dropped files start an email.";

    public static string Conversations(int n) => n == 1 ? "1 conversation" : $"{n:N0} conversations";

    /// <summary>A label of a Gmail account that a label-only change can be made for: not Inbox, Trash, Spam and the
    /// other folders Gmail keeps for itself.</summary>
    public static bool IsGmailLabel(Account? account, MailFolder folder) =>
        account?.Kind == AccountKind.Gmail && folder.Role == FolderRole.Other && !folder.Path.StartsWith("[Gmail]", StringComparison.OrdinalIgnoreCase)
        && !folder.Path.StartsWith("[Google Mail]", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The folders a drop may take emails out of. Outside the Trash and Spam lists a drop never touches a copy that
    /// is in Trash or Spam: the list does not show those emails (Pinned, a tag and a view of every folder name all
    /// folders), and Delete on a copy that is already in Trash removes it for good.
    /// </summary>
    public static List<long> SourceFolders(IEnumerable<MailFolder> folders, bool fromBinList) =>
        folders.Where(f => fromBinList || f.Role is not (FolderRole.Trash or FolderRole.Junk)).Select(f => f.Id).ToList();

    /// <summary>
    /// Where a drop on Trash or Spam takes the emails from. An archived Gmail conversation that a search listed is in
    /// none of the folders a drop names, only in All Mail: then it is taken from there, as Delete in the All Mail
    /// list does — otherwise the drop would wait with Undo and then change nothing.
    /// </summary>
    public static List<long> BinSource(IEnumerable<MessageRow> copies, List<long> folders, IEnumerable<MailFolder> accountFolders)
    {
        if (copies.Any(m => folders.Contains(m.FolderId))) return folders;
        var all = accountFolders.Where(f => f.Role == FolderRole.All).Select(f => f.Id).ToList();
        return all.Count > 0 ? all : folders;
    }

    /// <summary>
    /// A move that found nothing to move: the email is only in Gmail's All Mail (archived, listed by a search), which
    /// a move never touches. Dropped on a label or on Inbox it gets that label instead, and stays in All Mail.
    /// </summary>
    public static bool LabelsInsteadOfMoving(Account? account, MailFolder dest) =>
        IsGmailLabel(account, dest) || (account?.Kind == AccountKind.Gmail && dest.Role == FolderRole.Inbox);

    /// <summary>The row kind of a folder with a list of its own. Sent, Drafts and Gmail's All Mail, Starred and
    /// Important never take a drop (All Mail is "Archive" on Gmail: a drop there archives).</summary>
    public static DropRowKind KindOf(FolderRole role, bool gmail) => role switch
    {
        FolderRole.Inbox => DropRowKind.Inbox,
        FolderRole.Archive => DropRowKind.Archive,
        FolderRole.All => gmail ? DropRowKind.Archive : DropRowKind.Never,
        FolderRole.Trash => DropRowKind.Trash,
        FolderRole.Junk => DropRowKind.Spam,
        FolderRole.Sent or FolderRole.Drafts or FolderRole.Flagged or FolderRole.Important => DropRowKind.Never,
        _ => DropRowKind.Folder,
    };

    /// <summary>
    /// What dropping <paramref name="load"/> on <paramref name="target"/> does. <paramref name="ctrl"/>: Ctrl is down.
    /// A verdict with no words means the row stays plain and nothing is said (a row that only opens, or the setting
    /// "Do nothing").
    /// </summary>
    public static DropVerdict For(DropTarget target, DragLoad load, bool ctrl, FolderDropMode mode)
    {
        if (mode == FolderDropMode.Nothing || load.Count <= 0 || target.Kind == DropRowKind.Opens) return DropVerdict.Quiet;
        if (target.Kind == DropRowKind.Never) return new(DropAction.None, NotHere);
        if (load.SingleEmails) return new(DropAction.None, SingleEmailsList);
        if (target.AccountId != null)
        {
            if (load.AccountIds.Count > 1) return new(DropAction.None, OneAccountAtATime);
            if (!load.AccountIds.Contains(target.AccountId)) return new(DropAction.None, OtherAccount);
        }
        if (target.Showing) return new(DropAction.None, AlreadyHere);
        var n = Conversations(load.Count);
        switch (target.Kind)
        {
            case DropRowKind.Archive: return new(DropAction.Archive, $"Archive {n}");
            // A drop never deletes for good. From the Trash list (a search in it still shows Trash) a drop on Trash
            // would: the emails are there already. So would a drop from an account that has no Trash folder.
            case DropRowKind.Trash when load.From == DragFrom.Trash: return new(DropAction.None, AlreadyHere);
            case DropRowKind.Trash when load.NoTrash: return new(DropAction.None, NoTrashFolder);
            case DropRowKind.Spam when load.From == DragFrom.Spam: return new(DropAction.None, AlreadyHere);
            // From the Spam list the Delete action would remove the emails for good: there they are moved to Trash.
            case DropRowKind.Trash: return new(load.From == DragFrom.Spam ? DropAction.Move : DropAction.Trash, $"Move {n} to Trash");
            case DropRowKind.Spam: return new(DropAction.Spam, $"Move {n} to Spam");
            case DropRowKind.Inbox:
                return load.From == DragFrom.Spam ? new(DropAction.NotSpam, $"Not spam: move {n} to Inbox") : new(DropAction.Move, $"Move {n} to Inbox");
        }
        if (mode == FolderDropMode.Ask) return new(DropAction.Ask, $"Move {n} to {target.Name}", AskHint);
        if (mode == FolderDropMode.MoveCtrlLabel && target.GmailLabel)
            return ctrl ? new(DropAction.Label, $"Add the label {target.Name} to {n}") : new(DropAction.Move, $"Move {n} to {target.Name}", CtrlHint);
        return new(DropAction.Move, $"Move {n} to {target.Name}");
    }

    /// <summary>The label beside the pointer: what is dragged while it is over nothing, else the verdict's words.</summary>
    public static string PointerText(DropVerdict? verdict, int count) =>
        verdict is { Text.Length: > 0 } v ? (v.Hint.Length > 0 ? v.Text + "\n" + v.Hint : v.Text) : Conversations(count);

    /// <summary>The lines of the menu that "Ask what to do" opens at the drop; null is the thin line.</summary>
    public static IReadOnlyList<string?> AskMenu(bool gmailLabel) =>
        gmailLabel ? new string?[] { MoveHere, AddLabelOnly, null, Cancel } : new string?[] { MoveHere, null, Cancel };

    /// <summary>The wait on the bar for a label-only change: "Adding the label Receipts to" + "2 conversations · 8 s".</summary>
    public static string AddingLabel(string name) => $"Adding the label {name} to";

    public static string Added(string name, int n) => $"Added the label {name} to {Conversations(n)}.";

    public static string AlreadyIn(string name, int n) => n == 1 ? $"1 conversation was already in {name}." : $"{n:N0} conversations were already in {name}.";

    public static string FilesNotFound(int n) => n == 1 ? "One dropped file could not be found." : $"{n:N0} dropped files could not be found.";

    /// <summary>
    /// Runs in the reading pane's page. A file dropped on an email is never opened as a link; when Magpie takes
    /// dropped files (<c>window.__magpieFiles</c>) the page hands them to the window, as the compose editor's page does.
    /// </summary>
    public const string ReaderScript = """
        (function(){
          if(window.__magpieDropHook) return; window.__magpieDropHook = true;
          function files(e){ var t = e.dataTransfer && e.dataTransfer.types; if(!t) return false; for(var i=0;i<t.length;i++) if(t[i]==='Files') return true; return false; }
          function over(e){ if(!files(e)) return; e.preventDefault(); e.dataTransfer.dropEffect = window.__magpieFiles ? 'copy' : 'none'; }
          function drop(e){
            if(!files(e)) return; e.preventDefault(); e.stopPropagation();
            if(window.__magpieFiles && window.chrome && window.chrome.webview && window.chrome.webview.postMessageWithAdditionalObjects){
              try{ window.chrome.webview.postMessageWithAdditionalObjects(JSON.stringify({t:'dropFiles'}), e.dataTransfer.files); }catch(err){}
            }
          }
          function arm(d){ if(!d || d.__magpieDrop) return; d.__magpieDrop = true; d.addEventListener('dragover', over, true); d.addEventListener('drop', drop, true); }
          arm(document);
          // Each email is shown in a frame of its own, where no script runs: its page is armed from here.
          document.addEventListener('load', function(e){ var f = e.target; if(f && f.tagName === 'IFRAME'){ try{ arm(f.contentDocument); }catch(err){} } }, true);
        })();
        """;

    /// <summary>Tells the page whether dropped files are taken (the setting can change while the page is open).</summary>
    public static string ReaderSwitch(bool takesFiles) => "window.__magpieFiles=" + (takesFiles ? "true" : "false") + ";";
}
