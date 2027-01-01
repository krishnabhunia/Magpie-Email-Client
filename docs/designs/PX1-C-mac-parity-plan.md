# PX1-C — Magpie for Mac: what is still Windows only, and the order it comes over (queue Q119, issue #197)

**Design written 26 Dec 2026, shown 31 Dec 2026. Taken as approved with the recommended picks on 1 Jan 2027: order C, 2-B, 3-A, and a Mac-only batch counts as Changed (y). Krishna said to proceed with every open pull request and named no pick, so these are the recommended ones, not picks he made (section 1). Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/P6FJwpSNPQTzf2ciMruofM) (yours alone until you share it) · the same page as a file: `docs/designs/PX1-C-mac-parity-plan.html`

This is a plan, not a feature design. It checks the 17 lines of issue #197 against the code of `main` (release 27.1.0), gives each line a size, and offers orders. The files that changed up to 28.0.0 were looked at again on 31 Dec 2026: the new colours of 28.0.0 are on the Mac too and add no line to the plan; the feature list's row count (70), the version of the first run (28.0.0), two line counts and the list of Mac work that is untried were corrected. A second check the same day corrected what the commits of 10 Oct 2026 say about Gmail, added the Mac work from before 23.0.0 to what is untried, and added doubt 14. No line, size, batch or recommendation changed. What rests on files that did not change stands as checked against 27.1.0. Looked at again on 1 Jan 2027 against `main` at 29.0.0: releases 28.1.0 and 29.0.0 changed no file of the Mac app. The feature list has 71 rows now: row 71, Feeds (29.0.0), says "Not yet" for the Mac, so the Mac's "Not yet" rows are 48 and the rows the issue does not name are 27. The shared engine now also starts the feed checker inside the Mac app (doubt 16). The first run on a Mac uses the newest release. No line, size, batch or order changed.

Read this first:

- Every size here is an estimate from reading code. Nothing was built or run for this plan: there is no .NET SDK in this session, and nobody can run the Windows or the Mac app here.
- The canvas is painted in Magpie's colours as they were before 28.0.0 (teal on cream). Its pictures are drawings of the batches, made before the new colours, and were not redrawn. The canvas and its file still show the questions as they were asked; they were not changed after the answer.
- Each batch that adds a feature still needs its own design with the connections table (CN1) before it is built. This plan only decides the order.
- The exact-version update manager on the Mac is not part of this item (deferred on 1 Nov 2026).

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | In what order do the lines come to the Mac? | **A** Most used first · **B** Cheapest first · **C** A first run on a real Mac, then the small lines, then the most used | **C** |
| 2 | Which lines do you not want on the Mac at all? | **A** All 17 come over · **B** Leave out the three that do not fit a Mac · **C** A lighter Mac: also no calendar, no AI, no accounts copy | **B** |
| 3 | The Mac also misses 27 things the issue's table does not name. What happens to them? | **A** Only the places the 17 lines need join this plan · **B** None: strictly the 17 lines · **C** All 27 join as later batches | **A** |

An answer can be one line: `PX1-C approved: 1-C, 2-B, 3-A`. For question 2 you can also name lines in words ("2-B, and no calendar").

One more question is not on that line: does a Mac-only batch count as New (x) or as Changed (y)? It is doubt 4 in section 9, with a recommendation; answer it in words.

### The answer (1 Jan 2027)

On 1 Jan 2027 Krishna said to proceed with all open pull requests of Magpie, one by one, and named no pick for this plan. That was taken as the recommended pick for each question. To change one, say it in one line (for example `PX1-C: 1-A` or `PX1-C: 2-C`); the plan is then brought in line before any batch is designed.

| SrNo. | Question | Taken | What it means |
|---|---|---|---|
| 1 | The order | **C** | Batch 0 first: a first run of the newest Magpie on a real Apple Silicon Mac. Then batch 1, then batches 2 to 10 of section 5 |
| 2 | Lines left out | **B** | Not built for the Mac: the start-up screen (15), the cloud sign-in window (17b), drag to reorder as a line of its own (13) |
| 3 | The rows the issue does not name | **A** | Only the three places batch 2 needs join the plan. The other rows stay out and stay listed (section 8) |
| 4 | New (x) or Changed (y) for a Mac-only batch | **Changed (y)** | Section 5 marks batches 1 to 10 as Changed (y). This one was to be answered in words and was not: rule VB1 in `CLAUDE.md` is left as it is until Krishna says it |

Still open, and only Krishna can say: who runs batch 0 on a Mac (doubt 1), and whether the Mac app is for daily use or for trying (doubt 11).

## 2. What was asked

| SrNo. | Where | Words |
|---|---|---|
| 1 | Issue #197, opened 25 Dec 2026, when the Mac item was split off from #74. Written by the assistant, not by Krishna. No comments | "Plan **PX1** (approved 10 Oct 2026) had three parts. Parts A and B are released and were tracked in #93 (7.2.0 and 8.0.0). Part C, "Mac parity", was never started. This issue keeps it in the queue, so that closing #93 does not lose it." |
| 2 | Same issue | "**State:** not started. No design yet: each line below needs its own design with the connections table (CN1) before it is built. Nobody has run the Mac app yet." |
| 3 | Same issue | "The exact-version manager on the Mac: deferred by Krishna on 1 Nov 2026, the existing Mac updater stays." |
| 4 | `docs/ROADMAP-1.2.0.md`, queue row 119 | "PX1 (plan), part C — no design yet" · "Approved as part of plan PX1 on 10 Oct 2026 · Not started." |
| 5 | `macOS/README.md` | "Still Windows only: Calendar, rules, auto-delete, Gatekeeper, snooze / set aside / reminders, tags, AI, hover cards, settings backup, the other Settings pages (next: PR C, Mac parity)" |

The issue lists 17 lines "Windows has and the Mac does not". They are the rows of section 3.

## 3. What the Mac has today

Sizes: **Small** = a menu line or a dialog on Core code that exists. **Medium** = a new page or window. **Large** = several pages, or new work for the Mac itself.

A line of the issue that is really several things is split (7a, 7b …). "Core" is `common/src/Magpie.Core`, "the Mac app" is `macOS/Magpie.Mac`, "Windows" is `windows/Magpie.App`.

| SrNo. | Feature on Windows | On the Mac today, with the file I saw | Core already does | Size | Depends on |
|---|---|---|---|---|---|
| 1 | Calendar | No screen. No calendar code in the Mac app. The engine starts the calendar on the Mac all the same (`MailEngine.Start` → `Calendar.Start`), and the Google sign-in already asks for the calendar (`Auth/OAuth.cs`) | Sign-in, sync, storage, layout: `Calendar/GoogleCalendar.cs`, `CalendarService.cs`, `CalendarLayout.cs`, `Storage/MailStore.Calendar.cs` | Large. A page and an event window (Windows: `CalendarViewModel.cs` 384 lines, `CalendarView.xaml` 391, `EventWindow` 311) | A way to show a reminder (line 3) |
| 2 | Rules, auto-delete, Gatekeeper | No screen. The engine runs all three on the Mac (`MailEngine.RunGatekeeper` and `RunRules` when mail arrives, `RunDueDeletes` in `TimersAsync`), but nothing can be set up there: `AppSettings.Rules` starts empty and `GatekeeperSettings.Enabled` is off | `Mail/Rules.cs`, `Mail/AutoDelete.cs`, `MailEngine.ApplyDeleteFrom` / `PastSummary` / `GateSenders` / `AllowSender` / `BlockSender` | Large. Three medium parts: Settings → Rules, the "Delete emails from…" dialog, the Gatekeeper window (Windows: `SettingsRules.cs` 484, `AutoDeleteDialog` 266, `GatekeeperWindow` 131) | Settings with more than five tabs · a right-click menu · line 13 |
| 3 | Snooze, set aside, reminders, tags | No screen: no menu line, no view. `SidebarKind` (`ViewModels/Items.cs`) is `AllInboxes`, `Account`, `Folder` only. The engine wakes snoozed emails and checks reminders on the Mac (`TimersAsync`), but the Mac app listens to neither `SnoozeWoke` nor `ReminderDue` | `MailEngine.Snooze` / `Unsnooze` / `SetAside` / `RemindMe` / `SetTags`, `ListQuery.Snoozed` / `SetAside` / `Tag`, `TimePresets` (the Mac uses it for Send later) | Medium. Menu lines, a "Pick date & time…" dialog, views in the sidebar, a note when something comes back | Sidebar views and a fuller right-click menu (not among the 17) |
| 4 | AI (summary, AI writing) | No screen. `AiSettings.Enabled` is off by default; no AI code in the Mac app | All of `Ai/` (providers, model list, request shape, prompts), `Settings/AiReplySettings.cs`; the key would sit in the Keychain (`Security/KeychainProtector.cs`) | Large. Settings → AI features and AI writing, the consent box, the summary card, the panel under the editor (Windows: `SettingsAi.cs` 473, `ComposeAiReplies.cs` 734, `AiReplyDraftView.xaml` 204) | Settings with more than five tabs |
| 5 | Hover cards | Half there, and silent. The reader page is Core's, so pointing at an address or a file already asks the Mac for a card (`Mail/HtmlRenderer.cs` page script, `hmAsk` posts `hmopen`). `ReaderViewModel.OnPageMessage` does not answer: it knows `link`, `reply`, `replyall`, `forward`, `att`, `retry` only. The address shows as a plain tooltip (`addressTips` is left on). No subject card, no card on a list row or folder | `Mail/HoverMenus.cs` (which lines a card shows), the card's drawing in the page script | Medium. A Mac twin of `Services/ReaderHover.cs` (396 lines); the subject, row and folder cards are new Avalonia flyouts | The lines of a card come with their features: lines 9, 7b, 1, 2 |
| 6a | Settings backup | Half there. The Mac applies a waiting restore at start (`App.axaml.cs` → `SettingsBackup.ApplyPending`), but has no screen to save a backup or to choose one to restore | `Settings/SettingsBackup.cs` (`Collect`, `Lock`, `Unlock`, `Describe`, `StagePending`) | Medium. Two dialogs and a password box (Windows: `BackupUi.cs` 100, `PasswordDialog.cs` 58) | Line 2 first (see doubt 7) · a check that a Windows backup opens on a Mac |
| 6b | Most Settings pages | The Mac has five tabs: Accounts, Right-click, Groups & saving, Updates, About (`Views/SettingsWindow.axaml`). Windows has 13 pages. `macOS/README.md` still says three | The settings themselves (`Settings/AppSettings.cs`) | No size of its own: a page comes with its feature (section 7) | Each feature |
| 7a | Saved contacts in the To / Cc suggestions | Suggests people seen in mail: `ComposeViewModel.SuggestAsync` → `Store.SearchContacts` | `ContactsService.Suggest` (saved contacts and people from mail, ranked together by `ContactSuggest.Rank`); contacts already sync in the Mac's engine (`Contacts.Start`) | Small. One call changes | Nothing |
| 7b | Contacts page | Not there | `Contacts/GooglePeople.cs`, `ContactsService.cs`, `ContactSuggest.cs`, `Storage/MailStore.SavedContacts.cs` | Large. A page and an edit window (Windows: `ContactsViewModel.cs` 316, `ContactsView.xaml` 260, `ContactEditWindow.cs` 122) | A main view beside mail: the Mac window shows only mail today |
| 8 | Email headers window | Not there. The Mac calls `HtmlRenderer.BuildConversation` without `headersButton`, so the Details card has no headers button | `Mail/HeaderView.cs`, `MailEngine.HeadersAsync` | Medium, on the small side. One code-built window (Windows: `HeadersWindow.cs` 290) | Nothing |
| 9 | Every email with one address | Not there | `SearchQuery.ForPerson`, `MailStore.GetPersonStats` / `ListPersonEmails`, `Mail/PersonView.cs`, `MailEngine.PersonStats` / `PersonEmails` / `FindAddressOnServerAsync` | Medium (Windows: `MainViewModel.Person.cs` 270) | Line 5 and line 7b: on Windows the ways in are the address card and the Contacts page |
| 10 | Auto-deleted label, filter and banner in Trash | Not there. The Mac's render list sets no `DeletedNote` (`ReaderViewModel.BuildRenderList`) | `Storage/MailStore.Trash.cs`, `Mail/AutoDeleted.cs` | Small to medium (Windows: `MainViewModel.Trash.cs` 96, `ThreadAutoDeleted.cs` 65) | Line 2: without auto delete there is nothing to label |
| 11 | An email in its own window | Not there. One reader, owned by the main window; the menus act on `AppServices.Main.Reader` (`Services/MacMenus.cs`). A double-click only opens a draft | `Mail/EmailWindow.cs` (words, one window per conversation, previous / next, where the window goes) | Medium to large. A second reader with its own web view (Windows: `ThreadWindow.cs` 452, `ReaderActions.cs` 219) | Cheaper once the reader's other lines are in (5, 8, 9, 3) |
| 12a | Groups: Contacts → Groups page | Not there. The Mac manages groups in the New message ▾ menu (`Services/MacGroups.cs`) | `Mail/RecipientGroups.cs` | Medium | Line 7b |
| 12b | Groups: the Same people toolbar button | No button. The same action is a menu line: Message → New Email to Same People, ⌥⌘N (`MacMenus.cs`). The Mac reader has fixed buttons, not a toolbar | `RecipientGroups.LatestSent`, `NewDraft` | Small. One button in the reader's row | Nothing |
| 12c | Groups: names while typing | Not there. The Mac's suggestions hold people only | `RecipientGroups.Suggest` | Small to medium (the Mac's suggestion box shows plain text lines) | Line 7a, same place |
| 12d | Groups: "Forward to group" | Half there. In a forward the last-used groups are chips under To (26.0.0, `ViewModels/ComposeGroups.cs`). The line under Forward and the setting are not on the Mac | `RecipientGroupSettings.ForwardToGroup` | Small | A fuller right-click menu for the second place |
| 13 | Drag to reorder lists | Nothing to reorder: the Mac has no list with an order | `Settings/Reorder.cs` (the math) | Small, once a list exists; `Services/DragReorder.cs` (344) is WPF and is written again | The first ordered list: the rules of line 2 |
| 14a | Save an email as a web page | Not offered: `MacSaveEmail.Formats` is `Eml`, `Text` | `EmailSaver.HtmlOf` / `SaveAsync` write the web page | Small. One more choice | Nothing |
| 14b | Save an email as PDF | Not offered | `EmailSaver.HtmlOfConversation` makes the page to print. The printing is Windows code (`Services/EmailPdf.cs`, WebView2) | Unknown until tried: the Mac's web view must print to PDF (doubt 5) | A ten-minute try on a Mac |
| 15 | Start-up screen | Not there | `Settings/StartupScreen.cs` (rules, step lines, times) | Medium, and different: Windows draws it on its own thread before the app exists (`StartupSplash.cs`, 690 lines); a Mac app must draw on its main thread | A real run: is the Mac start slow at all? |
| 16a | Gmail labels that fold | Not there. The Mac sidebar is a flat list with indents (`MainViewModel`, `FolderTree.Order`) | `Mail/LabelLayout.cs`, `SidebarState` | Medium | Nothing |
| 16b | Accounts copy (sign in once) | No screen. The engine starts the service on the Mac (`AccountsCopy.Start`), switched off | `Settings/AccountsCopy.cs` (636), `Mail/AccountsCopyService.cs` (1,021), `Mail/CopyMailbox.cs` | Medium to large. A Settings card, two dialogs, a progress window (Windows: about 590 lines in four files) | Line 2 first (doubt 7) |
| 17a | Add account: the "Added … · Add your details" toast | Not there (`AddedAtOnce` is Windows: `ViewModels/AddAccountSignIn.cs`) | `Auth/SignInFirst.cs` (the words) | Small | Nothing |
| 17b | Add account: the cloud sign-in window | Not there, and nothing needs it: it belongs to Drive / OneDrive links, which the Mac does not have (`docs/FEATURES.md` rows 44, 49) | — | Not a line of its own | Cloud file links, outside the 17 |
| 17c | Add account: the full details page | The Mac page has the name only (`Views/AddAccountWindow.axaml`, `DetailsPanel`). Windows also has "Contact number (optional)", "Job title (optional)", "Company (optional)", "Download emails from the last" and the attachments choice (`Views/AddAccountWindow.xaml`). On the Mac the download is fixed: 90 days, attachments when opened (`AddAccountViewModel.cs`, lines 183–184) | `Account.SyncDays` / `DownloadAttachments` | Small for the two download choices. The three contact fields feed the signature, which the Mac cannot edit yet | Signatures (outside the 17) for the contact fields |

### What the check changed in the issue's table

| SrNo. | Line | The issue says | The code says |
|---|---|---|---|
| 1 | 1–4 | Not there | The engine already runs lines 1 to 3 on the Mac, and holds the AI service of line 4, which is off. Only the screens are missing |
| 2 | 5 | Not there | The page already asks for the card; the Mac does not answer |
| 3 | 6 | Not there | A waiting restore is applied at start; the Mac has five Settings tabs, not three |
| 4 | 7 | One line | Two things: a small one (suggestions) and a large one (the page) |
| 5 | 12 | Not there | Four things. The Same people action is in the Message menu; the group chips are in a forward already |
| 6 | 13 | The Mac has no ordered lists | True, so there is nothing to bring until line 2 gives the Mac a list of rules |
| 7 | 14 | .eml or text only | True. Web page is one more choice; PDF is the open question |
| 8 | 16 | One line | Two things with nothing in common: the sidebar, and settings that travel |
| 9 | 17 | Three things | The cloud sign-in window has no use on the Mac; the details page also lacks the download choice |
| 10 | State | "Nobody has run the Mac app yet." | Five commits of 10 Oct 2026 say "on a real Mac" (`6746ba3`, `d699c1a`, `ab70a02`, `8c81014`, `57c90ba`), and so do comments in `Program.cs`, `Services/MacMenus.cs` and `MenuKeyTests.cs`. A test build of 8.0.0 was run on a Mac that day. Adding a Gmail account failed on that first run (`6746ba3`); the repair is in 8.0.0, and nothing records whether the account went in afterwards. I found no sign of a run after that, so everything the Mac app got since is untried, including a sign-in change (12.0.0), two repairs to the compose window (15.0.0), a Send as list in it, hidden until an account has a second sender address (16.1.0; the Mac cannot add one, so row 47 stays "Not yet"), the Info window (18.0.0), a repair to the updater (18.2.1), Send with Magpie, groups, saving emails and sign-in first (23.0.0 to 27.0.0) and the new colours (28.0.0) |

### Places the Mac lacks, which the lines lean on

| SrNo. | Place | On the Mac today |
|---|---|---|
| 1 | Right-click on an email | One line: Save Email As… (`MainWindow.axaml`, `ThreadMenu`) |
| 2 | Tick boxes and the bar of ticked emails | None: the list selects one email (`ThreadList`) |
| 3 | A command list (Ctrl+K on Windows) | None. ⌘K in the compose window adds a link |
| 4 | Views beside the folders (Pinned, Snoozed, Follow up, Scheduled, tags) | None |
| 5 | A toolbar you can change, and a More menu | None: the reader has fixed buttons (Reply, Reply all, Forward, Archive, Delete, Mark read / unread, Pin) |
| 6 | A note that something happened while you were away (new mail, a reminder) | None: the Mac app shows no notifications |
| 7 | Settings pages with search | Five tabs, saved as soon as changed, no search |

## 4. Options

### Question 1 — the order

The batches are the ones of section 5.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Most used first | Start building with the daily tools: snooze, set aside, reminders, tags → rules, auto-delete, Gatekeeper → contacts → the reader's cards → the email window → AI → calendar → the small lines and the rest | A Mac user gets what is used every day soonest | The first batch is a big one, on an app nobody has looked at since October. Its design is the hardest (it needs the missing places) | Second choice |
| **B** Cheapest first | Start with everything Core already does: the small lines → labels and backup → the reader's cards → snooze … → the large ones last | Quick progress, little risk per release | The first three releases bring nothing a user misses most. Every release is also an update for Windows with nothing new in it | No. Its first batch is kept as batch 1 of C |
| **C** A first run on a real Mac, then the small lines, then the most used | Batch 0 is a check, not code: someone opens the newest Magpie (29.0.0 on 1 Jan 2027) on an Apple Silicon Mac and goes down a list of 14 checks. What it finds is fixed. Then batch 1 (the small lines), then the large batches, most used first, in the order of section 5. That order is not quite A's: the reader's cards come before contacts, and the sidebar batch before AI | Nothing shows a run of the Mac app after the test build of 8.0.0: the Mac work of six versions (23.0.0 to 28.0.0) is untried, and so are the smaller changes before them, 12.0.0 to 18.2.1 (the Info window among them). Finding that out before ten more batches stand on it costs an hour, not a release. The small batch then tests the road | Needs a person with a Mac. Nothing new is built for the Mac until the report is back (designs can still be shown meanwhile) | **Recommended** |

### Question 2 — lines you do not want on the Mac

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** All 17 come over | Nothing is left out | The same Magpie on both | Builds a start-up screen for an app whose start time nobody has measured, and a sign-in window with nothing to sign in for | No |
| **B** Leave out three | Not built: the start-up screen (15), the cloud sign-in window (17b), drag to reorder as a line of its own (13 — it comes with the first list that has an order, the rules) | Nothing a Mac user would miss. About one batch less | `docs/FEATURES.md` would say "Not yet" for the start-up screen for good; its check knows only "Yes" and "Not yet" | **Recommended** |
| **C** A lighter Mac | As B, and also no calendar (1), no AI (4), no accounts copy (16b) | Three of the largest batches go. The Mac stays a mail app | Calendar and AI are daily tools on Windows; someone with both computers would notice | Only if the Mac is a side app. Your call |

### Question 3 — the gaps the issue's table does not name

`docs/FEATURES.md` has 71 rows (row 70, the new colours of 28.0.0, says Yes for the Mac; row 71, Feeds of 29.0.0, says "Not yet"). The Mac says "Not yet" on 48. Nineteen of them are the 17 lines, two are the update manager (deferred), and 27 are named nowhere in the issue: 4 Smart inbox · 10 Views · 11 Desktop · 14 Sidebar · 16 Colourful look · 17 Toolbar · 18 Folder numbers · 19 Status bar · 22 Signatures and quick replies · 25 Meeting invites · 27 Mail folder · 28 Downloads per account · 31 Tick boxes and Select · 32 Deletion dates · 33 Delete three ways · 34 Commands and saved views · 36 Fonts and text · 43 Compose window · 44 Cloud file links · 45 Signed and encrypted mail · 46 Delivery notifications · 47 Send as an alias · 48 Translate a selection · 49 Existing cloud files · 51 Writing emails and Replies go to · 62 Group icons · 71 Feeds.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Only the places the 17 lines need | Three things join batch 2: a full right-click menu, the views in the sidebar (Pinned, Snoozed, Set aside, Follow up, Scheduled, tags), and a note when a snoozed email or a reminder comes back. The other rows stay out and stay listed | Without them snooze is half a feature: an email leaves the Inbox and there is no place to find it | Batch 2 grows from medium to large | **Recommended** |
| **B** None | Strictly the 17 lines | The plan stays as the issue wrote it | Line 3 cannot be finished: no Snoozed view, no Follow up view, nothing to say "this came back" | No |
| **C** All 27 join | Later batches for every row | One plan for the whole gap | The plan doubles. Several rows are large by themselves (the compose window, signed mail, cloud links) | Later: a queue item each, when the 17 are moving |

## 5. The batches of the recommended order

Order C, with 2-B and 3-A, as taken on 1 Jan 2027 (section 1). "Version kind": a Mac-only catch-up batch is marked Changed (y), the recommended answer to doubt 4. Until 1 Jan 2027 this table marked batches 2 to 10 as New (x), which is how rule VB1 reads today; the rule itself is not changed by this plan.

| SrNo. | Batch | Lines | Size | Needs its own design? | Version kind |
|---|---|---|---|---|---|
| 0 | A first run on a real Mac | None: it checks what 8.0.0 to 28.0.0 put on the Mac (the 14 checks below) | An hour or two of a person with an Apple Silicon Mac. No code | No: a check, not a feature | None. What it finds: Fixed (z) |
| 1 | The small lines | 7a · 14a · 17a · 17c (the download choice) · 12b · 12c · 12d | Small: seven small things, one release | One short design for the batch: the Mac rows of designs already approved (B4, SE1, SI1–SI4, RG1–RG11) | Changed (y) |
| 2 | Snooze, set aside, reminders, tags — and the places they need | 3, with the right-click menu, the sidebar views and the "came back" note of 3-A | Large with the places (medium without them) | Yes | Changed (y) |
| 3 | Rules, auto-delete, Gatekeeper | 2 · 10 · 13 · Settings → Rules | Large | Yes: one design in three parts. It also decides how Mac Settings grows past five tabs | Changed (y) |
| 4 | The reader's cards | 5 · 8 · 9 | Large: three medium parts | Yes | Changed (y) |
| 5 | Contacts | 7b · 12a | Large | Yes | Changed (y) |
| 6 | An email in its own window | 11 | Medium to large | Yes | Changed (y) |
| 7 | Sidebar and files | 16a · 6a · 14b (only if the try of doubt 5 works) | Medium + medium | Yes, short ones | Changed (y) |
| 8 | AI | 4 · Settings → AI features, AI writing | Large | Yes | Changed (y) |
| 9 | Calendar | 1 | Large | Yes | Changed (y) |
| 10 | Accounts copy | 16b | Medium to large | Yes | Changed (y) |
| — | Not built (2-B) | 15 · 17b · 13 as a line of its own | — | — | — |

Line 6b (Settings pages) is in no batch of its own: each batch brings its page (section 7).

### Why this order

| SrNo. | Rule | Reason |
|---|---|---|
| 1 | Batch 0 before anything | Everything after it stands on screens nobody has seen since October |
| 2 | Batch 1 before the big ones | It is cheap, and it shows that a Mac-only release goes through the pipeline cleanly |
| 3 | Batch 2 brings the places | The right-click menu and the views are what later lines hang on; after it, many lines are one more menu line |
| 4 | Batch 3 before 7 and 10 | Rules already run in the Mac's engine. Once a backup or the accounts copy can bring settings over from Windows, rules made there start to act on the Mac. The Mac must have its Rules page before that (doubt 7) |
| 5 | Batch 4 before 6 | An email window repeats every part of the reader. Batch 4 writes the new parts for "a reader", not for the main window, so batch 6 is a window and not a second writing |
| 6 | The Groups page comes with Contacts (batch 5) | The Groups page lives in Contacts |
| 7 | AI and calendar late | Each is large and stands alone. AI is off until set up. The calendar needs the Calendar API switched on in the Google Cloud project (a known gap in `CLAUDE.md`) |
| 8 | Accounts copy last | It carries settings between computers; it is worth most when the Mac understands most settings |

### Batch 0 — the 14 checks

Install as `macOS/README.md` says (steps 1–3). If anything fails: the log is `~/Library/Application Support/Magpie/magpie.log`, and a screenshot helps.

| SrNo. | Check | Expected |
|---|---|---|
| 1 | Open the newest DMG (`Magpie_29.0.0.dmg` on 1 Jan 2027), move Magpie to Applications, open it | The main window opens; the top bar shows the version |
| 2 | Add a Gmail account: File → Add Account…, sign in with Google | The waiting page shows the link and the time left; after the sign-in the details page shows the name. The Mac may ask for the Keychain: say whether it did |
| 3 | Wait for the first mail | Folders with unread numbers; All Inboxes fills |
| 4 | Open an email with pictures | Text shows; pictures are held back until Show Pictures in This Conversation; Details opens and its copy buttons copy |
| 5 | Reply, Reply all, Forward; send one to yourself | The window opens with the right people; a note with Undo shows while it is sent; the email arrives |
| 6 | Send later → pick a time | A note says when it will be sent; it is sent then |
| 7 | Archive, Delete, Mark as Read / Unread, Pin — from the buttons and from the Message menu with their keys | Each works: an archived or deleted email leaves the list and is in Archive or Trash. The Mac has no Undo for these (only for sending) |
| 8 | Search a sender's name | Only matching emails |
| 9 | New message ▾ → New group…; then Message → New Email to Same People (⌥⌘N) on an email you sent | The group is saved; a new email opens with the same people |
| 10 | In a new message: Groups ▾ beside To; in a forward: the chips under To | A group's people are added; nobody twice |
| 11 | File → Save Email As… (⌘S), as an email file and as text | Both files are written and open |
| 12 | Settings → Right-click → tick "Show “Send with Magpie” in Finder"; then in Finder right-click a file → Quick Actions → one of the "Send with Magpie — …" lines | A new message opens with the file |
| 13 | Settings: open all five tabs; ⓘ (or F1, ⌘I); switch the Mac between light and dark | Each opens; Magpie follows the Mac's look, in the new colours of 28.0.0 (indigo on a soft grey desk). Say if any word is hard to read, in light or in dark |
| 14 | Point at an address in an open email, and wait. Then press **Security…** on that email | Tell what shows for each: the card is line 5, half wired today; Security… is expected to do nothing (doubt 14) |

## 6. Connections (CN1)

The places are the eleven of CN1. For each: which of the 17 lines touch that place on the Mac.

| Place | Reached? | How, or why not |
|---|---|---|
| New message | Yes | 7a (saved contacts in the suggestions) · 12c (group names while typing) · 4 (AI writing: Write draft, Rewrite) |
| Reply | Yes | 7a · 12c · 4 (AI writing: the answer chips and the panel under the editor) |
| Reply all | Yes | The same as Reply |
| Forward | Yes | 12d ("Forward to group" under Forward) · 4 (AI writing in a forward) · 7a · 12c |
| Drafts | Hardly | No line changes how a draft is kept. 11 must leave one thing alone: a double-click on a draft keeps opening it for editing (`MainWindow.axaml.cs` → `OpenSelectedDraft`) |
| The email window | Yes — it is line 11 | The Mac has none today. When it comes, every reader line has to work inside it: 3 (Snooze, Remind me, Tag) · 4 (summary) · 5 · 8 · 9 · 10 (the banner) · 14 |
| Right-click on an email | Yes | Today one line. 3 (Snooze, Set aside, Remind me, Tag) · 2 ("Delete emails from…") · 11 ("Open in new window") · 12d · 14a / 14b |
| The bar of ticked emails | No | The Mac list has no tick boxes (row 31 of `docs/FEATURES.md`, outside the 17). On Windows the bar carries Snooze ▾, Tag ▾ and Save (`MainWindow.xaml`), so 3 and 14 would reach it if tick boxes ever come |
| Ctrl+K | No | The Mac has no command list. On Windows it carries Snooze, Remind me, Open calendar, AI settings, Manage email groups (`MainWindow.Productivity.cs`). On the Mac the menu bar does this job: each batch adds its lines to `Services/MacMenus.cs` |
| Settings | Yes | Section 7: 2 (Rules, and the Gatekeeper row) · 3 (tags) · 4 (two pages) · 5 (the hover-card rows) · 6a (backup) · 11 (open on a double-click) · 15 (if built) · 16b (a card on Accounts) · 12c, 12d and 17c (one row each) |
| Mac | Yes — all of it | This plan is the Mac row of 17 designs. Windows is not changed by any batch. Where a batch has to touch Core, the Windows tests and the XAML check still run on that PR |

## 7. Settings it adds

This plan adds no setting. Each batch's own design names its settings. What it does decide is which of the 13 Windows Settings pages get a Mac twin, and when.

| SrNo. | Windows page | On the Mac today | Mac twin |
|---|---|---|---|
| 1 | General | No page. Saving emails and the group options are on the Mac's Groups & saving tab | Grows row by row: tags (batch 2), Gatekeeper (3), backup (7). The other rows (Smart inbox, mark as read, undo time, start with the computer, writing emails, mail folder) are among the 26 of question 3 |
| 2 | Accounts | Yes: accounts, sign-in apps, Adding an account | Gets the accounts copy card (batch 10) and the download choice (batch 1). Signature, Replies go to and aliases are among the 27 |
| 3 | AI features | No | Batch 8 |
| 4 | Rules | No | Batch 3 (rules and auto-delete rules) |
| 5 | Signatures & replies | No | Not in this plan (row 22 of the 27) |
| 6 | Appearance | No page. Light or dark follows the Mac; the colours are the new ones of 28.0.0, as on Windows (`App.axaml`) | Not in this plan. The hover-card rows come with batch 4 |
| 7 | Fonts & text | No | Not in this plan (row 36) |
| 8 | AI writing | No | Batch 8 |
| 9 | Notifications | No; the Mac shows none | Not in this plan (row 11), except the "came back" note of batch 2 |
| 10 | Templates | No | Not in this plan |
| 11 | Keyboard shortcuts | No page; the keys are in the menu bar | Not in this plan |
| 12 | Updates | Yes (the Mac's own updater) | Stays. The exact-version manager is deferred |
| 13 | About | Yes | Its line "Calendar, rules, AI, auto-delete and the other tools are on Windows for now." is corrected batch by batch |

Two things a Mac Settings design has to settle, in batch 3 at the latest:

- Five tabs become eight or more. The tab strip will not hold them; a list of pages on the left, as on Windows, would.
- The Mac saves each change at once; Windows has Apply. My suggestion: the Mac keeps its way (it is what Mac users expect), and then `SettingsChanges.Snapshot()` needs no Mac twin.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | The exact-version update manager on the Mac | Deferred on 1 Nov 2026; the existing Mac updater stays |
| 2 | The start-up screen, the cloud sign-in window, drag to reorder as its own line | Question 2, option B |
| 3 | The other missing rows of `docs/FEATURES.md` (26 of the 27) | Question 3, option A: only Views (row 10) joins batch 2 whole; the right-click menu has no row of its own, and the "came back" note is a part of row 11. The larger ones left out: the compose window (43), signatures and quick replies (22), tick boxes (31), commands and saved views (34), cloud file links (44, 49), signed and encrypted mail (45) |
| 4 | The three contact fields of the details page (17c) | They feed the signature, which the Mac cannot edit yet |
| 5 | A Mac for Intel, a signed or notarised app | Not asked. Signing is parked by choice (`CLAUDE.md`) |
| 6 | The design of each batch | This plan orders the batches. Each still gets its own design with CN1 before it is built |
| 7 | Any change to the program, `CHANGELOG.md`, `CLAUDE.md`, `docs/FEATURES.md` or the roadmap | This PR is two documents |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | Who has run the Mac app, and when? | The files say "nobody"; five commits of 10 Oct 2026 say a test build of 8.0.0 ran on a real Mac. Either way nothing shows a run after 8.0.0. Only you know who has a Mac |
| 2 | Every size is read off line counts | In 23.0.0 to 27.0.0 a Mac twin of a view model came out about as long as the Windows file (`ComposeGroups.cs` 312 lines against 326, `AddAccountSignIn.cs` 285 against 313); a Mac dialog about half (`GroupDialog.cs` 135 against 281). So a line costs about what it cost on Windows, less the design. A first real run may change sizes and the order |
| 3 | The Mac tests cannot stop a release | In the `macos` job they are advisory (`continue-on-error: true`), with a 10-minute limit since they hung on 12 and 13 Dec 2026. A red Mac test does not stop a release |
| 4 | Every Mac batch is also a Windows release | One version number for all platforms (VB1, one pipeline). Ten batches are ten "Update to v…" offers on Windows with nothing new in them. Does a Mac-only catch-up release count as New (x) or as Changed (y)? Until 1 Jan 2027 section 5 marked the batches by rule VB1 as it reads today: New for a whole feature, Changed for batch 1. Recommended: Changed (y) — the feature is already in Magpie and only reaches one more platform; rule VB1 does not say, so it is your call. The scripts take either: `common/scripts/release_prep.py` reads the kind from the heading in `CHANGELOG.md`, and `common/scripts/features_check.py` asks only that a release with a `### New` line changes `docs/FEATURES.md` (setting a Mac cell to Yes does). I found no earlier release in `CHANGELOG.md` that only brought a Windows feature to the Mac, so there is nothing to copy. This question is not on the picks line: answer in words **1 Jan 2027: taken as Changed (y), the recommended answer; Krishna has not said it in words, so `CLAUDE.md` is unchanged** |
| 5 | PDF on the Mac | The Mac's web view is the package NativeWebView 12.0.4.9. I found no print call in the Mac app and could not confirm from public pages that this package prints to PDF (its page on nuget.org has no print or PDF line in its table of what works where, and speaks of "direct PDF export" only once, in a note about Linux; read 26 Dec 2026). The Avalonia project's own web view control documents `PrintToPdfStreamAsync` on macOS, with fewer options (docs.avaloniaui.net, Controls → NativeWebView, read 26 Dec 2026) — a different package. A ten-minute try on a Mac settles it |
| 6 | A Windows backup on a Mac | The file is locked with a password, so it should open anywhere. But it carries Windows paths (mail folder, save folder, the chosen browser). I did not check what the Mac would do with them |
| 7 | Rules made on Windows would act on the Mac unseen | The Mac's engine runs rules, Gatekeeper and auto-delete today; only empty settings keep them quiet. Auto-delete rules delete mail. So the Rules page comes before backup and accounts copy (order rule 4) |
| 8 | The Mac already asks Google for the calendar | `Calendar.Start` runs in the Mac's engine and `TimersAsync` takes due event reminders (`TakeDueEventReminders`) that nothing shows. No harm seen, but it is work for no screen |
| 9 | Words that are out of date | `macOS/README.md` lists three Settings tabs (there are five). `docs/FEATURES.md` cannot say "Windows only" (its check allows "Yes" or "Not yet"), so a line left out stays "Not yet" |
| 10 | More than half of the real gap is outside the issue | 27 of the Mac's 48 "Not yet" rows (question 3). Some are needed by the 17 lines |
| 11 | Who is the Mac app for? | If it is for you alone to try, option 2-C (a lighter Mac) is the honest size. If people will use it daily, 2-B |
| 12 | Mac keys | Windows uses single letters (S snooze, E archive). The Mac uses the menu bar (⌃⌘A archive, ⇧⌘N is Get New Mail). Each batch's design has to pick keys that do not clash |
| 13 | The Details card on the Mac | `docs/FEATURES.md` row 52 says Yes. It is drawn by Core's page, so it should open, but its copy buttons were never tried on a Mac (check 4 of batch 0). On Windows the app also puts the text on the clipboard itself when the page asks (`rdcopy`); the Mac app does not answer that message, so on the Mac a copy rests on the page's own copy call alone |
| 14 | A button on the Mac that does nothing | Every open email shows **Security…** beside Reply, Reply all and Forward: the button is part of the shared page (`Mail/HtmlRenderer.cs`, in every release since 16.1.0). The Mac does not answer it (`ReaderViewModel.OnPageMessage` has no line for it), so pressing it does nothing there. The roadmap says the same in its section on queue item 64 (signing and encryption). Signed and encrypted mail is row 45, among the 27 of question 3; taking the button off the Mac's page would be a small repair of its own. Read in the code, not tried |
| 15 | Memory | No stored note was used for this plan: this session's memory had none |
| 16 | The Mac already runs the feed checker | Since 29.0.0 the shared engine starts the feed checker (`MailEngine` → `Feeds.Start`) in the Mac app too, and Get New Mail for all accounts also checks feeds. The Mac has no screen to add a feed, so the list is empty there and nothing is fetched; a settings backup or an accounts copy from Windows could bring feeds over, which the Mac would then fetch with no place to read them. Feeds is row 71, one of the 27 of question 3, and in no batch. Read in the code on 1 Jan 2027, not tried |

## 10. Build notes

How a batch is checked without a Mac, and what cannot be checked that way.

| SrNo. | Check | What it proves | What it cannot prove |
|---|---|---|---|
| 1 | Core tests, `common/tests/Magpie.Core.Tests` (`Release<ver>Tests.cs`) | Every rule and word a batch puts in Core. They run on Linux and Windows | Nothing about a screen |
| 2 | Headless Mac tests, `macOS/Magpie.Mac.Tests` (xunit v3, Avalonia.Headless.XUnit 12.0.4) on a temporary engine (`TestEngine.Ensure`) | A window opens; a view model does the right thing; a menu line exists with its key (`MenuKeyTests.cs`); the list and sidebar fill from Core; since 28.0.0 also that the Mac's text colours can be read on their backgrounds (`ThemeColourTests.cs`) | Anything inside a web view: under `MAGPIE_HEADLESS=1` the real WKWebView is replaced by a placeholder (`HeadlessTests.cs`, `TestApp`). So the reader page and the editor page are never exercised on the Mac side |
| 3 | The `macos` job of `.github/workflows/build.yml` on `macos-latest` | The app compiles with 0 warnings and `macOS/build/build.sh` makes the DMG (blocking) | That the app starts. The tests there are advisory |
| 4 | A cloud session with SDK 10 (the way `CLAUDE.md` describes) | Build and headless tests before the PR | Not done for this plan: no SDK here |

Per batch:

| SrNo. | Batch | Headless tests can check | Only a Mac can check |
|---|---|---|---|
| 0 | First run | — | Everything: that is the batch |
| 1 | Small lines | The suggestion list holds saved contacts and group names; Save Email As… offers Web page; the toast; the download choice is saved; "Forward to group" is in the menu | That the suggestion box looks right; the saved web page opens in Safari |
| 2 | Snooze … | Menu lines and keys; the views list the right emails; an email leaves the Inbox and comes back (clock passed in); the note is raised | The date and time picker; the note on screen |
| 3 | Rules … | The Rules page adds, edits and orders rules; "Delete emails from…" counts match `PastSummary`; the Gatekeeper list; the label and filter in Trash | Drag to reorder with a real pointer; the banner inside the reader page |
| 4 | Reader's cards | The Mac answers `hmopen` with the lines of `HoverMenus`; each line runs; the headers window's rows; the person list | Almost all of what the user sees: the card is drawn in WKWebView, where it opens, how it closes, copy to the clipboard |
| 5 | Contacts | The page lists, searches, saves and deletes on a temporary store; the Groups cards | Google contacts with a real account; the look |
| 6 | Email window | One window per conversation, previous / next, closes when its email goes (rules are Core: `EmailWindow`) | Two web views at once; which window the menu bar acts on; where the window lands on two screens |
| 7 | Sidebar and files | Folding rows from `LabelLayout`; a backup is saved, opened and staged | A real Gmail label tree; the Keychain after a restore; PDF |
| 8 | AI | Settings round-trip; the panel's states with a stand-in provider | Text arriving in the editor's web view; the Keychain prompt for the key |
| 9 | Calendar | Month, week and day lay out from `CalendarLayout`; save and delete on a temporary store | A real Google calendar; reminders on screen |
| 10 | Accounts copy | The card's states; the found dialog's choices | Two real computers and one mailbox |

What every batch's PR carries (as 23.0.0 to 27.0.0 did):

- Words and rules in Core, with tests; a view-model twin in `macOS/Magpie.Mac/ViewModels`; menu lines in `Services/MacMenus.cs`; settings saved at once.
- `CHANGELOG.md` lines, `python common/scripts/release_prep.py apply --date …`, and the Mac column of `docs/FEATURES.md` set to Yes for the rows it finishes (`common/scripts/features_check.py`).
- `macOS/README.md` ("Still Windows only"), the Mac About line, `CLAUDE.md`, and roadmap row 119.
- The sentence "Nobody has run this on a Mac" in the PR, until someone has.

One idea, not tried: the `macos` job could start the built app on the runner and keep a screenshot, as a stand-in for a first look. Public reports say screen capture on GitHub's Mac runners needs a permission nobody can click there (Apple's developer forum, threads 806451 and 808391, about macOS 15 runners; read 26 Dec 2026), so it may not work.
