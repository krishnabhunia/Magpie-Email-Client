# PT1 — Print an email (queue Q57, issue #66)

**Built in 33.0.0 (1 Jan 2027) with Q57-a, place A and window A, the recommended picks, on Krishna's word "build #211 to #214 as stack". Section 11 says how it was built and what has not been tried. Design shown 26 Dec 2026.** This is the Q57 part of design SW1 of 3 Nov 2026, checked again against `main` (27.1.0) on 26 Dec 2026.

Canvas: [open the canvas](https://claude.ai/artifact/WqomZSDe3PcLpancoyLj7j) (yours alone until you share it) · the same page as a file: `docs/designs/PT1-print.html` — the same design as option cards with pictures.

## 1. What you need to decide

The issue asked for three things: Print…, Save as .eml and Save as PDF. The two saves were built in 25.0.0 (designs SE1 + SE2), so **only Print… is left**, and this design is for Print.
SW1's options a, b, c keep their letters and their meaning: an answer written for SW1 ("Q57-a") still means the same here. Two questions are new since SW1, because `main` moved.

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | **Q57** (SW1's own question): what goes on paper when the open email is part of a conversation? | **a** the whole conversation · **b** only the current email · **c** ask each time | **a** — it is what Save as PDF already does |
| 2 | **Place** — *new since SW1.* Where does **Print…** sit? | **A** in ⋯ above an email and in the right-click menu, with a toolbar button you can switch on · **B** a Print button on the toolbar from the start · **C** a line inside Save ▾ | **A** — closest to SW1's "More menu", and B is one tick away |
| 3 | **Window** — *new since SW1.* Which print window opens? | **A** the one with a preview of the pages · **B** Windows' own print window | **A** — you see the pages before paper is used |

The pattern of the option boards built after your "Build" of 6 Dec 2026 is used (the words of `docs/ROADMAP-1.2.0.md`, not a rule you wrote down): the option you pick is what Magpie does from the start, the other options are settings (question 1: one setting with three choices; question 2: the tick that Settings → Toolbar & buttons already has; question 3: one setting with two choices). Option place-C is the one exception: it would not be built.

Your picks, in SW1's form: `PT1 approved: Q57-a, place-A, window-A`

("Q57-a" is SW1's own token. "place" and "window" are the two questions that are new since SW1.)

## 2. What was asked

| SrNo. | When | Who | Words |
|---|---|---|---|
| 1 | 7 Oct 2026 | Issue #66, opened from Krishna's chat of that day (his standing rule: everything he mentions goes into the queue) | "Queue item #57 (no design yet). Reader menu: Print… (WebView2), Save as .eml, Save as PDF. Status: queued — design first." |
| 2 | 3 Nov 2026 | Comment on the issue | "Design **SW1** shown 3 Nov 2026 (covers #62, #63, #64, #66, #68 in one release) … Status: waiting for Krishna's approval and option picks." |
| 3 | 3 Nov 2026 | Design SW1, part Q57 | All options: a More ▾ menu in the reader with Print… (Ctrl+P), Save as PDF… and Save as .eml…; a clean print page (subject, From / To / Cc / Date, then the email, no Magpie buttons); pictures print only if they are already shown. Options: **a** whole conversation, .eml per email (recommended) · **b** only the current email · **c** ask each time. Note: an email whose full text is not on this PC yet is downloaded first. |

No answer to SW1 is recorded on the issue. Q53 of SW1 was built on its own in 21.0.0; the other four parts, this one included, still wait.

## 3. What Magpie has today

### 3.1 The three lines of the issue

| SrNo. | Issue line | On `main` | Since |
|---|---|---|---|
| 1 | Save as .eml | **There.** Save (toolbar button with ▾, right-click **Save email**, **Save** on the bar of ticked emails, Ctrl+S / Ctrl+Shift+S, Ctrl+K, dragging an email out of the list). "Email file (.eml)" is the type Save starts with. | 25.0.0 (6 Dec 2026) |
| 2 | Save as PDF | **There.** "PDF (.pdf)" is one of the four types of Save and Save as…; a conversation becomes one PDF. | 25.0.0 (6 Dec 2026) |
| 3 | Print… | **Not there.** Magpie has no Print command, and no email can be printed. The only trace is the opposite: the web view's own right-click menu has its **print** item taken out (`MainWindow.xaml.cs` and `Views/ThreadWindow.cs`, `ContextMenuRequested`: items named `back`, `forward`, `reload`, `saveAs`, `print`, `inspectElement`, `other` are removed), and the web view's own keys are off (`WebHost.InitAsync`: `AreBrowserAcceleratorKeysEnabled = false`), so Ctrl+P does nothing anywhere. One thing near it, for an attached file only: **Preview in Magpie** shows a PDF attachment in the web view's own PDF viewer (`Views/PreviewWindow.cs`), and Magpie does not trim that viewer's toolbar (`HiddenPdfToolbarItems` is set nowhere). Microsoft's page for that setting says the toolbar then shows all its items, and Print is one of them — so an attached PDF can probably be printed from its preview today. Not seen running. | — |

### 3.2 What Print can stand on

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | The clean page of one email: header lines (From, To, Cc, Bcc, Date, Subject in bold, Attachments as names), a thin line, then the email's own text with its own pictures inside the page. Scripts never get in; the email's styles sit in a scope of their own. | `common/src/Magpie.Core/Mail/EmailSaver.cs` — `Head`, `HtmlOf`, `Scoped`, `InlineImages`, `Attachments` | 25.0.0 (6 Dec 2026) |
| 2 | A conversation as one page: every email, oldest first, each starting on a new page. | `EmailSaver.HtmlOfConversation` | 25.0.0 |
| 3 | A web view nobody sees turns that page into a PDF: scripts off, the page published under `https://magpie.local/`, `PrintToPdfAsync` with backgrounds on, no header or footer, margins of half an inch. | `windows/Magpie.App/Services/EmailPdf.cs` (`WriteAsync`), `Services/WebHost.cs` (`InitAsync`, `Publish`) | 25.0.0 |
| 4 | Which emails "the open email", "the conversation" and "the ticked emails" are: one email per Message-ID (Gmail's copy in All Mail is not a second email), oldest first; a reply still being written is left out unless the conversation is only drafts; a line of the "emails with one address" list is that one email; a draft kept on this PC is never included. | `windows/Magpie.App/Services/EmailSaveActions.cs` — `Of(ThreadViewModel)`, `Of(IEnumerable<ThreadItem>)`, `Distinct`; `MainWindow.xaml.cs` `EmailsToSave` (the ticked ones first, else the open one) | 25.0.0 |
| 5 | An email that is not whole on this PC is fetched first; a short note says "Getting the whole email…"; one that cannot be had says "The email could not be fetched — check the connection and try again." | `EmailSaveActions.Loader` → `MailEngine.LoadAsync(row, needMime: true)`, `EmailSaver.Getting`, `EmailSaveActions.SaveAllAsync` | 25.0.0 |
| 6 | The toolbar above an email takes its buttons from one list of ids; a button that is switched off is listed in ⋯ (More actions) by itself; Settings → Toolbar & buttons shows, hides and orders them. | `Appearance.ToolbarIds` / `ShownWhenAdded` / `Normalise` (`common/src/Magpie.Core/Settings/AppSettings.cs`), `ToolbarButtonVm.Defs`, `MainViewModel.ToolbarButtons` / `HiddenButtons`, `ReaderActions.Run` / `ActionItem` / `MoreMenu` | 1.1.0 (28 Sep 2026); id `save` 25.0.0 |
| 7 | One head (toolbar, subject, banners) for the main reading pane and for an email's own window. | `Views/ReaderHeadView.xaml(.cs)`, `Services/ReaderActions.cs` (`IReaderHost`), `Views/ThreadWindow.cs` | 21.0.0 (23 Nov 2026) |
| 8 | The right-click menu of the list always has the Save line, in Trash and Spam too. | `MainWindow.xaml.cs` `OnListMenuOpened`, `SaveLine` | 25.0.0 |
| 9 | The bar of ticked emails has a Save button that opens the same choices as Save ▾. | `MainWindow.xaml` `BulkSave`, `MainWindow.xaml.cs` `OnBulkAction` | tick boxes 4.0.0 (1 Oct 2026); Save 25.0.0 |
| 10 | Ctrl+K has "Save email", "Save email as…" and "Saving emails settings". | `MainWindow.Productivity.cs` | Ctrl+K 7.0.0 (8 Oct 2026); these lines 25.0.0 |
| 11 | Pictures from the internet are blocked unless Settings says always, the sender is trusted, or **Load images** was pressed for the open conversation. | `ThreadViewModel.ImagesAllowed` / `LoadImages` / `TrustSender`, `HtmlRenderer.SanitizeBody` (a blocked picture becomes an empty dot) | not named in CHANGELOG.md |
| 12 | Settings → General → Saving emails, with its search rows. | `Views/SettingsWindow.xaml` `RowSaveEmails`, `ViewModels/SettingsSaveEmails.cs`, `SettingsViewModel.Index` | 25.0.0 |
| 13 | The web view part Magpie is built with offers a print window (`CoreWebView2.ShowPrintUI`: the browser's with a preview, or the system's) and printing straight to a printer (`PrintAsync` with `CoreWebView2PrintSettings`). Both came with package 1.0.1518.46; Magpie references 1.0.4191.47. Neither is called today. | `windows/Magpie.App/Magpie.App.csproj` (`Microsoft.Web.WebView2` 1.0.4191.47); Microsoft's WebView2 pages on printing, read on 26 Dec 2026 | not named in CHANGELOG.md |
| 14 | Ctrl+P is free. Main window: `OnPreviewKeyDown` handles Ctrl+S, N, F, K, Z, A and 1–3, nothing with P (plain **P** is Pin). Email window: `OnKey` handles Ctrl+W and Ctrl+S. Compose window: its key handler and the editor page handle Ctrl+Enter, K, F, H, / and Ctrl+Shift+A. The Ctrl+K list and the key list in Settings name no Ctrl+P. | `MainWindow.xaml.cs`, `Views/ThreadWindow.cs`, `Views/ComposeWindow.xaml.cs`, `common/src/Magpie.Core/Mail/EditorPage.cs`, `Views/SettingsWindow.xaml.cs` (`FillKeys`) | — |
| 15 | The Mac saves an email as an email file or as text (File → Save Email As… ⌘S, right-click). It makes no PDF and has no page-to-paper path. ⌘P is not used by its menus. | `macOS/Magpie.Mac/Services/MacSaveEmail.cs`, `Services/MacMenus.cs` | 25.0.0 |

### 3.3 What changed since 3 Nov 2026

| SrNo. | SW1 said (3 Nov 2026) | On `main` today | For Print this is |
|---|---|---|---|
| 1 | "Already in Magpie today: Nothing." | Save as .eml and Save as PDF are built (25.0.0). | **Done** for two of the three lines. Print is the whole of what is left. |
| 2 | One **More ▾** menu in the reader with Print…, Save as PDF… and Save as .eml…. | Save got its own toolbar button with ▾, its own right-click line, a button on the bar of ticked emails, Ctrl+S and Ctrl+K lines. ⋯ (More actions) lists the toolbar buttons that are switched off. | **A choice again** → question 2. Easier to build: a hidden toolbar id lands in ⋯ by itself. |
| 3 | "The print page is clean: subject, From / To / Cc / Date, then the email, with no Magpie buttons around it." | That page exists (`EmailSaver.HtmlOf`). It also has Bcc (on emails you sent) and the attachments' names. | **Done.** Print uses the same page; nothing to design. |
| 4 | "Pictures print only if they are already shown." | The PDF uses a rule of its own (`EmailSaveActions.AllowRemote`): Settings says always, or every sender of the conversation is trusted. It does not know that **Load images** was pressed. | **Harder by one rule.** Print follows the reader (what you see is what is printed); see section 9, doubt 6. |
| 5 | "The file name is Subject – 3 Nov 2026.pdf." | Design SE2 decided names: "Date – Sender – Subject" or two other orders. | **Done differently.** Not a Print matter. |
| 6 | **a**: Print / PDF take every email of the conversation, oldest first; Save as .eml saves the email you are looking at. | The built Save is **a**: one PDF for the conversation, every email, oldest first. For .eml it goes a step further: one file for **each** email of the conversation, not only the one in view. | **Done as a.** Print is offered the same three, with **a** recommended. |
| 7 | "If the email's full text isn't on this PC yet, Magpie downloads it first … and says so." | Built for Save (`EmailSaveActions.Loader`, "Getting the whole email…"). | **Done.** Print uses the same loader and the same words. |
| 8 | Nothing about an email in its own window (it opened only from the subject card then). | The email window is a full reader with the same head (OW1, 21.0.0). | **Easier.** Print is there without extra work; one more row in the connections table. |
| 9 | Nothing about ticked emails. | The bar of ticked emails has Save, and Ctrl+S acts on the ticked emails first. | **New case.** Ctrl+P has to follow the same rule, or the two keys disagree. Print takes the ticked emails as one print job. |
| 10 | Nothing about a list of single emails. | "Emails with one address" has an **Each email** list (PE1, 19.0.0). | **Easier.** A line there is one email; `EmailSaveActions.Of` already knows. |
| 11 | No connections table (the rule CN1 is from 6 Dec 2026). | CN1 applies to every design. | Added: section 6. |
| 12 | One pull request for five items, "14.x → 15.0.0". | Q53 shipped alone (21.0.0); `main` is 27.1.0; each part is its own design now. | Print is one pull request of its own, a "New" line. |
| 13 | "Mac / Android: not in this PR." | The Mac got Save (.eml, text) in 25.0.0, no PDF. | Still Windows only for Print — section 8. |

## 4. Options

### 4.1 Question 1 — Q57: what goes on paper when the open email is part of a conversation

The letters and titles are SW1's. Only the Print half of each option is still open; the Save half is built as **a**.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **a** — Whole conversation, .eml per email | Print puts every email of the conversation on paper, oldest first, each starting on a new page. | The same pages as Save as PDF. Nothing new to learn. In the print window the **Pages** box picks single emails, because each one starts a new page. | A long conversation is many sheets if you do not set Pages. | **Recommended.** What Print does from the start. |
| **b** — Only the current email | Print puts one email on paper: the newest email of the conversation (a reply still being written does not count). In the "Each email" list it is the email of that line. | Short printouts. What many people mean by "print this email". | Not what Save as PDF does. An older email of the conversation cannot be printed alone. | A choice in Settings, not the start. |
| **c** — Ask each time | A small question before the print window: **This email** / **Whole conversation (4 emails)**. Not asked when there is only one email. | Never the wrong one. | One more click on every print of a conversation. | A choice in Settings, not the start. |

### 4.2 Question 2 — Place: where Print… sits (new since SW1)

SW1 had one More ▾ menu for all three lines. Save has its own button since 25.0.0, so the place of Print has to be chosen again. In every option Print… is also in the right-click menu, on the bar of ticked emails, on Ctrl+P and in Ctrl+K.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** — In ⋯, with a toolbar button you can switch on | `print` becomes a toolbar button that starts switched off. A switched-off button is listed in ⋯ (More actions) above an email by itself. Settings → Toolbar & buttons has the tick to put it on the toolbar. | Closest to SW1. The toolbar does not grow (11 of its 14 buttons show from the start). People who print often tick it once. No new setting. | One click more than a button, until it is ticked. | **Recommended.** |
| **B** — A Print button on the toolbar from the start | As A, but the button shows at once, after Save — the way New window, Same people and Save were added (`Appearance.ShownWhenAdded`). | Seen at once. | A twelfth button for something most people do rarely; a narrow reading pane wraps the toolbar sooner. | Reachable from A with one tick. |
| **C** — A line inside Save ▾ | **Print…** becomes a line of the Save ▾ menu, so also of **Save email ▸** in the right-click menu and of **Save** on the bar of ticked emails. No toolbar id. | One place for everything that takes an email out of Magpie. | Print is not saving; people look for it on its own. The ▾ is not there when the Save button is set to "Always ask where" or "Only save to my folder" (`EmailSaveActions.HasMenu`), and the Save button can be switched off — Print would need a second home anyway. | Not recommended; would not be built beside A. |

### 4.3 Question 3 — Window: which print window opens (new since SW1)

In both options the print window is not Magpie's: Magpie adds no print settings of its own in the first build. Magpie's part is a plain window titled **Print** that shows the page; the print window opens on top of it.

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** — With a preview | The web view's own print window, the one Microsoft Edge shows: the pages on one side; printer, copies, pages, layout and colour on the other. (`ShowPrintUI` with the browser kind.) | The pages are seen before paper is used. The page count is known. Picking pages is easy. | It is Microsoft's window: its words and layout are not Magpie's and can change with Edge. | **Recommended.** What Print opens from the start. |
| **B** — Windows' own print window | The small Windows print window: the printer list, Preferences, page range, copies. No preview; the page is seen behind it in Magpie's Print window, not cut into sheets. (`ShowPrintUI` with the system kind.) | Familiar. Every option of the printer through Preferences. | No sheets to look at; the number of pages is not known before printing. | A choice in Settings. |

## 5. How it behaves

For the recommended picks: Q57-a, place-A, window-A.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | ⋯ (More actions) above an email has a Print line, in the main reading pane and in an email's own window. | **Print…** with the key **Ctrl+P** | New toolbar id `print` at the end of `Appearance.ToolbarIds`, not in `ShownWhenAdded`; `ToolbarButtonVm.Defs["print"]`; `ReaderActions.Run` case `print`; `ReaderActions.ActionItem` adds the "…" |
| 2 | Ticked in Settings → Toolbar & buttons, it is a toolbar button. | Button **Print**; tip "Print this email (Ctrl+P)" | Same id; `MainViewModel.ToolbarButtons`; icon `print` in `Icons.All` (a light and a dark pair) |
| 3 | The right-click menu of the list has the line under **Save email**, wherever the toolbar has the button — in Trash and Spam too. With several emails ticked the words change. | **Print…** · with ticks: **Print the ticked emails…** | `MainWindow.xaml.cs` `OnListMenuOpened` (both branches), new `PrintLine()` beside `SaveLine()`; `print` joins the ids the toolbar loop skips |
| 4 | The bar of ticked emails has a Print button after Save. | **Print**; tip "Print the ticked emails (Ctrl+P)" | `MainWindow.xaml` new `BulkPrint`; `OnBulkAction` id `print` |
| 5 | Ctrl+P prints: the ticked emails when any are ticked, else the open email — the rule Ctrl+S has. It works in the main window and in an email's own window, also when the cursor is in the email's text. Not while you type in a search box or a quick reply. Not in a compose window. | — | `MainWindow.xaml.cs` `OnPreviewKeyDown`, new `PrintEmail()` (uses `EmailsToSave()`); `Views/ThreadWindow.cs` `OnKey` |
| 6 | Ctrl+K has two lines. | **Print email** — "The open email, or the ticked ones, on paper." · Ctrl+P · when nothing is open: "Open an email first." · **Printing settings** — "Settings › General: what Print puts on paper and which print window opens." | `MainWindow.Productivity.cs` |
| 7 | Which emails: exactly the emails Save would take. An open conversation: one email per Message-ID, oldest first, a reply still being written left out. Ticked: every ticked conversation, in the order of the list. A line of the "Each email" list: that one email. | — | `EmailSaveActions.Of` (as it is); new Core `EmailPrint.Pick(groups, scope)` |
| 8 | An email that is not whole on this PC is fetched first. A short note says so, the kind Save shows. | "Getting the whole email…" · several: "Getting 12 emails ready to print…" | `EmailSaveActions.Loader`; `EmailSaver.Getting`; `MainViewModel.ShowNote`; new `EmailPrint.GettingText(n)` |
| 9 | Some emails cannot be fetched (offline, gone from the server, account switched off): Print goes on with the others and says so in the Print window. None can be fetched: a message, no Print window. | In the window: "1 email could not be fetched — it is not on these pages." · message **Print**: "The email could not be fetched — check the connection and try again." | New `Services/EmailPrintActions.cs`; `EmailPrint.MissingText(n)` |
| 10 | The page is the one a PDF is made from. Each email: From, To, Cc, Bcc (on an email you sent), Date, Subject in bold, then a thin line, then the email as it was sent. A conversation: every email, oldest first, each on a new page. | Labels as in the PDF: From · To · Cc · Bcc · Date · Subject · Attachments | `EmailSaver.HtmlOfConversation` (gets an optional page title) |
| 11 | Attachments are not printed. Their names stand in one header line. | "Attachments: itinerary.pdf, tickets.pdf" | `EmailSaver.HtmlOf` (as it is) |
| 12 | Pictures inside the email are always on the page. Pictures from the internet are on the page only when the reader shows them: Settings says always, the sender is trusted, or **Load images** was pressed for this conversation. For ticked emails that are not open: the first two only. Printing never fetches a picture the reader would not fetch. | When some were left out, in the Print window: "Pictures from the internet are left out, as in the email. To print them, press Load images above the email first." | New `EmailPrint.ShowsPictures(setting, sendersTrusted, loadedInReader)`; `ThreadViewModel` tells whether Load images was pressed |
| 13 | The page is always dark text on white, whatever Magpie's theme. Nothing of Magpie's is on it: no buttons, tags, AI summary, banners, delete dates, no "printed with" line. The reader's font choices are not used; the look is the PDF's. Quoted text is printed as the email has it. | — | `EmailSaver.HtmlOf` (as it is) |
| 14 | Magpie's Print window opens over the window Print was started from: 900 × 720, in its middle. It shows the page and one bar above it. | Title "Print – Trip to Jaipur — itinerary" · several conversations: "Print – 12 emails" · bar: "This is what goes on paper." · several emails: "This is what goes on paper: 4 emails, each starting on a new page." · buttons **Print…** and **Close** | New `Views/PrintWindow.cs` (code-built, a web view with scripts off; names `PrintWeb`, `PrintBar`, `PrintNote`, `PrintAgainButton`, `PrintCloseButton`); `WebHost.Publish(html, "print")` |
| 15 | As soon as the page is laid out, the print window with the preview opens on top by itself. | Microsoft's words (Printer, Copies, Pages, Print, Cancel…) | `PrintWindow`: `CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser)` after `NavigationCompleted` |
| 16 | After Print or Cancel there, Magpie's Print window is still open: **Print…** opens the print window again, **Close** or Esc closes it. Ctrl+P inside it is **Print…**. (If a try on Windows shows that the web view tells Magpie when printing was started, the window closes by itself then — section 9, doubt 2.) | **Print…** · **Close** | `PrintWindow` |
| 17 | Only one Print window at a time: a new Print… replaces what it shows. | — | `PrintWindow.Open` |
| 18 | Many emails: above 20, Magpie asks first. Above 100, it does not start. | Question **Print**: "Print 37 emails? Each one starts on a new page." — **Print…** / **Cancel** · "Print takes up to 100 emails at a time — 137 are ticked. Tick fewer and print again." | `EmailPrint.AskAbove` = 20, `EmailPrint.MaxEmails` = 100, `EmailPrint.AskManyText(n)`, `TooManyText(n)` |
| 19 | No Microsoft Edge WebView2 on the PC: a message, as for a PDF. A WebView2 too old to have a print window (doubt 8): a message in Magpie's Print window. | "Printing needs Microsoft Edge WebView2, which is not on this PC. Save the email as a web page (.html) and print that instead." · "The print window could not be opened. Save the email as a PDF and print that instead." | `EmailPrint.NeedsRuntime`, `EmailPrint.NoPrintWindow`; `EmailPdf.Available` |
| 20 | Nothing is kept: Magpie keeps no list of what was printed and puts no mark on a printed email. The page file is deleted when the Print window closes. | — | `PrintWindow` (deletes its `print-N.html` in `WebHost.RenderDir`) |
| 21 | The web view's own right-click menu keeps no Print item: it would print the reader's page, where each email sits in a frame that paper cuts off. | — | `MainWindow.xaml.cs`, `Views/ThreadWindow.cs` (the filter stays as it is) |
| 22 | Settings → General → a new part **PRINTING**, under SAVING EMAILS, with two rows and one line of help. | "Print a conversation as": **Every email in it** / **Only the newest email** / **Ask each time** · "Print window": **With a preview** / **Windows' own** · help: "Print… is under ⋯ above an email, in the right-click menu and on the bar of ticked emails (Ctrl+P). To have a Print button on the toolbar, tick it in Toolbar & buttons." | `AppSettings.Printing` (new `PrintSettings`, `Normalise()`); `ViewModels/SettingsPrinting.cs`; `Views/SettingsWindow.xaml` `RowPrinting`, `RowPrintScope`, `RowPrintWindow`; in `SettingsChanges.Snapshot()` and `SaveCore` through `SaveMoreOptions` |
| 23 | With "Only the newest email": one email per conversation goes on paper — the newest. With "Ask each time": the small question first, for one conversation with two or more emails and for ticked conversations. | Question **Print**: **This email** / **Whole conversation (4 emails)** · with ticks: **The newest email of each (5 emails)** / **Whole conversations (17 emails)** — **Print…** / **Cancel** | `EmailPrint.Pick`; `PrintScope`; a small dialog in `Views/PrintWindow.cs` |
| 24 | With "Windows' own": row 15 opens the Windows print window instead; everything else is the same. | Windows' words | `CoreWebView2PrintDialogKind.System` |
| 25 | Settings → Keyboard shortcuts lists the key. | "Ctrl+P" — "Print the open email, or the ticked ones" | `Views/SettingsWindow.xaml.cs` `FillKeys` (Ctrl+S is not in that list today; the build adds both lines) |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | Printing what you are writing is left out of the first build: the page Print uses is made from an email that exists (header lines with a date, the email file), not from the editor. Ctrl+P does nothing in a compose window, as today. |
| Reply | No | As New message. The email you are replying to can be printed from the reader as always; a printed email shows its quoted text as the email has it. |
| Reply all | No | As Reply. |
| Forward | No | As Reply. |
| Drafts | No | A draft kept on this PC has only **Open draft** and **Delete draft** in its right-click menu, and `EmailSaveActions.Of` leaves it out; Ctrl+P on it does nothing. A reply still being written inside a conversation is not printed with the conversation. A conversation that is only drafts on the server prints as it is — the same rule as Save. |
| The email window | Yes | ⋯ → **Print…**, the Print toolbar button when it is ticked, and Ctrl+P. The Print window opens over the email window. Same head as the main reading pane (`ReaderHeadView`), so no second build. |
| Right-click on an email | Yes | **Print…** under **Save email**, in every folder, Trash and Spam too. With several emails ticked: **Print the ticked emails…**. Not in the right-click menu inside the email's text (the web view's own menu) and not on a row's ⋯ of hover buttons — section 8. |
| The bar of ticked emails | Yes | A **Print** button after **Save**; also Ctrl+P. All ticked emails are one print job, each email on a new page; Magpie asks above 20 emails and stops at 100. |
| Ctrl+K | Yes | **Print email** (Ctrl+P; "Open an email first." when nothing is open) and **Printing settings**. |
| Settings | Yes | General → **PRINTING**: "Print a conversation as" and "Print window". Toolbar & buttons: a **Print** row in the list of toolbar buttons, switched off at first. Keyboard shortcuts: the Ctrl+P line. Three new search rows. |
| Mac | No | Not in the first build. The Mac app has no way from this page to paper yet (it makes no PDF either; `EmailPdf` is the Windows web view), the print call of its web view control has not been looked at, and nobody has run the Mac app yet — a print window has to be seen to be trusted. ⌘P is free there for File → Print… later. |

## 7. Settings it adds

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| Printing (the part itself) | General → PRINTING (`RowPrinting`) | — | print printing printer paper hard copy page pages ctrl+p |
| Print a conversation as | General → PRINTING (`RowPrintScope`) | **Every email in it** (your pick for Q57 becomes the default; the other two stay as choices: **Only the newest email**, **Ask each time**) | print conversation thread whole every newest last one email ask each time |
| Print window | General → PRINTING (`RowPrintWindow`) | **With a preview** (the other choice: **Windows' own**) | print window dialog preview pages windows own system printer |
| Print (a row in a list that exists) | Toolbar & buttons → the list of toolbar buttons | Off — the button is in ⋯ (with pick place-B: on) | the word "print" is added to the keywords of the existing Toolbar & buttons search rows |

Captions under the two rows:

| SrNo. | Row | Caption |
|---|---|---|
| 1 | Print a conversation as | "Each email starts on a new page. An email that is not part of a conversation is printed as it is." |
| 2 | Print window | "With a preview shows the pages before you print. Windows' own is the small window with the list of printers." |

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Printing from a compose window (a new message, a reply, a forward, a draft) | The print page is made from an email that exists. Nobody asked for it. |
| 2 | The Mac | Section 6, last row. |
| 3 | Print settings of Magpie's own: page numbers, a footer line, margins, font size, header lines on or off, background colours on or off | The print window is Microsoft's or Windows'; its own boxes do most of this. |
| 4 | Straight to the printer without a window ("quick print") | One wrong key would use paper. `PrintAsync` would do it later. |
| 5 | "Print this email" on the Details card of each email of a conversation | Would print one older email alone. Small, but a second way in; the Pages box and the setting cover it for now. |
| 6 | A Print line in the right-click menu inside the email's text, on the subject card, and on a row's ⋯ of hover buttons | Three more places to keep in step; the first build has five ways in. |
| 7 | Printing attachments, or a list with their sizes | Names only, as the PDF. |
| 8 | One sheet for several short replies | Each email starts on a new page because the PDF does. Changing it changes both. |
| 9 | Printing only the text you selected | The web view can do it (`ShouldPrintSelectionOnly`), but the print page is not the page you select in. |
| 10 | Remembering the Print window's size and place; a "Sent to the printer" line | The first is a nicety; the second cannot be known — section 9, doubt 2. |
| 11 | Printing a calendar event, a contact, or the Headers window | Not asked. |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | **Nothing here has been seen running.** There is no .NET SDK and no Windows in this session; nobody can run the Windows or the Mac app here. | The code facts in section 3 were read in this branch. Everything about the print window itself needs a try on your PC before you merge: that the preview draws inside Magpie's Print window at a size you can use, that it works on a page whose scripts are off, that Windows' own print window appears on the screen and not off it, that Ctrl+P reaches Magpie when the cursor is in the email's text. The CI runner has no printer: the smoke test can check that the page loads and that the print window is asked for, not that paper comes out. |
| 2 | `ShowPrintUI` tells Magpie nothing back — not "printed", not "cancelled". | So no "Sent to the printer" line, and Magpie's Print window cannot know when to close (row 16). Microsoft's page says a script Magpie adds itself runs even with the page's scripts off (`ExecuteScriptAsync`); whether the page's "after print" event fires for `ShowPrintUI` is not written anywhere I found. If it does, the window can close by itself; if not, Esc closes it. |
| 3 | I could not check whether the preview window has a link to Windows' own print window when it runs inside Magpie (Edge itself has one). | That is why "Windows' own" is a setting and not left to that link. |
| 4 | Background colours. The PDF is made with backgrounds on (`EmailPdf`: `ShouldPrintBackgrounds = true`). `ShowPrintUI` takes no settings: paper follows the print window's own "Background graphics" box. | On an email with coloured blocks, paper can differ from the PDF until that box is ticked. A style in the page could force colours, at the price of ink; not proposed. |
| 5 | If "Headers and footers" is ticked in the print window, its footer shows the page's address, `https://magpie.local/print-3.html`. | Harmless, odd to read. The address is how Magpie hands pages to its web view (`WebHost.Publish`). |
| 6 | **A gap found in Save while checking.** Save as PDF and Save as web page leave pictures from the internet out even after **Load images** was pressed for the open conversation (`EmailSaveActions.AllowRemote` does not know about it), and they do not count your own emails as trusted, which the reader does. | Print follows the reader (row 12), as SW1 said. To keep paper and PDF the same, the build would give Save the same rule: one "Fixed" line in the same release. Say so if Save should stay as it is. |
| 7 | Ctrl+S is skipped today while the cursor is in the email's text in the main window (`IsMailEditing()` counts the reader's web view). | Print is asked for most right there (click the email, press Ctrl+P), so row 5 makes Ctrl+P work there. Whether the key reaches Magpie from inside the web view is part of doubt 1. Giving Ctrl+S the same would be a separate small fix. |
| 8 | Old web view parts. `ShowPrintUI` needs Microsoft Edge WebView2 109 or newer; the page's style scopes need 111 (as the PDF does). | Windows 10 and 11 keep WebView2 up to date by themselves. On a PC that froze an old one, Print says it could not open the print window (row 19). |
| 9 | The limits (ask above 20 emails, stop at 100) are guesses. | One page holds every email with its pictures inside; a real try will say what a web view carries comfortably. |
| 10 | Each email on a new page uses a sheet per short reply. | The same as the PDF today. Listed in section 8. |
| 11 | Privacy — what leaves this PC. | The print job goes to the printer you pick; a network or cloud printer is outside the PC by its nature, and Windows keeps the job in its print queue until it is printed. Magpie sends nothing anywhere else. No picture is fetched that the reader would not fetch (row 12). The page is a file in Magpie's own render folder while the Print window is open and is deleted when it closes; if Magpie is stopped hard in between, the folder is emptied at the next start (`WebHost.Env`). |
| 12 | Outside permissions, costs, licences. | None. No new library (the print calls are in the WebView2 package Magpie already has), no service, no sign-in, no fee. |
| 13 | The queue table in `docs/ROADMAP-1.2.0.md` has no row for queue item 57 on this branch (its rows go 51, 53, 66 …). | This pull request leaves the roadmap alone, because several designs are prepared side by side and would collide in that file. The row has to be added when they are brought together. |
| 14 | Nothing found that makes the design impossible. | The riskiest part is row 15 / doubt 1. If the preview cannot be used inside Magpie's window, option window-B (Windows' own print window) is the fallback with the same build. |

## 10. Build notes

For after approval.

| SrNo. | Part | Notes |
|---|---|---|
| 1 | Core — new | `common/src/Magpie.Core/Mail/EmailPrint.cs`: every word of this design (`PrintWords` "Print…", `ButtonName` "Print", `ButtonTip`, `TickedWords`, `Title`, `BarText`, `MissingText`, `PicturesNote`, `GettingText`, `AskManyText`, `TooManyText`, `NeedsRuntime`, `NoPrintWindow`, the question's words, the choices of the two settings); `PrintScope` (Conversation = 0, NewestEmail = 1, Ask = 2) and `PrintWindowKind` (Preview = 0, System = 1); `PrintSettings` with `Normalise()` and `Clone()`; `Pick(groups, scope)` (which emails), `AskAbove` = 20, `MaxEmails` = 100, `ShowsPictures(setting, sendersTrusted, loadedInReader)`. |
| 2 | Core — changed | `Settings/AppSettings.cs`: `AppSettings.Printing` (+ `Normalise`, an old settings.json must load); `Appearance.ToolbarIds` gets `print` at the end (it stays out of `ShownWhenAdded`; with pick place-B it goes in). `EmailSaver.HtmlOfConversation`: an optional page title. With doubt 6 accepted: Save uses `EmailPrint.ShowsPictures` too. |
| 3 | Store | No table, no column; the schema number does not change. Nothing about printing is stored except the two settings. |
| 4 | Windows — new | `Services/EmailPrintActions.cs` (`RunAsync(owner, main, what, reader)`, `Line(...)` for the menus, `ShowUi` = the call that opens the print window, which the smoke test replaces; uses `EmailSaveActions.Of` and `EmailSaveActions.Loader`), `Views/PrintWindow.cs` (code-built), `ViewModels/SettingsPrinting.cs`. |
| 5 | Windows — changed | `ViewModels/ToolbarButtonVm.cs` (`Defs["print"]`), `Services/ReaderActions.cs` (`Run`, `ActionItem`), `Services/Icons.cs` (`print`, light and dark pair), `MainWindow.xaml` (`BulkPrint`), `MainWindow.xaml.cs` (`PrintLine`, `PrintEmail`, Ctrl+P, `OnListMenuOpened`, `OnBulkAction`), `Views/ThreadWindow.cs` (Ctrl+P), `MainWindow.Productivity.cs` (two commands), `Views/SettingsWindow.xaml` (`RowPrinting`, `RowPrintScope`, `RowPrintWindow`), `Views/SettingsWindow.xaml.cs` (`FillKeys`), `ViewModels/SettingsViewModel.cs` (`Index`), `ViewModels/SettingsChanges.cs` (`Snapshot()`), `ViewModels/SettingsMoreOptions.cs` (`SaveMoreOptions`), `ViewModels/ThreadViewModel.cs` (says whether Load images was pressed). The menus use Magpie's menu templates (`ReaderActions.IconItem`). |
| 6 | Tests | One `Release<version>Tests.cs` (the version `release_prep.py` works out), Core logic only: `EmailPrint.Pick` for the three scopes, one conversation and several, a line of one email; the limits and their words; the `ShowsPictures` table; `PrintSettings.Normalise` with bad values and with the block missing; a toolbar saved before gets `print` appended switched off, and `DefaultToolbar()` has it switched off; `HtmlOfConversation` with a title — header lines of every email, the page break between two, a blocked picture has no internet address in the page, no script in the page; the titles ("Print – …", "Print – 12 emails"). |
| 7 | Windows smoke test | New `windows/build/ProductivitySmoke/PrintSmoke.cs`, with `EmailPrintActions.ShowUi` replaced so no print window opens on the runner: Print… is in ⋯ and in the right-click menu; ticking it in the toolbar list shows the button; `BulkPrint` shows with ticks; Ctrl+K has the two lines; the Print window opens with its names, its page loads (`NavigationCompleted` succeeds) and holds the header lines of both emails of a test conversation; the missing-email line shows when the loader returns nothing for one; Close deletes the page file; the Settings rows exist. |
| 8 | Checks before the pull request | `dotnet test` (Core), `windows/build/publish.ps1` (build, `xaml_check.py` with 0 problems, `--check-refs`), then a try on the PC: doubt 1. |
| 9 | Version kind (design VB1) | A feature is added → **New** → **x**. `release_prep.py apply` works the number out; nobody types it. |
| 10 | CHANGELOG.md | Under `### New`: one line for Print (where it is, what is on the paper, the print window). With doubt 6 accepted, under `### Fixed`: pictures you loaded in the email are in the PDF too. `<!-- closes: #66 -->` in the section, and "Closes #66" in the pull request. |
| 11 | docs/FEATURES.md | One new row, next free SrNo.: Area "Print an email" · "Print… (⋯ above an email, right-click, the bar of ticked emails, Ctrl+P, Ctrl+K) puts the open email, the conversation or the ticked emails on paper through a print window with a preview; the pages are the ones a PDF is made from" · Since: the new version · Windows **Yes** · Mac **No**. |
| 12 | Project notes | A "Where things are" row for Print (PT1) in the notes file at the root of the repository, added by the build pull request, not by this design. |
| 13 | Windows / Mac | Windows only. No change under `macOS/`; the Mac builds the same version number without the feature, as it did for PDF in 25.0.0. |

## 11. As built (1 Jan 2027, 33.0.0)

Picks: **Q57-a** (the whole conversation; "Only the newest email" and "Ask each time" are the other choices of the setting), **place A** (Print… in ⋯, a toolbar button that starts switched off), **window A** (with a preview; "Windows' own" is the other choice). Place C is not built.

| SrNo. | Part of the design | As built |
|---|---|---|
| 1 | Every word and rule | Core `Mail/EmailPrint.cs`: `PrintScope`, `PrintWindowKind`, `PrintSettings` (= `AppSettings.Printing`), `Pick`, `Asks`, `AskChoices`, `AskAbove` 20, `MaxEmails` 100, `ShowsPictures`, `HasRemotePictures`, `Title`, `BarText`, the notes and messages |
| 2 | The page (row 10) | `EmailSaver.HtmlOfEmails(emails, title)`: the PDF's page, each email saying for itself whether its pictures from the internet are in; `HtmlOfConversation` calls it |
| 3 | Print… (rows 1 to 9, 12, 18, 23) | Windows `Services/EmailPrintActions.cs`: `RunAsync(owner, main, what, reader)`, `Line`, `AllowRemote`; the emails and the loader are Save's (`EmailSaveActions.Of` / `Loader`) |
| 4 | Magpie's Print window (rows 14 to 17, 19, 20) | `Views/PrintWindow.cs` (code-built; names `PrintBar`, `PrintNote`, `PrintAgainButton`, `PrintCloseButton`, `PrintWeb`): scripts off, a link on the page goes nowhere, one window at a time, the page's file is deleted on close; `PrintAskDialog` = the question of "Ask each time" |
| 5 | Where it is (rows 1 to 6, 25) | Toolbar id `print` (last in `Appearance.ToolbarIds`, not in `ShownWhenAdded`), `ToolbarButtonVm.Defs`, `ReaderActions.Run` / `ActionItem`, icon `print`, `MainWindow` `PrintLine` / `PrintEmail` / `BulkPrint` / Ctrl+P, `ThreadWindow` Ctrl+P, two Ctrl+K lines, `FillKeys` |
| 6 | Settings (row 22) | `ViewModels/SettingsPrinting.cs`, Settings `RowPrinting` / `RowPrintScope` / `RowPrintWindow` (saved through `SaveMoreOptions`, so in `Snapshot()` and `SaveCore`), three search rows |

**Different from the text above**

| SrNo. | Design | As built | Why |
|---|---|---|---|
| 1 | Doubt 6: Save as PDF and Save as web page get the reader's rule for pictures too | **Not built.** Save is as it was; only Print follows the reader (Load images, your own emails count as trusted) | Print was the item asked for; a change to Save is a second change and was not answered. So a PDF can lack pictures that the printed page has |
| 2 | Row 18: the question above 20 emails has **Print…** / **Cancel** | Windows' own question box: **OK** / **Cancel** | The same box Magpie's other questions use |
| 3 | Row 14: the title names the conversation | One conversation is named after its first email (the subject without "Re:") | Closest to the design's example |
| 4 | Row 16: the window might close by itself after printing | It stays open; **Close** or Esc closes it | The web view tells Magpie nothing back (doubt 2); not tried |
| 5 | Test note: a blocked picture has no internet address in the page | Its place holds an empty dot, so nothing is fetched; the address stays in the page as a note the page does not use — the same as in a saved web page and PDF | That is how the cleaned page is made today |
| 6 | Row 5: Ctrl+P not in a quick reply or a search box | Ctrl+P is skipped while the cursor is in a text box, a password box or a box you can type in; it works with the cursor in the email's text | — |

**Readings made (cloud session, no screen, no printer)**

| SrNo. | Check | Result |
|---|---|---|
| 1 | Core tests | 26 new (`Release3300Tests.cs`), all pass; one older test (`Release2100Tests`) lists the toolbar's switched-off buttons and now names Print too |
| 2 | App build, check program build | 0 warnings, 0 errors |
| 3 | XAML check, missing-assembly check | 0 problems |

**Not tried — needs a PC** (doubt 1 stands as written)

| SrNo. | What | Why it matters |
|---|---|---|
| 1 | That the print window with the preview opens over Magpie's Print window at a size you can use, on a page whose scripts are off | The whole feature depends on it. If it does not, "Windows' own" in Settings is the fallback |
| 2 | That Windows' own print window appears on the screen | The fallback has to work |
| 3 | That Ctrl+P reaches Magpie when the cursor is in the email's text | The key is asked for most right there |
| 4 | Paper: nothing was printed. The check program replaces the print window — the runner has no printer | It checks the page, the window and the lines, not the printer |
| 5 | The Print row in Settings → Toolbar & buttons and the new button's look | Not seen |

