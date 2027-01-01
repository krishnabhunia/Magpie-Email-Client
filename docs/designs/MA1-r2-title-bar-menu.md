# MA1-r2 — Quick menu in the title bar: Rules, Templates, Signatures and Updates (queue Q68, issue #79)

**Status: built on 1 Jan 2027 (30.0.0) as option A with keys K1, the two recommended picks (section 8). Krishna did not name A or K1 himself: his "prepare for rest of the PR as stack PR" was read as "build on the recommended picks". Not seen on a screen.**

This file is the text version of the canvas [MA1 revision 2](https://claude.ai/artifact/3kGakaQJyS2tzgaHzvJRSa) ("Quick menu in the title bar · MA1 revision 2", four drawings). Sections 2 to 6 say what revision 2 shows, no more. Section 7 is what was checked in the code of `main` afterwards; it was not part of what was shown. Section 8 is what was built.

## 1. What you need to decide

| SrNo. | Question | Options | Recommended |
|---|---|---|---|
| 1 | Where does the way in sit? | **A** one Menu button, just left of the Settings gear · **B** three buttons (Rules, Templates, Signatures) · **C** a menu bar under the title bar (File, View, Tools, Help) · **D** nothing new in the bar (Ctrl+K, a right-click on the gear and Ctrl+, only) | A |
| 2 | Which keys? | **K1** Alt+M opens the list, then one letter (R, T, S, U) · **K2** Ctrl+Shift+R / T / G / U | K1 |

- As shown: "Approved on its own means A with K1."
- Ctrl+, opens Settings in both sets of keys.
- The checks of section 7 change neither recommendation. Points for the build are in 7.5.

## 2. What was asked

### 2.1 The ask

| SrNo. | What | Detail |
|---|---|---|
| 1 | The ask (issue #79, queue item 68) | Rules, Updates, Templates and Signatures stay inside Settings but get a direct way in from the title bar |
| 2 | How it came in | Added from the 7 Oct 2026 chat by the standing rule: everything mentioned goes in the queue until it is rejected |
| 3 | First design | [Canvas of 7 Oct 2026](https://claude.ai/artifact/72jbZUV3EfG8mJ7TCWPPDQ): a ☰ Menu button (a), four icon buttons (b) or a File / View / Tools / Help menu bar (c); a right-click on the gear shows the same list; keys Ctrl+Shift+R / T / G / U and Ctrl+, . Shown, not approved |
| 4 | Revision 2 | [Canvas of 26 Dec 2026](https://claude.ai/artifact/3kGakaQJyS2tzgaHzvJRSa): options A to D, keys K1 / K2, the connections table. As shown: "The first design of 7 Oct 2026 stays as it was. This revision replaces it for the build." |
| 5 | Roadmap | `docs/ROADMAP-1.2.0.md`, queue row 68 |

As shown: "Rules, Templates, Signatures and Updates stay inside Settings. The design only adds a shorter way to them from the main window."

### 2.2 Where these pages are today, as shown

| SrNo. | Page | Where it lives | Way in from the main window today |
|---|---|---|---|
| 1 | Rules | Settings → Rules | None. Open Settings, then pick the page. |
| 2 | Templates | Settings → Templates | None. Only while writing: Templates ▾ → Manage templates… |
| 3 | Signatures & replies | Settings → Signatures & replies | None. Only while writing: quick replies → Manage quick replies… |
| 4 | Updates | Settings → Updates, with the Update or downgrade… button | The green title-bar button, only while a newer version is out. With nothing newer, a downgrade is reached through Settings only. |
| 5 | Settings | The gear in the title bar, and Ctrl+K → Settings | One click. No key of its own. |

### 2.3 What changed since the first design, as shown

| SrNo. | Changed since the first design (7 Oct 2026) | What it means here |
|---|---|---|
| 1 | Ctrl+K command list (7.0.0) | The four pages become commands there, in every option. |
| 2 | Update and downgrade are one window (26.2.0) | The line opens that window. The first design only checked for an update. |
| 3 | The green button shows only while a newer version is out | The line is the way in that is always there. It carries New at the same moment the button appears. |
| 4 | Info button and Beta chip beside the version (IN1) | They stay on the left. The new button goes on the right, beside the gear. |
| 5 | New look, Clear desk: colours now, a search box in the title bar in step 4 | One button leaves room for the search box. Three buttons or a second bar do not. |

## 3. The options as shown

Every drawing shows the main window's title bar with version v28.0.0. From the left: Magpie · the version · the Info button · Inbox. On the right: Commands · Calendar · Check for new mail · (what the option adds) · Settings · the window buttons.

### 3.1 Option A — one Menu button in the title bar (recommended)

As shown: "A new button sits just left of the Settings gear. One click opens a short list, a second click opens the page. The title bar gains one button and nothing else moves."

- The button is drawn as three short lines, named Menu, between Check for new mail and the Settings gear.
- The list hangs under the button, its right edge in line with the button.
- The green **Update to v28.1.0** button is drawn to the right of the gear, as today.

The list as drawn:

| SrNo. | Line | Icon | Key shown with K1 | Key shown with K2 |
|---|---|---|---|---|
| 1 | Rules | The Rules icon of Settings | R | Ctrl+Shift+R |
| 2 | Templates | The Templates icon of Settings | T | Ctrl+Shift+T |
| 3 | Signatures & replies | The Signatures & replies icon of Settings | S | Ctrl+Shift+G |
| — | (a thin line) | | | |
| 4 | Update or downgrade… — with a green **New** tag while a newer version is out | The Updates icon of Settings | U | Ctrl+Shift+U |
| — | (a thin line) | | | |
| 5 | Settings | A grey gear | Ctrl+, | Ctrl+, |

As shown under the drawing: "The list uses Magpie's own menu style and the icons of the Settings pages. A right-click on the gear shows the same list. The green button stays as it is today: it appears only while a newer version is out, and the same moment puts New on the Update line."

The drawing has two switches of its own: the keys (Alt+M, then a letter / Ctrl+Shift letters) and whether an update is waiting.

### 3.2 Option B — three more buttons in the title bar

As shown: "Rules, Templates and Signatures each get a button of their own, left of the gear. One click to each page. The update button stays where it is."

- Drawn: Commands · Calendar · Check for new mail · **Rules** · **Templates** · **Signatures and replies** · Settings.
- As shown: "Fastest, but the bar then holds seven buttons before the window buttons, and step 4 of the new look puts the search box in the same bar. In a window under 1,000 wide the three fold into the Menu button of option A, so both get built."

### 3.3 Option C — a classic menu bar under the title bar

As shown: "File, View, Tools and Help, as in older Windows programs. Tools holds the three pages and Settings; Help holds Update or downgrade…, Release notes, Keyboard shortcuts and Info."

- Drawn: the title bar as it is today, and under it a row 28 high: File · View · **Tools** · Help.
- Tools, as drawn open: Rules… (R) · Templates… (T) · Signatures & replies… (S) · a thin line · Settings… (Ctrl+,).
- As shown: "Most familiar and room for more later, but it takes 28 of height from the main window for good, and it works against the Clear desk look you picked, which keeps the top of the window to one calm bar."

### 3.4 Option D — nothing new in the title bar

As shown: "The title bar stays exactly as it is. Ctrl+K learns four commands, a right-click on the gear shows the list, and Ctrl+, opens Settings."

- Drawn, Ctrl+K: "rules" typed in the box; the result **Rules** with the line "Settings › Rules: filters, auto-delete and Delete emails from…"; under it "Also new here: Templates · Signatures and replies · Update or downgrade".
- Drawn, the right-click on the gear: Rules · Templates · Signatures & replies · a thin line · Update or downgrade… (no keys on the lines).
- As shown: "Smallest change and the calmest bar. The cost: nothing on screen tells you it is there, so it helps only once you know about Ctrl+K or the right-click. Options A, B and C include both of these as well."

### 3.5 The four side by side

| Option | New on screen | The good, as shown | The cost, as shown |
|---|---|---|---|
| A (recommended) | One button | The title bar gains one button and nothing else moves; leaves room for the search box | Two clicks to a page: one opens the list, the second the page |
| B | Three buttons | Fastest: one click to each page | Seven buttons before the window buttons; the search box of step 4 goes in the same bar; under 1,000 wide they fold into A's button, so both get built |
| C | A second bar, 28 high | Most familiar; room for more later | 28 of height for good; works against the Clear desk look |
| D | Nothing | Smallest change, calmest bar | Nothing on screen tells you it is there |

### 3.6 The keys K1 and K2

| Line | K1 (recommended) | K2 (as in the first design) |
|---|---|---|
| Rules | Alt+M, then R | Ctrl+Shift+R |
| Templates | Alt+M, then T | Ctrl+Shift+T |
| Signatures & replies | Alt+M, then S | Ctrl+Shift+G |
| Update or downgrade… | Alt+M, then U | Ctrl+Shift+U |
| Settings | Ctrl+, | Ctrl+, |

- K1, as shown: "Alt+M opens the list, then one letter picks a line. One new key to remember, and each line of the list shows its letter."
- K2, as shown: "One step each, but Ctrl+Shift+R is Reply all in Outlook and Thunderbird. A hand trained there would open Rules instead of answering."
- As shown: "In both sets Ctrl+, opens Settings. Every key named here is free in the main window today; I checked them against its key handler." (Checked again in 7.1.)

## 4. How it behaves

### 4.1 What each line does, in every option

| SrNo. | Line | A click opens |
|---|---|---|
| 1 | Rules | Settings on the Rules page. |
| 2 | Templates | Settings on the Templates page. |
| 3 | Signatures & replies | Settings on the Signatures & replies page. |
| 4 | Update or downgrade… | The Update or downgrade window, the same one the button in Settings → Updates opens. The line carries New while a newer version is out. |
| 5 | Settings | Settings, as the gear does today. |

### 4.2 Rules that hold in every option

| SrNo. | Rule, as shown |
|---|---|
| 1 | A right-click on the Settings gear shows the same list. Right-click on emails and folders stays as it is. |
| 2 | Ctrl+K gets four new commands: Rules, Templates, Signatures and replies, Update or downgrade. Settings is there already. |
| 3 | If Settings is already open, it comes to the front on the page asked for. |
| 4 | While an update is being installed Settings stays shut, as it does today. |
| 5 | The green title-bar button stays as it is today: only while a newer version is out. The Update line is the way in that is always there. |
| 6 | The Info button and the Beta chip stay on the left. The new button goes on the right, beside the gear. |
| 7 | The Keyboard shortcuts page of Settings lists the new keys. No new setting. |
| 8 | The new keys work in the main window only. |
| 9 | The list uses Magpie's own menu style and the icons of the Settings pages. |

### 4.3 What the build would touch, as shown

- Main window: the button, one shared list for it and for the right-click on the gear, the keys.
- Ctrl+K: four commands. Settings → Keyboard shortcuts: the new rows. One new icon for the button.
- The words and the order of the list live in the shared code with tests; the on-screen check opens the list in light and dark.

## 5. Connections (CN1) as shown

| SrNo. | Place | Reached | What happens there |
|---|---|---|---|
| 1 | New message | No | Not shown in the compose window. It has its own ways in already: Templates ▾ → Manage templates… and quick replies → Manage quick replies… |
| 2 | Reply | No | Same as New message. |
| 3 | Reply all | No | Same as New message. |
| 4 | Forward | No | Same as New message. |
| 5 | Drafts | No | A draft opens in the same compose window. Nothing changes. |
| 6 | The email window | No | It has the plain Windows title bar, with no Magpie buttons, and no Ctrl+K. Its keys are for reading. The new keys work in the main window only. |
| 7 | Right-click | Yes | A right-click on the Settings gear shows the same list, in every option. Right-click on emails and folders stays as it is. |
| 8 | The bar of ticked emails | No | It acts on emails. These lines open settings pages. |
| 9 | Ctrl+K | Yes | Four new commands: Rules, Templates, Signatures and replies, Update or downgrade. Settings is there already. |
| 10 | Settings | Yes | Each line opens Settings on its page. The Keyboard shortcuts page lists the new keys. No new setting. |
| 11 | The Mac | No | The Mac has its menu bar: Magpie → Settings… (⌘,) and Check for Updates…. Its Settings has no Rules, Templates or Signatures pages yet, so there is nothing to point at. |

## 6. Left out / doubts as shown

### 6.1 Left out, as shown

| SrNo. | Left out | Reason given |
|---|---|---|
| 1 | The compose window (New message, Reply, Reply all, Forward, drafts) | It has its own ways in already |
| 2 | The email window | Plain Windows title bar, no Ctrl+K, keys for reading |
| 3 | The bar of ticked emails | It acts on emails; these lines open settings pages |
| 4 | The Mac | Its menu bar has Settings… and Check for Updates…; its Settings has no Rules, Templates or Signatures pages yet |
| 5 | Any new setting | As shown: "No new setting." |
| 6 | Moving a page out of Settings | As shown: the four pages "stay inside Settings"; only the way in is new |

### 6.2 Not verified, and doubts, as shown

- "I cannot run the Windows app from here. These drawings are made by hand in the colours of the new look (PR 202), not taken from the running app."
- "Whether a key reaches the window while the cursor is inside the text of an email needs a try on Windows. The same holds for Ctrl+K today."
- "This adds a feature, so the first number of the version goes up. The release tool works the number out."
- "The first design of 7 Oct 2026 stays as it was. This revision replaces it for the build."

## 7. Checked against main (26 Dec 2026)

Everything in this section comes from reading the code of this branch (made from `main`, release 27.1.0) on 26 Dec 2026. It is not part of what was shown. Nobody ran the Windows app or the Mac app for it.

### 7.1 Are the keys free?

| SrNo. | Key | Main window today (`MainWindow.OnPreviewKeyDown` in `windows/Magpie.App/MainWindow.xaml.cs`) | Result |
|---|---|---|---|
| 1 | Alt+M | Not used. No key with Alt does anything in the handler; it looks at Alt once, to leave Ctrl+Alt+S alone | Free |
| 2 | Ctrl+Shift+R | Not used. R is Reply, Shift+R and A are Reply all; with Ctrl held the handler stops before the letters | Free |
| 3 | Ctrl+Shift+T | Not used | Free |
| 4 | Ctrl+Shift+G | Not used | Free |
| 5 | Ctrl+Shift+U | Not used. U alone is Mark as unread | Free |
| 6 | Ctrl+, | Not used. `Key.OemComma` appears nowhere under `windows/` | Free |

| SrNo. | Also looked at | What is there |
|---|---|---|
| 1 | Keys the main window already uses with Ctrl+Shift | ← / → (sidebar), B (sidebar), Enter (Send now), S (Save email as…), N (new email to the same people) |
| 2 | Its other keys | Ctrl+K, Ctrl+Z, Ctrl+A, Ctrl+S, Ctrl+N, Ctrl+F, Ctrl+1 / 2 / 3, F1, F5, Esc, Space, Enter, Delete, / and the letters J K E R A F P U S L |
| 3 | `KeyBinding` / `InputBindings` in `MainWindow.xaml` | None. The only two in the app are mouse clicks (`CalendarView.xaml`, `SettingsWindow.xaml`) |
| 4 | Buttons or menu lines with an underlined letter (Alt + letter) | None found in `windows/Magpie.App` |
| 5 | The Ctrl+K list (`OpenCommands` in `MainWindow.Productivity.cs`) | No command shows any of the six keys. It has **Settings** (no key), **AI settings**, **Saving emails settings** and **Adding an account settings**; it has no Rules, Templates, Signatures or Update command |
| 6 | The email window (`ThreadWindow.OnKey` in `Views/ThreadWindow.cs`) | Esc, Ctrl+W, Ctrl+S, Ctrl+Shift+S and the reading letters. None of the six |
| 7 | The compose window (constructor of `Views/ComposeWindow.xaml.cs`; page script of `common/src/Magpie.Core/Mail/EditorPage.cs`) | Ctrl+Shift+A (AI panel), Ctrl+Enter, Ctrl+F, Ctrl+H, Ctrl+/, Ctrl+K (link), Esc. None of the six |
| 8 | Settings → Keyboard shortcuts (`SettingsWindow.FillKeys`) | A list written by hand, 20 rows. None of the six |
| 9 | Magpie for Mac (`macOS/Magpie.Mac/Services/MacMenus.cs`) | ⌘, is Settings… already. ⇧⌘R is Reply All and ⇧⌘U is Mark as Read / Unread |

What this adds to the pick of the keys:

- K2 would give two letters a different meaning in the two Magpies: Ctrl+Shift+R = Rules on Windows but ⇧⌘R = Reply All on the Mac; Ctrl+Shift+U = Update on Windows but ⇧⌘U = Mark as Read / Unread on the Mac. K1 has no such clash.
- In Magpie for Windows itself Reply all is A or Shift+R, so K2 does not break a Magpie key; the risk named in revision 2 is the habit from Outlook and Thunderbird.
- K1's letters act only while the list is open, so S (Signatures & replies) does not meet S (Snooze) of the list of emails.

### 7.2 Where the title bar's buttons are built

All in `windows/Magpie.App/MainWindow.xaml`, the first row of the window (the comment there reads "Title bar (dark)"). The order in the code is the order in the drawings.

| SrNo. | Side | Button | In the code | Does today |
|---|---|---|---|---|
| 1 | Left | Version | A `Button` bound to `VersionText`, `Click="OnVersionClick"` | Opens Settings → About |
| 2 | Left | Beta | `BetaChip` | Shown on a test version only |
| 3 | Left | Info | `InfoButton`, `Click="OnInfoClick"`, tip "Info (F1)" | Opens the Info window |
| 4 | Right | Commands | `Click="OnCommands"`, tip "Commands (Ctrl+K)" | Opens the Ctrl+K list |
| 5 | Right | Calendar | `ToggleCalendarCommand`, tip "Calendar / mail (Ctrl+2 / Ctrl+1)" | Mail / calendar |
| 6 | Right | Check for new mail | `SyncAllCommand`, tip "Check for new mail (F5)" | Checks every account |
| 7 | Right | Settings (the gear) | `Click="OnSettings"`, tip "Settings" | `SettingsWindow.Open(null)`. No right-click, no key |
| 8 | Right | Update to v… | `UpdateButton` inside `UpdateHost`, style `Button.Update`; shown only while `UpdateService.IsUpdateVisible` | While a version is on offer: opens the Update or downgrade window (`TitleBarClickCommand`); right-click opens the small flyout (`OnUpdateRightClick`) |
| 9 | Right | Minimize · Maximize · Close | `OnMinimize`, `MaxRestoreButton`, `OnClose` | |

- Buttons 4 to 7 share the style `Button.TitleBar` (`Styles/Magpie.xaml`): 44 wide, 32 high, one sign from the icon font. Option A's button would be one more of these, placed between rows 6 and 7.
- The menu style revision 2 refers to exists: the `ContextMenu` and `MenuItem` templates in `Styles/Controls.xaml`. They already have a place for an icon and a place for the key at the right of a line (`InputGestureText`), and they can underline a letter.
- The four icons exist in `Services/Icons.cs`: `rules`, `templates`, `signature`, `update`. The colours in the drawing are theirs.
- The main window cannot be made narrower than 980 (`MinWidth="980"`).

### 7.3 What Settings can already open directly

`SettingsWindow` is in `windows/Magpie.App/Views/SettingsWindow.xaml.cs`.

| SrNo. | Line | Call that exists today | Already used by |
|---|---|---|---|
| 1 | Rules | `SettingsWindow.Open("Rules")`; with a tab: `"Rules:Filters"` or `"Rules:AutoDelete"` (`SettingsViewModel.GoTo`) | Delete ▾ → Manage auto-delete rules (`ReaderActions`); `SettingsWindow.OpenNewRule` |
| 2 | Templates | `SettingsWindow.Open("Templates")` | Compose: Manage templates… |
| 3 | Signatures & replies | `SettingsWindow.Open("Signatures")` | Compose: Manage quick replies… and Manage signatures… |
| 4 | Update or downgrade… | `UpdateService.OpenUpdateWindowCommand` — opens the window itself, no Settings in between. The page is `SettingsWindow.Open("Updates")` | The **Update or downgrade…** button of Settings → Updates (`UpdateWindowButton`); the title-bar button while a version is on offer |
| 5 | Settings | `SettingsWindow.Open(null)` | The gear (`MainWindow.OnSettings`), Ctrl+K → Settings |

- `SettingsWindow.OpenAt(page, anchor)` opens a page, scrolls to one row and lights it up for a moment. Rows that exist for these pages: `RowRules`, `RowAutoDelete`, `RowTemplates`, `RowSignatures`, `RowQuickReplies`, `RowKeys`, `RowUpdateCard`, `RowUpdateSwitches`. `OpenAt` does not change the tab of the Rules page; `"Rules:AutoDelete"` does.
- Settings already open: `Open` moves it to the page and brings it to the front. During a version change `Open` returns without opening (`UpdateService.IsProfileFrozen`). Both are as revision 2 says.
- So no line needs new code in Settings. Each is one call that exists.

### 7.4 Statements of revision 2, checked

| SrNo. | Statement | On main |
|---|---|---|
| 1 | Rules: no way in from the main window | Not quite. Two ways open the Rules page for one purpose: Delete ▾ → **Manage auto-delete rules** (Auto-delete tab), and **Make a rule for …'s emails…** / **Make a rule for this subject…** on the address and subject cards (a new rule, already started). There is no plain way to the page |
| 2 | Templates: only while writing, Manage templates… | True (`ComposeWindow.xaml.cs`) |
| 3 | Signatures & replies: only while writing, Manage quick replies… | True. The signature menu of the compose window also has **Manage signatures…** (`ComposeEnhancements.cs`) |
| 4 | The green button shows only while a newer version is out | True (`UpdateService.IsUpdateVisible`). Its words are "Update to v…", as drawn |
| 5 | Settings: the gear and Ctrl+K, no key | True |
| 6 | Ctrl+K came in 7.0.0 | True (CHANGELOG, 7.0.0 of 8 Oct 2026) |
| 7 | Update and downgrade are one window | True (`VersionHistoryWindow`). Its tag for a newer version is also the word **New** (`VersionWindows.NewTag`) |
| 8 | The email window has the plain Windows title bar and no Ctrl+K | True (`ThreadWindow.cs` sets no window chrome and has no such key) |
| 9 | The Mac has Settings… (⌘,) and Check for Updates… ; its Settings has no Rules, Templates or Signatures pages | True (`MacMenus.cs`; the tabs of `macOS/Magpie.Mac/Views/SettingsWindow.axaml` are Accounts, Right-click, Groups & saving, Updates, About) |
| 10 | The Keyboard shortcuts page lists the new keys | It can: the page is the hand-written list of `SettingsWindow.FillKeys`. That list is behind today — it has no Ctrl+K, Ctrl+S, Ctrl+Shift+S, Ctrl+Shift+N, Ctrl+1 / 2 / 3 or F1 |
| 11 | "the Clear desk look you picked", "step 4 puts the search box in the same bar", "the colours of the new look (PR 202)" | Not on main. Pull request #202 (the new look, step 1: the colours) is open and not merged on 26 Dec 2026; row 76 of the roadmap on main still reads "awaiting approval". The text of #202 says Clear desk was chosen on 25 Dec 2026 and lists step 4 as the search box in the middle of the title bar |
| 12 | The drawings show v28.0.0 | main is 27.1.0. 28.0.0 is the number #202 sets. Whichever of the two is merged second gets the next number; the release tool works it out |

### 7.5 Points to know before the build

| SrNo. | Point | Why it matters |
|---|---|---|
| 1 | K1 is drawn for option A only | With B or D there is no Menu button; revision 2 does not say where Alt+M opens the list. With C the letters are drawn in Tools, but the key that opens Tools is not named (the first design had Alt+T for it). No question while the pick is A |
| 2 | The right-click list on the gear | The text says "the same list" in three places (five lines, Settings last). The drawing of option D shows four lines, without Settings. The build should follow the text unless told otherwise |
| 3 | Option B's "under 1,000 wide" | The main window stops at 980 wide, so that fold would only happen between 980 and 1,000 |
| 4 | The Rules line opens the Filters tab | The Rules page starts on Filters each time Settings is opened (`RulesTab` in `ViewModels/SettingsRules.cs`); the first design's "the tab you last used is remembered" is not in revision 2 and is not how main works |
| 5 | The gear opens Settings on General | A new Settings window always starts on General (`SettingsViewModel` constructor). "Settings, as the gear does today" therefore means General, not the page used last |
| 6 | Two lines start with S | Signatures & replies and Settings. As drawn only Signatures & replies has the letter; Settings has Ctrl+, |
| 7 | Same file as the new look | #202 also edits the title-bar part of `MainWindow.xaml` (its colours). Whichever of the two is built second starts from the other |
| 8 | The Update line while Magpie is busy with a version | `UpdateService.OpenVersionWindow` does nothing while Magpie is checking, downloading or installing a version (`IsBusy`). The line would do nothing then; revision 2 only says Settings stays shut |

### 7.6 Not verified

- Nobody ran the Windows app here: there is no .NET SDK in this session. Nothing about the Mac app was run either; revision 2 changes nothing on the Mac.
- Whether Alt+M, the Ctrl+Shift letters and Ctrl+, reach the main window while the cursor is inside the text of an email (the reading pane is a web view, `Web`). The web view's own browser keys are switched off (`WebHost.InitAsync`), but only a try on Windows shows it. The same holds for Ctrl+K today.
- How Windows answers Alt+M in Magpie's own title bar (a beep, or the window menu) needs a try. In the code an Alt key arrives as `Key.System`, the way `DragReorder.OnKey` reads Alt+↑.
- The four drawings were read from the canvas's own files, as text. They were not opened as pictures, so places and sizes above come from the numbers in those files.
- The first canvas of 7 Oct 2026 was read too; it is quoted only in 2.1.

## 8. As built (1 Jan 2027, 30.0.0)

Option A with keys K1. Nothing in this section was seen on a screen: it was built and checked in a Linux session, where the Windows app cannot be run. The on-screen test in CI builds the real main window and opens the list in Light and in Dark.

### 8.1 What is there

| SrNo. | Part of the design | As built |
|---|---|---|
| 1 | The Menu button | A title bar button drawn as three lines, between Check for new mail and the Settings gear. Tooltip "Menu (Alt+M)". |
| 2 | The list | Rules (R) · Templates (T) · Signatures & replies (S) · a thin line · Update or downgrade… (U) · a thin line · Settings (Ctrl+,). Magpie's own menu style, the icons of the Settings pages, the key at the right of each line. It hangs under the button with its right edge in line with the button. |
| 3 | Keys K1 | Alt+M opens the list; R, T, S or U picks a line while the list is open. Ctrl+, opens Settings. Main window only. |
| 4 | The right-click on the gear | The same list of five lines (the text of revision 2, not the four lines drawn for option D; 7.5 row 2). The gear's tooltip names Ctrl+, and the right-click. |
| 5 | The New tag | A green tag on the Update line while the green title bar button shows (the same rule, `UpdateService.IsUpdateVisible`). |
| 6 | Ctrl+K | Four new commands: Rules, Templates, Signatures and replies, Update or downgrade, each showing "Alt+M, R" and so on. The Settings command now shows Ctrl+, . |
| 7 | Settings → Keyboard shortcuts | Three new rows: Alt+M, Alt+M then R / T / S / U, Ctrl+, . |
| 8 | What each line opens | Rules → Settings on Rules (the Filters tab, 7.5 row 4) · Templates → Settings on Templates · Signatures & replies → Settings on that page · Update or downgrade… → the version window itself · Settings → Settings on General (7.5 row 5). Settings already open comes to the front on the page asked for. |

### 8.2 Readings made where revision 2 is silent

| SrNo. | Point | What was built | Why |
|---|---|---|---|
| 1 | The Update line while Magpie is checking for, downloading or installing a version (7.5 row 8) | The line is greyed out and its tooltip says "Magpie is busy with a version right now. Try again in a moment." The Ctrl+K command is off with the same words. | The version window does not open then; a line that does nothing with no word would look broken. |
| 2 | Alt+M while the list is open | Closes it again. | The way a menu key works elsewhere in Windows. |
| 3 | The letter with Alt still held (Alt+M, then R without letting go of Alt) | Picks the line too. | A hand often keeps Alt down for the second key. |
| 4 | Alt+M held down | Opens the list once; the repeat of a held key is ignored. | Otherwise the list would open and close while the keys are held. |
| 5 | Other keys in the open list | ↑ ↓ Enter Esc work as in any menu. A letter that is not R, T, S or U does nothing. S is Signatures & replies only; Settings has Ctrl+, (7.5 row 6). | |
| 5a | Ctrl+, while the list is open | Opens Settings and closes the list. | The Settings line shows Ctrl+, . The open list has the keyboard, so the main window's own Ctrl+, does not see the key (found in review of the pull request). |
| 6 | Where the list opens for Alt+M | Under the Menu button, as for a click. | |
| 7 | The button's icon | The three-lines sign of the Windows icon font that the other title bar buttons use. The design says "one new icon for the button"; no drawing was added to `Icons.cs`, because title bar buttons take their sign from that font. | |

### 8.3 Where it is in the code

| SrNo. | Part | File |
|---|---|---|
| 1 | Every word, the order of the list, the letters, the Ctrl+K commands, the shortcut rows | `common/src/Magpie.Core/Settings/QuickMenu.cs` |
| 2 | The list (built, opened, a key, a line run) | `windows/Magpie.App/Services/QuickMenuActions.cs` |
| 3 | The button, the gear's right-click, Alt+M and Ctrl+, | `windows/Magpie.App/MainWindow.xaml`, `MainWindow.xaml.cs` (`OpenQuickMenu`, `IsQuickMenuKey`) |
| 4 | The four commands | `windows/Magpie.App/MainWindow.Productivity.cs` |
| 5 | The shortcut rows | `windows/Magpie.App/Views/SettingsWindow.xaml.cs` (`FillKeys`) |
| 6 | Would the version window open now? | `UpdateService.CanOpenVersionWindow` |
| 7 | Tests | `common/tests/Magpie.Core.Tests/Release3000Tests.cs`; on screen `windows/build/ProductivitySmoke/QuickMenuSmoke.cs` |

### 8.4 Connections (CN1) as built

The table of section 5 holds as shown: the list is reached from the right-click on the gear, Ctrl+K and Settings (the Keyboard shortcuts page), and not from New message, Reply, Reply all, Forward, drafts, the email window, the bar of ticked emails or the Mac, for the reasons given there.

### 8.5 Not verified

| SrNo. | Point | What it needs |
|---|---|---|
| 1 | How the button and the list look | A look on a PC. The on-screen test checks that the list opens and draws its five lines with their keys in Light and Dark, not how it looks. |
| 2 | Alt+M in Magpie's own title bar: no beep, no window menu | A try on Windows (7.6). The key is marked as used before Windows sees it, which is the usual way to stop the beep. |
| 3 | Alt+M and Ctrl+, while the cursor is inside the text of an email | A try on Windows (7.6). The same holds for Ctrl+K today. |
| 4 | The list's place under the button at the right edge of a screen | A look on a PC. If it does not fit it falls back to Windows' own place for a menu. |
