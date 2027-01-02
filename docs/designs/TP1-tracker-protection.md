# TP1 — Tracker protection (queue Q68, issue #77)

**Design written 26 Dec 2026, shown 31 Dec 2026. Taken as approved with the recommended picks on 1 Jan 2027 — 1-A, 2-A, 3-A, 4-A — and built in 35.0.0.** Krishna said to proceed with every open pull request and named no pick; the other options are settings, as section 1 says, so a pick can still be changed in Settings (questions 1, 2, 4) or in a later release (question 3). What the build does differently from this page is in section 11. Nothing was seen in the Windows or the Mac app: the built page was looked at in a browser only.

Canvas: [open the canvas](https://claude.ai/artifact/BcDs1cLTFQ5SZgkbSLzxyx) (yours alone until you share it) · the same page as a file: `docs/designs/TP1-tracker-protection.html`

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | What is blocked while nothing is changed in Settings? | **A** Pictures wait until you ask (as today) and trackers stay blocked after you ask · **B** Pictures show at once, only trackers are blocked · **C** As A, and tracking additions are taken off links too | **A** |
| 2 | How do you see that something was blocked? | **A** A small chip on the email's own line · **B** A bar above the email · **C** Nothing shown | **A** |
| 3 | Where does the list of tracking services come from? | **A** A short list written for Magpie · **B** A public list (BSD 3-Clause licence) put inside Magpie | **A** |
| 4 | In Spam, should nothing from the internet load by itself? (Not asked — found while reading the code) | **A** Yes, with a switch · **B** No, leave Spam as today | **A** |

Answer in one line, as a comment on the pull request: `TP1 approved: 1-A, 2-A, 3-A, 4-A` — change a letter to pick another option. The canvas writes the line for you as you click.

A tracker is a picture (usually one nobody can see) that an email asks the sender's server for when you open it. The request tells the sender that you opened the email, when, and roughly where. TP1 recognises such pictures on this PC and does not ask for them — also when the email's other pictures are shown.

Questions 1, 2 and 4 follow the way your "Build" of 6 Dec 2026 was carried out: the recommended option is the default and the other options are settings. Question 3 is a build choice — only one list is inside Magpie.

### The answer (1 Jan 2027)

| SrNo. | Question | Taken | How |
|---|---|---|---|
| 1 | What is blocked | **A** | "Ask (block by default)" stays; trackers stay blocked after you ask. B and C are the settings "Always load" and "Take tracking additions off links" |
| 2 | How you see it | **A** | The chip. B and C are the setting "Show blocked trackers" |
| 3 | The list | **A** | 12 lines written for Magpie (section 11, row 6) |
| 4 | Spam | **A** | Nothing loads by itself in Spam; the switch "In Spam, load nothing from the internet" is on |

Krishna's words on 1 Jan 2027: "Pls proceed one by one of all PR in magpie." No pick was named, so the recommended one was taken for each question. The canvas and its HTML file still show the questions as they were asked.

## 2. What was asked

| SrNo. | Who, when | Words |
|---|---|---|
| 1 | Krishna, issue #77, opened 7 Oct 2026 | "Implement the approved Magpie Feature Design Plan (7 October 2026), phases B and C, in a feature PR based directly on main and separate from Update/Delete." |
| 2 | The same issue, the last item of its scope list | "local tracker protection" |
| 3 | The same issue, acceptance | "Native light/dark keyboard-accessible UI, core regression tests and WPF checks." |
| 4 | A comment on issue #77 from Krishna's GitHub account, 25 Dec 2026 (26 Dec in India). Its last line says the coding assistant wrote it | "Checked against `main` (27.1.0): 4 of the 11 parts are there, 5 partly, 2 not. PR #204 records the table in the roadmap and does not close this issue." |
| 5 | `docs/ROADMAP-1.2.0.md`, line 11 of the #77 table (26 Dec 2026) | Missing: "Telling a tracker from a picture: once pictures are allowed, tracking pixels load too. No cleaning of tracking links, no count of what was blocked" |
| 6 | The same roadmap section, piece 2 | "Tracker protection: tracking pixels and tracking links are recognised and stopped even where pictures are allowed" |

"Local" is read as: nothing is looked up on the internet to decide what a tracker is.

The plan of 7 Oct 2026 itself is not in the repository (the roadmap says so). The queue number 68 was given twice on 7 Oct 2026; this is the row "68 (plan)".

The eight pieces left of the plan, and where each stands on 31 Dec 2026:

| SrNo. | Piece | Where it stands |
|---|---|---|
| 1 | Mute a conversation | Designed in a pull request of its own (MU1, issue #61) |
| 2 | Tracker protection | **Designed here (TP1)** |
| 3 | Private notes and linked tasks | Designed in a pull request of its own (TN1, issue #72) |
| 4 | Today | Not designed yet |
| 5 | Attachment hub | Designed in a pull request of its own (AB1, issue #65) |
| 6 | Translate an email you received | Designed in a pull request of its own (TR1, issue #69) |
| 7 | Undo that survives a restart, and quick actions you make yourself | Not designed yet |
| 8 | Priority senders | Not designed yet |

Pieces 1, 3, 5 and 6 have designs of their own, opened as separate pull requests. This design was written without seeing them.

## 3. What Magpie has today

Read in the code of 27.1.0 on 26 Dec 2026. Nothing was run. The files that changed up to 28.0.0 (41 files: the new colours of both apps with their tests, checks and documents, and the roadmap) were looked at again on 31 Dec 2026: nothing in them changes this design — the code that blocks pictures, the pictures bar, the setting, the Mac's words and every roadmap line quoted in section 2 are the same. Brought up to date that day: the build notes (section 10, rows 2 and 8: the page's colour rules and the two new checks), the note about the drawings (doubt 14) and — nothing to do with 28.0.0 — one sentence about licence files (doubt 5; question 3, option B).

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | Pictures from the internet are held back until you allow them | `common/src/Magpie.Core/Mail/HtmlRenderer.cs` — `SanitizeBody(html, inlineImages, allowRemote, logFailure)`: a picture's address is swapped for an empty picture and counted; CSS `url(…)` and the `background` attribute are taken out | 1.0.0 (`docs/FEATURES.md` row 5) |
| 2 | The setting "Pictures from the internet": "Ask (block by default)" · "Always load" · "Never load" | `AppSettings.RemoteImages` (enum `RemoteImages`), Settings `RowImages` on General, search `Index` entry in `SettingsViewModel.cs` | CHANGELOG.md does not name the setting; the bar is named in 1.0.0 — Build 1 (27 Sep 2026) |
| 3 | The bar "Pictures from the internet are blocked to protect your privacy (N)." with **Load images** (this conversation, until another is opened) and **Always from this sender** | `windows/Magpie.App/Views/ReaderHeadView.xaml`; `ThreadViewModel` — `_imagesAllowedOnce`, `LoadImages`, `TrustSender`, `ImagesAllowed(rows)`; `AppSettings.TrustedImageSenders` | 1.0.0 — Build 1 (27 Sep 2026) |
| 4 | Address card line "Always show pictures from {who}" | `Mail/HoverMenus.cs` (line E8), `ThreadViewModel.TrustAddress` / `PicturesTrusted` | 3.0.0 (30 Sep 2026) |
| 5 | The rule for showing pictures: once for the conversation, or "Always load", or every sender of the conversation is on the list (your own emails count as trusted) | `ThreadViewModel.ImagesAllowed`; the same rule in `macOS/Magpie.Mac/ViewModels/ReaderViewModel.cs` | as 3 |
| 6 | **No place to see or remove a sender from that list** | `TrustedImageSenders` is only added to (`TrustSender`, `TrustAddress`, the Mac's `TrustSendersCommand`); no window lists it | — |
| 7 | **Once pictures are allowed, nothing is filtered** — a tracking pixel loads with the rest | `SanitizeBody` keeps every `http…` picture address as it is when `allowRemote` is true | as 1 |
| 8 | Blocking is done by patterns over the text of the HTML, after the sanitiser | `ImgSrc`, `CssUrl`, `BgAttr` in `HtmlRenderer.cs` (see section 9, doubt 1) | as 1 |
| 9 | What an email's page may load at all: pictures over http / https, nothing else — no fonts, stylesheets, scripts or frames from the internet; forms and scripts are removed | The page's content rule in `HtmlRenderer.BuildConversation`; `CreateSanitizer()` | as 1 |
| 10 | **The reader's web view has no request filter** | `Services/WebHost.cs` `InitAsync`, `MainWindow.xaml.cs` `InitWebAsync`, `Views/ThreadWindow.cs` `InitAsync`. A filter exists only in `Views/SecureMessageWindow.cs` and `Views/OfficePreviewWindow.cs` (`AddWebResourceRequestedFilter` + `WebResourceRequested`) | — |
| 11 | **Magpie's own code never asks a sender's server for a picture or a link.** Its internet requests are: finding mail-server settings (`ProviderPresets.LookupAsync`), sign-in (`OAuth`), AI (`AiProviders`, `ModelCatalog`, `AiService`), calendar (`GoogleCalendar`), contacts (`GooglePeople`), cloud files (`CloudFilesService`), the Gmail signature (`GmailSignature`), updates (`UpdateClient`, `UpdateService`, `MacUpdateService`, `ReleaseNotesWindow`) | `MailEngine.Http` and its users | — |
| 12 | An email's text and its own pictures come over the mail connection, not from the sender | `AccountSync.PrefetchWindowAsync`, `AccountSync.FetchBodyAsync`, `MailEngine.FetchBodyAsync`; `MessageBody.Images` / `ImagesComplete` and `MimeText.NeedsDownload` / `MissingPictures` are about pictures inside the email only | RL1 (store schema v7), DS1 |
| 13 | Downloading ahead of time, notifications and hover cards ask for no picture | `ThreadViewModel.WarmNeighboursAsync` builds the next pages in memory only; `TrayIcon.ShowBalloonTip` is text; `Services/HoverCard.cs` and `SubjectCard.cs` are text | — |
| 14 | **Save as PDF asks for the pictures again** when the sender is trusted or "Always load" is on | `Services/EmailSaveActions.cs` `AllowRemote(rows)`, `Services/EmailPdf.cs` (a second, hidden web view) | 25.0.0 (6 Dec 2026) |
| 15 | Save as web page keeps the internet addresses when pictures are allowed — they are asked for when the file is opened later | `Mail/EmailSaver.cs` `HtmlOf(row, mime, allowRemote)` | 25.0.0 (6 Dec 2026) |
| 16 | **Reply and Forward pass every internet picture on, trackers too** | `Mail/Composer.cs` `BodyForQuote` → `SanitizeBody(…, allowRemote: true)` | — |
| 17 | The writing window never loads internet pictures | `Mail/EditorPage.cs` — its content rule allows only pictures inside the page | — |
| 18 | A click on a link opens it in the browser, unchanged | Page script `hook` → message `link` → `ThreadViewModel.OnLink` → `Ui.OpenExternal`; Mac `ReaderViewModel.OnLink` → `Shell.OpenWeb` | — |
| 19 | Unsubscribe… opens the sender's page after asking | `ThreadViewModel.Unsubscribe` | — |
| 20 | Read receipts: Magpie can ask for one; **it never sends one** for an email you open | `Composer.cs` adds `Disposition-Notification-To` when `RequestReadReceipt`; `ComposeDefaults.AlwaysReadReceipt`. No code answers a receipt request | 15.0.0 (5 Nov 2026) |
| 21 | Spam is treated like any other folder for pictures | `ThreadViewModel.ImagesAllowed` has no folder check | — |
| 22 | The Mac: the same rule; "N pictures from the internet are hidden." with **Show pictures** · **Always show from these senders**; no request filter; **no Mac setting for pictures** | `ReaderViewModel.cs` (`ImagesText`, `LoadImagesCommand`, `TrustSendersCommand`), `MainWindow.axaml`, `Services/WebSurface.cs`; Mac Save Email passes `allowRemote: false` (`MacSaveEmail.cs`) | 8.0.0 (10 Oct 2026) |
| 23 | The picture choices stay on this PC: they are not in the accounts copy, they are in the settings backup | `AccountsCopy.SharedSettings` does not carry them; `SettingsBackup.cs` holds the whole settings file | 12.0.0, EX1 |
| 24 | Nothing tells a tracker from a picture | Searched Core and both apps for tracker, pixel, `utm_`. Found only: `Pixel` in `HtmlRenderer.cs` — the empty picture put in place of a blocked one — and two lines of words in Settings: the caption of the pictures setting, "Blocking them stops senders tracking when you open mail.", and the search line "Block remote images to stop tracking". (The code also says "tracked" of the links to cloud files Magpie keeps a record of — another thing.) No list of services, no `utm_` | — |

**The key question, answered:** Magpie never asks a sender's server for a picture unless a web view shows a page that allows it. That happens in five places only:

| SrNo. | When | Asked for by |
|---|---|---|
| 1 | After **Load images** — this conversation, until another is opened | The reader's web view |
| 2 | Every sender of the conversation is on the "always" list (or the emails are your own) | The reader's web view |
| 3 | "Always load" is chosen in Settings | The reader's web view |
| 4 | Save as PDF, when "Always load" is chosen or every sender of the emails being saved is on the "always" list (`EmailSaveActions.AllowRemote` — unlike the reader, it does not count your own emails as trusted) | The hidden web view of `EmailPdf` |
| 5 | A saved web page (.html), opened later in a browser — saved under the rule of row 4, one email at a time | That browser |

In all five, trackers load with the ordinary pictures. Not when an email is downloaded ahead of time, not in a notification, not in a hover card, not in the writing window.

## 4. Options

### Question 1 — what is blocked while nothing is changed in Settings

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | Today's "Ask (block by default)" stays. New: whenever pictures are shown — once, for a trusted sender, or with "Always load" — what looks like a tracker still stays blocked. Links are left alone (a switch, off) | The safest thing Magpie can do on its own. Nothing a user already has gets looser. Nobody's links change without them choosing it | Emails still open without their pictures until you click | **Recommended** |
| **B** | Pictures show at once ("Always load" becomes the choice for new installs); only trackers are blocked | Emails look right at once | Less private: a sender can still learn of an open through an ordinary picture that carries a code (section 9, doubt 2). Copies already installed keep "Ask" unless changed by hand | A setting: "Always load" + "Block trackers" |
| **C** | A, and "Take tracking additions off links" is on from the start | Cleaner links for everybody | A link that needs one of the additions would break for everybody. Most tracking links are redirect links, which cannot be cleaned at all | A setting: the switch |

### Question 2 — how you see it

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | A small chip on the email's own line, beside its date: "2 trackers blocked". A click opens a small card: what was blocked, and how to let it through | Sits on the email it is about. Quiet. One place for the main pane, the email window and the Mac (it is part of the page) | Easy to miss | **Recommended** |
| **B** | A bar above the email, like the pictures bar | Hard to miss | A second bar on most newsletters; pushes the email down; says it for the conversation, not for the email | A setting |
| **C** | Nothing on the email; one line in the Details card | No noise at all | You never learn it works, and letting a sender through is hidden | A setting |

### Question 3 — where the list comes from

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | A short list written for Magpie: the "opened" addresses of well-known newsletter and sales-mail services, one line each with the service's name | No licence comes with it. Small, readable, each line can be tested. The other two signs (invisible, carries your address) should catch much of what the list misses — not measured | Shorter than a public list; needs adding to with releases | **Recommended** |
| **B** | Start from the Simplify Email Tracker Blocker list (BSD 3-Clause, read 26 Dec 2026) | Much longer; kept up by others | Its copyright notice and licence text must ship with Magpie, and Magpie has no licence file of its own and no third-party notices file today — only one credits line in Settings → About (doubt 5). Its entries are browser patterns that must be converted and re-checked at every update | Possible later; needs a notices file first |
| — | EasyPrivacy, DuckDuckGo Tracker Radar, Disconnect, uBlock Origin's lists, AdGuard's lists | Very large | GPL or share-alike, or non-commercial only (section 9, doubt 5) | Ruled out |

### Question 4 — Spam

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** | In Spam, nothing from the internet loads by itself, whatever "Always load" or the sender list say. **Load images** still works for one conversation. A switch in Settings, on | A From address in Spam can be forged, so "always from this sender" is not safe there. A loaded picture tells a spammer the address is alive | One more rule to explain; one more switch | **Recommended** |
| **B** | Spam stays as today | Nothing to learn | "Always load" keeps answering spammers | A setting: the switch off |

## 5. How it behaves

For the recommended picks: 1-A, 2-A, 3-A, 4-A.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | Three signs make a picture from the internet a tracker. One is enough. All three are decided on this PC from the email's own HTML | Kinds in the card: "Known tracker" · "Invisible picture" · "Carries your address" | New `common/src/Magpie.Core/Mail/TrackerProtection.cs` — `TrackerKind`, `TrackerHit(Kind, Host, Service)`, `Classify` |
| 2 | **Known tracker:** the picture's host, and where the list says so its path, match a line of Magpie's list. Host and path are both checked, so a service's ordinary pictures still show | "Known tracker · {service name}" | `TrackerList` in the same file |
| 3 | **Invisible picture:** its `width` and `height` are both 2 or less, or one of them is 0 (attributes or its own style), or the picture — or anything it sits inside — is hidden by its own style (`display:none`, `visibility:hidden`, `opacity:0`) | "Invisible picture · {host}" | `TrackerProtection.IsInvisible` |
| 4 | **Carries your address:** the picture's address holds one of your addresses (every account and alias) — plain, percent-encoded, as base64, or as its MD5 / SHA-1 / SHA-256 | "Carries your address · {host}" | `TrackerProtection.CarriesAddress`; addresses from `MailEngine.MyAddresses` |
| 5 | Not a tracker: a picture inside the email; an ordinary picture with a size (a 600 × 1 line stays); a picture with no size in the HTML, from a host not on the list, without your address — Magpie cannot know its size without asking for it | — | — |
| 6 | A tracker's address is left out of the page altogether, so nothing can ask for it. A CSS background picture is checked for "Known tracker" and "Carries your address" (a background has no size to read) | — | `HtmlRenderer.SanitizeBody` takes a picture policy and returns the hits; the work moves from text patterns to the parsed HTML |
| 7 | Trackers stay blocked after **Load images**, for a sender on the "always" list, and with "Always load" | — | `ThreadViewModel.ImagesAllowed` stays as it is; the policy adds `BlockTrackers` |
| 8 | The pictures bar counts ordinary pictures only. An email whose only internet picture is a tracker shows no pictures bar — today you are asked to load it | "Pictures from the internet are blocked to protect your privacy (3)." (unchanged words, smaller number) | `RenderResult.BlockedImages` without trackers; new `RenderResult.Trackers` |
| 9 | A chip on the email's own line, beside the date, once its text is shown. It counts different addresses, so a picture used five times counts once | "1 tracker blocked" · "3 trackers blocked" · tip: "Magpie did not load these. Click to see them." | `HtmlRenderer` — a button `tp-c` beside the date, like the `dd` note; words in `TrackerText` |
| 10 | A click (or Enter) opens a card under the chip. It closes on a click outside and on Esc, like the Details card | Heading "Blocked in this email" · one line per tracker (rows 2–4) · footer "Decided on this computer. Nothing was looked up on the internet." | `HtmlRenderer.TrackerCard`; page script beside `rdToggle` / `rdCloseAll`; message `tpopen` |
| 11 | Only the host is shown, never the whole address — it holds your personal code | e.g. "Known tracker · Mailwave" · "Invisible picture · img.northwind.example" | `TrackerHit.Host` |
| 12 | Allow once: the trackers and pictures of this conversation load until another conversation is opened. The chip turns amber | Button "Allow once" · then chip "3 trackers allowed" · card heading "Allowed in this email" · button "Block again" · line "Until you open another conversation." | `ThreadViewModel._trackersAllowedOnce` (reset where `_imagesAllowedOnce` is); messages `tponce`, `tpblock` in `Services/ReaderHover.cs` `OnMessage` |
| 13 | Allow one sender for good: their trackers load whenever their pictures load. A list of its own, apart from "always show pictures" | Button "Always allow trackers from {who}" · toast "Trackers from {who} are allowed from now on." with "Undo" | `AppSettings.Trackers.AllowedSenders`; message `tpallow`; `MainViewModel.ShowLinkToast` |
| 14 | The card's last line opens Settings at the new rows | Link "Tracker protection settings" | Message `tpsettings` → `SettingsWindow.OpenAt("General", "RowTrackers")` |
| 15 | Reply, Reply all and Forward leave tracker pictures out of the quoted email, so your personal code is not passed on. Nothing is said — the writing window does not show internet pictures anyway | — | `Composer.BodyForQuote` uses the policy; a sender you allowed keeps them |
| 16 | Save as PDF and Save as web page leave trackers out too. An email file (.eml) stays the original, untouched | — | `EmailSaver.HtmlOf` / `HtmlOfConversation`, `EmailSaveActions.AllowRemote` → the policy |
| 17 | A second lock on Windows: the reader's web views, and the hidden one that prints PDFs, refuse every internet request that is not a picture the page was built to show | — | New `windows/Magpie.App/Services/ReaderGuard.cs`, used by `MainWindow.InitWebAsync`, `ThreadWindow.InitAsync`, `EmailPdf` |
| 18 | In Spam (decided by the folder of the copy that is shown) nothing from the internet loads by itself, whatever "Always load" or either sender list says. **Load images** still works for the conversation that is open; trackers stay blocked there too | Bar in Spam: "Pictures from the internet are blocked in Spam (3)." · "Load images" (no "Always from this sender") | `ThreadViewModel.ImagesAllowed` + `AppSettings.Trackers.HoldSpam`; `ReaderHeadView.xaml` |
| 19 | Links (switch, off): when you click a link, known tracking additions are taken off before it opens. The page is the same. A toast says so and offers the original | Toast "Opened without 2 tracking additions." · "Open original link" | New `Mail/LinkCleaner.cs` — `Clean(url)` → address + what was removed; `ThreadViewModel.OnLink`; `ShowLinkToast` |
| 20 | What is taken off: `utm_…`, `fbclid`, `gclid`, `dclid`, `gbraid`, `wbraid`, `msclkid`, `yclid`, `twclid`, `igshid`, `mc_eid`, `_hsenc`, `_hsmi`, `vero_id`, `oly_enc_id`, `oly_anon_id` — each checked again when written. Nothing else in the link changes: order, the rest of the additions, the part after `#` | — | `LinkCleaner.Names` |
| 21 | Never cleaned: the link that Unsubscribe… opens; `mailto:` links; a link copied with the right-click menu (the copy is the original). Redirect links of newsletter services are left exactly as they are — they cannot be shortened without asking the service | Settings caption (section 7) says so | `ThreadViewModel.Unsubscribe` does not call the cleaner |
| 22 | "Block trackers" off: everything is as today — no chip, no card, nothing left out of quotes or saved files | — | `TrackerSettings.Block` |
| 23 | Settings → General → "Senders you have allowed" → **Manage…** lists both lists with **Remove** — the first place to take a sender off the pictures list | Window "Senders you have allowed" · parts "Pictures always shown" · "Trackers allowed" · empty: "Nobody yet." · buttons "Remove" · "Close" | New `Views/AllowedSendersDialog.cs` (code-built) |
| 24 | Offline: the same — nothing is looked up. An email whose text is not on this PC yet has no chip until its text is here (that download is over the mail connection) | — | — |
| 25 | Gmail's copies of one email in several folders, Trash, and the email window: the decision is made from the email's text each time it is shown, so every copy gets the same answer. "Allow once" belongs to the reader it was clicked in | — | `ReaderPage.ContentFingerprint` includes the tracker choices, so a cached page is rebuilt when one changes |
| 26 | Several accounts: every account's addresses and aliases count as "your address". The sender lists belong to this PC, not to an account. A removed account's senders stay in the lists until removed in Manage… | — | `MailEngine.MyAddresses` |
| 27 | What is kept and what leaves this PC: nothing is stored about an email (no store change); the log gets counts only, never an address; the two sender lists are in the settings file (so in the settings backup, not in the accounts copy). Nothing is sent anywhere | — | `Log` lines without addresses |
| 28 | Keyboard and themes: the chip is a button reached with Tab; Enter or Space opens the card; Esc closes it and puts the focus back on the chip. Light and dark from the page's colour variables | Read aloud: "3 trackers blocked. Show details." | Page CSS in `HtmlRenderer` |
| 29 | "Show blocked trackers" set to "As a bar above the email" (pick 2-B as a setting): no chip; one bar for the conversation under the pictures bar. **Show** opens the same card on the first email that has any | "2 trackers blocked in this conversation." · "Show" · "Allow once" | `ReaderHeadView.xaml`, `ThreadViewModel.TrackerBarText` |
| 30 | Set to "Do not show" (pick 2-C as a setting): no chip and no bar; the email's Details card gets one line | "Trackers blocked: 2" · "Show" | `HtmlRenderer.DetailsCard` |
| 31 | The Mac gets the blocking, the chip and the card from the same page. It has no second lock and no Settings rows, so the card's settings link is left off there (a switch of `BuildConversation`, like `headersButton`) | Pictures line unchanged: "N pictures from the internet are hidden." (smaller number) | `ReaderViewModel.OnPageMessage` handles `tponce`, `tpblock`, `tpallow` |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | It is your own writing and your own signature; nothing in it is changed. The writing window never loads internet pictures (`EditorPage`) |
| Reply | Yes | Tracker pictures of the email you answer are left out of the quoted text (row 15) |
| Reply all | Yes | The same as Reply |
| Forward | Yes | The same; the people you forward to do not set off the original sender's tracker with your code. An email forwarded as a file is the original, untouched |
| Drafts | No | A draft is kept as written. A reply saved before TP1 keeps the quote it has |
| The email window | Yes | The same page and the same chip; "Allow once" belongs to that window (`ThreadWindow` has its own `ThreadViewModel`) |
| Right-click on an email | No | The list does not know whether an email has trackers until its text is on this PC and shown; the first build stores nothing about emails. The chip and its card do the work |
| The bar of ticked emails | No | The same reason; there is nothing to do to many emails at once |
| Ctrl+K | Yes | "Tracker protection settings" · "Senders you have allowed" · "Show blocked trackers" (for the open email; greyed with "Open an email with blocked trackers first.") |
| Settings | Yes | General, under "Pictures from the internet": the rows of section 7; found by search |
| Mac | Partly | Blocking, the chip and the card come with the shared page. No Settings rows (the Mac has no pictures setting today), no second lock, no link cleaning. Nobody has run the Mac app |

## 7. Settings it adds

All on Settings → General, under "Pictures from the internet". Each is added to `SettingsChanges.Snapshot()` and `SaveCore`, to the search `Index`, and handled in `Normalise()`.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Block trackers** — "Hidden pictures that tell a sender you opened their email stay blocked, also when pictures are shown." | General, `RowTrackers` | On | tracker tracking pixel spy opened read privacy hidden picture beacon |
| **Show blocked trackers** — "On the email (a small chip)" · "As a bar above the email" · "Do not show" | General, `RowTrackerNotice` | On the email (a small chip) | tracker chip bar count blocked notice show hide |
| **Take tracking additions off links** — "Removes the extra codes shops and newsletters add to a link (utm_source, fbclid and the like) before it opens. Links that go through a newsletter service first are left as they are." | General, `RowLinkCleaning` | Off | link clean tracking utm fbclid gclid url strip privacy |
| **In Spam, load nothing from the internet** — "Emails in Spam show their pictures only after Load images, whatever is chosen above." | General, `RowSpamPictures` | On | spam junk pictures images load block |
| **Senders you have allowed** — button "Manage…" | General, `RowAllowedSenders` | Both lists as they are | trusted senders always pictures trackers allowed list remove |

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | A mark in the email list, a search word, "N trackers blocked this month" | Needs results stored per email; the first build stores nothing |
| 2 | Guessing from a "long code" in a picture's address | It would block ordinary pictures too; the three signs are exact |
| 3 | Shortening redirect links, or a card that says where a link really goes | Cannot be done without asking the newsletter service — that tells it you clicked |
| 4 | Fetching pictures through a relay so the sender never sees your address | Needs a server someone runs and pays for; not "local" |
| 5 | Getting a newer list from the internet | The list comes with releases; no extra request from Magpie |
| 6 | Pictures hidden by a rule in the email's stylesheet (only the picture's own style, and that of what it sits in, is read) | Needs the email's stylesheets worked out; rare next to the three signs |
| 7 | Mac: Settings rows, the second lock, link cleaning | The Mac has no pictures setting and no request filter today; nobody has run the Mac app |
| 8 | Cleaning links you paste while writing | Your own writing is not changed |
| 9 | Android | There is no Android app |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | **Today's blocking may have gaps.** The patterns of `HtmlRenderer` (`CssUrl`, `ImgSrc`) were tried on their own in a small script. They did not match: a CSS background picture whose address has two parts joined by `&`; a CSS address that starts with `//`; `image-set(…)`; a picture tag with a `>` inside an earlier attribute. If the cleaned HTML reaches the patterns in those shapes, such a picture loads **while pictures are blocked**. Not run inside Magpie; the sanitiser's real output was not produced. The one existing test covers the simple case only (`MailLogicTests.cs`). **Review, 26 Dec 2026:** the three patterns were run again in a script of their own, with the same four misses, and a fifth: a `background` attribute whose address starts with `//`. The reading page is served from an https address (`WebHost.Publish`), so an address that starts with `//` would be asked for over https. That, too, is read from the code and not run inside Magpie. **Looked at again, 31 Dec 2026:** `SanitizeBody` and the three patterns are the same in 28.0.0 — that release changed only colours in this file. They were copied again into a script of their own (two regex engines, neither of them .NET's) and tried: the ordinary shapes (a picture tag, a CSS background, a `background` attribute) were blocked and the same five were missed. This is still the patterns alone, not Magpie: the sanitiser was not run, so whether an email's HTML reaches the patterns in those shapes is not known | TP1 moves the blocking to the parsed HTML and adds the second lock, which closes them. The first tests of the build show whether they are real. If you want them fixed earlier as a bug-fix release of their own, say so |
| 2 | **Local protection has a limit.** Once any picture from a sender loads, that sender can learn of the open — a picture of normal size with a personal code that is not your address looks like any other picture. TP1 stops the usual, recognisable trackers. Only keeping pictures off stops all of them | The words on screen never promise more than "trackers blocked"; Settings keeps "Ask (block by default)" as the default (pick 1-A) |
| 3 | An invisible picture is not always a tracker (old newsletters use empty 1 × 1 pictures to space things). Blocking one harms nothing, but the number on the chip can be higher than the real trackers | The card names the kind honestly ("Invisible picture") |
| 4 | Magpie's own list starts short and misses services. How many lines it starts with is not fixed here | The other two signs should cover much of the rest — nobody has measured how much; lines are added with releases |
| 5 | **Licences of public lists, read 26 Dec 2026:** EasyList / EasyPrivacy — GPL v3 or Creative Commons share-alike; DuckDuckGo Tracker Radar — Creative Commons, non-commercial, share-alike; Disconnect's lists — the same; uBlock Origin's and AdGuard's lists — GPL v3; ClearURLs (link rules) — LGPL v3; Simplify Email Tracker Blocker list and MailTrackerBlocker — BSD 3-Clause; the Ugly Email extension — MIT, with no licence file found beside its tracker list. **Magpie has no licence file of its own and no third-party notices file.** What it has: one credits line in Settings → About ("Fonts: IBM Plex (SIL Open Font License). Mail engine: MailKit / MimeKit (MIT).") and the fonts' licence text in the repository (`windows/Magpie.App/Assets/Fonts/OFL-LICENSE.txt`), which is not put into the program. Found while checking on 31 Dec 2026, not part of this design: the Windows program and its installer carry no licence file for the fonts or for 7-Zip (LGPL; its `7z.exe` and `7z.dll` go inside the Windows program for Send with Magpie). The build workflow copies 7-Zip's `License.txt` beside those two files, but the project file puts only the two files into the program, and the installer's own files are the program, `README.md` and `CHANGELOG.md`. The Mac build copies `7zz` into the app with no licence text either (`macOS/build/build.sh`). The credits line does not name 7-Zip — read in the Settings page, the project file, the installer script, the build workflow and the Mac build script; not built | GPL and non-commercial data should not go inside Magpie before you decide what licence Magpie has. I am not a lawyer; this is what the files say. Each was looked up again in review on 26 Dec 2026, on the project's own page, and reads the same |
| 6 | The second lock was not tried. Microsoft's documentation (Microsoft Learn, WebView2 reference for `AddWebResourceRequestedFilter`, read 26 Dec 2026) says the older filter call reaches the main page and frames of the same origin only, and names a newer form for all frames; Magpie's WebView2 package (1.0.4191.47) is newer than the one that added it (1.0.2365.46). Each email sits in its own frame; those frames are made with `allow-same-origin` (`HtmlRenderer.BuildConversation`), so the older call may already reach them — not tried. Whether a request that is redirected is seen again is not known either | Found out in the first hour of the build; the page-level blocking (row 6) does not depend on it |
| 7 | The sanitiser library's hooks for working on the parsed HTML (`PostProcessNode`, `FilterUrl`, `PostProcessDom`) were read in its public source of today, not in the version Magpie uses (9.2.1039) | If they differ, the HTML is parsed once more after sanitising — slower, same result |
| 8 | WebView2 has a tracking prevention of its own, on by default (Microsoft Learn, WebView2 reference for `EnableTrackingPrevention`, read 26 Dec 2026). It is made for websites. Whether it does anything for pictures in emails was not looked at; Magpie's code does not set it | TP1 does not rely on it |
| 9 | Taking additions off a link can break it on a site that needs one | Off by default; the list is short; "Open original link" is in the toast; Unsubscribe… is never cleaned |
| 10 | A picture you can see that carries your address is left out of a Reply or Forward quote as well | Say if forwards should keep those |
| 11 | The Mac has no request filter in the code read (`Services/WebSurface.cs`) and no Settings page for pictures. The card's buttons need the Mac's page-message handler. Nobody has run the Mac app | The Mac part is the smallest possible; it can also wait |
| 12 | The Spam rule (question 4) was not asked for | Pick 4-B to leave it out |
| 13 | "Tracker" as the word on screen | Alternatives: "spy pixel", "tracking picture". The design uses "tracker" everywhere |
| 14 | Nothing here was run: there is no .NET SDK in this session, and nobody can run the Windows or the Mac app here. Everything in section 3 is read from the code. The pictures on the canvas are drawings made before the new colours of 28.0.0: they still have the teal of 27.1.0 | — |
| 15 | Costs, outside permissions, accounts: none. No new sign-in, no service, no key | — |

## 10. Build notes

For after approval.

| SrNo. | Part | Notes |
|---|---|---|
| 1 | Core, new | `Mail/TrackerProtection.cs` (`TrackerKind`, `TrackerHit`, `PicturePolicy` = allow pictures / block trackers / your addresses / allowed sender, `Classify`, `IsInvisible`, `CarriesAddress`, `TrackerList`, `TrackerText` = every word), `Mail/LinkCleaner.cs` (`Clean`, `Names`), `Settings/TrackerSettings.cs` (`AppSettings.Trackers`: `Block` true, `Notice` Chip / Bar / None, `CleanLinks` false, `HoldSpam` true, `AllowedSenders` capped at 500; `Normalise()` so an old settings file loads) |
| 2 | Core, changed | `HtmlRenderer.SanitizeBody` (policy in, hits out; blocking on the parsed HTML — this also replaces `ImgSrc` / `CssUrl` / `BgAttr` for the "pictures blocked" case), `RenderMessage.Trackers`, `RenderResult.Trackers`, the chip and `TrackerCard` in `BuildConversation`, page script and messages `tpopen` / `tponce` / `tpblock` / `tpallow` / `tpsettings`; `ReaderPage.ContentFingerprint`; `Composer.BodyForQuote`; `EmailSaver.HtmlOf` / `HtmlOfConversation`. Since 28.0.0 the page has rules for its colours, and the chip and the card follow them: words take `--link`, `--accent` is a fill only (`Release2800Tests` checks the page for that) |
| 3 | Store | No table, no column, **the schema number stays 11**. Nothing about an email is kept |
| 4 | Windows | `ThreadViewModel` (`_trackersAllowedOnce`, the policy, Spam in `ImagesAllowed`, `OnLink` + cleaner), `Services/ReaderHover.cs` `OnMessage` (new messages), new `Services/ReaderGuard.cs` (request filter; `MainWindow.InitWebAsync`, `ThreadWindow.InitAsync`, `EmailPdf`), `Services/EmailSaveActions.cs`, `Views/ReaderHeadView.xaml` (the bar of pick 2-B and the Spam words — app-level resources only), new `Views/AllowedSendersDialog.cs`, Settings rows `RowTrackers` / `RowTrackerNotice` / `RowLinkCleaning` / `RowSpamPictures` / `RowAllowedSenders` + `SettingsViewModel` + `SettingsChanges.Snapshot()` and `SaveCore` + `Index`, three lines in `MainWindow.Productivity.cs`, an icon `tracker` in `Icons.All` (light and dark pair) |
| 5 | Mac | `ReaderViewModel.OnPageMessage` (three messages), the smaller count in `ImagesText`. No Settings rows, no second lock. One test in `Magpie.Mac.Tests` for the messages. Said as "not run by anybody" until you have tried it |
| 6 | Tests (Core logic, one file) | `Release<version>Tests.cs`: each sign alone; what is not a tracker (600 × 1 line, a picture inside the email, an ordinary picture); your address plain / encoded / base64 / hashed, for every account; trackers stay out with pictures allowed; ordinary pictures stay in; **the five shapes of doubt 1 with pictures blocked**; the quote of a reply and of a forward; the saved web page; allowed once / allowed sender / blocked again; Spam; the link cleaner (order kept, `#` part kept, nothing else touched, Unsubscribe never); chip words for 1 and many; `Normalise()` with an old settings file; nothing in the log holds an address |
| 7 | Windows smoke test | `TrackerSmoke.cs`: a conversation with one known tracker, one invisible picture and one ordinary picture, all pointing at a listener on this machine. With pictures allowed the listener must get the ordinary picture and **must not** get the other two; the chip must read "2 trackers blocked"; after "Allow once" all three arrive; the Manage… window lists and removes a sender; light and dark |
| 8 | Checks | `windows/build/xaml_check.py` (0 problems) — with the two checks 28.0.0 added: `theme-contrast` (a new text colour on a new surface gets a line in `THEME_PAIRS`) and `theme-role` (a fill such as `Brush.Accent` is never the colour of words; words use `Brush.Accent.Text`) — `--check-refs`, theme parity if a brush is added, 0 warnings |
| 9 | Version kind (VB1) | New feature → **x** (the first number goes up). `release_prep.py apply` works the number out — never typed |
| 10 | CHANGELOG.md | Under `### New`: what the user gets (trackers stay blocked; the chip; allow once or one sender; the list of allowed senders). Under `### Changed`: replies, forwards and saved files leave trackers out; Spam. `<!-- closes: -->` stays empty — the pull request says "Refs #77" |
| 11 | `docs/FEATURES.md` row | Area "Tracker protection" · "Hidden tracking pictures stay blocked even when an email's pictures are shown; a chip on the email says how many and lets you allow them once or for one sender; tracking additions can be taken off links (Settings, Windows)" · Windows Yes · Mac Yes only if the Mac part ships, else Not yet |
| 12 | The project's notes file | One row in "Where things are" for TP1 |
| 13 | Order of work | 1 the tests of doubt 1 against today's code · 2 Core (signs, list, policy, page) · 3 Windows reader and second lock · 4 quotes and saved files · 5 Settings and Manage… · 6 links · 7 Mac · 8 smoke test |

## 11. What was built (35.0.0; built 1 Jan 2027, brought up to date with `main` on 2 Jan 2027) and where it differs

Checked in a Linux session: the Core tests, the Windows build (0 warnings), the XAML check, the missing-assembly check, the Mac build and the Mac tests. **Neither app was run.** The built page was opened in a browser (Chromium), light and dark: the chip, the card, "Allow once", the bar and "Do not show" were seen there, and with trackers blocked that page asked for none of the three test trackers.

| SrNo. | Row or part | What the build does | Why |
|---|---|---|---|
| 1 | Doubt 1 (gaps in today's blocking) | **Three of the five shapes were real** in 29.0.0, run against the real sanitiser: a CSS background address with `&`, a CSS address that starts with `//`, a `background` attribute that starts with `//` (the first two also inside a `<style>` element). `image-set(…)` and a `>` inside an earlier attribute were not: the sanitiser drops the first and rewrites the second. All are blocked now, on the parsed HTML | The tests of build note 13, step 1 |
| 2 | Row 17, the second lock | It refuses (a) everything from the internet that is not a picture, always; (b) every internet picture while no email of the page shows its pictures; (c) with pictures shown and trackers blocked, a picture whose address alone makes it a tracker (the list, or your address). It does **not** keep a list of "the pictures this page was built to show" | A picture that a site sends on to another address (a redirect) would not be on such a list and would break, and nobody could try WebView2 here. The lock fails open: if it cannot be set, the reader works as before and one line goes to the log |
| 3 | Row 17, doubt 6 | **Still not tried.** The filter uses the newer form for all frames and falls back to the older one. Whether it sees the requests of the email frames, and redirected requests, is not known | Needs a Windows PC |
| 4 | Row 13 | "Always allow trackers from {who}" is offered on Windows only. The address is never taken from the page: it must be the sender of an email of the open conversation, and not you | The Mac has no window to take a sender off the list again |
| 5 | Rows 12, 18 | "Allow once" also works in Spam: it is a click, not "by itself". After **Load images** in Spam, trackers stay blocked | Row 18 does not say which; this is the reading taken |
| 6 | Question 3, doubt 4 | The list has 12 lines: Mailchimp, Mailchimp Transactional, SendGrid, HubSpot, Salesforce Marketing Cloud, Amazon SES, Google Analytics, Streak, Constant Contact, Mixpanel, Mailtrack, Yesware. Written from memory; only the Amazon SES host was confirmed on the vendor's own pages. Each line is a tracking-only host or has a path, so a wrong line cannot block an ordinary picture of that service. Mailgun is not in it (its pixel sits on the sender's own domain) | A line that was only "probably right" (Substack) was left out |
| 7 | Words not in section 5 | "Magpie loaded these. Click to see them." (tip of the amber chip) · "Trackers from {who} are always allowed." (card footer for a sender on the list; that card has no "Block again" — removing is in Manage…) · the caption "Pictures always shown · Trackers allowed" under "Senders you have allowed" · "Remove {address}" read aloud | The design had no words for these places. Say if you want others |
| 8 | Row 4 | When several signs fit, the card names one: known tracker, then carries your address, then invisible. Base64 is decoded and searched, so your address is also found inside a longer code | The design did not say |
| 9 | Row 16 | A Spam email's pictures do not stay in a saved PDF or web page by themselves while the Spam switch is on | The same rule as the reader |
| 10 | Row 22 | With "Block trackers" off there is no chip and nothing is left out; parts (a) and (b) of the second lock still apply | They refuse only what the page was not built to show |
| 11 | Row 31, the Mac | Blocking, the chip, the card, "Allow once" and "Block again". No "Always allow", no settings, no link cleaning, no second lock. The Mac always shows the chip. No Mac test for the two messages: the Mac reader cannot be made in a test without the whole engine | — |
| 12 | Build note 7, the smoke test | `TrackerSmoke.cs` checks the Settings rows, the Manage… window, the bars, the built page ("2 trackers blocked", no tracker address) and the lock's decisions, in light and dark. **It has no real web view asking a listener**: no smoke test drives a reader web view to a loaded page yet | Left out rather than guessed; a test that fails now and then costs more than it tells |
| 13 | Row 13, the toast | An email window's toasts ("allowed from now on", the link note) show in the main window | That is where toasts are |
| 14 | Known and open | A long sender name wraps onto two lines beside the chip at a narrow width (the delete-date note in the same place does the same). Pictures still arriving for a conversation you just left can be refused by the next page's rule; the page is sent again once if that happens within 60 seconds. A saved PDF no longer loads a font from the internet |  |
| 15 | Print (design PT1, 33.0.0) — it reached `main` while this was built; the design has no row for it | The page **Print…** shows is built under the same policy as a saved PDF (rows 16 and 17): trackers are left out unless the sender's are allowed for good, and the Print window has the second lock. A Spam email's pictures are on the paper only after **Load images** (row 18), as in the reader. After "Allow once" the pictures are on the paper, as the reader shows them (that button takes the Load images bar away, so there would be no way to print them), but the trackers it let through are not printed: the paper asks the internet for none of them a second time. The Print window's note "Pictures from the internet are left out…" counts ordinary pictures only, as the pictures bar does (`EmailPrint.PicturesLeftOut`). With "Block trackers" off the page and the note are as 33.0.0 made them. The lock on the Print window would refuse a font an email asks the internet for, as in the reader and for a saved PDF (row 14); whether 33.0.0 ever loaded such a font for the paper is not known — not tried | Print builds its page with the same code as a saved PDF, and its window asks the internet for what is on the page — without this, printing an email would have loaded its trackers. Joined on 2 Jan 2027 when `main` was merged in; **not asked — say if the trackers should print after "Allow once" too** |
| 16 | Row 3, a picture hidden by a style | `visibility` is read the way a browser reads it: the nearest element that names it decides, the picture itself first. A picture that says "visible" inside something hidden is an ordinary picture; display:none and opacity:0 still hide everything inside them; "collapse" counts as hidden. As before, only `style` attributes are read — not the email's stylesheet, and not the `all:` shorthand | Found by the Codex review of 2 Jan 2027: the first build called every picture inside a `visibility:hidden` element invisible, so a template that hides a block and shows one part of it again lost that picture |

