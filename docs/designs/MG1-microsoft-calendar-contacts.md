# MG1 — Microsoft calendar and contacts (queue Q61, issue #70)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/5FyjG78199JmFYB6VDkUAY) (yours alone until you share it) · the same page as a file: `docs/designs/MG1-microsoft-calendar-contacts.html`

## 1. What you need to decide

In one line: an Outlook.com or Microsoft 365 account shows its calendar and its contacts on Magpie's
Calendar and Contacts pages, the way a Google account does today, after one **Connect** for each account.

How to answer, in one line: `MG1 approved: 1-A, 2-A, 3-A, 4-A` — these are the recommended picks; change a letter
for another pick. On the canvas, click one card for each question and send back the line under "Your picks".

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | What comes in the first release? | **A** Calendar and contacts together · **B** Calendar first, contacts in the next release · **C** Contacts first, calendar in the next release | **A** — the sign-in part is shared and is a large part of the work; one Connect, one round of trying |
| 2 | May Magpie change things at Microsoft, or only show them? | **A** Show and change, with a setting "Show only" · **B** Show only first; changes in a later release | **A** — the saving part already exists for Google; "Show only" stays one setting away |
| 3 | How is a Microsoft account asked for the new permission? | **A** A separate **Connect** on the Calendar and Contacts pages; the mail sign-in is not touched · **B** The same, plus one notice after the update · **C** One sign-in for everything, with "Sign in again" as for Google | **A** — email can never stop working because of the calendar |
| 4 | Work and school accounts: Magpie's sign-in app has no verified publisher. What then? | **A** Ship as it is: personal accounts work, a work account works where its organisation allows it, otherwise a plain message · **B** Personal accounts only in the first build · **C** Get the publisher verified first | **A** — nothing is lost for anybody, and the message says what to do |

Needed from you, whatever you pick (not a choice):

| SrNo. | What | Why only you |
|---|---|---|
| 1 | In the Entra app registration behind `MAGPIE_MICROSOFT_CLIENT_ID`: add the Microsoft Graph delegated permissions **Calendars.ReadWrite**, **Contacts.ReadWrite** and **User.Read** (API permissions → Add a permission → Microsoft Graph → Delegated). Check that "Supported account types" is "any organizational directory and personal Microsoft accounts" | Nobody else can open that registration. I could not see it |
| 2 | Try a test build with a real Outlook.com account and, if you have one, a work account | Nothing here can sign in to Microsoft; no part of this design has been tried against Microsoft |
| 3 | Try the Google calendar and contacts on Windows first, or in the same sitting | The roadmap still says "not yet tried on Windows" for both (rows 7 and 9), and MG1 changes the same two service classes |

## 2. What was asked

Issue #70, "[Q61] Microsoft 365 calendar and contacts via Graph", opened 7 Oct 2026, label 1.2.0, no comments. Its own words:

> Queue item #61 (no design yet).
>
> Outlook.com / M365 accounts get the same calendar and contacts sync as Gmail (Graph API).
>
> Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it).

Who and when: Krishna, in the chat of 7 Oct 2026; the issue was written for him the same day.
There is no row for item 61 in `docs/ROADMAP-1.2.0.md` on this branch (see section 9).

## 3. What Magpie has today

All of this was read in the code of release 27.1.0 on 26 Dec 2026. Nothing was run.
The 41 files that changed up to 28.0.0 were looked at again on 31 Dec 2026: in the program files this design leans on (among them `Auth/OAuth.cs`, `Views/CalendarView.xaml` and `Views/SettingsWindow.xaml`) only the look changed, the new colours of 28.0.0. The roadmap, the feature list and the changelog gained lines about other things; the rows and dates this design cites are as they were. Every row below still holds, and the four questions and the behaviour are unchanged. Two lines were added: a build note for the colour checks of 28.0.0 (section 10) and a line about the pictures (section 9). A second check the same day made row 3 of "Not verified" in section 9 say what question 4 takes for granted about the publisher.

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | Calendar page for Google accounts: Day / Week / Month / Agenda, new and changed events, answers, reminders | `common/src/Magpie.Core/Calendar/CalendarService.cs` (`CalendarService`), `GoogleCalendar.cs` (`GoogleCalendarClient`), `windows/Magpie.App/ViewModels/CalendarViewModel.cs`, `Views/CalendarView.xaml`, `Views/EventWindow.xaml` | 3.0.0 (30 Sep 2026) |
| 2 | Contacts page for Google accounts: list, search, add, change, delete, Groups | `common/src/Magpie.Core/Contacts/ContactsService.cs` (`ContactsService`), `GooglePeople.cs` (`GooglePeopleClient`), `windows/Magpie.App/ViewModels/ContactsViewModel.cs`, `Views/ContactsView.xaml`, `Views/ContactEditWindow.cs` | 9.0.0 (24 Oct 2026) |
| 3 | Google is built into both services at four points: which accounts (`GoogleAccounts` = Gmail + OAuth only), the permission check (`OAuthService.GoogleCalendarRead`, `OAuthService.GoogleContacts`), the client made in place (`new GoogleCalendarClient`, `new GooglePeopleClient`), and the words ("Sign in to this Google account again…"). Two smaller places as well: Google's "Holidays in India" calendar is added beside the first Google account (`GoogleCalendarClient.IndiaHolidays`), and `PushPendingAsync` takes the Google client type | `CalendarService.SyncAccountAsync`, `CalendarService.PushPendingAsync`, `ContactsService` | 3.0.0, 9.0.0 |
| 4 | The rest of both services does not care who the provider is: the check loop (5 minutes for the calendar, 30 for contacts, `Poke`), saving on this PC first, changes that wait and are sent next round, `Problems`, `ForgetAccount` | `CalendarService` (`PollInterval`, `Before` 60 days, `After` 400 days), `ContactsService` | 3.0.0, 9.0.0 |
| 5 | The store keeps events and contacts by account id and the provider's own id as text | `common/src/Magpie.Core/Storage/MailStore.Calendar.cs` (`cal_calendars`, `cal_events`), `MailStore.SavedContacts.cs` (`saved_contacts`, made on every start) | 3.0.0, 9.0.0 |
| 6 | Microsoft sign-in for email only. It asks for `https://outlook.office.com/IMAP.AccessAsUser.All`, `https://outlook.office.com/SMTP.Send`, `offline_access openid email profile`, at the `common` address (personal and work accounts) | `common/src/Magpie.Core/Auth/OAuth.cs` (`OAuthService.Microsoft`) | 1.0.0 (27 Sep 2026) |
| 7 | One access token for each account, kept in memory by account id; the refresh token is in the vault | `OAuthService` (`_cache`, `GetAccessTokenAsync`, `GrantedScopes`), `common/src/Magpie.Core/Security/SecretVault.cs` (`RefreshKey`) | 1.0.0 |
| 8 | The sign-in app id is built in, or your own from Settings | `common/src/Magpie.Core/Auth/BuiltInSignIn.cs` (`MicrosoftClientId`, `Microsoft(settingsId)`) | 12.0.0 (2 Nov 2026) |
| 9 | Magpie already talks to Microsoft Graph, for OneDrive: a separate permission (`https://graph.microsoft.com/Files.ReadWrite`, `User.Read`), its own refresh token (`account:{id}:cloud:refresh`), a check that the signed-in address is the account's own | `common/src/Magpie.Core/CloudFiles/CloudFilesAuthorization.cs` (`MicrosoftScope`, `RefreshKey`, `VerifyIdentityAsync`), `CloudFilesService.cs` (`GraphApi`) | 16.0.0 (7 Nov 2026), 17.0.0 (9 Nov 2026) |
| 10 | How Google accounts were asked: the Calendar and Contacts pages show the problem with a **Sign in again** button; it opens the browser straight away | `CalendarViewModel.BuildProblem` (`ProblemNeedsSignIn`), `CalendarView.xaml` (`OnSignInAgain`), `ContactsView.xaml`, `AddAccountWindow.ShowReauth` | 3.0.0, 9.0.0; straight to the browser 27.0.0 (13 Dec 2026) |
| 11 | The small waiting window with the link, used for the Drive / OneDrive sign-in | `windows/Magpie.App/Views/SignInLinkWindow.cs` (title "Magpie — Sign in") | 27.0.0 |
| 12 | The invite card in an email (Accept / Maybe / Decline) works for every kind of account and does not read the synced calendar. Its clash line only knows other invites ("there is no calendar sync yet, so this is all we know") | `common/src/Magpie.Core/Mail/Invites.cs`, `windows/Magpie.App/ViewModels/ThreadInvite.cs`, `MailEngine.AnswerInvite` (table `events`) | 1.2.0 (29 Sep 2026) |
| 13 | Words on screen that say Google: "Check Google now", "Add a Google account (Settings → Accounts) to see its calendar here.", "Add a Google Meet video call", "Add a Google account first: events are saved in its calendar.", "Sign in to a Google account (Settings → Accounts) to see and save its contacts. People you wrote to are listed as Recent.", "Save a new contact to your Google account", " · saving to Google…", "Someone you wrote to; not saved in Google Contacts", "The contact is removed from your Google account too. Emails with them stay.", "Sign in to a Google account (Settings → Accounts) so Magpie can save contacts to it.", "Sign in to a Google account (Settings → Accounts) so Magpie can add events to its calendar." | `CalendarView.xaml`, `EventWindow.xaml`, `EventWindow.xaml.cs`, `ContactsViewModel.cs`, `ContactsView.xaml`, `ContactEditWindow.cs`, `Services/ReaderHover.cs` | 3.0.0, 9.0.0 |
| 14 | Recipient suggestions use saved contacts; the address card has "Add to contacts" / "Show in Contacts", which "needs a Google account" | `ContactsService.Suggest`, `ComposeWindow.ShowSuggestions`, `common/src/Magpie.Core/Mail/HoverMenus.cs` (E6, shown when `hasContacts`); the Google-only test is in `windows/Magpie.App/Services/ReaderHover.cs` (`HasContacts` = there is a Google account; `HasCalendar` = there is a calendar Magpie can write to) | 9.0.0 |
| 15 | Removing an account removes every secret that starts with its id, and its calendar and contacts | `MailEngine.RemoveAccount` (`Vault.RemovePrefix($"account:{accountId}:")`, `Calendar.ForgetAccount`) | — |
| 16 | The accounts copy carries only the mail sign-in | `common/src/Magpie.Core/Settings/AccountsCopy.cs` (reads `SecretVault.RefreshKey`) | 12.0.0 |
| 17 | Ctrl+K has "Open calendar" (Ctrl+2); nothing for contacts sync | `windows/Magpie.App/MainWindow.Productivity.cs` | 7.0.0 (8 Oct 2026); calendar 3.0.0 |
| 18 | The Mac has no Calendar page and no Contacts page | `docs/FEATURES.md` rows 29 and 35 ("Not yet"); `macOS/Magpie.Mac/Views/SettingsWindow.axaml` says so in About | — |

## 4. Options

### Question 1 — what comes in the first release

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Calendar and contacts together | One release. One Connect asks for both. Built in this order inside the PR: sign-in, calendar, contacts | The sign-in, the second token and the "which provider" seam are shared, and are a large part of the work. One Connect for the user. One sitting for you with a real account | The biggest PR of the three. A fault in contacts holds the calendar back | **Recommended** |
| **B** Calendar first | The first release asks only for the calendar. Contacts come next and need Connect again | Smallest first build. The calendar is the part people miss most | Every user connects twice. Two rounds of trying with real accounts. Google users already had to sign in again twice (3.0.0 and 9.0.0) | Good second choice |
| **C** Contacts first | The first release asks only for contacts | Better To / Cc suggestions soon | The same two Connects as B, for the smaller gain | Not recommended |

### Question 2 — change things, or only show them

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Show and change, with a setting | Asks Microsoft for **Calendars.ReadWrite** and **Contacts.ReadWrite**. New, changed and deleted events and contacts, and Accept / Maybe / Decline, as for Google. A setting **Magpie may: Show only** asks for the read permissions instead | The same Calendar and Contacts pages for every account. The save-here-first part exists already (`CalendarService.Save`, `ContactsService.Save`). The careful user has the setting | Microsoft names the permissions "Have full access to user calendars" and "…user contacts". A mistake of Magpie's could change real data | **Recommended** |
| **B** Show only first | Asks for **Calendars.Read** and **Contacts.Read**. New event and Save contact are off for Microsoft accounts. Changes come in a later release | Smallest risk. The permission page reads milder. Less to build and to try | No answer to an invitation from the Calendar page. The later release needs Connect again. The pages behave differently for Google and Microsoft | Fallback if you want the smallest step |

### Question 3 — how a Microsoft account is asked

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** A separate Connect, on the pages | The mail sign-in stays exactly as it is. The Calendar and Contacts pages show one line for each Microsoft account that is not connected, with **Connect** and **Not now**. Connect opens Microsoft's page for the calendar and contacts only. Its own refresh token, as the OneDrive sign-in has. A setting can ask right after an account is added | An organisation that refuses the new permission cannot break email. The user sees a short, clear permission page. Disconnect without removing the account. The pattern is already in the code (`CloudFilesAuthorization`) | A new account needs a second trip to the browser. One more secret for each account | **Recommended** |
| **B** Connect, and tell me once | A, plus one line at the bottom of the main window after the update: "Your Microsoft calendar and contacts can show in Magpie now." with **Connect** and **Not now** | Nobody misses the feature | Something appears without being asked for. One more thing to build and to dismiss | Possible; not needed if the changelog says it |
| **C** One sign-in for everything | The calendar and contacts permissions are added to the mail sign-in. Existing accounts see **Sign in again** on the pages, as Google accounts did | One trip to the browser for a new account. The same as Google | If an organisation refuses the new permissions, the mail sign-in is refused with them — a work account that works today could not be added or signed in again. Whether one refresh token of a personal account covers both Outlook mail and Graph could not be checked here | Not recommended |

### Question 4 — work and school accounts, and the unverified publisher

Background: since November 2020 Microsoft, by default, stops users in an organisation from agreeing to an app of another organisation that has no verified publisher and asks for more than sign-in and profile. The user sees "needs permission to access resources in your organization that only an admin can grant". An administrator can still allow the app for everyone. The rule is written for organisations; I read nothing that applies it to personal accounts, and could not try one. (Sources in section 9.)

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| **A** Ship as it is | Connect is offered to every Microsoft account. Where the organisation refuses, Magpie says so in plain words and email carries on | Personal accounts work. Work accounts work wherever the organisation allows it or its administrator approves Magpie. No waiting | Some work users will press Connect and be refused | **Recommended** |
| **B** Personal accounts only | Connect is offered only to personal accounts (outlook.com, hotmail.com, live.com…); a work account reads "Calendar and contacts are for personal Microsoft accounts for now." | Nobody is refused by an administrator | Work accounts that would have worked get nothing. Telling the two apart by address is a guess | Not recommended |
| **C** Verify the publisher first | You join the Microsoft AI Cloud Partner Program, verify a domain and mark the app as verified; then MG1 is built | The default block goes away; the permission page shows a blue badge | Paperwork only you can do. Needs a domain and an app registered with a work or school account. Organisations that require an administrator for everything still refuse. The feature waits | Can follow later; it does not change the build |

## 5. How it behaves

For the recommended picks: **1-A, 2-A, 3-A, 4-A**. Invented people: Anita Rao (anita.rao@outlook.example — written with ".example" so that it is nobody's real address; a real one ends in outlook.com), Lena Fischer of Northwind Travel.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | A Microsoft account that is not connected shows one line at the top of the Calendar page and of the Contacts page. Nothing is asked of Microsoft before Connect | "**anita.rao@outlook.example** — Connect this Microsoft account to show its calendar and contacts here." · **Connect** · **Not now** | New `Auth/GraphAccess.cs` (`GraphAccess.IsConnected`); `CalendarView.xaml` / `ContactsView.xaml` (`ConnectStrip`, `ConnectButton`) |
| 2 | **Not now** hides the line for that account on both pages. Connect stays in Settings → Accounts | — | New `AppSettings.MicrosoftCalendar.NotNow` (account ids) |
| 3 | **Connect** opens the browser with the address filled in, and the small waiting window with the link (Copy link, Open again, Open in ▾, 10 minutes) | Window title "Magpie — Sign in" (as today). Line: "Sign in to Microsoft to connect the calendar and contacts of anita.rao@outlook.example." | `GraphAccess.ConnectAsync` → `OAuthService.SignInAsync(cfg, loginHint, …)`; `SignInLinkWindow` |
| 4 | Microsoft's page asks for the calendar, the contacts, the profile and to stay connected. Magpie asks for nothing else there | Microsoft's own words. Its list names the two permissions "Have full access to user calendars" and "Have full access to user contacts"; the page may word them differently | Scopes `https://graph.microsoft.com/Calendars.ReadWrite`, `…/Contacts.ReadWrite`, `…/User.Read`, `offline_access openid email` |
| 5 | Signed in as somebody else: nothing is saved | "You signed in as lena@northwindtravel.example. Sign in as anita.rao@outlook.example to connect this account." | `GraphAccess.VerifyIdentityAsync` (as `CloudFilesAuthorization.VerifyIdentityAsync`) |
| 6 | Cancel, or the 10 minutes run out: nothing changes, the line stays | — | `OperationCanceledException` / `TimeoutException` from `OAuthService.SignInAsync` |
| 7 | The organisation refuses: the line changes; email is not touched | "anita.rao@northwindtravel.example: Your organisation does not let Magpie use this account's calendar and contacts. Its administrator can allow it. Your email is not affected." · **Try again** | New `Calendar/MicrosoftWords.cs` (`Explain` reads Microsoft's error codes) |
| 8 | Connected: the token goes into the vault and the first check starts at once | Toast: "Connected. Getting the calendar and contacts of anita.rao@outlook.example…" | Vault key `account:{id}:graph:refresh`; `Calendar.Poke()`, `Contacts.Poke()` |
| 9 | The account's own calendars appear in the rail under its address, each with a tick box and its colour; the default calendar is first | The calendar names from Outlook, for example "Calendar", "Birthdays" | New `Calendar/GraphCalendar.cs` (`GraphCalendarClient.ListCalendarsAsync` → `CalendarInfo`); `CalendarViewModel.BuildRail` unchanged |
| 10 | Events from 60 days back to 400 days ahead, checked every 5 minutes, as for Google. The link in the rail checks every account | "Check now" (today: "Check Google now") | `GraphCalendarClient.ListEventsAsync` (`calendarView`); `CalendarService.PollInterval`, `Before`, `After` |
| 11 | A repeating event shows each time it happens, as for Google | — | `calendarView` returns each occurrence; `seriesMasterId` → `CalendarEvent.RecurringEventId` |
| 12 | Times show in this PC's time zone; an all-day event stays on its day | — | Header `Prefer: outlook.timezone`; `GraphCalendarClient.Parse` |
| 13 | An event with a Teams or Skype link shows the join link | "Join the video call" (as on the invite card) | `onlineMeeting.joinUrl` → `CalendarEvent.MeetLink` |
| 14 | New event in a Microsoft calendar: saved on this PC first and sent to Microsoft at once, or on the next round if that fails. With guests, Microsoft sends the invitations. The Google Meet box is hidden for a Microsoft calendar | The event window as today, without "Add a Google Meet video call" | `CalendarService.Save` → `GraphCalendarClient.InsertAsync` (`transactionId` = `CalendarEvent.CreationId`); `EventWindow.xaml` (`MeetBox`) |
| 15 | Change or delete an event: only the fields Magpie shows are sent, so what Magpie does not show stays as it was at Microsoft | — | `GraphCalendarClient.UpdateAsync` (PATCH), `DeleteAsync` |
| 16 | Accept / Maybe / Decline on an event of the Calendar page: Microsoft marks the event and tells the organiser | "Accept" · "Maybe" · "Decline" (as today) | `CalendarService.Respond` → `GraphCalendarClient.RespondAsync` (`accept`, `tentativelyAccept`, `decline`) |
| 17 | Reminders pop up from Magpie, as for Google | As today | `MailStore.TakeDueEventReminders` unchanged |
| 18 | The Contacts page lists the contacts of the account's main Contacts folder. The **Groups** tab shows their Outlook categories | "Saved in anita.rao@outlook.example" | New `Contacts/GraphContacts.cs` (`GraphContactsClient.ListAsync` → `SavedContact`, `categories` → `Groups`) |
| 19 | New contact: with two or more accounts that can save, **Save in** lists the Google and the connected Microsoft accounts | "Save in" (as today); tooltip "Save a new contact to your Google or Microsoft account" | `ContactEditWindow.Edit` (new `ContactsService.SavingAccounts` in place of `GoogleAccounts`) |
| 20 | While a change waits to reach Microsoft | "anita.rao@outlook.example · saving to Microsoft…" | `ContactsViewModel` (`SavedIn`) |
| 21 | Delete a contact of a Microsoft account | "The contact is removed from your Microsoft account too. Emails with them stay." | `ContactEditWindow.cs` |
| 22 | Nobody to save to | "Sign in to a Google account, or connect a Microsoft account (Settings → Accounts), to see and save its contacts. People you wrote to are listed as Recent." And when a contact is to be saved: "Sign in to a Google account, or connect a Microsoft account (Settings → Accounts), so Magpie can save contacts to it." | `ContactsViewModel.cs`, `ContactEditWindow.cs` |
| 23 | No calendar account at all | "Add a Google or Microsoft account (Settings → Accounts) to see its calendar here." and, in the event window, "Add a Google or Microsoft account first: events are saved in its calendar." And from "New event with…" on a person: "Sign in to a Google account, or connect a Microsoft account (Settings → Accounts), so Magpie can add events to its calendar." | `CalendarView.xaml`, `EventWindow.xaml.cs`, `ContactsViewModel.cs`, `Services/ReaderHover.cs` |
| 24 | Someone you wrote to, not saved | "Someone you wrote to; not saved in your contacts" | `ContactsView.xaml` |
| 25 | Offline: the pages show what is on this PC; changes wait and go out when the connection is back. Nothing is shown about it | — | `PendingEventOp`, `SavedContact.Pending` (as today) |
| 26 | Microsoft asks Magpie to slow down: Magpie waits as long as Microsoft says and tries again. The line shows only after three rounds in a row | "anita.rao@outlook.example: Microsoft asked Magpie to wait. It tries again in a few minutes." | `GraphCalendarClient.Problem` (429 and `Retry-After`) |
| 27 | The connection ends (password changed, permission taken away at Microsoft) | "anita.rao@outlook.example: Connect this Microsoft account again to show its calendar and contacts here." · **Connect again** | `ReauthRequiredException` → `CalendarProblem(…, needsSignIn: true)`; the button calls `GraphAccess.ConnectAsync` |
| 28 | Several Microsoft accounts: each connects by itself and has its own group in the rail. Google accounts are unchanged | — | `CalendarService` (new `CalendarAccounts`), `CalendarGroup` |
| 29 | The account is removed: its token, calendars, events and contacts leave this PC. Nothing is deleted at Microsoft | — | `MailEngine.RemoveAccount` (already removes `account:{id}:…` and calls `ForgetAccount`) |
| 30 | Disconnect, in Settings → Accounts on the account's card | "Calendar and contacts" · "Connected" · **Disconnect**. Question: "Disconnect the calendar and contacts of anita.rao@outlook.example?" — "They leave Magpie on this PC. Nothing is deleted at Microsoft. Your email is not affected." With waiting changes: "2 changes have not reached Microsoft yet and will be lost." | `GraphAccess.Disconnect`; `SettingsWindow.xaml` account card |
| 31 | Setting **Magpie may: Show only** — Connect asks for the read permissions; New event, Save and Delete are off for Microsoft accounts. Changing the setting asks to connect again | In an event of a Microsoft calendar: "Magpie only shows this calendar. Change it in Settings → Accounts." | `MicrosoftCalendarSettings.Access`; `CalendarInfo.CanEdit` = false; `ContactsService.SavingAccounts` |
| 32 | Setting **Ask to connect: As soon as I add the account** — after a Microsoft account is added, Connect starts by itself. If it is cancelled or refused, the account is added all the same | — | `MicrosoftCalendarSettings.Ask`; `AddAccountSignIn.AfterSignInAsync` |
| 33 | Another PC, a settings backup: the backup carries the connection with the other secrets; the accounts copy does not, so the other PC shows the line of row 1 | — | `SecretVault.ExportAll`; `AccountsCopy` unchanged |
| 34 | What leaves this PC: requests to `login.microsoftonline.com` (sign-in) and `graph.microsoft.com` (calendar, contacts) for the user's own account. Nothing goes anywhere else; nothing of it goes to an AI connection | — | `GraphAccess`, `GraphCalendarClient`, `GraphContactsClient` |
| 35 | Google accounts: nothing changes but the words of rows 10, 19, 22, 23 and 24 | — | — |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | Yes, a little | To / Cc / Bcc suggestions already come from saved contacts (`ContactsService.Suggest`, `ComposeWindow.ShowSuggestions`); the contacts of a connected Microsoft account join them. Nothing new in the window |
| Reply | Yes, a little | The same suggestions when you add somebody. Nothing else |
| Reply all | Yes, a little | The same |
| Forward | Yes, a little | The same |
| Drafts | No | A draft keeps the addresses as typed. Nothing about a calendar or a contact is stored in a draft |
| The email window | Yes, a little | The address card's "Add to contacts" / "Show in Contacts" (`HoverMenus` E6) shows when a Microsoft account is connected, not only with a Google account. With a connected Microsoft calendar that Magpie may change, the address card's "New event with …" (E7) and the subject card's "Make an event from this email" (S7) show too, with no Google account: they follow "is there a calendar Magpie can write to" already (`ReaderHover.HasCalendar`). The same cards are in the main reading pane. The invite card is unchanged: it already works for Microsoft accounts and answers by email |
| Right-click on an email | No | The menu has nothing for calendars or contacts today, and MG1 adds nothing to it |
| The bar of ticked emails | No | The same reason: it acts on emails |
| Ctrl+K | Yes | New: "Connect Microsoft calendar and contacts" — "Show the calendar and contacts of a Microsoft account in Magpie." Listed while a Microsoft account is not connected. "Open calendar" stays |
| Settings | Yes | Settings → Accounts: a line "Calendar and contacts" on each Microsoft account's card (Connect / Disconnect) and the row "Microsoft calendar and contacts" with two choices (section 7) |
| Mac | No | The Mac has no Calendar page and no Contacts page (`docs/FEATURES.md` rows 29 and 35: "Not yet"). The Core parts are shared, so they are ready when those pages come |

## 7. Settings it adds

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Calendar and contacts** — Not connected · **Connect** / Connected · **Disconnect** | Accounts → the card of each Microsoft account | Not connected | (found through the row below) |
| **Magpie may** — Show and change / Show only | Accounts → row "Microsoft calendar and contacts" (`RowMicrosoftCalendar`) | Show and change | microsoft outlook hotmail office 365 calendar contacts show only read change permission |
| **Ask to connect** — When I open Calendar or Contacts / As soon as I add the account | Accounts → the same row | When I open Calendar or Contacts | microsoft outlook connect calendar contacts ask add account sign in |

"Magpie may" exists only with pick 2-A, "Ask to connect" only with pick 3-A.
Both go into `AppSettings` (with `Normalise()`), into `SettingsChanges.Snapshot()` and `SaveCore`, and into the Settings search `Index`.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Calendar and Contacts pages on the Mac | The Mac has neither page yet |
| 2 | Calendars other people shared with you, and group calendars | Working in them needs the wider "Shared" permissions. Microsoft's list of an account's calendars can hold a calendar somebody shared with it (https://learn.microsoft.com/graph/outlook-get-shared-events-calendars), so the first build leaves out every calendar whose owner is another address; that keeps the list to your own calendars. Not tried |
| 3 | Making a Teams link from Magpie ("Add a Teams video call") | Works only where the calendar allows Teams; a Microsoft forum answer says personal accounts cannot. Links on existing events are shown |
| 4 | Contacts in folders other than the main Contacts folder; contact pictures; Outlook contact lists | Smaller first build; each is a separate read |
| 5 | Making, renaming or deleting categories | Categories are shown as Groups; managing the list of categories is another part of Graph, not looked up |
| 6 | Reading only what changed (Microsoft's "delta" reads) | The first build reads the window again each round, as it does for Google. The numbers are far below Microsoft's limits (section 10) |
| 7 | Free / busy, finding a time, rooms, proposing a new time | Not in Magpie for Google either |
| 8 | Repeat patterns beyond Daily, Weekly, Monthly; "this and the following events" | The event window offers only those three today |
| 9 | Answering from the invite card through Microsoft, and the card's clash line reading the synced calendar | The card answers by email for every account today; changing that is its own design (it would help Google too) |
| 10 | Your organisation's address book in the suggestions | Needs another permission; not looked up |
| 11 | Microsoft To Do tasks | Not asked |
| 12 | The connection in the accounts copy (another PC connects once itself) | The copy carries the mail sign-in only; adding a second token to it is its own change |
| 13 | A holidays calendar added by Magpie for Microsoft-only users | Magpie adds "Holidays in India" only beside a Google account; Outlook's own holiday calendars show if the user has them |
| 14 | Government and China clouds of Microsoft | Different addresses; nobody asked |
| 15 | Calendar only, or contacts only, for one account | One Connect covers both |

## 9. Doubts and lacunas

### Not verified

| SrNo. | What | Why it matters |
|---|---|---|
| 1 | Nothing was run. There is no .NET SDK here and nobody can run the Windows or the Mac app in this session | Every behaviour in section 5 is a plan |
| 2 | No request was made to Microsoft. Everything about Microsoft is from its documentation pages, read on 26 Dec 2026 | Real accounts often behave differently, most of all personal ones |
| 3 | Your Entra app registration: which permissions it lists, which account types it allows, whether it was registered with a work account, and whether its publisher is verified. Question 4 takes it that it is not: nothing in the repository says it is, and nobody here could look | Decides whether Connect works at all, and whether option 4-C is open to you. If the publisher is verified already, 4-C is done and the default block behind question 4 does not apply |
| 4 | Whether the OneDrive sign-in (16.0.0) has been tried with a real Microsoft account | MG1 copies its pattern |
| 5 | The Google calendar and contacts on Windows (roadmap rows 7 and 9: "not yet tried on Windows") | MG1 changes `CalendarService` and `ContactsService`; a fault there would show for Google too |
| 6 | All-day events and time zones; the biggest page Microsoft gives for a calendar view; whether a contact or event change can be refused when Microsoft's copy is newer | Decided while building, with a real account |
| 7 | The exact error a refused work account gives. Microsoft documents AADSTS90094 and AADSTS900941; others may come | Row 7 of section 5 must catch them; anything unknown falls back to Microsoft's own sentence |
| 8 | That a personal account cannot make a Teams link through Graph | From a Microsoft forum answer, not a documentation page |
| 9 | For option 3-C only: whether one refresh token of a personal account gives both an Outlook mail token and a Graph token | Microsoft says a refresh token is "bound to a combination of user and client, but [isn't] tied to a resource", and also that the scopes of a refresh must be within the scopes first asked for. Not tried |
| 10 | The pictures on the canvas are drawings, made before the new colours of 28.0.0: they have the teal, the cream and the dark title bar of 27.1.0 | Read them for the words and for where things sit, not for the colours |

### Lacunas in what exists

| SrNo. | What | Note |
|---|---|---|
| 1 | No row for item 61 in `docs/ROADMAP-1.2.0.md` | The issue says "Queue item #61", the roadmap on this branch has no such row (looked again on 31 Dec 2026, at 28.0.0: the queue table goes from 53 to 66). I did not edit the roadmap (other designs are prepared beside this one). The row and this design's text go in when you approve |
| 2 | The invite card answers by email. Most likely the event in your own Outlook calendar stays unanswered until you answer it on the Calendar page or in Outlook | True for Google today as well. Left out (section 8, row 9) |
| 3 | A user with their own Microsoft client ID in Settings (`BuiltInSignIn.Microsoft`) | Microsoft says an app may ask for permissions that are not listed in its registration; if that fails for them, the message of row 7 does not fit. To try |

### Outside permissions, costs, privacy, licences

| SrNo. | Topic | What I found | Source |
|---|---|---|---|
| 1 | Permissions | **Calendars.ReadWrite** ("Have full access to user calendars") and **Contacts.ReadWrite** ("Have full access to user contacts") are delegated permissions that need no administrator by themselves, and can be given by personal accounts. The read ones likewise | https://learn.microsoft.com/graph/permissions-reference |
| 2 | Two tokens | An access token is for one resource. Outlook mail (`outlook.office.com`) and Graph (`graph.microsoft.com`) are two resources; a request that names both gets a token for the first | https://learn.microsoft.com/entra/identity-platform/v2-oauth2-auth-code-flow · https://learn.microsoft.com/entra/identity-platform/consent-types-developer |
| 3 | Refresh tokens | Replace themselves on every use; can get tokens for other resources | https://learn.microsoft.com/entra/identity-platform/refresh-tokens |
| 4 | Personal and work accounts | The `common` address takes both. Mail by IMAP with this kind of sign-in is for both too | https://learn.microsoft.com/entra/identity-platform/v2-oauth2-auth-code-flow · https://learn.microsoft.com/exchange/client-developer/legacy-protocols/how-to-authenticate-an-imap-pop-smtp-application-by-using-oauth |
| 5 | Permissions not listed in the registration | An app may ask for them at sign-in; listing them lets an administrator approve the app for everyone at once | https://learn.microsoft.com/entra/identity-platform/consent-types-developer |
| 6 | Unverified publisher | Default since November 2020: users cannot agree to a newly registered app of another organisation that is not publisher verified and asks for more than sign-in and profile. The user sees AADSTS90094 | https://learn.microsoft.com/entra/identity-platform/publisher-verification-overview · https://learn.microsoft.com/entra/identity/enterprise-apps/configure-risk-based-step-up-consent |
| 7 | Getting verified | Needs a verified Microsoft AI Cloud Partner Program account, an app registered with a work or school account, and a publisher domain that is not `*.onmicrosoft.com`. Microsoft says it is free | https://learn.microsoft.com/entra/identity-platform/publisher-verification-overview · https://learn.microsoft.com/microsoft-agent-365/developer/submit-agent-partner-center |
| 8 | Limits | For one app and one mailbox: 10,000 requests in 10 minutes and four at a time. Over the limit Microsoft answers 429 with a time to wait | https://learn.microsoft.com/graph/throttling-limits · https://learn.microsoft.com/graph/throttling |
| 9 | Reading only changes | Exists for a calendar view and for the contacts of a folder | https://learn.microsoft.com/graph/delta-query-events · https://learn.microsoft.com/graph/api/contact-delta |
| 10 | Repeating events | A calendar view gives each occurrence; the rule is a pattern plus a range, not the text rule Google uses | https://learn.microsoft.com/graph/api/resources/calendar · https://learn.microsoft.com/graph/outlook-schedule-recurring-events |
| 11 | Time zones | Times carry a zone name: any Windows name and a list of the others. A reader may ask for one zone with the `Prefer: outlook.timezone` header | https://learn.microsoft.com/graph/api/resources/datetimetimezone |
| 12 | Answers | `accept`, `tentativelyAccept`, `decline`, each with a comment and "send the response" | https://learn.microsoft.com/graph/api/event-accept |
| 13 | Video links | `isOnlineMeeting`, `onlineMeetingProvider`, `onlineMeeting.joinUrl`; a calendar says which providers it allows | https://learn.microsoft.com/graph/outlook-calendar-online-meetings · https://learn.microsoft.com/graph/api/resources/calendar |
| 14 | Contacts | A contact lives in one folder and carries any number of categories. Google's groups (several for one contact) match categories, not folders. A change sends only the changed fields | https://learn.microsoft.com/graph/api/resources/contactfolder · https://learn.microsoft.com/graph/api/contact-update |
| 15 | Costs | I found no charge for these calls on the pages above. I did not read Microsoft's list of paid Graph calls | — |
| 16 | Licence | Microsoft has terms of use for its APIs. I did not read them. Magpie already uses Graph for OneDrive under the same terms | — |
| 17 | Privacy | Events and contacts are kept in `mail.db` on this PC beside the Google ones, the same way. The token is in the vault with the other secrets. Microsoft's page shows broad words ("full access"); Magpie reads and writes only what section 5 lists. A token may also carry permissions the user gave Magpie before (OneDrive) | https://learn.microsoft.com/entra/architecture/authorize-applications-resources-workloads |

### What could make the design impossible

| SrNo. | Risk | What then |
|---|---|---|
| 1 | The app registration allows only one kind of account, or cannot be changed | Connect fails for the other kind; row 7 of section 5 says so. Only you can see this |
| 2 | An organisation lets no user agree to any app | No design gets round it. The administrator approves Magpie, or the user keeps email only |
| 3 | Personal accounts refuse Graph calendar or contacts for an unverified app | Not said anywhere I read, but not tried. It would stop the feature for personal accounts until the publisher is verified |

## 10. Build notes

**Version kind (VB1):** New → **x**. The number comes from `release_prep.py`.

**Core — new files**

| File | What |
|---|---|
| `common/src/Magpie.Core/Auth/GraphAccess.cs` | `GraphAccess`: its own `OAuthService` (as `CloudFilesAuthorization` has), config = `OAuthService.Microsoft(clientId)` with the Graph scopes; `ConnectAsync`, `IsConnected`, `GetAccessTokenAsync`, `Scopes`, `VerifyIdentityAsync`, `Disconnect`, `Forget`; vault keys `account:{id}:graph:refresh` and `…:graph:binding` (kind, address, client id) |
| `common/src/Magpie.Core/Calendar/ICalendarProvider.cs` | The six calls `GoogleCalendarClient` already has: `ListCalendarsAsync`, `ListEventsAsync`, `InsertAsync`, `UpdateAsync`, `RespondAsync`, `DeleteAsync` |
| `common/src/Magpie.Core/Calendar/GraphCalendar.cs` | `GraphCalendarClient`: `/me/calendars` (a calendar whose `owner` is another address is left out), `/me/calendars/{id}/calendarView`, `POST …/events`, `PATCH` / `DELETE /me/events/{id}`, `accept` / `tentativelyAccept` / `decline`; `Parse` / `ToJson` (zones, all-day, the three repeat choices both ways, guests and their answers, join link, reminder); `Problem(status, body)` |
| `common/src/Magpie.Core/Contacts/IContactsProvider.cs`, `GraphContacts.cs` | `GraphContactsClient`: `/me/contacts` (list, create, change, delete), `categories` ↔ `SavedContact.Groups`, `ChangedFields` |
| `common/src/Magpie.Core/Calendar/MicrosoftWords.cs` | Every word of section 5, and `Explain` (Microsoft's error → plain words) |
| `common/src/Magpie.Core/Settings/MicrosoftCalendarSettings.cs` | `AppSettings.MicrosoftCalendar`: `Access` (ShowAndChange default / ShowOnly), `Ask` (OnPage default / AfterAdding), `NotNow`; `Normalise()` |

**Core — changed**

| File | Change |
|---|---|
| `Calendar/CalendarService.cs` | `CalendarAccounts` (Gmail with OAuth, and connected Microsoft accounts) beside `GoogleAccounts`; a provider for each account in place of `new GoogleCalendarClient`; the permission check and its words by provider; "Holidays in India" stays with Google |
| `Contacts/ContactsService.cs` | The same: `SavingAccounts`, provider for each account |
| `Calendar/GoogleCalendar.cs`, `Contacts/GooglePeople.cs` | Only `: ICalendarProvider` / `: IContactsProvider`; `RepeatRule` / `RepeatChoice` move to a shared place |
| `MailEngine.cs` | Makes `GraphAccess`; hands the services a token function that picks Google or Graph by `Account.Kind`; `RemoveAccount` calls `GraphAccess.Forget` |

**Store:** no new table and **no schema number change**. `cal_calendars`, `cal_events` and `saved_contacts` already key on account id and the provider's id as text. The connection is in the vault, not in the store.

**How much Magpie asks of Microsoft:** one account with 5 calendars and 3 pages each is 16 requests every 5 minutes, about 32 in 10 minutes against a limit of 10,000. Contacts: one request for each 100 contacts every 30 minutes. One request at a time for each account.

**Tests** — one `Release<version>Tests.cs`, Core only, with a fake HTTP handler:

| SrNo. | Test |
|---|---|
| 1 | Graph JSON → `CalendarInfo` / `CalendarEvent` and back: zones, all-day, Daily / Weekly / Monthly, guests' answers, join link, reminder |
| 2 | Graph JSON → `SavedContact` and back; categories ↔ Groups; a change sends only changed fields |
| 3 | The scopes asked: Show and change, Show only |
| 4 | Provider by `Account.Kind`; a Microsoft account that is not connected never reaches Graph; Google behaviour unchanged |
| 5 | `MicrosoftWords.Explain`: AADSTS90094, AADSTS900941, 429 with `Retry-After`, a revoked token, an unknown error |
| 6 | Signed in as another address → refused, nothing saved |
| 7 | `Disconnect` and `RemoveAccount` leave no token, calendar, event or contact |
| 8 | `Normalise()` of the new settings; an old settings.json loads |

**Windows**

| Where | Change |
|---|---|
| `Views/CalendarView.xaml`, `Views/ContactsView.xaml` | `ConnectStrip` (one line for each account that is not connected), `ConnectButton`, `ConnectLater`; "Check now"; the new empty words |
| `ViewModels/CalendarViewModel.cs`, `ContactsViewModel.cs` | `ConnectLines`; `NoGoogleAccount` → no calendar account; `CanSave` from `SavingAccounts` |
| New `Services/GraphConnect.cs` | Runs Connect with `SignInLinkWindow`; shows the words of `MicrosoftWords` |
| `Views/EventWindow.xaml(.cs)`, `Views/ContactEditWindow.cs` | The Meet box by provider; the words of section 5 |
| `Views/SettingsWindow.xaml`, `ViewModels/SettingsViewModel.cs`, `ViewModels/SettingsChanges.cs` | The card line, row `RowMicrosoftCalendar`, `Index`, `Snapshot()` and `SaveCore` |
| `Services/ReaderHover.cs` | `HasContacts` from `SavingAccounts`, so "Add to contacts" (E6) shows when any account can save; its "Sign in to a Google account…" words. `Mail/HoverMenus.cs` in Core needs no change |
| `MainWindow.Productivity.cs` | The Ctrl+K command |
| `ViewModels/AddAccountSignIn.cs` | "As soon as I add the account" |
| Colours (new with 28.0.0) | The Connect line, the card line and their words use the app's colour names: words and links in `Brush.Accent.Text`, never a fill. The build checks `theme-contrast` and `theme-role` of `windows/build/xaml_check.py` must pass; a new text colour on a new surface gets a line in `THEME_PAIRS` |

**Windows smoke test:** new `windows/build/ProductivitySmoke/MicrosoftCalendarSmoke.cs` — with a Microsoft account that is not connected, the Calendar and Contacts pages show `ConnectStrip` and `ConnectButton`; with a stand-in provider the rail shows the account's calendars and the Contacts page its people; "Check now" is there; Settings has `RowMicrosoftCalendar`. It cannot sign in to Microsoft.

**Mac:** no visible change. The Core files build for the Mac too; the Mac test project gets nothing new.

**docs/FEATURES.md row (at build time):** "Microsoft calendar and contacts | The calendar and contacts of Outlook.com and Microsoft 365 accounts on the Calendar and Contacts pages, after one Connect for each account | *version* | Yes | Not yet". Rows 29 (Calendar) and 35 (Contacts) keep their words.

**CHANGELOG (at build time):** `### New`, with a "Before it works" line as 9.0.0 has: Connect once for each Microsoft account; a work account may need its administrator.

**Roadmap (at approval):** add the row for item 61 and this design's text to `docs/ROADMAP-1.2.0.md`; put `<!-- closes: #70 -->` in the release section.
