# DF1 — Drag emails onto folders, drop files on Magpie (queue Q54, issue #63)

**Built in 31.0.0 (1 Jan 2027) with Q54-a + D + E + F, the recommended picks, on Krishna's word "build #211 to #214 as stack". Section 11 says how it was built and what has not been tried. Design shown 26 Dec 2026; this is the Q54 part of design SW1 of 3 Nov 2026.**

SW1 was "five small wins" in one release. This design was checked against `main` (release 27.1.0). The options and their letters are SW1's, so an answer given to SW1 still means the same here.

Canvas: [open the canvas](https://claude.ai/artifact/BfaaPJVeZFE5xjKeSZWkpf) (yours alone until you share it) · the same page as a file: `docs/designs/DF1-drag-to-folders.html` (the same content, with pictures and a line of picks to copy).

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | **Q54** — what does dropping an email on a folder or label do? | **a** Move, hold Ctrl to label · **b** Always move · **c** Ask on drop | **a** (as in SW1) |
| 2 | **Add-on D** — do files dropped from File Explorer on the main window start a new email with them attached? | D on · D off | **D on** (as in SW1) |
| 3 | **Add-on E** (new since SW1) — does a dropped *folder* work too, the way Send with Magpie sends a folder? Needs D. | E on · E off | **E on** |
| 4 | **Add-on F** (new since SW1) — is "Add label only" also a line in the Move menus (Gmail accounts)? | F on · F off | **F on** |

Answer in SW1's form, for example: **DF1 approved: Q54-a+D+E+F**

Why two new add-ons, in one line each:

- **E** — since 23.0.0 Magpie can send a folder (Send with Magpie). Without E the main window would refuse a folder that the right-click menu in File Explorer accepts.
- **F** — every option of SW1 names a "label only" action, and SW1's option b says it "stays in the right-click menu". `main` has no such action anywhere (section 3, row 7). It has to be built once for any option; F decides whether the menus show it too.

## 2. What was asked

| SrNo. | Who, when | Words |
|---|---|---|
| 1 | Issue #63, opened 7 Oct 2026, title "[Q54] Drag and drop: emails to folders, files into compose" | "Queue item #54 (no design yet). Drag rows onto sidebar folders / accounts; drop files from Explorer onto the compose window. Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 2 | Comment on the issue, 3 Nov 2026 | "Design **SW1** shown 3 Nov 2026 (covers #62, #63, #64, #66, #68 in one release) … Status: waiting for Krishna's approval and option picks." |
| 3 | SW1 itself, the Q54 part, 3 Nov 2026 | Three options (a Move, hold Ctrl to label · b Always move · c Ask on drop), add-on D (files on the main window), and for all options: Archive = archive, Trash = move to Trash (never delete forever), folder or label = move, no drop on another account's folders, every drop gets Undo. |

No answer to SW1 is recorded in the issue or in `docs/ROADMAP-1.2.0.md`. Of SW1's five items only Q53 (#62) left the bundle: it was built on its own as design OW1 (21.0.0, 23 Nov 2026).

How the issue's words are read here:

- "sidebar folders / accounts" = the folders and labels listed under each account, and the top rows that stand for a folder in every account (Inbox, Archive, Spam, Trash). Moving an email from one account into another is **not** in this design (section 8).
- "files … onto the compose window" is already there (section 3, row 1).

## 3. What Magpie has today

Read in this branch's code on 26 Dec 2026. Nothing here was run: there is no Windows PC and no .NET SDK in this session.

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | Files dropped anywhere on a compose window are attached. A dropped folder is refused with "Folders can't be attached. Drop the files inside the folder instead." | `windows/Magpie.App/Views/ComposeWindow.xaml` (`AllowDrop`, `PreviewDragOver="OnDragOver"`, `PreviewDrop="OnDrop"`), `ComposeWindow.xaml.cs` `AttachDroppedFiles`; the editor page reports its own drops (`common/src/Magpie.Core/Mail/EditorPage.cs`, message `dropFiles`) | 18.2.2 (9 Nov 2026). Before that "only the toolbar and footer took them" (the words of 18.2.2) |
| 2 | An email dragged out of the list becomes an email file (.eml) on the desktop or in a File Explorer folder. Ticked rows travel together when the pressed row is ticked. At most 50 emails; only emails that are whole on this PC. | `windows/Magpie.App/MainWindow.xaml.cs` `OnThreadListDragDown` / `OnThreadListDragMove`; `Services/EmailSaveActions.cs` `DragFiles`; `common/src/Magpie.Core/Mail/EmailSaver.cs` `MaxDragged`, `DragNote`, `SaveEmailSettings.DragOut`; Settings → General → Saving emails → "Drag an email out of Magpie" (`RowSaveDrag`) | 25.0.0 (6 Dec 2026) |
| 3 | The sidebar takes no drops: not the top rows, not the folders and labels under an account, not tags. The main window takes none either. | `windows/Magpie.App/MainWindow.xaml` (no `AllowDrop` in the sidebar or on the window); rows are built by `MainViewModel.BuildNav` as `NavItem` (`NavKind`) | — |
| 4 | Moving with menus: the Move button above an email, the Move row button, right-click "Move to…", "Move ▾" on the bar of ticked emails. The menu lists the account's folders except All Mail, Starred and Important. | `MainWindow.xaml.cs` `RunOnItemsAsync` (case `"move"`), `Services/ReaderActions.cs` `MoveMenu`, `ViewModels/MainViewModel.cs` `RunOnAsync` | Row buttons: 1.1.2 (28 Sep 2026). CHANGELOG.md does not date the others |
| 5 | Undo for list actions is a wait: the rows leave at once, the bar says "Moving to Receipts 2 conversations · 8 s" with **Undo**, and the action runs when the time is up. One wait at a time; a second action makes the first go ahead. 8 seconds; no row in Settings for the number. | `MainViewModel.StartPendingBulk` / `RefreshBulkText` / `UndoBulk` / `CommitPendingBulk`; `RowActionsSettings.BulkUndoSeconds` in `common/src/Magpie.Core/Settings/AppSettings.cs` | 1.1.2 (28 Sep 2026): "Archive, delete and move wait a few seconds with **Undo**" |
| 6 | The actions a drop would use exist: move, archive, to Trash, to Spam, Restore, Not spam. They work at once on this PC and are sent to the server later. | `common/src/Magpie.Core/MailEngine.cs` `MoveTo` / `ArchiveAsync` / `TrashAsync` / `Restore` / `NotSpam`; queued kinds in `PendingOpKind` (`common/src/Magpie.Core/Models/Mail.cs`); sent by `Mail/AccountSync.cs` | Trash and Spam actions: 4.0.0 (1 Oct 2026) |
| 7 | **Nothing adds a Gmail label without moving the email.** Moving to a label takes the email out of the folder it was in. Magpie's own tags are a different thing (kept on this PC only). | `PendingOpKind` has `Move` and no copy; `MailEngine` has no add-label method; `AccountSync` uses a copy only as a fallback inside a move | — |
| 8 | Nothing moves an email between accounts. "Move ▾" on ticked emails of two accounts says "Pick conversations from one account at a time to move them." | `RunOnItemsAsync`; `CommitPendingBulk` skips a folder of another account | — |
| 9 | Gmail labels can be folded away: parents that hold no mail, the Labels / Folders group, "More labels". Accounts fold too. | `common/src/Magpie.Core/Mail/LabelLayout.cs`; `NavItem.IsFold`; `MainViewModel.Navigate` / `ToggleFolder` | 11.1.0 (2 Nov 2026) |
| 10 | Drag to reorder exists only for the lists in Settings. It holds the mouse inside the list; nothing leaves it. | `windows/Magpie.App/Services/DragReorder.cs` (used in `Views/SettingsWindow.xaml` only) | 25.0.0 (6 Dec 2026) |
| 11 | Send with Magpie takes files **and folders** from File Explorer's right-click menu; it asks when the email would be too big. | `windows/Magpie.App/Services/SendWithMagpie.cs` `Handle`; `common/src/Magpie.Core/SendWith/SendPlanner.cs` `Build`; `ComposeWindow.OpenForSendWith` | 23.0.0 (4 Dec 2026) |
| 12 | The reading pane is a web view. A file dropped on it is not handled by Magpie's page. | `MainWindow.xaml` (`Web`); `MainWindow.xaml.cs` `NavigationStarting` → `ThreadViewModel.OnLink` → `Services/Ui.cs` `OpenExternal` (lets `file:` links through). See section 9, row 4 | — |
| 13 | Ctrl+K has "Archive conversation" and "Move conversation to Trash", no move to a folder. | `windows/Magpie.App/MainWindow.Productivity.cs` | — |
| 14 | The Mac app has no drag and drop and no move to a folder. | No `DragDrop` and no `MoveTo` call anywhere in `macOS/Magpie.Mac`; CHANGELOG.md 25.0.0 says dragging out is Windows only | — |

### What changed since 3 Nov 2026

SW1 was drawn against 14.0.0. `main` is 27.1.0 now.

| SrNo. | What `main` did since | Version | For this design |
|---|---|---|---|
| 1 | The whole compose window takes dropped files | 18.2.2 (9 Nov 2026) | **Already done** — the second half of the issue. SW1 said "already works"; on that day only the toolbar and footer took files |
| 2 | An email can be dragged out of the list as a file | 25.0.0 (6 Dec 2026) | **Easier:** the start of a drag, which rows may be dragged, and ticked rows travelling together are built. **Harder:** the gesture is taken — one drag must now do both jobs. Today the files are copied before the drag starts (up to 50 copies), Ctrl, Shift or Alt held at the press stops the drag, and no drag starts when the switch is off or no email is whole on this PC |
| 3 | Drag to reorder in Settings | 25.0.0 (6 Dec 2026) | No clash (row 10 above). Its blue line is not reused; a folder gets an outline instead |
| 4 | Send with Magpie | 23.0.0 (4 Dec 2026) | **Easier**, and the reason for add-on E: a dropped folder has a way in |
| 5 | Auto-deleted label in Trash; Restore keeps an email from its rule | 20.0.0 (21 Nov 2026) | **Harder:** a drop that takes an email out of Trash must keep it from its rule too. Only Restore does that today (section 9, row 3) |
| 6 | Emails with one address | 19.0.0 (14 Nov 2026) | **Harder:** a list whose rows are single emails, from every folder. A move works on whole conversations |
| 7 | An email in its own window | 21.0.0, 21.0.1 (23 Nov 2026) | Neutral: it has no list and no sidebar. Its rule for "which folders does Move work on" (`EmailWindow.ActionFolders`) is the model for section 9, row 2 |
| 8 | Krishna's rule: every design shows the connections table | 6 Dec 2026 | Section 6 is new |
| 9 | How the option boards were built after your "Build" of 6 Dec 2026 (RG6–RG8, DR1, SE1): "the recommended option is the default, the other options are settings" — the words of `docs/ROADMAP-1.2.0.md`, not a rule you wrote down | 6 Dec 2026 | Section 7: the two options not picked stay as a choice in Settings |
| 10 | Not changed, and SW1 assumed it: a "label only" action | — | **Still missing** (row 7 above). SW1's option b says label-only "stays in the right-click menu"; there is no such line. Reason for add-on F |
| 11 | Not changed, and SW1 drew it differently: Undo | — | SW1's picture showed a note "Moved 2 to Receipts · Undo" after the move. Magpie's Undo for the list is the wait on the bar (row 5 above). DF1 uses the wait: no new kind of Undo |
| 12 | Q53 (#62) built on its own as OW1 | 21.0.0 (23 Nov 2026) | SW1 is no longer one release of five. DF1 is Q54 alone |

## 4. Options

### Question 1 — Q54: what a drop on a folder does

The same for every option (SW1's words, checked): a drop on **Archive** archives, on **Trash** moves to Trash (never deletes for good), on a **folder or label** moves. A folder of another account takes no drop. Every drop gets Undo.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **a — Move, hold Ctrl to label** | A plain drag moves (Gmail: the label is put on, the Inbox label comes off). Ctrl + drag onto a Gmail label adds the label only; the email stays where it is. Ticked rows drag together. | Works like File Explorer inside one drive: drag moves, Ctrl + drag copies (Microsoft: "it is standard to copy the dragged data when the CTRL key is pressed", page in section 9, row 12). No extra click. Both actions are one gesture | Ctrl is easy to miss, so the pointer must say it. Needs the label-only action built (every option does) | **Recommended** — the default |
| **b — Always move** | Every drop is a move. No Ctrl. Label-only is done from the menus. | Simplest to learn. Nothing hidden | "From the menus" is only true with add-on F — today there is no label-only line | A choice in Settings |
| **c — Ask on drop** | A small menu opens where you drop: **Move here** · **Add label only** · **Cancel**. | Safest. Shows both actions every time | One more click on every drop. On a folder that is not a Gmail label the menu has only Move here and Cancel | A choice in Settings |

Checked against today's code: all three can be built on what is there (section 3, rows 2, 4, 5, 6). "Several selected rows drag together" means the **ticked** rows; that part already works for dragging out (25.0.0).

### Question 2 — add-on D: files dropped on the main window

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **D on** | Files dropped from File Explorer anywhere on the main window open a new message with them attached. | One gesture to send a file. The compose window already works this way | The reading pane is a web view: its page must pass the drop on (the compose editor's page already does this). One more way to open a window by accident | **Recommended** |
| **D off** | The main window takes no files. | Nothing new to learn | To send a file you first open New message, then drop | — |

### Question 3 — add-on E (new since SW1): a dropped folder

Only with D.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **E on** | A drop that holds a folder goes the Send with Magpie way: the files inside are attached one by one, hidden and system files are left out as Send with Magpie's settings say, and Magpie asks when the email would be too big. | The same folder is accepted from the right-click menu in File Explorer already. No "can't be attached" message | A big folder means many attachments (Send with Magpie asks before it is too big) | **Recommended** |
| **E off** | A dropped folder is refused with the compose window's words: "Folders can't be attached. Drop the files inside the folder instead." | Same as dropping on a compose window today | One place takes folders, another refuses them | — |

### Question 4 — add-on F (new since SW1): "Add label only" in the Move menus

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **F on** | For a Gmail account the Move menus (toolbar Move, row button, right-click "Move to…", "Move ▾" on the bar, the email window) end with **Add label only ▸** and the list of labels. | The label-only action can be reached without a mouse drag and from the keyboard. Makes SW1's option b true | One more line in every Move menu | **Recommended** |
| **F off** | Label-only exists only as Ctrl + drag (option a) or in the drop menu (option c). With option b there is no label-only at all. | Menus stay as they are | An action that only a held key can reach | — |

## 5. How it behaves

For the recommended picks: **Q54-a + D + E + F**. "2 conversations" stands for any number ("1 conversation"). "Receipts" stands for the folder's name.

### 5.1 Dragging and dropping emails

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | **Start.** Press an email in the list and move the mouse. The ticked emails travel together when the pressed row is ticked; otherwise only that row. No drag from the tick box, the round picture, the row's buttons, the scroll bar or a draft kept on this PC (all as today). Ctrl may be held at the press — today Ctrl, Shift or Alt held at the press stops the drag (section 9, row 7). | — | `MainWindow.OnThreadListDragDown` / `OnThreadListDragMove` (changed); new `windows/Magpie.App/Services/EmailDrag.cs` |
| 2 | **What travels.** One drag, two things: Magpie's own mark, which only the sidebar reads, and — when "Drag an email out of Magpie" is on — the email files. The files are made only when something outside the sidebar asks for them, so a drop on a folder copies nothing. | — | `EmailDrag` (a data object with Magpie's format and the file-drop format); `EmailSaveActions.DragFiles` (called late) |
| 3 | **Pointer label.** A small label follows the pointer and says what a drop would do. | Over nothing: "2 conversations". Over a folder: "Move 2 conversations to Receipts". Over a Gmail label a second line: "Hold Ctrl to add the label and keep them here". With Ctrl down: "Add the label Receipts to 2 conversations" | Words: Core `DropRules.PointerText`; the label: `EmailDrag` |
| 4 | **Folder outline.** The row under the pointer gets an outline in the accent colour when it takes the drop. A row that does not take it stays plain and the pointer shows "not allowed". | — | `Styles/Magpie.xaml` (`Button.Folder`, a trigger on `FolderDrop.State`); `Brush.Accent`, `Brush.Accent.Subtle` — no new brush keys |
| 5 | **Drop on a folder or label of the same account** = move. | Bar: "Moving to Receipts 2 conversations · 8 s" and **Undo** (today's words) | New `MainViewModel.DropOn` → `RunOnAsync(items, "move", folder)` → `StartPendingBulk` |
| 6 | **Ctrl + drop on a Gmail label** = the label is added; the emails stay in the list. | Bar: "Adding the label Receipts to 2 conversations · 8 s" and **Undo**. After: "Added the label Receipts to 2 conversations." | `RunOnAsync(items, "label", folder)`; new `MailEngine.AddLabel`; new `PendingOpKind.Copy`; `AccountSync` |
| 7 | **Ctrl on any other folder** changes nothing: it is a plain move, and the second line of the label is not shown. | — | `DropRules.For` |
| 8 | **Drop on Archive** (the top row, an account's Archive folder, Gmail's All Mail) = Archive. | Pointer: "Archive 2 conversations". Bar: "Archiving 2 conversations · 8 s" | `RunOnAsync(items, "archive", null)` |
| 9 | **Drop on Trash** = Delete: to Trash, never for good. A drop of more conversations than the number set in Settings asks first, as the Delete button does. From the Spam list the emails are *moved* to Trash (the Delete action would remove them for good there). | Pointer: "Move 2 conversations to Trash". Bar: "Deleting 2 conversations · 8 s". Question: title "Delete", "Move 12 conversations to Trash?" | `"delete"`; from the Spam list `"move"` with the Trash folder |
| 10 | **Drop on Spam** = the Spam action. | Pointer: "Move 2 conversations to Spam". Bar: "Moving to Spam 2 conversations · 8 s". Without such a folder: "This account has no Spam folder." | `"spam"` |
| 11 | **Drop on Inbox** = move to the Inbox. From the Spam list it is the Not spam action (the sender is allowed too, as the button does). From the Trash list the email also stays safe from the rule that deleted it. | Pointer: "Move 2 conversations to Inbox"; from Spam: "Not spam: move 2 conversations to Inbox". Bar: "Moving to Inbox 2 conversations · 8 s" | `"move"` with the Inbox; from Spam `"notspam"`; from Trash new `MailEngine.MoveOutOfTrash` |
| 12 | **The top rows Inbox, Archive, Spam and Trash** take emails of several accounts at once: each goes to that folder of its own account. | — | `DropRules.For` (`Unified`) |
| 13 | **A folder of another account** takes no drop. | Pointer label: "This folder belongs to another account" | `DropRules.Refusal` |
| 14 | **Ticked emails of two accounts on one account's folder**: no drop. | "Pick conversations from one account at a time to move them." (today's sentence, on the pointer label) | `DropRules.Refusal` |
| 15 | **The folder whose list is showing** takes no drop. | "Already in this folder" | `DropRules.Refusal` |
| 16 | **Rows that never take emails:** Sent, Drafts, Scheduled, Starred, Important, Important (pinned), Other inbox, saved views, Reminders due, Pinned, Snoozed, Set aside, Deleting soon, Follow up, tags, Calendar, Contacts, an account's own line. | "Emails can't be dropped here" | `DropRules.For` → none |
| 17 | **Closed parts open by themselves.** Rest the pointer for 0.7 seconds on a closed account, a label that has labels inside, "Labels" / "Folders" or "More labels": it opens. It stays open after the drop. A label that only groups others never takes the drop itself. | — | New `windows/Magpie.App/Services/FolderDrop.cs` (timer while the pointer is over the row); `MainViewModel.ToggleFolder` |
| 18 | **The sidebar scrolls** when the pointer is within 24 px of its top or bottom during a drag. | — | `FolderDrop` |
| 19 | **Slim icon rail:** the icons take drops the same way; the pointer label names the folder. **Hidden sidebar:** nothing to drop on; the Move menus stay. | — | `FolderDrop` |
| 20 | **Esc** during the drag cancels it. Nothing changes. Folder cards do not open while an email is dragged. | — | Windows does this; `MainWindow.OnNavEnter` returns while `EmailDrag.Running` |
| 21 | **Undo** is the wait Magpie has: the rows leave at once (not for label-only), the bar counts down, **Undo** brings them back, nothing was sent to the server yet. A second action during the wait makes the first go ahead at once. Closing the window runs it. **Exit Magpie** in the tray menu during the wait drops it today, for every list action (read in the code — `MainWindow.OnClosing` returns at once while Magpie is exiting — not tried). | "Undo" | `StartPendingBulk` / `UndoBulk` / `CommitPendingBulk` (as today; `"label"` added) |
| 22 | **Dragging out still works**: drop on the desktop or a File Explorer folder and the email files are made, as since 25.0.0. The note about emails that are not whole on this PC shows only when files were really asked for — not for a drop on a folder. | Today's notes, e.g. "A drag carries at most 50 emails (12 more left out). Use Save for the rest." | `EmailSaver.DragNote`; `EmailDrag` |
| 23 | **More than 50 emails:** all of them go to the folder. The limit of 50 is for files outside Magpie only. | — | `EmailSaver.MaxDragged` (unchanged) |
| 24 | **"Select all N" ticked:** every conversation of the list moves, also those not loaded — as "Move ▾" does. | — | `MainViewModel.CheckedItems` (`AllInView`) |
| 25 | **Offline:** the drop works at once on this PC and reaches the server at the next mail check. A label added with Ctrl shows in that label's list after the next check. | — | `MailEngine` queue (as every action) |
| 26 | **Search results and saved views:** the drop takes the conversation out of the folders the list shows it in (not only the Inbox) — but never out of Sent, Drafts, or Gmail's All Mail, Starred and Important, which a search also reads. That is the rule the Pinned and tag lists follow today. | — | `DropOn` passes those folders (section 9, row 2); the rule is in `MainViewModel.ActionFolders` / `ActionFoldersFor` |
| 27 | **The "Emails with …" list while it shows single emails:** no drop on folders (a move works on whole conversations). Dragging out as a file still works. | Pointer label: "Open the email and use Move — this list shows single emails" | `DropRules.Refusal`; `ThreadItem.IsPersonRow` |
| 28 | **Some of the dragged emails are already in the folder:** they are skipped; the rest move. | After the wait: "1 conversation was already in Receipts." | `MainViewModel.ShowNote` |
| 29 | **The setting "Do nothing"** (section 7): the sidebar takes no emails. With "Drag an email out of Magpie" off as well, no drag starts — exactly as today with that switch off. | — | `EmailDrag.CanStart` |

Option b differs in rows 3, 6 and 7 only: no second line, Ctrl does nothing. Option c differs in rows 5 and 6: the drop opens a menu at the pointer — **Move here** · **Add label only** (Gmail labels only) · **Cancel** — and Esc or a click elsewhere is Cancel. Archive, Trash, Spam and Inbox never ask.

### 5.2 Add-ons D and E — files and folders dropped on the main window

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | Files dragged from File Explorer over the main window: a strip shows under the title bar. | "Drop to start a new email with these files" | `MainWindow.xaml` (`AllowDrop`, strip `FilesDropStrip`); new `Services/FileDrops.cs` |
| 2 | Drop anywhere on the main window — sidebar, list, reading pane, Calendar, Contacts — opens **New message** with the files attached, from the account New message would use. | — | `ComposeWindow.Open(ComposeMode.New, …)` then `AttachDroppedFiles` |
| 3 | Over the reading pane the page itself passes the files on, as the compose editor's page does. | — | Reader page script (Core `ReaderShell`, message `dropFiles`); `MainWindow.OnWebMessage` |
| 4 | **E:** a drop that holds a folder goes the Send with Magpie way with "each file on its own". Too big for the account: its options window asks. | Send with Magpie's own words | `SendWithMagpie.Handle` (made reachable, with the account given) → `ComposeWindow.OpenForSendWith` |
| 5 | Without E a folder is refused. | Title "Attach files": "Folders can't be attached. Drop the files inside the folder instead." | `ComposeWindow.AttachDroppedFiles` (today's words) |
| 6 | A file that is gone when it is dropped. | "One dropped file could not be found." / "3 dropped files could not be found." (today's words) | `AttachDroppedFiles` |
| 7 | No account yet: the Add account window opens instead (as Send with Magpie does). | — | `AddAccountWindow.ShowAdd` |
| 8 | An email dragged from Magpie's own list is never treated as "files for a new email" on the main window. | — | `FileDrops` ignores a drag that carries Magpie's mark |
| 9 | Never a reply: files dropped on the main window always start a **new** message, also while an email is open. | — | — |

### 5.3 Add-on F — "Add label only" in the Move menus

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | For a Gmail account each Move menu ends with a line that opens the list of labels. Picking one adds the label; the email stays where it is. | "Add label only" | One shared builder for `ReaderActions.MoveMenu` and `MainWindow.RunOnItemsAsync` (case `"move"`); Magpie's menu templates in `Styles/Controls.xaml` |
| 2 | From the list (row button, right-click, bar) it waits with Undo as in 5.1 row 6. From the toolbar above an email and from the email window it acts at once, as Move does there today. | "Adding the label Receipts to 2 conversations · 8 s" | `RunOnAsync(items, "label", folder)`; `ThreadViewModel.AddLabel` |
| 3 | Other accounts: the line is not shown. | — | `AccountKind.Gmail` |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | Yes (D, E) | Files — and with E folders — dropped on the main window open New message with them attached. An email dragged from the list onto an open New message window is attached as an email file, as it should be today (25.0.0 and 18.2.2 together, read in the code, not tried; needs "Drag an email out of Magpie" on). |
| Reply | Not reached | A Reply window takes dropped files as today. A drop on the main window never becomes a reply: sending files to the people of the open email by surprise is the risk. |
| Reply all | Not reached | Same as Reply. |
| Forward | Not reached | Same as Reply. Dropping an email on a Forward window attaches it as a file, as today. |
| Drafts | Partly | A draft kept on this PC cannot be dragged (as today). The Drafts row and folders take no drop. The new message D opens is saved as a draft the usual way. |
| The email window | Partly (F) | It has no list to drag from and no sidebar to drop on, so no drag reaches it. Its Move button gets "Add label only" with F. When a drop in the main window moves the email it shows, the window does what it does after "Move ▾" today (not changed, not tried). Files dropped on it are not taken (section 8). |
| Right-click on an email | Yes (F) | "Move to…" stays and, for Gmail, gets "Add label only". A drag cannot start from a menu. The right-click menu of a sidebar folder is not changed. |
| The bar of ticked emails | Yes | Dragging a ticked row drags every ticked email. The bar shows the wait and **Undo** after the drop, as for its own buttons. "Move ▾" gets "Add label only" with F. |
| Ctrl+K | Yes, two commands | A drag needs the mouse, so the keyboard way is added: **Move to folder…** opens the Move menu for the open or ticked emails (there is none today), and **Dragging and dropping settings** opens the Settings row. |
| Settings | Yes | General → new row **Dragging and dropping** with two settings (section 7). "Drag an email out of Magpie" stays where it is, under Saving emails. Both new settings are in Apply's tracking and in the Settings search. |
| Mac | Not reached | The Mac app has no drag and drop and no move to a folder (section 3, row 14), and nobody has run it yet. The rules and the label-only action are in Core, so a later Mac design can use them. |

## 7. Settings it adds

Following the way the option boards of 6 Dec 2026 were built: the recommended option is the default, the other options are choices. Say so if you do not want that here.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Dropping an email on a folder** — choices: "Move it — hold Ctrl to add a Gmail label only" (a) · "Always move it" (b) · "Ask what to do" (c) · "Do nothing" | General → Dragging and dropping (`RowDragDrop`, under Saving emails) | The option Krishna picks; recommended "Move it — hold Ctrl to add a Gmail label only" | drag drop move folder label sidebar mouse ctrl copy gmail archive trash |
| **Drop files on Magpie to start a new email** — a switch (only with add-on D) | General → Dragging and dropping | On | drag drop files folder attach explorer new email window send |

- "Do nothing" is **new since SW1**: since 25.0.0 dragging has a switch, and someone who turned it off to stop drags by accident needs the same for folders.
- Not added: a row for the length of the Undo wait (8 seconds today, no row for it in Settings).
- Both go in `AppSettings` (a new block `DragDrop`, handled in `Normalise()`), in `SettingsChanges.Snapshot()` and `SaveCore`, and in the Settings search `Index`.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Moving an email into another account | No action in Magpie does it; it needs a download and an upload, and its own design |
| 2 | Drop on a tag = add the tag; on Pinned = pin; on Snoozed, Set aside, Follow up; on Starred = star | Each is a different action with its own questions; first the folders |
| 3 | Drop on Sent or Drafts | A wrong drop there hides an email among your own; "Move ▾" still lists them |
| 4 | Ctrl + drop on a folder that is not a Gmail label (a second copy of the email) | It would make a real duplicate on the server; SW1 limited Ctrl to Gmail labels |
| 5 | Dragging a single email out of a conversation in the reading pane | The reading pane is a web view; a drag from it is separate work |
| 6 | Dragging from the "Emails with …" list while it shows single emails | A move works on whole conversations |
| 7 | Files dropped on the email window | SW1 named the main window only |
| 8 | Dropping an email file (.eml) on a folder to put it into the mailbox | That is importing, not part of this queue item |
| 9 | Dragging folders in the sidebar to reorder or nest them | Not asked |
| 10 | Dragging with the right mouse button, touch or pen | Not designed and cannot be tried here |
| 11 | Mac | Section 6 |
| 12 | Opening a hidden sidebar by dragging to the window's edge | Small gain, awkward to get right |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | **Nothing here was run.** Real dragging needs a Windows PC: the pointer label, the outline, parts opening by themselves, the sidebar scrolling, Ctrl read at the drop, the reading pane passing files on. | The first build needs a try by hand on Krishna's PC before it is called done. The smoke test can only call the drop code directly |
| 2 | **Read in code, not tried:** a search started from the Inbox lists emails from every folder except Trash and Spam (`MailEngine.AllMailFolderIds`), but Archive, Delete and Move there work only on the copy in the Inbox (`MainViewModel.ActionFolders`, and `ActionFoldersFor` for the wait). An email that is only in another folder would not move and would come back after the wait. | DF1's drop uses the folders the list shows, without Sent, Drafts, All Mail, Starred and Important (5.1 row 26). **Not settled:** an archived Gmail email found by a search is only in All Mail, so a move does not touch it; a drop on a label would have to add the label instead (the label-only action), and a drop on a folder of another kind of account has the same gap for an email that is only in Sent. If Krishna sees this with the buttons too, it is a bug of its own to fix in the same release |
| 3 | **Read in code, not tried:** Restore keeps an email from the rule that deleted it (`MailStore.KeepRestored`); "Move to…" out of Trash does not (`MailEngine.MoveTo`). An auto-deleted email moved out by hand may be deleted again by its rule. | DF1 gives a move out of Trash the same protection — for the drop and for "Move to…" |
| 4 | **Read in code, not tried:** a file dropped on the reading pane today is likely treated as a link and opened with its Windows program (`NavigationStarting` → `OnLink` → `Ui.OpenExternal` lets `file:` through). The email window has the same page. | With D the page takes the drop instead. Without D it should still be closed (one line per web view). Worth a look on a PC either way |
| 5 | **Files made late.** The plan is to copy the email files only when something outside Magpie asks. Whether File Explorer accepts that from a WPF program without a hitch cannot be checked here. | Fallback: copy at the start as today — then every drag, also one that ends on a folder, pays for up to 50 copies |
| 6 | **A label-only change waiting to be sent, then a downgrade.** The new queued kind is unknown to older versions; they drop a kind they do not know. | The label would silently not be added. Small, but the downgrade rules (#117) should know |
| 7 | **Ctrl at the press.** Today Ctrl, Shift or Alt held at the press stops the drag on purpose (`Keyboard.Modifiers` in `OnThreadListDragDown`). Allowing Ctrl changes that for dragging out too. Not tried: in a list that selects one row, Ctrl + click on the open email may un-select it. | For dragging out it is harmless as far as can be read: File Explorer copies either way. If Ctrl + click gets in the way, Ctrl is pressed after the drag has started instead: the drop is told which keys are down then (`DragEventArgs.KeyStates`) |
| 8 | **The pointer label** may not be possible in the form drawn (a label that follows the pointer during a Windows drag). | Fallback: no label; the folder outline, the pointer's shape and the bar after the drop say what happens |
| 9 | **Undo is the wait, not SW1's note after the move.** | Said in section 3. A true undo after the move would be new work for every list action, not only for drops |
| 10 | **`docs/ROADMAP-1.2.0.md` has no row for queue item 54.** This branch does not edit the roadmap. | A row is to be added when this design is filed |
| 11 | **Four questions, not one.** SW1 had one question and one add-on here. | E and F can be left for later without harm: answer "Q54-a+D" and they stay out |
| 12 | **How Gmail takes a label-only change — from memory, not re-checked.** The plan sends a copy into the label's folder (`PendingOpKind.Copy`). That Gmail then adds the label and keeps one email, not two, is not on Google's page. The page (`developers.google.com/workspace/gmail/imap/imap-extensions`, read 26 Dec 2026) says "Gmail treats labels as folders for the purposes of IMAP" and "You can add labels to a message using the `STORE` command in conjunction with the `X-GM-LABELS` attribute". The same holds for "a plain move puts the label on and takes the Inbox label off". The words about File Explorer and Ctrl are from `learn.microsoft.com/dotnet/desktop/winforms/advanced/walkthrough-performing-a-drag-and-drop-operation-in-windows-forms` (read 26 Dec 2026) | The build either uses the way Google's page names, or proves the copy on a real Gmail account first. The test server is not Gmail: there a copy makes a second email, so the integration test of section 10 shows the copy is sent, not what Gmail does with it |

## 10. Build notes

After approval only. Nothing below exists yet.

| Part | Notes |
|---|---|
| Core | New `common/src/Magpie.Core/Mail/DropRules.cs`: `DropAction` (None, Move, Label, Archive, Trash, Spam, NotSpam, Ask), `DropTarget`, `DragLoad`, `For(target, load, ctrl, mode)`, `Refusal`, `PointerText`, every word of 5.1. `MailEngine.AddLabel(accountId, threadKey, fromFolders, label)` (skips emails already there, by Message-ID) and `MoveOutOfTrash`. `PendingOpKind.Copy` added at the end; `AccountSync` sends it as a copy. New settings block `DragDropSettings` (`OnFolder`, `FilesOnWindow`) in `Settings/`, in `Normalise()` |
| Store | No new table. `pending_ops` keeps the kind as a number, so the schema number does not change |
| Windows | `Services/EmailDrag.cs`, `Services/FolderDrop.cs`, `Services/FileDrops.cs`; `MainWindow.xaml` (sidebar rows, `FilesDropStrip`), `MainWindow.xaml.cs` (the two list handlers, `OnWebMessage`), `ViewModels/MainViewModel.Drop.cs` (`DropOn`), `RunOnAsync` / `StartPendingBulk` / `CommitPendingBulk` (`"label"`), `ReaderActions.MoveMenu`, `ThreadViewModel.AddLabel`, `MainWindow.Productivity.cs` (two commands), `ViewModels/SettingsDragDrop.cs` + `SettingsWindow.xaml` `RowDragDrop`, `SettingsChanges.Snapshot()` + `SaveCore`, `SettingsViewModel` `Index`, `SendWithMagpie.Handle`. Menus use Magpie's templates |
| Tests | One `Release<version>Tests.cs` in `common/tests/Magpie.Core.Tests`: the whole table of `DropRules.For` (every row kind × same account, other account, several accounts × from Inbox, Trash, Spam, search), the pointer words, `AddLabel` queues one copy per email and skips those already there, a move out of Trash keeps the email from its rule, the settings load from an old settings.json. One integration test for the copy against the test server |
| Windows smoke test | New `windows/build/ProductivitySmoke/DragFoldersSmoke.cs`: builds the drag's data, asks each sidebar row for its verdict, drops, reads the bar ("Moving to … · 8 s"), presses Undo; checks the files are made only when asked for; drops files on the main window and finds the compose window with them. It cannot perform a real mouse drag |
| Checks | `xaml_check.py` 0 problems, `--check-refs`, theme parity (no new brush keys planned) |
| Version (VB1) | **New → x** (a feature is added). The two fixes of section 9 rows 3 and 4 are **Fixed** lines in the same release. The number is worked out by `release_prep.py`, never typed |
| `docs/FEATURES.md` | One new row: "Drag emails onto folders; drop files on Magpie to start an email" — Windows Yes, Mac Not yet |
| Windows / Mac | Windows only. Mac: Core parts shared, no UI (section 6) |

## 11. As built (1 Jan 2027, 31.0.0)

Picks: **Q54-a** (a drop moves; Ctrl + drop on a Gmail label adds the label only) **+ D** (the strip for files) **+ E** (files anywhere on the main window) **+ F** ("Add label only" in Move). Options b and c are choices of the new setting.

| SrNo. | Part of the design | As built |
|---|---|---|
| 1 | The rules and every word (5.1) | Core `Mail/DropRules.cs`: `For(target, load, ctrl, mode)` → `DropVerdict` (action, words, second line), `KindOf`, `IsGmailLabel`, `PointerText`, `AskMenu`, the words after a drop, the Settings names. Tested line by line in `Release3100Tests.cs` |
| 2 | One drag for the sidebar and for email files | `Services/EmailDrag.cs`: the drag carries Magpie's mark `Magpie.Emails`; the email files are made the first time a program asks for them, at most once. The note about emails left out shows only when files were really made |
| 3 | The label at the pointer | A small dark box that follows the pointer (`EmailDrag.Say`). If it cannot be shown the drag still works; the outline on the folder stays |
| 4 | The sidebar as a drop target | `Services/FolderDrop.cs` on `SidebarScroll`: the row under the pointer, the outline (`FolderDrop.State` → `DropRing` in `Button.Folder`), opening a closed account or label group after 0.7 s, scrolling within 24 px of the top and bottom. The drop itself runs after the drag has ended, so Trash can ask first |
| 5 | What a drop does | `MainViewModel.Drop.cs` `DropOn`: Archive, Trash, Spam and Not spam go through the same actions as the buttons; a move and a label-only change go through the list's wait with Undo (`"label"` is new there) |
| 6 | Already in the folder | `MailEngine.MoveDropped` skips an email that is in the folder already and the bar says how many ("1 conversation was already in Receipts.") |
| 7 | Label only (section 9, first doubt) | New queued change `PendingOpKind.Copy`, the last kind. On a server that speaks Gmail's extensions Magpie sends the label with `X-GM-LABELS` (MailKit `AddLabelsAsync`), the way Google's page names; on any other server a copy. Nothing changes on this PC until the next mail check lists the email in the label |
| 8 | Move out of Trash (section 9) | `MailEngine.MoveTo` and `MoveDropped` keep an email that leaves Trash from the rule that put it there, as Restore does. This is the first **Fixed** line |
| 9 | Files on the window (D + E) | `Services/FileDrops.cs`: strip `FilesDropStrip`; files only → `ComposeWindow.OpenWithFiles`; with a folder → `SendWithMagpie.Start(SendMode.Separate, …)`. The reading pane is a web page and gets drops itself: `DropRules.ReaderScript` hands the files to the window (message `dropFiles`) and stops a dropped file from being opened as a link — in the email window too, which takes no files. This is the second **Fixed** line |
| 10 | "Add label only" in Move (F) | `ReaderActions.AddLabelOnly` for both Move menus; from the list it waits with Undo, from the toolbar and the email window it acts at once (`ThreadViewModel.AddLabel`) |
| 11 | Settings and Ctrl+K | General → **Dragging and dropping** (`RowDragDrop`, `RowDropFiles`), `AppSettings.DragDrop`; Ctrl+K **Move to folder…** and **Dragging and dropping settings** |

**Different from the text above**

| SrNo. | Design | As built | Why |
|---|---|---|---|
| 1 | An account line shows nothing special | It says "Emails can't be dropped here" and opens after 0.7 s | The table of 5.1 lists the account line among the rows that never take emails |
| 2 | Pointer label over a row with "Do nothing" | Nothing is said and no drag starts from the list unless emails may leave Magpie as files | With both off there is nothing a drag could do |
| 3 | An archived Gmail email found by a search, dropped on a label | It gets the label (it is only in All Mail, which a move never touches) | Otherwise the drop would do nothing without saying so |
| 4 | Email drag over the list or the open email | The "no" pointer | Only the sidebar takes emails |

**Readings made (cloud session, no screen)**

| SrNo. | Check | Result |
|---|---|---|
| 1 | Core tests | 1,730 pass, 38 of them new (`Release3100Tests.cs`) |
| 2 | App build, check program build | 0 warnings, 0 errors |
| 3 | XAML check, missing-assembly check | 0 problems |

**Not tried — needs a PC**

| SrNo. | What | Why it matters |
|---|---|---|
| 1 | A real mouse drag from the list onto the sidebar | The check program calls the drop code directly; it cannot move the mouse |
| 2 | The label at the pointer on a screen (place, flicker, two monitors with different scaling) | It is moved from the pointer's position during the drag |
| 3 | Dragging an email onto the Desktop with the new drag | The files are now made when asked for. The check program reads them the way File Explorer does, but File Explorer itself was not used |
| 4 | Ctrl + drop on a label of a real Gmail account | That Gmail shows one email with one more label was not seen; it is what Google's page says |
| 5 | Files dropped on an open email | The page's hand-over runs inside the reading pane; no check drives it |

