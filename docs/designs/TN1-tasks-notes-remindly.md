# TN1 — Tasks and notes, shared with Remindly (queue Q63, issue #72)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/3gGaGmwAc97kqC67RkHAoN) (yours alone until you share it) · the same page as a file: `docs/designs/TN1-tasks-notes-remindly.html`

## 1. What you need to decide

Magpie can keep tasks and private notes on an email by itself. Remindly has **no safe way in** for another program today, so "two-way with Remindly's store" cannot be built safely as the issue words it. Recommended: Magpie keeps its own tasks and notes on this PC, and **Send to Remindly** hands a task over, one way, through a small inbox folder that Remindly has to get first.

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Where do tasks and notes live? | **A** Magpie keeps them on this PC; **Send to Remindly** hands a task over (one way) · **B** Magpie reads and writes Remindly's own file (two-way, as the issue says) · **C** Remindly is the only place; Magpie keeps only a line that says where the task went | **A** — B is not safe today (section 4); C comes as a switch of A |
| 2 | Remindly has no way in today. How does a task get there? | **A** A small change in Remindly first: an inbox folder that Remindly empties by itself · **B** Nothing changes in Remindly: Magpie writes a file and you import it by hand · **C** No hand-over for now: only **Copy task as text** | **A** — needs a Remindly release from its own repository; Magpie's part does not wait for it |
| 3 | What happens when you press **Task**? | **A** A small card: title, due date, note, then **Make task** · **B** The task is made at once from the subject; you edit it after · **C** A menu of dates first, like Snooze | **A** — B is a setting |
| 4 | Where do an email's tasks and note show in the reader? | **A** A strip under the subject · **B** A chip beside the subject that opens a card · **C** A panel at the side of the reader | **A** — B is a setting |
| 5 | What happens to tasks and notes when their email is deleted for good? | **A** They stay and say **Email deleted** · **B** Magpie asks when you delete for good · **C** They are deleted with the email | **A** — B and C are settings |

Answer in one line: `TN1 approved: 1-A, 2-A, 3-A, 4-A, 5-A` — these are the recommended picks; change a letter to pick another option. The canvas has a picture for each option; this file is enough to build from.

## 2. What was asked

| SrNo. | Who, when | Words |
|---|---|---|
| 1 | Krishna, in the chat of 7 Oct 2026; filed as issue #72 on 7 Oct 2026 (label `1.2.0`, no comments) | "[Q63] Tasks and notes, shared with Remindly" |
| 2 | The issue's text | "Queue item #63 (no design yet). Turn an email into a task or note; two-way with Remindly's store. Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 3 | `docs/ROADMAP-1.2.0.md`, section "#77 — The desktop workspace plan", checked against `main` on 26 Dec 2026 | Piece 3 left to build: "Private notes on an email, and tasks linked to an email — kept on this PC only". Piece 4 (Today view) "needs piece 3 for the tasks". "Out of this issue by its own text: Remindly synchronisation (#72)". |

So this design covers piece 3 of #77 (the Magpie side) and #72 (the Remindly side) together. The queue table of the roadmap on `main` has no row for Q63 yet; this branch does not edit the roadmap.

## 3. What Magpie has today

Read in the code of `main` at release 27.1.0, on 26 Dec 2026; this branch now stands on 28.0.0. Nobody could run the app here. The files that changed up to 28.0.0 were looked at again on 31 Dec 2026 (read, not run): 28.0.0 changed Magpie's colours and nothing else that this design rests on, so nothing below had to be corrected — the toolbar's list of ids, the reader's shared head, the sidebar lists and the free keys **T** and **N** are as they were — and only two notes were added: that the canvas pictures were drawn before the new colours (section 9, row 1), and a build note on the colour checks of 28.0.0 (section 10, Windows, row 9); one file name in the build notes was made exact (row 4 there).

| SrNo. | Thing | Where in the code | Since (version, when CHANGELOG.md says) |
|---|---|---|---|
| 1 | No task and no note on an email. The store has no table for either | `common/src/Magpie.Core/Storage/MailStore.cs` (`SchemaVersion = 11`; tables `messages`, `bodies`, `reminders`, `local_drafts` … — none for tasks or notes) | — |
| 2 | Reminders on a conversation: "Remind me if nobody replies by…" and "Bring this back to the top on…" | Table `reminders`; `Reminder` in `Models/Mail.cs`; `MailEngine.CheckReminders` / `DueReminders` / `WaitingReminders` / `DismissReminder`; menu `ReaderMenus.Remind` | 1.0.0 (27 Sep 2026) |
| 3 | Snooze and Set aside (key **L**), kept on this PC | `MailEngine.Snooze`, `MailEngine.SetAside`; `messages.snooze_until` | Snooze 1.0.0 (27 Sep 2026); Set aside 1.2.0 (29 Sep 2026) |
| 4 | Sidebar lists **Reminders due**, **Set aside**, **Follow up**. Follow up is built from reminders, one row per conversation | `MainViewModel.cs`: `NavKind`, the `Smart.Add(…)` lines, the `NavKind.FollowUp or NavKind.RemindersDue` branch | Follow up 1.0.0 (from `docs/FEATURES.md` row 10 — CHANGELOG.md does not name it); Reminders due 7.0.0 (8 Oct 2026) |
| 5 | Toolbar above a conversation: a list of ids the user shows, hides and orders | `Appearance.ToolbarIds` / `ShownWhenAdded` in `Settings/AppSettings.cs`; `ToolbarButtonVm.Defs`; `ReaderActions.Run` | Toolbar 1.1.0 (28 Sep 2026) |
| 6 | One head for both readers (main pane and the email window): toolbar, subject, banners | `Views/ReaderHeadView.xaml(.cs)`, `Services/ReaderActions.cs` (`IReaderHost`), `Views/ThreadWindow.cs` | 21.0.0 (23 Nov 2026) |
| 7 | Subject card with "Make an event from this email" — the nearest thing to "make something from an email" | `HoverMenus.ForSubject` (ids S1–S9), `ReaderHover.cs` case `"S7"`; `HoverMenus.CleanSubject` = the subject without "Re:" / "Fwd:" | 3.0.0 (30 Sep 2026) |
| 8 | Commands (Ctrl+K) | `MainWindow.Productivity.cs`, `CommandPaletteWindow.cs` | 7.0.0 (8 Oct 2026) |
| 9 | An ID for every email, the same in every folder and every mail app, and **Copy email reference** | `Mail/EmailReference.cs` (`EmailId`, `ConversationId`, `Text`) | 19.0.0 (14 Nov 2026) |
| 10 | Every copy of one email, found by its ID (Gmail keeps one email in several folders) | `MailStore.CopiesOf` in `Storage/MailStore.Trash.cs` | Not stated in CHANGELOG.md |
| 11 | Only one Magpie runs. A second start hands its words to the first through a pipe; the first opens a `mailto:` or a Send with Magpie request | `windows/Magpie.App/Program.cs` (`PipeName = "Magpie.Mail.Activate.v1"`), `App.xaml.cs` (pipe handler), `MainWindow.OpenThread(accountId, threadKey)` | Send with Magpie 23.0.0 (4 Dec 2026); the pipe itself is not stated in CHANGELOG.md |
| 12 | **No link that opens one email.** No `magpie:` link, no start word for it; the installer registers none | `Program.cs`, `windows/installer/Magpie.iss`, `Services/Ui.cs` (opens web links, `mailto:` and files only) | — |
| 13 | A safe way to hand something to a running program: one small file per request, written under another name first, then renamed | `SendWith/SendRequests.cs` | 23.0.0 (4 Dec 2026) |
| 14 | Magpie writes its own right-click entries for this Windows user | `SendWith/ShellMenus.cs` (`ExplorerMenu`, under `Software\Classes`) | 23.0.0 (4 Dec 2026) |
| 15 | Tables that are made on every start without a new schema number | `MailStore.SavedContacts.cs`, `MailStore.DraftGroups.cs`, `MailStore.Productivity.cs` (`EnsureProductivitySchema`) | 9.0.0, 26.0.0, 7.0.0 |
| 16 | A contact's note. It is synced to Google, so it is not a private note | `SavedContact.Notes` in `Models/Contacts.cs` | 9.0.0 (24 Oct 2026) |
| 17 | Removing an account deletes its rows, reminders included | `MailStore.DeleteAccount` | Not stated in CHANGELOG.md |
| 18 | The Mac has no reminders, snooze, set aside or tags; its list's right-click menu has one line, "Save Email As…" | `docs/FEATURES.md` rows 7, 10, 23 ("Not yet"); `macOS/Magpie.Mac/MainWindow.axaml` (`ThreadMenu`) | Mac app 8.0.0 (10 Oct 2026) |

**What Remindly has today** — read in a read-only copy of the `remindly-app` repository, version 2.46.0. Nothing was changed there. The real repository may be newer.

| SrNo. | Thing | Where in Remindly's code |
|---|---|---|
| 1 | Runs on Android and on Windows. No Mac app ("No app yet") | `README.md` |
| 2 | On Windows everything is in **one file**, `%LOCALAPPDATA%\Remindly\remindly-data.json`, plain text. That is the first profile and the usual folder; there can be five profiles in all, each other one with its own folder, and a start option (`--data-dir`) can move the folder | `windows/src/Remindly.Core/Storage.cs` (`AppPaths.DataFile`, `DataStore`), `Profiles.cs` (`Max = 5`), `Remindly.App/Program.cs` (`--data-dir`) |
| 3 | The running Remindly holds all of it in memory, never reads the file again, and writes the **whole file** on every change. No lock, no watcher | `Services/AppState.cs` ("The single owner of Remindly's data on this PC"), `DataStore.Save` |
| 4 | So a change another program writes into that file while Remindly runs is **lost** at Remindly's next save. Remindly normally stays running in the notification area | `Models.cs` (`CloseToTray = true`), `AppState.Load` |
| 5 | Nothing in its documents says another program may read or write the file. The word "Magpie" appears nowhere | `docs/`, a search of the whole copy |
| 6 | No start word adds a task; no link (`remindly:`) is registered; no pipe; no folder it watches | `windows/src/Remindly.App/Program.cs` (`StartOptions.Parse`), `Services/SingleInstance.cs`, `windows/installer/Remindly.iss` |
| 7 | The only way in on Windows: Settings → Backup and your phone → **Import a backup…**, by hand. It merges by id (the newer copy wins) — and it also takes over some sharing settings from the imported file | `SettingsView.cs` (`Import`), `DataStore.MergeInto` |
| 8 | On the phone: Remindly is a share target for plain text. Text with a web link becomes a Learn item, other text a task | `app/src/main/AndroidManifest.xml`, `MainActivity.kt` (`handleShare`) |
| 9 | A task holds: title, notes, due date and time, priority, alert, repeat, list, done, and a link field. A task with a link shows **Open link**, which Windows opens with whatever program owns that kind of link | `Models.cs` (`Item`, `Url`), `ItemsView.cs` (`ItemMenu`), `InstallInfo.TryOpenUrl` |
| 10 | There is **no note** as its own thing. A note is a task without a reminder | `docs/RELEASE-NOTES.md` ("an item can now simply be a note") |
| 11 | PC and phone are kept the same through Google sign-in and Firestore (marked beta). A task that reaches Remindly on the PC reaches the phone that way | `docs/CLOUD-SYNC-WINDOWS.md`, `Sync/FirestoreTransport.cs` |

## 4. Options

### Question 1 — Where do tasks and notes live?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Magpie keeps tasks and notes in its own store on this PC. **Send to Remindly** hands one task over; from then on Remindly owns it and Magpie keeps a line "In Remindly" | Works today without Remindly. Private notes stay private. Offline. Is piece 3 of #77, which piece 4 (Today) needs. Nothing can be lost in either program | One way: a task ticked in Remindly is not ticked in Magpie. That is why a sent task loses its tick box in Magpie (section 5, row 12) | **Recommended** |
| B | Magpie reads and writes `remindly-data.json` itself, both ways | Is what the issue says. One list of tasks everywhere | Not safe today: Remindly rewrites the whole file from memory, so Magpie's change is lost, or Magpie overwrites Remindly's (section 3, Remindly rows 3–5). Remindly would have to: document the file and promise to keep its shape; read it again when another program changed it, or lock it; merge instead of overwrite. Magpie would have to follow Remindly's own id and delete rules, and every change of Remindly's file could break Magpie. Notes have no place there | **Not recommended**, also after such changes. Two-way is better done later with two folders: tasks in through the inbox of question 2, changes back through a second folder (section 8, row 1) |
| C | Remindly is the only place. Magpie makes the task there and keeps only a line with the link | One place to tick. Nothing doubled | Needs the same way in as A. Private notes cannot go: Remindly has no note, and whatever is in Remindly goes to its cloud. Without Remindly on the PC there is nothing | **As a switch of A**: "Send every new task to Remindly" (off) gives this for tasks |

### Question 2 — How does a task get into Remindly?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Remindly gets an **inbox folder**: `%LOCALAPPDATA%\Remindly\inbox`. Remindly makes the folder itself, watches it, adds every task file it finds through its own code, and deletes the file. Magpie only drops one small file per task | Safe: Remindly alone touches its data. Works when Remindly is running and when it is closed (taken at its next start). The task then reaches the phone through Remindly's own sync. Small in Remindly: one watcher, one check at start, one page of documentation. No change to Remindly's phone app or its data shape | Needs a Remindly release first. It is another repository: this session could not write there, and it needs its own design and PR | **Recommended**. Until that Remindly is installed, Magpie does not show **Send to Remindly** at all |
| B | Nothing changes in Remindly. Magpie writes a file in the shape of a Remindly backup; you open Remindly → Settings → Backup and your phone → **Import a backup…** and pick it | Works with today's Remindly | Five clicks for each hand-over. Magpie would have to make ids the way Remindly does. The import also takes over sharing settings from the file (`DataStore.MergeInto`), so a file made by Magpie could change settings in Remindly. The backup shape is not promised to other programs | **Not recommended** |
| C | No hand-over for now. Each task has **Copy task as text**; you paste it where you like | Nothing to break. No Remindly work | Not "shared with Remindly" in any real way. No link back you can click | **In every option** as a small extra; alone it does not answer the issue |
| — | Looked at, not offered: a start word (`Remindly.exe --add-task`) or a `remindly:` link | — | A second Remindly only wakes the first one (`SingleInstance.cs`); it would still need a file or a pipe behind it. More work than the folder for the same result | Not offered |

### Question 3 — What happens when you press Task?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | A small card opens: the title (the subject, selected, ready to type over), due date, an optional note, **Also send to Remindly**. **Make task** or Enter makes it | A subject is rarely a good task title ("Re: Fwd: invoice"). One place for the date and the tick. The same shape as the note card | One more step than B | **Recommended** (default) |
| B | The task is made at once: title = the subject, no date. A toast offers **Edit** and **Undo** | Fastest: one key | Tasks with titles nobody tidied. The date comes later or never | **A setting**: "When I press Task: Make it at once" |
| C | A menu of dates first (No date · Today · Tomorrow · Next week · Pick date & time…), as Snooze has | Familiar | The title cannot be changed on the way. A third way to do one thing | Not offered as a setting |

### Question 4 — Where do an email's tasks and note show in the reader?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | A strip under the subject, in the head both readers share: one line per task with its tick box, then the note | Seen at once. Tick without opening anything. The same in the main pane and the email window | Takes height: one line per task. More than three tasks fold into "2 more" | **Recommended** (default) |
| B | A chip beside the subject ("1 task · Note") that opens a card with the same lines | No height used. Like the deletion-date chip (DD1 R2) | One click before you see or tick anything | **A setting** |
| C | A panel at the right of the reader | Room for long notes | Takes width from the email in every reader; a third column in a narrow window; much more to build | Not offered |

### Question 5 — When the email is deleted for good

Moving an email to Trash changes nothing: it is still there, and the link opens it in Trash. The question is what happens when it is gone for good (Delete forever, Empty Trash, Trash emptying by itself, a deletion in another mail app).

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Tasks and notes stay. They keep the subject, sender and date they copied, and say **Email deleted** | A task is still to do when its email is gone. Magpie never deletes something you wrote without being told | Lines without an email collect until you delete them | **Recommended** (default) |
| B | Magpie asks when you delete for good: the question it already shows ("Delete 1 email for good?", `MainViewModel.DeleteForeverAsync`) gets one tick, "Keep its 1 task and its note", ticked | You decide each time, without a second question | One more thing to read while deleting. Cannot ask when Trash empties by itself or the email is deleted elsewhere — then A applies | **A setting** |
| C | They are deleted with the email | Nothing left behind | Text you wrote disappears without a question. A task vanishes because Trash emptied itself | **A setting**, never the default |

## 5. How it behaves

For the recommended picks: 1-A, 2-A, 3-A, 4-A, 5-A. Names of new files and classes are proposals for the builder.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | Two new toolbar buttons above a conversation. **Task** is shown when it is added; **Note** waits under More ⋯ until you show it (Settings → Appearance → Toolbar buttons, as for every button). Keys **T** and **N** (both are free in the list and in the email window) | **Task** — tip "Make a task from this email" · **Note** — tip "Write a private note on this email" | `Appearance.ToolbarIds` + `task`, `note`; `ShownWhenAdded` + `task`; `ToolbarButtonVm.Defs`; `ReaderActions.Run`; keys in `MainWindow.xaml.cs` and `ThreadWindow.cs` |
| 2 | **Task** opens a small card at the button. The title is the subject without "Re:" / "Fwd:", selected. Enter makes the task; Esc closes | Heading **Make a task** · box **Task** · **Due**: **No date** · **Today** · **Tomorrow** · **Next week** · **Pick date & time…** · box **Note** with "Add a note (optional)" · line "From Anita Rao · 24 Dec 2026" · small line "Kept on this PC. The email's text is not copied." · buttons **Make task** · **Cancel** | New `Views/TaskCard.cs` (code-built; names `TaskTitleBox`, `TaskDueChips`, `TaskNoteBox`, `TaskRemindlyTick`, `TaskMakeButton`); words in new Core `Tasks/EmailTasks.cs`; title from `HoverMenus.CleanSubject`; date picker = the existing `PickTimeDialog` |
| 3 | What a task copies from the email: the subject (as the title you can change), the sender's name and address, the email's date, the email's ID and the account. **Never the email's text and never an attachment** | — | New `Models/Tasks.cs` (`EmailTask`, `EmailNote`); new `MailStore.Tasks.cs` (tables `email_tasks`, `email_notes`) |
| 4 | A task belongs to one email: the newest of the conversation when you press the button. It is found again by the email's ID, so it follows the email into any folder and is the same for every copy Gmail keeps | — | `EmailTasks.Anchor`; lookup by Message-ID beside `MailStore.CopiesOf` (a new `FindByMessageId`) |
| 5 | After **Make task**: a toast, and the task shows in the strip | "Task made" · **Undo** | `MailEngine.MakeTask`, event `TasksChanged`; toast through `MainViewModel` |
| 6 | **Note** opens the note card. One note for each conversation; if there is one, the button opens it | Heading **Note** · line "Only on this PC. It is never sent with a reply or a forward." · buttons **Save note** · **Delete note** · **Cancel** · toast "Note saved" | New `Views/NoteCard.cs`; `MailEngine.SaveNote` / `DeleteNote` |
| 7 | The strip under the subject, in both readers. One line per task: tick box, title, due date. Then the note. More than three tasks: the rest folds | "Due Mon 28 Dec" · "Overdue · due Mon 21 Dec" · "Done 25 Dec" · "2 more" · **Note** · "26 Dec 2026" · **Edit** | `Views/ReaderHeadView.xaml` (new `TaskStrip`, above the AI summary); new `ViewModels/ThreadTasks.cs` (`RefreshTasks`) |
| 8 | Ticking a task marks it done; the line stays, greyed, until the conversation is left | "Task done" · **Undo** | `MailEngine.SetTaskDone` |
| 9 | Each task line has a ⋯ menu | **Edit…** · **Send to Remindly** · **Copy task as text** · **Delete task** | `Services/ReaderActions.cs` (a `TaskMenu`), Magpie's own menu templates |
| 10 | A conversation with a task or a note has a small mark on its row in the list | Tip "1 task to do" · "2 tasks, 1 done" · "Note" | `ThreadItem` (`TaskMark`, `NoteMark`); counts from one query for the shown rows |
| 11 | A new list in the sidebar, after Follow up, with the number of tasks to do. One row per task or note; choosing a row shows its email in the reading pane | **Tasks & notes** · filters **To do** · **In Remindly** · **Done** · **Notes** · empty: "No tasks yet. Press T on an email to make one." | `NavKind.Tasks` in `MainViewModel.cs`; new `MainViewModel.Tasks.cs`; rows built one per email as the person list does (`ThreadItem.PersonRowId`) |
| 12 | **Send to Remindly** hands the task over. Magpie writes one small file into Remindly's inbox folder. From then on Remindly owns the task: the line in Magpie loses its tick box, is not counted as to do, and says where it went | "Sent to Remindly" · mark **In Remindly** — tip "Handed to Remindly on 26 Dec 2026. Tick it off there." · while the file waits: **Waiting for Remindly** — tip "Remindly takes it the next time it starts." | New Core `Tasks/RemindlyInbox.cs` (`CanTake`, `Write`, `Waiting`); written the way `SendRequests` writes (other name first, then renamed) |
| 13 | What goes to Remindly: the title, your note on the task, the due date, one line "Email from Anita Rao, 24 Dec 2026: Trip to Jaipur — final itinerary", and the link back. **Not** the email's text, not the sender's address, never the private note of row 6 | — | `RemindlyInbox.FileFor(task)` |
| 14 | **Send to Remindly** is shown only when Remindly's inbox folder exists on this PC — Remindly makes that folder, Magpie never does. Without it the line is not there, and Settings says why | "Remindly on this PC cannot take tasks from Magpie yet. Update Remindly." or "Remindly is not on this PC." | `RemindlyInbox.CanTake`; Settings row of section 7 |
| 15 | The link back: `magpie:email?id=…` with the email's ID. Magpie registers `magpie:` for this Windows user at start. Opening the link (from Remindly's **Open link**, or anywhere) starts or wakes Magpie and shows that email. A link can only open an email; it can never delete, send or change anything | When the email is gone: "This email is no longer in Magpie." | New Core `Tasks/EmailLink.cs` (`For`, `TryParse`); new `Services/MagpieLink.cs` (the registry entry, like `ExplorerMenu`); a branch in the pipe handler of `App.xaml.cs` → `MainWindow.OpenThread` |
| 16 | In Remindly the task arrives in Tasks, ungrouped, with the title, notes, due date and **Open link**. On the phone the same task shows without the link (the phone shows links only on Learn items) | (Remindly's own words) | Remindly's repository — see section 10, "Remindly" |
| 17 | Right-click on an email in the list | **Make a task…** · **Write a note…** or **Edit note…** | `MainWindow.OnListMenuOpened` |
| 18 | The bar of ticked emails gets **Task**: one task for each ticked conversation, made at once with the subject as the title and no date. At most 25 at a time | "5 tasks made" · **Undo** · over the limit: "Tick 25 emails or fewer to make tasks." | `MainWindow.xaml` (a `BulkTask` button), `MainWindow.OnBulkAction` |
| 19 | Ctrl+K | **Make a task** · **Write a note** · **Tasks & notes** · **Send task to Remindly** · **Tasks and notes settings** | `MainWindow.Productivity.cs` |
| 20 | The subject card gets one line, after "Make an event from this email" | **Make a task from this email** | `HoverMenus.ForSubject` (a new id S10), `ReaderHover.cs` |
| 21 | The email goes to Trash: nothing changes; the task's email opens in Trash. The email is gone for good: tasks and notes stay and say so | **Email deleted** — tip "The email this was made from is no longer in Magpie." | Worked out when shown (no email with that ID any more); no change to delete code |
| 22 | In Trash and Spam the two buttons are not shown (an email there is on its way out). Tasks and notes made before still show | — | The `Filter` in `ReaderHeadView.Attach`; the Trash / Spam branch of `OnListMenuOpened` stays as it is |
| 23 | Drafts (on this PC or on the server) get no task and no note | — | A draft kept on this PC: the draft branch of `OnListMenuOpened` (Open draft, Delete draft) stays as it is. A draft on the mail server has the ordinary right-click menu and toolbar today, so the builder adds a check there (`ThreadViewModel.IsDraftFolder`) |
| 24 | Several accounts: a task remembers the account it was made in. The list shows the account's colour dot as every row does | — | `email_tasks.account_email` |
| 25 | A removed account: its tasks and notes stay, with **Account removed**. If the account is added again they find their emails again (they remember the account by its address, not by an inner number) | **Account removed** — tip "This task came from an account that is no longer in Magpie." | The new tables are not added to the list in `MailStore.DeleteAccount` |
| 26 | Offline: everything works. Tasks, notes and the hand-over to Remindly are files on this PC. The task reaches the phone when Remindly next syncs | — | — |
| 27 | An email whose text is not on this PC yet: Task and Note work, because they need only what the list already has (subject, sender, date, ID) | — | — |
| 28 | An email without an ID (rare): the task is made without a link back, and cannot follow the email to another folder | "This email has no ID, so the task cannot open it later." | `EmailTasks.Anchor` |
| 29 | Limits | Title up to 200 characters · note up to 4,000 · 20 tasks for one email: "This email already has 20 tasks." | `EmailTasks` |

**What leaves this PC**

| SrNo. | What | Kept by Magpie on this PC | Goes to Remindly, only when you press Send to Remindly |
|---|---|---|---|
| 1 | Task title, your note on the task, due date | Yes | Yes |
| 2 | One line: sender's name, the email's date and subject | Yes | Yes |
| 3 | The link back (it holds the email's ID, which usually ends in the name of the sender's mail server) | Yes | Yes |
| 4 | The sender's email address | Yes | No |
| 5 | The private note on an email | Yes | Never |
| 6 | The email's text and attachments | Not copied anywhere | Never |

Magpie itself sends nothing to any server for this feature. What is in Remindly is kept in Remindly's own plain file and, when Remindly's cloud sync is on, in Google Firestore under your Google account, and on your phone.

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | A task or a note is made from an email that exists. A message being written has no ID to link to. Once sent, the sent email can get a task |
| Reply | No | The compose window shows no tasks. The private note is never put into a reply. (Offering "Mark the task done?" after you reply is left out of the first build) |
| Reply all | No | As Reply |
| Forward | No | As Reply. A note never travels with a forward |
| Drafts | No | A draft can still change and has no ID others share. A draft kept on this PC keeps its short right-click menu (Open draft, Delete draft); a draft on the mail server has the ordinary menu, without the two new lines |
| The email window | Yes | The same **Task** and **Note** buttons, the same strip, keys **T** and **N**: the head (`ReaderHeadView`) and the buttons (`ReaderActions`) are shared |
| Right-click on an email | Yes | **Make a task…** and **Write a note…** / **Edit note…**. Not in Trash and Spam |
| The bar of ticked emails | Yes, tasks only | **Task**: one task for each ticked conversation, at most 25. No note there: a note is written for one conversation |
| Ctrl+K | Yes | **Make a task**, **Write a note**, **Tasks & notes**, **Send task to Remindly**, **Tasks and notes settings** |
| Settings | Yes | General → **Tasks and notes** (section 7); the two buttons appear in Appearance → Toolbar buttons |
| Mac | No | The Mac app has no reminders, snooze, set aside or tags yet, no toolbar list, and a one-line right-click menu; Remindly has no Mac app. The Core part is shared, so the Mac can follow. Tasks made on Windows do not appear on the Mac: they are kept on one PC |

## 7. Settings it adds

All on Settings → General, under one heading **Tasks and notes** (`RowTasksNotes`). Each is added to `Snapshot()` and `SaveCore`, and to the search `Index`.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| Tasks and notes | General (`RowTasksNotes`, the heading's own index row) | — | task tasks note notes to-do todo private remindly email reminder list |
| When I press Task | General (`RowTaskPress`) | **Ask for the title and date** · other choice: **Make it at once** | task make press card title date at once quick |
| Tasks and notes in the reader | General (`RowTaskLook`) | **Strip under the subject** · other choice: **Chip beside the subject** | task note strip chip reader subject show where |
| When an email is deleted for good | General (`RowTaskDeleted`) | **Keep its tasks and notes** · other choices: **Ask me** · **Delete them too** | task note email deleted delete forever keep ask trash |
| Send to Remindly | General (`RowRemindly`) | On. The row is greyed, with the reason, while Remindly on this PC cannot take tasks | remindly send share phone android reminder task hand over |
| Send every new task to Remindly | General (`RowRemindly`) | Off | remindly every always all tasks automatic phone |

The toolbar buttons **Task** and **Note** need no new setting: they join the existing list in Appearance → Toolbar buttons (its index row gets the words "task note").

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Two-way: a task ticked, renamed or deleted in Remindly changing in Magpie | Needs a second change in Remindly (a folder where it writes what happened to tasks that came from Magpie). First see the one-way build in use |
| 2 | Copying the email's text, or the selected text, into a task or a note | Keeps "never the text" simple and keeps email text out of Remindly's cloud. You can paste what you need yourself |
| 3 | The Mac | Section 6 |
| 4 | A reminder or a sound in Magpie when a task is due | Remindly does alarms; that is what Send to Remindly is for. Magpie shows the date, **Overdue**, and the count |
| 5 | Repeating tasks, priorities, lists, sub-tasks | Remindly's job. A Magpie task has a title, a date, a note and done |
| 6 | Tasks without an email | Magpie is not a to-do program |
| 7 | The Today view (piece 4 of #77) | Its own design; it can now be built on this |
| 8 | Remindly profiles other than the first one; choosing a Remindly list | The first build uses the one inbox folder |
| 9 | Asking "Mark the task done?" after you reply to the email | Small, but it reaches the compose windows; later |
| 10 | Tasks and notes in the settings backup (EX1) and in the accounts copy (SY1) | They live with the mail (`mail.db`), which neither carries. See section 9, row 9 |
| 11 | Searching notes from the main search box (a word such as `has:task`) | The Tasks & notes list is the place to find them in the first build |
| 12 | A task for one chosen email inside a long conversation; a note for each email | The first build anchors to the newest email of the conversation |
| 13 | A title suggested by AI | Not asked |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | Nothing was run. No .NET here, and nobody can run the Windows app, the Mac app or Remindly in this session | Everything in section 3 was read in code. The pictures on the canvas are drawings, not screenshots. They were made before the new colours of 28.0.0, so they still show the teal and cream of 27.1.0, not the indigo and grey Magpie has now |
| 2 | **Send to Remindly needs a change in Remindly first.** It is another repository; this session could not write there | It needs its own design and PR there. Until a Remindly with the inbox folder is installed, Magpie's tasks and notes work, and Send to Remindly is not shown |
| 3 | The issue says "two-way". The recommended first build is one-way | Said plainly so it is your choice, not a surprise. Two-way is row 1 of section 8 |
| 4 | Remindly was read at version 2.46.0 from a copy | If the real repository already has a way in, questions 1 and 2 change |
| 5 | Remindly's **Open link** on a task with a `magpie:` link was read in code, not tried | `ItemsView.ItemMenu` shows it for any task with a link; `InstallInfo.TryOpenUrl` hands the link to Windows. Windows may ask once "Open Magpie?" |
| 6 | Registering `magpie:` for the Windows user was not tried | It follows what `ExplorerMenu` already does. The link is outside input: Magpie accepts only the "open this email" form, limits its length, and does nothing else with it |
| 7 | Privacy | What leaves this PC is in the table under section 5. The email's ID in the link usually shows the sender's mail server name. Remindly's file is plain text; with its cloud sync on, the task is also in Google Firestore |
| 8 | Remindly's sync between PC and phone is marked beta in its own documents | A task handed over on the PC reaches the phone only as well as that sync works |
| 9 | Tasks and notes sit in `mail.db` | They move with the mail folder (DL1) and are as protected as the mail. A reinstall that starts a fresh `mail.db` loses them: emails come back from the server, tasks and notes do not. Say if they should also go into the settings backup |
| 10 | Conversation keys can merge when a late email joins two conversations (`Threading.Resolve`) | That is why tasks hang on the email's ID, not on the conversation key |
| 11 | A removed account keeps its tasks and notes (section 5, row 25), unlike its reminders, which are deleted | Chosen because they are your own writing. Say if you want them deleted with the account |
| 12 | How the toolbar is drawn in Trash and Spam was read only as far as the `Filter` in `ReaderHeadView.Attach` | Row 22 of section 5 needs a check at build time |
| 13 | Keys **T** and **N** are free in `MainWindow.xaml.cs` and `ThreadWindow.cs`, and Settings → Keyboard shortcuts lists neither (`SettingsWindow.xaml.cs`, `FillKeys`). Read in code, not tried | That list is written by hand: the builder adds the two keys to it |
| 14 | Costs, licences, permissions | None found: no new service, no new library, no new Google or Microsoft permission |
| 15 | What could make it impossible | On the Magpie side nothing was found. On the Remindly side: if Remindly is not to be changed, only 2-B (import by hand) and 2-C (text) remain, and neither is a real link |
| 16 | The inbox folder is looked for in Remindly's usual place, `%LOCALAPPDATA%\Remindly\inbox`. A Remindly started with another data folder (its `--data-dir` start option) is not found there. Each Remindly profile runs as its own program; which one takes a task from the one inbox is not settled | With another data folder, Send to Remindly is not shown. Which profile takes the task belongs to Remindly's own design (section 8, row 8) |

## 10. Build notes

For after approval. Nothing here is built.

**Core (shared)**

| SrNo. | File | What |
|---|---|---|
| 1 | `common/src/Magpie.Core/Models/Tasks.cs` (new) | `EmailTask` (id, account by address, Message-ID, conversation key, title, note, due, due has a time, done at, made at, changed at, the copied subject / sender name / sender address / email date, sent to Remindly at, state), `EmailNote` |
| 2 | `common/src/Magpie.Core/Storage/MailStore.Tasks.cs` (new) | Tables `email_tasks` and `email_notes`, made on every start (`EnsureTaskTables`) — **no schema number change**, the way `saved_contacts` and `draft_groups` are made. `TasksFor`, `OpenTasks`, `NotesFor`, `TaskCounts` (for the shown rows), `FindByMessageId`. Not added to `DeleteAccount` |
| 3 | `common/src/Magpie.Core/Tasks/EmailTasks.cs` (new) | Every word of the feature; `TitleFrom` (subject), `Anchor`, `DueChoices`, `DueText`, `RowTip`, `TaskText` (Copy task as text), limits, `EmailGone`, `AccountGone` |
| 4 | `common/src/Magpie.Core/Tasks/EmailLink.cs` (new) | `For(messageId)` → `magpie:email?id=…`; `TryParse` (only this form, length limit) |
| 5 | `common/src/Magpie.Core/Tasks/RemindlyInbox.cs` (new) | `Folder`, `CanTake` (the folder exists; Magpie never makes it), `Write` (other name first, then renamed), `Waiting`, `Rejected`; the file's shape (format `remindly-inbox`, version 1) |
| 6 | `common/src/Magpie.Core/Settings/TaskSettings.cs` (new) | `AppSettings.Tasks`: `Press` (Card default / AtOnce), `Look` (Strip default / Chip), `WhenDeleted` (Keep default / Ask / Delete), `SendToRemindly` (on), `SendEvery` (off); `Normalise()` |
| 7 | `common/src/Magpie.Core/Settings/AppSettings.cs` | `ToolbarIds` + `task`, `note`; `ShownWhenAdded` + `task` |
| 8 | `common/src/Magpie.Core/MailEngine.cs` | `MakeTask`, `SaveTask`, `SetTaskDone`, `DeleteTask`, `SaveNote`, `DeleteNote`, `SendToRemindly`, event `TasksChanged`; with `WhenDeleted` = Delete, the delete-for-good paths remove the lines |
| 9 | `common/src/Magpie.Core/Mail/HoverMenus.cs` | Subject card line S10 |

**Windows**

| SrNo. | File | What |
|---|---|---|
| 1 | `ViewModels/ToolbarButtonVm.cs`, `Services/ReaderActions.cs`, `Views/ReaderHeadView.xaml(.cs)` | Buttons `task` / `note`, the `TaskStrip` (names `TaskStrip`, `TaskLines`, `NoteLine`, `TaskChip` for the chip look), the bin filter |
| 2 | `Views/TaskCard.cs`, `Views/NoteCard.cs` (new, code-built) | The two cards |
| 3 | `ViewModels/ThreadTasks.cs`, `ViewModels/MainViewModel.Tasks.cs` (new) | Reader strip; the **Tasks & notes** list (`NavKind.Tasks`), counts, toasts |
| 4 | `ViewModels/MainViewModel.cs` (the `ThreadItem` class) | Row marks |
| 5 | `MainWindow.xaml(.cs)`, `MainWindow.Productivity.cs`, `Views/ThreadWindow.cs` | Right-click lines, `BulkTask`, keys T / N, Ctrl+K commands, the list's filter bar |
| 6 | `Services/MagpieLink.cs` (new), `App.xaml.cs` | The `magpie:` entry for this Windows user at start; the pipe handler opens the email. The installer's uninstall should remove the entry (`windows/installer/Magpie.iss`) |
| 7 | `ViewModels/SettingsTasks.cs` (new), `Views/SettingsWindow.xaml(.cs)`, `ViewModels/SettingsChanges.cs`, `SettingsViewModel.Index` | The rows of section 7, in `Snapshot()` and `SaveCore`; the keys T and N in the Keyboard shortcuts list (`FillKeys`) |
| 8 | `Services/Icons.cs` | Icons `task`, `note`, `remindly`, each with a light and a dark pair |
| 9 | Colours (new in 28.0.0) | The strip, the cards, the chip and the row marks take their colours from the theme's keys. Since 28.0.0 the build stops on a fill used as the colour of words or icons (`theme-role`) and on a pair of words and surface that is hard to read (`theme-contrast`), both in `windows/build/xaml_check.py`; a new text colour on a new surface is added to that check's list of pairs |

**Mac:** nothing in the first build (section 6).

**Remindly (its own repository, its own design and PR — not part of Magpie's PR)**

| SrNo. | What Remindly needs |
|---|---|
| 1 | Make `%LOCALAPPDATA%\Remindly\inbox` at start. The folder's presence tells Magpie that this Remindly can take tasks |
| 2 | Watch the folder, and check it at start: for each `*.task.json` (format `remindly-inbox`, version 1; fields: an outside id, title, notes, due date and whether it has a time, link) add one task through `AppState` — so it is saved and synced as every task is — then delete the file. A file it cannot read goes to `inbox\rejected` |
| 3 | Remember the outside ids it has taken, in a small file of its own, so the same file twice adds nothing. No new field in its data, so nothing changes for the phone |
| 4 | One page in its documents that states this contract, and tests for it |

**Tests** — one `Release<version>Tests.cs` in `common/tests/Magpie.Core.Tests` (Core logic only): the tables appear on a store made by an older version; make, edit, tick, undo, delete; a task found for every Gmail copy of its email; a merged conversation key; a removed account keeps its lines and they find their emails when the account returns; **Email deleted**; the link's round trip with odd IDs and the refusal of every other form; the inbox file's shape, the rename, `CanTake` false without the folder; `Normalise` of old settings; the title from a subject; limits; what `RemindlyInbox.FileFor` leaves out (address, private note).

**Windows smoke test** — a new `TasksNotesSmoke.cs`: a seeded store; press **Task**, find the card's names, make the task, find its line in `TaskStrip`; tick it; write a note; open **Tasks & notes**; open the email window and find the strip there; send a task to a temporary folder standing in for Remindly's inbox and read the file back.

**Version kind (VB1):** a feature is added → **x**. `release_prep.py apply` works the number out.

**`docs/FEATURES.md` row:** `| <next> | Tasks and notes | Turn an email into a task or write a private note on it, kept on this PC: a strip in the reader, a Tasks & notes list, and Send to Remindly when Remindly on this PC can take tasks | <version> | Yes | Not yet |`

**CHANGELOG:** under `### New`; "Closes #72" only if the Remindly part is counted as done by the hand-over — otherwise #72 stays open for two-way.
