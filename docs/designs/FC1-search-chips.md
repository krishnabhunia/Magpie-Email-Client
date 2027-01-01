# FC1 — Search filter chips (queue Q59, issue #68)

**Built in 34.0.0 (1 Jan 2027) with Q59-a, add-on S and U-a — see section 11 for what differs and what nobody has tried on a PC. Design shown 26 Dec 2026. This is the Q59 part of design SW1 of 3 Nov 2026, checked again against `main` (27.1.0) on 26 Dec 2026.**

Canvas: [open the canvas](https://claude.ai/artifact/QuyhfyLz3UdmPFUuxgKFkF) (yours alone until you share it) · the same page as a file: `docs/designs/FC1-search-chips.html` (the same options with pictures). SW1's page: the link is in the comment of 3 Nov 2026 on issue #68.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | **Q59** — where the filters live. SW1's own question, same letters | **a** chips always under the search box · **b** filters as tokens inside the box · **c** chips only while searching | **a** (as on SW1) |
| 2 | **Add-on S** (new since SW1) — with a or c: is the other one a setting? | **+S** yes · no | **+S** — the way your approvals of 6 and 10 Dec 2026 were built: "the recommended option is the default, the other options are settings" (the roadmap's words for them, queue items 106–113) |
| 3 | **U** (new since SW1) — the **Unread** button. It is in Magpie today, SW1's page did not show it, and it works differently from the other buttons | **a** stays where it is and as it is, and also lights when you type `is:unread` · **b** moves into the chip row, works as today · **c** moves into the row and writes `is:unread` like the other chips (SW1's words taken literally) | **a** |

Your answer, in SW1's form: `FC1 approved: Q59-a+S, U-a`

An answer you already gave to SW1 ("Q59-a", "Q59-b" or "Q59-c") still means the same here.

## 2. What was asked

| SrNo. | When | Where | Words |
|---|---|---|---|
| 1 | 7 Oct 2026 | Issue #68, opened under Krishna's account; its text says it was added automatically from that day's chat | "Queue item #59 (no design yet)." · "Chips under the search box: From, To, Has attachment, Date range, Unread, Account." · "Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 2 | 3 Nov 2026 | Comment on #68 | "Design **SW1** shown 3 Nov 2026 (covers #62, #63, #64, #66, #68 in one release) … Status: waiting for Krishna's approval and option picks." |
| 3 | 3 Nov 2026 | SW1's page, part Q59 | "All options: chips for From, To, Has attachment, Date, Unread, Account (plus Pinned, kept from today). A chip writes the same words you could type (`from:anita`, `after:2026-10-04`, the new `account:`), so Save view… keeps working and typing `is:unread` lights the Unread chip. Date offers Today, Last 7 days, Last 30 days, This year and Custom." Options a (recommended), b, c |
| 4 | — | Krishna's own words | None on the issue. The chat of 7 Oct 2026 is not in the repository, and no answer to SW1 is on #68 |

## 3. What Magpie has today

### 3.1 The search box and everything beside it

Read in the code of this branch (`main`, 27.1.0).

| SrNo. | Thing | Where in the code | Since (version, when CHANGELOG.md says) |
|---|---|---|---|
| 1 | Search box: plain words over subject, people and the text of emails on this PC; "exact phrases" | `common/src/Magpie.Core/Storage/SearchQuery.cs` (`Parse`, `FtsExpression`, `ToSql`); `windows/Magpie.App/MainWindow.xaml` `SearchBox` (style `TextBox.Search`, hint "Search  (from:  subject:  has:attachment  is:unread)") | 1.0.0 (27 Sep 2026): "full-text search" |
| 2 | Words `from:` `to:` `subject:` `has:attachment` `is:unread` `is:pinned` (also `is:flagged`, `is:starred`) `before:` `after:` | `SearchQuery.Parse` | 1.0.0 by `docs/FEATURES.md` row 9; all of them are in the oldest commit of this clone (7 Oct 2026) |
| 3 | Words `with:` (from, to or cc) and `file:` (name of an attached file) | `SearchQuery.With`, `SearchQuery.File` | 3.0.0 (30 Sep 2026) |
| 4 | Words `domain:` and `label:` / `tag:` | `SearchQuery.Domain`, `SearchQuery.Labels` | 7.0.0 (8 Oct 2026) |
| 5 | `to:` and `with:` also look in Bcc | `SearchQuery.ToSql` (`bcc_list`) | 19.0.0 (14 Nov 2026) |
| 6 | **Not there:** a word for the account, and a date word that moves with the calendar ("the last 7 days") | `SearchQuery.Parse` has neither | — |
| 7 | Where a search looks. **In the Inbox, any word searches every folder of every account, except Trash and Spam. In every other list it narrows that list only** | `MainViewModel.QueryFor` (`search != null && nav.Kind == NavKind.Inbox ? _e.AllMailFolderIds() : FolderIdsFor(nav)`); `MailEngine.AllMailFolderIds` (synced folders, not Trash, not Spam). The Mac the same: `macOS/Magpie.Mac/ViewModels/MainViewModel.cs` `FolderIdsFor(nav, searching)` | `SearchEverywhere` is named for design HM1 (3.0.0) |
| 8 | Quick button 1: **Unread**, right of the folder name, above the search box. A switch on the list, **not** a search word: it never widens the Inbox to every folder | `MainWindow.xaml` (ToggleButton, style `Button.Chip`, tip "Show unread conversations only"); `MainViewModel.UnreadOnly` → `ListQuery.UnreadOnly` | In the oldest commit of this clone (7 Oct 2026, before 5.0.0). CHANGELOG.md does not say when it came; it names the button once, in 19.0.0 |
| 9 | Quick button 2: **Attachments**, under the search box. Adds `has:attachment` to the box, once. It cannot take the word out again | `MainWindow.xaml` (Tag `has:attachment`); `MainWindow.Productivity.cs` `OnSearchFilter` | 7.0.0 (8 Oct 2026); its style was fixed in 7.0.1 |
| 10 | Quick button 3: **Pinned** — adds `is:pinned` the same way | same | 7.0.0 |
| 11 | Quick button 4: **Save view…** — opens "Save a mail view" with the words in the box | `MainWindow.Productivity.cs` `OnSaveSearch` → `EditWorkspaceView` → `windows/Magpie.App/Views/InboxViewDialog.cs` | 7.0.0 |
| 12 | Grey line under the buttons, always there: "Search on this PC · bodies become searchable as they download" | `MainWindow.xaml` | 7.0.0 |
| 13 | Saved views: a name, the words, one account or all, "Inbox folders only"; up to 32; on this PC. The view's words are joined to what you then type in the box. Opened from Ctrl+K the box is emptied and Unread turned off; a click in the sidebar keeps what the box holds | `MailStore.Productivity.cs` (`inbox_views`, `SaveInboxView`); `MainViewModel.Productivity.cs` (`OpenWorkspaceView`, `SavedViewFolders`); `MainViewModel.QueryFor` (`view.Query + " " + SearchText`) | 7.0.0 |
| 14 | Select ▾ (ticks rows: Unread, Read, Pinned, With attachments, same sender, Older than…) and "Select all N" for a folder or a search | `common/src/Magpie.Core/Mail/Selection.cs`; `MainViewModel.SelectBy`, `AllInView` | 4.0.0 (1 Oct 2026) |
| 15 | Trash: All · Auto-deleted · Deleted by you or elsewhere. A WrapPanel, because three choices are wider than a narrow list | `MainWindow.xaml` `TrashFilterBar`; `ViewModels/MainViewModel.Trash.cs` | 20.0.0 (21 Nov 2026) |
| 16 | "Emails with one address": its own four filters; the box holds `with:address`; typing in the box ends that list; the buttons of rows 8–11 are hidden there | `ViewModels/MainViewModel.Person.cs` (`IsPersonView`, `IsNotPersonView`); `SearchQuery.ForPerson` | 19.0.0 |
| 17 | Ctrl+K: Search mail, Find unread mail, Find attachments, Find pinned mail, Find this sender, Clear search, New inbox view, Save current search, Edit / Remove current saved view. The three "Find … mail" commands already answer to the words "filter chip" | `MainWindow.Productivity.cs` `OpenCommands` | 7.0.0 |
| 18 | Keys: Ctrl+F and / go to the search box; Esc in it empties it and goes to the list; ↓ goes to the list | `MainWindow.xaml.cs` (`OnSearchKey` and the window's key handler) | Ctrl+F and Esc: `docs/PRODUCTIVITY-WORKSPACE.md` (7.0.0) |
| 19 | People to suggest: saved contacts and people seen in mail, best match first | `ContactsService.Suggest` → `ContactSuggest.Rank` (reached as `AppServices.Engine.Contacts.Suggest`) | 9.0.0 (24 Oct 2026) |
| 20 | Chip looks that exist: the toggle chip (today's Unread), the group pills under To in Compose, the tags of the update window | style `Button.Chip` in `Styles/Controls.xaml` (off: `Brush.Control.Background` / `.Border`, `Brush.Text.Secondary`; on: `Brush.Accent.Subtle` / `.Border` / `.Text`); `Views/ComposeWindow.xaml` `GroupChipRow` (`Brush.Accent.Tint`); `Services/VersionHistoryWindow.cs` `Chip` | Unread look: as row 8; 26.0.0 (10 Dec 2026); 22.0.0–26.2.0 |
| 21 | Width of the list: 400 as installed, 300 at the narrowest, 700 at the widest; 14 free at each side | `MainWindow.xaml` `ListColumn` | — |
| 22 | The Mac's search box: the same words, a Clear link, ⌘F. No quick buttons, no Unread switch, no saved views | `macOS/Magpie.Mac/MainWindow.axaml` `SearchBox`; `Services/MacMenus.cs` (Find) | 8.0.0 (10 Oct 2026) |
| 23 | Drafts kept on this PC are listed only while the box is empty — a search does not look at them | `MainViewModel.ReloadList` (`draftsAccount != null && search == null`) | 1.0.1 by `docs/FEATURES.md` row 13 |

### 3.2 What changed since 3 Nov 2026

CHANGELOG.md has 14.0.0 on 3 Nov 2026 (SW1's own pictures say "14.0.0") and 27.1.0 on 25 Dec 2026.

| SrNo. | On `main` since SW1 | Version | For FC1 |
|---|---|---|---|
| 1 | Q53, an email in its own window, was built on its own | 21.0.0 (23 Nov 2026) | **Already done**, not part of this design. The window's Previous / Next follow the list it was opened from — a filtered list too |
| 2 | Q59 itself: no chip was added, there is still no `account:` word, and the three buttons under the box are as they were. `SearchQuery.cs` changed once (19.0.0) | — | **Still to build** |
| 3 | Recipient chips in Compose: chips while a field is not being edited, plain text while it is; each chip keeps its place in the text | 15.0.0 (5 Nov 2026) | **Easier for option b**: the same idea would keep the typed words in sight while you edit. Not reusable as it is — it is part of `ComposeWindow` (`Views/ComposeRecipientChips.cs`) |
| 4 | `to:` and `with:` look in Bcc; the list "Emails with one address" | 19.0.0 (14 Nov 2026) | The To chip covers Bcc. **One more list** where the chips must hide |
| 5 | The Trash filter bar, a WrapPanel | 20.0.0 (21 Nov 2026) | Shows the **width problem is real**. In Trash the chips and that bar must sit together and narrow together |
| 6 | Group pills under To in Compose; tags and filters of the update window | 26.0.0; 22.0.0–27.1.0 | **Easier**: looks to copy, all made from brush keys that both themes have |
| 7 | Save an email as a file: **Save** on the bar of ticked emails, Ctrl+S | 25.0.0 (6 Dec 2026) | Two "Save" near the list now: **Save** (files) and **Save view…** (a view). The words stay different |
| 8 | Drag to reorder | 25.0.0 | Could put the chips in your own order one day. Left out |
| 9 | Add an account by signing in first | 27.0.0 (13 Dec 2026) | A second account is easier to add → the Account chip matters more |
| 10 | Rule CN1 (the connections table). And how the option boards were built after your "Build" of 6 Dec and "All approved" of 10 Dec 2026: "the recommended option is the default, the other options are settings" — the words of `docs/ROADMAP-1.2.0.md` for queue items 106–113, not a rule you wrote down | 6 Dec 2026 | Section 6; add-on S |
| 11 | `docs/FEATURES.md` is built into the app and checked by CI | 18.0.0 (9 Nov 2026) | A row is needed (section 10) |
| 12 | Smoke tests that build the real main window and read its named parts (`PersonListSmoke`, `AutoDeletedSmoke`, `EmailWindowSmoke`) | 19.0.0–21.0.0 | **Easier** to check the chip row on CI |

One thing was already true on 3 Nov 2026 but not on SW1's page. Its table "Already in Magpie today" named "Attachments and Pinned buttons, plus typed from:, is:unread, after:". It left out the **Unread** button and **Save view…**. Unread is why question U exists.

## 4. Options

### 4.1 Q59 — where the filters live (SW1's options, same letters, nothing changed)

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **a** | Chips always under the search box. They take the place of today's Attachments and Pinned buttons; Save view… stays at the end of the row | Always in sight. Grows from the row that is there. Smallest build: the row, the look (`Button.Chip`) and the words exist | One more line of the list at the usual width, two more at the narrowest (section 5, row 14) | **Recommended**, as on SW1 |
| **b** | Filters as tokens inside the box. One **+ Filter ▾** button lists them | Tidiest. No extra row | Biggest build: a new text control (pills and text in one box, Backspace, copy and paste, screen readers). The typed words are hidden — less so if it copies Compose's "chips while not editing" (15.0.0). Today's buttons need a new home | Possible. Not for the first build |
| **c** | The same chips as a, shown only while the search box has the keyboard or holds words | The list keeps its space the rest of the time | The list jumps down when you click into the box. Attachments, Pinned and Save view…, always in sight today, would hide until then | Good as a setting (add-on S), not as the default |

**Add-on S (new since SW1).** a and c differ only in *when* the row shows. So both can live side by side: the one you pick is the default, the other is a setting (section 7). With b there is nothing to switch, and S falls away.

### 4.2 U — the Unread button (new since SW1)

Why it is a question. SW1 said every chip "writes the same words you could type", and that typing `is:unread` lights the Unread chip. Today's Unread button does **not** write a word. In the Inbox that matters: a word searches every folder, the Unread button stays in the Inbox. `docs/PRODUCTIVITY-WORKSPACE.md` says it the same way: "The existing Unread toggle narrows the current view."

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **a** | Unread stays where it is, right of the folder name, and does what it does. New: it also lights when the box holds `is:unread`, and Save view… keeps it | Nothing you use every day changes. One chip fewer in a crowded row. It stays in sight when the row is set to "Only while searching". The place tells the difference: beside the folder name = a switch on this list; under the box = search words | Not in one row with the others, as SW1 drew it | **Recommended** |
| **b** | Unread moves into the row, after Date, and works as today (this list only) | One row, as SW1 drew it | The one chip in the row that writes no word. It hides with the row under "Only while searching". One more chip to wrap | Fine if you want one row |
| **c** | Unread moves into the row and writes `is:unread` — SW1 taken literally | Every chip follows one rule | Pressing Unread in the Inbox would list unread mail from **every** folder: Sent, archived mail and labels too. A change to a button used every day | Not recommended |

### 4.3 Settled without a question — say so if you disagree

| SrNo. | Thing | Choice | Why |
|---|---|---|---|
| 1 | A narrow list | The row wraps onto more lines, like the Trash filter bar and today's buttons | SW1's picture wraps too. No new control. "One line with More ▾" is left out (section 8) |
| 2 | Date presets | They write a word that moves with the calendar (`date:7d`), not a fixed day | A saved view "Last 7 days" would otherwise stay on the day it was made. **Differs from SW1's example** `after:2026-10-04` |
| 3 | Where a search looks | Not changed: every folder from the Inbox, this list anywhere else | Kept as it is today; now said on screen (section 5, row 15) |
| 4 | The words on the chips | "Has attachment" (the issue's and SW1's words) takes the place of today's button name "Attachments" | One name for one thing |

## 5. How it behaves

For the recommended picks: Q59-a+S, U-a.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | The row under the search box holds, in this order: From, To, Has attachment, Date, Account, Pinned, then Save view…. Account shows only with two or more accounts. Today's Attachments and Pinned buttons become the chips Has attachment and Pinned | "From ▾" · "To ▾" · "Has attachment" · "Date ▾" · "Account ▾" · "Pinned" · "Save view…" | `windows/Magpie.App/MainWindow.xaml`: the WrapPanel of today's three buttons becomes `FilterChipRow`; new `ViewModels/MainViewModel.Chips.cs`; every word in new `common/src/Magpie.Core/Storage/SearchChips.cs` |
| 2 | Look: today's Unread button, a little smaller. Off: white with a grey edge. On: teal fill, teal edge, bold | — | New style `Button.FilterChip`, made from `Button.Chip`. Only keys that are in both `Themes/Light.xaml` and `Themes/Dark.xaml`: `Brush.Control.Background` / `.Border` / `.Hover`, `Brush.Text.Secondary`, `Brush.Accent.Subtle` / `.Border` / `.Text` / `.Tint`, `Brush.Warning`, `Brush.Warning.Subtle` |
| 3 | A chip writes its word at the end of the box. Everything else in the box stays as you typed it. Turning the chip off takes out exactly its word | `from:anita.rao@northwind.example` · `to:…` · `has:attachment` · `date:7d` · `account:…` · `is:pinned` | `SearchChips.Set` / `Clear` / `Toggle`, over new `SearchWords.Split` (each word with its place in the text) |
| 4 | Typing the word lights the chip — 0.3 s after you stop, together with the list. Other spellings count too: `has:attachments`, `is:flagged`, `is:starred` | — | `SearchChips.State(…)` from `SearchQuery.Parse`; run from `MainViewModel.OnSearchTextChanged` through the `_searchDebounce` that is there |
| 5 | Has attachment and Pinned: one click on, one click off. No ✕ | "Has attachment" · "Pinned". Tips: "Only emails with a file attached" · "Only pinned emails" | `MainViewModel.Chips.cs` `ToggleChip` |
| 6 | From ▾ and To ▾ open a small box: a field, and up to six people from your contacts and your mail that fit what you type. Before you type, the first line is the sender of the open email. Enter with no line chosen takes the words as typed. A chosen person is written as the address | Box heading "Emails from" / "Emails to (To, Cc or Bcc)". Field hint "Name or address". First line "Anita Rao · sender of the open email". Lit chip "From: Anita Rao ✕" / "To: Sandeep Kulkarni ✕". Tips: "Only emails from one person" · "Only emails to one person (To, Cc or Bcc)" | New `Views/ChipPersonBox.cs` (a Popup, built in code); `AppServices.Engine.Contacts.Suggest(typed, 6)`; `SearchChips.PersonLabel` |
| 7 | Date ▾ opens a menu; the choice in use has a tick | "Any time" · "Today" · "Last 7 days" · "Last 30 days" · "This year" · "Custom…". Lit chip: "Today ✕" · "Last 7 days ✕" · "Last 30 days ✕" · "This year ✕". Tip: "Only emails from a time you choose" | Magpie's menu templates in `Styles/Controls.xaml`; `SearchChips.DateChoices` |
| 8 | The four presets write a word that moves with the calendar. A day starts at midnight on this PC | `date:today` · `date:7d` · `date:30d` · `date:year`. Typed by hand any number works: `date:90d` → "Last 90 days ✕" | `SearchQuery.Parse`: new word `date:`; it sets `After` |
| 9 | Custom… opens a box with two dates. Either may stay empty. The To day is included | Heading "Emails between". "From" · "To". Buttons "Show" · "Cancel". Lit chip: "1 – 15 Dec 2026 ✕" · "Since 1 Dec 2026 ✕" · "Until 15 Dec 2026 ✕". It writes `after:2026-12-01 before:2026-12-16` | New `Views/ChipDateBox.cs` (DatePicker, as in `Views/PickTimeDialog.xaml`); `SearchChips.RangeWords`, `SearchChips.DateLabel` |
| 10 | Account ▾ opens a menu; the choice in use has a tick | "All accounts", then each address with its colour dot. Lit chip: "Account: anita@northwind.example ✕". Tip: "Only one of your accounts". It writes `account:anita@northwind.example` | `SearchQuery`: new word `account:` (`Accounts`; turned into account ids from `MailEngine.Accounts`; `ToSql` → `m.account_id IN (…)`) |
| 11 | A lit From, To, Date or Account chip: click the words to change it, click ✕ to clear it | ✕ tip: "Clear this filter" | `Button.FilterChip` template (two click areas) |
| 12 | Unread stays right of the folder name and works as today. New: it is also lit while the box holds `is:unread`; a click then takes the word out | "Unread". Tip as today: "Show unread conversations only" | `MainViewModel.Chips.cs` `UnreadLit` (`UnreadOnly` or the word) |
| 13 | Clear all, at the end of the row while a chip of the row is lit. It empties the box — the same as Esc in the box | "Clear all". Tip: "Empty the search box (Esc)" | `MainViewModel.ClearSearch` (it exists) |
| 14 | A narrow list: the row wraps. Worked out from the sizes in the styles, **not measured on a PC**: one line from about 560 wide; two lines at 400 (as installed); three lines at 300 with two or more accounts, two lines with one account. Today the three buttons take one line | — | A `WrapPanel`, like `TrashFilterBar` |
| 15 | The grey line under the row shows only while the box holds words, and now says where Magpie is looking. Today it is always there | In the Inbox: "Looking in every folder except Trash and Spam · on this PC · the text of an email is found once it has downloaded". In another list: "Looking in Receipts only · on this PC · …". In a saved view: "Looking in the view Invoices only · on this PC · …" | `SearchChips.ScopeLine`; it takes the place of the fixed TextBlock |
| 16 | Where a search looks does not change. From the Inbox, any word — so any chip of the row — searches every folder of every account except Trash and Spam. In any other list it narrows that list. Unread never widens. The box keeps its words when you click another folder (today's rule), so the chips stay lit | — | `MainViewModel.QueryFor`, not changed |
| 17 | A saved view is open: the chips for the view's own words are lit and locked — a lighter fill, no ✕. The view's account lights Account the same way. Chips you add go into the box and narrow further, as typing does today | Tip: "Part of the view “Invoices”. Edit view… changes it." A click shows one line: "Edit view…" | `SearchChips.State(text, view.Query, view.AccountId, …)`; `MainWindow.EditWorkspaceView(currentView)` (it exists) |
| 18 | Save view… keeps everything that is lit: the box, the open view's own words, and `is:unread` when Unread is on. A lit Account goes into the dialog's own Account field, not into the words. "Inbox folders only" starts unticked when the list was looking in every folder — **today it always starts ticked**, and the saved view then shows fewer emails than the list did | Dialog "Save a mail view": its words do not change | `SearchChips.WordsToSave`; `InboxViewDialog` gets the account and the tick as arguments |
| 19 | Keyboard | Tab from the search box → the row, which is one stop. ← → move along the chips. Space or Enter = a click. Delete or Backspace on a lit chip clears it. Ctrl+Shift+F jumps to the first chip. ↓ in the box still goes to the list | `KeyboardNavigation.TabNavigation="Once"` and `DirectionalNavigation="Cycle"` on `FilterChipRow`; the key handler in `MainWindow.xaml.cs` (today Ctrl+Shift+F does what Ctrl+F does: the check does not look at Shift) |
| 20 | Esc | In an open box or menu: closes it, nothing changes. On a chip: back to the search box. In the search box: empties it — every chip of the row goes off — and goes to the list (today's rule). Esc does not touch Unread (today's rule) | `MainWindow.OnSearchKey` (it exists) |
| 21 | Where the row does not show | "Emails with …" (the list of one address), as today's buttons. Scheduled (a search does nothing there today). Calendar and Contacts (no list of emails) | `IsNotPersonView` (it exists) and `IsScheduledView` |
| 22 | Trash and Spam: the row shows and narrows that folder only. A search from the Inbox never looks there. In Trash the row and the bar All · Auto-deleted · Deleted by you or elsewhere narrow together | — | `QueryFor` (`TrashReason` with `Search`), not changed |
| 23 | Problems are said on the chip | `account:` names no account on this PC → an amber chip "Account: old@example.in ✕", tip "No account with this address on this PC. Nothing is found." Two `from:` words → "From: anita +1 ✕" | `SearchChips.State` (`Problem`) |
| 24 | The setting (add-on S). Set to "Only while searching", the row shows while the search box or a chip has the keyboard, while the box holds words, or while a chip is lit | Section 7 | `Appearance.FilterChips` |
| 25 | Nothing leaves this PC. The chips read the mail store on this PC; the people suggested are contacts already here. No search on the server, no AI | — | — |

### Awkward cases

| SrNo. | Case | What happens |
|---|---|---|
| 1 | Offline | Everything works: it is all on this PC |
| 2 | Several accounts | The Inbox is every account; Account narrows to one. With one account there is no Account chip; a typed `account:` still works |
| 3 | A removed account | Its emails are gone from this PC. An `account:` word that names it finds nothing and the chip turns amber (row 23). A saved view tied to it already says "Removed account (empty until restored)" (`InboxViewDialog`) |
| 4 | Gmail's copies of one email in several folders | Listed and counted once, as today (`MailStore.ListThreads`, when it reads more than one folder). A chip does not change that |
| 5 | Drafts kept on this PC, not uploaded yet | A search does not look at them today: they hide while the box holds words. Not changed. Unread alone does not hide them |
| 6 | Trash and Spam | Row 22 |
| 7 | An email whose text is not on this PC yet | Every chip works on it. Sender, people, the attached-file mark, date, read, pinned and account are known from the first listing. Only plain words in the box need the text |
| 8 | To and Bcc | Bcc is known for emails you sent and where Magpie has fetched it (design RC1). Others match on To and Cc |
| 9 | People · Notifications · Newsletters | The tabs hide while the box holds words, as today with the Attachments button (`MainViewModel.ShowCategories`). They come back when the row is clear. Unread alone keeps them |
| 10 | Follow up and Reminders due | Words narrow them (today). The Unread button has no effect there (today; not changed) |
| 11 | Ticked emails | A chip change keeps the ticks of rows still listed. "All N selected" ends — today's rule for any change of the search |
| 12 | A list left open past midnight | `date:today` moves on at the next refresh of the list, not at the stroke of midnight |
| 13 | A half-typed word (`from:` with nothing after it), or a word inside quotes | Plain words, as today. No chip lights |
| 14 | `is:unread` typed while Unread is on | One lit Unread. A click turns both off |
| 15 | A long name on a chip | Cut with … at 180 wide; the tip has it whole |
| 16 | Words with no chip: `subject:` `with:` `file:` `domain:` `label:` and plain words | They stay in the box, untouched, and work as today |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | A window for writing has no list to filter. Ctrl+F there finds text in the message. The list keeps its chips while you write |
| Reply | No | The same. An email found with the chips is answered like any other |
| Reply all | No | The same |
| Forward | No | The same |
| Drafts | Partly | In the Drafts folder the chips narrow the drafts that are on the server. Drafts kept on this PC hide while the box holds words — today's rule (`MainViewModel.ReloadList`), not changed |
| The email window | Indirectly | No chips in it. Opened from a filtered list, Previous / Next and "2 of 7 in Inbox" follow that list as it was when the window opened (`ThreadWindow.Open` copies `main.Threads`) |
| Right-click on an email | No | The menu acts on the email, not on the list; no line is added. The cards in the reading pane that start a search — "Files from Anita" on a file's card — fill the box as today, and From and Has attachment light |
| The bar of ticked emails | Indirectly | The chips decide what is listed; the bar acts on what is ticked. "Select all 212 in Inbox" reaches every conversation the chips match (`MainViewModel.QueryFor` carries the same words). No new button on the bar |
| Ctrl+K | Yes | Today's Find unread mail, Find attachments, Find pinned mail and Find this sender light the chips. New: Filter by sender…, Filter by recipient…, Filter by date…, Filter by account… (two or more accounts), Go to the filter chips (Ctrl+Shift+F). Clear search turns the row off |
| Settings | Yes, with add-on S | One setting (section 7): in the Settings search, in `Snapshot()` and in `SaveCore` |
| Mac | Words only | The new words `date:` and `account:` work in the Mac's search box: the same Core, and one line that passes the accounts. No chips, no Unread switch and no saved views on the Mac yet. Nobody has run the Mac app |

## 7. Settings it adds

Only with add-on S. Without it: none.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Filter chips under the search box** — "Always" · "Only while searching". Under it: "From, To, Has attachment, Date, Account and Pinned. Unread stays beside the folder name." | General, the first card, under Smart inbox (anchor `RowFilterChips`) | Always (with Q59-c: Only while searching) | filter chips search box from to attachment date account pinned show hide always while searching space list |

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Option b, tokens inside the box (unless you pick it) | A new text control; the biggest part of the work |
| 2 | Chips on the Mac | Its list has no quick buttons, no Unread and no saved views yet. The new words work there |
| 3 | More than one person in From or To through the chip; "from me" | One person covers most uses. Typed words still do the rest |
| 4 | Chips for `subject:`, `with:`, `file:`, `domain:`, `label:` | Not asked. The typed words keep working |
| 5 | Choosing which chips show, or their order (drag to reorder) | Seven fixed chips first |
| 6 | One line with **More ▾** for a narrow list | Needs its own panel. The row wraps instead (section 4.3) |
| 7 | Searching on the mail server | The chips look at this PC, like the box. Only "Emails with one address" asks the server today |
| 8 | Searching drafts kept on this PC | Today's gap, not made by the chips |
| 9 | Numbers on the chips ("Pinned 12") | Extra counting on every keystroke |
| 10 | A right-click line "Filter by this sender" | Ctrl+K has Find this sender |
| 11 | A saved view that remembers "only this folder" | The table of saved views has no place for it |
| 12 | Keeping the chips over a restart | The box is empty at every start today |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | Nobody could run Magpie here (no Windows, no .NET SDK in this session) | The widths in section 5 row 14 are worked out from the numbers in the styles. Where the boxes open, the Tab order and how the row looks in both themes need a look on your PC |
| 2 | Nobody has run the Mac app yet | The Mac line is from reading its code |
| 3 | Three places where this design does not follow SW1's page word for word | (1) Unread: recommended to stay where it is — question U. (2) Date presets write `date:7d`, not a fixed day — section 4.3. (3) A lit Account goes into the saved view's own Account field, not into its words |
| 4 | Two things that change something you have today | The grey line under the buttons shows only while searching (row 15). "Inbox folders only" starts unticked when you save a search that looked everywhere (row 18). Say no to either and it stays as it is |
| 5 | The row costs list space | One line more than today at the usual width, two at the narrowest. The setting "Only while searching" gives it back |
| 6 | Today's gaps the chips do not close | Drafts on this PC are not searched. A search does nothing in Scheduled. Unread has no effect in Follow up. A saved view cannot keep "only this folder" |
| 7 | Dates typed by hand | `before:` means before that day, so the chip shows the day before as the last one. A date typed as 04/10/2026 is read by Windows' own date order, as today. The chips always write year-month-day |
| 8 | Ctrl+Shift+F | Free inside Magpie's main window (read in `MainWindow.xaml.cs`). The email window does nothing on it (`Views/ThreadWindow.cs`), and no line of the Ctrl+K list has it. In a compose window it opens Find, like Ctrl+F, while the cursor is in the text (`EditorPage.cs`) — the chips do not reach there. On the Mac ⇧⌘F is **Forward** (`MacMenus.cs`), so chips there would need another key. Not checked against other programs on your PC that may take it first |
| 9 | Option b | I could not judge the work from a real try. A text box with pills is where WPF is weakest; expect it to take longer than a and c together |
| 10 | The brief for this check said Magpie was at "20.x" on 3 Nov 2026 | CHANGELOG.md and SW1's own pictures say 14.0.0. This design uses 14.0.0 |
| 11 | Outside permissions, costs, licences | None. No new library, no service, nothing to enable at Google or Microsoft |
| 12 | Privacy | Nothing leaves this PC (row 25) |
| 13 | Anything that would make it impossible | Nothing found for a and c. The words and the list query are in one place (`SearchQuery`, `MainViewModel.QueryFor`) |

## 10. Build notes

For after approval. Picks assumed: Q59-a+S, U-a.

| SrNo. | Part | What |
|---|---|---|
| 1 | Core, changed | `Storage/SearchQuery.cs`: word `date:` (`today`, `<n>d`, `year`; `Parse(text, accounts = null, now = null)` so tests can set the day); word `account:` (`Accounts` as typed, `AccountIds` after matching, part of `IsEmpty`; `ToSql` adds `m.account_id IN (…)`; a word that matches no account finds nothing — never everything). Several `account:` words mean any of them |
| 2 | Core, new | `Storage/SearchWords.cs` — the box's text split into words, each with its place, by the rules of `SearchQuery.Tokenize`. `Storage/SearchChips.cs` — `ChipKind`, `ChipState` (lit, label, tip, locked, problem), `State`, `Set`, `Clear`, `Toggle`, `PersonLabel`, `DateChoices`, `DateLabel`, `RangeWords`, `WordsToSave`, `ScopeLine`, `ShowsRow`, and every word on screen |
| 3 | Core, settings | `Settings/AppSettings.cs`: `Appearance.FilterChips` (`FilterChipsMode` Always / WhileSearching), handled in `Normalise()` so an old settings.json loads |
| 4 | Store | No new table, no new column. `inbox_views` is used as it is. `MailStore.SchemaVersion` stays 11 |
| 5 | Windows | `MainWindow.xaml`: `FilterChipRow` in place of the three buttons (names for the smoke test: `ChipFrom`, `ChipTo`, `ChipAttachment`, `ChipDate`, `ChipAccount`, `ChipPinned`, `SaveViewButton`, `ClearChipsLink`, `SearchScopeLine`). `Styles/Magpie.xaml`: `Button.FilterChip`. `ViewModels/MainViewModel.Chips.cs`. `Views/ChipPersonBox.cs`, `Views/ChipDateBox.cs`. `MainWindow.Productivity.cs`: the five new Ctrl+K commands; `OnSearchFilter` goes. `MainWindow.xaml.cs`: Ctrl+Shift+F. `Views/InboxViewDialog.cs`: account and tick as arguments. Every `SearchQuery.Parse` that feeds a list passes the accounts: three places in `ViewModels/MainViewModel.cs` (the list, a saved view, Select all). Settings: `RowFilterChips`, the search `Index`, `Snapshot()` and `SaveCore` |
| 6 | Mac | `macOS/Magpie.Mac/ViewModels/MainViewModel.cs`: pass the accounts to `SearchQuery.Parse`. Nothing else |
| 7 | Tests | One `common/tests/Magpie.Core.Tests/Release<version>Tests.cs`, Core only: each chip's word in and out; text around it kept letter for letter; typed word → lit chip, with the other spellings; `date:` on a set day, over a month end and a year end; range words and their labels, `before:` one day on; `account:` one, several, none, a removed account; a saved view's words and account → locked chips; `WordsToSave` with Unread; `ScopeLine` for Inbox, a folder, a saved view; `ShowsRow` for both settings; old settings.json loads |
| 8 | Windows smoke test | New `windows/build/ProductivitySmoke/FilterChipsSmoke.cs`: builds the main window in light and dark; finds the named chips; clicks Has attachment and reads the box; types `is:pinned` and reads the chip; opens the From box and the Date menu; checks the row at 300, 400 and 700 wide; opens a saved view and reads the locked chips |
| 9 | Checks | `windows/build/xaml_check.py` (0 problems), `--check-refs`, theme parity — no new brush key is needed |
| 10 | Version, by design VB1 | A feature is added → **New → x**. `release_prep.py` works the number out (28.0.0 if nothing else is released first). CHANGELOG.md under `### New`, with `<!-- closes: #68 -->` |
| 11 | `docs/FEATURES.md` row | Area "Search filter chips" — "Chips under the search box for From, To, Has attachment, Date, Account and Pinned. A chip writes the same words you can type, so saved views keep them" — Since: the new version — Windows: Yes — Mac: Not yet |
| 12 | Other docs | `docs/PRODUCTIVITY-WORKSPACE.md`, the lines on the Attachments and Pinned buttons; `docs/ROADMAP-1.2.0.md`, a row for Q59 with this design's id |
| 13 | If you pick Q59-b | A design of its own for the box first: what Backspace, copy and paste and a screen reader do |
| 14 | If you pick U-b or U-c | Unread joins `FilterChipRow` after Date; the button beside the folder name goes. With U-c it writes `is:unread`, and `MainViewModel.UnreadOnly` is no longer set from the list |

## 11. As built (1 Jan 2027, 34.0.0)

Picks: **Q59-a** (a row of chips that write the words you could type), add-on **S** (the setting) and **U-a** (Unread stays beside the folder name).

### Different from the design

| SrNo. | Design | As built | Why |
|---|---|---|---|
| 1 | The Account menu shows each address with its colour dot | The addresses, no dot | Magpie's menu lines take one of its own icons, not a free colour; left for a later step |
| 2 | A locked chip (a saved view's own word) has a lighter fill of its own | The same lit chip, drawn fainter | No new colour was added: the design allowed only colours the theme already has |
| 3 | The ✕ is a second click area in the chip's template | A small ✕ button inside the chip | The same two places to click; less new template code |
| 4 | From ▾ and To ▾: the first line is the sender of the open email | Only From ▾ has that line | The sender of the open email is who it is from; offering them under To would mostly find nothing |
| 5 | A lit chip shows the person's name | The name only when the word is a whole address Magpie knows; otherwise the word as typed | `from:anita` fits many people — naming one of them would be a guess |
| 6 | The Account chip shows with two or more accounts | Also with one account while an `account:` word is in the box | So a word that finds nothing can always be seen and cleared |
| 7 | Chips are hidden in the person list and in Scheduled | Also in a feed's list | The search box searches feed items there; the chips are about emails |

### What was checked, and how

| SrNo. | What | How |
|---|---|---|
| 1 | Every word and rule: a chip's word in and out with the text around it kept, the other spellings, `date:` over a month end and a year end, ranges and their labels, `account:` with one, several and no account, locked chips, what Save view… keeps, the line under the row, the setting | `Release3400Tests.cs` (Core tests) |
| 2 | The row in the real main window: six chips, a click writes the word, typing lights the chip, the ✕, the Date menu's lines and tick, Custom…, the amber Account chip, Unread, Clear all, the Settings row | `FilterChipsSmoke.cs` on the Windows CI runner. The window is built but not shown, nobody clicks with a mouse, the menu is read and not opened, and the Custom… box is replaced |

### Not tried — nobody has seen it on a PC

| SrNo. | What |
|---|---|
| 1 | How the row looks in Light and Dark, and how it wraps in a narrow list pane |
| 2 | The From / To box on screen: where it opens, the list of people, the arrow keys and Enter in it |
| 3 | The Custom… box with its two date fields |
| 4 | The keyboard in the row: Tab in and out, the arrow keys, Delete, Esc, Ctrl+Shift+F |
| 5 | "Only while searching": the row coming and going as the search box gets and loses the keyboard |
| 6 | The Mac: it has no chips; the two new words were not tried there by hand |
