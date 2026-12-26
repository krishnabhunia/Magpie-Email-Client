# DD1 — Deletion dates (queue Q47, issue #55)

**Status: design shown 1 Oct 2026 (a canvas with ten looks). All ten were built as a trial in 5.0.0 (7 Oct 2026) and are still in 27.1.0, under Settings → Appearance → Deletion dates. Waiting for Krishna's pick. This pull request adds this page only — nothing in the program changes.**

- Canvas: https://claude.ai/artifact/WmpjekyAS6NUCsY7M9C8To
- Issue: [#55](https://github.com/krishnabhunia/Magpie-Email-Client/issues/55) — no comments on it (checked 26 Dec 2026)
- Roadmap: `docs/ROADMAP-1.2.0.md`, queue row 47

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | How does DD1 end? | **A** — all ten looks stay as a normal setting, with today's defaults (H1, L1, R1); only the marks of a trial go from Settings · **B** — you pick one look for each place, the other seven leave the program · **C** — all ten stay, but you pick other defaults | **A** — your way since 6 Dec 2026: the recommended look is the default, the others stay as settings |
| 2 | Only for B or C: which look for each place? | Pointing at an email: H1 / H2 / H3 · On the row: L1 / L2 / L3 / L4 · In the reading pane: R1 / R2 / R3 | H1, L1, R1 — today's defaults, the three the canvas marked "recommended". Please try H1 on your PC first (doubt 3 in section 6) |

An answer can be as short as "DD1: A" or "DD1: B — H2, L1, R1".

## 2. What was asked

Krishna, 1 Oct 2026 (issue #55):

> "If any delete operation is found on auto rules then add a row in mouse hover that when this email will get deleted, also in the email panel list that when this email will get deleted, also highlight in the email view panel when this email will get deleted. First suggest me the designs … multiple options."

In the same message: "Don't add double Rules in auto rules for delete operations". The issue records that as a fix built in 4.0.0; the code that merges doubled rules at start is `MailEngine.MergeDuplicateAutoDeleteRules`. It is not part of this pick.

| Date | What happened | Where it is written |
|---|---|---|
| 1 Oct 2026 | Asked. Design DD1 shown as a canvas with ten looks: "Pick one option for each place (for example "DD1: H2, L1, R1"), or mix." | Issue #55, the canvas |
| 7 Oct 2026 | All ten built as a trial in 5.0.0, so that each can be tried | `CHANGELOG.md` "5.0.0 (7 Oct 2026)", roadmap row 47 |
| 23 Nov 2026 | 21.0.0: the banner and the chip moved into the shared head of the reader, so an email's own window shows them. 21.0.1: an open email window follows a change of the look at once | Roadmap (OW1, "Shared head" and "Settings (21.0.1)"), `CHANGELOG.md` 21.0.1 |
| 26 Dec 2026 | The issue still says "design only — waiting for Krishna's approval". The roadmap says "waiting for his pick" | Issue #55, roadmap row 47 |

## 3. The ten looks as built

### 3.1 What you were shown (the canvas, 1 Oct 2026)

The canvas's own words. It marked H1, L1 and R1 "recommended".

| ID | Where | What you see | Good for |
|---|---|---|---|
| H1 | Pointing at a row | Deletion date, days left and the rule in the row's tooltip | Quiet; no new parts |
| H2 | Pointing at a row | A small card with the date, the rule, Keep this one, Change rule, Delete now | Acting from the list |
| H3 | Pointing at a row | The row's tag grows to the full date and rule | Only where a tag is shown |
| L1 | Row | Countdown pill (red < 48 h, amber < 30 days, grey later) | Seeing everything due soon at a glance |
| L2 | Row | Deletion date replaces the arrival date (arrival under it) | No extra line |
| L3 | Row | Red left edge + clock + days left under the date | Strong marking |
| L4 | Row | Small ring showing the share of time left | Visual, compact |
| R1 | Reading pane | Banner with full date and time, rule, Keep / Change rule, countdown bar | Clear, with actions |
| R2 | Reading pane | Chip next to the subject | Small, always in view |
| R3 | Reading pane | Each email of the conversation shows its own time | Conversations with several timers |

### 3.2 What is in the program today (read in the code of this branch, 26 Dec 2026)

All ten are built, and each can be chosen in Settings. This is from reading the code — nothing was run (section 6).

The words below are for one example: an email from alert@magicbricks.com, received 22 Dec 2026, 11:06, rule "after 7 days", looked at on 26 Dec 2026, 10:00. It goes on 29 Dec 2026, 11:06.

| Look | Default today | What it shows | Where in the code |
|---|---|---|---|
| H1 | Yes | The tooltip of the row's date gets three lines: "Received 22 Dec 2026, 11:06", "Deletes on 29 Dec 2026 (in 3 days)", "Rule: alert@magicbricks.com after 7 days" | `DeleteDates.Tooltip` → `ThreadItem.DateTip` (`ViewModels/MainViewModel.cs`); the date's `ToolTip` in `MainWindow.xaml` |
| H2 | | When the mouse rests on the row, a small card opens: "Deletes on 29 Dec 2026 · in 3 days", the rule line, and **Keep this one** · **Change rule** · **Delete now** | `Services/HoverCard.cs`; `MainWindow.OnRowLoaded` / `DeleteCardFor`; `ReaderActions.DeleteCard`; `DeleteDates.CardTitle` |
| H3 | | While the mouse is on the row, the pill reads "Deletes Tue 29 Dec, 11:06 · rule: after 7 days". With L2, L3 or L4 the pill shows only then | `DeleteDates.LongTag` → `ThreadItem.GrowPill` / `DeleteTagLong`; the pill's triggers in `MainWindow.xaml` |
| L1 | Yes | A pill under the preview: a bin and "in 3 days". Red under 48 hours and for every OTP rule, amber under 30 days, grey later | `DeleteDates.Left` → `ThreadItem.ShowPill` / `DeleteTag`; `AutoDelete.Urgency`; `AutoDeleteDialog.TagColours` |
| L2 | | The date's place (top right) shows a bin and "29 Dec" in red; the arrival date moves to the right end of the subject line (tooltip "Arrived") | `DeleteDates.Day` → `ThreadItem.ShowDeleteDay` / `DeleteDay` |
| L3 | | A red strip on the row's left edge, a red clock after the sender, and "3 d" in red at the right end of the subject line | `DeleteDates.Short` → `ThreadItem.ShowEdge` / `DeleteShort` |
| L4 | | A small ring after the sender that empties as the time runs out, with "3 d" beside it, in the pill's colours | `DeleteDates.ShareLeft` / `Start` → `ThreadItem.ShowRing` / `RingGeometry` |
| R1 | Yes | A red banner above the email: "**Deletes on Tuesday 29 Dec 2026, 11:06** · in 3 days", the rule line, **Keep this one**, **Change rule**, and a thin bar of the time left (tooltip "Time left before it moves to Trash") | `ThreadViewModel.RefreshDeleteBar` (`ShowDeleteBanner`, `DeleteBannerDate`, `DeleteBarLeft`); `Views/ReaderHeadView.xaml`; `DeleteDates.BannerDate` |
| R2 | | A chip on the subject line: "Deletes 29 Dec" (or "Deletes tomorrow", "Deletes today 11:06"). Pointing at it, a click, or Enter / Space / the Menu key opens a card with **Keep this one** · **Change rule** | `ThreadViewModel.ShowDeleteChip` / `DeleteChipText`; `DeleteChip` in `Views/ReaderHeadView.xaml`; `ReaderHeadView.DeleteCardFor`; `DeleteDates.Chip` |
| R3 | | Each email of the conversation has "🗑 deletes in 3 days" beside its own date, in the pill's colours; pointing at it shows the full date and the rule. No banner, no chip | `RenderMessage.DeleteNote` / `DeleteUrgency` / `DeleteTip` (`Mail/HtmlRenderer.cs`); `ThreadViewModel.BuildRenderList` / `DeleteState`; `DeleteDates.MessageNote` |

**The setting**

| Thing | As built |
|---|---|
| Where | Settings → Appearance → **DELETION DATES**, the last part of that page (`RowDeleteDates` in `Views/SettingsWindow.xaml`) |
| Its line of help | "How an email with an auto-delete timer shows when it will be deleted. Pick an option for each place, press Apply, and look at an email from a sender with an auto-delete rule." |
| Three lists | "Pointing at an email" · "On the row in the list" · "In the reading pane" |
| Choices, pointing | "H1 · A line in the date's tooltip" · "H2 · A small card with Keep / Change rule / Delete now" · "H3 · The row's tag grows to the full date and rule" |
| Choices, row | "L1 · Countdown pill, coloured by how soon" · "L2 · The date becomes the deletion date" · "L3 · Red edge, clock and days left" · "L4 · A ring that empties" |
| Choices, reading pane | "R1 · Banner with a countdown bar" · "R2 · A chip next to the subject" · "R3 · On each email of the conversation" |
| Where the choices are | `SettingsViewModel.DeleteHoverChoices` / `DeleteListChoices` / `DeleteReaderChoices` |
| Saved as | `Appearance.DeleteDates`, a `DeleteDateLook` with `Hover`, `List`, `Reader` (`Settings/AppSettings.cs`) |
| Defaults | H1, L1, R1. An older settings.json, or a wrong id, gets these too (`DeleteDateLook.Normalise`) |
| Apply | A change lights up Apply (it is in both `SettingsChanges.Snapshot()` and `SaveCore`). The list, the reading pane and open email windows change at once (`MainViewModel`, `ThreadWindow.OnSettingsChanged`) |
| Settings search | "Deletion dates" — "How an email with an auto-delete timer shows when it will be deleted" (`SettingsViewModel.Index`) |

**Other windows and platforms**

| Place | Shows the looks? | Seen in |
|---|---|---|
| An email in its own window (OW1) | R1, R2 with its card, and R3: yes. H1–H3 and L1–L4: no, that window has no list | `Views/ThreadWindow.cs` uses the same `ReaderHeadView` and its own `ThreadViewModel` |
| Mac | No. Nothing under `macOS/` names `DeleteDates`, `DeleteAt` or `DeleteNote`; the Mac reader does not fill `DeleteNote`. Mac Settings → About says auto-delete is "on Windows for now". `docs/FEATURES.md` row 32 says Mac "Not yet" | `macOS/Magpie.Mac/ViewModels/ReaderViewModel.cs` (`BuildRenderList`), `macOS/Magpie.Mac/Views/SettingsWindow.axaml` |

**Tests today**

| Kind | What it covers |
|---|---|
| Core tests | `common/tests/Magpie.Core.Tests/Release500Tests.cs`, 7 tests: the words, the share of time left, the defaults, R3's line on each email |
| Smoke test | `windows/build/ProductivitySmoke/EmailWindowSmoke.cs` checks only that the shared head of the reader has the chip's name (`DeleteChip`). No test puts the ten looks on a screen |

### 3.3 What I found while checking (not on the canvas)

These are my own findings from the code. None has been seen on a real PC.

| SrNo. | Finding | Where in the code |
|---|---|---|
| 1 | Settings never shows the word "trial". What marks the part as a trial is the id before each choice ("H1 · …") and the second sentence of the help line. The word itself is only in a comment in `SettingsWindow.xaml`, in `CLAUDE.md` and in roadmap row 47 | `SettingsViewModel` choice lists; `SettingsWindow.xaml` |
| 2 | H1 lives in the date's place. With **Buttons on email rows** set to "On hover" (the default), the row buttons take that place while the mouse is on the row, and each button has its own tooltip. So the three lines of H1 can show only in the small gaps between the buttons | Styles `RowDate` / `RowBar` in `MainWindow.xaml`; `RowActionsSettings.Mode` |
| 3 | L2 lives in the date's place too. It hides while the mouse is on the row ("On hover") and never shows with the row buttons set to "Always" | Style `RowDate` in `MainWindow.xaml` |
| 4 | Whatever is chosen for "Pointing at an email", the pill, the clock, the days left and the ring have a tooltip of their own: the rule line and "Moves to Trash 29 Dec 2026, 11:06" | `ThreadItem.DeleteTagTip` |
| 5 | H3 together with L2, L3 or L4: every row with a timer keeps an empty line for the pill, so the row does not change height when the mouse arrives | `ThreadItem.HasTagLine`; the pill's `Hidden` trigger in `MainWindow.xaml` |
| 6 | A conversation with several timers: the row, the banner (R1) and the chip (R2) show the earliest date. Only R3 shows each email's own | `MailStore.ListThreads`, `MailStore.DeleteTimers` |
| 7 | A pinned email shows no date anywhere (pinned = kept) | `ThreadItem` (`!row.Flagged`); `MailStore.DeleteTimers` |
| 8 | A paused rule: the date still shows, and only the rule line ends with "(paused)". The email is not deleted while the rule is paused, so the pill can run down to "any moment now" and stay there | `DeleteDates.RuleLine` / `Left`; `MailStore.DueDeletes` leaves paused rules out, `ListThreads` and `DeleteTimers` do not |
| 9 | With R3 the head of the reader has no **Keep this one** / **Change rule**. **Keep this one (no auto-delete)** is then only under Delete ▾ | `ReaderActions.DeleteMenu` |
| 10 | The list of emails with one address (PE1) shows no date on its rows. The reading pane shows it for the email opened from there | `PersonEmailItems` in `ViewModels/MainViewModel.Person.cs` |
| 11 | Against the canvas: H1's middle line is not bold (a plain tooltip), and R2's chip sits at the right end of the subject line, beside the pin, not straight after the last word | `MainWindow.xaml`, `Views/ReaderHeadView.xaml` |
| 12 | Every save of settings.json writes the three ids. So the program cannot tell "never chose" from "chose H1, L1, R1" (this matters for option C) | `AppSettings.Json` |

## 4. Ways to close the issue

Each way is its own pull request after your answer. Each changes the program, so each is a release.

### A — keep all ten as a normal setting (recommended)

| Part | What changes |
|---|---|
| For the user | Nothing moves. Settings → Appearance → Deletion dates keeps its three lists and all ten choices. Defaults stay H1, L1, R1. Nobody's saved choice changes |
| The marks of a trial go | The choices lose their ids: "A line in the date's tooltip", "Countdown pill, coloured by how soon", "Banner with a countdown bar" and so on. The help line becomes "How an email with an auto-delete timer shows when it will be deleted." The ids stay as the saved values in settings.json |
| If you want the ids kept in the names | Say so (they are handy when you tell me a pick). Then only the second sentence of the help line goes |
| Files | `SettingsViewModel` (three choice lists), `SettingsWindow.xaml` (help line, comment), `CHANGELOG.md`, the DD1 row of `CLAUDE.md`, roadmap row 47 |
| Left as it is | Findings 2, 3, 8 and 10 of section 3.3, unless you ask for them |
| Version kind | Changed → y |

### B — one look for each place, the other seven leave

| Part | What changes |
|---|---|
| For the user | The three looks you pick are the only ones. The Deletion dates part of Settings goes. Someone who chose another look gets yours after the update, without being asked |
| What a pick costs | Without R3, a conversation with several timers shows only the earliest date. With R3 alone, the head of the reader has no Keep this one / Change rule. Without H2, there is no Delete now on a card in the list (Delete on the row stays) |
| Files | `AppSettings.cs` (`DeleteDateLook`), `ThreadItem`, the row in `MainWindow.xaml`, `MainWindow.xaml.cs` (the H2 card), `ReaderHeadView.xaml(.cs)`, `ThreadViewModel`, `HtmlRenderer.cs` (R3), `SettingsViewModel`, `SettingsChanges.cs`, `SettingsWindow.xaml`, `ThreadWindow.cs`, `Release500Tests.cs`, `CHANGELOG.md`, `CLAUDE.md`, roadmap row 47 |
| Stays whatever you pick | `Services/HoverCard.cs` — the recipient chips of the compose window use it too (`Views/ComposeRecipientChips.cs`) |
| Going back | A look that left has to be built again |
| Version kind | Changed → y |

### C — all ten stay, other defaults

| Part | What changes |
|---|---|
| For the user | As A (the marks of a trial go, all ten stay), but a new installation starts with the looks you pick |
| The open point | A settings.json saved by 5.0.0 or later already holds "H1", "L1", "R1", chosen or not (finding 12). So either people who already have Magpie keep what they have, or the update moves everyone who has exactly H1 / L1 / R1 — also someone who chose them on purpose. I need your word on which |
| Files | As A, plus `AppSettings.cs` (`DeleteDateLook` defaults and the fallback in `Normalise`, today the first id of each list), the three fields in `SettingsViewModel`, a test for the new defaults |
| Version kind | Changed → y |

## 5. Connections (CN1)

For the looks as built in 27.1.0.

| SrNo. | Place | What happens today | Reason, and where it is in the code |
|---|---|---|---|
| 1 | New message | Nothing | A new email has no timer. The compose window has no code for deletion dates (`Views/Compose*`, `ViewModels/Compose*`) |
| 2 | Reply | Nothing in the compose window. The email you reply to keeps its date in the list and the reading pane | Your reply goes to Sent, and Sent never gets a timer: new mail gets one only when it arrives in the Inbox (`MailEngine.TagArrivals`), and a rule covers the emails already here in every folder except Trash, Spam, Sent and Drafts (`MailEngine.PastFolders`) |
| 3 | Reply all | As Reply | As Reply |
| 4 | Forward | As Reply. The date is not copied into the forwarded text | The forwarded block has From, Date, Subject, To, Cc and the text (`Composer.ForwardBlock`) |
| 5 | Drafts | Nothing | Drafts folders never get a timer (as Sent, row 2); a draft on this PC is a row without a date |
| 6 | The email window | R1, R2 with its card, and R3 show, and follow Settings at once. H1–H3 and L1–L4 are not there | That window has no list. `Views/ThreadWindow.cs`, `Views/ReaderHeadView.xaml` |
| 7 | Right-click on an email | No line about the date itself. Under **Delete emails from…**, **Keep this one (no auto-delete)** shows when the picked conversation has a timer, then **Manage auto-delete rules** — the same in every look | `MainWindow.OnListMenuOpened`, `ReaderActions.DeleteMenu` |
| 8 | The bar of ticked emails | No button about dates, and no "Keep". Ticked rows keep their look. **Pin** on the bar does keep the ticked emails: a pinned email is never auto-deleted and shows no date (finding 7) | DD1 is about one email at a time. In the **Deleting soon** list, **Keep all** takes the timer off all of them (design AD4, `MainWindow.xaml`) |
| 9 | Ctrl+K | No command shows a date or changes the look. "Go to Deleting soon" opens the list of emails due within 7 days; it is there while the sidebar has that line (a rule exists, or something is due) | `MainWindow.Productivity.cs` (one "Go to …" for every line of the sidebar). "Settings" opens Settings, and the search there finds "Deletion dates" |
| 10 | Settings | Settings → Appearance → Deletion dates: three lists, ten choices, Apply | Section 3.2, "The setting" |
| 11 | Mac | Not there | Auto-delete is not on the Mac yet (section 3.2) |

## 6. Doubts

| SrNo. | Doubt |
|---|---|
| 1 | Nobody has seen the ten looks from here. This session has no Windows PC and no .NET SDK: the app was not built or run, and the tests were not run. Sections 3.2 and 3.3 come from reading the code |
| 2 | Only you can say which looks you like, and only after trying each: Settings → Appearance → Deletion dates, with at least one auto-delete rule and an email from that sender. Each look shows as soon as you press Apply |
| 3 | H1, the recommended look for pointing, may be hard to reach with the row buttons on hover (finding 2). If it is, H2 or H3 should be the default for that place — that is way C for one place |
| 4 | L2 and the row buttons do not go together well (finding 3). It matters only if L2 stays or becomes a default |
| 5 | A paused rule still shows a date (finding 8). It looks like a mistake to me, but it is not part of this pick. Say if it should go into the queue |
| 6 | The list of emails with one address shows no dates (finding 10). Say if it should |
| 7 | The looks take their colours from the theme by name (`Brush.Danger`, `Brush.Warning` and their soft backgrounds), and both `Themes/Light.xaml` and `Themes/Dark.xaml` have them. I have seen neither theme on a screen |
| 8 | The issue still says "design only", and `CLAUDE.md` and roadmap row 47 say "trial". This pull request leaves them alone; the one that carries your answer brings them up to date |
