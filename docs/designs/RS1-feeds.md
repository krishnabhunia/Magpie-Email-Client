# RS1 — Feeds in the sidebar (queue Q66, issue #75)

**Status: built as option A, with answer "a" to question 2 (29.0.0, Windows). Design shown on 26 Dec 2026 (canvas). On 31 Dec 2026 Krishna wrote "Pls proceed with PR #207 and #208" without naming a pick; that was read as the two recommended answers, A and a. Section 9 says what was built and every reading made on the way. Nobody has seen it on a screen yet.**

This is the text version of the canvas, so the build can later be done from the repository without it.

| Item | Value |
|---|---|
| Canvas | [Magpie feeds design (RS1)](https://claude.ai/artifact/S3ALzzMfQtJVcFybvNFh7w), title note "Feeds in the sidebar · RS1 · issue 75" |
| Its four boards | 1 "Option A · a Feeds section in the sidebar (recommended)" · 2 "Options B and C, adding a feed, the menus" · 3 "What a feed item can do, and the rules" · 4 "Connections (CN1) and open points" |
| Queue | Row 66 of `docs/ROADMAP-1.2.0.md` |
| Issue | [#75](https://github.com/krishnabhunia/Magpie-Email-Client/issues/75) — [Q66] RSS feeds in the sidebar |
| Sections 1 to 7 | What the canvas shows. Nothing added, nothing redesigned. |
| Section 8 | My own check against `main` on 26 Dec 2026. None of it is on the canvas. |

Words the user would see are written as they are on the canvas. The feed names in the drawings are made up; the canvas says so.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Where do feeds live in the window? | **A** a Feeds section in the sidebar · **B** Feeds as its own page · **C** one Feeds line, feeds as chips | **A** (the canvas recommends it) |

- The canvas says: "Approved" on its own means A.
- Everything in sections 4 to 6 comes with the pick, whichever it is. The canvas asks you to name any row you want changed, or any "can be queued" line you want in the first build.

### From my own check of `main` (not on the canvas — section 8.3, doubt 1)

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 2 | The Settings row "Count unread feed items on the taskbar icon" (section 5.2, row 5): Magpie shows no count on the taskbar icon today, so the switch has nothing to switch. What should the first build do with it? | a) leave the switch out · b) keep it and let it add feed items to the number in the tray icon's tip ("Magpie — 12 unread") · c) queue a count on the taskbar icon for mail first; feeds join it later | a |

**Answered 31 Dec 2026 (as read, see the status line): question 1 = A, question 2 = a.**

## 2. What was asked

| SrNo. | Where | Words |
|---|---|---|
| 1 | Issue #75, title | [Q66] RSS feeds in the sidebar |
| 2 | Issue #75, text | "Later idea: subscribe to feeds; items read like emails." |
| 3 | Issue #75, status line | "queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 4 | Roadmap, queue row 66 | "RSS feeds in the sidebar: subscribe to feeds; items read like emails" |

The issue has no comments (26 Dec 2026).

How the canvas answers it, in its own words (board 1): "Feeds sit under your accounts. Each feed is a line with its count of unread items. Click one and its items fill the list you already know; click an item and it opens in the reader. Nothing in the mail part moves."

## 3. The options as shown

The canvas says about all three (board 2): "The engine is the same in all three: how feeds are checked, kept and read does not change with the option. Only the place in the window does."

### 3.1 Option A — a Feeds section in the sidebar (recommended)

The drawing is the whole main window: sidebar, list, reader.

The sidebar as drawn:

```
[ New message ]
Inbox                      12
Pinned
Scheduled                   1
v Work                            (an account)
    Sent
    Drafts                  2
v Feeds                    23  +  (the new section)
  [folder] News            14
      M  Morning Brief      9     <- selected
      C  City Weather Desk  5
  [folder] Tech             9
      D  Dotnet Notes       6
      T  The Build Log      3
      Q  Quiet Blog         (!)   <- greyed, amber warning mark in place of a count
  G  Garden Almanac               (in no folder, nothing unread)
```

| SrNo. | Part | What the drawing shows |
|---|---|---|
| 1 | Title bar | Magpie · v29.0.0 · "Feeds · Morning Brief" · the buttons Commands, Calendar, Check for new mail, Settings · the window buttons |
| 2 | Feeds heading | A fold arrow, the word Feeds, the total of unread items (23) and a + button |
| 3 | A folder line | A folder icon, the name, the unread total of its feeds (News 14, Tech 9) |
| 4 | A feed line | A small coloured square with the first letter of the name, the name, the unread count. The selected feed is bold with its count in the accent colour |
| 5 | A feed that fails | Quiet Blog: grey letter and name, an amber warning triangle where the count would be |
| 6 | List, head | "Morning Brief" · "9 unread" · the link "Mark all as read" at the right |
| 7 | List, rows | Three lines each: the title and the time (08:10, 07:30, Yesterday, Mon) · "Morning Brief · News desk" in the accent colour · the first words of the text. Five rows are drawn; unread ones are bold with a blue dot; one read row carries a pin mark before its date |
| 8 | Reader, buttons | Open in browser (the main, filled button) · Share by email · Pin · Mark unread · Remove |
| 9 | Reader, head | The title, then "Morning Brief · News desk · Today, 08:10" |
| 10 | Reader, pictures strip | "Pictures are hidden." with the links "Show pictures" and "Always show for this feed" |
| 11 | Reader, text | Two paragraphs, then the link "Read the full article on morningbrief.example" with an arrow that means it opens outside Magpie |

The three notes under the drawing, word for word:

| SrNo. | Note | Words |
|---|---|---|
| 1 | The section | "Folds like Labels. The + adds a feed. Feeds can sit in folders, one level deep. A feed that could not be read five times in a row gets the amber mark." |
| 2 | The list | "Title where the subject is, the feed and its section where the sender is, the first words below. Unread is bold with a dot. Pinned items are never cleaned up." |
| 3 | The reader | "Shows the text the feed sends, cleaned like an email. Pictures follow your pictures setting. Every link, and the full article, opens in your browser." |

The line under the notes: "The section appears once you add your first feed (Ctrl+K → Add a feed, or Settings → Feeds). Until then the sidebar looks as it does today. The feed names are made up. The version number is only an example."

### 3.2 Option B — Feeds as its own page

| SrNo. | Part | What the drawing shows |
|---|---|---|
| 1 | Title bar | Magpie · v29.0.0 · "Feeds" · the buttons Commands, Calendar, **Feeds** (new, drawn as pressed), Check, Settings |
| 2 | Left column of the page | All feeds 23 · Morning Brief 9 (selected) · Dotnet Notes 6 · + Add a feed |
| 3 | Rest of the page | A list column and a reader column, drawn as grey bars only |

| For / against | Words on the canvas |
|---|---|
| + | The mail sidebar stays exactly as it is. |
| + | Room for many feeds. |
| – | A second list and reader to build and to keep in step with the mail ones. |
| – | Feeds are out of sight until you switch page, so unread items are easy to miss. |

### 3.3 Option C — one Feeds line, feeds as chips

| SrNo. | Part | What the drawing shows |
|---|---|---|
| 1 | Title bar | As today: Commands, Calendar, Check for new mail, Settings. The title reads "Feeds" |
| 2 | Sidebar | New message · Inbox 12 · Pinned · Scheduled 1 · **Feeds 23** (one line with a feed icon, selected) · the account Work with Sent and Drafts 2 |
| 3 | List, head | "Feeds" · "23 unread" · "Mark all as read" |
| 4 | List, chip row | All (selected) · Morning Brief · Dotnet Notes · More |
| 5 | List, rows | The same rows as in option A (two are drawn). No reader is drawn |

| For / against | Words on the canvas |
|---|---|
| + | The smallest change to the sidebar. |
| + | Good for a handful of feeds read as one stream. |
| – | No count per feed. With many feeds the chips do not fit. |
| – | Folders have no natural place. |

### 3.4 The three options side by side

| SrNo. | Point | A · section in the sidebar | B · its own page | C · one line + chips |
|---|---|---|---|---|
| 1 | Where you find feeds | Under your accounts, always in view | Behind a title-bar button and Ctrl+4 | One line among Inbox, Pinned… |
| 2 | With 20 or more feeds | Folders, and the section folds | A list of its own with room to spare | Chips run out of room; a More list |
| 3 | One unread count per feed | Yes | Yes | Only one total |
| 4 | New parts in the window | One sidebar section | A fourth page beside Mail, Calendar, Contacts | One line and a chip row |
| 5 | Size of the build | Medium | Largest: a second list and reader | Smallest |
| 6 | Fits the words of the issue | "in the sidebar" | Not in the sidebar | In the sidebar, as one line |

### 3.5 Adding a feed (the same in every option)

The canvas: "Type the address of a site or of a feed and press Look. Magpie lists the feeds the page offers and shows the newest title of each, so you can see you picked the right one before adding it."

The window as drawn:

| SrNo. | Part | As drawn |
|---|---|---|
| 1 | Title | Add a feed |
| 2 | Box "Web address of the site or of its feed" | https://dotnetnotes.example, with the button **Look** beside it |
| 3 | Strip "This page offers 2 feeds" | Two choices, one can be picked. Picked: "Dotnet Notes — every post", under it "Newest: "What changed in the June update" · 2 days ago". Not picked: "Dotnet Notes — releases only", under it "Newest: "Version 9.2 is out" · 3 weeks ago" |
| 4 | Name | Dotnet Notes |
| 5 | Folder | Tech (a list to choose from) |
| 6 | Check every | 1 hour (a list to choose from) |
| 7 | Keep items for | 30 days (a list to choose from) |
| 8 | Pictures | As in Settings (a list to choose from) |
| 9 | Tell me about new items | No (a list to choose from) |
| 10 | Note at the bottom | "The site can see when Magpie checks it, as it can when you open it in a browser. Magpie keeps no cookies from it and runs none of its scripts." |
| 11 | Buttons | Cancel · **Add feed** (the main button) |

### 3.6 The right-click menus (the same in every option)

A line of dashes is a divider in the menu.

| Right-click a feed | Right-click the Feeds heading | Right-click an item |
|---|---|---|
| Check now | Add a feed… | Open in browser |
| Mark all as read | Add a folder… | Copy link |
| ----- | ----- | Share by email |
| Rename… | Check all now | ----- |
| Move to folder | Mark everything as read | Mark as unread |
| Edit feed… | ----- | Pin |
| Copy feed address | Bring in a list of feeds… | Mark older items as read |
| ----- | Save the list of feeds… | ----- |
| Remove feed… | ----- | Remove |
| | Feeds settings | |

## 4. What a feed item can do

The canvas (board 3): "This part is the same whichever place you pick. It is written for the first build; each "can be queued" line is something I left out to keep that build small."

### 4.1 What you can do with a feed item

| SrNo. | Action | What it does | Key |
|---|---|---|---|
| 1 | Read | Opening an item marks it as read, as opening an email does. | J / K next, previous |
| 2 | Mark read or unread | On one item, on ticked items, on a whole feed or folder (Mark all as read). | U |
| 3 | Pin | Keeps the item at hand and out of the clean-up. Pinned items of all feeds also show under Pinned. | P |
| 4 | Open in browser | Opens the article on its site in your usual browser. Double-click does the same. | B or double-click |
| 5 | Share by email | Opens New message with the title as the subject and the link and first lines as the text. You choose who gets it. | F |
| 6 | Copy link | Puts the article's address on the clipboard. | Right-click |
| 7 | Remove | Takes the item out of Magpie for good. It does not come back at the next check. The article on the site is untouched. | Del |
| 8 | Search | In a feed view the search box looks through feed items (title and text). Elsewhere it searches emails only, as today. | / |

### 4.2 What does not work on a feed item

| SrNo. | Not on a feed item | Why |
|---|---|---|
| 1 | Reply, Reply all | A feed item has no sender to answer. R and A do nothing in a feed view. |
| 2 | Archive, Move, Tags, Snooze | These belong to mail folders on the server. A feed item lives on this PC only; Pin and Remove cover the need. |
| 3 | Rules, Delete emails from… | Rules run on emails as they arrive. Rules for feeds can be queued if you miss them. |
| 4 | AI summary, AI writing | Left out on purpose: sending an article to an AI service needs its own yes from you. Can be queued. |
| 5 | Reading the whole article inside Magpie | Many feeds send only the first lines. Fetching and cleaning the site's own page breaks on many sites, so the first build opens the browser instead. Can be queued. |
| 6 | Sound and video inside Magpie | A file attached to an item (a podcast episode) shows as a link that opens in the browser. |

## 5. The rules for checking and keeping

### 5.1 Checking, keeping, and what the site sees

| SrNo. | Point | Rule |
|---|---|---|
| 1 | Kinds of feed | RSS 2.0, RSS 1.0, Atom and JSON Feed. Web addresses starting with https or http only. |
| 2 | When feeds are checked | At start, after mail. Then each feed at its own pace: 15 minutes, 30 minutes, 1 hour (the default), 3 hours or once a day. F5 checks all. Only while Magpie is open. |
| 3 | Being polite to the site | Magpie asks "anything new since last time?", so an unchanged feed costs the site almost nothing. If the feed names its own slowest pace, Magpie never checks faster than that. |
| 4 | A feed that fails | Offline: skipped, no mark. Five failed checks in a row: the amber mark on its line, the reason on hover, and one check a day until it works again. |
| 5 | How long items are kept | Per feed: 7 days, 30 days (the default), 90 days or always. Pinned items always stay. Other items go quietly once they are older than the limit. A removed item never returns. |
| 6 | Where items live | On this PC, in Magpie's own mail store. Text only; pictures are fetched when shown, never stored. The list of feeds is part of the settings backup; the items are not. |
| 7 | What the site can see | That this PC asked for the feed, and when. No cookies are kept, no scripts run, nothing about you or your mail is sent. Pictures follow Settings → pictures (Ask / Always / Never) and can be set per feed. |
| 8 | Feeds behind a sign-in | Not in the first build. Magpie says: "This feed needs a sign-in. Magpie can only read feeds that are open to everyone." |
| 9 | Counts and alerts | The count beside a feed is its unread items. Feed items are not counted on the taskbar icon and raise no alert, unless you switch on "Tell me about new items" for that feed. |

### 5.2 Settings (a new page, Settings → Feeds)

| SrNo. | Setting | Choices | Starts as |
|---|---|---|---|
| 1 | Show Feeds in the sidebar | On / Off. Switches itself on when you add your first feed. | Off |
| 2 | Check new feeds every | 15 minutes · 30 minutes · 1 hour · 3 hours · Once a day | 1 hour |
| 3 | Keep items for | 7 days · 30 days · 90 days · Always | 30 days |
| 4 | Pictures in feed items | As for emails · Always show · Never show | As for emails |
| 5 | Count unread feed items on the taskbar icon | On / Off | Off |
| 6 | Your feeds | The list with Edit, Remove, and drag to reorder. Add a feed… · Bring in a list of feeds… · Save the list of feeds… | — |

- Found by the Settings search under: feed, feeds, RSS, Atom, news, blog, subscribe.
- "Bring in / Save the list of feeds" reads and writes the OPML file that other feed readers use.

## 6. Connections (CN1) as shown

The canvas (board 4): "Every place a new feature has to be checked against, for option A. The rows are the same for B and C except where the sidebar is named."

### 6.1 The eleven places

| SrNo. | Place | Reached | What happens there, or why not |
|---|---|---|---|
| 1 | New message | Partly | Share by email opens New message with the title as the subject and the link and first lines as the text. New message itself does not change. |
| 2 | Reply | No | A feed item has no sender. The Reply button is not shown for a feed item and R does nothing. |
| 3 | Reply all | No | Same reason as Reply. |
| 4 | Forward | Partly | F on a feed item is Share by email: a new message, not a forward, because there is no email to pass on. |
| 5 | Drafts | Partly | A message started with Share by email is saved as a normal draft. It keeps no tie to the feed item. |
| 6 | The email window | No | Double-click on a feed item opens the article in the browser. The email window is built around a conversation (reply bars, folders); a window for feed items can be queued. |
| 7 | Right-click | Yes | Three menus: on a feed, on the Feeds heading and on an item (section 3.6). All use Magpie's own menu style. |
| 8 | The bar of ticked emails | Yes | In a feed view it shows Mark read · Mark unread · Pin · Open in browser (up to 10) · Remove. Archive, Move, Tags, Snooze and Delete are hidden there. |
| 9 | Ctrl+K | Yes | Add a feed… · Check feeds now · Mark all feed items as read · Feeds settings · Go to feed: one line per feed. |
| 10 | Settings | Yes | A new page, Feeds (section 5.2). In the Settings search, in Apply / change tracking and in the settings backup. |
| 11 | The Mac | No | Not in the first build. The part that reads and keeps feeds goes into the shared code, so the Mac can get the section later. Nobody has run the Mac app yet. |

### 6.2 Other places it touches

| SrNo. | Also touched | Reached | What happens there, or why not |
|---|---|---|---|
| 1 | Pinned (smart list) | Yes | Pinned feed items show there beside pinned emails, with the feed's letter in place of the sender picture. |
| 2 | Inbox and every mail folder | No | Feed items never mix into mail lists or mail counts. |
| 3 | Search | Partly | Searches feed items only while a feed view is open. |
| 4 | Alerts and the taskbar count | Partly | Off unless you switch them on (per feed for alerts, one switch for the count). |
| 5 | Rules, AI, Save as a file, Saved views | No | They stay for emails. Each can be queued. |
| 6 | Accounts copy (other PCs) | No | The list of feeds is not copied to your other PCs in the first build; use Save / Bring in the list. |
| 7 | Calendar, Contacts | No | Nothing to connect. |

### 6.3 "One pick to go ahead" (as written on the canvas)

- Where feeds live: A, B or C. The canvas recommends A, the section in the sidebar. "Approved" on its own means A.
- Everything on the spec board (sections 4 and 5 here) comes with it. Name a row to change, or a "can be queued" line you want in the first build.

### 6.4 "Not verified" (as written on the canvas)

- These are drawings made by hand in the colours of 28.0.0. Nothing is built and nothing was run.
- Magpie has no feed code today. The canvas's author checked that; it also means every rule above is a plan, not a measurement.
- No real feeds were tried yet. Feeds in the wild are often slightly broken, so the build needs a set of real-world samples as tests.
- The single keys B and F are free or fitting in the main window today; whether they reach the window while the cursor is inside an article needs a try on Windows.

### 6.5 "What the build would touch" (as written on the canvas)

- Shared code: a new Feeds part (reading the four kinds of feed, finding the feeds of a page, the checking loop, the clean-up, every word shown), new tables in the mail store, a new settings block.
- Windows: the sidebar section, list rows and reader buttons for items, the Add a feed window, the Settings page, the Ctrl+K lines, two icons.
- Tests: one test file for the release (sample feeds, broken feeds, the keep and clean-up rules, the polite check) and an on-screen check of the section.
- A new feature, so the first number of the version moves. No new outside library is needed.

## 7. Left out of the first build

| SrNo. | Left out | What the first build does instead | "Can be queued" on the canvas | Named in roadmap row 66 |
|---|---|---|---|---|
| 1 | The whole article inside Magpie | Shows the text the feed sends; the full article opens in the browser | Yes | Yes |
| 2 | AI summary and AI writing on feed items | Nothing is sent to an AI service | Yes | Yes |
| 3 | Rules for feeds, Delete emails from… | Rules stay for emails | Yes | Yes |
| 4 | Feeds behind a sign-in | The message "This feed needs a sign-in. Magpie can only read feeds that are open to everyone." | Says only "Not in the first build" | Yes |
| 5 | The Mac | Windows only; the reading and keeping part goes into the shared code | Says "the Mac can get the section later" | Yes |
| 6 | A window of its own for a feed item | Double-click opens the article in the browser | Yes | No |
| 7 | Save as a file and Saved views for feed items | They stay for emails | Yes | No |
| 8 | Sound and video inside Magpie | A link that opens in the browser | Not said | No |
| 9 | The list of feeds on your other PCs (accounts copy) | Save the list of feeds… on one PC, Bring in a list of feeds… on the other | Says only "in the first build" | No |

Not "left out" but by nature (section 4.2): Reply, Reply all, Archive, Move, Tags and Snooze do not apply to a feed item.

---

## 8. Checked against main (26 Dec 2026)

Everything below is my own look at the code of this branch (cut from `main`, release 27.1.0). None of it is on the canvas, and none of it changes the design. Nothing was built or run.

### 8.1 What main has today

| SrNo. | Fact | Where I saw it |
|---|---|---|
| 1 | No feed code at all | A search of `common/src`, `windows/` and `macOS/` for RSS, OPML, syndication and "feed" in the code, XAML and project files finds nothing |
| 2 | The sidebar is three lists under three headings: FOLDERS, then the lines Calendar and Contacts, then ACCOUNTS, then TAGS | `windows/Magpie.App/MainWindow.xaml` (`FoldersOpen` / `AccountsOpen` / `TagsOpen`); filled by `MainViewModel.BuildNav()` into `Smart`, `AccountNodes`, `TagItems` |
| 3 | Every sidebar row is a `NavItem` with a `NavKind`: Inbox, Pinned, Snoozed, SetAside, DeletingSoon, FollowUp, Scheduled, Role, Folder, Tag, Important, Other, SavedView, RemindersDue, LabelContainer, LabelGroup, MoreLabels | `windows/Magpie.App/ViewModels/MainViewModel.cs` |
| 4 | The list and the reader take emails only | `MainViewModel.Threads` holds `ThreadItem`, each around a `ThreadRow` from `MailStore.ListThreads`; `ThreadViewModel.Show(ThreadRow, …)`; `HtmlRenderer.BuildConversation` takes `RenderMessage` (an email row and its body) |
| 5 | The mail store is at schema 11, with one search index for emails | `MailStore.SchemaVersion`; the FTS5 table `messages_fts` (subject, sender, recipients, body) |
| 6 | Three pages: Mail, Calendar, Contacts on Ctrl+1 / 2 / 3. Ctrl+4 and the single key B are not used | `MainViewModel.IsMailView` / `IsCalendarView` / `IsContactsView`; `MainWindow.OnPreviewKeyDown` |

### 8.2 Where the build would hook in

| SrNo. | Part of the design | What it meets on main | Note |
|---|---|---|---|
| 1 | The Feeds section (A) | `MainViewModel.BuildNav()` and the sidebar part of `MainWindow.xaml` | A fourth list beside `Smart`, `AccountNodes`, `TagItems`, and new `NavKind` values for a feed and a feed folder. Open / closed is kept in `SidebarState` (`AppSettings.cs`) for the other sections |
| 2 | "Folds like Labels" | LB1: `Mail/LabelLayout.cs`, `NavKind.LabelGroup` / `LabelContainer`, `NavItem.IsFold`, `Depth` | The same fold can be reused |
| 3 | The count beside a feed | `NavItem.Count` / `SetCounts`, filled by `MainViewModel.RefreshCounts` from the store's mail counts | Feed counts need their own count from the new tables |
| 4 | Items in "the list you already know" | `MainViewModel.Threads` / `ThreadItem` / `ThreadRow` (8.1, row 4) | Two ways are already used for rows that are not server mail: a stand-in row (`ThreadItem.LocalDraftId`, drafts kept on this PC) and a list of its own (`Scheduled` / `ScheduledItem`, `IsScheduledView`) |
| 5 | Items in "the reader" | `ThreadViewModel`, `HtmlRenderer.BuildConversation`, `ReaderShell`, `Views/ReaderHeadView.xaml` | All built around an email (sender, recipients, Details card, reply bars, the user's own toolbar buttons). A feed item needs its own small page and its five fixed buttons |
| 6 | "Cleaned like an email", pictures | `HtmlRenderer.SanitizeBody`; `AppSettings.RemoteImages` (Ask / Always / Never), `TrustedImageSenders` | The cleaning can be shared. See doubts 9 and 16 |
| 7 | Every link opens in the browser | `ThreadViewModel.OnLink` → `Ui.OpenExternal`; the WebView2 handlers in `MainWindow.xaml.cs` | Already how emails work |
| 8 | "In Magpie's own mail store" | `Storage/MailStore*.cs`; later tables were added with `CREATE TABLE IF NOT EXISTS` and no new schema number (`saved_contacts`, `draft_groups`, `trash_from`) | Feed tables can come the same way. Feed search needs an index of its own |
| 9 | The Settings page | `SettingsViewModel.Pages` (13 pages today) and `Index` (the Settings search); `SettingsChanges.Snapshot()` and `SaveCore`; `AppSettings.Normalise()` | A 14th page and a new settings block |
| 10 | Backup and other PCs | `SettingsBackup.Contents.SettingsJson` is the whole settings.json. `AccountsCopy.SharedSettings` is a fixed list: rules, quick replies, templates, tags, Gatekeeper, look, fonts, sender categories | Agrees with the canvas: a list of feeds kept in settings.json is in the backup and is not copied to other PCs. Feed settings must stay out of `Appearance`, which is copied |
| 11 | Checking | `MailEngine.SyncNow()` behind F5 (`SyncAllCommand`); `CalendarService` (every 5 minutes, `Poke`) and `ContactsService` (every 30 minutes, `Poke`) | A Feeds service of the same shape. See doubts 14 and 16 |
| 12 | Ctrl+K | `MainWindow.OpenCommands()` in `MainWindow.Productivity.cs` already adds "Go to …" for every sidebar row that is not a fold | "Go to feed" lines come nearly free if feeds are sidebar rows |
| 13 | Share by email | `ComposeWindow.OpenMailto(mailto, accountId)` already makes a new message from a subject and a text | See doubt 12 |
| 14 | The bar of ticked emails | `MainWindow.xaml`: Restore, Not spam, Delete forever, Archive, Delete, Mark read, Mark unread, Move ▾, Save, Tag ▾, Snooze ▾, Pin, Spam | The canvas hides Archive, Move, Tags, Snooze and Delete in a feed view. Save and Spam are on the bar too and would be hidden as well |
| 15 | Alerts | `App.OnNewMail` → `TrayIcon.ShowBalloon`; `AppSettings.Notifications`, `NotifyPeopleOnly`, `NotificationSound` | See doubt 13 |
| 16 | Menus and icons | Menu templates in `Styles/Controls.xaml`; `Services/Icons.cs` has `folder`, `warn`, `pin`, `unread`, `sync` | No icon for a feed or for Open in browser today. The canvas says "two icons" without naming them |
| 17 | "No new outside library is needed" | `Magpie.Core.csproj` has HtmlSanitizer, which brings an HTML reader (AngleSharp, already used in `HtmlRenderer`); XML and JSON readers are part of .NET | Looks right |
| 18 | Tests | `common/tests/Magpie.Core.Tests/Release<ver>Tests.cs`; on-screen checks in `windows/build/ProductivitySmoke` (for example `AutoDeletedSmoke.cs`); `MailEngine` takes a web handler for tests | Sample feeds can be served without a network |
| 19 | Option B only | Title-bar buttons on the right today: Commands (Ctrl+K), Calendar, Check for new mail (F5), Settings, then "Update to v…" only while there is a newer version. On the left, beside the name: the version number and ⓘ Info (F1). Contacts is a sidebar line, not a title-bar button | A Feeds button and Ctrl+4 fit |

### 8.3 Doubts the canvas does not mention

"My reading" is what I would build if nobody says otherwise. Only doubt 1 needs an answer before a build; it is question 2 in section 1.

| SrNo. | Doubt | What I saw on main | My reading |
|---|---|---|---|
| 1 | **The taskbar count does not exist.** Section 5.2 row 5 and section 6.2 row 4 switch a count on the taskbar icon | No count is drawn on the taskbar icon anywhere in `windows/Magpie.App`. The only number is the tray icon's tip, "Magpie — 12 unread" (`MainViewModel` → `Tray.SetTooltip`) | Needs Krishna: section 1, question 2 |
| 2 | The drawings are in colours that are not on main, and show v29.0.0 | The blue (#3B5BDB) and the grey sidebar (#E8EBF1) are those of pull request #202 (new look, step 1, 28.0.0), open and not merged on 26 Dec 2026. Main has `Brush.Accent` #14606E and `Brush.Sidebar.Background` #EDEBE5 | The build uses the theme's own brushes, whichever look is on main then. The version number is worked out by `release_prep.py`: 28.0.0, or 29.0.0 if #202 is merged first |
| 3 | Where exactly the section goes | The drawing leaves out parts of the real sidebar: the headings FOLDERS, ACCOUNTS and TAGS, the lines Calendar and Contacts, and most smart lists | "Under your accounts" = a fourth heading, FEEDS, after ACCOUNTS and before TAGS, written in capitals like the other three |
| 4 | The narrow sidebar (icons only) is not drawn | In that mode headings and names are hidden and rows are icons with a badge (`MainViewModel.SidebarRail`, the `WideOnly` styles) | Each feed shows its letter square with its unread count as the badge. Feed folders count as open there, as the label folds do today (`ApplyFolderVisibility`) |
| 5 | What a click on a folder (News) shows, and its menu | Option A draws no "all feeds" list (B has All feeds, C has the All chip) and no right-click menu for a folder line | A click on a folder lists the items of its feeds together. Its menu: Mark all as read · Rename… · Remove folder… (its feeds move to the top level). The Feeds heading only folds |
| 6 | Pinned mixes two kinds of row | Main has two lists: "Important (pinned)" (pinned in the Inbox) and "Pinned" (every folder), both read from mail folders only (`QueryFor`, `FlaggedOnly`) | Feed items join "Pinned" only, and its count. When ticked rows mix emails and feed items the bar shows only Mark read · Mark unread · Pin |
| 7 | Double-click and Enter | Today both open the email window, and only while Settings → General → "Open an email in its own window" is on (`OpenInWindowOnDoubleClick`) | Double-click on a feed item always opens the browser, whatever that switch says. Enter does nothing new; B is the key |
| 8 | Does opening an item follow "Mark as read when opened"? | That switch exists for emails (`AppSettings.MarkReadOnOpen`). The drawing shows the open item still bold with its dot | Yes, it follows the switch ("as opening an email does") |
| 9 | Three sets of words for pictures | Emails today: strip "Pictures from the internet are blocked to protect your privacy (3)." with "Load images" and "Always from this sender"; Settings choices "Ask (block by default) / Always load / Never load". The canvas: "Pictures are hidden." / "Show pictures" / "Always show for this feed", and the same choice is called "As in Settings" in Add a feed but "As for emails" on the Settings page | Feed words as drawn, with one name for the choice: "As for emails" in both places. The email strip keeps its words (changing them is another change) |
| 10 | Remove (Del) is for good; nothing says whether it can be undone | A deleted email goes to Trash and can be put back from there (`ThreadViewModel.Delete` → `MailEngine.TrashAsync`). Ticked emails also wait a few seconds with Undo before the action runs (`RowActions.BulkUndoSeconds`, `MainViewModel.UndoBulk`). A feed item has no Trash | Remove waits with Undo as ticked emails do, for one item too; after that the item is gone for good |
| 11 | What comes in when a feed is added, and old items | Not said: how many items arrive on adding a feed, whether they count as unread, and what happens to an item older than "Keep items for" that the site still lists | On adding: the items inside the keep limit, all unread. An item older than the limit is never brought in. An item with no date counts from the day Magpie first saw it |
| 12 | Share by email: from which account, and with no account | `ComposeWindow.OpenMailto` writes from the first account when none is given and does nothing when there is no account | From the first account, changeable in the window as always. With no account the button is off |
| 13 | "Tell me about new items" and the main alert switch | Alerts are tray balloons, off when Settings → Notifications → "New-mail notification" is off, and not shown while the main window is in front | A feed alert obeys the same main switch. One alert per feed and check ("3 new items in Morning Brief"), not one per item |
| 14 | F5 | F5 and the title-bar button are "Check for new mail (F5)". The canvas says "F5 checks all" and names the button "Check" in option B's drawing only | F5 checks mail and feeds everywhere; the button keeps today's words in options A and C |
| 15 | Keys that already mean something | F is Forward, R and A reply, P pins, U marks unread, Del deletes: all go to the email reader's commands and only act when an email is open (`r.HasThread`) | In a feed view the same keys get their feed meaning; Settings → Keyboard shortcuts gets B and the note on F |
| 16 | For the build, no answer needed | a) `MailEngine.Http` is one shared web client made with the default handler, which keeps cookies while Magpie runs and follows redirects; it calls itself "Magpie/1.0". b) `HtmlRenderer.SanitizeBody` blanks every picture whose address does not start with http, cid or data, without counting it as hidden; feeds often use short addresses ("/img/a.png"). c) Feed text is XML from any site | a) Feeds get a web client of their own with cookies off, so the promise "No cookies are kept" holds. b) Short addresses of links and pictures are made whole from the item's own address before cleaning. c) Read with outside definitions off and a size limit; decide whether addresses on the local network are allowed. d) "A removed item never returns" means the store remembers removed items for as long as the feed lists them |

### 8.4 What I could not verify

- Nobody can run the Windows app or the Mac app here. Nothing in this file was seen on screen.
- I read the canvas as its files (the markup of the four boards), not as a picture. Words, order and marks are exact; I did not see how it looks when drawn.
- "Size of the build: Medium" for option A is the canvas's estimate. Section 8.2 rows 4 and 5 are where most of that work sits; I did not measure it.
- No real feed was fetched or read. The four kinds (RSS 2.0, RSS 1.0, Atom, JSON Feed) and the "anything new since last time?" check are plans.
- Whether B and F reach the window while the cursor is inside an article (the canvas's own open point): I found no code on main that passes single keys from the reading page to the window, so this still needs a try on Windows.
- I did not check pull request #202 beyond its two colour values.

---

## 9. As built (29.0.0, option A, answer "a")

### 9.1 How the answer was read

| SrNo. | Point | Value |
|---|---|---|
| 1 | What Krishna wrote | "Pls proceed with PR #207 and #208" (31 Dec 2026). PR #208 was this text version, waiting for the pick |
| 2 | How it was read | Question 1 = **A** (the Feeds section in the sidebar), question 2 = **a** (the taskbar-count switch is left out). Both are the recommended answers; neither was named by him |
| 3 | If that reading is wrong | Say the pick you meant. The reading, keeping and checking part is the same for A, B and C; only where feeds show would change |

### 9.2 Where it is

| SrNo. | Part | Files |
|---|---|---|
| 1 | Reading feeds (RSS 2.0, RSS 1.0, Atom, JSON Feed), every word shown | `common/src/Magpie.Core/Feeds/FeedParser.cs`, `FeedText.cs` |
| 2 | The list of feeds and its folders, the OPML file | `Feeds/FeedBook.cs`, `Settings/FeedSettings.cs` (`AppSettings.Feeds`) |
| 3 | Items on this PC | `Storage/MailStore.Feeds.cs` (`feed_items`, `feed_state`, `feed_items_fts`; made on every start, no schema number change), `Models/Feeds.cs` |
| 4 | Checking: the polite ask, each feed's pace, failures, the clean-up | `Feeds/FeedClient.cs` (its own web client, cookies off), `FeedService.cs` (`MailEngine.Feeds`) |
| 5 | Finding the feeds of a page (Look) | `Feeds/FeedFinder.cs` |
| 6 | The page of an item (no script, pictures only when allowed) | `Feeds/FeedPage.cs` |
| 7 | Windows: sidebar section, list, reader, keys | `MainWindow.xaml` (`FeedsSection`), `MainWindow.Feeds.cs`, `ViewModels/MainViewModel.Feeds.cs`, `Views/FeedListView.xaml`, `Views/FeedReaderView.xaml` |
| 8 | Windows: Add / Edit window, menus, Settings page, Ctrl+K, alerts | `Views/FeedDialog.cs`, `Services/FeedActions.cs`, `ViewModels/SettingsFeeds.cs`, `Views/FeedSettingsView.xaml`, `MainWindow.Productivity.cs`, `App.xaml.cs` (`OnNewFeedItems`) |
| 9 | Tests | `common/tests/Magpie.Core.Tests/Release2900Tests.cs` (24 tests, sample feeds written by hand), on-screen check `windows/build/ProductivitySmoke/FeedsSmoke.cs` (runs on the Windows runner of CI only) |

### 9.3 Readings made while building

Each is what section 8.3 called "my reading", or a point neither the canvas nor section 8.3 settles. Name a row to change it.

| SrNo. | Point | What was built |
|---|---|---|
| 1 | The first feed | The section is hidden until there is a feed (section 5.2 row 1), so the first one is added from Settings → Feeds → Add a feed… or Ctrl+K → Add a feed…. After that the + beside FEEDS is there |
| 2 | Where the section sits | A fourth heading, FEEDS, after ACCOUNTS and before TAGS (8.3 doubt 3) |
| 3 | The sidebar folded to icons | Every feed shows its letter with its unread number as the badge; the feeds of a closed folder and of a folded section show there too, because that sidebar has no heading or arrow to open them with (doubt 4) |
| 4 | A folder line | A click lists the items of its feeds together; its arrow folds it. Its menu: Mark all as read · Rename… · Remove folder… (its feeds move to the top level) (doubt 5) |
| 5 | Pinned | Pinned feed items show under **Pinned** only (not under "Important (pinned)"), as a short group of their own above the pinned emails, and the number on the Pinned line counts them. They are **not mixed in by date** and have no tick boxes there, so the bar of ticked emails never holds both kinds (doubt 6 planned one mixed list) |
| 6 | Double-click, Enter | Double-click always opens the article in the browser. Enter does nothing new (doubt 7) |
| 7 | Opening an item | Follows Settings → General → "Mark as read when opened" (doubt 8) |
| 8 | U | Marks an unread item read and a read item unread |
| 9 | The words for pictures | "Pictures are hidden." · Show pictures · Always show for this feed; the choice is called "As for emails" in both places (doubt 9) |
| 10 | Remove | The item leaves the list at once and the Undo strip offers Undo; Magpie can bring it back for 2 minutes, after that it is gone for good (doubt 10) |
| 11 | What comes in | On adding a feed: the items inside its keep limit, all unread. An item older than the limit never comes in. An item with no date counts from the day Magpie first saw it (doubt 11) |
| 12 | Share by email | From the first account, changeable in the window. With no account the button is off and says why (doubt 12) |
| 13 | Alerts | Only for a feed with "Tell me about new items", only while Settings → Notifications → new-mail notification is on, not while the main window is in front; not while the Feeds section is hidden (a click would have no feed list to open); one alert per feed and check; a click opens that feed (doubt 13) |
| 14 | F5 and "Check now" | F5 checks mail and feeds. A check asked by hand still never beats the pace a feed names for itself, nor a wait a site asked for (doubt 14) |
| 15 | A feed's own pace | Followed up to once a day; a feed that asks for less often than that is still checked once a day |
| 16 | No connection | A round in which Magpie is offline, or in which two or more feeds were tried and none could be reached, is skipped and leaves no mark on any feed |
| 17 | Edit feed | The address cannot be changed there; remove the feed and add it again |
| 18 | "Show Feeds in the sidebar" off | Hides the section and closes an open feed. Feeds are still checked, without alerts, and pinned feed items stay under Pinned |
| 19 | Settings → Feeds and Apply | The four choices wait for Apply. "Your feeds" (add, edit, remove, reorder, bring in) acts at once, as the sidebar's menus do. "Check new feeds every" and "Keep items for" are what a new feed starts with; each feed keeps its own |
| 20 | The taskbar count | Left out (answer "a"): no switch, no count |
| 21 | Settings → Keyboard shortcuts | B, and the feed meaning of F, Delete and F5, are listed (doubt 15) |
| 22 | A long list | A feed's list starts with its newest 500 items (the Pinned group with 100); **Show older items** under the list brings the next page |
| 23 | The search box in a feed view | Searches the open feed or folder. The Pinned and Attachments buttons under the box work on feed items too (`is:pinned`, `has:attachment`, also `is:unread`), with or without words. "Save view…" still saves a view of emails |
| 24 | A feed removed or changed while it is being checked | The answer that was on its way brings nothing back for a removed feed; for a changed one, the feed as it is now decides how long items are kept and whether an alert is wanted |
| 25 | An Atom feed's own base address | A feed that says where its short addresses start (xml:base, on the feed or on one entry) is followed, as long as that start is a web address; a feed whose first tag has a prefix (`<atom:feed>`) is read too |
| 26 | A feed item open under Pinned | While a feed item is open, no mail key (R, A, E, S, L and the rest) acts, and the email reader behind it is closed, so nothing can act on an email that is not on the screen |
| 27 | A very long identifier of an item | Kept as its first part and a fingerprint of all of it (400 characters at most), so two long addresses that begin alike stay two items |
| 28 | A feed view and the email reader | Opening a feed view closes the email reader behind it, and Ctrl+K offers no email action (archive, trash, reply…) in a feed view or while a feed item is open |
| 29 | Feeds that are no longer in the list | At every start Magpie takes out what it kept of feeds that are not in the list any more (their items, pinned ones too). This matters after an older copy of the settings is restored: a feed added after that copy is gone from the list, and its items go with it |
| 30 | An article the site corrects | The open item is shown again when a check brings changed text, address or files for it; otherwise its page stays as it is while the list is read again |
| 31 | The Add a feed window and a page with many feeds | The window never grows past the screen: its fields scroll and Cancel / Add feed stay in view under them |
| 32 | The open item, the Unread switch and a search | The open item stays in an Unread list after opening marked it read only while it is otherwise in the list; a search or filter that does not find it leaves it out |
| 33 | Pictures and the open item | Changing the feed's Pictures choice (Edit feed) or the one in Settings shows the open item again with the new choice |
| 34 | An Atom entry whose content is elsewhere | Content that only points to a file (src="…") or is empty has no text of its own: the entry's summary is its text |
| 35 | Add a feed on a page full of dead feed links | Looking has an end: at most 12 of the page's feed links are asked for, then the six usual places, and all of it within 45 seconds after the page answered. What was found by then is offered; with nothing found in time the window says "Looking for this page's feeds took too long. Try the address of the feed itself." |
| 36 | An Atom text that names where its short addresses start (xml:base) | Pictures and links in that text start from there, not from the item's address. A feed that names no start is read as before |
| 37 | A removed item in a feed that lists more than 500 items | Magpie takes 500 items from one answer but knows every item the answer lists, so a removed item stays removed while the feed lists it anywhere |
| 38 | Esc and Down in the search box of a feed view | They go to the feed's list, as they go to the list of emails elsewhere: Esc clears the search, Down opens the first item found when none is open, and after either J / K move through the items. In Pinned the emails keep both keys; Down goes to the pinned feed items only when the search found no pinned email |

### 9.4 Not verified

- Nobody has run this build. The Windows app cannot be run in the cloud session it was written in; what was checked is the build (0 warnings), the static XAML check, the missing-assembly check, the Core tests and — on the Windows runner of CI — the on-screen check `FeedsSmoke.cs`.
- No real feed was fetched from the internet. The tests read sample feeds written by hand (well-formed and damaged ones). Feeds in the wild are often slightly broken; the first real ones Krishna adds are the real test.
- Whether B, F, J and K reach the window while the cursor is inside the article (the canvas's own open point) is still open: the keys are handled by the main window, and a click inside the article moves the keyboard into the web view. It needs a try on Windows.
- Rows 22 to 38 of 9.3, the rule "no alert while the section is hidden", and that the Add a feed window drops a look when the address is changed, came from the automated review of the first build (31 Dec 2026). The shared-code parts have tests; "Show older items" showing under a list of more than 500 items, an open pinned item staying open in an Unread list, and Esc and Down pressed in the search box of a feed view (row 38: the check asks the view model and the list, it does not press the keys), were not tried on a screen.
- The settings backup holds the list of feeds because the list is part of the settings file; that was not tried on its own.
- No Mac UI. The reading and keeping part is in the shared code.
