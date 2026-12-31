# MM1 — Mass mail: mail merge from a list (queue Q65, issue #74)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/47XoDsa3biEHLiCgMxEqCh) (yours alone until you share it) · the same page as a file: `docs/designs/MM1-mass-mail.html`

In one line: you write one message, give Magpie a list of people, and each person gets their own email with their own
name and details — sent one by one, slowly, with a hard limit. On screen the feature is called **Mail merge**.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Build it now at all? The issue calls it a "later idea". | **A** build the first build now (Windows) · **B** approve the design now, build it later (it keeps its place in the queue) · **C** not for Magpie (out of the queue, #74 closed) | **B** — it is a big build, the only feature that can get a mail account blocked if it is misused, and nothing else in the queue waits for it. Pick A if you have a real mailing to do. |
| 2 | Where does it start? | **A** New message ▾ → **Mail merge…**: its own window in four steps · **B** inside the normal New message window, with a Mail merge bar · **C** write a normal draft, then Send ▾ → **Send as mail merge…** | **A** — the normal New message window does not change, so an ordinary email can never go out as a merge by mistake, and a merge can never go out as one email with empty fields. |
| 3 | Where do the people come from? | **A** a CSV file only · **B** a file, or cells you copied in Excel / Google Sheets · **C** a file, copied cells, or a group (a saved group or a contacts group) | **C** — people who would use this mostly have the people in a group already; copied cells save the "Save as CSV" step. All three use one reader. |
| 4 | How many, and how fast? (hard limits, not advice) | **A** careful: 200 people in one mail merge · 100 in 24 hours for each account · one email every 15 seconds · **B** middle: 500 · 300 (150 for Outlook.com, Microsoft 365, Yahoo and other mailboxes) · every 6 seconds · **C** wide: 1,000 · 400 on Gmail, 1,000 on Google Workspace and Microsoft 365 work · every 3 seconds | **B** — well under every limit the providers publish for one account, and it leaves room for your ordinary emails on the same day. One exception, a Microsoft 365 organisation that still sends from its `….onmicrosoft.com` address: doubt 19. |
| 5 | The list is bigger than the day's number. Then what? | **A** don't start · **B** send what fits, then wait until you press Continue · **C** send what fits, then continue by itself when the 24 hours are over | **B** as the default; A and C as choices in Settings — nothing leaves days later without you pressing a button. |
| 6 | The copies in Sent: one for each person. Grouped? | **A** leave them as they are; the report lists them and opens any of them · **B** one line in Magpie's Sent for the whole mail merge · **C** a tag on every copy | **A** — the first build stays small, and Sent looks the same in Magpie and in Gmail on the web. B can come later as a setting. |

Answer in one line (the canvas writes it for you, with option cards and small mock-ups): `MM1 approved: 1-B, 2-A, 3-C, 4-B, 5-B, 6-A`

An answer with 1-B starts no build: the design and the picks are settled, and the feature waits its turn in the queue. Only 1-A
starts the build. With 1-C the line is `MM1 rejected: 1-C`.

## 2. What was asked

| SrNo. | Where | Who and when | The words |
|---|---|---|---|
| 1 | Issue #74, title | Opened 7 Oct 2026, automatically, from that day's chat with Krishna (label 1.2.0) | "[Q65] Mass mail (mail merge from a CSV)" |
| 2 | Issue #74, text | Same | "Queue item #65 (no design yet). Later idea: one message to many recipients with per-row fields, sent one by one. Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 3 | Issue #74, comments | — | None (read 26 Dec 2026, and again 31 Dec 2026). |
| 4 | Issue #77 (the workspace plan), text | 7 Oct 2026 | "Remindly synchronization (#72), Exchange/EWS, encryption, mail merge, RSS and chat remain separate future designs." The same issue asks for "grouped templates with variable review" — that part is built (see section 3, lines 1–3). |

Nothing else was said about it. No size, no limit and no screen were asked for; every number below is this design's proposal.

## 3. What Magpie has today

Looked up in the code at 27.1.0, on 26 Dec 2026. Nothing was run. The 41 files that changed up to 28.0.0, where this branch
now stands (the new colours, and two changes to the roadmap), were looked at again on 31 Dec 2026: nothing in them changes
this design — every name, word and number below that rests on one of them is still there; one build note was added
(section 10, line 6). There is **no mail merge of any kind** today: no CSV reader, no "one email per person", no run that
can be stopped and continued.

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | Templates: a name, a category, a subject and a text; kept in settings.json | `AppSettings.Templates` (`QuickTemplate`: `Name`, `Category`, `Subject`, `Body`) in `common/src/Magpie.Core/Settings/AppSettings.cs`; Settings → Templates (`RowTemplates`); the menu in the compose window: `ComposeWindow.BuildTemplatesMenu` | 1.0.0 (templates) · 15.0.0 (subject) · 16.0.0 (categories) |
| 2 | Fields in a template — ten fixed names: `{{first_name}}`, `{{last_name}}`, `{{full_name}}`, `{{recipient_email}}`, `{{sender_name}}`, `{{sender_email}}`, `{{company}}`, `{{subject}}`, `{{date}}`, `{{time}}` (single braces work too). Filled from the **first** address in To and the sending account. A field without a value stays visible. | `ComposeSafety.ExpandQuickTemplate`, `UnresolvedQuickTemplateVariables`, `QuickTemplateVariableHelp` (`Mail/ComposeSafety.cs`); `ComposeTemplates.Expand` (`Mail/ComposeWritingTools.cs`) | 15.0.0 · `{company}` and single braces 16.1.0 |
| 3 | The finished subject and text are shown before a template is inserted | `Views/TemplatePreviewDialog.cs`; `ComposeViewModel.ReviewTemplate` / `InsertReviewedTemplateAsync` (`ViewModels/ComposeWritingTools.cs`) | 16.1.0 |
| 4 | The outbox: every send is built into a finished message and kept in the `outbox` table until the server takes it | `MailEngine.QueueSend` → `MailStore.AddOutbox`; `MailEngine.ProcessOutboxAsync` runs every 2 seconds and sends everything that is due, one after another, with no pause between them | 1.0.0 |
| 5 | Undo send: 0–30 seconds (10 by default); a row with a countdown, Undo and Send now; at most three rows, more fold into "+N more — see Scheduled" | `AppSettings.UndoSendSeconds`; `MailEngine.Recall`, `SendNow`; `UndoToast` in `ViewModels/MainViewModel.cs` | 1.0.0 · rows 1.0.1 · Send now 1.1.2 |
| 6 | Send later and the Scheduled view, with Send now and Cancel & edit on each line | `NavKind.Scheduled`, `ScheduledItem` (`MainViewModel.cs`); the list in `MainWindow.xaml`; `ScheduleTime.ExecutionHelp` ("Magpie must be running and able to reach the mail server…") | 1.0.0 · time zone shown 16.0.0 |
| 7 | A failed send: tried again after 2, 4, 8, 16 and 32 minutes — six tries in all; then "Automatic retries paused. Choose Send now to retry." A tray balloon and a status-bar line say "Couldn't send …" | `OutboxItem.MaximumAutomaticAttempts` = 6, `AutomaticRetryExhausted` (`Models/Mail.cs`); `MailEngine.SendFailed` → `App.xaml.cs`, `StatusBarViewModel`; the words in `ScheduledItem.When` | 1.0.0 · retry limit said 16.0.0 |
| 8 | Queued emails survive closing Magpie; one caught mid-send by a crash is tried again at the next start | the `outbox` table in mail.db; `MailStore.RecoverStuckOutbox` ("Interrupted — will retry") | 1.0.0 |
| 9 | Closing the window keeps Magpie running in the tray (on by default) | `AppSettings.CloseToTray`; `MainWindow.xaml.cs` | 1.0.0 |
| 10 | Building one email: From, To / Cc / Bcc (nobody twice), Reply-To, priority, read receipt, pasted pictures, attachments by path; a `Message-ID` given in the draft is kept | `Composer.Build`, `Draft` (`Mail/Composer.cs`) | 1.0.0 · priority, Reply-To, read receipt 15.0.0 |
| 11 | The signature for new messages; each account's "Replies go to" address; "always ask for a read receipt" | `Composer.SignatureHtml(account, reply: false)`; `ComposeDefaults.ApplyToNew`, `AlwaysReadReceipt` (`Settings/ComposeDefaults.cs`) | 1.2.0 (signatures) · 18.2.0 |
| 12 | The copy in Sent: Gmail and Microsoft keep it themselves; for other accounts Magpie puts it there after the server took the email | `Account.ServerSavesSent`; `AccountSync.AppendToSentAsync`, called in `ProcessOutboxAsync` | 1.0.0 |
| 13 | Sending is one connection for each email; a test can put its own send function in | `Connector.SendAsync`; the `sendMessage` argument of the `MailEngine` constructor | 1.0.0 |
| 14 | Saved recipient groups (the last 20 and the pinned ones) and New message ▾ with their lines | `Settings/RecipientGroupSettings.cs`, `Mail/RecipientGroups.cs`; `GroupActions.FillMenu` (`windows/Magpie.App/Services/GroupActions.cs`); `MainWindow.xaml` `NewMessageMore` / `GroupsMenu` | 24.0.0 · New group… 25.0.0 |
| 15 | Every send to two or more people is remembered as a recent group (one person too, if that setting is on) | `MailEngine.RememberRecipients`, called by `QueueSend`; `RecipientGroups.MinToRemember` | 24.0.0 · 25.0.0 |
| 16 | Contacts with Google's contact groups; first name, last name, company and job title for each saved contact | `Models/Contacts.cs` (`SavedContact.GivenName`, `FamilyName`, `Company`, `Title`, `Groups`); `ContactSuggest.Groups`; Contacts → Groups (`ContactsViewModel.BuildList`) | 9.0.0 |
| 17 | Signing and encrypting (S/MIME, OpenPGP): encryption needs a confirmed key for every To / Cc address, and refuses Bcc | `SecureMail.PrepareOutgoing` in `QueueSend`; `docs/SECURE-MAIL.md` | 16.0.0 |
| 18 | AI writing: a draft, a rewrite, a reply or a forward note — one email at a time, each with its own consent | `Ai/AiService.cs`, `AiFeature`; `ComposeWindow.OpenAiDraft` | 1.0.0 · 13.0.0 |
| 19 | A code-built options window with a second column that updates while you choose (the model for this one) | `Views/SendOptionsWindow.cs` (Send with Magpie, SM3); job folders for temporary files in `SendWith/SendTemp.cs` | 23.0.0 |
| 20 | A second rich-text editor outside the compose window | `Views/SignatureEditorWindow.xaml(.cs)` + `Services/SignatureEditorPage.cs`; the compose editor itself is Core's `Mail/EditorPage.cs` | 2.1.0 (signature window) · 8.0.0 (editor page shared) |
| 21 | Ctrl+K commands; the Settings search index | `MainWindow.Productivity.cs` (the `Add(…)` list); `SettingsViewModel.Index` | 7.0.0 (Ctrl+K) · 1.1.2 (search in Settings) |
| 22 | Removing an account deletes its queued emails from this PC | `MailStore.DeleteAccount` (the `outbox` table is in its list) | not dated in CHANGELOG.md |
| 23 | Magpie already reads the text of an .xlsx file (for attachment previews only) | `Mail/OfficeTextPreview.ReadSpreadsheet` | 15.0.0 |
| 24 | On the Mac: New message, Send, Undo, Send later, groups in New message ▾. No templates, no Scheduled view, no Contacts page, no Ctrl+K | `macOS/Magpie.Mac/` (`MacGroups.FillMenu`, `MacMenus.cs`); `macOS/README.md` "Still Windows only" | 8.0.0 · 24.0.0 |

What this means for the design:

| SrNo. | Finding | Consequence |
|---|---|---|
| 1 | The outbox sends everything that is due at once and tries a failed email again by itself. | A mail merge must **not** put 179 emails in the outbox: there would be no pause between them after Magpie was closed for a while, and a provider that says "limit reached" would be asked again and again. It needs its own run with its own pace. |
| 2 | `QueueSend` remembers every send as a recent group and shows an Undo row. | The run sends without those two steps. |
| 3 | The ten template fields are fixed names taken from the first To address. | The merge needs fields named after the list's columns. The ten names keep working inside a merge. |
| 4 | The send function, `Composer.Build`, the signature, "Replies go to" and the copy in Sent are all reusable as they are. | The new code is the list reader, the fields, the limits, the run and the window. |

## 4. Options

### Question 1 — Build it now?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Build the first build next (Windows), as section 5 describes | A real need is met at once | About the size of Send with Magpie (23.0.0): a list reader, a run with its own tables, a four-step window, limits. Other designs already wait for an answer | Pick it if you have a mailing to send |
| B | Approve the design and the picks now; build later, in its turn | The thinking is done and written down; no build time is spent on a "later idea" | The feature stays missing | **Recommended** |
| C | Not for Magpie: out of the queue, #74 closed | Magpie stays a personal mail app; no way to misuse it | A teacher, a club or a small shop has to use another tool for 50 personal emails | Only if you do not want it at all |

### Question 2 — Where it starts

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | New message ▾ → **Mail merge…** opens its own window: **1 People → 2 Message → 3 Check → 4 Send** | The normal compose window is untouched. One place for the whole path. The Check step cannot be skipped | A second place to write text (the same editor page, with fewer buttons) | **Recommended** |
| B | The normal New message window gets a **Mail merge** bar (file, Insert field ▾, Preview); To / Cc / Bcc are replaced by "each person in the list"; Send becomes "Send mail merge…" | Every compose tool is there (formatting, pictures, draft history) | The compose window is already Magpie's biggest; AI writing, groups, cloud files, signing, Send later, Send & Archive and saving as a draft would each need an "off in a merge" rule. A wrong click on Send is one email with `{{First name}}` in it | Not recommended |
| C | Write a normal draft with fields typed by hand, then Send ▾ → **Send as mail merge…** opens a small window: file, check, send | Smallest build | The fields are typed before the list is known; no Insert field; a mistake shows only at the end; To must be left empty by the user | Possible later as a second way in |

### Question 3 — Where the people come from

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | A CSV file only | Smallest | Excel users must find "Save As → CSV UTF-8" first; people in a Magpie group must be typed into a file by hand | Works, but awkward |
| B | A file, or **Copied cells**: copy the cells in Excel or Google Sheets, press Paste | No file to save; the same reader (copied cells are text with tabs) | One more button | Good |
| C | B plus **A group**: a saved group (pinned or recent) or a contacts group. Fields: Name, First name, Last name, Email — and Company and Job title for saved contacts | No list to prepare at all for the common case "each parent of class 5B gets their own email" | Two small readers more; a group has no extra columns (no invoice number) | **Recommended** |

### Question 4 — How many, and how fast

What the mail providers say (read 26 Dec 2026; they say these numbers can change without notice):

| SrNo. | Account | The provider's own limit | When it is passed | Source |
|---|---|---|---|---|
| 1 | Gmail (@gmail.com) | 500 emails in a day; 500 recipients in one email | "You have reached a limit for sending mail"; sending works again within 1 to 24 hours | Gmail Help, "Limits for sending & getting mail" — https://support.google.com/mail/answer/22839 |
| 2 | Google Workspace | 2,000 emails a day for each user (500 on a trial); 1,500 a day by Google's own mail merge; 3,000 recipients outside the organisation a day; 100 recipients in one email sent through SMTP | "You reached a Gmail sending limit"; no sending for up to 24 hours (a rolling 24 hours, not a calendar day); an account that passes its limits "might be suspended" | "Gmail sending limits in Google Workspace" — https://knowledge.workspace.google.com/admin/gmail/gmail-sending-limits-in-google-workspace |
| 3 | Outlook.com, Hotmail, Live | Published only for Microsoft 365 subscribers: 5,000 recipients a day, 500 in one email, 1,000 a day to people you have not written to before. "Lower" for everyone else, and a "low sending quota" for new accounts — no number | Not said on the page | Microsoft Support, "Sending limits in Outlook.com" — https://support.microsoft.com/en-us/outlook/sending-limits-in-outlook-com |
| 4 | Microsoft 365 (work or school) | For one account: 10,000 recipients in 24 hours; 30 emails a minute through SMTP. For the whole organisation together: a ceiling for recipients outside it in 24 hours that depends on its licences (5,000 on a trial), and only 100 outside recipients in 24 hours for email sent from its `….onmicrosoft.com` address | Over 30 a minute the email is refused and must be sent again; over 10,000 nothing can be sent until the count of the last 24 hours drops; over the 100, emails to outside people come back refused ("550 5.7.236"). Microsoft adds: for bulk email "use third-party providers that specialize in these services" | Microsoft Learn, "Exchange Online limits" — https://learn.microsoft.com/en-us/office365/servicedescriptions/exchange-online-service-description/exchange-online-limits |
| 5 | iCloud | 1,000 emails a day, 1,000 recipients a day, 500 in one email | Not said on the page | Apple Support, "Mailbox size and message sending limits in iCloud" — https://support.apple.com/en-us/102198 |
| 6 | Yahoo and other mailboxes | Not published | — | — |

The rules for large senders (they are about what arrives, not about what one account may send):

| SrNo. | Rule | Gmail | Yahoo | What it means for Magpie |
|---|---|---|---|---|
| 1 | Who is a large ("bulk") sender | More than 5,000 emails a day to personal Gmail addresses (the FAQ: "close to 5,000 messages or more" in 24 hours), counted for the whole sending domain; a sender who reached it once stays a large sender | No number given | With option B Magpie sends at most 300 in 24 hours from one account — far below |
| 2 | Proof of the sender (SPF, DKIM, DMARC) | SPF or DKIM for everyone; SPF, DKIM and DMARC for large senders | The same | Set by the mail provider or the domain's owner, not by a mail app. Gmail, Outlook.com, Yahoo and iCloud addresses have it. Magpie cannot check or repair it for an own domain |
| 3 | One-click unsubscribe (RFC 8058) in advertising and subscription emails | Required from large senders, with a visible unsubscribe link in the text | Required from large senders; an unsubscribe must be honoured within 2 days | It needs a web address that answers by itself. A desktop mail app has none, so **Magpie cannot offer it** — one more reason to stay small |
| 4 | Spam complaints | Keep below 0.1 %; never reach 0.3 % | Keep below 0.3 % | Magpie cannot see complaints |
| 5 | What happens otherwise | The email "might be marked as spam or rejected" | — | — |

Sources: Gmail Help, "Email sender guidelines" — https://support.google.com/a/answer/81126 and "Email sender guidelines FAQ"
— https://support.google.com/a/answer/14229414 ; Yahoo Sender Hub, "Sender Best Practices" —
https://senders.yahooinc.com/best-practices/ .

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Careful: 200 people in one mail merge · 100 in 24 hours for each account · one email every 15 seconds (100 emails take 25 minutes) | Hardest to misuse | A club of 250 needs three days | Too tight for honest use |
| B | Middle: 500 people in one mail merge · in 24 hours 300 from an account signed in with Google (Gmail, Google Workspace) or an iCloud account, and 150 from every other account (Outlook.com, Microsoft 365, Yahoo, other mailboxes) · one every 6 seconds (100 emails take 10 minutes) | 60 % of Gmail's 500, so 200 ordinary emails still fit in the same day; 10 a minute is a third of Microsoft's 30 | A Microsoft 365 work account could do far more | **Recommended** |
| C | Wide: 1,000 people · 400 on Gmail, 1,000 on Google Workspace and Microsoft 365 work, 150 elsewhere · one every 3 seconds | Big lists in one day | Magpie cannot tell a Workspace trial (500 a day) from a paid one, nor a new Outlook.com account from an old one; a wrong guess blocks the user's ordinary email for a day | Not recommended |

In every option the numbers are **hard**: Settings can lower the day's number and slow the pace, never raise them.

### Question 5 — The list is bigger than the day's number

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Don't start: "420 emails, but 300 can go in the next 24 hours. Take people out, or split the list." | Simplest; nothing waits | The user cuts files by hand | A choice in Settings |
| B | Send what fits (300), then the run **waits for you**: "120 are left. They can go from Sun 27 Dec, 10:42. Press Continue then." | Large lists work without cutting files; nothing leaves later unless you press a button | You must come back | **Recommended, the default** |
| C | Send what fits, then **continue by itself** when the 24 hours are over (if Magpie is running; after a restart it asks first) | Least work | An email written on Saturday can leave on Monday without anyone looking — "the meeting is tomorrow" is then wrong | A choice in Settings |

### Question 6 — The copies in Sent

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | As they are: one ordinary sent email for each person. The report of the mail merge lists them and opens any of them | Nothing new in the list code; Sent is the same in Magpie, on the phone and in Gmail on the web | 179 lines with the same subject in Sent | **Recommended** |
| B | One line in Magpie's Sent: "Mail merge · December invoices · 179 emails"; it opens the report | A tidy Sent | Only Magpie on this PC shows it that way; the list code (`MailStore.ListThreads`) gets a new kind of line; searching for one person's copy needs a rule | Later, as a setting |
| C | A tag on every copy, named after the mail merge | Uses the tag views Magpie has | A new tag in the sidebar for every mail merge; the tag can only be put on once the copy has arrived in Sent | Not recommended |

## 5. How it behaves

For the recommended picks: 2-A (own window), 3-C (file, copied cells, group), 4-B (500 · 300 / 150 · 6 seconds), 5-B (wait for
Continue), 6-A (Sent as it is). Example: Northwind Travel sends December invoices to 186 customers.
In the last column, **proposed** (not in the code today): everything in a folder `MailMerge/`, every name with `Merge` in it, `ListReader`, `PeopleList`, `RowState`, the tables `merge_runs` / `merge_rows` and the icon `mailmerge`. Every other name there is in the code of this branch today.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | The way in: a line under New message ▾, below Manage groups…, after a line. Also Ctrl+K. | **Mail merge…** — tip: "One email for each person in a list, each with their own name and details" | `MainWindow.OnGroupsMenuOpened` adds it after `GroupActions.FillMenu`; new `Services/MailMergeActions.cs`; icon `mailmerge` in `Icons.All` |
| 2 | A window of its own, 900 wide, with four steps at the top. Back and Next move between them; a step that is not ready keeps Next off and says why. | Title "Mail merge — Magpie"; steps **1 People · 2 Message · 3 Check · 4 Send**; buttons **Back**, **Next**, **Cancel** | new `Views/MailMergeWindow.xaml(.cs)`, `ViewModels/MailMergeViewModel.cs` |
| 3 | Step 1: the account the emails go from (accounts that are switched on). One account for one mail merge. | **From** | `MailEngine.Accounts` |
| 4 | Step 1: three places the people can come from. | **People from**: **A file** · **Copied cells** · **A group** | `MailMerge/MergePeople.cs` |
| 5 | A file: .csv, .tsv or .txt, chosen or dropped on the window. Up to 5 MB. Read on this PC; never uploaded, never attached. | **Choose a file…** — "One line for each person, the column names on the first line. In Excel: File → Save As → CSV UTF-8." | new `MailMerge/ListReader.cs` (`Read`) |
| 6 | The separator is found by itself (comma, semicolon or tab — the one that gives the same number of columns on the first lines) and can be changed. Values in "quotes" may hold the separator and line breaks; "" is a quote. | **Separated by**: Comma · Semicolon · Tab | `ListReader.DetectSeparator`, `Parse` |
| 7 | The letters are read as UTF-8 (with or without its mark) or UTF-16 with its mark; a file that is not valid UTF-8 is read as Windows (Western). The choice is shown and can be changed. | **Read as**: UTF-8 · Windows (Western) · UTF-16 — "Names look wrong? Try another one." | `ListReader.DetectEncoding` |
| 8 | Excel files are not read in the first build. | "This is an Excel file. In Excel choose File → Save As → CSV UTF-8, or copy the cells and use Copied cells." | `ListReader.Problem` |
| 9 | Copied cells: the clipboard's text goes through the same reader. | **Paste** — "Copy the cells in Excel or Google Sheets, with the line of column names, then press Paste." | `ListReader.FromText` |
| 10 | A group: pinned groups, recent groups, then contacts groups. Its people become lines with Name, First name, Last name and Email; saved contacts add Company and Job title. A saved group's To, Cc and Bcc people all become ordinary lines. | **Group ▾** with the headings **Pinned groups**, **Recent**, **Contacts groups** | `MergePeople.FromGroup` (uses `RecipientGroups.Pinned` / `Recent`), `MergePeople.FromContacts` (uses `ContactSuggest.Groups`) |
| 11 | The first line gives the column names (a tick, on). The first five lines are shown as a table. | **The first line has the column names** | `PeopleList.Columns`, `Rows` |
| 12 | The address column is picked by itself: a column called Email, E-mail, Mail or Address, else the first column where most values are addresses. A name column is optional (it puts "Anita Rao" in front of the address in To). | **Address column** · **Name column** — "(none)" | `MergePeople.GuessAddressColumn`, `GuessNameColumn` |
| 13 | More than 500 lines of people: refused here. | "This list has 1,240 people. One mail merge takes 500 at most. Split the list, or use a mailing-list service for a list this size." | `MergeLimits.PerRun` |
| 14 | Under the table: how many people, and how many emails the chosen account may still send by mail merge. | "186 people in this list." · "hello@northwind.example can send 300 more by mail merge in the next 24 hours." | `MergeLimits.Allowance(account, sentTimes, now)` |
| 15 | One line that is always there. | "Mail merge is for people who expect your email. Emails to people who did not ask for them get mail accounts blocked." | `MergeText.Notice` |
| 16 | Step 2: the subject and the text. The same editor page as New message, with fewer buttons: bold, italic, underline, lists, link, picture. No AI panel, no group chips, no cloud files, no signing. | **Subject** · **Insert field ▾** · **Start from a template ▾** | Core `Mail/EditorPage.cs` hosted in `MailMergeWindow` (as `ComposeWindow` and `SignatureEditorWindow` host theirs) |
| 17 | A field is the column's name in double braces, written as plain text. Insert field ▾ lists the columns, then "Your name", "Your email address", "Today's date". Capital letters and spaces around the name do not matter. | `{{First name}}` | new `MailMerge/MergeFields.cs` (`Find`, `Fill`) |
| 18 | A field can carry words for an empty value. | `{{First name\|there}}` — tip: "If a person has no first name, “there” is used." | `MergeFields.Fallback` |
| 19 | The ten template names of today keep working: `{{first_name}}`, `{{full_name}}`, `{{recipient_email}}` come from the name and address columns; `{{sender_name}}`, `{{sender_email}}`, `{{company}}`, `{{date}}`, `{{time}}` from the account. A column with the same name wins. Start from a template ▾ turns a template's single braces into double ones. | "This replaces the subject and the text. Continue?" (only when something is written already) | `MergeFields.BuiltIn`; `ComposeSafety.ExpandQuickTemplate` stays as it is |
| 20 | A value is always put in as plain text: `<b>` in a cell arrives as those three characters, never as bold. In the subject, line breaks become spaces. | — | `MergeFields.Fill(…, html: true)` |
| 21 | The account's signature for new messages is added below the text (a tick, on when the account has one). The account's "Replies go to" address is used. A read receipt is never asked for, whatever Settings → Writing emails says. | **Add my signature** | `Composer.SignatureHtml(account, reply: false)`; `ComposeDefaults.ApplyToNew` for Reply-To only |
| 22 | Attachments: the same files for everyone. The total to upload is shown. Over the account's size limit for one email: Next stays off. | **Attach files…** — "The same files go to everyone." — "2.1 MB × 179 emails = 376 MB to send." | `ComposeSafety.SuggestedOutgoingLimitBytes`; files copied to a folder of the run at Start (new `MergeTemp`, like `SendWith/SendTemp.cs`) |
| 23 | Step 3: every line of the list on the left with its state; on the right the finished email of the chosen line — To, subject, text, attachments — exactly as it will be sent. Arrows and ↑ ↓ move through them. | Chips **All 186** · **Ready 179** · **Problems 7** — heading "Email 3 of 186 — exactly as it will be sent" | `MergePeople.Check` → `RowState`; `MergeFields.Fill` |
| 24 | The states of a line. | **Ready** · **No address** · **Not an email address** · **Same address as line 14** · **No value for First name** | `RowState` |
| 25 | Lines without a usable address are always left out. Of the same address twice, only the first line is sent (Settings can change that, for one invoice per line). | "Left out" | `MailMergeSettings.SameAddress`; `Composer.InvalidAddresses` for the address check |
| 26 | A line with an empty value for a field that has no words for it: left out, unless you choose otherwise here. | **People with a missing value**: **Leave them out** (default) · **Send anyway, with nothing in that place** | `MailMergeViewModel.MissingChoice` |
| 27 | A field that is no column, or a field that is partly bold or coloured (so it cannot be found): Next stays off. After filling, no `{{…}}` may be left in any email. | "{{Frist name}} is not a column in your list. Go back and correct it." · "A field is partly formatted, so Magpie cannot fill it: {{First name}}. Type it again." | `MergeFields.Unknown`, `MergeFields.LeftOver` |
| 28 | A test: the email that is shown goes to your own address, at once, as an ordinary email. It does not count for the day's number. | **Send a test to me** → "Test sent to hello@northwind.example. Look at it in your inbox." — the subject starts with "[Test] " | `MailEngine.QueueSend` with `sendAt` = now |
| 29 | Step 4: a name for the mail merge and the plain sum. | **Name of this mail merge** (starts as the subject and the date) — "179 emails from hello@northwind.example, one every 6 seconds — about 18 minutes." — "7 people are left out (see Check)." — "Magpie has to stay open and online while it sends. Closing its window to the tray is fine." | `MergePlan.Build`, `MergeText` |
| 30 | More emails than the account may send now (pick 5-B): the split is said before anything starts. | "300 can go now. The other 120 wait: they can go from Sun 27 Dec, 10:42, when you press Continue." | `MergePlan.Now`, `Waiting`, `MergeLimits.NextFree` |
| 31 | The button says the number. Then a countdown of the Undo send seconds (10 by default; none when that setting is 0). | **Send 179 emails** → "Starting in 10 seconds…" **Cancel** | `AppSettings.UndoSendSeconds` |
| 32 | Sending: one email at a time. Each is built when its turn comes, sent through the send function every email uses, then the pause. To holds that one person only; nobody sees another address. | "41 of 179 sent · 0 failed · about 14 minutes left" — a line shows **Waiting**, **Sending…**, **Sent 10:42**, **Failed — (the server's words)** or **Left out — (the reason)** | new `MailEngine.MailMerge.cs` (`MergeRunner`): `Composer.Build` → the engine's send function (`Connector.SendAsync`) |
| 33 | After the server took an email: the copy in Sent as for any email (line 12 of section 3), the person counts as someone you wrote to. Not done: no Undo row, no recent group, no reminder. | — | the "after it is sent" part of `ProcessOutboxAsync` (the copy in Sent, `SyncNow`), moved into one method both use; `MailStore.TouchContacts(…, sentTo: true)` — today `QueueSend` calls it when an email is queued, so the run calls it itself after each send; no `RememberRecipients` |
| 34 | Stop works at once, between two emails. What is sent stays sent. Continue goes on with the next waiting line. | **Stop** → "Stopped. 41 sent, 138 not sent." **Continue** | `MergeRunner.Stop`, `Continue` |
| 35 | Closing the window does not stop it. The run shows in the status bar and as a card at the top of Scheduled. | "Keeps sending. You find it under Scheduled and in the status bar." — status bar: "Mail merge: 41 of 179 sent" **Stop** · **Open** — card: "Mail merge · December invoices — 41 of 179 sent" **Open** · **Stop** / **Continue** | `StatusBarViewModel`; `MainViewModel` (the `NavKind.Scheduled` branch of `ReloadList`) + `MainWindow.xaml` |
| 36 | No connection, or the server does not answer: the line goes back to Waiting and the run pauses. Nothing is tried again by itself. | "Paused — Magpie cannot reach the mail server. Press Continue when you are online." | `MergeRunner` (connection errors: the kinds `Connector.Friendly` already tells apart) |
| 37 | The server refuses one email (a wrong address, for example): that line is Failed with the server's words, the run goes on. | "Failed — The server refused the message: …" | `Connector.Friendly` |
| 38 | Three refusals in a row: the run pauses. | "Paused — the mail server refused 3 emails in a row: “…”. Often this means your mail provider's limit for the day is reached. Try Continue later." | `MergeRunner.RefusalsInARow` |
| 39 | Quitting Magpie while it sends asks first. Closed anyway, or the PC went off: the run and every line's state are in mail.db. At the next start nothing is sent by itself. | "A mail merge is still sending (41 of 179). If you quit now it stops and waits for you. Quit?" **Quit** · **Keep sending** — next start: "Mail merge “December invoices” stopped at 41 of 179 when Magpie closed." **Continue** · **Open** | new `MailStore.MailMerge.cs` (`merge_runs`, `merge_rows`); `App.xaml.cs`; a toast (`UndoToast` with `NoUndo`) |
| 40 | Never twice: every line gets its Message-ID when the run starts. Before an email leaves, Magpie looks for that Message-ID in the account's mail on this PC; found → the line is marked Sent and not sent again. A line caught mid-send by a crash is not sent again by itself. | "Not sure — Magpie closed while this email was leaving. Look in Sent, then choose Send or Skip." | `Draft.MessageId`; a look-up by Message-ID in `MailStore` (a small new method; `MailStore.CopiesOf` does it for a row today) |
| 41 | The day's number is counted over a rolling 24 hours, for each account, from the times of the mail-merge emails Magpie sent. It is checked again before every email. | "Waiting — 120 are left. They can go from Sun 27 Dec, 10:42." **Continue** (off until then) | `MergeLimits.Allowance`; `merge_rows.sent_at` |
| 42 | One mail merge sends at a time in all of Magpie. | "Another mail merge is still sending. Stop it, or wait until it is done." | `MergeRunner.Busy` |
| 43 | The end: a report that stays on this PC. | "Done. 177 sent, 2 failed, 7 left out." — **Try the 2 failed again** · **Save report…** · **Close** | `MergeReport`; `MergeText` |
| 44 | Save report… writes a CSV where you choose: Line, Email, Name, Result, Time, Reason. Double-click on a sent line opens that email in its own window, once its copy is in Sent on this PC. | "This email is not in Sent on this PC yet. Check for new mail and try again." · "This email is not on this PC any more." | `MergeReport.ToCsv`; `ThreadWindow.Open` |
| 45 | The mail merges of this PC: the Mail merge window's first page lists the ones not sent yet, the one that waits, and the last 20 finished, each with **Open** and **Remove**. Removing never touches a sent email. | **New mail merge** · **Not sent yet** · **Waiting** · **Finished** — "Remove this mail merge and its report from this PC? The emails that were sent stay where they are." | `MailStore.MailMerge.cs` |
| 46 | A mail merge you have not started yet is kept on this PC when you close the window (the list, the text, the picks). It is not a draft on the mail server and does not show in Drafts. | "Kept on this PC. You find it under Mail merge → Not sent yet." | `merge_runs.state` = not started |
| 47 | What is kept: until a line is sent, its values (they are needed to build its email). After that only its line number, address, name, result, time and reason. The rest of a finished run's list is forgotten. | — | `MailStore.FinishMergeRow` |
| 48 | The account is removed: its mail merges and their reports go with it, like its queued emails today. | — | `MailStore.DeleteAccount` (the two tables join its list) |
| 49 | A version change (update, downgrade, restore) pauses a run like a quit does. | the words of line 39 | `MailEngine.IsStoppedForVersionChange` |

What Magpie refuses, and says so:

| SrNo. | Refused | Why |
|---|---|---|
| 1 | More than 500 people in one mail merge | Past that size it is a mailing list, and those need an unsubscribe link Magpie cannot give |
| 2 | More than the day's number from one account (300, or 150) | The provider would block the account — and with it your ordinary email |
| 3 | Faster than one email every 3 seconds | Microsoft refuses more than 30 a minute; a burst looks like a hijacked account |
| 4 | Cc or Bcc on the emails; several people in one email | One person, one email — that is the feature |
| 5 | A reply or a forward as a mail merge | A reply belongs to one conversation; forwarding one email to hundreds is a chain letter |
| 6 | A From address that is not the chosen account's own | No sending in someone else's name |
| 7 | Going on after three refusals in a row; sending a line again by itself | The server has said no; asking again makes it worse |
| 8 | A second mail merge while one is sending; a second account for the same run | No spreading one list over several accounts to get past a limit |
| 9 | Anything hidden in the email: no open or click tracking, no invisible pictures | Magpie adds your text, your signature and the headers every email has — nothing else |
| 10 | Text written by AI for each person | Every line of the list would go to the AI provider, and nobody would read 179 different texts before they leave |

The awkward cases, one by one:

| SrNo. | Case | What happens | In the code |
|---|---|---|---|
| 1 | Offline when you press Send | The button is off. "hello@northwind.example is offline. A mail merge needs a connection." | the account's `SyncState.Offline` (the status bar reads the same state) |
| 2 | Offline in the middle | Line 36 of the table above: the line goes back to Waiting, the run pauses, you press Continue. | `MergeRunner` |
| 3 | Several accounts | One account for one mail merge, chosen in step 1. Each account has its own day's number. A second mail merge — from any account — waits until the first is done or stopped. | `MergeLimits.Allowance(account, …)`, `MergeRunner.Busy` |
| 4 | The account is switched off, or needs a new sign-in, while a run waits | The run pauses. "Paused — hello@northwind.example needs you to sign in again." / "… is switched off." Continue is off until that is put right. | `Account.Enabled`, `SyncState.NeedsSignIn` |
| 5 | The account is removed | Its mail merges and reports are deleted from this PC with it. Emails already sent stay with their receivers. | `MailStore.DeleteAccount` |
| 6 | Gmail's copies in several folders | Gmail keeps a sent email under Sent and under All Mail. Magpie's Sent shows it once, as today. The "never twice" look-up takes any copy with that Message-ID; the report opens the copy in Sent when there is one. | `MailStore.ListThreads` (copies shown once), `MailStore.CopiesOf` (the same Message-ID in any folder) |
| 7 | Drafts kept on this PC | A mail merge is never a draft: not on the mail server, not in Drafts, no draft history. The test email is an ordinary send and leaves no draft behind. | `merge_runs` only |
| 8 | Trash and Spam | A sent copy you moved to Trash still counts as sent (the look-up reads every folder). Deleted for good on the server and on this PC: the report keeps its own line ("Sent 10:42") and says "This email is not on this PC any more." when you try to open it. An answer that lands in Spam is an ordinary email in Spam. | `MailStore.CopiesOf` |
| 9 | An email whose text is not on this PC yet | The report never needs it — it has its own lines. Opening a sent copy from the report fetches the text like any other email. | `MailEngine.FetchBodyAsync` |
| 10 | What leaves this PC | The emails, each to its own person, through the account's own mail server. Nothing else: not the list, not a count, not to an AI provider, not to GitHub. | — |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | Yes | New message ▾ → **Mail merge…**. The New message window itself does not change (pick 2-A). Start from a template ▾ in step 2 uses the same templates. |
| Reply | No | A reply answers one conversation and carries its thread; a mail merge is always a new email. Refused on purpose (section 5, refusals, line 5). |
| Reply all | No | The same reason. To write to the same people again there is "New email to same people" (RG1); with pick 3-C a saved group can be the list of a mail merge. |
| Forward | No | Forwarding one email to many, one by one, is how chain letters work. Copy the text into the message step instead. |
| Drafts | Partly | A mail merge that is not started is kept on this PC under Mail merge → Not sent yet — not in Drafts and not on the mail server. A normal draft cannot be turned into a mail merge in the first build (that is option 2-C). |
| The email window | Partly | Each sent copy is an ordinary sent email and opens there like any other; the report opens one by double-click (`ThreadWindow.Open`). The window gets no new button. |
| Right-click on an email | No | A mail merge does not start from an email. No new line in the menu. |
| The bar of ticked emails | No | Ticked emails are emails to act on, not a list of people. (With pick 3-C, Contacts → Groups gets "Mail merge to this group…" on a group's card instead.) |
| Ctrl+K | Yes | "Mail merge" (new), "Mail merges and reports", "Continue mail merge" (only while one waits), "Mail merge settings". |
| Settings | Yes | Settings → General → **Mail merge**: four choices (section 7), each in the search index. |
| Mac | No (first build) | The reader, the fields, the limits and the run are in Magpie.Core, so the Mac can use them later. The Mac has no templates, no Scheduled view, no Contacts page and no Ctrl+K yet, and nobody has run the Mac app; a Mac window would be its own small design. |

## 7. Settings it adds

All on Settings → General, in one new group **Mail merge** (anchor `RowMailMerge`). Each is in `Snapshot()` and `SaveCore` (AP1)
and in `AppSettings.Normalise()`.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| Pause between emails — 3 seconds · 6 seconds · 15 seconds · 1 minute | General → Mail merge (`RowMergePace`) | 6 seconds | mail merge mass mail pause pace speed seconds slow fast between emails |
| Most emails in 24 hours, for each account — As many as Magpie allows (300, or 150) · 200 · 100 · 50 | General → Mail merge (`RowMergeDaily`) | As many as Magpie allows | mail merge mass mail limit daily day 24 hours most maximum how many gmail outlook blocked |
| When a list is bigger than that — Send what fits, then wait for me · Send what fits, then continue by itself · Don't start | General → Mail merge (`RowMergeOver`) | Send what fits, then wait for me | mail merge big list over limit continue next day wait spread days |
| The same address twice in a list — Send only the first · Send every line | General → Mail merge (`RowMergeSame`) | Send only the first | mail merge duplicate same address twice repeated lines |

Not settings: the 500 people in one mail merge, the 3-second floor and the ceilings of 300 and 150. They are fixed in the code.

## 8. Left out of the first build

| SrNo. | Left out | Note |
|---|---|---|
| 1 | Excel files (.xlsx) | Copied cells cover it. Core already reads .xlsx text for previews (`OfficeTextPreview.ReadSpreadsheet`), so a later build can read the first sheet. |
| 2 | A different attachment for each person (a column with a file name) | The same files go to everyone in the first build. |
| 3 | Cc or Bcc on every email (for example your manager on each one) | One person, one email. |
| 4 | Fields inside a link's address (a pay link for each person) | A column holding a whole web address can be put in the text as a field; most mail apps make it a link. |
| 5 | Starting a mail merge at a later time (Send later for the whole run) | It starts when you press Send. |
| 6 | Signing or encrypting the emails (S/MIME, OpenPGP) | Encryption needs a confirmed key for every person. |
| 7 | AI writing inside the window | Write the text with AI in a normal New message, save it as a template, start from that template. |
| 8 | Links to Drive / OneDrive files shared from Magpie | Each person would have to be given access to the file. |
| 9 | Send-as addresses (aliases) as From | The account's own address only. |
| 10 | Reading bounces ("address not found" emails that come back) into the report | They arrive in the Inbox like today. |
| 11 | A "do not send to" list, and an unsubscribe line | A person who asks to be left out must be taken off the list by hand. |
| 12 | Sent as one line (option 6-B), a normal draft as the start (option 2-C) | Possible later, as settings. |
| 13 | Counting your ordinary emails of the day against the day's number | Magpie counts only its own mail-merge emails (see doubt 3). |
| 14 | The Mac | See section 6. |
| 15 | Read receipts, delivery notifications, "Remind me if nobody replies", Send & Archive | Off for mail-merge emails. |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | **Nothing was run.** There is no .NET SDK in this session and nobody can run the Windows or the Mac app here. Section 3 is from reading the code of this branch. | The mock-ups are drawings, not screenshots. They were drawn before the new colours of 28.0.0, so they still show the old teal and the dark title bar. |
| 2 | The providers' numbers were read on 26 Dec 2026 through a tool that fetches a page and reports what it says; I did not see the pages in a browser. Google and Microsoft both write that limits change without notice. | Check the pages again when it is built. The review of this design read them a second time on the same day, the same way: the numbers were the same, and two limits of Microsoft 365 were added (line 4 of the providers' table, doubt 19). |
| 3 | Magpie cannot see how many emails the account sent elsewhere today (phone, web, another PC). 300 from Magpie plus 250 from the phone passes Gmail's 500. | The limit is a safety margin, not a promise. The pause after three refusals is the second net. |
| 4 | Magpie cannot tell a Google Workspace trial (500 a day) from a paid one, a new Outlook.com account from an old one, or a Microsoft 365 work account from Outlook.com with certainty (`AccountKind` has only Gmail, Microsoft and Imap). | That is why option 4-B uses one low number for each kind and not the provider's own. |
| 5 | Outlook.com for accounts without a subscription, and Yahoo, publish no number at all. 150 is a guess on the careful side. | It may still be too many for a new account. |
| 6 | One-click unsubscribe is impossible for a desktop app (it needs a web address that answers by itself). Above 5,000 emails a day to Gmail addresses from one domain it is required. A company that also sends from the same domain with other tools could be over that line without Magpie knowing. | Magpie is not the tool for newsletters, and the window says so in one line. |
| 7 | Whether to add the header `Precedence: bulk` (it stops most out-of-office answers) or a `List-Unsubscribe: <mailto:…>` header: not decided. Both change how spam filters see the email, and I could not verify in which direction. | The first build adds neither. Say if you want one. |
| 8 | How Gmail's own web page groups 179 sent emails with the same subject into conversations is Gmail's rule; not verified. Magpie follows Gmail's thread ID for Gmail accounts (`EmailReference.ConversationId`), so its own Sent may group them the way Gmail does; not verified either. | Sent may show fewer lines than 179 for a Gmail account, in Gmail on the web and perhaps in Magpie. The report always lists every email. |
| 9 | Privacy on this PC: the list is copied into mail.db, which Magpie does not encrypt (design DL1 leaves that to an encrypted drive). The version backups (snapshots of mail.db taken before an update or downgrade) can hold the list of an unfinished run until those backups are cleaned. | Finished lines keep only address, name and result. |
| 10 | A restore of an older mail.db (downgrade or restore from a version backup) brings back a run as it was then — with lines "waiting" that were sent since. | The Message-ID check of section 5, line 40, catches them once Sent has synced; until then Continue could send twice. The build must pause every unfinished run after a restore and say so. |
| 11 | A crash in the very second an email is handed to the server: Magpie cannot know whether it left. | The line says "Not sure" and is never sent again by itself. The outbox of today does send such an email again (`RecoverStuckOutbox`). |
| 12 | The compose editor (`EditorPage`) is hosted today only by the compose windows, whose code is large. Hosting it a second time may be more work than it looks. | Fallback: the small editor of the signature window (`SignatureEditorPage`: bold, italic, links, pictures). |
| 13 | Reading "Windows (Western)" text needs .NET's code-page provider to be switched on. It is part of .NET 8 — no new package and no licence. I found no `CodePagesEncodingProvider` in Magpie's own code; whether the mail library switches it on by itself is not verified. | One line at start-up; or `Encoding.Latin1`, which .NET always has (it differs only in curly quotes and the euro sign). |
| 14 | What leaves this PC: only the emails, each to its own person, through the account's own mail server. The file is never sent. Nothing goes to an AI provider, to GitHub or to Magpie's maker. No costs, no outside permissions, no new licence. | — |
| 15 | The law on unasked advertising email (India's rules, the EU's, CAN-SPAM in the USA) is the sender's duty. Magpie cannot know whether the people on a list agreed. | The one line in step 1 is all Magpie says about it. |
| 16 | The roadmap (`docs/ROADMAP-1.2.0.md`) has no line for queue item 65: the queue table goes from 53 to 66. This branch does not touch the roadmap (several designs are prepared side by side and would collide in that file). | The line should be added when this design is merged or answered. |
| 17 | The name. The issue says "Mass mail"; the screens say "Mail merge", the word Word, Gmail and Thunderbird use. | Say if you want another word on screen. |
| 18 | Anything that makes the design impossible: nothing found. The nearest risk is a provider that blocks an account in spite of the limits (doubts 3 to 5). | The first real mail merge should be a small one. |
| 19 | A Microsoft 365 organisation that still sends from its `….onmicrosoft.com` address (no domain of its own) may reach only 100 people outside it in 24 hours, for everyone in it together. That is below the 150 of option 4-B. Every organisation also has its own ceiling for outside recipients, which Magpie cannot see. | Not solved in this design. A suggestion from the second reading, not one of the options: an address that ends in `.onmicrosoft.com` gets 50 in 24 hours. Say if you want that, or want such an address refused instead. |

## 10. Build notes

For after approval. Nothing here is built.

| SrNo. | Part | Notes |
|---|---|---|
| 1 | Core, new folder `common/src/Magpie.Core/MailMerge/` | `ListReader.cs` (`Read(stream)`, `FromText`, `DetectSeparator`, `DetectEncoding`, `Parse`; limits 5 MB, 5,000 lines read, 50 columns) · `MergePeople.cs` (`PeopleList`, `FromGroup`, `FromContacts`, `GuessAddressColumn`, `GuessNameColumn`, `Check` → `RowState`) · `MergeFields.cs` (`Find`, `Fill`, `Fallback`, `BuiltIn`, `Unknown`, `LeftOver`) · `MergeLimits.cs` (`PerRun` = 500, `PerDay(Account)` = 300 / 150, `MinPaceSeconds` = 3, `Allowance`, `NextFree`) · `MergePlan.cs` (`Build` → now / waiting / refused, `Duration`) · `MergeReport.cs` (`ToCsv`) · `MergeText.cs` (every word on screen) · `MergeRun.cs` (the run and line models) |
| 2 | Core, changed | `MailEngine.MailMerge.cs` (new partial: `MergeRunner` — start, the pause, Stop, Continue, three refusals, connection pause, the Message-ID check, the version-change stop; events `MergeChanged`, `MergeFinished`) · `MailEngine.cs`: the "after the server took it" steps of `ProcessOutboxAsync` (copy in Sent, `SyncNow`) become one private method both callers use; the run calls `MailStore.TouchContacts(…, sentTo: true)` itself after each send (today that call is in `QueueSend`) · `Settings/MailMergeSettings.cs` = `AppSettings.MailMerge` (`PaceSeconds`, `DailyLimit`, `OverLimit`, `SameAddress`, `Normalise()`) · `AppSettings.Normalise()` |
| 3 | Store | `Storage/MailStore.MailMerge.cs`: tables `merge_runs` (id, account_id, name, state, subject, html, signature, attachments, created, started, finished, missing_choice) and `merge_rows` (run_id, line, address, name, state, message_id, sent_at, reason, values as JSON — emptied when the line is done). Created on every start with their own "is it there" check, like `saved_contacts` and `draft_groups`. **The schema number stays 11.** Both tables join the list in `MailStore.DeleteAccount`. |
| 4 | Windows | `Views/MailMergeWindow.xaml(.cs)` + `ViewModels/MailMergeViewModel.cs` (the four steps and the first page) · `Services/MailMergeActions.cs` (the menu line, Ctrl+K, open / continue) · `MainWindow.xaml.cs` `OnGroupsMenuOpened` (the line under New message ▾) · `MainWindow.Productivity.cs` (four commands) · `MainViewModel` + `MainWindow.xaml` (the card at the top of Scheduled, the toast after a restart) · `StatusBarViewModel` (the line) · `App.xaml.cs` (the question on quit) · `ViewModels/SettingsMailMerge.cs` + Settings `RowMailMerge`, `RowMergePace`, `RowMergeDaily`, `RowMergeOver`, `RowMergeSame` (in `Snapshot()` and `SaveCore`, four lines in `Index`) · `ContactsGroups.cs` / `ContactsView.xaml` ("Mail merge to this group…", pick 3-C) · icon `mailmerge` in `Icons.All` with a light and a dark pair · every menu line on Magpie's own menu templates |
| 5 | Tests | One `Release<version>Tests.cs` in `common/tests/Magpie.Core.Tests`, Core only: the reader (comma / semicolon / tab, quotes, "" and line breaks in quotes, UTF-8 with and without mark, UTF-16, Windows (Western), an empty file, 5,001 lines); address and name column guesses; every `RowState`; fields (capital letters, words for an empty value, a column that wins over a built-in name, `<b>` arriving as text, a left-over `{{…}}`); limits over a rolling 24 hours with a clock the test sets; the plan (now / waiting / refused); the runner with a send function the test supplies (`MailEngine`'s `sendMessage` argument): the pause is kept, Stop, Continue, three refusals pause, a connection error puts the line back, a Message-ID found in the store is not sent again, nothing is sent after a restart without Continue, no recent group is made; the settings round trip and `Normalise()`. |
| 6 | Windows smoke test | `windows/build/ProductivitySmoke/MailMergeSmoke.cs`: open the window on a small list with a send function that only counts; walk the four steps; check the names `MergeSteps`, `MergePeopleTable`, `MergeCheckList`, `MergePreview`, `MergeSendButton`, `MergeProgress`, `MergeStop`; Next is off with an unknown field; the count on the Send button. Plus `xaml_check.py` and the missing-assembly check, 0 warnings. Since 28.0.0 `xaml_check.py` also has the checks `theme-role` and `theme-contrast`: in the new window, words and icons take `Brush.Accent.Text` or `Brush.Danger`, never a fill such as `Brush.Accent`, and a new text colour on a new surface gets its line in `THEME_PAIRS`. |
| 7 | Version | A new feature → **x** goes up (design VB1). `release_prep.py apply` works the number out; under `### New` in CHANGELOG.md. `<!-- closes: #74 -->`. |
| 8 | `docs/FEATURES.md` row | "Mail merge — One email for each person in a list (a CSV file, copied cells or a group), each with their own name and details; every email can be checked first, a test goes to yourself, they are sent one by one with Stop and Continue and a hard limit for the day, and a report says what was sent" · Windows: Yes · Mac: Not yet |
| 9 | Windows / Mac | Windows only in the first build. Core compiles for both (.NET 8). No Mac window, no Mac menu line — said in CHANGELOG.md and in `macOS/README.md` "Still Windows only". |
| 10 | Not verifiable in a cloud session | The window on a real screen, a real send to Gmail and Outlook.com, the pace against a real server, what Sent looks like afterwards. Krishna tries a test version with a list of three of his own addresses before merging. |
