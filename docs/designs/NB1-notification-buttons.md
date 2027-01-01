# NB1 — Buttons on the new-email notification (queue 55, issue #64)

**Built in 32.0.0 (1 Jan 2027) with Q55-a and way A, the recommended picks, on Krishna's word "build #211 to #214 as stack". Section 11 says how it was built and what has not been tried. Design shown 26 Dec 2026.** This is the Q55 part of design SW1 of 3 Nov 2026 ("five small wins"), checked again on 26 Dec 2026 against `main` (release 27.1.0).

Canvas: [open the canvas](https://claude.ai/artifact/Kf1ui6mvPJrq1ix3PHpabR) (yours alone until you share it) · the same page as a file: `docs/designs/NB1-notification-buttons.html` (the same design with pictures). Answer in one line, in SW1's own form: `NB1 approved: Q55-a, 2-A`.

Not verified, said once for the whole document: nobody could run Magpie for Windows or for Mac here, and no Windows PC showed a notification. What Windows does comes from Microsoft's pages (listed in section 10) where one is named, or is marked "not verified". Four things are from memory, not re-checked: Windows holding a notification back during do not disturb, showing it on the lock screen, taking a pressed notification away, and its new-mail sound.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | **Q55 — which buttons the notification has.** SW1's own question, same letters, so an answer to SW1 still means the same | **a** Archive · Delete · Reply — **b** a reply box in the notification, then Archive · Delete — **c** Mark read · Archive · Delete | **a**, as in SW1. As the option boards were built after your "Build" of 6 Dec 2026 ("the recommended option is the default, the other options are settings" — the words of `docs/ROADMAP-1.2.0.md`) a is the default and c is the second choice of one setting. b is built only if you pick it: it needs more (question 2) |
| 2 | **How Magpie shows the notification.** New since SW1 | **A** Windows' own notification, no new library — **B** the library SW1 named (Microsoft's notification toolkit) | **A** for options a and c. Option b needs B, or the same amount of own code |

Everything else is settled below with its reason. The points you are most likely to want changed are in section 9.

## 2. What was asked

| SrNo. | Who, when | Words |
|---|---|---|
| 1 | Issue #64, opened 7 Oct 2026, title "[Q55] Windows toast actions: Archive, Delete, Reply from the notification" | "Queue item #55 (no design yet). Notification buttons that act without opening Magpie. Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 2 | Comment on the issue, 3 Nov 2026 | "Design **SW1** shown 3 Nov 2026 (covers #62, #63, #64, #66, #68 in one release) … Status: waiting for Krishna's approval and option picks." |
| 3 | SW1, Q55, the part for every option | "All options: the old tray balloon becomes a real Windows notification. Clicking its body opens that email in Magpie. When several emails arrive together you get one summary, "5 new emails", with **Open Magpie** and **Mark all read**. Rule-muted and snoozed mail stays silent, as today." |
| 4 | SW1, option a (Recommended) | "Archive and Delete act at once (Delete = Trash) without opening Magpie" · "Reply opens Magpie's compose window with the reply ready" · "The action shows in Magpie's toast with Undo" |
| 5 | SW1, option b | "Type a short reply inside the notification" · "It goes to the Outbox with the normal Undo-send delay" · "No signature or formatting choice there" |
| 6 | SW1, option c | "Three one-click actions, no Reply" · "Good when you mostly triage from notifications" |
| 7 | SW1, note under Q55 | "Needs one new free library (Microsoft's notification toolkit, MIT licence) so the portable and installed Magpie can show buttons. If Windows refuses the notification (Focus assist, or notifications off for Magpie), Magpie falls back to today's balloon." |

No answer to SW1 is recorded in the issue or in `docs/ROADMAP-1.2.0.md`. One of SW1's five items, the email window (#62), was built on its own as OW1 in 21.0.0; the roadmap says "the other four items of SW1 are untouched".

## 3. What Magpie has today

Seen in the code of this branch (`main` at 27.1.0).

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | The new-email notification is a balloon from the icon in the notification area. No buttons. One email: the sender as title, the subject under it. Two or more: "3 new messages" and up to three lines "Sender: Subject". A click opens the main window on the newest one | `windows/Magpie.App/App.xaml.cs` `App.OnNewMail`; `Services/TrayIcon.cs` `TrayIcon.ShowBalloon` (Windows Forms `NotifyIcon.ShowBalloonTip`); `MainWindow.OpenThread` | 1.0.0 (27 Sep 2026) |
| 2 | It shows only while Magpie runs (open, minimised, or closed to the notification area) and never while the main window is the active window. With Magpie fully closed nothing checks for mail, so nothing is announced | `App.OnNewMail` (`main is { IsActive: true }`), `MainWindow.OnClosing` + `AppSettings.CloseToTray` | 1.0.0 |
| 3 | Only the click of the newest balloon works: there is one stored click action, replaced by each new balloon | `TrayIcon._balloonClick` | 1.0.0 |
| 4 | Settings → Notifications: **Show a notification for new mail**, **Only for mail from people**, **Play a sound**, and **Send a test notification** | `AppSettings.Notifications` / `NotifyPeopleOnly` / `NotificationSound`; `Views/SettingsWindow.xaml` rows `RowNotify`, `RowNotifyPeople`, `RowNotifySound`, `RowNotifyTest`; `SettingsWindow.OnTestNotification` | 1.0.0; the test button 2.1.0 (30 Sep 2026) |
| 5 | Quiet mail is taken out before the notification: mail a rule handled ("Skip notification", moved, marked read, deleted, snoozed, set aside) and mail from a new sender that the Gatekeeper holds at the door | `MailEngine.StartAccount` (the `sync.Changed` handler), `MailEngine.RunRules`, `MailEngine.RunGatekeeper`, event `MailEngine.NewMail` | 1.2.0 (29 Sep 2026) |
| 6 | The other notices use the same balloon: "Follow up", "Back from snooze", calendar reminders, a send that failed, "Magpie updated", the accounts copy | `App.xaml.cs` (`engine.ReminderDue`, `SnoozeWoke`, `EventReminderDue`), `Services/AccountsCopyUi.cs` | 1.0.0 to 12.0.0 |
| 7 | Archive and Delete work on a conversation in the folders they are given, first on this PC and then on the server, also offline. Delete moves to Trash, but deletes for good when the copy is already in Trash or Spam, or when the account has no Trash folder | `MailEngine.ArchiveAsync`, `MailEngine.TrashAsync`, `MailEngine.SetRead` | 1.0.0 |
| 8 | Undo for Archive and Delete is a wait: the buttons on email rows and the bar of ticked emails hide the rows, wait 8 seconds ("Deleting 1 conversation · 8 s", **Undo**) and only then act. The reader's own Archive and Delete act at once with no Undo. Nothing in the engine reverses an Archive | `MainViewModel.StartPendingBulk` / `UndoBulk` / `CommitPendingBulk`, `RowActionsSettings.BulkUndoSeconds` (8; no control in Settings); `ThreadViewModel.Archive` / `Delete` | 1.1.2 (28 Sep 2026): "Archive, delete and move wait a few seconds with **Undo**" |
| 9 | A deleted conversation is put back from Trash with **Restore**: it returns to the folder it came from | `MailEngine.Restore`, `MailStore.TrashOrigin`, `MailStore.RecordTrashed` | 4.0.0 (1 Oct 2026) |
| 10 | A reply window opens from one call, with the signature, the quoted email, the writing defaults and the group link | `Views/ComposeWindow.xaml.cs` `ComposeWindow.Open(ComposeMode.Reply, row)`, `Composer.Prepare`, `ComposeWindow.StartFresh` | 1.0.0; defaults and groups later |
| 11 | A one-click reply exists: it replies to the sender with the text above the signature and the quote, through the outbox with the Undo-send wait (10 seconds by default) | `MailEngine.QuickReplyAsync`, `Composer.QuickReply`, `AppSettings.UndoSendSeconds` | 1.2.0 |
| 12 | One copy of Magpie runs. A second start hands its arguments to the running copy and ends, before the start-up screen. The running copy shows its main window for every argument except Send with Magpie | `Program.Main`, `Services/WindowsStartup.cs` (`Local\Magpie.Mail.SingleInstance`), pipe `Magpie.Mail.Activate.v1`, `Program.StartActivationServer` in `App.StartUi` | 1.0.0; arguments that do work without the window 23.0.0 (4 Dec 2026) |
| 13 | The start-up screen follows its setting (always, only after an update, never). A start with Windows (`--tray`) never shows it, whatever the setting | `Program.StartSplash`, Core `SplashPlan.ShouldShow(mode, afterUpdate, startInTray)` | 14.0.0 (3 Nov 2026) |
| 14 | Magpie writes its own entries in the registry of the signed-in user, for the installed and the portable copy, and the uninstaller removes them: the File Explorer menu. Start with Windows is a registry value too | Core `SendWith/ShellMenus.cs` `ExplorerMenu`; `Services/SendWithMagpie.cs` `ApplyMenu`; `Services/TrayIcon.cs` `StartupRegistration`; `windows/installer/Magpie.iss` `[Registry]` (`uninsdeletekey dontcreatekey`) | 23.0.0; Start with Windows 1.0.0 |
| 15 | Two install types: one portable EXE (one file) and a per-user installer. The Start-menu shortcut is a plain one. No link type of Magpie's own is registered | `windows/Magpie.App/Magpie.App.csproj` (`PublishSingleFile`), `windows/installer/Magpie.iss` (`PrivilegesRequired=lowest`, `[Icons]`) | Installer 1.1.0, portable 1.2.0 |
| 16 | The app is built for `net8.0-windows10.0.19041.0`, so the Windows notification types (`Windows.UI.Notifications`) are there without any library. The Windows project adds two libraries of its own, CommunityToolkit.Mvvm and WebView2; MailKit, SQLite and HtmlSanitizer come in with Magpie.Core | `Magpie.App.csproj`, `common/src/Magpie.Core/Magpie.Core.csproj` | 1.2.0 (the project notes give the reason) |
| 17 | Magpie for Mac shows no notification of any kind | No notification code found in `macOS/Magpie.Mac` | — |

### What changed since 3 Nov 2026

| SrNo. | What `main` has now | Easier, harder or already done | What it means here |
|---|---|---|---|
| 1 | Send with Magpie (23.0.0, 4 Dec 2026): a second start can hand over arguments that do their work without showing the window, and Magpie writes and removes its own registry entries for both install types | **Easier** | The buttons can use the same two things. That makes the way without a library (question 2, A) a small step. SW1 could not assume it |
| 2 | The start-up screen (14.0.0, same day as SW1) | **Harder** | A button pressed while Magpie is not running starts Magpie. Archive, Delete and Mark read must start it quietly, like `--tray`, or the start-up screen flashes for a background action |
| 3 | An email in its own window (21.0.0, 23 Nov 2026) and its fix (21.0.1): Delete on a copy that already sits in Trash or Spam is for good, so a window acts only on the folders it was opened from | **Harder** (a trap to avoid) | A button on a notification acts on the Inbox only. An email that has left the Inbox is not touched |
| 4 | Reply windows link saved groups (26.0.0, 10 Dec 2026) and apply the writing defaults (`ComposeWindow.StartFresh`) | **Already done** | The Reply button calls `ComposeWindow.Open(ComposeMode.Reply, row)` and gets both for free |
| 5 | Trash says who deleted an email (20.0.0, 21 Nov 2026) | **Already done** | A Delete from the notification is recorded as deleted by hand (`MailStore.RecordTrashed` without a rule), through `MailEngine.TrashAsync` as it is |
| 6 | How the option boards were built after your "Build" of 6 Dec 2026: the recommended option is the default, the other options are settings (the roadmap's words, not a rule you wrote down). And the connections table (CN1) | **Changes the answer's shape** | Q55-a now means: a by default, c as the other choice in Settings. Section 6 is the CN1 table |

Three things in SW1 that today's code does not bear out. They are not new, but the design has to settle them:

| SrNo. | SW1 said | What the code shows | Settled as |
|---|---|---|---|
| 1 | "Needs one new free library" | The Windows notification types are already in the build (row 16 above). The library is `Microsoft.Toolkit.Uwp.Notifications`: MIT, newest version 7.1.3 of 1 Nov 2022 (nuget.org, looked up again on 26 Dec 2026). The whole package is 1.05 MB there; Magpie would carry one file of it. The author's "about 160 KB" for that file was not re-checked | Question 2. No library for a and c |
| 2 | "Archive and Delete act at once" and "The action shows in Magpie's toast with Undo" | Magpie has no Undo that takes back an Archive. Its Undo for Archive and Delete is the 8-second wait (row 8 above) | The buttons use that same wait and that same bar. To you it is one press; it is done 8 seconds later unless you press **Undo** in Magpie |
| 3 | "If Windows refuses the notification (Focus assist, or notifications off for Magpie), Magpie falls back to today's balloon" | Magpie has no sure way to see Windows' do not disturb (from memory, not re-checked). `ToastNotifier.Setting` only tells "switched off for this app / for this user / by policy" | Do not disturb and "off for Magpie" are your choices in Windows and are respected. The balloon is the fallback only when Windows gives an error |

## 4. Options

### Question 1 — Q55: which buttons (SW1's options, same letters)

In every option: a click on the notification itself opens that email in Magpie; rule-muted, snoozed and held-at-the-door mail stays silent, as today.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **a** Archive · Delete · Reply | Two buttons that act without opening Magpie, and Reply, which opens Magpie's reply window on that email | The three things done most to a new email. Reply uses the real reply window: signature, quoted text, From, groups, drafts all as you know them. Works with way A (no library) | Reply is the one button that brings a Magpie window up. Archive and Delete sit side by side: a wrong press is possible (put right as in section 5, rows 8 to 10) | **Recommended** (SW1's pick too). The default |
| **b** A reply box in the notification, then Archive · Delete | You type in the notification and press send. `MailEngine.QuickReplyAsync` exists for the sending | Fastest for "Yes, 1 pm is fine" | The typed words reach Magpie only through a second, heavier way of being called by Windows (way B, or own code of the same kind). You cannot see or change To or From. Checked against the code: the reply does carry your signature and the quoted email, as quick replies do today — SW1's "No signature … choice there" means no choice, not no signature. Undo exists only inside Magpie, for 10 seconds; from the notification a sent reply cannot be taken back. Enter sends | Not in the first build. Can follow as its own step if you want it |
| **c** Mark read · Archive · Delete | Three buttons, none opens a window | The simplest to build and to test: no window ever opens. Works with way A | No Reply: to answer you click the notification and reply in Magpie. Mark read keeps the email in the Inbox, so it is the weakest of the three for clearing mail | The second choice of the same setting |

### Question 2 — how Magpie shows the notification (new since SW1)

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Windows' own notification, no new library | Magpie builds the notification with the Windows types it already has. Each button is a private link (`magpie-mail:` plus a one-time code) that starts `Magpie.exe`; the start hands the link to the running Magpie and ends, as Send with Magpie does. A click on the notification itself is such a link too | Nothing added to the EXE. Two small registry entries of the signed-in user, written and removed by Magpie itself, the same for the portable and the installed copy. A fixed name for Magpie in Windows, so a moved portable EXE keeps its notification settings | A link cannot carry typed words, so no option b. Each press starts a second `Magpie.exe` for a moment. Two points are not verified on a PC (section 9, rows 1 and 2) | **Recommended** for a and c. Possible now because of 23.0.0 |
| **B** The library SW1 named | `Microsoft.Toolkit.Uwp.Notifications` 7.1.3 (MIT; about 160 KB, a size that was not re-checked). It registers Magpie with Windows and hands every press, with typed words, to the running Magpie without a second start. Microsoft's page says "Works for all types of apps, even Win32 non-MSIX/sparse apps"; the page of the library's older class says the new one "no longer requires a Start menu shortcut" | Carries the typed reply of option b. Microsoft's page describes this exact case | A library whose newest version is of 1 Nov 2022. It writes more: an entry for the app, a second entry that lets Windows start Magpie, and a folder for the icon. Cleaning up must be done by Magpie's own EXE (`ToastNotificationManagerCompat.Uninstall`, "must be called from your app's main EXE"), so the uninstaller would have to run Magpie once more. Its source asks Windows for the id of the running program (`GetAppIDForProcess` in `Win32AppInfo.cs`); for a program that has set no id of its own that is, from memory, its path — so a moved portable EXE may become a new app to Windows and leave the old entries. Not verified | Only if you pick b, or if a try on your PC shows A does not hold |

A third way exists and is ruled out: Microsoft's newer Windows App SDK (`AppNotificationManager`). It brings the whole SDK into the app: its page says the SDK's files are "copied next to the .exe", and Microsoft's pages do not agree on whether such an app can still be one file (one says no, one says yes with extra build settings). That is far more than one notification is worth for a one-file EXE that swaps itself on update.

## 5. How it behaves

For the recommended picks: Q55-a with way A. Where option c differs it says so.

### 5a. The usual path

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | A new email that would get a balloon today gets a Windows notification instead. The same rules decide whether: notifications on, "Only for mail from people", not while Magpie's main window is active, never for rule-muted, snoozed or held mail | App name drawn by Windows: "Magpie". Title: the sender, "Anita Rao". Second line: the subject, "Lunch on Friday?". Third line, when the text is on this PC: its first words, "Are you free at 1? The place near the office has a table…". With two or more accounts a small last line: the account's address | `App.OnNewMail` → new `Services/NewMailNotifier.cs`; words and layout in new Core `Notify/NewMailNotice.cs` (`NoticePlan`, `NoticeText`, `NoticeXml`) |
| 2 | Buttons under it, in this order | **Archive** · **Delete** · **Reply** (option c: **Mark read** · **Archive** · **Delete**) | `NoticeXml.Build`; the choice is `AppSettings.NotificationButtons` (new) |
| 3 | One to three emails arriving together get one notification each, the newest on top. Four or more get one summary with SW1's two buttons. SW1 did not say from how many; three is the number of lines today's balloon lists | "5 new emails" · up to three lines "Anita Rao: Lunch on Friday?" · buttons **Open Magpie** · **Mark all read** | `NoticePlan.For(rows, …)`, `NoticePlan.MaxSingles` = 3 |
| 4 | **Mark all read** marks the emails counted in that summary as read, nothing else in the Inbox | — | new Core `Notify/NoticeActions.cs` → `MailEngine.SetRead` per conversation |
| 5 | A click on the notification itself (not on a button) opens Magpie's main window on that conversation, as the balloon does today. **Open Magpie** on the summary opens the main window on the Inbox | — | `App.ShowMain()` → `MainWindow.OpenThread(accountId, threadKey)` |
| 6 | **Archive** archives the conversation's copies in that account's Inbox, exactly as the Archive button on its row does. Read or unread stays as it was. Magpie's window does not open | Only if Magpie's window is open: the existing bar "Archiving 1 conversation · 8 s" with **Undo** | new `MainViewModel.RunFromNotification(…)` → the existing wait (`StartPendingBulk`) → `MailEngine.ArchiveAsync(accountId, threadKey, inbox)` |
| 7 | **Delete** moves the conversation's copies in that account's Inbox to Trash. Never for good: only the Inbox folder is passed, and the button is not shown for an account that has no Trash folder | "Deleting 1 conversation · 8 s" with **Undo** | same → `MailEngine.TrashAsync(accountId, threadKey, inbox)` |
| 8 | Undo is the same wait as for the buttons on email rows: 8 seconds in which nothing has happened yet. **Undo** is only inside Magpie. A second press on another notification makes the waiting one go ahead (the existing "one at a time" rule) | **Undo** | `MainViewModel.UndoBulk`, `CommitPendingBulk`, `RowActionsSettings.BulkUndoSeconds` |
| 9 | A mistaken **Delete** after the wait: open Magpie → Trash → the conversation → **Restore**. It goes back to the Inbox. Trash keeps it until Trash is emptied | **Restore** (existing) | `MailEngine.Restore` (existing) |
| 10 | A mistaken **Archive** after the wait: open Magpie → Archive (Gmail: All Mail) → the conversation → Move to → Inbox | existing words | `MailEngine.MoveTo` (existing) |
| 11 | **Reply** shows Magpie's main window on that conversation and opens the reply window in front. It is a reply to the sender. Everything after that is the reply window you know: signature, quoted email, From, groups, saved as a draft on this PC while you write, Undo send | the reply window's own words | `App.ShowMain()` → `OpenThread` → `ComposeWindow.Open(ComposeMode.Reply, row)`, the same order as the tray's New message |
| 12 | **Mark read** (option c) marks the conversation read and leaves it in the Inbox. No wait: it is undone with one click in Magpie | — | `MailEngine.SetRead(accountId, threadKey, true)` |
| 13 | After a button is pressed Windows takes that notification away. A notification also goes away by itself when its email is read, archived, deleted or moved in Magpie, or on your phone once Magpie has checked for mail | — | `NewMailNotifier.Remove(tag)` on `MailEngine.Changed`; `ToastNotificationManager.History.Remove` |
| 14 | The sound: when **Play a sound** is on, Windows plays its own new-mail sound with the notification, and keeps it quiet during do not disturb. When it is off the notification is silent. Today Magpie plays a Windows system sound itself, do not disturb or not | — | `NoticeXml` (`<audio>`); `App.OnNewMail` no longer calls `SystemSounds.Asterisk.Play()` for a notification Windows took |
| 15 | **Send a test notification** in Settings shows the sample with the buttons chosen on that page. A press on one changes nothing | Title "Anita Rao (test)", text "Lunch on Friday? — this is how a new email is announced." (both existing). After a press, in Magpie: "That was the test notification. Nothing was changed." | `SettingsWindow.OnTestNotification` |
| 16 | Reminders, "Back from snooze", calendar reminders, failed sends, "Magpie updated" and the accounts copy stay balloons in the first build, without buttons | as today | `TrayIcon.ShowBalloon` (unchanged) |

### 5b. Awkward cases

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | **Magpie is closed to the notification area** (the usual case): the press reaches the running Magpie; its window stays hidden for Archive, Delete and Mark read | — | `Program.Main` hands the link over the pipe; the handler in `App.StartUi` gets a branch for `magpie-mail:` before `ShowMain()` |
| 2 | **Magpie is not running** (an old notification, pressed after Exit Magpie or a restart of the PC): the press starts Magpie. For Archive, Delete and Mark read it starts quietly — no start-up screen, no window — does the action and stays in the notification area, as a start with Windows does. For Reply and for a click on the notification it starts the normal way and then opens the reply or the email | — | new Core `Notify/NoticeLink.cs` `IsQuiet(args)`; `Program.StartSplash` and `App.StartUi` (`startHidden`) treat it like `--tray`; `SplashPlan.ShouldShow(…, startInTray)` as it is |
| 3 | **An old notification, pressed a day later.** Windows keeps a notification at most three days. A press on one whose email has left the Inbox does nothing; the notification usually is gone already (5a row 13) | If Magpie's window is open: "That email is no longer in the Inbox." | `NoticeActions.Resolve` → nothing; `MainViewModel.ShowNote` |
| 4 | **The email is already read.** Archive and Delete work as always. Mark read does nothing | — | `NoticeActions.Resolve` |
| 5 | **A conversation, not one email.** The buttons act on the conversation in the Inbox, as the same buttons on its row do — also on earlier emails of it that are still in the Inbox. Sent copies are not touched | — | `MailEngine.ArchiveAsync` / `TrashAsync` with the Inbox folder only |
| 6 | **Several accounts.** Each notification belongs to the account the email arrived in and acts there. With two or more accounts the address is on the notification | the account's address as the small last line | `NoticeText.AccountLine` |
| 7 | **The account was removed since.** Nothing happens | If Magpie's window is open: "This account is no longer in Magpie." (existing words) | `MailEngine.AccountById` is null → `NoticeActions.Resolve` → nothing |
| 8 | **Offline.** Archive, Delete and Mark read are done on this PC at once and reach the server at the next connection, as every action in Magpie. Reply opens when the email's text is on this PC; otherwise Magpie says what it says today for a reply it cannot load | existing words | pending operations of `MailEngine`; `ComposeWindow.Open` |
| 9 | **Gmail, copies in several folders.** Archive takes the Inbox copy away and the email stays in All Mail, as in Magpie today. Delete moves the Inbox copy to Trash | — | `MailEngine.ArchiveAsync` (`FolderRole.All`), `TrashAsync` |
| 10 | **Trash and Spam.** No notification is ever shown for mail there, and a button never passes those folders to the engine. This is what keeps Delete from deleting for good (the 21.0.1 trap) | — | `NoticeActions.Resolve` gives `FolderRole.Inbox` only |
| 11 | **An account without a Trash folder.** No Delete button on its notifications: there Delete would be for good | the notification has two buttons | `NoticePlan` |
| 12 | **The text is not on this PC yet.** The notification shows sender and subject, without the third line. Reply downloads the text as the reply window does today | — | `MessageRow.Preview`; `ComposeWindow.Open` → `MailEngine.LoadAsync` |
| 13 | **Drafts on this PC.** No notification is shown for a draft. The reply started from a notification is saved as a draft like any other reply | — | `ComposeWindow` (existing) |
| 14 | **A sender not yet let in (Gatekeeper).** Its mail waits at the door and is not announced, as today. So there is never a Reply button, or any button, for it. Once you let the sender in, the next email is announced like any other | — | `MailEngine.RunGatekeeper` (existing) |
| 15 | **Do not disturb in Windows.** Windows does not show or sound the notification; it waits in Windows' notification centre with its buttons. Magpie does not go around that | — | nothing; Windows does it |
| 16 | **Notifications switched off for Magpie in Windows' own settings.** Nothing is shown. Settings → Notifications in Magpie says so | "Windows is set to show no notifications from Magpie. Change it in Windows Settings → System → Notifications." | `ToastNotifier.Setting` read by `NewMailNotifier`; a line under `RowNotify` |
| 17 | **Windows gives an error** when Magpie hands it the notification. Magpie shows today's balloon instead and writes the reason to `magpie.log`. New-mail notifications never get worse than today | the balloon's words of today | `NewMailNotifier.Show` in try / catch → `TrayIcon.ShowBalloon` |
| 18 | **A button fails** (no Archive folder could be made, the store is busy). No message box out of nowhere: a line in the log, and a note in Magpie if its window is open | "Couldn't archive "Lunch on Friday?"" and the engine's reason | `MainViewModel.RunFromNotification` catches; `ShowNote`. Today the wait itself reports a failure in a message box (`Ui.Error` in `CommitPendingBulk`): section 9, row 16 |
| 19 | **Magpie is changing its version** (an update or a downgrade is running). Presses are ignored, as every hand-over is today | — | the frozen check in `App.StartUi`'s handler (existing) |
| 20 | **Privacy: what leaves this PC.** Nothing. The sender, the subject and the first words are handed to Windows on this PC, which keeps them in its notification centre for at most three days and may show them on the lock screen if Windows is set to. The buttons carry a random one-time code, not the email's ids | — | `NoticeXml`; new `MailStore.Notices.cs` |
| 21 | **A crafted link.** `magpie-mail:` links can be made by any program or web page. So a link carries only a random one-time code that Magpie itself made for one notification; a code Magpie does not know, or one already used or older than three days, does nothing. A link can never name an email, a folder or an address | — | `MailStore.Notices.cs` (`notice_actions`), `NoticeLink.TryParse`, `NoticeActions.Resolve` |
| 22 | **What is written on the PC (way A).** Two entries in the registry of the signed-in user: the app's name and icon for Windows (`HKCU\Software\Classes\AppUserModelId\Magpie.Mail`) and the link type (`HKCU\Software\Classes\magpie-mail` → `"<folder>\Magpie.exe" "%1"`). Magpie writes them at start and corrects the path if the EXE has moved, as it does for the File Explorer menu. Choosing **No buttons (as before)**, or switching notifications off, removes both and clears Magpie's notifications from Windows | — | new Core `Notify/NoticeRegistration.cs`; `NewMailNotifier.Apply` on `Settings.Changed` (as `SendWithMagpie.ApplyMenu`) |
| 23 | **Uninstalling.** The installer removes both entries, the way it removes the File Explorer menu | — | `windows/installer/Magpie.iss` `[Registry]`: two lines with `uninsdeletekey dontcreatekey` |
| 24 | **Deleting the portable EXE.** The two entries stay, as the File Explorer menu and Start with Windows do today. They hold a name, an icon path and the EXE's path — no mail. To leave nothing, choose **No buttons (as before)** before deleting the EXE | — | — |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | A notification is about an email that arrived. The tray's New message stays as it is |
| Reply | Yes (option a) | The **Reply** button opens the reply window through `ComposeWindow.Open(ComposeMode.Reply, row)`: signature, quoted email, From, writing defaults and group link as for any reply. Option c has no Reply button. Option b would send through `MailEngine.QuickReplyAsync` without a window |
| Reply all | No | Three buttons are the plan and the third is Reply, to the sender. For Reply all, click the notification and use Reply all in Magpie |
| Forward | No | Forwarding needs a recipient; it is not a one-press action |
| Drafts | Partly | No notification is shown for a draft. A reply started from the notification is saved as a draft on this PC like any reply. Nothing new is stored in a draft |
| The email window | Partly | A click on the notification opens the main window on the conversation, as today — not the email window. An email window that is open on a conversation follows what the button did through `MailEngine.Changed`, as it follows every change today |
| Right-click on an email | No | Archive, Delete, Mark read / Mark unread and Reply are already there. Nothing is added |
| The bar of ticked emails | Shares the Undo | A press on Archive or Delete shows in that same bar ("Deleting 1 conversation · 8 s", **Undo**). A ticked action that is still waiting goes ahead when a notification button is pressed, by the existing one-at-a-time rule |
| Ctrl+K | Yes | One new command, **Notification settings** ("Settings › Notifications: the notification for new mail and its buttons."), in `MainWindow.Productivity.cs`. No commands for the buttons themselves: they belong to one notification |
| Settings | Yes | Settings → Notifications gets the row **Buttons on the notification** (section 7). The test button shows the chosen buttons. In `Snapshot()` and `SaveCore`, and in the Settings search |
| Mac | No | Magpie for Mac shows no notification today (no notification code in `macOS/Magpie.Mac`). The setting is kept in the shared settings file; the Mac's Settings does not show it |

## 7. Settings it adds

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Buttons on the notification** — choices **Archive · Delete · Reply**, **Mark read · Archive · Delete**, **No buttons (as before)**. Under it: "Act on a new email from its notification, without opening Magpie. Delete moves it to Trash." | Settings → Notifications, under **Only for mail from people**; anchor `RowNotifyButtons` | **Archive · Delete · Reply** | notification buttons archive delete reply mark read toast action |

- With **No buttons (as before)** Magpie shows today's balloon and writes nothing in the registry.
- If you pick b as well, the same row gets a fourth choice, **Reply box · Archive · Delete**.
- The three existing switches keep their meaning. **Show a notification for new mail** off greys this row out.

## 8. Left out of the first build

1. Option b, the reply box in the notification (unless you pick it).
2. Buttons on the other notices: Follow up, Back from snooze, calendar reminders, failed sends. They stay balloons.
3. A notification while Magpie is fully closed. Nothing checks for mail then; that is a different feature.
4. Undo on the notification itself (a second notification "Moved to Trash" with **Undo**). It would pop up after every press.
5. Choosing your own three buttons, or their order. Two sets and "no buttons" are offered.
6. Snooze, Pin, Spam, Move or Delete for good as buttons.
7. A switch to hide the first words of the email on the notification.
8. Opening the email in its own window from the notification.
9. A red Delete button (Windows 11 can colour a button).
10. The sender's picture on the notification.
11. Magpie for Mac and Android.

## 9. Doubts and lacunas

| SrNo. | Doubt | Why it matters | What I suggest |
|---|---|---|---|
| 1 | **Way A, the app's name without a Start-menu shortcut — not verified.** Microsoft's older pages say a desktop app needs a Start-menu shortcut that carries its id before it may show a notification. The registry entry of 5b row 22 is what Microsoft's own library writes instead (read in its source, `ToastNotificationManagerCompat.cs`), and the page of its older class says the shortcut is no longer needed. I found no Microsoft page that describes the bare registry entry. Microsoft's overview of notifications names its newer SDK for a WPF app, and says of the Windows types way A uses: "It works in UWP apps and may work in some desktop scenarios" and "Maintenance only" | If Windows refuses it, the portable copy shows no new notification | The fallback of 5b row 17 keeps the balloon. Try the test version on your PC, portable and installed, before merging. If it fails, way B |
| 2 | **Way A, a press starts a second `Magpie.exe` for a moment — not verified by eye.** It ends before any window, as Send with Magpie's does. Whether Windows shows a busy cursor, or asks once which app opens `magpie-mail:`, I could not see | A flash or a question would spoil "without opening Magpie" | Same try. If it shows, way B hands the press to the running Magpie with no second start |
| 3 | **Whether a notification of way A stays in Windows' notification centre after it leaves the screen — not verified.** Older Windows versions dropped notifications of desktop apps that had no way to be called back (from memory). Microsoft's page on that call says: "In order for your app to respond to toasts in the action center, you need to override this method in your app. You also will need to create a shortcut on the start menu." Way A has neither; its buttons are links, which Windows opens itself | Old notifications pressed later (5b row 3) depend on it | Same try |
| 4 | **Three is my number** for "one notification each" (5a row 3). SW1 only said "several" | With more mail you may want 1 or 5 | Say a number |
| 5 | **The wait instead of "at once"** (section 3, second table, row 2). A press is done 8 seconds later, and the 8 has no control in Settings | Closing Magpie's window lets a waiting action go ahead first (`MainWindow.OnClosing`). **Exit Magpie** in the tray menu does not: `MainWindow.OnClosing` returns at once while Magpie is exiting, so a waiting action is dropped — today too, for the buttons on email rows (read in the code, not tried). A press followed by Exit, a crash or a power cut inside the 8 seconds is lost | Keep, and make Exit finish a waiting action when this is built. Say "at once" if you prefer it without any Undo |
| 6 | **The buttons act on the conversation**, as in Magpie's list, not only on the email shown (5b row 5) | Delete on a notification for the newest email also moves earlier Inbox emails of that conversation to Trash | Keep, for one meaning of Delete everywhere. `MailEngine.TrashEmails(rows)` could delete just the one email; Archive has nothing like it |
| 7 | **The first words of the email on the notification.** SW1's picture had them; today's balloon does not | They can be read over your shoulder, in a shared screen, or on the lock screen | Keep as SW1 showed. Say if you want sender and subject only |
| 8 | **The sound changes** to Windows' own new-mail sound (5a row 14), so do not disturb can silence it | You will hear a different sound | Keep |
| 9 | **The portable copy writes two registry entries on each PC it runs on** (5b rows 22 and 24) | A portable copy is expected to leave nothing; the File Explorer menu and Start with Windows already do the same | Keep. Say if the portable copy should stay with the balloon until the buttons are switched on by hand |
| 10 | **A quiet start leaves Magpie running** in the notification area (5b row 2), also when **Keep running in the notification area when closed** is off | You closed Magpie for good, pressed an old Delete, and Magpie is running again | Keep: it has to run to send the change to the server |
| 11 | **Mark all read on the summary** is SW1's. It marks emails read that you have not seen | A wrong press hides new mail | Keep as shown in SW1. No wait: in Magpie the emails can be ticked and marked unread again |
| 12 | **The balloon as a fallback.** I believe Windows 10 and 11 draw a balloon as a notification as well, under the same do-not-disturb rules — not verified. That is why 5b rows 15 and 16 do not fall back to it | — | None needed |
| 13 | **Run as administrator.** Microsoft's page for its newer SDK says notifications of elevated apps are not supported. Magpie runs as the normal user; whether way A works when someone starts it as administrator is not verified | Rare | None |
| 14 | **The CI smoke test cannot press a real notification.** It checks what Magpie hands to Windows and what a link does | The real thing needs your try | As SW1 said: try on your PC before you merge |
| 15 | **`docs/ROADMAP-1.2.0.md` has no row for queue 55.** This design does not add one, because that file is shared by the other designs prepared today | The queue table is incomplete until then | Add the row when this design is merged |
| 16 | **The wait has to be changed, not only called.** Today a waiting action takes its folders from the list Magpie shows at the moment the time is up (`CommitPendingBulk` → `ActionFoldersFor`), and reports a failure in a message box (`Ui.Error`) | Used as it is, a Delete pressed on a notification while Magpie's window shows Trash or Spam would delete for good — the 21.0.1 trap — and a failure would put a box on screen while Magpie's window is hidden | The waiting action carries its own folders (the Inbox) and its own way to report; a Core test and the smoke test cover both. A little more work than "the existing wait" in 5a rows 6 and 7 |

## 10. Build notes

**Core (`common/src/Magpie.Core`), new folder `Notify/`**

| File | What |
|---|---|
| `NewMailNotice.cs` | `NotifyButtons` (ArchiveDeleteReply, MarkReadArchiveDelete, None) = `AppSettings.NotificationButtons`, handled in `Normalise()`; `NoticePlan.For(rows, settings, accounts)` → one notice per email up to `MaxSingles` (3), else a summary; `NoticeText` = every word; `NoticeXml.Build(notice)` = the XML handed to Windows, a plain string, so it is tested in Core |
| `NoticeLink.cs` | `Scheme` = `magpie-mail`; `Make(code, action)`; `TryParse(argument)`; `IsQuiet(args)` (archive, delete, read are quiet; open and reply are not) |
| `NoticeActions.cs` | `Resolve(store, engine, code, action)` → Archive / Trash / MarkRead with the Inbox folder ids, Open, Reply, or Nothing with its reason. All the rules of 5b rows 3 to 11 are here |
| `NoticeRegistration.cs` | The two registry entries as data and `Apply` / `Remove`, beside the pattern of `SendWith/ShellMenus.cs` |
| `Storage/MailStore.Notices.cs` | Table `notice_actions` (code, account, thread key, Message-ID, tag, made at), created on every start like `draft_groups` — **the schema number does not change**; `Add`, `Take` (once), `Outstanding`, `Sweep` (three days) |

**Windows (`windows/Magpie.App`)**

| File | What |
|---|---|
| `Services/NewMailNotifier.cs` (new) | `Show`, `Remove`, `Clear`, `Apply` with `Windows.UI.Notifications`; a `Sender` the smoke test replaces; falls back to `TrayIcon.ShowBalloon` on an error |
| `App.xaml.cs` | `OnNewMail` → the notifier; the pipe handler's branch for `magpie-mail:`; the quiet start in `StartUi` |
| `Program.cs` | `StartSplash`: a quiet link counts as `--tray` |
| `ViewModels/MainViewModel.cs` | `RunFromNotification(accountId, threadKey, action)`: builds the item as `SelectByKey` does and passes it to the existing wait with the Inbox folders. `PendingBulk` gets a field for those folders and `CommitPendingBulk` uses it instead of `ActionFoldersFor`; a failure from a notification goes to the log and `ShowNote`, not to `Ui.Error` (section 9, row 16) |
| `Views/SettingsWindow.xaml(.cs)`, `ViewModels/SettingsViewModel.cs`, `ViewModels/SettingsChanges.cs` | Row `RowNotifyButtons`, the search `Index` line, load and save, and the same line in `Snapshot()` (or Apply stays grey); the test button |
| `MainWindow.Productivity.cs` | The command **Notification settings** |
| `windows/installer/Magpie.iss` | Two `[Registry]` lines with `uninsdeletekey dontcreatekey` |

**Tests.** One file, `common/tests/Magpie.Core.Tests/Release<version>Tests.cs`, Core logic only: the plan for 1, 3, 4 and 12 emails and for "people only"; the XML for each button set, with and without a first-words line, with one and with two accounts, with odd characters in a subject; a link made and read back; a code used twice, unknown, or older than three days; `Resolve` for an email that left the Inbox, sits in Trash, belongs to a removed account, or to an account without Trash; Delete never passing a Trash or Spam folder; `IsQuiet`; `Normalise()` of an old settings file.

**Windows smoke test** (`NotificationSmoke.cs`, on the CI runner): replaces `NewMailNotifier.Sender`; a new email gives one notification with three buttons; five give one summary; a link fed through the pipe handler archives the conversation after the wait and never shows the main window; an unknown code changes nothing; `RowNotifyButtons` is found in Settings and the test button uses the chosen set. It cannot show or press a real notification.

**Version (VB1).** A feature is added → `### New` → **x**: 28.0.0 if it is the next release (`release_prep.py` works the number out). Option c alone would be the same kind.

**`docs/FEATURES.md`.** A new row: Notification buttons — "Archive, Delete and Reply (or Mark read) on the new-email notification, without opening Magpie" — Since: that version — Windows: Yes — Mac: Not yet.

**Windows / Mac.** Windows only. No Mac work: the Mac app has no notification to put buttons on.

**Microsoft's pages used** (read 26 Dec 2026):

1. Notification content, buttons and the reply box: `learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-content` ("up to 5 buttons").
2. The XML and the `protocol` kind of button: `learn.microsoft.com/uwp/schemas/tiles/toastschema/element-action`.
3. Desktop apps: "`activationType="background"` … is ignored for desktop apps": `learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart`.
4. The older rule about the Start-menu shortcut: `learn.microsoft.com/windows/win32/shell/enable-desktop-toast-with-appusermodelid`.
5. How typed words reach a desktop app: `learn.microsoft.com/windows/win32/api/notificationactivationcallback/nf-notificationactivationcallback-inotificationactivationcallback-activate`.
6. The library: `learn.microsoft.com/dotnet/api/microsoft.toolkit.uwp.notifications.toastnotificationmanagercompat` and its `uninstall` page; the older class with the words about the shortcut: `…/microsoft.toolkit.uwp.notifications.desktopnotificationmanagercompat`. Its source: `github.com/CommunityToolkit/WindowsCommunityToolkit`, branch `rel/7.1.3`, `ToastNotificationManagerCompat.cs` and `Win32AppInfo.cs`. Its version and date: `nuget.org/packages/Microsoft.Toolkit.Uwp.Notifications`.
7. The newer SDK and one-file apps: `learn.microsoft.com/windows/apps/package-and-deploy/self-contained-deploy/deploy-self-contained-apps`, `…/package-and-deploy/unpackage-winui-app`, `…/app-notifications/app-notifications-dotnet`.
8. Three days: `learn.microsoft.com/windows/apps/develop/notifications/choosing-a-notification-delivery-method`.
9. What Magpie can ask Windows about its notifications: `learn.microsoft.com/uwp/api/windows.ui.notifications.notificationsetting`.
10. Which way Microsoft names for which kind of app: `learn.microsoft.com/windows/apps/develop/notifications/`.
11. The call a desktop app gets for a notification in the notification centre (section 9, row 3): `learn.microsoft.com/windows/win32/api/notificationactivationcallback/nf-notificationactivationcallback-inotificationactivationcallback-activate`.

## 11. As built (1 Jan 2027, 32.0.0)

Picks: **Q55-a** (Archive · Delete · Reply; option c is the second choice of the setting, "No buttons (as before)" the third) with **way A** (Windows' own notification, no new library). Option b is not built.

| SrNo. | Part of the design | As built |
|---|---|---|
| 1 | Which notifications (5a rows 1 to 3) | Core `Notify/NewMailNotice.cs`: `NoticePlan.For` — one per email up to `MaxSingles` (3), shown oldest first so the newest ends on top, else one summary; `NoticeText` = every word; `NoticeXml.Build` = the text handed to Windows |
| 2 | The links (5b rows 20 and 21) | `Notify/NoticeLink.cs`: `magpie-mail:<action>/<code>`, the code 32 random characters, nothing of the email in it; `TryParse` refuses anything else; `IsQuiet` |
| 3 | What Magpie remembers | `Storage/MailStore.Notices.cs`: table `notice_actions`, created on every start (the schema number does not change); `TakeNotice` gives a code's emails once, for three days |
| 4 | The rules of a press (5b rows 3 to 11) | `Notify/NoticeActions.Resolve`: Archive and Delete get the account's Inbox folder only; an email that left the Inbox, a removed account, a used or unknown code do nothing; no Trash folder → no Delete |
| 5 | Showing it | Windows `Services/NewMailNotifier.cs`: `Show` (false → the balloon of before), `ShowTest`, `Handle`, `Sweep`, `Apply` (the registry entries), `BlockedByWindows` |
| 6 | The wait with Undo (section 9 rows 5 and 16) | `MainViewModel.RunFromNotification` → the list's wait with its own folders (`PendingBulk.From`, the Inbox) and `Quiet`: a failure is a note in Magpie, never a message box. **Exit Magpie** now finishes a waiting action (`App.Quit`) |
| 7 | Started by a press (5b rows 1 and 2) | The second `Magpie.exe` hands the link over the pipe (`App.StartUi`); when Magpie was closed, Archive / Delete / Mark read start it without the start-up screen or a window (`Program.StartSplash`, `startHidden`) |
| 8 | The setting | `AppSettings.NotificationButtons`; Settings → Notifications `RowNotifyButtons`; Ctrl+K **Notification settings**; the installer removes the two registry keys on uninstall |

**Different from the text above**

| SrNo. | Design | As built | Why |
|---|---|---|---|
| 1 | Two registry entries | The same two keys, and Magpie's icon saved once as a picture file in its own data folder (`notification-icon.png`) | Windows takes the icon of a notification from a picture file, not from the EXE |
| 2 | A click on a notification whose email left the Inbox does nothing | A button does nothing; a click on the notification itself still opens the conversation where it is now | Opening changes nothing, and is what the click asked for |
| 3 | Every new email gets a notification with buttons | Only mail announced from the Inbox. Anything a rule announces from another folder keeps the balloon | The buttons act on the Inbox only |
| 4 | — | If Windows takes a notification and then reports that it could not show it, Magpie shows the balloon | So new mail is never announced worse than before |

**Readings made (cloud session, no screen)**

| SrNo. | Check | Result |
|---|---|---|
| 1 | Core tests | 40 new (`Release3200Tests.cs`), all pass |
| 2 | App build, check program build | 0 warnings, 0 errors |
| 3 | XAML check, missing-assembly check | 0 problems |

**Not tried — needs a PC** (section 9 rows 1 to 3 stand as written)

| SrNo. | What | Why it matters |
|---|---|---|
| 1 | Whether Windows shows a notification from Magpie at all with way A (no Start-menu shortcut), portable and installed | If it refuses, you get the balloon of before and no buttons |
| 2 | What a press looks like: a second `Magpie.exe` starts for a moment; whether Windows shows a busy cursor or asks which app opens the link | "Without opening Magpie" depends on it |
| 3 | Whether the notification stays in Windows' notification centre with working buttons | Old notifications pressed later depend on it |
| 4 | The icon and the name Windows draws on the notification | Read from the registry entry; not seen |
| 5 | The check program cannot show or press a real notification | It checks what Magpie hands to Windows and what a link does |

