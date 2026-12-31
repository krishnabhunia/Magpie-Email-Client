# AB1 — Attachments page: every file in your mail, with a preview (queue Q56, issue #65)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/9eXJc8jQ1SxWzvMd8PE56Y) (yours alone until you share it) · the same page as a file: `docs/designs/AB1-attachments-browser.html`

This file says the same as the canvas in words and is enough to build from.

Read from the code of `main` at 27.1.0 on 26 Dec 2026. The files that changed up to 28.0.0 (41 files: the new colours, and the roadmap) were looked at again on 31 Dec 2026. Nothing in them changes the options or how the page behaves. Corrected: the version the build would get (build note 11), the two new colour checks of 28.0.0 (build note 8) and doubt 12; doubt 17 is new. Nothing was built or run: there is no .NET SDK in this session, and nobody has run the Windows or the Mac app here.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Where does it live? | **A** its own page from the sidebar, under Contacts (Ctrl+4) · **B** a Files view of the mail list · **C** its own window | **A** |
| 2 | How are the files shown? | **A** a list, one line per file · **B** a grid of tiles · **C** a list, with a grid for pictures as a switch | **A** |
| 3 | Where does the preview show? | **A** beside the list · **B** in the preview window Magpie already has · **C** under the list | **A** — B stays as a setting |
| 4 | A file whose email is not on this PC yet | **A** listed; it comes when you select it, up to 5 MB, bigger ones by a click · **B** listed; it always waits for your click · **C** not listed until its email is on this PC | **A** — B and C stay as settings |

Answer in one line. With the recommended picks it reads `AB1 approved: 1-A, 2-A, 3-A, 4-A` — the line the canvas shows until you tap another card.

Why question 4 is a real question: with the choice every account starts with (**Only when I open the email**), Magpie keeps an email's text but not its files. A file is on this PC only after you opened it. So for most lines of the list, looking at a file means getting it first.

## 2. What was asked

| SrNo. | Who, when | Words |
|---|---|---|
| 1 | Issue #65, opened 7 Oct 2026, "Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." | "Sidebar entry listing every attachment (search, sort, per account) with an inline preview for images / PDF / text." Status: "queued — design first". |
| 2 | Issue #77 (desktop workspace plan, 7 Oct 2026), scope | "attachment hub" |
| 3 | Issue #77, acceptance | "cached/offline views, bounded memory and saved state survive restart; duplicate Message-IDs cannot conflate different emails … Native light/dark keyboard-accessible UI, core regression tests and WPF checks." |
| 4 | `docs/ROADMAP-1.2.0.md`, "#77 — The desktop workspace plan", checked against `main` on 26 Dec 2026 | Line 3: Attachment hub — "Partly". Missing: "A list of the files themselves (name, kind, size, from whom) across all mail". Piece 5 of the proposed order: "Attachment hub: the files themselves in one list". |

There are no comments on issue #65 (read again on 31 Dec 2026).

## 3. What Magpie has today

| SrNo. | Thing | Where in the code | Since (version, when CHANGELOG.md says) |
|---|---|---|---|
| 1 | Search word `has:attachment` | `Storage/SearchQuery.cs` — `SearchQuery.HasAttachment` (`m.has_attach=1`) | 1.1.0 or earlier. The changelog says only "full-text search" (1.0.0); the oldest version in this copy of the history, 1.1.0, already has the word |
| 2 | Search word `file:` — a file's name contains the word. Only emails whose text is on this PC | `SearchQuery.File` (reads `bodies.attachments` with `json_each`) | 3.0.0 |
| 3 | **Attachments** button under the search box: adds `has:attachment` | `MainWindow.xaml` (button with `Tag="has:attachment"`), `MainWindow.Productivity.cs` `OnSearchFilter` | 7.0.0 |
| 4 | Ctrl+K → **Find attachments**: the conversations that carry a file | `MainWindow.Productivity.cs` `OpenCommands` → `MainViewModel.SearchEverywhere("has:attachment")` | 7.0.0 |
| 5 | Contacts → a person → **Attachments N**: conversations with files, 50 at most | `ContactsViewModel.LoadActivity` (`SearchQuery.WithMailbox(a, withFiles)`, `Limit = 50`) | 9.0.0 |
| 6 | Every listed email knows yes or no: "has a file" | `messages.has_attach`, set in `AccountSync.ToRow` from `s.Attachments` | — |
| 7 | Name, size and type of each file: known only once the email's text is on this PC. **There is no table of files** | `bodies.attachments` (JSON list of `AttachmentInfo`: `Index`, `FileName`, `ContentType`, `Size`, `ContentId`, `Inline`), written by `MailStore.SaveBody` | — |
| 8 | The server's description of every email's parts is already asked for with the headers; only the yes / no is kept | `AccountSync.FetchRowsAsync` (`MessageSummaryItems.BodyStructure`) | — |
| 9 | Files listed before the email is downloaded: name, type, size as sent | `MimeText.PendingAttachments` (negative `Index`), `MimeText.ResolveIndex`, `AccountSync.SaveTextOnlyAsync` | 2.3.0 |
| 10 | Per account: **Only when I open the email** (default) or **Download them too**; how many days | `Account.DownloadAttachments`, `Account.SyncDays`; Settings → Accounts | 2.1.0 |
| 11 | Background downloads keep an email's text but no message file, unless **Download them too** is on. A message file is written when you open a file, or open a small email (512 KB or less) before its text was downloaded | `AccountSync.FetchBodiesAsync` (`SaveBody(…, writeFile: Account.DownloadAttachments)`), `FetchBodyCoreAsync`, `GetMimeAsync`, `WholeMessageMax` | 2.1.0 |
| 12 | Opening a file gets the whole email, then writes a copy to `%TEMP%\Magpie\…` | `ThreadViewModel.ExtractAttachmentAsync` → `MailEngine.LoadAsync(row, needMime: true)` → `AccountSync.GetMimeAsync` | — |
| 13 | "Open or save?" question; programs and scripts are only saved, never opened | `Views/AttachmentDialog.cs` (`Risky`) | — |
| 14 | Attachment card in the reader, lines A1–A9: Open · Preview in Magpie · Save as… · Save all N attachments… · Copy file · Forward just this file · Show in folder · Files from Anita · Emails with this file name | `Mail/HoverMenus.cs` (`ForAttachment`, `AttachmentLine`, `KindName`, `Badge`, `CanPreview`), `Services/ReaderHover.cs` `DoFile` | 3.0.0 |
| 15 | Preview window for pictures and PDFs (A5): a web part that is given only that file's folder and refuses to go to any other address; links open in the browser. Scripts are on in it (doubt 7) | `Views/PreviewWindow.cs` | 3.0.0 |
| 16 | While writing: preview of pictures, PDFs, text (first 200,000 characters) and the text of .docx / .xlsx / .pptx; limits 2 MB text, 12 MB picture, 25 MB PDF for forwarded files | `Views/ComposeEnhancements.cs`, `Mail/ComposeSafety.cs` `AttachmentPreviewKind`, `Mail/OfficeDocumentPreview.cs`, `Views/OfficePreviewWindow.cs` | 15.0.0 |
| 17 | Pictures inside an email's text are kept apart from real files | `AttachmentInfo.Inline`, `MessageBody.Images`; `HtmlRenderer` draws only `!a.Inline` as file chips | 2.2.0 |
| 18 | An email kept in several folders (Gmail: Inbox, All Mail, a label) shows once | `MailStore.Dedupe`, `CopyRank`; `MailStore.ListPersonEmails` (`ROW_NUMBER() … PARTITION BY account, EmailKey`) | 1.1.1; the person list 19.0.0 |
| 19 | Searching everywhere leaves Trash and Spam out | `MailEngine.AllMailFolderIds` | — |
| 20 | Pages that are not mail: Calendar (Ctrl+2) and Contacts (Ctrl+3) take the place of the list and the reading pane | `MainViewModel.IsCalendarView` / `IsContactsView` / `IsMailView`; `MainWindow.xaml` (`views:CalendarView`, `views:ContactsView`, two sidebar lines); keys in `MainWindow.xaml.cs` | 3.0.0, 9.0.0 |
| 21 | Saved views in the sidebar, 32 at most, kept on this PC | `MailStore.Productivity.cs` (`inbox_views`), `NavKind.SavedView` | 7.0.0 |
| 22 | An email opens in its own window, at one chosen email | `Views/ThreadWindow.cs` `Open(main, row, focus)` | 21.0.0 |
| 23 | A forward that carries only one file | `ComposeWindow.OpenForwardOnly(row, index)` | 3.0.0 |
| 24 | Save an email as a file, its attachments in a folder beside it | `Mail/EmailSaver.cs` (`Attachments`, `SaveAttachmentsAsync`) | 25.0.0 |
| 25 | Send with Magpie: the archive is attached to the email you send, so afterwards it is a file in Sent like any other | `SendWith/ArchiveBuilder.cs`, `SendWith/SendTemp.cs` | 23.0.0 |
| 26 | S/MIME and OpenPGP: a protected email is opened in memory only when you ask | `Security/SecureMailService.cs` (`IsProtected`) | 16.0.0 |
| 27 | Select ▾ → With attachments; rule condition Has attachment; attachments count on the folder card | `Mail/Selection.cs` (`SelectFilter.WithAttachments`), `Mail/Rules.cs`, `MailStore.GetFolderDetails` | 4.0.0, 1.2.0, 1.1.2 |
| 28 | Mac: a file opens in its own app; `has:attachment` in search. No pages beside mail, no hover cards, no preview window | `macOS/Magpie.Mac/ViewModels/ReaderViewModel.cs` `OpenAttachmentAsync`, `MainWindow.axaml` | 8.0.0 |

"—" in the last column: `CHANGELOG.md` does not name it.

What follows from rows 6–11: Magpie can list every file by name and size without downloading one, because the server already tells it. And by default most of those files are not on this PC.

## 4. Options

### Question 1 — Where does it live?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Its own page | A line **Attachments** in the sidebar under Contacts, Ctrl+4. The page takes the place of the list and the reading pane, as Calendar and Contacts do | What the issue asks ("sidebar entry"). Room for a wide list and a preview. Built the way two pages already are, so little new plumbing. Leaves the mail list alone | One more line in the sidebar | **Recommended** |
| **B** A Files view of the mail list | A switch **Emails / Files** above the list. The list pane shows files, the reading pane shows the preview | No new place. "Files in this folder" comes free | The mail list is built around conversations: tick boxes, the bar of ticked emails, row buttons, the person list, the Trash filter. Every one needs a "not for files" rule. The list pane is narrow for file names | Not recommended: most risk, in the biggest file of the app |
| **C** Its own window | A window **Attachments — Magpie**, opened from Ctrl+K and the title bar | Sits beside the mail on a second screen | Not a sidebar entry. One more window to place and remember. Harder to find | Later, if wanted: the same page can be put in a window |

A, B and C do not live side by side in the first build: one home.

### Question 2 — How are the files shown?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** A list | One line per file: kind, name, sender and subject, date, size | Works for every kind of file. Needs no file on this PC. Sorts and scans well | Pictures are not seen at a glance (the preview shows the selected one) | **Recommended** |
| **B** A grid of tiles | Tiles with a small picture of each file | Good for photos | A small picture needs the file on this PC, and by default most are not, so most tiles would be plain kind badges. Needs a store of small pictures with a size limit. Poor for names, dates, sizes | Not for the first build |
| **C** List, plus a grid for pictures | The list, and a **List / Pictures** switch that shows the pictures that are on this PC as tiles | The best of both for people with many photos | The same store of small pictures as B; two layouts to build and test | The follow-up, if you want a grid |

Your "Build" of 6 Dec 2026 was carried out with the recommended option as the default and the other options as settings. That is how `docs/ROADMAP-1.2.0.md` records it; it is not a rule you wrote down. If you want the same here, C is what it means for this question. It adds the store of small pictures, which is why it is not in the first build.

### Question 3 — Where does the preview show?

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Beside the list | The right part of the page shows the selected file, with its buttons. The divider can be dragged; the width is remembered | "Inline preview", as asked. Arrow down the list and look | Takes width from the list on a small screen | **Recommended** — the default |
| **B** In the preview window | The list takes the whole page, with columns. Space or **Preview** opens the window of A5 (`PreviewWindow`) | Least to build: the window exists. More columns | Not inline: one window per look | A setting: **Preview beside the list** off |
| **C** Under the list | The preview is the lower half of the page | The list keeps its full width | A PDF page or a photo is tall; half the height is a poor place for it | Not offered |

### Question 4 — A file whose email is not on this PC yet

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Listed; comes when selected, up to 5 MB | Every file is listed by name and size. Selecting one gets it when its email is 5 MB or less; a bigger one shows **Get the file (18 MB)** | The page feels like a browser: select, look. Like the mail list, where selecting an email gets its text by itself. Big downloads never start by themselves | Uses the connection while you browse. The whole email comes, not only the file (see doubts) | **Recommended** — the default |
| **B** Listed; always waits for a click | Every file is listed. A file that is not here shows **Get the file** and waits | Nothing comes down unless you say so | One click more for most files, as most are not on this PC by default | A setting: **Wait for my click** |
| **C** Not listed until here | Only files whose email is whole on this PC are listed | No surprise, no waiting, works the same offline | By default the list would be nearly empty. It would not be "every attachment" | A setting: **Do not list them**, and a tick **Only files on this PC** on the page |

## 5. How it behaves

For 1-A, 2-A, 3-A, 4-A. New names in the last column are proposals.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | A new line in the sidebar under Contacts opens the page. Ctrl+4 does the same; Ctrl+1 goes back to mail | `Attachments` · tooltip `Attachments (Ctrl+4)` | `MainWindow.xaml` (a third line after Calendar and Contacts), `MainViewModel.IsAttachmentsView` + `ShowAttachmentsCommand` (and in `IsMailView`), key beside Ctrl+1 / 2 / 3 in `MainWindow.xaml.cs`, icon `attachments` in `Services/Icons.cs` (light and dark pair) |
| 2 | The page takes the place of the list and the reading pane. Left: the list. Right: the preview. A divider between them; its place is remembered | Title `Attachments` · count `1,284 files` · with a search or filter `38 of 1,284 files` · `1 file` | New `Views/AttachmentsView.xaml(.cs)` (a UserControl like `ContactsView`), `ViewModels/AttachmentsViewModel.cs`; every word in Core `Mail/AttachmentBrowser.cs` |
| 3 | One line per file: a kind badge (PDF, JPG, DOCX…), the name; under it the sender and the subject; at the right the date and the size. A file you sent shows who it went to. With two or more accounts, the account's colour dot. A small arrow marks a file that is not on this PC | `Anita Rao · Q3 vendor invoices` · your own: `To Anita Rao · Budget for next year` · arrow's tooltip `Downloads when opened` · tags `Sent` `Trash` `Spam` where they apply | `AttachmentRow` (new, `Models/Mail.cs`); `HoverMenus.Badge` / `KindName`, `HtmlRenderer.FormatSize` / `FriendlyDate` |
| 4 | An email kept in several folders gives one line per file, not one per copy. The same email in two of your accounts gives a line in each | — | `MailStore.ListFiles` (new, `Storage/MailStore.Files.cs`): `ROW_NUMBER() … PARTITION BY account, EmailKey, pos ORDER BY CopyRank`, the way `ListPersonEmails` does it |
| 5 | Search box. Plain words look in the file name, the sender and the subject; every word must match. `from:` `to:` `with:` `subject:` `before:` `after:` work as in the mail search. Ctrl+F puts the cursor there; Esc clears it | `Search files  (name, sender, subject)` | `SearchQuery.Parse` and `ToSql` for the known words; plain words as `LIKE` over name, sender, subject in `ListFiles`. `MainWindow.OnPreviewKeyDown` sends Ctrl+F to the mail search box on every page today; it has to hand the key to this box while the page is open |
| 6 | **Type** filter | `All types` · `Documents` · `PDFs` · `Pictures` · `Spreadsheets` · `Presentations` · `Archives` · `Sound and video` · `Emails` · `Other` | `AttachmentBrowser.GroupOf(fileName)`, kept as `attachment_files.kind` |
| 7 | **Account** filter, shown with two or more accounts | `All accounts` · then each address | `FileQuery.AccountId` |
| 8 | **Who** filter | `Received and sent` · `Received` · `Sent by me` | `FileQuery.Who`, with `MailEngine.MyAddresses` |
| 9 | **Sort** | `Newest first` (default) · `Oldest first` · `Largest first` · `Smallest first` · `Name A–Z` · `Sender A–Z` | `FileQuery.Sort` |
| 10 | **More** ticks | `Small pictures and automatic files` (off) · `Trash and Spam too` (off; off again after a restart) · `Only files on this PC` (off) | `FileQuery.Quiet` / `IncludeBin` / `OnPcOnly` |
| 11 | Left out as noise until ticked: pictures under 10 KB (logos), signature and encryption files (`smime.p7s`, `smime.p7m`, `signature.asc`, PGP parts), `winmail.dat`, calendar invitations (.ics — the email shows them as an invitation). Pictures inside an email's text are never listed | Under the list: `214 small pictures and automatic files are left out · Show` | `AttachmentBrowser.IsQuiet(info)` → `attachment_files.quiet`; inline pictures are not written to the table |
| 12 | Trash and Spam are left out unless ticked. Drafts are never listed: the Drafts folder, drafts kept on this PC and emails waiting to be sent. A sent file shows from Sent | Tags `Trash` · `Spam` | Folder roles in `ListFiles`, like `MailStore.PersonFolders(includeBin)` |
| 13 | Selecting a line shows the file beside the list. Nothing selected: a quiet line | `Select a file to see it here.` | `AttachmentsViewModel.Selected` |
| 14 | Head of the preview: the name; the kind line Magpie already uses; who and when; a link to the email | `PDF document · 2.4 MB · on this PC` · `From Anita Rao · 12 Dec 2026 · Q3 vendor invoices` (your own: `Sent to Anita Rao · …`) · `Open the email` | `HoverMenus.AttachmentLine` (exists) |
| 15 | Buttons of the preview | `Open` · `Save as…` · `Copy file` · `Forward` · `⋯` (tooltip `More`) | The actions of `ReaderHover.DoFile` (A1, A2, A4, A6), moved so both use them |
| 16 | What is shown: pictures (png, jpg, jpeg, gif, bmp, webp) and PDFs in the web part that may load only that one file, as the preview window does today. Text (txt, csv, md, log, json, xml) as plain text, first 200,000 characters. Word, Excel, PowerPoint (docx, xlsx, pptx): a card with a button that opens the text preview Magpie already has | `Preview stops after 200,000 characters.` · `Word document — Magpie can show its text.` · `Preview the text` | `AttachmentBrowser.PreviewKind` (wraps `ComposeSafety.AttachmentPreviewKind`, plus webp); `PreviewWindow` host; `OfficeDocumentPreview.ReadDocument` + `OfficePreviewWindow.Show` |
| 17 | Never shown here: web pages (.html), SVG, programs and scripts, old Office files (.doc, .xls, .ppt), archives, emails (.eml), sound and video. They keep Open and Save as… | `Magpie can't show this kind of file here.` | Same rule |
| 18 | Too big to show: a picture over 12 MB, text over 2 MB, a PDF over 25 MB — the limits compose uses | `This file is 48 MB — too big to show here. Open it in its app.` | `AttachmentBrowser.MaxPreviewBytes(kind)` |
| 19 | Not on this PC, email 5 MB or less: after the selection has rested for 0.6 seconds the file comes, then shows. The email is kept on this PC like any opened email. Moving on does not break a download that has started | `Getting the file…` | `AttachmentBrowser.GetPlan(row, settings, online)`; `MailEngine.GetFileAsync` (new; the body of `ThreadViewModel.ExtractAttachmentAsync` moved to Core) |
| 20 | Not on this PC, email over 5 MB: a card and a button. The number on the button is what will be downloaded: the size of the email | `This file is not on this PC yet.` · `Get the file (18 MB)` | Same |
| 21 | Cannot get it now | `You are offline. This file is not on this PC yet.` · `Sync this account is off for you@example.com. Switch it on in Settings → Accounts to get this file.` · `Sign in to you@example.com again to get this file.` · `This email is no longer on the server.` | `SyncState` (`Offline`, `NeedsSignIn`) through `MailEngine.StatusOf`, `Account.Enabled` (the **Sync this account** switch in Settings → Accounts), `MessageNotFoundException` |
| 22 | A file from Spam never shows by itself. Programs and scripts never show at all; Open offers to save them, as today | `This file is from Spam.` · `Preview anyway` | `GetPlan`; `AttachmentDialog.Risky` |
| 23 | Enter or a double-click = **Open**: the question Magpie asks today. Space = the preview in its own window | `Open "Q3 vendor invoices.pdf"?` `Yes = open it · No = save a copy…` (exists) | `AttachmentDialog.Show`, `PreviewWindow.Show` |
| 24 | **Save as…** (Ctrl+S) starts in Downloads. **Copy file** (Ctrl+C) | `Saved to Downloads` · `Copied — paste it into a folder or another app` (the second is today's; today's card says `Saved to Downloads · Show in folder is now on this card`) | As A2 and A4 in `ReaderHover` |
| 25 | **Forward** starts a forward that carries only this file. Groups, signature and the rest behave as in any forward | — | `ComposeWindow.OpenForwardOnly(row, index)` |
| 26 | **Open the email** opens the email in its own window, at that email. The page stays as it is | `Open the email` | `ThreadWindow.Open(main, row, focus)` |
| 27 | Right-click on a line, and **⋯** | `Open` · `Preview in its own window` · `Save as…` · `Copy file` · `Forward just this file` · `Show in folder` (once saved) · `Files from Anita` · `Emails with this file name` · `Open the email` | `HoverMenus.ForAttachment` plus two lines; Magpie's menu templates in `Styles/Controls.xaml` |
| 28 | The list is read from this PC only. Showing, searching, sorting and filtering use no connection. After a restart the page is as you left it: sort, filters, the divider, and the selected file if it is still there | — | `AppSettings.Attachments` (new `Settings/AttachmentSettings.cs`), handled in `Normalise()` |
| 29 | Memory stays bounded: 200 lines are read at a time, more as you scroll, 2,000 at most. Only the lines on screen are built. One preview at a time; its temporary copy is removed when you select another file, leave the page or close Magpie | `Showing 2,000 of 14,320 files. Search or filter to see the rest.` | `FileQuery.Limit` / `Offset`; a virtualising list; one web part, made at first use |
| 30 | The list follows the mail: when mail changes it reads again after a short wait and keeps the selection. A file whose email was deleted leaves the list | — | `MailEngine.Changed`, debounced |
| 31 | Filling the list. New emails: at once, from what the server already says with the headers. Emails whose text is on this PC: read from this PC at the first start. Other older emails with a file: asked from the server, 500 emails a check, nothing downloaded, nothing marked read | While it runs: `Listing the files of older emails · 1,240 emails to go` | `AccountSync.ToRow` + `MailStore.InsertMessages`; `MailStore.SaveBody` → `SetFiles`; `AccountSync.BackfillFilesAsync` (the pattern of `BackfillBccAsync`) |
| 32 | Nothing to show | `No files in your mail yet.` · `No files match.` + `Clear search and filters` · `Add an account to see its files here.` | `AttachmentBrowser.EmptyText` |
| 33 | The reader's file card gets a line that opens the page at that file. **Files from Anita** opens the page with her files; today it lists conversations (a change) | `Show in Attachments` | `HoverMenus.ForAttachment` (A10), `ReaderHover.DoFile` (A8, A10), `MainViewModel.ShowFile` / `ShowFilesFrom` |
| 34 | Right-click on an email in the list, when the conversation has a file: the page, showing only that conversation's files | `Files in this conversation` | `MainWindow.OnListMenuOpened`, `MainViewModel.ShowFilesOf(thread)` |
| 35 | Ctrl+K | `Open attachments` · `Every file in your mail, with a preview.` · `Ctrl+4` | `MainWindow.Productivity.cs` `OpenCommands`; its **Return to mail** line has to leave this page too (doubt 17) |
| 36 | `file:` in the mail search also finds files in emails whose text is not on this PC yet | — | `SearchQuery.ToSql` reads `attachment_files` |
| 37 | An account that is removed takes its lines with it. An account with **Sync this account** off keeps its lines | — | `messages` rows go (`MailStore.DeleteAccount`); `attachment_files` follows by `ON DELETE CASCADE` |
| 38 | Files inside an encrypted email are not listed. Magpie opens such an email only when you ask, and keeps nothing of it | — | `SecureMailService.IsProtected`; the outer file counts as automatic (row 11) |
| 39 | Light and dark. Keyboard: Tab goes search → filters → list → preview; ↑ ↓ Home End Page Up Page Down in the list. Every button has a name for screen readers | — | `AutomationProperties.Name`; brushes that exist in both themes |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | A new message gets no "pick from Attachments" button in the first build. The page is for finding and looking. To send a found file, use **Forward** on the page |
| Reply | No | A reply carries no files of the email it answers, today and after this. Nothing to connect |
| Reply all | No | The same as Reply |
| Forward | Yes | **Forward** on the page and **Forward just this file** in its right-click menu start a forward with only that file (`ComposeWindow.OpenForwardOnly`). Groups, signature and AI note behave as in any forward |
| Drafts | No | Files in drafts are not listed: the Drafts folder, drafts kept on this PC, emails waiting to be sent. A draft's file is still yours to change. It is listed once the email is sent |
| The email window | Yes | **Open the email** opens it at that email. The file card inside the email window gets **Show in Attachments**, which brings the main window forward on the page |
| Right-click on an email | Yes | **Files in this conversation**, shown only when the conversation has a file |
| The bar of ticked emails | No | The bar acts on emails. Its **Save** already saves the ticked emails, with their attachments beside them if you chose that (25.0.0). A files button there would mean two different "Save" |
| Ctrl+K | Yes | **Open attachments** (Ctrl+4). **Find attachments** stays: it lists emails |
| Settings | Yes | Three rows in Settings → General → **Attachments** (section 7), found by the Settings search |
| Mac | No | The Mac has no pages beside mail, no hover cards and no preview window. The shared part is built in `Magpie.Core`, so the Mac's `file:` search gets better and a Mac page can follow. Not run on a Mac |

## 7. Settings it adds

All three in a new block **Attachments** (anchor `RowAttachments`). Each goes into `AppSettings`, `Normalise()`, `SettingsChanges.Snapshot()` and `SaveCore`, and the search `Index`.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Preview beside the list** — "Off: a file opens in its own preview window" | General → Attachments (`RowFilePreview`) | On | attachments files preview pane beside list window picture pdf text |
| **Files that are not on this PC yet** — `Get a file when I select it, up to 5 MB` · `Wait for my click` · `Do not list them` | General → Attachments (`RowFilesNotHere`) | Get a file when I select it, up to 5 MB | attachments files download get select click offline not on this pc size list |
| **Leave out small pictures and automatic files** — "Logos under 10 KB, signature files and calendar invitations" | General → Attachments (`RowFilesQuiet`) | On | attachments logo signature small pictures inline smime pgp winmail invitation ics hide noise |

Not settings, only remembered: the sort, the three filters, **Only files on this PC**, the divider's place.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | A grid of small pictures (2-B, 2-C) | Needs a store of small pictures with a size limit; most files are not on this PC |
| 2 | Selecting several files: save or copy them together | The first build acts on one file |
| 3 | Dragging a file out to the desktop or into a message | The reader has no file drag either; **Copy file** does the job |
| 4 | Picking a file from the page while writing | Compose is not touched |
| 5 | Getting only the one file from a big email | Today the whole email comes; changing that touches the download code |
| 6 | Showing a file once when it was sent in several emails | Needs the files' contents, so every file on this PC |
| 7 | Searching inside files (the text of a PDF or a Word file) | A search index of its own |
| 8 | Word, Excel, PowerPoint text inside the page | It opens in the window that exists |
| 9 | Showing an attached email (.eml), playing sound or video | Each a piece of its own |
| 10 | Files in drafts and in emails waiting to be sent | Section 6 |
| 11 | Files inside encrypted emails | Magpie keeps nothing of an opened protected email |
| 12 | Saving a file search as a line in the sidebar | Saved views are for emails (`inbox_views`) |
| 13 | A link from Contacts → a person → Attachments to the page | That tab stays as it is |
| 14 | The page in its own window (1-C), the Files view of the mail list (1-B), the preview under the list (3-C) | One home, one layout |
| 15 | Removing a file from an email to free space | An email on the server cannot be changed in place (source 2). It would mean putting a new email without the file there and deleting the old one |
| 16 | "Get all listed files" | **Download them too** per account already does this (Settings → Accounts) |
| 17 | The Mac page | The Mac has no pages beside mail yet |

Each can be queued on its own if wanted.

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | Nothing was run | No .NET SDK here; nobody ran the Windows or the Mac app. Every fact about today's Magpie is read from the files named in section 3. The pictures on the canvas are drawings, made before the new colours of 28.0.0 (indigo, a light title bar); the big one still says 27.1.0 |
| 2 | By default most files are not on this PC | `Account.DownloadAttachments` starts off, and a background download then writes no message file: only opening a file (or a small email that had no text yet) does. Read from `AccountSync.FetchBodiesAsync`, `FetchBodyCoreAsync` and `GetMimeAsync`; not measured on a real mailbox. It is the reason for question 4 |
| 3 | Getting a file gets its whole email | `AccountSync.GetMimeAsync` downloads the email, not one part. A 300 KB PDF in a 24 MB email costs 24 MB. The "5 MB" of question 4 is therefore the size of the email |
| 4 | Sizes before download are not exact | The server gives the size as sent (source 1), about a third bigger than the file when it is sent as base64. The design keeps three quarters of it for parts sent as base64; the exact size is known once the file is here. **Largest first** can be slightly off until then |
| 5 | Speed with a very large mailbox was not measured | The list is read 200 lines at a time with a query like the one of the person list. Fine by design for tens of thousands of files; to be tried with a big mailbox before release |
| 6 | Catching up on older emails asks the server | Up to 500 emails a check and account, descriptions only. Gmail sometimes refuses single emails (`FetchTolerantAsync` exists for that; changelog 8.1.1). Older emails in Trash and Spam are not caught up. A server that describes an email wrongly gives a wrong name until the email is here |
| 7 | PDF and scripts | The preview window of today starts its web part with scripts on (`WebHost.InitAsync(web, scripts: true)`) and lets it load only the one file. Whether the PDF viewer works with scripts off, and whether it runs a script inside a PDF, I do not know; the parts of Microsoft's pages read for this (source 4) do not say. To be tried on Windows before the build. If it cannot be made safe, a PDF shows only after a click, in the window, as today |
| 8 | A web part inside the page | The web control Magpie uses everywhere (`WebView2`) is always drawn on top: anything Magpie draws over it in the same window is hidden. Menus and tooltips are small windows of their own and are not (source 3). So the cards of rows 19–22 must take the web part's place, not lie over it. The reader lives with the same limit. Microsoft has a second control without it (`WebView2CompositionControl`); the project notes record a Settings crash with it in 1.2.0. Which one the page should use was not tried |
| 9 | Temporary copies | `ThreadViewModel.ExtractAttachmentAsync` writes copies to `%TEMP%\Magpie\…`. I found no code that removes them. The page must remove its own; the old ones are a fix of their own, not part of this design |
| 10 | Copies of one email | `GetMimeAsync(row)` looks for the message file of that copy only. Another copy (All Mail) may have it. The page should look at every copy first (`MailStore.CopiesOf`), or it downloads twice. Read from the code, not tried |
| 11 | Two different emails with the same Message-ID in one account | They show as one email today (roadmap, #77, line b). Their files would be listed as one email's files |
| 12 | Other designs that wait for an answer | Not compared with this one, apart from a search for the keys they ask for. On 31 Dec 2026 each is an open draft pull request; the numbers here are their issues: drag to folders (DF1, #63), notification buttons (NB1, #64), print (PT1, #66), search filter chips (FC1, #68), feeds (RS1, #75), chat (CH1, #76) and the title-bar menu (MA1, #79). Several may add lines to the sidebar or change the search box. **Ctrl+4 is asked for more than once.** In the code of 28.0.0 only Ctrl+1 (mail), Ctrl+2 (Calendar) and Ctrl+3 (Contacts) are taken (`MainWindow.OnPreviewKeyDown`); Ctrl+4, Ctrl+5 and Ctrl+6 are not used. The chat pane asks for Ctrl+4 in option A, the one it recommends (CH1, draft PR #209). Feeds asks for it only in option B, which is not the one it recommends (RS1, draft PR #208). Both were read on their branches on 31 Dec 2026. The other five ask for none of Ctrl+4 to Ctrl+9. Only one design can have Ctrl+4; you say which. The two roadmap checks of the same days (saved searches #67, the workspace plan #77) are on `main` and ask for no key. The new look (#101): its colours are on `main` since 28.0.0. Its later steps are not started (`docs/ROADMAP-1.2.0.md`, "#76 UX1"); the floating panes and the one search box in the title bar may change where this page's panes and its search box sit. The page uses only brushes and styles that exist, so the new look carries it along |
| 13 | Privacy: what leaves this PC | Nothing that does not leave it today. The list comes from what your mail server says about your own emails, over the connection Magpie already uses. Previews are drawn on this PC. No file, name or small picture goes to AI or to anyone. The build should not write file names to `magpie.log` |
| 14 | Costs, licences, permissions | None new: no new library, no new sign-in permission, no paid service. Disk: the list is small; a file you look at is kept as its email's message file, so the mail folder grows as you browse |
| 15 | Misleading names | A sender can name a file `invoice.pdf.exe`. The badge shows the last ending (EXE), and programs never preview. Whether today's reader strips hidden direction marks from names was not checked; the page should |
| 16 | What could make it impossible | Nothing found. The weakest point is a server that refuses the descriptions in bulk: then older files appear only as their emails are opened. The page still works |
| 17 | Found while checking the keys on 31 Dec 2026, not part of this design | Ctrl+K has no line that opens Contacts the way **Open calendar** opens the Calendar; only **Manage email groups** goes there, to the Groups tab. Its **Return to mail** only closes the Calendar, so from Contacts it does nothing (`MainWindow.Productivity.cs` `OpenCommands`; `MainViewModel.Groups.cs` `ShowGroups`). Settings → Keyboard shortcuts lists none of Ctrl+1, Ctrl+2, Ctrl+3 and Ctrl+K (`Views/SettingsWindow.xaml.cs` `FillKeys`). Read in the code, not tried. For this design: **Return to mail** has to leave the Attachments page too (row 35). The design adds no line to Settings → Keyboard shortcuts, as Calendar and Contacts have none; listing the page keys there is a small fix of its own |

Sources for what is not Magpie's own (read 26 Dec 2026; nothing was tried against a mail server or on a Windows PC):

| SrNo. | Fact | Page |
|---|---|---|
| 1 | The size a mail server gives for a part of an email is "the size in its transfer encoding and not the resulting size after any decoding" | The IMAP standard, RFC 3501, section 7.4.2 — https://www.rfc-editor.org/rfc/rfc3501.txt |
| 2 | An email kept on a mail server never changes: its text and its parts stay as they are | The same, section 2.3.1.1 |
| 3 | The standard web control of WPF is always the topmost layer of its window; menus, drop-downs and other pop-ups are windows of their own | Microsoft Learn, "WebView2 in WPF apps" — https://learn.microsoft.com/microsoft-edge/webview2/platforms/wpf · "WPF and Win32 Interoperation" — https://learn.microsoft.com/dotnet/desktop/wpf/advanced/wpf-and-win32-interoperation |
| 4 | The switch for scripts in the web control (`IsScriptEnabled`) stops the scripts of the page shown. The parts read say nothing about the PDF viewer with the switch off | Microsoft Learn, "CoreWebView2Settings Class" — https://learn.microsoft.com/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2settings · "Develop secure WebView2 apps" — https://learn.microsoft.com/microsoft-edge/webview2/concepts/security |

## 10. Build notes

For after approval.

| SrNo. | Part | Notes |
|---|---|---|
| 1 | Store | New `Storage/MailStore.Files.cs`. Table `attachment_files(message_row REFERENCES messages(id) ON DELETE CASCADE, pos, idx, name, ext, kind, type, size, quiet, PRIMARY KEY(message_row, pos))` with indexes on name, size and kind. `pos` = the file's place among the email's real files (0, 1, 2…): the same before and after download. `idx` = the `Index` of `bodies.attachments` (negative before download), the number the engine is asked with. Column `messages.files_listed` (NULL = not looked at). Both made on every start by `EnsureFiles`. **The schema number does not change** (stays 11), as with `EnsureBccColumn`, `EnsureTrashReason` and `draft_groups`. `PRAGMA foreign_keys=ON` is set in `MailStore.Open`, so deleting emails or an account clears the lines |
| 2 | Store methods | `SetFiles(rowId, list)`, `ListFiles(FileQuery)` → `List<AttachmentRow>`, `CountFiles(FileQuery)`, `FilesUnlisted(folderId, limit)`, `FilesFromBodies(batch)`, `FilesToList()` |
| 3 | Core words and rules | New `Mail/AttachmentBrowser.cs`: every word of the page, `GroupOf`, `IsQuiet`, `PreviewKind`, `MaxPreviewBytes`, `GetPlan`, `DecodedSize`, `CountLine`, `EmptyText`, the sort and filter lists. `HoverMenus.ForAttachment` gets A10 |
| 4 | Sync | `AccountSync.ToRow` keeps the list from the description it already has (`MimeText.PendingAttachments`); `MailStore.InsertMessages` writes it. `MailStore.SaveBody` (whole email and text only) replaces the email's lines. `AccountSync.BackfillFilesAsync`: 500 emails a full check, descriptions only, not Trash, Spam or Drafts, through `FetchTolerantAsync` |
| 5 | Engine | `MailEngine.Files`, `FileCount`, `FilesToList`, `FileOnThisPc(row)` (any copy has a message file), `GetFileAsync(row, idx, ct)` — the extraction of `ThreadViewModel.ExtractAttachmentAsync` moved to Core so the reader and the page share it |
| 6 | Search | `SearchQuery.ToSql`: `file:` reads `attachment_files` |
| 7 | Settings | New `Settings/AttachmentSettings.cs` = `AppSettings.Attachments`: `PreviewBeside`, `NotOnPc` (SelectUpTo5Mb / AskFirst / DoNotList), `HideQuiet`, and the remembered state. `Normalise()`. No new id in `Appearance.ToolbarIds` |
| 8 | Windows | `Views/AttachmentsView.xaml(.cs)`, `ViewModels/AttachmentsViewModel.cs`, `MainViewModel` (`IsAttachmentsView`, `Files`, `ShowFile`, `ShowFilesOf`, `ShowFilesFrom`), `MainWindow.xaml` and `.cs`, `MainWindow.Productivity.cs`, `Services/ReaderHover.cs`, `Services/Icons.cs`, `ViewModels/SettingsAttachments.cs`, `Views/SettingsWindow.xaml` (`RowAttachments`), `SettingsChanges.Snapshot()` + `SaveCore`, the Settings search `Index`. Names for the smoke test: `FileSearch`, `FileList`, `FileTypeMenu`, `FileAccountMenu`, `FileSortMenu`, `FileMoreMenu`, `FilePreview`, `FileGetButton`, `FileOpenEmail`. Any new brush goes into `Light.xaml` and `Dark.xaml` (the `theme-parity` check). Since 28.0.0 two more checks apply (`windows/build/README-checks.md`): `theme-role` — a fill such as `Brush.Accent` is not a colour for words or icons, they use `Brush.Accent.Text` — and `theme-contrast` — a new text colour on a new surface gets a line in `THEME_PAIRS` of `xaml_check.py` |
| 9 | Tests | One `Release<version>Tests.cs`, Core only: `GroupOf` and `IsQuiet` tables; `InsertMessages` writes files; `SaveBody` replaces a listed-before-download list and keeps `pos`; one line per file with copies in Inbox and All Mail; two accounts with the same Message-ID give two lines; Trash and Spam only when asked; Drafts never; every sort; search words and `from:`; paging; lines go with `DeleteUids` and `DeleteAccount`; `file:` finds an email without text; the `GetPlan` table (on this PC, 5 MB or less, bigger, offline, Spam, each setting); `DecodedSize`; an old settings.json loads; the count words |
| 10 | Windows smoke test | New `windows/build/ProductivitySmoke/AttachmentsSmoke.cs`: the main window in light and dark with a store of three emails with files (one whole on this PC, one not, one in Trash); open the page; two lines; the type filter; the preview of a small PNG and of a text file; the "not on this PC" card; **Open the email** opens `ThreadWindow`; the Settings anchors exist; Ctrl+K has **Open attachments** |
| 11 | Version kind (VB1) | **New → x.** `release_prep.py` works the number out (29.0.0 while the last release is 28.x). The change to **Files from …** and to `file:` rides along as `### Changed` lines |
| 12 | `docs/FEATURES.md` row | Area **Attachments** — "A page in the sidebar (Ctrl+4) lists every file in your mail — search, sort, filter by type and account — with a preview of pictures, PDFs and text beside the list" — Since: the release — Windows: Yes — Mac: Not yet |
| 13 | CHANGELOG and project notes | `### New` lines in the user's words, `<!-- closes: #65 -->`; a row in the "Where things are" table of the project notes at the top of the repository |
| 14 | Windows / Mac | Windows: all of it. Mac: only the Core part (the list fills, `file:` finds more); no page. Say "not run on a Mac" until Krishna has tried it |
| 15 | Order of work | Store and sync with tests → the page with the list → the preview → the connections → Settings → smoke test |
