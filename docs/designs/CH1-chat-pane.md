# CH1 — A chat pane next to mail (queue Q67, issue #76)

**Status: the try-out is built (1 Jan 2027, section 10). It is the first step of option A and waits for Krishna's try on his PC. The chat pane is not built. The try on Windows that option A depends on has not been done.**

How the two questions stand: "lets continue with PR#209" (Krishna, 1 Jan 2027) was read as option A, which the canvas says starts with a try-out on his PC before anything else is built. Question 2 (which chat, what kind of account) is not answered; the try-out does not need it, because it offers all three.

| What | Where |
|---|---|
| Canvas (what Krishna was shown) | https://claude.ai/artifact/Wh8w5UdsxwuueVaYfoAGUH — "Magpie chat pane design (CH1)", four boards |
| Roadmap | `docs/ROADMAP-1.2.0.md`, queue row 67 |
| Issue | #76 "[Q67] Chat (Google Chat / Teams) pane" |
| This file | Sections 2–7 are the canvas in words, nothing added. Sections 8 and 9 are checks made on 26 Dec 2026 and are not part of what was shown. Section 10 is the try-out built on 1 Jan 2027. |

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Which way? | **A** the chat site in a pane · **B** Magpie's own chat pane · **C** ways out only (no pane) | **A**, starting with the try-out on your PC. As shown: "Approved" on its own means A. |
| 2 | Which chat do you use, and with what kind of account? | Google Chat · Teams · both — personal · from work or school | No recommendation: it is a fact about how you work. It decides which site the try-out starts with. For personal accounts B cannot work at all. |

One line from the desk research (section 8), not from the canvas: Google's own help page names "embedded in a different application" as a reason to refuse sign-in. If your answer to question 2 is Google Chat, expect the try-out to show the refusal there. Teams has no such published rule that I found.

## 2. What was asked

| SrNo. | Source | Words |
|---|---|---|
| 1 | Issue #76 | "Later idea: a chat pane next to mail." |
| 2 | Issue #76 | Queue item #67. Added automatically from the 7 Oct 2026 chat (everything mentioned goes in the queue until rejected). Label `1.2.0`. |
| 3 | Issue #76 | Still reads "no design yet". The roadmap row is newer: design CH1 shown 26 Dec 2026. |
| 4 | Canvas title | "A chat pane next to mail · CH1 · issue 76" |

The canvas has four boards:

| SrNo. | Board | Section here |
|---|---|---|
| 1 | Option A · the chat site in a pane (recommended, after a try-out) | 3.1 |
| 2 | Options B and C, and what each service allows | 3.2, 3.3, 3.4, 4 |
| 3 | How the pane behaves | 5 |
| 4 | Connections (CN1) and open points | 6, 7 |

## 3. The options as shown

### 3.1 Option A — the chat site in a pane beside your mail (recommended, after a try-out)

As shown: "A Chat button in the title bar opens a pane on the right. Inside it runs Google Chat's or Teams' own web page, signed in there, exactly as in a browser. Magpie adds the frame around it: the button, the dot for unread, and a few ways in and out."

The drawing, left to right:

| SrNo. | Part | What the drawing shows |
|---|---|---|
| 1 | Title bar | Magpie, the version, "Inbox". Buttons: Commands, Calendar, **Chat** (pressed, with a blue dot), Check for new mail, Settings. |
| 2 | Sidebar | New message, Inbox 12, Pinned, Scheduled 1, an account "Work" with Sent, Drafts 2, Archive. |
| 3 | List | Inbox, 12 unread, five emails. |
| 4 | Reader | The open email, "Budget sheet for the March review". Narrower than today, because the pane takes room. |
| 5 | Chat pane | 330 wide. Head: "Chat", a small list reading "Teams · Work" with a ▾, then three small buttons without words (by their shapes: reload, open outside, close). |
| 6 | Inside the pane | A dashed frame: "The service's own page shows here", some plain bubbles, and "Their own box to write in". |

The three notes under the drawing:

| SrNo. | Note | Words as shown |
|---|---|---|
| 1 | The button | Shows and hides the pane (Ctrl+4). A dot means the chat page reports unread messages. Hidden until you switch chat on in Settings. |
| 2 | The pane | Drag its left edge to resize; Magpie remembers the width. In a narrow window it lies over the reader instead of squeezing it. It stays while you switch to Calendar or Contacts. |
| 3 | Inside the frame | Drawn as a plain sketch: the real thing looks the way Teams or Google Chat draws it. Magpie never reads or stores your chat messages. |

Last line of the board: "First step if you pick this: a small try-out on your PC, before the pane is built, to see whether both sites let you sign in inside Magpie. Google has refused sign-in inside the windows of some apps; I cannot test that from here."

### 3.2 Option B — Magpie's own chat pane

As shown: "B is the 'real' built-in chat. It is also the one the two services restrict most, so the table under the drawings matters more than the drawings."

The drawing: the same window with the Chat button; the pane is drawn by Magpie — a list of chats ("Finance team" with 2 unread, "Meera"), messages ("Can you look at line 12?", "On it, back in ten.") and a box reading "Message".

| For / against | Words as shown |
|---|---|
| + | Looks and works like the rest of Magpie; could later search chats and share an email into one. |
| – | Work or school accounts only, on both services. |
| – | Extra permission, set-up outside Magpie, and no live delivery. |
| – | By far the largest build, and it needs upkeep whenever a service changes its rules. |

### 3.3 Option C — no pane, only ways out

The drawing: the window as it is today, no Chat button. The open email has Reply, Forward, More. The More menu shows three lines: "Chat with Finance team in Teams", "Open Teams", "Open Google Chat".

| For / against | Words as shown |
|---|---|
| + | Small and sturdy. Works with every kind of account. |
| + | "Chat with the sender in Teams" straight from an email. |
| – | Chat stays in another window, so it is not what the issue asks for. |
| – | Google Chat has no link that starts a chat with an address, as far as I know. |

### 3.4 The three options side by side, as shown

| SrNo. | Point | A · the site in a pane | B · Magpie's own chat pane | C · ways out only |
|---|---|---|---|---|
| 1 | What you see | Teams or Google Chat as they are, inside Magpie | Chats and messages drawn by Magpie | A menu; chat opens in the browser or the Teams app |
| 2 | Personal accounts | As far as the site lets you sign in | Not possible | Yes |
| 3 | Work or school accounts | Yes | With extra permission | Yes |
| 4 | Calls, meetings, files, reactions | Whatever the site offers; calls open outside | Text first; most of the rest missing | All of it, outside Magpie |
| 5 | New messages | Live, the site does it | Magpie asks every 30 to 60 seconds | Not Magpie's job |
| 6 | Set-up outside Magpie | None | Google Cloud and Microsoft sign-in app changes; sometimes an administrator's yes | None |
| 7 | Size of the build | Medium | Very large: two services, each its own engine | Small |
| 8 | Main risk | A site may refuse sign-in inside an app | The rules of both services; upkeep when they change | It is not a pane |

## 4. What each service allows, as shown

Heading on the canvas: "What Google and Microsoft allow an app like Magpie to do". It is about option B.

| SrNo. | For option B | Google Chat | Microsoft Teams |
|---|---|---|---|
| 1 | Which accounts | Google Workspace (work or school). Personal Gmail accounts cannot use it. | Work or school accounts. Personal Microsoft accounts cannot use it. |
| 2 | Permission at sign-in | Read and send chat messages. Google treats these as sensitive: a public app needs Google's review; your own Google Cloud project in test mode works for the people you list. | Read and send chats. Some organisations only allow it after their administrator agrees. |
| 3 | Set-up outside Magpie | Switch the Chat service on in the Google Cloud project and fill in its "Chat app" page. | Add the chat permissions to the Microsoft sign-in app. |
| 4 | Hearing about new messages | Live delivery needs a server on the internet, which Magpie does not have. Magpie would ask at intervals. | The same. |

Note under the table, as shown: "Written from what I know of the two services' rules for apps. I did not open their pages today, so treat every line as 'to be checked again before B is built'." Section 8 is that check.

## 5. How the pane behaves

As shown: "For option A. Kept small on purpose: Magpie supplies the frame, the service supplies everything inside it."

### 5.1 The pane

| SrNo. | Point | How option A behaves |
|---|---|---|
| 1 | Switching it on | Settings → Chat → choose Google Chat, Teams or both. Only then does the Chat button appear. Off for everyone who does not want it. |
| 2 | Opening and closing | The title-bar button, Ctrl+4, or Ctrl+K → Open chat. Esc with the cursor in the pane does not close it (the chat page uses Esc itself). |
| 3 | Which service shows | A small list in the pane's head: one line per service you switched on. Magpie remembers the last one. |
| 4 | Signing in | Inside the pane, on the service's own sign-in page, once. It is separate from your mail sign-in: Magpie cannot pass your mail password or sign-in on to the chat page. |
| 5 | Staying signed in | The pane keeps its own sign-in on this PC, apart from the reader and from your browser. Settings has "Sign out of chat and clear what it stored". |
| 6 | The dot for unread | Magpie reads only the page's title (the text a browser shows on its tab), where both sites put the number of unread chats. No dot if the title carries none. |
| 7 | Alerts for new chats | Not in the first build. The dot is the only sign; alerts as Windows shows them can be queued. |
| 8 | Links, files, calls | A link in a chat opens in your browser. A file you download goes to your Downloads folder. A call or meeting opens in the browser or the Teams app; the pane has no camera or microphone. |
| 9 | Memory | The chat page is loaded the first time you open the pane, not at start. With the pane closed for 30 minutes Magpie lets the page go and loads it again when needed. |
| 10 | Narrow window | Under about 1,100 wide the pane lies over the reader with a shadow instead of squeezing three columns. |
| 11 | Chat with the sender | In the reader's More menu and on the address card: "Chat with … in Teams" opens the pane on a chat with that address. Teams only: it has a web address for that. Needs a try on Windows. |
| 12 | What Magpie never does | Read, store, search or send chat messages; type into the chat page; show chat text anywhere outside the pane. |

### 5.2 Settings (Settings → Chat)

| SrNo. | Setting | Choices | Starts as |
|---|---|---|---|
| 1 | Chat in Magpie | Off · Google Chat · Teams · Both | Off |
| 2 | Where chat opens | A pane on the right · In my browser (this is option C's behaviour) | A pane on the right |
| 3 | Show a dot for unread chats | On / Off | On |
| 4 | Open chat when Magpie starts | On / Off | Off |
| 5 | Sign out of chat and clear what it stored | A button; asks once | — |

Found by the Settings search under: chat, Teams, Google Chat, message, pane.

### 5.3 What the build would touch, as shown

| SrNo. | Part | As shown |
|---|---|---|
| 1 | Windows | A pane in the main window with its own web part and its own stored sign-in, the title-bar button, the Settings page, the Ctrl+K lines, one icon, "Chat with …" in the More menu and on the address card. |
| 2 | Shared code | The settings block, the words, the rule that reads the unread number from a page title, the Teams chat address. These are what the tests cover. |
| 3 | Libraries | No new outside library. |
| 4 | Version | A new feature, so the first number of the version moves. |

## 6. Connections (CN1) as shown

As shown: "For option A. Most rows say No on purpose: the pane is a guest inside Magpie, and the less Magpie reaches into it, the less can break when a chat site changes."

### 6.1 The eleven places

| SrNo. | Place | Reached | What happens there, or why not |
|---|---|---|---|
| 1 | New message | No | Writing an email and chatting stay separate. The pane can be open beside a New message window, nothing more. |
| 2 | Reply | No | Reply stays as it is. The chat way to answer is "Chat with … in Teams" in the More menu (row 7). |
| 3 | Reply all | No | A group chat with everyone on an email can be queued for Teams; not in the first build. |
| 4 | Forward | No | Magpie does not type into the chat page, so it cannot put an email into a chat. You can copy and paste. |
| 5 | Drafts | No | Nothing to connect: a half-written chat message is kept by the chat site, not by Magpie. |
| 6 | The email window | No | The pane belongs to the main window. One pane, one sign-in; a second copy in every email window would load the chat site again each time. |
| 7 | Right-click | Partly | On the Chat button: Open in browser · Reload · Close chat · Chat settings. On a sender (More menu, address card): "Chat with … in Teams". |
| 8 | The bar of ticked emails | No | There is nothing chat can do with several ticked emails. |
| 9 | Ctrl+K | Yes | Open chat / Close chat · Chat: Teams · Chat: Google Chat · Open chat in browser · Chat settings. |
| 10 | Settings | Yes | A new page, Chat (see 5.2). In the Settings search and in Apply / change tracking. The chat sign-in is not part of the settings backup. |
| 11 | The Mac | No | Not in the first build. The Mac app has a web part that could hold the same pane later. Nobody has run the Mac app yet. |

### 6.2 Other places it touches

| SrNo. | Also touched | Reached | What happens there, or why not |
|---|---|---|---|
| 1 | Calendar, Contacts | Partly | The pane stays open beside them. A contact's card gets "Chat with … in Teams" like the address card. |
| 2 | Search | No | Magpie's search does not look into chats; the chat page has its own search. |
| 3 | Alerts, taskbar count | No | Only the dot on the button in the first build. |
| 4 | AI | No | Magpie's AI never sees chat content. |
| 5 | Accounts copy, backup | No | The chat choice (which service) travels with settings; the chat sign-in never leaves this PC. |
| 6 | Start-up | No | Nothing is loaded for chat at start unless you switch on "Open chat when Magpie starts". |

## 7. Doubts as shown

The roadmap row records two doubts:

| SrNo. | Doubt (roadmap row 67) |
|---|---|
| 1 | Option A stands or falls with whether Google Chat and Teams allow sign-in inside Magpie's web part — to be tried on Windows before anything is built. |
| 2 | Option B works only with work or school accounts on both services (written from memory of their rules, not re-checked). |

The canvas lists five things under "Not verified":

| SrNo. | Not verified, as shown |
|---|---|
| 1 | Whether Google Chat and Teams let you sign in inside Magpie's web part. This is the one thing that can sink option A, so it is tried first, on your PC. |
| 2 | The rules of both services (the table on the options board) are from what I know, not from their pages today. |
| 3 | The dot depends on how each site writes its page title. If a site changes that, the dot stops until Magpie is updated. |
| 4 | The Teams web address that starts a chat with an email address: known to exist, not tried from inside the pane. |
| 5 | These are drawings made by hand in the colours of 28.0.0. Nothing is built and nothing was run. The chat area is a neutral sketch, not either company's real look. |

Everything above this line is the canvas and the roadmap row in words. Everything below was added on 26 Dec 2026 and was not shown to Krishna.

---

## 8. Checked on the web (26 Dec 2026)

Desk research only. It was done from a Linux session with no Windows PC, no Magpie build and no chat account. **It does not replace the try on Windows the roadmap asks for.** A page can say one thing and the site do another; only signing in inside a real WebView2 window settles option A.

How the pages were read: through a page reader on 26 Dec 2026. Short quotes are as the reader returned them; open the page before relying on an exact word. "Not confirmed" means no page I read says it either way.

### 8.1 In short

| SrNo. | Doubt | What the pages say | Result |
|---|---|---|---|
| 1 | Google sign-in inside Magpie's web part (A) | Google's help page lists "embedded in a different application" as a reason to refuse sign-in. Google's 2020 post says sign-ins "from all embedded frameworks" are blocked. WebView2 is not named on any page I read. | Likely refused. Not confirmed for WebView2 by name. The try decides. |
| 2 | Microsoft sign-in inside Magpie's web part (A) | Microsoft's own sign-in library for .NET offers sign-in inside WebView2. No page refuses it as a rule. | Likely allowed. An organisation's own rules can still refuse: not confirmed. |
| 3 | Teams' page working in WebView2 (A) | The supported browsers are Edge, Chrome, Firefox and Safari. A web part inside another app is not on the list. | Not confirmed either way. |
| 4 | Google Chat's page working in another app (A) | No page found that allows or forbids it. | Not confirmed. The sign-in comes first anyway. |
| 5 | B: work or school only | Confirmed for Microsoft in so many words ("Not supported" for personal accounts). For Google the requirement is a Business or Enterprise Google Workspace account. | Stands as shown. |
| 6 | B: Google's permission is "sensitive" | Sending is sensitive. **Reading messages is "restricted"**, the stricter class. | The canvas understates it. |
| 7 | B: no live delivery without a server | Microsoft: a public web address, or an Azure service. Google: a Google Cloud Pub/Sub topic in a project with billing. | Stands as shown, with a more exact reason. |
| 8 | Teams link that starts a chat with an address | Documented by Microsoft. It takes work or school sign-in names. | Stands as shown. Personal Teams: not confirmed. |
| 9 | Google Chat link that starts a chat with an address | None documented. | Stands as shown ("as far as I know"). |

### 8.2 Google: signing in inside another app's web part

| SrNo. | Page | What it says |
|---|---|---|
| 1 | https://support.google.com/accounts/answer/7675428 ("Sign in with a supported browser") | Google may refuse sign-in from browsers that have JavaScript off, have unsafe extensions, "Are being controlled through software automation rather than a human", or "Are embedded in a different application". Developers who built sign-in on the Chromium Embedded Framework are told to "Switch to use browser-based OAuth" or to turn the desktop app into a Progressive Web App. The words "This browser or app may not be secure" are not on this page as the reader returned it; that the message's "Learn more" link leads here is from memory, not re-checked. |
| 2 | https://developers.googleblog.com/en/guidance-to-developers-affected-by-our-effort-to-block-less-secure-browsers-and-applications/ (28 Aug 2020) | "Google Account sign-ins from all embedded frameworks will be blocked starting on January 4, 2021." It names the Chromium Embedded Framework and Embedded Internet Explorer and adds "other non-supported browsers". To be allowed, a browser must have JavaScript on, "must not proxy or alter the network communication", "must not provide automation features", and "must identify itself clearly in the User-Agent when connecting to accounts.google.com". Apps are told to use browser-based sign-in or "a compatible full native browser". |
| 3 | https://developers.googleblog.com/en/upcoming-security-changes-to-googles-oauth-20-authorization-endpoint-in-embedded-webviews/ (29 June 2021) | "All embedded webviews will be blocked starting on September 30, 2021." It names Android WebView, WKWebView and UIWebView. The person sees a `disallowed_useragent` error. This post is about an app asking for permission to an account, not about opening a Google site. |
| 4 | https://developers.google.com/identity/protocols/oauth2/policies ("Use secure browsers") | An app must not send a permission request to an embedded browser under its own control: one where the developer can put in scripts, change where a request goes, or read the session cookies. |

What follows from these four pages:

| SrNo. | Point | Finding |
|---|---|---|
| 1 | Does the rule fit Magpie's pane? | Yes, on its plain words. The pane is a browser embedded in a different application, and WebView2 lets the host app run scripts in the page and read its cookies. |
| 2 | Is WebView2 named? | No. None of the four pages names WebView2. Whether Google refuses it today is **not confirmed**. |
| 3 | Reports from others | The search turned up reports of the refusal inside WebView2 (https://forum.juce.com/t/juce-web-browser-doesnt-support-google-login/49817) and inside another desktop app's web view (https://forum.obsidian.md/t/cant-sign-in-to-google-in-web-viewer-401-malformed/117394). I read these only as search summaries. They are other people's reports, not Google's word. |
| 4 | Personal or Workspace account | The refusal is made at Google's sign-in page, before any chat page loads. Nothing I read limits it to one kind of account. Whether a Workspace administrator can lift it: **not confirmed**. |
| 5 | Getting round it | Pretending to be another browser would break Google's own condition that the browser "identify itself clearly". Not a way out, and not part of the design. |
| 6 | Magpie's mail sign-in | Already done the way Google asks: in your own browser, never in a web part (section 9, row 6). That sign-in cannot be handed to a page in the pane, as the canvas says. |
| 7 | The Mac | Google's 2021 post names WKWebView, the Mac app's web part. The canvas row "The Mac … could hold the same pane later" carries the same doubt. |

### 8.3 Google Chat's page inside another app

| SrNo. | Point | Finding |
|---|---|---|
| 1 | May `chat.google.com` or `mail.google.com/chat` be shown as the page of another app's web part? | **Not confirmed.** I found no Google page that allows it or forbids it. |
| 2 | Would it load? | **Not confirmed.** It can only be seen after sign-in, and sign-in is the doubt in 8.2. |
| 3 | The unread number in the page title (canvas 5.1 row 6) | **Not confirmed** for either site. No page describes it; it has to be looked at on the real site. |

### 8.4 Teams: signing in, and the page inside WebView2

| SrNo. | Page | What it says |
|---|---|---|
| 1 | https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/using-web-browsers | Microsoft's sign-in library for .NET can show the Microsoft sign-in page in "an embedded web view", and on .NET that is "either WinForms or WebView2". The page still recommends the default, "typically the system browser"; its table gives the system browser as the default on .NET 6 and later, where the embedded way needs an extra package (`Microsoft.Identity.Client.Desktop`). |
| 2 | https://learn.microsoft.com/microsoftteams/teams-client-web | "Teams for Web is supported on the following browsers when running on a desktop computer": Microsoft Edge, Chrome and Firefox (latest three versions), Safari (latest two). "The browser must be configured to allow third-party cookies" for some apps. Not on the web: "Popout windows for chat and channel content", and several accounts at once. |
| 3 | https://learn.microsoft.com/microsoftteams/teams-client-system-requirements | Same browser list. The Teams desktop app itself lists WebView2 as a requirement (in the Windows and the Mac tables). |
| 4 | https://support.microsoft.com/en-us/teams/free/get-started/system-requirements-for-microsoft-teams-free | Teams for personal use: for the web it only points to another page, "Use Microsoft Teams on the web". No browser list on this page. |

What follows:

| SrNo. | Point | Finding |
|---|---|---|
| 1 | Sign-in with a work or school account inside WebView2 | Microsoft publishes no refusal like Google's, and ships its own way to do exactly this. Likely to work. |
| 2 | An organisation's own sign-in rules (for example "only from a managed PC or an approved app") | **Not confirmed.** I read no page on how such rules treat a web part inside another app. A work account may be refused by the organisation even where Microsoft allows it. |
| 3 | `teams.microsoft.com` inside WebView2 | **Not confirmed.** WebView2 is built on Edge's engine, and Microsoft's own Teams app uses it, so the page can probably run. But a web part inside another app is not a "supported browser", and I found no Microsoft page that allows or forbids hosting the Teams site this way. |
| 4 | `teams.live.com` (personal accounts) inside WebView2 | **Not confirmed.** I found no browser list for it and no statement about web parts. |
| 5 | Calls and meetings | The canvas already keeps them out of the pane. Nothing read changes that. |

### 8.5 Links that start a chat

| SrNo. | Service | Finding | Page |
|---|---|---|---|
| 1 | Teams | Documented: `https://teams.microsoft.com/l/chat/0/0?users=<user1>,<user2>,...&topicName=<chat name>&message=<precanned text>` (one page shows it with `tenantId=<tenantId>&` in front of `users`). "If a chat already exists, the deep link opens in that chat." `users` takes "the Microsoft Entra UserPrincipalName, such as an email address only". | https://learn.microsoft.com/microsoftteams/platform/concepts/build-and-test/deep-link-teams · https://learn.microsoft.com/microsoftteams/platform/concepts/build-and-test/deep-link-workflow |
| 2 | Teams, several people | The same link takes a list of people and a chat name. This is what the queued "group chat with everyone on an email" (canvas 6.1 row 3) would use. | Same page |
| 3 | Teams, limits | The name it takes is the work or school sign-in name. That is usually the email address but not always, and people outside your organisation may not resolve. For personal Teams: **not confirmed**. How the link behaves when opened inside the pane rather than a browser: **not confirmed** (the canvas says the same). | — |
| 4 | Google Chat | No documented link that opens a chat with an address. Google's help only describes New chat → type a name or address (https://support.google.com/chat/answer/7652736, read as a search summary). The Chat API can look up an existing chat with a person (`spaces.findDirectMessage`), but that is option B's road, not a link. | https://developers.google.com/workspace/chat/api/reference/rest/v1/spaces/findDirectMessage |

### 8.6 Option B: what the Google Chat API allows

| SrNo. | Point | What the page says | Page |
|---|---|---|---|
| 1 | Which accounts | Needed: "A Business or Enterprise Google Workspace account with access to Google Chat." No page I read says in so many words that a personal Gmail account is refused: **not confirmed in those words**, but no personal route is offered. | https://developers.google.com/workspace/chat/authenticate-authorize-chat-user |
| 2 | Set-up outside Magpie | "Enable and configure the Google Chat API" with a name, picture and description for a Chat app; set up the consent screen; choose who may use it (Internal, or External with listed test users); make a "Desktop app" sign-in client. | Same page |
| 3 | Permission to send | `chat.messages.create` — **sensitive**: "additional app verification". | https://developers.google.com/workspace/chat/authenticate-authorize |
| 4 | Permission to read messages | `chat.messages.readonly` and `chat.messages` — **restricted**: they "require you to go through the restricted scope verification process". | Same page |
| 5 | Permission to list chats, members, read marks | `chat.spaces.readonly`, `chat.memberships.readonly`, `chat.users.readstate` — sensitive. | Same page |
| 6 | Hearing about new messages | Through the Google Workspace Events API: "Your Pub/Sub topic serves as the notification endpoint". It needs a Google Cloud project with billing switched on and the Pub/Sub service. Whether a desktop app could read that queue itself: **not confirmed**. Without it, Magpie asks at intervals, as the canvas says. | https://developers.google.com/workspace/events/guides/create-subscription |

### 8.7 Option B: what Microsoft Graph allows

| SrNo. | Point | What the page says | Page |
|---|---|---|---|
| 1 | List chats | Work or school account: `Chat.ReadBasic`, `Chat.Read`, `Chat.ReadWrite`. Personal Microsoft account: "Not supported." | https://learn.microsoft.com/graph/api/chat-list |
| 2 | Send a message | Work or school account: `ChatMessage.Send` (or `Chat.ReadWrite`). Personal Microsoft account: "Not supported." | https://learn.microsoft.com/en-us/graph/api/chat-post-messages |
| 3 | Does an administrator have to agree? | For `Chat.Read`, `Chat.ReadWrite`, `Chat.ReadBasic` and `ChatMessage.Send` the reference says administrator consent is not required. An organisation can still switch off people agreeing for themselves (the canvas says "some organisations"): not re-read today. | https://learn.microsoft.com/graph/permissions-reference |
| 4 | Hearing about new messages, by web address | "you must create a publicly accessible, HTTPS-secured endpoint". A desktop app has none. | https://learn.microsoft.com/graph/change-notifications-delivery-webhooks |
| 5 | Hearing about new messages, other ways | Azure Event Hubs or Azure Event Grid: no public address needed, but "You need to provision an event hub" — a paid Azure service somebody must own. | https://learn.microsoft.com/graph/change-notifications-delivery-event-hubs · https://learn.microsoft.com/en-us/graph/change-notifications-overview |
| 6 | New messages in all of one person's chats | Work or school: `Chat.Read`. Personal: "Not supported." A subscription lasts at most three days and must be renewed. | https://learn.microsoft.com/graph/teams-changenotifications-chatmessage · https://learn.microsoft.com/en-us/graph/change-notifications-overview |

### 8.8 Where the canvas and the pages differ

| SrNo. | Canvas | Pages | Weight |
|---|---|---|---|
| 1 | "Google treats these as sensitive" (section 4, row 2) | Sending is sensitive; reading messages is restricted, the stricter class. | Makes B harder for Google than shown. Does not change A or C. |
| 2 | "Live delivery needs a server on the internet" (section 4, row 4) | Google: a Pub/Sub topic in a Cloud project with billing. Microsoft: a public web address, or an Azure event service. | Same outcome (Magpie asks at intervals); the reason is more exact. |
| 3 | "Google has refused sign-in inside the windows of some apps" (3.1) | Google's published rule is wider: any browser "embedded in a different application" may be refused. | Makes the try-out more likely to fail for Google Chat than the canvas suggests. |
| 4 | Row 2 of 3.4, personal accounts under A: "As far as the site lets you sign in" | Same doubt for Google with either kind of account; no published refusal for Microsoft. | Agrees. |

Nothing read contradicts the recommendation as shown (A, after the try-out). It does say where the try-out is most likely to fail.

### 8.9 Not confirmed

| SrNo. | Not confirmed by desk research |
|---|---|
| 1 | Whether Google refuses sign-in inside WebView2 today. The rule fits; WebView2 is not named. |
| 2 | Whether a Google Workspace administrator can allow it for their own people. |
| 3 | Whether `mail.google.com/chat` or `chat.google.com` may be shown in another app's web part, and whether it loads there. |
| 4 | Whether `teams.microsoft.com` works in a WebView2 window that is not Microsoft's own, and whether Microsoft minds. |
| 5 | Whether `teams.live.com` (personal) works there. |
| 6 | How an organisation's sign-in rules treat a web part inside another app. |
| 7 | Whether either site writes the number of unread chats into its page title. |
| 8 | How the Teams chat link behaves when opened inside the pane, and whether it works for personal Teams. |
| 9 | Whether a personal Gmail account is refused by the Chat API in so many words (only the Workspace requirement was read). |

### 8.10 What still has to be tried on Windows

| SrNo. | Try | Why desk research cannot answer it |
|---|---|---|
| 1 | Sign in to Google Chat inside a bare WebView2 window, with the kind of account you use | Google decides at sign-in, per browser and per moment. |
| 2 | Sign in to Teams inside the same window (`teams.microsoft.com`, and `teams.live.com` if you use a personal account) | An organisation's own rules only show at sign-in. |
| 3 | Close and open the window: still signed in? | Depends on what each site stores. |
| 4 | Read the window's title with unread chats waiting | The dot depends on it. |
| 5 | Open the Teams chat link for one address inside the window | "Chat with … in Teams" depends on it. |

## 9. Checked against main (26 Dec 2026)

Read in the code of this branch (cut from `main`, release 27.1.0). Nothing was built or run: there is no .NET SDK in this session, and nobody can run the Windows or the Mac app here.

### 9.1 What main has today

| SrNo. | Point | What is in the code | File |
|---|---|---|---|
| 1 | Chat | Nothing. No chat pane, button, setting or address of either chat site anywhere in the code. `AppSettings` has no chat block. | search over `*.cs`, `*.xaml`, `*.axaml`; `common/src/Magpie.Core/Settings/AppSettings.cs` |
| 2 | Layout of the main window | `BodyGrid` has five columns: sidebar (`SidebarColumn`; 264 wide to start, 200 to 420, or a 64-wide icon rail), a thin one, the list (`ListColumn`, 400 wide, 300 to 700), a 5-wide splitter, the reader (the rest, at least 420). There is no column to the right of the reader. The window opens at 1320 × 840 and cannot go under 980 wide. | `windows/Magpie.App/MainWindow.xaml`; `WindowPlacement` in `common/src/Magpie.Core/Settings/AppSettings.cs` |
| 3 | Mail, Calendar, Contacts | Three views that replace one another. `CalendarView` and `ContactsView` sit over columns 2 to 4 (list, splitter, reader); the reader shows only on `IsMailView`. `IsMailView` is `!IsCalendarView && !IsContactsView`; switching one on switches the other off (`OnIsCalendarViewChanged`, `OnIsContactsViewChanged`). | `MainWindow.xaml`; `windows/Magpie.App/ViewModels/MainViewModel.cs` |
| 4 | Keys | Ctrl+1 mail, Ctrl+2 Calendar, Ctrl+3 Contacts, Ctrl+K Commands. Ctrl+4 is free. Ctrl+K lines are added one by one ("Open calendar", "Return to mail" …). | `MainWindow.xaml.cs`; `MainWindow.Productivity.cs` |
| 5 | Title bar | Buttons on the right: Commands (Ctrl+K), Calendar, Check for new mail (F5), Settings, then the update button. Style `Button.TitleBar`. No button there carries a dot today. | `MainWindow.xaml` |
| 6 | Mail sign-in | In your own browser, with a small listener on this PC for the answer (`OAuthService`; its comment says "loopback redirect"). Never in a web part. | `common/src/Magpie.Core/Auth/OAuth.cs` |
| 7 | Web parts (WebView2) | The reader (`Web` in `MainWindow.xaml`), the email window, the compose editor, the signature editor, the two preview windows and the PDF printer share one set-up, `WebHost.InitAsync`, with stored data in `AppPaths.WebView2Data`. The protected-message window has its own (row 9). Package `Microsoft.Web.WebView2` 1.0.4191.47. | `windows/Magpie.App/Services/WebHost.cs`; `Magpie.App.csproj` |
| 8 | What those web parts may load | Only Magpie's own pages. The reader cancels every other address and hands it to `Reader.OnLink` (your browser). `WebHost.InitAsync` also switches off saved passwords and form filling. No web part on main shows an outside site or holds a sign-in. | `MainWindow.xaml.cs` (`InitWebAsync`); `WebHost.cs` |
| 9 | A web part with its own stored data | One exists: the protected-message window makes its own store under `WebHost.DataDir` + `SecureReader` with its own profile. That profile is private (`IsInPrivateModeEnabled`): it keeps nothing once the window closes. | `windows/Magpie.App/Views/SecureMessageWindow.cs` |
| 10 | Settings pages | General, Accounts, AI features, Rules, Signatures & replies, Appearance, Fonts & text, AI writing, Notifications, Templates, Keyboard shortcuts, Updates, About. No Chat page. | `windows/Magpie.App/Views/SettingsWindow.xaml` |
| 11 | More menu | Built in one place for both the main reader and an email's own window (`ReaderActions.MoreMenu(IReaderHost …)`; the host is `MainWindow` or `ThreadWindow`). | `windows/Magpie.App/Services/ReaderActions.cs` |
| 12 | Address card | Lines E1 to E12 (`HoverMenus.ForAddress`), run by `ReaderHover`. The email window has its own `ReaderHover` too. | `common/src/Magpie.Core/Mail/HoverMenus.cs`; `windows/Magpie.App/Views/ThreadWindow.cs` |
| 13 | The Mac's web part | WKWebView, written "for Magpie's own pages"; "Links never navigate the view". | `macOS/Magpie.Mac/Services/WebSurface.cs` |

### 9.2 Where a pane would hook in

| SrNo. | Part of the design | Hook on main | Note |
|---|---|---|---|
| 1 | The pane itself | A new column (and splitter) at the right end of `BodyGrid`, outside columns 2 to 4 | Then Calendar and Contacts, which cover columns 2 to 4, leave it alone — which is what "It stays while you switch to Calendar or Contacts" needs. |
| 2 | Show / hide | Its own switch in `MainViewModel`, not part of `IsMailView` | The pane is not a fourth view; the three views stay as they are. |
| 3 | Ctrl+4, Ctrl+K lines | Beside the Ctrl+1 to Ctrl+3 lines in `MainWindow.xaml.cs`; `Add(…)` lines in `MainWindow.Productivity.cs` | Ctrl+4 is free. |
| 4 | Title-bar button with a dot | Between Calendar and Check for new mail, as drawn | The dot is new; both themes need its colour. |
| 5 | The web part | A second `WebView2` with its own set-up, not `WebHost.InitAsync` | That set-up is made to keep outside sites out; the chat pane needs the opposite, limited to the chat and sign-in addresses. |
| 6 | Its own stored sign-in | Its own data folder, as `SecureMessageWindow` does | Keeps the chat sign-in apart from the reader, as shown in 5.1 row 5. That window only shows the way to a separate folder: its profile is private and keeps nothing, so a web part that keeps a sign-in between starts would be the first on main. |
| 7 | Settings → Chat | A new page and a new block in `AppSettings` with `Normalise()`, in `Snapshot()` and `SaveCore`, and in the Settings search | CLAUDE.md conventions. |
| 8 | "Chat with … in Teams" | `ReaderActions.MoreMenu`, a new line in `HoverMenus.ForAddress` | See 9.3 row 1. |

### 9.3 Doubts from reading the code

| SrNo. | Doubt | Why |
|---|---|---|
| 1 | The email window | The canvas says the email window is not reached (6.1 row 6). But the More menu and the address card are shared with it. "Chat with … in Teams" would show there too unless it is left out on purpose, or it would have to bring the main window forward to open the pane. To settle before the build. |
| 2 | "Lies over the reader with a shadow" (5.1 row 10) | The reader is itself a WebView2. In WPF a WebView2 is a window of its own inside Magpie's window, and ordinary WPF drawing (a shadow) does not paint on top of it. From memory of WPF, not tried here. The narrow-window look needs a try on Windows. |
| 3 | Room | The list at its smallest (300) + splitter (5) + the reader at its smallest (420) + a 330 pane is 1,055 before the sidebar. With the sidebar as it starts (264) that is about 1,320 — the width the window opens at. With the icon rail (64) it is about 1,120. The canvas says the pane lies over the reader "under about 1,100", which fits the icon rail only. With a normal sidebar the list and the reader are at their smallest from the first moment. The numbers need one more look when the pane is drawn for real. |
| 4 | First web part with an outside site | Every web part on main shows only Magpie's own pages. The chat pane would be the first to run a site Magpie does not control, signed in. That is a new kind of thing for the app, not a copy of the reader. |
| 5 | Version numbers on the canvas | The drawings show "v29.0.0" and say "the colours of 28.0.0". `main` is 27.1.0. Only the drawings' label; nothing depends on it. |
| 6 | The contact's card (6.2 row 1) | Not looked at in the code. `ContactsView.xaml` was only skimmed. |
| 7 | The Mac | Same sign-in doubt as Windows, and Google's 2021 post names WKWebView. Nobody has run the Mac app yet. |

## 10. The try-out (built 1 Jan 2027)

The canvas says of option A: "First step if you pick this: a small try-out on your PC, before the pane is built, to see whether both sites let you sign in inside Magpie." This section is that try-out. It is one window, opened from Ctrl+K. It is not the pane: no button in the title bar, no Settings page, no dot, nothing in the More menu.

Nothing in this section was seen on a screen. It was built and checked in a Linux session; the Windows app cannot be run there. The on-screen test in CI starts the window with a real web part and a stand-in page of its own. No chat site was opened and nobody signed in. What Teams and Google Chat do inside the window is exactly what the try is for.

### 10.1 How to run it

| SrNo. | Step | What to do |
|---|---|---|
| 1 | Get the build | Install the test version of this pull request (Settings → Updates → Include test versions), or the release once the pull request is merged. |
| 2 | Open it | Ctrl+K, type "chat", choose **Chat try-out**. |
| 3 | Choose the site | **Teams (work or school account)**, **Teams (personal account)** or **Google Chat**, then **Open**. |
| 4 | Do the seven steps | They are listed in the window, and in 10.2 with the doubt each one answers. |
| 5 | Send what you saw | **Copy the notes**, paste them in the chat or on the pull request, and add what you saw for each step. |

### 10.2 The seven steps and what each answers

| SrNo. | Step in the window | Answers | Doubt in this file |
|---|---|---|---|
| 1 | Choose the chat you use and press Open. Sign in on the site's own page. | Does the site let you sign in inside Magpie? | 8.10 rows 1 and 2; 7, "Not verified" row 1 |
| 2 | If the site refuses the sign-in, that is the answer for that site. Note what it says. | Which site sinks option A, and with what words | 8.1 rows 1 and 2 |
| 3 | Close the window, open it again and see whether you are still signed in. | Does the sign-in stay between starts? | 8.10 row 3; 5.1 row 5 |
| 4 | With an unread chat waiting, look at the Title line. | Does the page title carry the number of unread chats? The dot depends on it. | 8.10 row 4; 8.3 row 3; 5.1 row 6 |
| 5 | Tick **Show at the pane's width**. | Is the site usable in a pane 330 wide? | 9.3 row 3 |
| 6 | Teams only: type a colleague's email address and press **Start a chat**. | Does Teams' chat link work inside the window? | 8.10 row 5; 5.1 row 11 |
| 7 | Press **Copy the notes** and send them. | — | — |

### 10.3 What the window does and does not do

| SrNo. | Point | In the try-out |
|---|---|---|
| 1 | Its own stored sign-in | A folder of its own, `ChatTryout`, beside the reader's web data on this PC. Not a private one: it has to keep the sign-in for step 3. The first web part on main that keeps a sign-in (9.2 row 6). |
| 2 | Sign out | **Sign out of chat and clear what it stored** (the words of 5.2 row 5) asks once, then removes everything the web part stored and shows an empty page. |
| 3 | What may load | Any page over https, and the empty page. Not limited to the chat sites: a work sign-in can pass through the organisation's own sign-in site. Everything else (http, a file, a link that starts another app such as the Teams app) is refused and noted. |
| 4 | Its name towards the site | The web part's own. Magpie does not pretend to be another browser (8.2 row 5). The on-screen test checks that the name is not changed. |
| 5 | What Magpie reads | The site's name from the address, and the page's title. Nothing from inside a page. |
| 6 | What Magpie puts into the page | Nothing: no script, no text, no way for the page to call Magpie. Saved passwords and form filling are off. |
| 7 | A page asks for a new window | It opens in the same window, and the notes say so. If a sign-in needs a real second window, this is where it shows. |
| 8 | A page asks for the microphone, the camera, alerts, your location | Refused and noted (5.1 row 8: the pane has no camera or microphone). |
| 9 | A download | Stopped and noted. The try-out saves no files. |
| 10 | The unread number | The first number in round brackets in the title, 1 to 3 digits, "(99+)" reads as 99, "(0)" and "(2026)" read as none. A guess until step 4 has been looked at on the real sites. |
| 11 | A page without a title | The web part then gives the address as the title. A sign-in address can carry secrets, so a title that looks like an address is shown and noted as "no title". |
| 12 | The notes | Time, then one line: which site was opened, the site names the window went through, whether a page loaded (and the site's answer when it was 400 or more), each title with the number read from it, and what was refused. Never more of an address than the site's name. At most 200 lines; only in memory, gone when the window closes. |
| 13 | One window | A second Ctrl+K → Chat try-out brings the open one to the front: two would share one sign-in. |
| 14 | Esc | Does not close the window (5.1 row 2: the chat page uses Esc itself). |

### 10.4 Where it is in the code

| SrNo. | Part | File |
|---|---|---|
| 1 | Every word and rule (the sites, what may open, the title and the number in it, Teams' chat link, the notes) | `common/src/Magpie.Core/Chat/ChatTryout.cs` |
| 2 | The window (built in code, its own web part) | `windows/Magpie.App/Views/ChatTryoutWindow.cs` |
| 3 | The Ctrl+K line | `windows/Magpie.App/MainWindow.Productivity.cs` |
| 4 | Tests of the rules | `common/tests/Magpie.Core.Tests/Release2910Tests.cs` |
| 5 | On-screen test (a real web part, a stand-in page, no chat site) | `windows/build/ProductivitySmoke/ChatTryoutSmoke.cs` |

The rule for the unread number and Teams' chat address are the two pieces 5.3 row 2 names as shared code for the pane. They are written once here and the pane can use them.

### 10.5 Connections (CN1) of the try-out

| SrNo. | Place | Reached | What happens there, or why not |
|---|---|---|---|
| 1 | New message | No | The try-out is a window of its own; it can stay open beside one. |
| 2 | Reply | No | Nothing to connect before the pane exists. |
| 3 | Reply all | No | The same. |
| 4 | Forward | No | The same. |
| 5 | Drafts | No | The same. |
| 6 | The email window | No | The try-out opens from the main window's Ctrl+K only. |
| 7 | Right-click | No | No menu has a line for it. |
| 8 | The bar of ticked emails | No | Nothing chat can do with ticked emails. |
| 9 | Ctrl+K | Yes | **Chat try-out**: opens the window, or brings it to the front. Found under chat, Teams, Google Chat, pane, try, test, sign in, message. |
| 10 | Settings | No | No setting. The try-out is switched on by opening it and leaves nothing behind but its own folder, which its Sign out button empties. |
| 11 | The Mac | No | Not built. Google's 2021 post names the Mac's web part (8.2 row 7); nobody has run the Mac app yet. |

### 10.6 What the try-out cannot tell

| SrNo. | Point | Why |
|---|---|---|
| 1 | Whether the pane can lie over the reader in a narrow window | That is about two web parts in one window (9.3 row 2). The try-out has one. |
| 2 | Calls and meetings | Kept out of the pane by the design. The try-out refuses the microphone and the camera, so a call started there will not work. |
| 3 | How an organisation's sign-in rules treat the finished pane | The try-out shows how they treat this window on this PC today; an organisation can change its rules. |
| 4 | A sign-in that needs a real second window | The try-out opens it in the same window. If the sign-in then fails, the notes show the new-window line just before, and the pane will need a second window for sign-in. |

### 10.7 After the try

| SrNo. | What the try shows | What follows |
|---|---|---|
| 1 | The chat you use signs in and stays signed in | The pane of sections 3.1 and 5 can be built. Two points are settled first: the email window (9.3 row 1) and the narrow window (9.3 row 2). |
| 2 | Teams signs in, Google Chat refuses | The pane is built for Teams only; Google Chat gets "In my browser" (option C's way, 5.2 row 2). Your call. |
| 3 | Both refuse | Option A is off. Option C, or nothing. B stays the very large build of 3.2. |
| 4 | The title carries no number | The pane is built without the dot (5.1 row 6 already says "No dot if the title carries none"). |
| 5 | The pane is built | The try-out is taken out in the same release; its folder is removed at the first start of that version. |
