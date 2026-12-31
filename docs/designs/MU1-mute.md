# MU1 — Mute a conversation or a sender for a while (queue Q52, issue #61)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/UXMXxDvE6osRsySNhJhp1x) (yours alone until you share it) · the same page as a file: `docs/designs/MU1-mute.html`

In one line: a mute stops the new-mail notification and its sound for one conversation, or for one sender, for an hour, a day, a week or until you unmute. The emails still arrive, stay unread and are found by search. Windows only.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | How is a muted conversation marked, and where are all mutes listed? | **A** a crossed bell on its row, a "Muted until…" bar in the reader, the list in Settings → Notifications · **B** A plus **Muted** in the sidebar · **C** nothing on the row: only the bar and the list | **A** — B and C become two switches |
| 2 | Which lengths does the Mute menu offer? | **A** 1 hour · 8 hours · 1 day · 1 week · Until I unmute · Pick date & time… · **B** the times Snooze offers, plus Until I unmute · **C** always timed: A without "Until I unmute", plus 30 days | **A** |
| 3 | What does a mute silence? | **A** the new-mail notification and its sound, nothing else · **B** also the Follow up and Back from snooze notifications of a muted conversation · **C** B, and muted emails are left out of the unread number on the notification-area icon | **A** — B becomes a switch, off |
| 4 | A sender mute and a conversation mute cover the same email. Which wins? | **A** quiet until the last one ends; the one that ends last decides and is shown first · **B** the conversation decides: it can be set to "Always tell me", which beats a mute on its sender | **A** |
| 5 | Sender priority and named sender groups — the other two parts of plan B5 | **A** later, as piece 8 "Priority senders", with a design of its own; sender groups reuse the recipient groups of 24.0.0 · **B** later, as piece 8, with a separate list of sender groups · **C** now: MU1 revision 2 designs all three before anything is built | **A** |

Answer in one line. With the recommended picks it is `MU1 approved: 1-A, 2-A, 3-A, 4-A, 5-A`. The canvas has pictures of every option and writes this line from the cards you pick.

## 2. What was asked

Issue #61, "[Q52] Mute a conversation", opened by Krishna on 7 Oct 2026, label `1.2.0`, no comments. Its whole text:

> Implement approved Feature Design Plan B5 (7 October 2026): local sender priority, named sender groups, and timed mute for a sender or conversation.
>
> Mute affects notifications only. It never deletes, archives, marks mail read or hides it from search. New messages continue to sync and render normally. Show active mute target, duration/expiry and precedence when sender and conversation mutes overlap; expired mutes stop suppressing notifications after restart.
>
> Persist priority/groups/mutes per explicit account scope, provide unmute, retain removed-account scopes without broadening them, and verify notification suppression and expiry with isolated tests. This supersedes the older suggestion to mark new muted messages read automatically.

What the issue fixes. These are not options:

| SrNo. | Fixed | In this design |
|---|---|---|
| 1 | A mute touches notifications only: it never deletes, archives, marks read or hides from search | Section 5, lines 5 and 17 |
| 2 | New emails keep arriving and showing as usual | Section 5, line 5 |
| 3 | An active mute shows its target, how long it lasts and when it ends | Section 5, lines 6, 7 and 13 |
| 4 | It shows which one wins when a sender mute and a conversation mute overlap | Section 5, line 8 (the rule itself is question 4) |
| 5 | A mute that has run out stops muting after a restart too | Section 5, lines 11 and 12 |
| 6 | Mutes are kept per account | Section 5, line 14 |
| 7 | There is an Unmute | Section 5, line 9 |
| 8 | The mutes of a removed account are kept, and never widen to other accounts | Section 5, line 15 |
| 9 | Tests prove the silencing and the running out | Section 10 |
| 10 | It replaces the older idea of marking muted new emails read | Nothing in this design marks an email read |

Two things about the source:

- The text of "Feature Design Plan B5 (7 October 2026)" is not in the repository. This design is made from the three paragraphs above.
- `docs/ROADMAP-1.2.0.md`, "#77 — The desktop workspace plan", records on 26 Dec 2026: mute is not on `main`; every part that is left needs its own design first; proposed order: 1 Mute a conversation … 8 Priority senders. MU1 is piece 1. Sender priority and named sender groups are not designed here (question 5).

## 3. What Magpie has today

Read from the code of `main` at 27.1.0 on 26 Dec 2026. Nothing was run. The 41 files that changed up to 28.0.0 were looked at again on 31 Dec 2026 (the ones this design rests on were read change by change): in the program files this design names, 28.0.0 changed colours only, and what the roadmap, the changelog and the features list gained does not touch mute, so the rows below still hold. Brought up to date then: row 18 (what the search really finds), the note on issue #64 under the table, the roadmap's own words about groups in question 5, and build notes 5, 9 and 10 (the colour rule and the two colour checks of 28.0.0, the next version number).

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | New-mail notification: a pop-up from the notification-area icon and a sound. Not shown while Magpie's window is the active one. One email: sender and subject. Several: "3 new messages" and the first three | `windows/Magpie.App/App.xaml.cs` `OnNewMail`; `Services/TrayIcon.cs` `ShowBalloon` (a tray balloon, no buttons); `System.Media.SystemSounds.Asterisk` | 1.0.0 |
| 2 | Which emails are announced: unread emails that arrive in an Inbox, after the account's first download | `common/src/Magpie.Core/Mail/AccountSync.cs` `ChangeSet.NewInboxMessages`; `MailEngine.StartAccount` raises `NewMail` | 1.0.0; older emails found later never announce since 1.1.1 |
| 3 | Settings → Notifications: Show a notification for new mail · Only for mail from people · Play a sound · Send a test notification | `AppSettings.Notifications`, `NotifyPeopleOnly`, `NotificationSound`; `Views/SettingsWindow.xaml` `RowNotify`, `RowNotifyPeople`, `RowNotifySound`, `RowNotifyTest` | 1.0.0 by the changelog ("tray + notifications"; it does not name the switches one by one). The test notification: 2.1.0 |
| 4 | Rule action **Skip notification**. Rules run before the notification; a rule that marks read, moves, deletes, snoozes or sets aside is quiet too | `Mail/Rules.cs` `RuleActionKind.SkipNotification`; `MailEngine.RunRules` / `ApplyRule` (the `quiet` set) | 1.2.0 |
| 5 | A rule that reads the email's text waits for the text; the notification waits with it | `MailStore.DeferRules` in `Storage/MailStore.Rules.cs` (`pending_rules.notify`); `MailEngine.ProcessDeferredRulesAsync` — the second place that raises `NewMail` | 4.0.1 |
| 6 | Gatekeeper: mail from a new or a blocked sender is kept out of the Inbox and is not announced | `MailEngine.RunGatekeeper` | 1.2.0 |
| 7 | Other pop-ups: **Follow up** (a reminder is due), **Back from snooze**, an event starts soon, Couldn't send, Magpie updated. They do not look at the new-mail switch, and Magpie plays no sound of its own for them. Windows may add its own sound to any pop-up (doubt 2) | `App.xaml.cs` (handlers of `ReminderDue`, `SnoozeWoke`, `EventReminderDue`, `SendFailed`); `MailEngine.TimersAsync`, `CheckReminders` | 1.0.0 (events 3.0.0) |
| 8 | Unread numbers: the sidebar, and the tip of the notification-area icon, "Magpie — 3 unread". There is no badge on the taskbar button and the taskbar never flashes | `ViewModels/MainViewModel.cs` (the count refresh ends in `AppServices.Tray?.SetTooltip`); no `TaskbarItemInfo` anywhere in `windows/Magpie.App` | 1.0.0 (folder numbers 1.1.0) |
| 9 | One conversation has one key on every copy: Gmail's own thread ID (`gm:…`), elsewhere the first email's Message-ID (`r:…`). Copies in several folders show once. Two keys can be joined later | `Mail/Threading.cs` `Resolve`; `messages.thread_key`; `MailStore.ListThreads`, `MergeThreads` | 1.0.0; copies shown once since 1.1.1 |
| 10 | The Snooze and Remind menus, their times and "Pick date & time…" | `common/src/Magpie.Core/TimePresets.cs` `For` / `Describe`; `Services/ReaderMenus.cs`; `Views/PickTimeDialog` | 1.0.0 |
| 11 | The places an action on a conversation lives: toolbar and ⋯ More, right-click, row buttons, the bar of ticked emails, Ctrl+K, the email window, the hover cards | `Appearance.ToolbarIds`; `Services/ReaderActions.cs` `Run` / `MoreMenu` / `ActionItem`; `MainWindow.OnListMenuOpened`; `RowActionsSettings.ActionIds`; `MainWindow.OnBulkAction`; `MainWindow.Productivity.cs` `OpenCommands`; `Views/ThreadWindow.cs`; `Mail/HoverMenus.cs` | 1.1.0 to 21.0.0 |
| 12 | Free letter key: the list and the email window use J K E R A F P U S L and Del. **M** is not used | `MainWindow.xaml.cs` and `Views/ThreadWindow.cs` (the `case Key.…` lines) | — |
| 13 | The nearest things to "priority": Important (pinned) and Other inbox in the sidebar; the "!" on emails sent as high priority | `ViewModels/MainViewModel.cs` (the Smart list in `BuildNav`: `NavKind.Other`, "Other inbox"); `MainWindow.xaml` `HighPriorityBadge` | 7.0.0; 15.0.0 |
| 14 | Named groups of people, for writing to: pinned and recent recipient groups | `Settings/RecipientGroupSettings.cs`; `Mail/RecipientGroups.cs` | 24.0.0 |
| 15 | Removing an account: its rows leave the store by a fixed list of tables; its rules keep naming it by its address | `MailEngine.RemoveAccount`; `MailStore.DeleteAccount` | The rules part: 12.0.0 (design SY1) |
| 16 | A table added without a new schema number (the number is 11) | `Storage/MailStore.DraftGroups.cs` `EnsureDraftGroupSchema`; `MailStore.SchemaVersion` | 26.0.0 |
| 17 | Mac: no notification for new mail, Follow up or Back from snooze. Only a failed send tells you, with a line inside the window | Nothing in `macOS/Magpie.Mac` listens to `MailEngine.NewMail`, `SnoozeWoke`, `ReminderDue` or `EventReminderDue`; `macOS/Magpie.Mac/ViewModels/MainViewModel.cs` listens to `SendFailed` only | 8.0.0 |
| 18 | Mute | Not there. A search for "mute" in `common/src`, `windows/Magpie.App` and `macOS/Magpie.Mac` finds only "muted" as the name of a grey text colour (for example `Brush.TitleBar.Muted`), the word "mutex" (the lock that keeps one Magpie running) and one emoji keyword ("commute") | — |

Also open and not built: issue #64 [Q55], buttons on the new-mail notification (design SW1 of 3 Nov 2026, not approved; since 26 Dec 2026 its Q55 part is design NB1 in draft pull request #212, waiting for picks). MU1 does not need it and does not get in its way: the mute check would sit in `MailEngine`, before a notification is made (section 5, line 5).

## 4. Options

### Question 1 — how a muted conversation is marked, and where all mutes are listed

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | A crossed bell on the row. A bar under the subject in the reader: "Muted until tomorrow 14:40" and **Unmute**. Every mute in one list: Settings → Notifications → **Muted** | You see why an unread email came without a sound. One place to undo everything, also sender mutes | One more small mark on a row | **Recommended.** The default |
| **B** | A, plus **Muted** in the sidebar under Set aside: the muted conversations with their count, and a line "1 sender is muted · Manage" | Muted conversations are one click away | Muted mail has not left the Inbox, so it is listed twice. One more sidebar line for something rare | A switch, off: **Show Muted in the sidebar** |
| **C** | Nothing on the row. Only the bar in the reader and the list in Settings | The list stays as it is | An unread email that came silently looks like any other: you cannot see why | The same switch as A, turned off: **Mark muted emails in the list** |

### Question 2 — the lengths offered

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | 1 hour · 8 hours · 1 day · 1 week · Until I unmute · Pick date & time…. Every line says when it ends | Answers "leave me alone for how long". The same six lines at any hour of any day | Other words than the Snooze menu | **Recommended** |
| **B** | The times Snooze offers (Later today · This evening · Tomorrow · This weekend · Next week), plus Until I unmute and Pick date & time… | One set of words for Snooze, Remind and Mute | The lines change with the hour and the day: on a Saturday afternoon there is no "This weekend". A mute until "tomorrow 08:00" ends just when the working day starts | Not recommended |
| **C** | Always timed: 1 hour · 8 hours · 1 day · 1 week · 30 days · Pick date & time…. No "Until I unmute" | Nothing stays muted for good and gets forgotten. Closest to the issue's word "timed" | A long conversation you never want to hear about has to be muted again every month | Not recommended |

Not a setting: one menu with one set of words.

### Question 3 — what a mute silences

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | The new-mail notification and its sound. Reminders and snoozes you set on that conversation still tell you. Unread numbers stay as they are | The smallest promise, and exactly the issue's: "notifications only", "render normally". A reminder is your own alarm | A muted conversation can still pop up once, when its reminder is due | **Recommended.** The default |
| **B** | A, and the **Follow up** and **Back from snooze** notifications of a muted conversation stay away too. The conversation still comes back to the top of the Inbox | "Muted" means no pop-up at all for that conversation | You can miss a reminder you set yourself | A switch, off: **A mute also keeps reminders and snoozes quiet** |
| **C** | B, and unread emails of muted conversations are left out of the number in the tip of the notification-area icon | The icon's number only counts what you want to hear about | That number would differ from the number beside Inbox. It changes how unread mail is counted, which the issue rules out ("render normally") | Not recommended, and not offered as a switch |

Never muted in any option: an event starts soon, Couldn't send, Magpie updated.

### Question 4 — a sender mute and a conversation mute cover the same email

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | An email is announced only when no mute covers it. Where two cover it, the one that ends last decides: the bar shows its end first and names the other under it. "Until I unmute" ends last of all. Unmuting one leaves the other | One rule in one sentence. Nothing you muted ever makes a sound early | To hear about one conversation of a muted sender you must unmute the sender | **Recommended** |
| **B** | The conversation decides. Besides "muted" a conversation can be set to **Always tell me**, and that beats a mute on its sender | You can mute a person and keep one conversation with them loud | A third state with its own mark, its own lines in the list and more words to learn | Can be added later on top of A. Not in the first build |

### Question 5 — sender priority and named sender groups

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | Later, as piece 8 "Priority senders" of the #77 list, with a design of its own. "Sender groups" reuse the recipient groups that exist since 24.0.0 (design RG1): one list of named groups, used for writing to people and for hearing from them | Mute ships small and soon. One list of groups, not two | Issue #61 stays open until piece 8, or is split. The roadmap's #77 table calls the recipient groups "a different thing"; one list for both is this design's idea, to be settled in piece 8 | **Recommended** |
| **B** | Later, as piece 8, but sender groups are a separate list of their own | A sender group can hold people you never write to (shops, banks) without filling the New message ▾ menu | Two lists of named groups that look alike | Second choice |
| **C** | Now: MU1 revision 2 designs priority senders and sender groups too, and all three are built together | Issue #61 is finished in one release | A much bigger design and release. "Priority" touches the Inbox order, Important and the notification rules | Not recommended |

## 5. How it behaves

For the recommended picks (1-A, 2-A, 3-A, 4-A, 5-A). The example times are for Sat 26 Dec 2026, 14:40. People are invented. The files in the last column that do not exist yet are marked "new".

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | Mute a conversation. From the toolbar button (it sits in ⋯ More until you switch it on in Settings → Appearance), the key **M**, right-click, a row button (when chosen in Settings) and the subject card. A menu opens | Button **Mute**, tip "Stop the notification for this conversation or sender for a while (M)". Menu: grey line "Mute this conversation", then "1 hour  ·  until today 15:40" · "8 hours  ·  until today 22:40" · "1 day  ·  until tomorrow 14:40" · "1 week  ·  until 2 Jan, 14:40" · "Until I unmute" · "Pick date & time…" | New `common/src/Magpie.Core/Mail/Mutes.cs` (`Mutes.Lengths`, `LengthLine`, every word); `Appearance.ToolbarIds` gets `mute` (not in `ShownWhenAdded`); `RowActionsSettings.ActionIds` gets `mute`; `ToolbarButtonVm.Defs`; `ReaderActions.Run` case `mute`; new `windows/Magpie.App/Services/MuteActions.cs` (`Menu`); `HoverMenus.ForSubject` line S10; icon `mute` in `Services/Icons.cs` |
| 2 | Pick date & time… opens the dialog Snooze uses | Title "Mute until". Text "New emails arrive without a notification until this time." | `Views/PickTimeDialog.Ask(owner, title, explain, suggested)` as it is |
| 3 | Mute a sender. One more line in the same menu, and a line on the address card. The sender is whoever wrote the newest email in the conversation that is not yours. It counts for this account only | Menu line "Mute Anita Rao ▸", inside it the grey line "Every email from anita@northwind.example" and the same six lengths. Address card: "Mute Anita…" | `ThreadViewModel.SenderAddress` (as it is); `MuteActions.Menu`; `HoverMenus.ForAddress` line E13; `Services/ReaderHover.cs` |
| 4 | After muting, a toast with Undo. Undo puts back what was there before: no mute, or the earlier one | "Muted until tomorrow 14:40" · **Undo**. For a sender: "Anita Rao muted until 2 Jan, 14:40" · **Undo** | `Mutes.ToastText`; `MainViewModel` toast (`UndoToast.UndoAction`) |
| 5 | A new email comes in a muted conversation, or from a muted sender. It is downloaded, runs through the rules, shows unread at the top of the Inbox, is counted and is found by search — all as today. Only the pop-up and its sound do not happen. If other emails came in the same check, the pop-up names only those | None | `MailEngine`: one new private `Announce(rows)` in front of both places that raise `NewMail` (the `sync.Changed` handler in `StartAccount`, and `ProcessDeferredRulesAsync`); it calls `Mutes.Announced(rows, mutes, now)`. `App.OnNewMail` stays as it is |
| 6 | The mark on a row: a crossed bell beside the attachment and pin marks. Shown when the conversation is muted, or when the sender of its newest email is muted | Tip "Muted until tomorrow 14:40", or "Muted until you unmute it", or "Anita Rao is muted until 2 Jan, 14:40" | `ThreadItem.IsMuted` / `MuteTip` in `ViewModels/MainViewModel.cs`; `MainWindow.xaml` name `MuteMark`; `Mutes.RowTip`; switch `MuteSettings.MarkRows` |
| 7 | The bar in the reader, under the subject, where the auto-delete banner sits | Conversation: **"Muted until tomorrow 14:40"** — "New emails here arrive without a notification. Nothing else changes." — button **Unmute**. Sender: **"Anita Rao is muted until 2 Jan, 14:40"** — "New emails from anita@northwind.example arrive without a notification." — button **Unmute Anita Rao**. Without an end: "Muted until you unmute it" | New `ViewModels/ThreadMute.cs` (part of `ThreadViewModel`: `ShowMuteBar`, `MuteBarTitle`, `MuteBarText`, `RefreshMute`); `Views/ReaderHeadView.xaml` names `MuteBar`, `MuteBarUnmute`, `MuteBarUnmuteSender`; `Mutes.BarTitle` / `BarText` |
| 8 | Both mutes cover the conversation. New emails stay quiet until the last one ends. The bar says which one decides | **"Muted until 2 Jan, 14:40"** — "Two mutes cover this conversation. The one on Anita Rao ends last, so it decides. This conversation's own mute ends tomorrow 14:40." — buttons **Unmute conversation** · **Unmute Anita Rao** | `Mutes.Cover(…)` gives a `MuteCover` with `Wins` and `Other`: the later end wins, no end beats any date, a tie goes to the conversation |
| 9 | Unmute: the bar's button, the first line of the Mute menu, the list in Settings, Ctrl+K. From then on new emails are announced again. Emails that came while muted are not announced afterwards | Menu: "Unmute this conversation", "Unmute Anita Rao". Toast "Unmuted" · **Undo** | `MailEngine.Unmute(id)`; event `MutesChanged` |
| 10 | Changing a mute. A new length replaces the old one: one mute per conversation, one per sender and account | Menu of a muted conversation: grey line "Muted until tomorrow 14:40", then "Unmute this conversation", then "Change how long ▸" with the six lengths | `MailStore.SaveMute` replaces the row with the same account, kind and target |
| 11 | A mute ends by itself at its time. This is checked at the moment an email would be announced, so it holds right after Magpie starts too: a mute whose time has passed never silences. The mark and the bar go within 30 seconds. Nothing is shown when a mute ends | None | `Mutes.IsActive(mute, now)`; `MailStore.DeleteExpiredMutes(now)` at start and in the 30-second pass of `MailEngine.TimersAsync`; `MutesChanged` redraws the list, the reader and open email windows |
| 12 | Magpie closed while a mute runs: nothing is announced while it is closed, as today. At the next start the mute is still there if its time has not come, and gone if it has | None | The same check; the mute is a row in the store, not a timer in memory |
| 13 | The list of everything muted: Settings → Notifications → **Muted**. Unmute there acts at once; it does not wait for Apply | Heading "Muted". Under it "A mute only stops the new-mail notification and its sound. The emails still arrive, stay unread and can be found by search." A line: the subject, or "Anita Rao <anita@northwind.example>"; under it "Conversation · krishna@example.com · until tomorrow 14:40" or "Sender · krishna@example.com · until you unmute it"; button **Unmute**. Where two mutes overlap: "Also covered by the mute on Anita Rao, which ends later." Empty: "Nothing is muted." | New `ViewModels/SettingsMute.cs`; `Views/SettingsWindow.xaml` name `RowMuted`; `Mutes.ListLine`; `MailEngine.Mutes()` |
| 14 | Per account. A mute belongs to the account its email is in. The same person writing to another of your accounts is announced there. In the unified Inbox the row's own account decides | The account's address on every line of the list | `mutes.account_id`, `mutes.account_email`; `Mutes.Cover` compares the account first |
| 15 | A removed account. Its mutes stay in the store, tied to that account's address, and never apply to another account. Add the same address again and they apply again. A timed one still ends at its time | In the list, greyed: "account removed" after the address, button **Remove** | `MailStore.DeleteAccount` leaves the table `mutes` alone (it deletes by a fixed list of tables); new `MailStore.RepointMutes(email, accountId)` called from `MailEngine.AddAccount` and `AddAccounts` |
| 16 | Gmail's copies. A conversation has one key on every copy (Inbox, All Mail, a label), so one mute covers it in every folder. Outside Gmail the key comes from the first email's Message-ID; when Magpie joins two keys the mute moves with them | None | `messages.thread_key`; `Mail/Threading.cs` `Resolve`; `MailStore.MergeThreads` also updates `mutes` |
| 17 | Rules, the Gatekeeper and "Only for mail from people" come first and are not changed. A mute is one more reason to stay quiet, never a reason to announce. The rule action Skip notification stays what it is: for good, by conditions | None | The order in `MailEngine.StartAccount`: Gatekeeper → rules → auto-delete tags → `Announce` |
| 18 | A reminder or a snooze on a muted conversation still tells you: you set it yourself. One switch changes that. An event starts soon, Couldn't send and Magpie updated are never muted | Switch "A mute also keeps reminders and snoozes quiet" (off) | `MailEngine.TimersAsync` (`SnoozeWoke`) and `CheckReminders` (`ReminderDue`) ask `MuteSettings.AlsoReminders` before they raise the event |
| 19 | Trash and Spam: no Mute there, because emails there are never announced. A mute stays with its conversation when you move it to Trash: a later reply that lands in the Inbox is still quiet | None | `MainWindow.OnListMenuOpened` (the `IsBinView` branch gets no line); the bar button is bound to `IsNotBinView` |
| 20 | Drafts: a draft cannot be muted. A conversation that has a draft reply in it can | None | The draft branch of `OnListMenuOpened` stays as it is |
| 21 | Offline: Mute and Unmute work. Nothing is sent to the mail server, now or later | None | No pending operation is queued; only `MailStore` is written |
| 22 | An email whose text is not on this PC yet: a mute needs only who it is from and which conversation it belongs to. Both are in the headers Magpie already has | None | `MessageRow.FromAddress`, `MessageRow.ThreadKey` |
| 23 | Several ticked emails: one button mutes each ticked conversation | Bar button **Mute ▾** with the same six lengths, and "Unmute" when one of them is muted. Toast "3 conversations muted until tomorrow 14:40" · **Undo** | `MainWindow.xaml` bulk bar, name `BulkMute`; `MainWindow.RunOnItemsAsync` and `MainViewModel.RunOnAsync` case `mute` |
| 24 | Ctrl+K | "Mute conversation" (M) — "Choose how long new emails in it arrive without a notification." · "Unmute conversation" · "Mute this sender" — "Choose how long emails from the sender of the open email arrive without a notification." · "Muted conversations and senders" — "Settings › Notifications: everything muted now, when each mute ends, and Unmute." | `MainWindow.Productivity.cs` `OpenCommands` |
| 25 | What is kept, and where. A mute is one row in `mail.db` on this PC: the account's address, the conversation's key or the sender's address, the subject or name shown in the list, the end time. Nothing goes to the mail server, to Gmail's own Mute, into the accounts copy (SY1) or into a settings backup (EX1) | None | New `common/src/Magpie.Core/Storage/MailStore.Mutes.cs` |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | Writing a new email changes no mute. An email to a muted sender is sent as usual; the answer stays quiet until the mute ends |
| Reply | No | Replying in a muted conversation does not unmute it. The compose window shows nothing about mutes |
| Reply all | No | As Reply |
| Forward | No | As Reply: forwarding does not mute or unmute anything |
| Drafts | No | A draft receives no email, so there is nothing to mute. Its right-click menu stays Open draft · Delete draft |
| The email window | Yes | The same Mute button (or its line in ⋯ More), the same bar under the subject with Unmute, the key M. It redraws when a mute starts or ends. It shares `ReaderHeadView` and `ReaderActions` with the main window |
| Right-click on an email | Yes | "Mute ▸" with the six lengths, the sender line and "Muted conversations and senders…"; "Unmute this conversation" when it is muted. Always in the menu, wherever the toolbar has the button. Not in Trash or Spam |
| The bar of ticked emails | Yes | **Mute ▾**: the same lengths for every ticked conversation, and Unmute. Hidden in Trash and Spam. It mutes conversations, never senders |
| Ctrl+K | Yes | Mute conversation (M) · Unmute conversation · Mute this sender · Muted conversations and senders |
| Settings | Yes | Settings → Notifications: the **Muted** list with Unmute, and three switches (section 7). Four lines in Settings search. **M** on the Keyboard shortcuts page. Mute in the lists of toolbar buttons and row buttons in Settings → Appearance |
| Mac | No | The Mac app shows no new-mail notification today: nothing in `macOS/Magpie.Mac` listens to `MailEngine.NewMail`. There is nothing to mute. The rule is in Core, so it holds on the Mac from the day the Mac gets notifications. The Mac gets the new version number with nothing new to see |

## 7. Settings it adds

All on Settings → Notifications. The three switches go into `SettingsChanges.Snapshot()` and `SaveCore`; the list does not (it acts at once).

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| Muted (the list: every muted conversation and sender, when each mute ends, Unmute) | Notifications, `RowMuted` | Empty | mute muted unmute silence quiet conversation sender thread notifications stop alerts list |
| Mark muted emails in the list — "A crossed bell on the row of a muted conversation or sender." | Notifications, `RowMuteMark` | On | mute muted mark icon bell row list show hide |
| Show Muted in the sidebar — "The muted conversations in one list, with their count, under Set aside." | Notifications, `RowMuteSidebar` | Off | mute muted sidebar folder view list count |
| A mute also keeps reminders and snoozes quiet — "No Follow up or Back from snooze notification for a muted conversation. It still comes back to the top of the Inbox." | Notifications, `RowMuteReminders` | Off | mute reminder remind follow up snooze back quiet notifications |

If you pick 1-C the second switch starts Off. If you pick 1-B the third starts On. If you pick 3-B the fourth starts On.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Sender priority (a list of priority senders) | Part of plan B5, not designed here. Question 5: later, as piece 8 |
| 2 | Named sender groups, and muting a whole group | The same. Recipient groups exist since 24.0.0 (RG1); question 5 asks whether to reuse them |
| 3 | Muting a whole domain (anyone at northwind.example) or a mailing list | The issue says "sender or conversation". "Only for mail from people" already keeps newsletters quiet |
| 4 | Muting a sender in every account with one click | The issue wants mutes per account. Mute the sender once from an email in each account |
| 5 | "Always tell me" on one conversation of a muted sender | Question 4, option B. Can be added later |
| 6 | A **Mute** button on the notification itself | Today's notification is a tray balloon without buttons (`TrayIcon.ShowBalloon`). Goes with issue #64 [Q55] |
| 7 | Pausing every notification for a while (do not disturb) | Another feature; Windows has its own: Do not disturb on Windows 11, Focus assist on Windows 10 (source 3) |
| 8 | A summary when a mute ends ("3 emails came while muted") | The emails are in the Inbox, unread, with their mark |
| 9 | Mutes travelling to another PC (accounts copy, SY1) or into a settings backup (EX1) | They are kept in `mail.db`, which neither carries. A mute is short-lived |
| 10 | Following Gmail's own Mute | Gmail's Mute sends later replies past the Inbox, to the archive (source 1). Magpie's never moves mail. The two are not connected |
| 11 | A rule action "Mute" | The rule action Skip notification does this for rules |
| 12 | "Unmute all" in the list | The list is short; every line has Unmute |
| 13 | Mac | It shows no new-mail notification yet |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | The text of plan B5 (7 Oct 2026) is not in the repository | If the plan fixed the lengths, the words or the overlap rule, this design may differ from it. Say so and it is changed |
| 2 | Nobody ran Magpie here | Everything in section 3 is read from the code. The pop-up, its sound and "not while the window is active" were not tried. Windows may play its own sound with a pop-up, also when Magpie's **Play a sound** is off: Magpie does not ask Windows to keep it quiet (source 4). Whether this PC does so was not tried. A muted email shows no pop-up, so neither sound plays. The Mac app has never been run by anyone. The pictures on the canvas are drawings, made before the new colours of 28.0.0 and not redrawn |
| 3 | Two things are called "B5" | In `docs/ROADMAP-1.2.0.md` design B5 is Rules / filters (approved 28 Sep 2026). The issue's "Feature Design Plan B5" of 7 Oct 2026 is another paper |
| 4 | Queue item 52 has no row in the queue table of `docs/ROADMAP-1.2.0.md` (it goes from 51 to 53) | This branch does not touch the roadmap. The row for Q52 / MU1 still has to be added |
| 5 | Follow up, Back from snooze and event pop-ups show even when "Show a notification for new mail" is off | That is how the code reads today (`App.xaml.cs`). MU1 does not change it. Say if it should |
| 6 | The word "Mute" means something else in Gmail: later replies skip the Inbox and go to the archive (source 1). Gmail's key for it is M too | Someone used to Gmail may expect muted mail to vanish. The bar says "Nothing else changes." Another word would be "Quiet" |
| 7 | A sender is one exact address | Another address of the same person, or the same person through a mailing list, is another sender. A conversation whose subject someone changes becomes a new conversation in Gmail (source 2), and that one is not muted |
| 8 | Outside Gmail the conversation key is made from Message-IDs | If an account is removed and added again and the server lists its emails in another order, the key can come out differently in rare cases. The mute then matches nothing and simply stays in the list until it ends |
| 9 | Windows can hold notifications back too: Do not disturb on Windows 11, Focus assist on Windows 10 (source 3) | Outside Magpie. Both apply; Magpie cannot see it |
| 10 | The PC's clock | A mute ends by the PC's clock. Changing the clock moves the end |
| 11 | Privacy | Nothing leaves this PC. The list in Settings shows subjects and addresses on screen. The rows sit in `mail.db`, protected as the mail itself is |
| 12 | Permissions, costs, licences | None. No new library, no new sign-in permission, no service |
| 13 | Anything that could make it impossible | Nothing found. Both places that raise `NewMail` are in `MailEngine`, so one check covers them |

Sources for what other products do (read 26 Dec 2026; not tried in Gmail or on a Windows PC):

| SrNo. | Fact | Page |
|---|---|---|
| 1 | Gmail's Mute: later replies skip the Inbox and go to the archive. An email sent to you alone, to a Google Group you are in, or one that puts you in To or Cc still shows in the Inbox. The key is M | Gmail Help, "Mute Gmail messages" — https://support.google.com/mail/answer/16594169 |
| 2 | Gmail starts a new conversation when the subject line changes | Gmail Help, "Group emails into conversations" — https://support.google.com/mail/answer/5900 |
| 3 | Windows 11 has Do not disturb; Windows 10 has Focus assist | Microsoft Support, "Make it easier to focus on tasks" — https://support.microsoft.com/en-us/windows/make-it-easier-to-focus-on-tasks-0d259fd9-e9d0-702c-c027-007f0e78eaf2 |
| 4 | A pop-up from the notification-area icon has a sound of Windows' own unless the app asks for none (`NIIF_NOSOUND`). `TrayIcon.ShowBalloon` does not ask | Microsoft Learn, "NOTIFYICONDATAW structure" — https://learn.microsoft.com/windows/win32/api/shellapi/ns-shellapi-notifyicondataw |

## 10. Build notes

For after approval. Nothing here is built.

| SrNo. | Part | What |
|---|---|---|
| 1 | Core, new | `common/src/Magpie.Core/Mail/Mutes.cs`: `MuteKind` (Conversation, Sender), `Mute` (Id, AccountId, AccountEmail, Kind, Target, Label, Until, Created), `MuteCover` (`Any`, `Wins`, `Other`), and `Mutes` with every word and rule: `Lengths`, `Until(length, now)`, `LengthLine`, `IsActive`, `Cover`, `Announced`, `EndsText`, `BarTitle`, `BarText`, `RowTip`, `ToastText`, `ListLine` |
| 2 | Core, new | `common/src/Magpie.Core/Settings/MuteSettings.cs`: `AppSettings.Mute` with `MarkRows` (true), `Sidebar` (false), `AlsoReminders` (false); handled in `Normalise()` so an old settings.json loads |
| 3 | Store | `common/src/Magpie.Core/Storage/MailStore.Mutes.cs`: table `mutes` (id, account_id, account_email, kind, target, label, until — empty for "until I unmute" —, created; one row per account_email + kind + target). Created on every start by `EnsureMuteSchema`, like `draft_groups`. **The schema number stays 11.** `SaveMute`, `DeleteMute`, `GetMutes`, `DeleteExpiredMutes`, `RepointMutes`. `MergeThreads` also updates `mutes`. `DeleteAccount` leaves `mutes` alone. `ListQuery.Muted` for the sidebar list |
| 4 | Core, changed | `MailEngine`: `Mute(…)`, `Unmute(id)`, `Mutes()` (kept in memory, read again on a change), `MuteCoverFor(row)`, event `MutesChanged`, private `Announce(rows)` in front of both `NewMail` calls, `DeleteExpiredMutes` in the 30-second pass, `RepointMutes` in `AddAccount` and `AddAccounts`, the switch in front of `SnoozeWoke` and `ReminderDue`. `Appearance.ToolbarIds` and `RowActionsSettings.ActionIds` get `mute`. `HoverMenus`: S10 and E13 |
| 5 | Windows | New `Services/MuteActions.cs`, `ViewModels/ThreadMute.cs`, `ViewModels/SettingsMute.cs`. Changed: `ToolbarButtonVm.Defs`, `Services/Icons.cs` (icon `mute`, a light and a dark colour pair), `Services/ReaderActions.cs`, `Views/ReaderHeadView.xaml` (`MuteBar`), `MainWindow.xaml` (`MuteMark`, `BulkMute`), `MainWindow.xaml.cs` (key M, the right-click line, the bulk case), `ViewModels/MainViewModel.cs` (`ThreadItem.IsMuted`, `RunOnAsync`, the sidebar line when switched on), `Views/ThreadWindow.cs` (key M), `MainWindow.Productivity.cs`, `Services/ReaderHover.cs`, `Services/SubjectCard.cs`, `Views/SettingsWindow.xaml` (`RowMuted`, `RowMuteMark`, `RowMuteSidebar`, `RowMuteReminders`, the key on the shortcuts page), `SettingsViewModel.Index` (four rows), `SettingsChanges.Snapshot()` and `SaveCore`. Every menu line uses Magpie's menu templates. Colours follow the look of 28.0.0: the words and icons of the bar and the mark use a text colour (`Brush.Accent.Text`, `Brush.Text.…`), never a fill such as `Brush.Accent`. `App.xaml.cs` needs no change for new mail |
| 6 | Mac | No Mac work. Core is shared, so the Mac build carries the rule; it has no new-mail notification to silence and no place to mute from |
| 7 | Tests | One file, `common/tests/Magpie.Core.Tests/Release<version>Tests.cs`, Core only, no network. (a) Silencing: an email in a muted conversation is not announced, and is still stored, unread, in the Inbox, counted and found by search. (b) The same for a muted sender; another sender, and the same sender in another account, are announced. (c) Running out: a mute whose time has passed does not silence — with the time given to the check, and again after the store is closed and opened (a restart). (d) "Until I unmute" survives a restart; Unmute ends it. (e) Overlap: the later end wins, no end beats a date, unmuting one leaves the other. (f) A removed account: the rows stay, do not silence another account, and apply again when the address comes back. (g) `MergeThreads` moves a mute. (h) The delayed-rule path is filtered too. (i) Every word: the menu lines, the bar, the tips, the list lines. (j) An old settings.json loads with the three defaults |
| 8 | Windows smoke test | New `windows/build/ProductivitySmoke/MuteSmoke.cs`, both themes: a muted conversation shows `MuteMark` on its row and `MuteBar` with Unmute in the reader and in the email window; the Mute menu has its six lines; Settings → Notifications shows `RowMuted` with a line; Unmute removes the bar. The pop-up itself cannot be checked by the smoke test |
| 9 | Checks | `windows/build/xaml_check.py` — since 28.0.0 it also has `theme-role` (a fill is never a colour for words) and `theme-contrast` (a new text colour on a new surface gets a line there); `theme-parity` if a brush is added (none is planned) —, the missing-assembly check, `common/scripts/features_check.py` |
| 10 | Version (design VB1) | A new feature: **New → x**. `release_prep.py apply` works the number out (29.0.0 while the last release is 28.x). Every platform is built for the new number |
| 11 | `CHANGELOG.md` | Under `### New`: what the user gets — mute a conversation or a sender, the lengths, where Unmute is, that nothing is marked read or moved |
| 12 | `docs/FEATURES.md` row | Area "Mute" — "Mute a conversation or a sender for an hour, a day, a week or until you unmute: new emails still arrive and stay unread, only the notification and its sound stay away" — Since: the new version — Windows Yes — Mac Not yet |
| 13 | Project notes | One row for MU1 in the "Where things are" table of the project notes at the top of the repository |
| 14 | Roadmap | The queue row for 52 with the design id MU1 and this file; the #77 table, piece 1, marked built |
| 15 | Issue #61 | With pick 5-A or 5-B the release does not finish the issue: priority and groups stay. Either the issue stays open for piece 8, or a new `[Q…]` issue is opened for them and #61 is closed by the release. Krishna says which |
