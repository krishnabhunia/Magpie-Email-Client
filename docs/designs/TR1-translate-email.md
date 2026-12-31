# TR1 — Translate an email you received (queue Q60, issue #69)

**Design written 26 Dec 2026, shown 31 Dec 2026 — waiting for Krishna's answer. Nothing is built.**

Canvas: [open the canvas](https://claude.ai/artifact/LFiruR6UaoBPf7Zyhct5fu) (yours alone until you share it) · the same page as a file: `docs/designs/TR1-translate-email.html`

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Where does the translation show? | **A** above the original, the original stays below · **B** in place of the text, with **Show original** · **C** side by side | **A** is the default. B becomes a choice in Settings. C is left out of the first build. |
| 2 | When does Magpie translate? | **A** only when you click **Translate** · **B** also a line that offers it on emails written in another script · **C** by itself when you open such an email | **A**. B is a switch in Settings, off. C is not built. |
| 3 | How much does one click translate? | **A** the one email you clicked · **B** every email of the conversation | **A**. B is left out of the first build. |
| 4 | Are translations kept? | **A** kept on this PC: the newest 500, 90 days · **B** never kept · **C** kept with no limit | **A** is the default. B is the same switch turned off. C is not built. |
| 5 | Which language does it translate into? | **A** the language Windows is shown in, changed in Settings, with a ▾ on the translation for another language · **B** asked on every click · **C** only the one in Settings | **A**. |

Answer in one line, for example: `TR1 approved: 1-A, 2-A, 3-A, 4-A, 5-A`.

Not a question, because the rest of Magpie already works this way: Translate is **off until you switch it on**, it has **its own permission**, and a model on this PC never asks (section 5, rows 1 and 3).

## 2. What was asked

| SrNo. | Where | Who and when | The words |
|---|---|---|---|
| 1 | Issue #69, title | Opened 7 Oct 2026 from Krishna's GitHub account, label `1.2.0`, no comments (read 26 Dec 2026) | "[Q60] Translate an email with AI" |
| 2 | Issue #69, text | The same | "Queue item #60 (no design yet)." |
| 3 | Issue #69, text | The same | "Reader action 'Translate to <language>' using the active AI connection; shows the translation above the original." |
| 4 | Issue #69, text | The same | "Status: queued — design first. Added automatically from the 7 Oct 2026 chat (Krishna's standing rule: everything mentioned goes in the queue until he rejects it)." |
| 5 | Issue #77 (the desktop workspace plan of 7 Oct 2026) | Read 26 Dec 2026 | "translation with explicit feature/provider consent and bounded cache" |
| 6 | `docs/ROADMAP-1.2.0.md`, the #77 check of 26 Dec 2026, row 10 and remaining piece 6 | Written 26 Dec 2026 | Still missing: "Translating an email you received. A switch and a consent of its own (it shares Rewrite's). No store of translations, so nothing to bound" · "Translate an email you received, with its own consent and a store with a size limit" |

The queue table of `docs/ROADMAP-1.2.0.md` has no row 60 (it goes 51, 53, 66; looked at again on 31 Dec 2026). I did not add one: that file is not to be changed on this branch.

## 3. What Magpie has today

Everything below was read in the code of `main` at release 27.1.0, on 26 Dec 2026. Nothing was run. The 41 files that changed up to 28.0.0 (the new colours) were looked at again on 31 Dec 2026: every row below that rests on one of them still holds, and one thing was corrected — AI's colour is violet since 28.0.0, no longer indigo (section 5, row 5; build notes 6 and 10).

| SrNo. | Thing | Where in the code | Since |
|---|---|---|---|
| 1 | AI is off until switched on; one switch per feature; a permission per feature, per connection and per address of the provider; a model on this PC never asks | `common/src/Magpie.Core/Ai/AiService.cs`: `Availability`, `IsVisible`, `Require`, `ConsentKey`, `NeedsConsent`, `IsLocal`; `AiSettings.Consents` in `Settings/AppSettings.cs` | 1.0.0 (27 Sep 2026); several connections 2.1.0 (30 Sep 2026) |
| 2 | The permission window: **WHAT IS SENT**, **WHERE**, **Not now** / **Allow** | `windows/Magpie.App/Views/ConsentDialog.xaml(.cs)`: `ConsentDialog.Ask(feature, messageCount)` | 1.0.0 (27 Sep 2026) |
| 3 | Taking permission back: **Forget the permissions I gave** (clears every feature at once), each feature's switch, **Enable AI features** | `Views/SettingsWindow.xaml` (AI features page), `SettingsViewModel.ForgetConsents` | In the code today; CHANGELOG.md does not date the link |
| 4 | Summary of a conversation: a card in the reader's head, kept on this PC, one per conversation, no size limit | `ThreadViewModel.Summarise` / `RunSummaryAsync`, `Views/ReaderHeadView.xaml` (`Card.Ai`), table `summaries` (`MailStore.GetSummary` / `SaveSummary`) | 1.0.0 (27 Sep 2026) |
| 5 | Translate **while writing**: select text → **Translate**, shown before it replaces anything. It uses Rewrite's switch and Rewrite's permission | `Mail/ComposeTranslation.cs` (`Instruction(language)`, 1–60 characters), `ComposeViewModel.TranslationLanguage` / `TranslationLanguages` (ten languages), `ComposeWindow.xaml` `TranslationLanguagePicker` / `TranslateSelectionButton` | 16.0.0 (7 Nov 2026) |
| 6 | A language list for AI replies, with **Match original** | `Settings/AiReplySettings.cs`: `Languages` | 10.0.0 (24 Oct 2026); more languages 13.0.0 (3 Nov 2026) |
| 7 | An email's text as plain text; cutting the older emails quoted under a reply | `Mail/MimeText.cs`: `Extract` — `MessageBody.Text` is the sender's own plain-text part when the email has one; only an email without one gets its text made from the HTML by `HtmlToText` (keeps a link's words, drops its address). `StripQuoted` stops at the first mark it knows (section 9, doubts 8 and 18) | In the code today; used by summaries since 1.0.0 |
| 8 | For AI reply and forward drafts only, the email text is given to the model as quoted data, never as instructions. Summaries, suggested replies, Draft and Rewrite send their text without that rule | `AiService.SharedSafety` (used by `ReplySystem` and `ForwardSystem` alone), the `email_context_json` block | In the code today; CHANGELOG.md does not date it |
| 9 | The reading page: one page for a conversation; each open email has **Reply · Reply all · Forward · Security…**; the page tells Magpie which button was pressed | `Mail/HtmlRenderer.cs`: `BuildConversation`, `RenderMessage`; `windows/Magpie.App/Services/ReaderHover.cs`: `OnMessage`. The `headersButton` argument keeps a Windows-only button off the Mac's page | Headers button 19.0.0 (14 Nov 2026) |
| 10 | Signed and encrypted emails: opened in their own window; decrypted text is never stored and never given to AI | `ViewModels/ThreadSecurity.cs` (`OpenSecurityAsync`), `Security/SecureMailService.cs` (`IsProtected`), `docs/SECURE-MAIL.md` | 16.0.0 (7 Nov 2026) |
| 11 | An email in its own window uses the same head and the same page | `Views/ThreadWindow.cs`, `Views/ReaderHeadView.xaml`, `Services/ReaderActions.cs` (`IReaderHost`); settings reach open windows through `ThreadWindow.OnSettingsChanged` → `RefreshAiVisibility` | 21.0.0 and 21.0.1 (23 Nov 2026) |
| 12 | Getting an email's text when it is not on this PC yet | `MailEngine.FetchBodyAsync`, `ThreadViewModel.LoadAsync` (**Try again**) | In the code today |
| 13 | Ctrl+K commands, with a reason when one cannot run; two AI ones exist: **Draft with AI**, **AI settings** | `windows/Magpie.App/MainWindow.Productivity.cs`: `OpenCommands()` | 7.0.0 (8 Oct 2026) |
| 14 | A small table that is created on every start, has a size limit and an age limit, and leaves the schema number alone | `Storage/MailStore.DraftGroups.cs` (`MaxDraftGroups` = 2,000, `DraftGroupRetentionDays` = 180); `MailStore.SchemaVersion` = 11 | 26.0.0 (10 Dec 2026) |
| 15 | Every copy of one email, found by its Message-ID (Gmail keeps one email in several folders) | `Storage/MailStore.Trash.cs`: `CopiesOf` | 6.0.0 (8 Oct 2026) |
| 16 | Accounts on a new computer: AI settings come along if you choose so; permissions never do | `Settings/AccountsCopy.cs`: `AiOf` ("consent is asked again on each PC") | 12.0.0 (2 Nov 2026) |
| 17 | The Mac has no AI features at all | Nothing in `macOS/Magpie.Mac` uses `AiService`; `ReaderViewModel.OnPageMessage` knows only link, reply, replyall, forward, att, retry; `docs/FEATURES.md` says "Not yet" for every AI row | Mac app 8.0.0 (10 Oct 2026) |

What is **not** there today:

| SrNo. | Missing | How I checked |
|---|---|---|
| 1 | Any way to translate an email you received | No "translate" in the reader, the reading page, the right-click menu or the Ctrl+K list |
| 2 | A switch and a permission for it | `AiFeature` ends at `ForwardDraft` (= 5) |
| 3 | A place where translations are kept | No such table in `MailStore` |
| 4 | Anything that knows which language an email is in | No code in `common/src`, `windows/Magpie.App` or `macOS` reads the `Content-Language` header or looks at the letters of a text; the program never asks Windows for its language (`CultureInfo.CurrentUICulture` appears in one test only) |

## 4. Options

### Question 1 — where the translation shows

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | A block inside that email, above its text. The original stays below, untouched | The issue's own words. You can compare line by line. Pictures, tables and links stay where they are, in the original. Nothing hides the fact that it is a translation | A long email becomes twice as long to scroll | **Recommended, the default** |
| B | The translation stands in place of the text. A line says **Translated into English** with **Show original** | One text on screen. Good for long emails | Easy to forget you are not reading the sender's own words. Pictures and tables are out of sight until you ask | A choice in Settings: **Where a translation shows** |
| C | Original on the left, translation on the right | Best for comparing | The reading pane is narrow; under about 900 px it would stack and become A anyway. Needs its own layout in the reading page | Left out of the first build |

### Question 2 — when Magpie translates

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Only when you click **Translate** on an email | Nothing leaves this PC without a click. No cost you did not ask for. Matches the permission's words | You have to notice the button | **Recommended, the default** |
| B | A as well, plus one line on emails written in another script: **This email is written in another script.** · **Translate into English**. Magpie works that out on this PC by looking at the letters. Nothing is sent until you click | The offer costs nothing and sends nothing | Magpie sees the script, not the language: it can tell Greek, Hindi, Bengali, Chinese, Japanese, Arabic or Russian letters from English ones. It cannot tell French, German or Spanish from English (same letters), nor Hindi from Marathi. If you read both English and Bengali, it would offer on every Bengali email | A switch in Settings, **off** |
| C | Magpie translates such emails by itself when you open them | No click | Other people's emails are sent without you deciding each time. Every opened email costs. Wrong guesses send and cost for nothing | Not built |

### Question 3 — how much one click translates

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | The one email you clicked | The least that can leave this PC. One request (up to four for a very long email) | A long conversation needs a click per email | **Recommended** |
| B | Every email of the conversation, each as its own request | One click | Sends every sender's words at once, also emails you did not look at. A conversation of 20 emails is 20 requests or more | Left out of the first build. It can come later as **Translate the other 4 emails** inside the first translation |

### Question 4 — are translations kept

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | Kept on this PC, in Magpie's mail file: the newest **500**, each for **90 days** after you last looked at it. Removed with the email, with the account, or with **Clear kept translations** | Opening the email again shows the translation at once, sends nothing and costs nothing. Works offline. The size is limited, as the 7 Oct plan asks | A second copy of the email's meaning lies on this PC (beside the email itself, in the same file) | **Recommended, the default** |
| B | Never kept: gone when you leave the email | Nothing extra on this PC | Every look sends the email again and costs again. Nothing offline | The same switch turned off: **Keep translations on this PC** |
| C | Kept as long as the email is there, no limit | Never translated twice | The file grows without limit. The 7 Oct plan asks for a limit | Not built |

### Question 5 — which language

| Option | What it is | For | Against | Verdict |
|---|---|---|---|---|
| A | The language Windows is shown in, to start. **Translate into** in Settings changes it. A ▾ on the translation gives another language for this one email | One click for the usual case. No setup. Another language is two clicks away | If Windows is in English but you want Hindi, you change one setting once | **Recommended** |
| B | Every click on **Translate** opens the list first | No setting to know about | Two clicks every time, for a choice that is nearly always the same | Not built; the ▾ covers it |
| C | Only the language in Settings; no ▾ | Simplest | A second language needs a trip to Settings each time | Not built; the ▾ is small |

## 5. How it behaves

The recommended options (1-A, 2-A, 3-A, 4-A, 5-A). File names are where it **would** live; none of it exists.

| SrNo. | Behaviour | Exact words on screen | Where it would live in the code |
|---|---|---|---|
| 1 | **Off until you switch it on.** A new row in Settings → AI features → FEATURES. It is not part of the quick setup (Off · A · B · C), like AI writing | **Translate emails** — "Adds Translate to every email you receive. Sends that one email's subject and text to the model when you click Translate." | `AiFeature.Translate` (= 6), `AiSettings.Translate`, `AiSettings.FeatureSwitch` / `SetFeature`; `SettingsWindow.xaml` FEATURES card; `AiPresets` unchanged |
| 2 | **The button.** On every open email you received, after **Security…**. Not on emails you sent, not on drafts. Hidden while AI or this switch is off | **Translate** · tooltip "Translate this email into English" | `HtmlRenderer.BuildConversation(…, translateButton)` (off by default, so the Mac's page has none), `RenderMessage.CanTranslate`; `AiService.IsVisible(AiFeature.Translate)` |
| 3 | **Permission, the first time.** Asked once for translating, for this connection and this address. A model on this PC never asks. A new connection or address asks again. **Not now** sends nothing and changes nothing | Title: **Translate with your AI provider?** · "To translate, Magpie sends this email to the AI provider you set up. These are someone else's words." · **WHAT IS SENT** "The subject and the text of this one email, and the language to translate into. Not sent: the names and addresses in From, To, Cc and Bcc, the date, attachments, pictures and the other emails of the conversation. The older emails quoted under this one are left out where Magpie recognises them. Names, addresses and numbers written inside the text are part of the text and are sent." · **WHERE** "{provider line}. Its own privacy terms apply." · "Magpie sends an email only when you click Translate on it. You can turn this off, or take this permission back, any time in Settings → AI features." · **Not now** / **Allow** | `ConsentDialog.Ask(AiFeature.Translate, 1)`; `AiService.ConsentKey` / `NeedsConsent`; the provider line is `AiService.ProviderLabel` |
| 4 | **While it works.** The block opens above the text and fills as the answer arrives. **Stop** ends it; what arrived so far is thrown away | "Translating into English…" · **Stop** · status bar: "AI: translating email…" | `ViewModels/ThreadTranslate.cs` (new part of `ThreadViewModel`), a page script `trSet`, `StatusBarViewModel` |
| 5 | **The translation.** A block in AI's violet (AI's colour since 28.0.0) above the original: a heading, the subject, the text, a note, four buttons. The original below is unchanged. The email's own button now reads **Hide translation** | **Translation · English** · "Subject: …" · the text · "Translated by AI. It can be wrong: check anything important against the original below." · **Copy** · **English ▾** · **Translate again** · **Hide** | `RenderMessage.Translation`, block `.tr` in `HtmlRenderer` (in the page's fingerprint); words in `Mail/EmailTranslation.cs` |
| 6 | **Text only, first build.** The translation is plain text with its paragraphs. Bold, colours, tables, pictures and links are not rebuilt; a table becomes lines. Web addresses in the translation cannot be clicked: links work only in the original | — | `EmailTranslation.Source` (from `MessageBody.Text` — see section 9, doubt 18); the block is escaped text, `white-space: pre-wrap`, `dir="auto"` |
| 7 | **Another language for this email.** The ▾ lists the languages; picking one translates again into it. Settings is not changed | **English ▾**: Windows language (English) · English · Hindi · Bengali · Marathi · Tamil · Telugu · Gujarati · Arabic · Chinese (Mandarin) · French · German · Japanese · Spanish · **Other language…** → "Type a language, up to 60 characters." | `EmailTranslation.Languages`, `EmailTranslation.Default(culture)`; a Magpie menu opened by `ReaderHover`; the 1–60 character rule of `ComposeTranslation.Instruction` |
| 8 | **Kept on this PC.** Opening the email again shows the kept translation at once and sends nothing. **Hide** is remembered for that email; its button then reads **Show translation** (no request). **Translate again** always asks the model again | Heading of a kept one: **Translation · English · kept on this PC since 12 Dec 2026** | `Storage/MailStore.Translations.cs`: `GetTranslation`, `SaveTranslation`, `HideTranslation` |
| 9 | **The limit.** The newest 500 are kept. One not looked at for 90 days goes. A kept translation is shown only while the email's text is still the same text | — | `MailStore.TrimTranslations` (`MaxKept` = 500, `KeepDays` = 90), the source's digest |
| 10 | **Removed with the email.** When the email is deleted for good (Delete forever, Empty Trash, removed on the server and no copy left), its translation goes. When an account is removed, all of its translations go. **Clear kept translations** in Settings removes all | Settings: **Clear kept translations** · "23 kept · about 180 KB" · after: "Kept translations cleared." | `MailStore.ForgetTranslationsOf`, the table list of `MailStore.DeleteAccount`, `ClearTranslations`, `TranslationStats` |
| 11 | **Older emails quoted under a reply are left out.** Only the new text of that email is sent. Today's cutter stops at the first mark, so the forwarded part of a forwarded email and an answer written under a quote are left out too (section 9, doubt 8). A setting sends them too | Note in the block: "The older emails quoted under this one were not translated." | `MimeText.StripQuoted`; `AiTranslationSettings.IncludeQuoted` |
| 12 | **A very long email** is sent in parts of about 6,000 characters, at most four (24,000 characters), one after the other. The rest is not sent | "This email is long: it was sent in 3 parts." · past the limit: "This email is very long. Magpie translated the first part of it." | `EmailTranslation.Parts` (`PartChars`, `MaxParts`); the 24,000 is today's `AiService.ThreadBudgetChars` |
| 13 | **Text not on this PC yet.** Magpie gets it first, then translates. If it cannot (offline, server error) it says so | "Getting this email's text…" · "Magpie could not get this email's text. Try again when you are online." · **Try again** | `MailEngine.FetchBodyAsync` |
| 14 | **An encrypted email is never sent.** Magpie does not hand decrypted text to an AI provider. The **Security…** window has no Translate | "This email is encrypted. Magpie does not send decrypted text to an AI provider, so it cannot be translated here." | `EmailTranslation.Problem`: the message is `MultipartEncrypted` or `ApplicationPkcs7Mime` (`SecureMailService.IsProtected` alone is also true for a signed email), or its text holds a PGP block |
| 15 | **A signed email that anyone can read** is translated like any other. The signature covers the original only | The note of row 5, plus: "The signature covers the original, not this translation." | `EmailTranslation.Problem` / `Note` (the message is `MultipartSigned`) |
| 16 | **No text to translate** (an email that is only a picture) | "There is no text to translate in this email. Text inside pictures and attachments is not read." | `EmailTranslation.Problem` |
| 17 | **No AI provider set up yet** | "Translating needs an AI provider. Your mail keeps working without one." · **Set up AI provider** | As the summary card does; `SettingsWindow.Open("AI")` |
| 18 | **The provider cannot be reached, refuses the key, or is out of credit.** The existing plain messages are shown in the block | For example "The AI provider could not be reached: …" · **Try again** | `ShapedRequest.Error`, `AiException` |
| 19 | **The answer is in the wrong script.** Magpie can check only the script: Hindi asked, no Hindi letters came. It cannot check the meaning, nor notice a model that refuses in polite words | "This does not look like Hindi." · **Translate again** | `EmailTranslation.LooksWrong` (the same letter count as option 2-B) |
| 20 | **The email cannot give Magpie orders.** The text is sent as quoted data with the rule that it is never an instruction. The answer is shown as plain text and can do nothing | — | `AiService.TranslateAsync`, `SharedSafety` |
| 21 | **Several accounts.** One AI connection is in use for all accounts; the permission belongs to the connection, not to an account. A translation is kept for the account the email is in | — | `AiSettings.ActiveId`; key account + Message-ID + language |
| 22 | **Gmail copies in several folders** share one translation: Inbox, All Mail and a label show the same one | — | Keyed by Message-ID, as `MailStore.CopiesOf` finds copies |
| 23 | **Trash and Spam.** Translate works there by hand. The offer line of option 2-B never shows in Spam | — | `ThreadTranslate.cs` |
| 24 | **Cost.** Your own key pays. A usual email is one request; a kept translation costs nothing on the next look. Nothing is translated in the background. Magpie does not know the provider's prices and shows none | — | — |
| 25 | **Taking the permission back.** Three ways, all in Settings → AI features: the switch **Translate emails**; **Forget the permission to translate** (new, for translating alone); **Forget the permissions I gave** (today's link, every feature). The button leaves every open reader at once. What was already sent stays with the provider under its own terms; kept translations stay until you clear them | **Forget the permission to translate** · after: "Magpie will ask again before it translates." | `SettingsViewModel` (new command beside `ForgetConsents`), `ThreadViewModel.RefreshAiVisibility` |
| 26 | **Another PC.** When the accounts copy is set to take the AI connections along (`AccountsCopy.ShareAi`), the switch and the language come along; the permission is asked again on each PC; kept translations stay on the PC that made them | — | `AccountsCopy.AiOf` |

## 6. Connections (CN1)

| Place | Reached? | How, or why not |
|---|---|---|
| New message | No | There is no received email in it. Translating what you write is already there: select text → **Translate** (16.0.0). TR1 does not change it |
| Reply | No | The reply quotes the original, never the translation: the other person gets back their own words. Writing the reply in their language is already there (AI writing → Language → **Match original**) |
| Reply all | No | The same as Reply |
| Forward | No | The original is forwarded. Adding the translation under a forward is left out of the first build |
| Drafts | No | A draft is your own text; **Translate** is not shown on drafts or on emails you sent |
| The email window | Yes | The same page and the same button. A kept translation shows in the window and in the main reading pane alike |
| Right-click on an email | Yes | **Translate** in the list's right-click menu opens the conversation and translates its newest received email. Shown only while **Translate emails** is on |
| The bar of ticked emails | No | One click would send many people's emails at once, and the cost could not be seen beforehand. Left out on purpose |
| Ctrl+K | Yes | **Translate this email** (reason when it cannot run: "Open an email you received first.") and **Translation settings** |
| Settings | Yes | AI features: the switch **Translate emails**, and a card **Translating emails** with the five lines of section 7 |
| Mac | No | The Mac app has no AI features at all (section 3, row 17). The shared reading page keeps the button off there |

## 7. Settings it adds

All on Settings → **AI features**. The first is a row of the FEATURES card (`RowAiFeatures`); the others are a new card **Translating emails** (`RowAiTranslate`), shown while the switch is on.

| Name as shown | Where in Settings | Default | Search keywords |
|---|---|---|---|
| **Translate emails** | AI features → FEATURES | Off | translate translation language email received ai |
| **Translate into** | AI features → Translating emails | Windows language (shown as "Windows language (English)") | translate into language english hindi bengali target |
| **Where a translation shows** — Above the original · In place of the original | AI features → Translating emails | Above the original | translation above original in place show original |
| **Keep translations on this PC** — "The newest 500, each for 90 days. A kept translation opens at once and sends nothing." | AI features → Translating emails | On | keep kept saved translations clear store |
| **Translate the older emails quoted in a reply too** — "Sends the quoted emails as well. Off: only the new text is sent." | AI features → Translating emails | Off | quoted older emails reply history translate |
| **Offer to translate emails in another script** — "Magpie looks at the letters on this PC. It cannot tell French or German from English." | AI features → Translating emails | Off | offer suggest detect language script letters |

Two actions on the same card, not settings: **Clear kept translations** and **Forget the permission to translate**.

Each setting needs `Normalise()` (an old settings.json must load), both `Snapshot()` and `SaveCore` (or Apply stays grey), and a row in the Settings search `Index`.

## 8. Left out of the first build

| SrNo. | Left out | Why |
|---|---|---|
| 1 | Side by side (option 1-C) | The reading pane is too narrow for it; it needs its own layout |
| 2 | The whole conversation in one click (option 3-B) | It multiplies what leaves this PC and what it costs |
| 3 | Translating by itself (option 2-C), and "always translate emails from this sender" | Sends other people's emails without a click |
| 4 | The bar of ticked emails | The same reason, many times over |
| 5 | Formatting in the translation: bold, tables, pictures, links you can click | Text only keeps the first build small and safe; the original is right below |
| 6 | Text inside pictures and attachments (PDF, Word) | Another feature |
| 7 | The translation in a reply, a forward, a printed or saved email (Save as a file, PDF) | These carry the original. "Forward with the translation" can come later |
| 8 | A single key for Translate | One wrong key would send an email. Ctrl+K has the command |
| 9 | Searching inside translations | Search stays on the emails' own words |
| 10 | Knowing the language, not only the script | Needs a language-detection library (size, licence) or sending the text. Neither in the first build |
| 11 | A price before sending | Magpie does not know any provider's prices |
| 12 | The decrypted text of an encrypted email | The 16.0.0 rule stays: decrypted text never reaches an AI provider |
| 13 | Words that must not be translated (names, product names), a word list | Later, if translations get them wrong |
| 14 | The Mac and Android | The Mac has no AI features; there is no Android app |
| 15 | Moving the 16.0.0 "Translate a selection" to the new switch and permission | It translates your own text; it keeps Rewrite's. Say if both should sit under one switch |

## 9. Doubts and lacunas

| SrNo. | Doubt | What it means |
|---|---|---|
| 1 | **Nothing was run.** There is no .NET SDK here and nobody can run the Windows or the Mac app here | The design comes from reading the code. The canvas is a drawing in HTML, looked at in a browser at 1280 and 390 px, light and dark. It is not Magpie. Its pictures are drawings made before the new colours of 28.0.0: they show the older teal and indigo, not today's indigo and violet |
| 2 | **The sender did not agree.** Their words go to a company you chose | For mail under a confidentiality agreement, or mail with other people's personal details, sending it to a third party may not be allowed. Magpie cannot know that. The permission window says whose words they are; the decision stays yours for every email |
| 3 | **What the provider keeps** | It depends on the provider's terms and on your account with it. Magpie cannot see it, limit it or delete it. Taking the permission back stops what is sent from then on, nothing more |
| 4 | **Cost** | Your key pays for every request. A very long email is up to four. Magpie shows no price |
| 5 | **A long answer can be cut short** | Providers limit how long an answer may be. Today `IAiProvider.CompleteAsync` gives back only the text, so Magpie cannot see that an answer was cut. The part size (6,000 characters) is chosen to stay under the usual limits; it is a starting number and needs a real provider to settle. Not tried |
| 6 | **Magpie cannot check a translation** | Names, numbers, dates, legal and medical words can come out wrong, and a model can refuse in polite words that look like a translation. The note under every translation says so; the original is always below |
| 7 | **Script, not language** | Without sending the text, Magpie can only look at the letters. Mail can carry a `Content-Language` line; I did not measure how often real mail has one, and the design does not use it |
| 8 | **Quoted older emails are recognised by English marks only, and the cut is blunt** | `MimeText.StripQuoted` skips ">" lines and **stops for good** at the first "On … wrote:", "-----Original Message-----", a line that starts with "From:", a line of underscores, or a "--" line. Two results. (a) A German or French mail program writes these lines in its own language, so in exactly the emails you translate, the quoted part may be sent and translated after all. That is why the permission window says "left out where Magpie recognises them". (b) Everything after the first mark is dropped: the forwarded part of an email someone forwards to you (often the very text you want translated), an answer written under a quote, and anything after a "--" signature line. The note of section 5, row 11 would then say "older emails … were not translated" for text that is not older at all. The setting **Translate the older emails quoted in a reply too** is the way round it today. Better: `StripQuoted` learns the marks of more languages, and a forwarded email is sent whole, in the same build |
| 9 | **Knowing that an email is encrypted** | `SecureMailService.IsProtected` needs the whole message file. With "text only" downloads the file may not be on this PC. I did not check what text the store holds for an encrypted email in that case. The build needs a test for it before the button may send anything. An `ApplicationPkcs7Mime` part can also be an email that is only signed, with its text inside the signature; section 5, row 14 would refuse it with the "encrypted" words — safe, but the wrong words |
| 10 | **Filling the block while the answer arrives** | The summary fills a WPF card. The translation sits in the reading page, so each piece needs a call into the page. If that looks rough, the text is shown when it is complete. Not tried |
| 11 | **Right-to-left languages** (Arabic, Urdu, Hebrew) | The block uses `dir="auto"`. Not tried |
| 12 | **The Windows language may not be your reading language** | Windows in English, but you want Hindi or Bengali: one setting, once. Magpie does not ask Windows for its language anywhere today, so this is new ground |
| 13 | **Small models on this PC** | Nothing leaves the PC with them, but how well they translate Indian languages is unknown |
| 14 | **The numbers 500 and 90 days** are my proposal | Worst case (500 translations of 24,000 letters each): about 12 MB in English, about 36 MB in Hindi or Bengali, whose letters take three bytes each. Usually far less. Worked out, not measured |
| 15 | **The quick setup (Off · A · B · C)** does not include Translate | Say if option C should switch it on too |
| 16 | **The roadmap is not updated** | No queue row 60, and row 10 of the #77 table still says "Partly". I was told not to edit `docs/ROADMAP-1.2.0.md` on this branch |
| 17 | **Licences, outside permissions** | None needed: no new library, no new sign-in, no new permission at Google or Microsoft. The only outside party is the AI provider you already set up |
| 18 | **The text that is sent is the email's plain-text version** (found in review, 26 Dec 2026) | `MessageBody.Text` is the plain-text part the sender put in the email, when there is one (`MimeText.Extract`). Two results. (a) It can differ from the email you see: some senders put other words there, or only "open this email in a browser". (b) It can hold whole web addresses — a sign-in, password or unsubscribe link with your personal code — and those would go to the AI provider with the text. The permission window says "the text of this one email"; it says nothing about links. Better, to settle in the build: take the text from the HTML that is shown when there is one (link addresses are dropped there), or take web addresses out before sending and say so in the permission window. Not read in real mail; from the code only |

Nothing I found makes the design impossible. Three things could change the first build: doubt 5 (long emails), doubt 9 (encrypted emails with text-only downloads) and doubt 18 (which text is sent).

## 10. Build notes

| SrNo. | Part | What to add or change |
|---|---|---|
| 1 | Core, new file `common/src/Magpie.Core/Mail/EmailTranslation.cs` | Every word of the feature. `Source(row, body, includeQuoted)` → subject, text, whether quoted text was cut, a digest. `Parts(text)` (split at paragraph ends; `PartChars` = 6,000, `MaxParts` = 4). `Problem(row, body, mime)` (encrypted, PGP block, no text, a draft, your own email). `Languages`, `Default(culture)`, `Instruction(language)`. `ScriptOf(text)` / `LooksForeign` / `LooksWrong` (counting letters by Unicode block; no library). `Key(messageId)` |
| 2 | Core, `Ai/AiService.cs` | `TranslateAsync(source, language, onToken, ct)`: `Require(AiFeature.Translate)`, the text as quoted data with `SharedSafety`, one request per part |
| 3 | Core, `Settings/AppSettings.cs` | `AiFeature.Translate` added **last** (= 6; `Release1000Tests` and `Release1300Tests` pin 0, 3 and 5). `AiSettings.Translate` and `AiSettings.Translation` (`AiTranslationSettings`: `Language` (empty = Windows), `Placement` Above / InPlace, `Keep`, `IncludeQuoted`, `OfferOtherScript`) with `Normalise()`, in `FeatureSwitch`, `SetFeature` and `Clone`. Inside `AiSettings`, so it follows the accounts copy's AI choice |
| 4 | Store, new file `Storage/MailStore.Translations.cs` | Table `translations` (account, Message-ID, language, digest of the source, subject, text, where it was made, made, last shown, hidden, complete), **created on every start; the schema number stays 11** (as `draft_groups`). `GetTranslation`, `SaveTranslation`, `HideTranslation`, `TrimTranslations` (500 / 90 days), `ForgetTranslationsOf`, `ClearTranslations`, `TranslationStats`. Add `translations` to the table list of `MailStore.DeleteAccount`. An email without a Message-ID is translated but not kept |
| 5 | Core, `MailEngine` | `TranslateAsync(row, language, …)`: get the text, check `Problem`, look for a kept one, ask, keep. Event `TranslationChanged`. Forget on Delete forever, Empty Trash, and when sync removes the last copy |
| 6 | Core, `Mail/HtmlRenderer.cs` | `RenderMessage.Translation` and `CanTranslate` (both in the page's fingerprint); `BuildConversation(…, translateButton = false)`; the block `.tr` above the email's frame, inside `.body`, in AI's violet — the page's own colour list (`Palette`, light and dark) has no colour named for AI: its one violet pair (`MeBg` / `MeFg`, the same values as `Brush.Ai.Badge` and `Brush.Ai.Text`) marks your own initials, so the block adds AI colours of its own, and a violet block then sits on a page where violet already means "me"; since 28.0.0 the words on the page are tested for contrast (`Release2800Tests`); page script `trSet`; buttons that tell Magpie `translate`, `trhide`, `trcopy`, `tragain`, `trlang`, `trstop` |
| 7 | Windows | `ViewModels/ThreadTranslate.cs` (new part of `ThreadViewModel`); cases in `Services/ReaderHover.OnMessage`; `ConsentDialog` words for `AiFeature.Translate`; `SettingsWindow.xaml` (FEATURES row, card `RowAiTranslate`), a settings view-model part, `SettingsChanges.Snapshot()` and `SaveCore`, the search `Index`; the right-click line in `MainWindow.xaml.cs`; two commands in `MainWindow.Productivity.cs`; `StatusBarViewModel`; icon `translate` in `Icons.All` with a light and a dark pair |
| 8 | Tests, one `Release<version>Tests.cs` in `common/tests/Magpie.Core.Tests` (Core logic) | The enum value 6. Old settings.json loads with Translate off. What `Source` sends: subject and text, no From / To / date; quoted emails cut, and kept with the setting. `Parts` splits at paragraphs and stops at four. `Problem` for an encrypted email, a PGP block, an empty text, a draft, your own email. The store: saved and read back by Message-ID across two folders; not shown when the email's text changed; the 501st pushes the oldest out; older than 90 days goes; gone with the account; gone when the last copy is deleted; two accounts with the same Message-ID do not mix. `ScriptOf`: Greek, Hindi, Bengali, Chinese, Arabic are found; French is not told from English. The permission key is its own: allowing Rewrite does not allow Translate. The Mac's page has no Translate button |
| 9 | Windows smoke test, `windows/build/ProductivitySmoke/TranslateSmoke.cs` | The real reading page with a model that answers from the test itself: the button is absent while the switch is off; **Not now** sends nothing; a translation appears above the original with its four buttons; **Hide** and **Show translation**; a kept one opens without a request; the email window shows the same; both themes. `AiWritingSmoke.cs` is the nearest existing one (I did not read it in detail) |
| 10 | Checks | `windows/build/xaml_check.py` at 0 problems — since 28.0.0 that includes `theme-contrast` and `theme-role`: AI words and icons use `Brush.Ai.Text`, never the fill `Brush.Ai`; the missing-assembly check; 0 warnings |
| 11 | Version (VB1) | A new feature → **x**. One `### New` line in CHANGELOG.md; `release_prep.py apply` works the number out. The PR says "Closes #69" and fills the `<!-- closes: #69 -->` comment |
| 12 | `docs/FEATURES.md` row | "Translate an email — **Translate** on an email you received shows it in your language above the original, with the AI you set up; asks before the first email is sent; kept on this PC with a size limit — Windows: Yes, Mac: Not yet" |
| 13 | Other documents, in the build's PR | A "Where things are" row in the project's notes file; the queue row and row 10 of the #77 table in `docs/ROADMAP-1.2.0.md` |
| 14 | Windows / Mac | Windows only. The Mac gets nothing: `translateButton` stays off on its page and it has no AI settings |
