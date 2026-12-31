# EW1 — Exchange accounts on an organisation's own server (queue Q62, issue #71)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/KxX6uMcCaR2ALfUoPwaHYk) (yours alone until you share it) · the same page as a file: `docs/designs/EW1-exchange-ews.html`

## 1. What you need to decide

The short answer first:

- **EWS itself: do not build it now.** It is a second mail engine beside the one Magpie has, and nobody can try it: there is no Exchange server in CI, in this session, or (as far as this document knows) with you.
- **What can be done small:** an Exchange mailbox whose organisation allows IMAP already works in Magpie through **Other email**. Magpie can make that easy to find, fill in Exchange's usual settings, and say in plain words what to do when the server says no.

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Do you have a mailbox on an organisation's own Exchange server to try with? Which version (2016, 2019 or Subscription Edition), and is IMAP turned on there? | **1-A** Yes, and IMAP is on · **1-B** Yes, but IMAP is off or I do not know · **1-C** No mailbox | No recommendation: it is a fact only you know. The canvas starts on 1-C, the safe guess. Without a mailbox nothing in this design can be tried by anybody. |
| 2 | Which way for Exchange? | **2-A** No EWS: an Exchange way in to the address-and-password form, with Exchange's usual settings and plain help when the server says no (small) · **2-B** EWS for mail as a second kind of account (very large) · **2-C** Leave it parked | **2-A**. With answer 1-B, option A cannot bring your own mailbox into Magpie; only B could, and I would still not start B before its groundwork has a design of its own. |
| 3 | Only with 2-A: where does the Exchange way in sit? | **3-A** Its own line on the first page of Add account · **3-B** No new line: inside **Other email** | **3-A** |

How to answer: one line such as `EW1 approved: 1-C, 2-A, 3-A`. With 1-A or 1-B, add the Exchange version after it.

The queue: with 2-A or 2-C the EWS part of item 62 stays in the queue, parked, with this document as the reason. Say "rejected" if you want it out.

## 2. What was asked

| SrNo. | What | Words |
|---|---|---|
| 1 | Issue #71, "[Q62] Exchange / EWS accounts", opened 7 Oct 2026, label `1.2.0` | "Queue item #62 (no design yet). Sign in to on-premises Exchange (EWS) for mail; later calendar. Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 2 | Who and when | Opened automatically from Krishna's chat of 7 Oct 2026. No comment on the issue since. |
| 3 | The roadmap | `docs/ROADMAP-1.2.0.md` has no line for queue item 62 on this branch. Its one mention is line 242, under the 7 Oct 2026 workspace plan: "Out of this issue by its own text: … Exchange / EWS …". |
| 4 | Not said anywhere | Which Exchange server, which version, whose mailbox. |

The words used below:

| Word | Meaning |
|---|---|
| Exchange Server ("on-premises") | Microsoft's mail server that an organisation runs itself, on its own machines. It is not Outlook.com and not Microsoft 365. |
| EWS | Exchange Web Services: the way a program asks an Exchange server for mail, calendar and contacts over the web. |
| IMAP / SMTP | The two standard ways to read and to send mail. All of Magpie's mail goes through them today. |
| Autodiscover | The Exchange service that tells a program where its server is, from the email address. |
| NTLM / Kerberos | Windows ways to prove who you are with the organisation's user name and password. |

## 3. What Magpie has today

All of this was read in the code at 27.1.0 on 26 Dec 2026. Nothing was run. The files that changed up to 28.0.0 were looked at again on 31 Dec 2026: nothing in them changes this design; the roadmap's line about Exchange moved from line 215 to 242 and is corrected here, and doubt 13 in section 9 is new (the pictures on the canvas keep the colours Magpie had before 28.0.0).

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | Three kinds of account, every one of them IMAP + SMTP: Gmail, Microsoft, Imap | `common/src/Magpie.Core/Models/Account.cs`: `AccountKind`, `Account.ImapHost` / `ImapPort` / `SmtpHost` / `SmtpPort` / `UserName`. There is no field for the web address of a server or for a Windows domain | 1.0.0 (27 Sep 2026: "Gmail / Microsoft 365 / IMAP accounts with OAuth") |
| 2 | Any mailbox with IMAP and SMTP can be added with its address and password. That includes an Exchange server whose administrator turned IMAP on. Nobody has tried that | Windows `ViewModels/AddAccountViewModel.cs` (`AddWithPassword`, `BuildAccount`); Mac `ViewModels/AddAccountViewModel.cs` | 1.0.0 on Windows, 8.0.0 on the Mac (10 Oct 2026) |
| 3 | Add account opens on five lines: Sign in with Google, Sign in with Microsoft, Yahoo Mail, iCloud Mail, Other email ("Zoho, Rediffmail, Fastmail, work mail… (address and password)") | `common/src/Magpie.Core/Auth/SignInFirst.cs` (`StartChoice`, `Buttons`, `KindOf`); Windows `ViewModels/AddAccountSignIn.cs` (`Start`, `StartButtons`) and `Views/AddAccountWindow.xaml` (`StartButtonList`, filled from the list); Mac `Views/AddAccountWindow.axaml` (`StartPanel`: five fixed buttons) | 27.0.0 (13 Dec 2026) |
| 4 | A line of help above the password form for the kinds that need one (Yahoo, iCloud) | `SignInFirst.FormHint(StartChoice)`; `AddAccountViewModel.FormHint` / `ShowFormHint` | 27.0.0 |
| 5 | Server settings found by themselves: a list of well-known providers, then the Thunderbird list and the domain's own `autoconfig` page. If nothing is found: `imap.<domain>` on 993 and `smtp.<domain>` on 465, with "Couldn't find settings automatically — please check them below." For an Exchange server these guesses seldom fit: Microsoft's example name is `mail.<domain>`, and Exchange sends on port 587 with STARTTLS, not 465 (sources 9 and 10 in section 9) | `common/src/Magpie.Core/Mail/ProviderPresets.cs` (`Known`, `Apply`, `LookupAsync`, `ParseAutoconfig`); `AddAccountViewModel.FillServersAsync` | 1.0.0 (`docs/FEATURES.md` row 1) |
| 6 | Both servers are checked before an account is added. A failure reads "Incoming (IMAP): …" or "Outgoing (SMTP): …", then for example "Wrong user name or password: " followed by the server's own words, or "Can't reach the server (…). Check the host name, port and your connection." A check that takes longer than 60 seconds ends with "Cancelled or timed out." and names no side | `common/src/Magpie.Core/Mail/Connector.cs` (`TestAsync`, `AuthenticateAsync`, `Friendly`); the 60 seconds are in `AddAccountViewModel.AddWithPassword` | Not said in CHANGELOG.md |
| 7 | Microsoft sign-in is for Outlook.com and Microsoft 365, and it is IMAP + SMTP too (permissions `IMAP.AccessAsUser.All`, `SMTP.Send`). No EWS | `common/src/Magpie.Core/Auth/OAuth.cs` (`ConfigFor`), `ProviderPresets.cs` (`outlook.office365.com`), `docs/SIGN-IN-SETUP.md` line 40 | 1.0.0 |
| 8 | One class keeps a mailbox in step with this PC, and it is written for IMAP only: 1,720 lines, about 175 of them name an IMAP type or call (between 160 and 195, by how one counts), 25 of its methods take IMAP types | `common/src/Magpie.Core/Mail/AccountSync.cs` (`AccountSync`, `ImapLease`, `SyncFolderAsync`, `FlushPendingOpsAsync`, `IdleAsync`) | 1.0.0 |
| 9 | The engine holds that class directly. Core has no interface for "a mail server"; its only interfaces are `IKeyStore`, `ISecretProtector`, `IAiProvider`, `ICloudFileAuthorization`, `ICloudExistingFileAuthorization` | `common/src/Magpie.Core/MailEngine.cs` (`_syncs` is a dictionary of `AccountSync`; `StartAccount` does `new AccountSync(…)`; the class `Connector` is named in 13 files of Core, Windows and the Mac beside its own: five reach a server through the engine's `Connector` property (the accounts copy, and Add account in both apps), two are the engine and the sync class themselves, six only use its error words, `Connector.Friendly`) | — |
| 10 | Only sending can be swapped: the engine takes a "send this message" function | `MailEngine.cs` (`_sendMessage`, default `Connector.SendAsync`) | Not said |
| 11 | The store knows an email by the number its IMAP server gives it | `common/src/Magpie.Core/Storage/MailStore.cs` (`SchemaVersion = 11`; `messages.uid INTEGER NOT NULL`, `UNIQUE(folder_id, uid)`; `folders.uidvalidity` / `uidnext` / `modseq`; `pending_ops.uid` + `uidvalidity`, with the Message-ID as the way back); `Models/Mail.cs` (`MessageRow.Uid`, `MailFolder.UidValidity`, `PendingOp`) | Not said |
| 12 | Exchange's folder names are already understood: "Sent Items", "Deleted Items", "Junk E-mail" / "Junk Email" | `AccountSync.RoleByName` | Not said |
| 13 | "Bring my accounts to other PCs" keeps its copy as an email in a hidden IMAP folder | `Mail/CopyMailbox.cs`, `Mail/AccountsCopyService.cs` | 12.0.0 (2 Nov 2026) |
| 14 | Calendar: Google Calendar only | `common/src/Magpie.Core/Calendar/GoogleCalendar.cs` (`GoogleCalendarClient`), `CalendarService.cs` | 3.0.0 (30 Sep 2026) |
| 15 | The mail library is MailKit 4.18.0. It does IMAP, POP3 and SMTP; its own page names no EWS (source 15) | `common/src/Magpie.Core/Magpie.Core.csproj` | 1.0.0 |
| 16 | The server tests run against Dovecot (IMAP) and a test SMTP server on Linux. There is no Exchange server anywhere | `common/scripts/test-servers/start.sh` | — |
| 17 | No EWS code, and the word "Exchange" is on no screen. In the whole repository, outside this design, three lines mention the mail server: two in documents, one a comment in code. Not counted: the everyday verb "exchange" (as in the sample email of `docs/designs/UX1-step1-colours.html`) and the code call `Interlocked.Exchange` | `docs/ROADMAP-1.2.0.md` line 242, `docs/SIGN-IN-SETUP.md` line 40 ("Office 365 Exchange Online", the name of a permission list), `common/src/Magpie.Core/Mail/CopyMailbox.cs` line 15 (a comment: "Gmail and Exchange don't all do that") | — |

## 4. Options

### Question 1 — a mailbox to try with

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| 1-A Yes, IMAP is on | You, or someone who will try for you, can sign in to an Exchange mailbox that allows IMAP | 2-A can be tried on a real server before it is released. The Sent question (doubt 2 in section 9) gets its answer | — | The best case for 2-A |
| 1-B Yes, but IMAP is off or not known | The mailbox is there; IMAP is off, or nobody knows | The failure words of 2-A can be tried. 2-B would have a server to try on | 2-A cannot bring this mailbox into Magpie | Then say the version, and whether the administrator would turn IMAP on |
| 1-C No mailbox | Nobody can try | — | Whatever is built is built from Microsoft's pages alone | 2-A is still safe to ship (see below). 2-B cannot be called working |

### Question 2 — which way

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| 2-A No EWS: the Exchange way in | An Exchange mailbox through IMAP and SMTP, where its organisation allows them. New: a way in named for Exchange that fills the form with Exchange's usual settings, says where the right ones are shown, and explains what to check when the server says no. The account is an ordinary IMAP account | Small: words, one guess of settings, one way in. No new library, no change to the store, no new permission. Everything Magpie does works on such an account. It cannot make things worse than **Other email** today: both servers are checked before an account is added | Helps only where the administrator turned IMAP on (it is off until then) and a password is accepted. No Exchange calendar. Nobody has tried it on a real server | **Recommended** |
| 2-B EWS for mail | A second kind of account that talks EWS, behind a new seam in Core. First build: folders, the list, reading, sending, move, delete, read / unread and flagged. No calendar | Reaches mailboxes where IMAP is off. The only road to an Exchange calendar later | Very large (table below). Nobody can test it. No good library. Three ways to sign in, each with its own trouble. Every later feature that touches the server has to be written twice | **Not now** |
| 2-C Leave it parked | Nothing changes. The issue stays open with this document | Costs nothing. Right if nobody you know has such a mailbox | A person with an Exchange mailbox still meets two wrong guesses in **Other email** and no word of help | Take it if you would rather ship nothing that was never tried |

Why 2-A is safe even with answer 1-C: its settings are a first guess shown in the form, and Magpie adds no account until both servers have answered. A wrong guess ends in a failed check and the help words, never in a broken account.

What 2-B would mean, part by part:

| SrNo. | Part | What it takes |
|---|---|---|
| 1 | The seam | An interface for "a mail server" between the engine and the sync class. About 30 members of `AccountSync` are used from outside it today, and 13 program files name `Connector`: seven work with a server through it (the engine, the sync class, the accounts copy, Add account in both apps), the other six only use its error words. This is a rebuild of the middle of Core with no change a user can see |
| 2 | The EWS engine | A twin of the 1,720-line sync class: the folder list, new and changed emails, the text of an email, read / unread and flagged, move, delete, empty a folder, drafts, the copy in Sent, and "tell me when mail arrives". None of the IMAP code carries over |
| 3 | The store | An EWS email is known by a piece of text that changes when the email is moved, not by a number. The `messages`, `folders` and `pending_ops` tables need new columns or a table beside them: schema 11 becomes 12, with a step for every existing mail database |
| 4 | Signing in | Exchange Server signs programs in with NTLM by default; Basic can be switched on (source 5). An organisation that uses "hybrid modern authentication" wants a Microsoft sign-in page instead, which needs Magpie registered and allowed by that organisation's own administrator (source 6). "Extended Protection" is on by default since Exchange 2019 CU14. Microsoft's own table sets it to "Accept" for EWS, which still lets in a program that cannot do it; an organisation that sets "Required" there shuts such a program out (source 8) |
| 5 | Finding the server | Autodiscover: asking a row of guessed web addresses, and sending the password only to one that is proven to be the organisation's (source 11) |
| 6 | A library | Three choices, none good (next table) |
| 7 | Everything around it | Add account and the account card on Windows and the Mac; the accounts copy, which lives in an IMAP folder; the headers window, the BCC lookup, "find older emails from this address", the download window, Delete forever: each is IMAP today |
| 8 | Tests | No server to run them on. They could only replay recorded answers, which proves the code matches the recordings, not a server |

The libraries:

| SrNo. | Library | State on 26 Dec 2026 |
|---|---|---|
| 1 | Microsoft's own, `Microsoft.Exchange.WebServices` 2.2.0 | Last updated 15 Jan 2015, for .NET Framework 4.0 only; its code on GitHub was archived (read-only) on 22 Jul 2024. MIT licence (sources 12, 13) |
| 2 | The community copy, `Microsoft.Exchange.WebServices.NETStandard` | Stable 1.1.3 of 17 Jul 2018, a test version of 7 Sep 2022, one owner. The README of its code says "NET Standard on Linux: DNS Autodiscovery feature will not work" (source 14) |
| 3 | Writing the web calls ourselves | No dependency, and the most work |

A measure of the size from outside: Thunderbird, with a paid team, shipped EWS in version 145 on 18 Nov 2025 for email only. For an organisation's own server it signed in with a plain password only; NTLM and the organisation's sign-in page were "on the roadmap", calendar and address book "not yet implemented" (source 16).

### Question 3 — where the way in sits (only with 2-A)

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| 3-A Its own line | A sixth line on the first page of Add account, between iCloud Mail and Other email: **Exchange server at work** | A person looking for the word "Exchange" finds it. It says "not Microsoft 365" before the wrong button is pressed | One more line on a page everybody sees, for few people | **Recommended** |
| 3-B Inside Other email | No new line. **Other email** names Exchange in its small print; the form's **Account type** list has the Exchange entry | The first page keeps five lines | Easy to miss. The person has to know that their Exchange is "other email" | A fair second |

In both, the form's **Account type** list gets the entry, so the two other ways to start Add account (Settings → Accounts → **Add account starts with**: "Email address first", "The full form (as before)") reach it as well.

## 5. How it behaves

For the recommended picks, 2-A with 3-A. "Today" means as on this branch.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | The first page of Add account gets a sixth line, after iCloud Mail and before Other email. Its round letter is E | **Exchange server at work** · "Your organisation's own server, not Microsoft 365 (address and password)" | `SignInFirst.StartChoice.Exchange` and a sixth entry in `SignInFirst.Buttons`. Windows shows it by itself (`StartButtonList` is filled from the list). Mac: a sixth button `StartExchange` in `AddAccountWindow.axaml` and `StartExchangeCommand` |
| 2 | A click opens the address-and-password form, never a browser | Heading as today: "Add an account" | `StartButton.SignsIn` stays false for it; `SignInFirst.KindOf(StartChoice.Exchange)` is `AccountKind.Imap` |
| 3 | A line of help stands above the form | "Mail at Microsoft 365 or Outlook.com? Go back and use Sign in with Microsoft. This page is for a server your organisation runs itself. It works when IMAP is turned on there." | `SignInFirst.FormHint(StartChoice.Exchange)` |
| 4 | **Server settings** is open at once: here they are the point | As today. Windows: "Server settings", "Incoming", "Outgoing", "User name". Mac: "Server settings…", "Incoming (IMAP)", "Outgoing (SMTP)", "User name" | Windows `AddAccountSignIn.Start` sets `ShowAdvanced`; the Mac form the same |
| 5 | When the address is complete Magpie fills the settings. First the lists it uses today. If they find nothing: incoming `mail.<domain>`, 993, SSL/TLS; outgoing `mail.<domain>`, 587, STARTTLS; user name = the address | "These are Exchange's usual settings, as a first guess. Outlook on the web shows the right ones: Settings → Options → Mail → Accounts → POP and IMAP." | New `ProviderPresets.ExchangeGuess(Account)`; `AddAccountViewModel.FillServersAsync` takes it in place of `imap.` / `smtp.` when the choice is Exchange; the line is `SignInFirst.ExchangeGuessLine` |
| 6 | The user name box says what else it may be | Placeholder: "Your email address, or DOMAIN\name" (today on Windows: "Usually your email address"; the Mac's box has no placeholder today, so there it is new) | `SignInFirst.UserNameHint(StartChoice)`; Windows: the box's `Tag` bound to it; Mac: a `Watermark` on the box |
| 7 | The button and the check are as today | Windows: "Check and continue"; Mac: "Add account". Then on both: "Checking the incoming and outgoing servers…" | `AddWithPassword`, `Connector.TestAsync` — unchanged |
| 8 | When the incoming check fails, the red box keeps today's line and adds what to check | Today's line, for example "Incoming (IMAP): Can't reach the server (ConnectionRefused). Check the host name, port and your connection." Then: "With an Exchange server, check these:" · "1. IMAP may be turned off. It is off until an administrator turns it on. Ask your IT admin for IMAP access to your mailbox." · "2. The server name and the ports. Outlook on the web shows them: Settings → Options → Mail → Accounts → POP and IMAP." · "3. The user name. Some servers want DOMAIN\name, not the email address." · "4. If you normally sign in on a Microsoft page, often with a code from your phone, a password typed here cannot work. Go back and try Sign in with Microsoft." | New `SignInFirst.ExchangeHelp(error)` gives the lines; `AddWithPassword` adds them to `Error` when the choice is Exchange, also after "Cancelled or timed out." (today's words when a check takes longer than 60 seconds; it names no side, so the four checks follow). The Windows window grows with its text (`SizeToContent="Height"`, at most 900) |
| 9 | When the outgoing check fails, one line is added | Today's line, for example "Outgoing (SMTP): Wrong user name or password: " followed by the server's own words. Then: "Exchange usually sends on port 587 with STARTTLS. Outlook on the web shows the outgoing server on the same page as the incoming one." | `SignInFirst.ExchangeHelp(error)` (it reads which side failed from the start of the line) |
| 10 | This PC is offline: the help of line 8 is left out, because today's line is the true one | Only "Incoming (IMAP): Can't reach the server (…). Check the host name, port and your connection." | `AddWithPassword`: no help lines when Windows or macOS says there is no network (`NetworkInterface.GetIsNetworkAvailable`) |
| 11 | The added account is an ordinary IMAP account. Nothing in Magpie knows it is Exchange. Magpie puts the copy of a sent email in Sent Items itself, as for every IMAP account | — | `BuildAccount` unchanged: `AccountKind.Imap`, `AuthMethod.Password`, `ServerSavesSent` false |
| 12 | The form's **Account type** list gets a fifth entry, so "Email address first" and "The full form (as before)" reach the same help and the same guess | "Exchange server at work (IMAP / SMTP)" | `AccountChoice.Exchange` and its label in `AddAccountViewModel.Choices`; `EffectiveKind` gives `Imap` for it (Windows and Mac) |
| 13 | Sign in again, for an account whose password stopped working: as today, the form with the settings it saved. No Exchange words | As today | Nothing new: Magpie does not remember how an account was added |
| 14 | Several accounts: an Exchange mailbox is one more account, with its colour dot in the unified inbox | — | Nothing new |
| 15 | A removed account: removed like any other. Nothing extra was stored for it | — | Nothing new |
| 16 | Drafts kept on this PC, Trash, Spam, an email whose text is not on this PC yet: all as for any IMAP account. Exchange's own folder names are known already | — | `AccountSync.RoleByName` ("sent items", "deleted items", "junk e-mail", "junk email") |
| 17 | Gmail's copies in several folders: not touched. An Exchange mailbox has no such copies | — | — |
| 18 | Ctrl+K: the command **Add account** is found by "exchange" and names it | "Sign in with Google or Microsoft, or add Yahoo, iCloud, an Exchange server or any other mailbox." | `windows/Magpie.App/MainWindow.Productivity.cs` (description and keywords of the command) |
| 19 | What leaves this PC: the same as with **Other email** today. The part of the address after @ goes to the Thunderbird settings list. The whole address goes to `autoconfig.<your domain>`, a page the owner of that domain runs (in the request `…/mail/config-v1.1.xml?emailaddress=…`), as today. The password goes only to the server named in the form, over an encrypted connection unless you pick "None (not recommended)". No Autodiscover question is asked, so the password is never sent to a guessed web address | — | `ProviderPresets.LookupAsync` unchanged; no new request anywhere |

## 6. Connections (CN1)

For 2-A. The new part lives in Add account; the account it makes is an IMAP account, so the places below work as they do for any **Other email** account.

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | Nothing new there. The account is in the From list like any other. Magpie puts the sent copy in Sent Items itself. To try on a real server: whether Exchange keeps a copy of its own as well (doubt 2) |
| Reply | No | Nothing new. Works through IMAP and SMTP as for any account |
| Reply all | No | The same |
| Forward | No | The same; attachments come over IMAP as today |
| Drafts | No | Kept on this PC first, then put in the server's Drafts folder, as for any IMAP account |
| The email window | No | Nothing to show there |
| Right-click on an email | No | No new line. Archive, move and delete go through IMAP |
| The bar of ticked emails | No | No new button |
| Ctrl+K | Yes | The command **Add account** is found by "exchange" and names it (line 18 of section 5) |
| Settings | Yes, lightly | No new setting. Settings → Accounts → Add account opens the same window. The search in Settings finds "exchange" on the row **Add account starts with**, and all three of its choices reach the Exchange way in |
| Mac | Yes | The same sixth line and the same new words (they are Core's). The Mac's form keeps its own labels and its button "Add account"; the hint in the user name box is new there. Nobody has run the Mac app yet |

With 2-B every one of these eleven would be reached, and that is the cost: each would have to work a second time, through EWS.

## 7. Settings it adds

None.

- 2-A adds nothing a person would want to change later.
- Your "Build" of 6 Dec 2026 was carried out with the recommended option as the default and the other options as settings (that is how `docs/ROADMAP-1.2.0.md` records it; it is not a rule you wrote down). That way does not fit here: 2-B is not a switch beside 2-A but a build many times its size, and 3-A / 3-B are too small to deserve a setting.
- The setting that is there keeps working: Settings → Accounts → **Add account starts with** ("Sign-in buttons", "Email address first", "The full form (as before)").

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | EWS itself (2-B) | Section 4 |
| 2 | Exchange calendar ("later calendar" in the issue), contacts, tasks, shared mailboxes, public folders, out-of-office, rules kept on the server | They need EWS. None of them exists over IMAP |
| 3 | Finding the server through Autodiscover | It sends the address and the password to guessed web addresses; safe only with checks nobody here can try |
| 4 | Telling by itself whether an address is at Microsoft 365 or on an own server | Needs a look-up of the domain that Magpie does not do today. The help line says it in words instead |
| 5 | Signing in as the Windows user, with no password typed (Kerberos) | Works only on a PC that belongs to the organisation |
| 6 | The organisation's own sign-in page for an own server | Microsoft's table says that sign-in does not cover IMAP (source 6) |
| 7 | Remembering that an account was added as Exchange | Would be a new field in `Account` for one help text on Sign in again |
| 8 | POP3 | Magpie has none |
| 9 | Microsoft Graph, the way Microsoft now wants programs to reach Microsoft 365 mail | Another subject. Magpie's Microsoft accounts use IMAP + SMTP and are not touched by the end of EWS in Microsoft 365 |

## 9. Doubts and lacunas

Not verified:

| SrNo. | Doubt |
|---|---|
| 1 | Nobody has tried any of this on an Exchange server. Not here (no server, and no .NET SDK in this session, so nothing was built or run), not in CI (Dovecot only). The guess of settings and the help words come from Microsoft's pages |
| 2 | Whether an own Exchange server keeps a copy of an email sent through SMTP. If it does, Sent Items would show every sent email twice, because Magpie adds its own copy for IMAP accounts. A community answer on Microsoft's Q&A says it does not; no official page was found. This is the first thing to try with a real mailbox |
| 3 | `mail.<domain>` as the first guess is the name in Microsoft's own examples (`mail.contoso.com`). Organisations name their servers as they like |
| 4 | Signing in with `DOMAIN\name`: MailKit's list of sign-in ways has NTLM, PLAIN and LOGIN (its file `SaslMechanism.cs`, read on its main branch; Magpie uses 4.18.0, whose copy could not be read here). Not tried against Exchange |
| 5 | How Exchange's IMAP service gets on with Magpie's sync: mail arriving by itself, the quick check for changed flags, moving on the server. Magpie falls back where a server lacks one of these, but those paths were never run against Exchange |
| 6 | The path "Settings → Options → Mail → Accounts → POP and IMAP" is from Microsoft's page for 2016, 2019 and Subscription Edition. It shows the settings only after the administrator filled them in |
| 7 | How long EWS stays in Exchange Server. Microsoft says there are "no changes to EWS in Exchange Server", and its list of what Subscription Edition dropped does not name EWS. No page gives a date or a promise |
| 8 | How many people who use Magpie have such a mailbox. Nobody has asked on GitHub; the issue is a queue line |
| 9 | For 2-B only: on the Mac, .NET's NTLM is either the system's or .NET's own (a switch). Whether either sends what Exchange's "Extended Protection" expects was not found; it matters only where an organisation set it to "Required" for EWS |
| 10 | The support dates of Exchange 2016 / 2019 after Oct 2025 (paid extra updates, ended Oct 2026) and the date of Subscription Edition's first update (10 Dec 2026) come from search summaries of Microsoft's blog and support pages; those pages themselves were not opened |
| 11 | Thunderbird's state is from its post of 18 Nov 2025; what it does today was not checked |
| 12 | The roadmap has no line for queue item 62. `docs/ROADMAP-1.2.0.md` was not to be edited on this branch; the line is to be added with your answer |
| 13 | The pictures on the canvas are drawings made before the new colours of 28.0.0, so they show the colours Magpie had until then. They were not redrawn; the words and the places are what they are for |

Outside permissions, costs, privacy, licences:

| SrNo. | Point | 2-A | 2-B |
|---|---|---|---|
| 1 | Somebody else's yes | The organisation's administrator must have turned IMAP on (two services on the server, and the mailbox) and let ports 993 and 587 through, or the person must be on its network. Magpie cannot change that | The same for EWS. With "hybrid modern authentication": the organisation's administrator must register and allow Magpie in its own Microsoft directory |
| 2 | Cost | None | None in money. In work: the largest single piece since 1.0.0 |
| 3 | Privacy | Nothing new leaves this PC (line 19 of section 5: the address still goes to the domain's own settings page, as with **Other email** today). The password is kept encrypted as for every account (`Security/SecretVault.cs`) | Autodiscover would send the address to guessed web addresses |
| 4 | Licences | No new library | Both libraries are MIT; neither is looked after |
| 5 | Microsoft's plans | Not touched | EWS in Microsoft 365 is being switched off: tenant by tenant from 1 Oct 2026, for good on 1 Apr 2027 (sources 1 and 2). EWS in Magpie could never serve Microsoft 365, only own servers. Exchange 2016 and 2019 are out of support since 14 Oct 2025; Subscription Edition is the one supported version (source 3). Windows itself lists NTLM as deprecated (source 17) |

What might make the design impossible:

- 2-A: nothing technical. How much use it is depends on administrators, not on Magpie.
- 2-B: without a server to try on, it cannot honestly be called working. That alone is the reason for "not now".

Sources, all read on 26 Dec 2026:

| SrNo. | Page | What it says |
|---|---|---|
| 1 | https://learn.microsoft.com/exchange/clients-and-mobile-in-exchange-online/deprecation-of-ews-exchange-online | EWS in Exchange Online: no feature updates since Jul 2018; "October 2026: EWS starts to be disabled globally for all organizations"; "April 2027: EWS is fully disabled." |
| 2 | https://techcommunity.microsoft.com/blog/exchange/exchange-online-ews-your-time-is-almost-up/4492361 | The switch-off applies "only to Microsoft 365 and Exchange Online"; "no changes to EWS in Exchange Server"; "EWS is not being retired on-prem." |
| 3 | https://learn.microsoft.com/exchange/plan-and-deploy/supportability-matrix | "Exchange Server 2016 and Exchange Server 2019 have reached end of support on October 14, 2025."; Subscription Edition is the supported version |
| 4 | https://learn.microsoft.com/exchange/new-features/discontinued-features and https://learn.microsoft.com/exchange/new-features/feature-availability | What Subscription Edition dropped does not name EWS; "SMTP, POP and IMAP: Yes", "EWS application support: Yes" |
| 5 | https://learn.microsoft.com/exchange/client-developer/exchange-web-services/authentication-and-ews-in-exchange | "OAuth 2.0 (Exchange Online only)", "NTLM (Exchange on-premises only)", "Basic (no longer recommended)" |
| 6 | https://learn.microsoft.com/microsoft-365/enterprise/configure-exchange-server-for-hybrid-modern-authentication | Hybrid modern authentication covers EWS; for IMAP and POP its table says No |
| 7 | https://learn.microsoft.com/exchange/plan-and-deploy/post-installation-tasks/enable-modern-auth-in-exchange-server-on-premises | A sign-in page for an own server without Microsoft 365, from Exchange 2019 CU13 with AD FS |
| 8 | https://learn.microsoft.com/exchange/plan-and-deploy/post-installation-tasks/security-best-practices/exchange-extended-protection | "Extended Protection is enabled by default when installing Exchange Server 2019 CU14 (or later)". In the table the EWS address that programs connect to (Default Website) has the value "Accept", which "still supports clients that aren't capable of using Extended Protection"; the value "Require" "blocks clients that don't support Extended Protection" |
| 9 | https://learn.microsoft.com/exchange/clients/pop3-and-imap4/configure-imap4 | "By default, IMAP4 client connectivity isn't enabled in Exchange."; ports 993 and 143; the example `mail.contoso.com`; the settings show in Outlook on the web at "Settings > Options > Mail > Accounts > POP and IMAP" |
| 10 | https://learn.microsoft.com/exchange/clients/pop3-and-imap4/configure-authenticated-smtp | Sending for IMAP programs: port 587 with STARTTLS |
| 11 | https://learn.microsoft.com/exchange/client-developer/exchange-web-services/autodiscover-for-exchange | How Autodiscover finds the server; send the password only to a proven HTTPS address |
| 12 | https://github.com/OfficeDev/ews-managed-api | Microsoft's EWS library: archived by its owner on 22 Jul 2024, read-only; MIT licence |
| 13 | https://www.nuget.org/packages/Microsoft.Exchange.WebServices | Version 2.2.0, last updated 15 Jan 2015, .NET Framework 4.0 |
| 14 | https://www.nuget.org/packages/Microsoft.Exchange.WebServices.NETStandard and the README at https://github.com/sherlock1982/ews-managed-api | The community copy: 1.1.3 of 17 Jul 2018; a test version of 7 Sep 2022; one owner. README: "NET Standard on Linux: DNS Autodiscovery feature will not work"; MIT licence |
| 15 | https://github.com/jstedfast/MailKit | MailKit: "SMTP Client", "POP3 Client", "IMAP4 Client"; no EWS named; MIT licence |
| 16 | https://blog.thunderbird.net/2025/11/thunderbird-adds-native-microsoft-exchange-email-support/ | Thunderbird 145, 18 Nov 2025: "EWS support in version 145 currently enables email functionality only."; "Password-based NTLM authentication and OAuth2 for on-premise servers are on the roadmap." |
| 17 | https://learn.microsoft.com/windows/whats-new/deprecated-features | NTLM: "no longer under active feature development and are deprecated" |
| 18 | https://learn.microsoft.com/dotnet/core/runtime-config/networking | .NET off Windows: the system's NTLM or .NET's own, by a switch |

## 10. Build notes

For after approval, and for 2-A with 3-A. Nothing here is started.

| SrNo. | Area | What |
|---|---|---|
| 1 | Core | `Auth/SignInFirst.cs`: `StartChoice.Exchange`, the sixth `StartButton`, `FormHint`, and three new members: `ExchangeGuessLine`, `UserNameHint(StartChoice)`, `ExchangeHelp(error)`. `Mail/ProviderPresets.cs`: `ExchangeGuess(Account)` (`mail.<domain>`, 993 `SslOnConnect`, 587 `StartTls`). No change to `Account`, `AccountKind`, `AccountSync`, `Connector` or `MailEngine` |
| 2 | Store | No table, no column. The schema number stays 11 |
| 3 | Windows | `ViewModels/AddAccountViewModel.cs`: `AccountChoice.Exchange` with its label; `FillServersAsync` uses the Exchange guess; `AddWithPassword` adds the help lines. `ViewModels/AddAccountSignIn.cs`: `Start` opens Server settings for this choice. `Views/AddAccountWindow.xaml`: the user name placeholder bound. `MainWindow.Productivity.cs`: the words of the **Add account** command. `ViewModels/SettingsViewModel.cs`: the keyword "exchange" in the search `Index` |
| 4 | Mac | `ViewModels/AddAccountSignIn.cs`: `StartExchangeCommand`. `Views/AddAccountWindow.axaml`: the sixth button. `ViewModels/AddAccountViewModel.cs`: the same list entry and guess. `Views/AddAccountWindow.axaml`: the hint in the user name box (it has none today). Nobody has run the Mac app yet |
| 5 | Tests (Core logic) | One `Release<version>Tests.cs`: the six lines and their order; `KindOf(Exchange)` is `Imap` and it does not open a browser; the guess (name, ports, encryption), and that a known provider or a found `autoconfig` wins over it; the help lines for an incoming and for an outgoing failure; the placeholder words. `Release2700Tests.cs` line 31 fixes the list at five choices and has to follow. Mac: one more case in `Magpie.Mac.Tests/AddAccountSignInTests.cs` |
| 6 | Windows smoke test | `windows/build/ProductivitySmoke/AddAccountSmoke.cs`: six lines in `StartButtonList`; `StartCommand` with `StartChoice.Exchange` lands on the form with the help line shown and Server settings open; the fifth **Account type** entry |
| 7 | Version kind (VB1) | **Changed → y**: Add account, a feature that is there, gets one more way in. The line goes under `### Changed`; the script works the number out. Say so if you would rather count it as New |
| 8 | `docs/FEATURES.md` | No new row is needed for `### Changed`. Row 67 ("Sign in first when adding an account") gets the Exchange line in its words |
| 9 | Other documents | `docs/SIGN-IN-SETUP.md`: a short part "Exchange server at work" with the four checks. `docs/ROADMAP-1.2.0.md`: the missing line for queue item 62, with the outcome |
| 10 | Cannot be checked in a cloud session | Running either app; anything against a real Exchange server. With answer 1-A: to be tried on your mailbox before it is released, the Sent question first |
| 11 | If 2-B is ever picked | First its groundwork as a design of its own: the "mail server" interface in Core and how the store names an email. Built and released with IMAP alone, before a line of EWS |
