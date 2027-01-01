using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Feeds;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>Design RS1 (option A): the real main window has the FEEDS section, the two lists of feed items and the feed reader.</summary>
    private static void CheckFeedsLook(MainWindow window)
    {
        Assert(window.FindName("FeedsSection") is StackPanel && window.FindName("FeedsHeading") is System.Windows.Controls.Primitives.ToggleButton
            && window.FindName("AddFeedButton") is Button && window.FindName("FeedNavList") is ItemsControl,
            "Main window has the FEEDS section: heading, the + button and the lines");
        Assert(window.FindName("FeedItemsView") is FeedListView { Pinned: false } items && items.FindName("FeedList") is ListBox
            && items.FindName("FeedMarkAllRead") is Button { Content: FeedText.MarkAllRead } && items.FindName("FeedBulkBar") is Border,
            "Main window has the list of a feed with Mark all as read and the bar of ticked items");
        Assert(window.FindName("PinnedFeedList") is FeedListView { Pinned: true } pinned && pinned.FindName("PinnedHead") is TextBlock { Visibility: Visibility.Visible }
            && pinned.FindName("FeedHead") is DockPanel { Visibility: Visibility.Collapsed } && pinned.FindName("FeedBulkBar") is Border { Visibility: Visibility.Collapsed },
            "The pinned feed items above the pinned emails have their own heading and no bar of ticked items");
        Assert(window.FindName("FeedReaderPane") is FeedReaderView reader
            && new[] { "FeedOpenButton", "FeedShareButton", "FeedPinButton", "FeedUnreadButton", "FeedRemoveButton" }.All(n => reader.FindName(n) is Button)
            && reader.FindName("FeedTitle") is TextBlock && reader.FindName("FeedSource") is TextBlock && reader.FindName("FeedPicturesStrip") is Border
            && reader.FindName("FeedShowPictures") is Button && reader.FindName("FeedAlwaysPictures") is Button && reader.FindName("FeedPickText") is TextBlock,
            "Main window has the feed reader: five buttons, the head, the pictures strip");
        Assert(!window.ViewModel.IsFeedView && !window.OnFeedSearchKey(System.Windows.Input.Key.Down) && !window.OnFeedSearchKey(System.Windows.Input.Key.Escape)
            && !window.OnFeedSearchKey(System.Windows.Input.Key.Enter),
            "Outside a feed view, Esc and Down in the search box stay with the list of emails");
    }

    /// <summary>
    /// Design RS1 (option A, 29.0.0): feeds in the native view model and in their real views — the sidebar section, the
    /// list of a feed and of a folder, opening, pinning, the bar of ticked items, Remove with Undo, the Pinned list,
    /// search, the Add / Edit window with a stand-in for the looking, the three menus and Settings → Feeds. No site is asked.
    /// </summary>
    private static void CheckFeeds(Window owner, MainViewModel vm, MailEngine engine)
    {
        FeedSettings Book() => engine.Config.Feeds;   // asked for each time: saving Settings may hand out another object
        var book = Book();
        var looker = FeedDialog.Looker;
        var windows = new List<Window>();
        var now = DateTimeOffset.Now;
        void Settle() => Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
        static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        try
        {
            vm.UnreadOnly = false;
            vm.SearchText = "";
            Assert(book.List.Count == 0 && !book.ShowInSidebar && !vm.ShowFeeds && vm.FeedNav.Count == 0, "Without a feed the sidebar has no FEEDS section");

            // ── the sidebar section ──
            Assert(FeedBook.AddFolder(book, "News"), "A folder of feeds can be made");
            var brief = engine.Feeds.Add(FeedBook.NewFeed(book, "https://brief.example.test/feed.xml", "Morning Brief", "https://brief.example.test", "News"), out var problem);
            Assert(brief != null && problem.Length == 0, "A feed is added to a folder (" + problem + ")");
            var quiet = engine.Feeds.Add(FeedBook.NewFeed(book, "https://quiet.example.test/atom.xml", "Quiet Blog", "https://quiet.example.test"), out problem);
            Assert(quiet != null && problem.Length == 0, "A feed is added outside the folders (" + problem + ")");
            vm.EnsureFeedNav();
            Assert(book.ShowInSidebar && vm.ShowFeeds && vm.ShowFeedLines, "The first feed switches the FEEDS section on by itself");
            Assert(vm.FeedNav.Count == 3 && vm.FeedNav[0] is { IsFeedFolder: true, Label: "News" } && vm.FeedNav[1] is { IsFeed: true, Label: "Morning Brief", Depth: 1, FeedLetter: "M" }
                && vm.FeedNav[2] is { IsFeed: true, Label: "Quiet Blog", Depth: 0 }, "The section lists the folder, the feed in it, then the feed in no folder");

            var added = engine.Store.AddFeedItems(brief!.Id, new[]
            {
                new FeedEntry { Guid = "b1", Title = "Rates held for a third month", Link = "https://brief.example.test/rates", Section = "World",
                    Html = "<p>The central bank left rates where they were.</p><p><img src=\"https://brief.example.test/chart.png\" alt=\"\"></p>", Published = now.AddHours(-3) },
                new FeedEntry { Guid = "b2", Title = "Monsoon arrives early", Link = "https://brief.example.test/monsoon", Section = "Weather",
                    Html = "<p>Rain reached the coast four days ahead of time.</p>", Published = now.AddHours(-2) },
                new FeedEntry { Guid = "b3", Title = "Metro line opens", Link = "https://brief.example.test/metro", Section = "City",
                    Html = "<p>The new line carries its first passengers today.</p>", Published = now.AddHours(-1) },
            }, now, 30);
            added += engine.Store.AddFeedItems(quiet!.Id, new[]
            {
                new FeedEntry { Guid = "q1", Title = "A note without a link", Html = "<p>Only words, no address.</p>", Published = now.AddMinutes(-30) },
            }, now, 30);
            Assert(added == 4, "Four new items are kept on this PC");
            vm.RefreshFeedCounts();
            var briefLine = vm.FeedNav.First(n => n.IsFeed && n.Path == brief.Id);
            Assert(briefLine.Count == 3 && vm.FeedNav[0].Count == 3 && vm.FeedNav[2].Count == 1 && !briefLine.FeedFailing, "Each line shows its unread items; the folder adds its feeds up");

            // ── the list of a feed ──
            vm.NavigateCommand.Execute(briefLine);
            Assert(vm.IsFeedView && !vm.ShowThreadList && !vm.ShowListTools && vm.Threads.Count == 0, "A feed opens its own list; the list of emails and its tools step aside");
            Assert(vm.FeedRows.Count == 3 && vm.FeedRows[0].Title == "Metro line opens" && vm.FeedRows[2].Title == "Rates held for a third month", "Items are listed newest first");
            Assert(vm.FeedRows[0].Source == FeedText.Source("Morning Brief", "City") && vm.FeedRows[0].Letter == "M" && vm.FeedRows.All(r => r is { IsUnread: true, HasLink: true, HasPreview: true }),
                "A row says its feed and section, carries the feed's letter and its first words");
            Assert(vm.FeedHeadText == FeedText.UnreadLine(3) && vm.FeedEmptyText.Length == 0 && vm.SearchHint == FeedText.SearchHint, "Above the list: 3 unread; the search box says it searches feed items");
            Assert(vm.ShowFeedReader && !vm.ShowMailReader && vm.FeedReader.NoItem, "The feed reader takes the reading pane, with nothing open yet");

            // ── opening an item ──
            book.Pictures = FeedPictures.Never;
            var rates = vm.FeedRows[2];
            var ratesId = rates.Id;
            vm.FeedSelected = rates;
            Assert(vm.FeedReader.HasItem && vm.FeedReader.Title == rates.Title && vm.FeedReader.SourceLine.StartsWith(FeedText.Source("Morning Brief", "World") + " · ", StringComparison.Ordinal)
                && vm.FeedReader.CanOpen, "The reader shows the title, the feed, section and date, and can open the article");
            Assert(vm.FeedReader.Page.Contains("left rates where they were", StringComparison.Ordinal) && vm.FeedReader.PicturesHidden
                && !vm.FeedReader.Page.Contains("chart.png", StringComparison.Ordinal), "With pictures off the page has the words and no picture address");
            Assert(rates.IsUnread, "With \"mark as read on opening\" off an opened item stays unread");
            vm.FeedReader.ShowPicturesCommand.Execute(null);
            Assert(!vm.FeedReader.PicturesHidden && vm.FeedReader.Page.Contains("chart.png", StringComparison.Ordinal), "Show pictures brings this item's pictures in");
            book.Pictures = FeedPictures.Default;

            var reader = new FeedReaderView { DataContext = vm };   // never shown: its web view is not started
            Assert(reader.LastPage == vm.FeedReader.Page && reader.LastPage.Length > 0, "The reader view is handed the open item's page");

            vm.FeedTogglePinCommand.Execute(null);
            Assert(rates.IsPinned && vm.FeedReader.PinText == FeedText.Unpin && engine.Feeds.PinnedCounts().Total == 1, "Pin keeps the item and the button turns to Unpin");
            vm.FeedSetRead(new[] { rates }, true);
            Assert(!rates.IsUnread && engine.Feeds.UnreadCounts().GetValueOrDefault(brief.Id) == 2, "Marking an item read lowers the feed's number");
            vm.FeedMarkUnreadCommand.Execute(null);
            Assert(rates.IsUnread && engine.Feeds.UnreadCounts().GetValueOrDefault(brief.Id) == 3, "Mark unread puts it back");
            vm.FeedStep(-1);
            Assert(vm.FeedSelected?.Title == "Monsoon arrives early", "K steps to the item above");
            vm.FeedStep(1);
            Assert(vm.FeedSelected?.Id == ratesId, "J steps to the item below");
            // The list is read again a moment after such changes: wait for that, then go on with the rows it made.
            PumpUntil(() => vm.FeedRows.Count == 3 && !ReferenceEquals(vm.FeedRows[2], rates));
            rates = vm.FeedRows[2];
            Assert(rates.Id == ratesId && vm.FeedSelected?.Id == ratesId && rates is { IsPinned: true, IsUnread: true } && vm.FeedReader.Title == rates.Title,
                "Reading the list again keeps the open item open, with its pin");

            // ── the real list view ──
            var listView = new FeedListView { DataContext = vm };
            var listHost = new Window { Content = listView, Width = 420, Height = 420, ShowActivated = false, ShowInTaskbar = false, Left = -3000, Top = -3000 };
            windows.Add(listHost);
            listHost.Show();
            listHost.UpdateLayout();
            Settle();
            var list = (ListBox)listView.FindName("FeedList");
            Assert(list.Items.Count == 3 && list.SelectedItem is FeedRow { } shown && shown.Id == ratesId, "The list view shows the three items and the open one is selected");
            var headLine = (listView.FindName("FeedHeadLine") as TextBlock)?.Text ?? "";
            Assert(headLine == FeedText.UnreadLine(3), "The list view says 3 unread (" + headLine + ")");
            Assert(!vm.FeedHasMore && listView.FindName("FeedShowOlder") is Button { Visibility: Visibility.Collapsed } older && older.Content as string == FeedText.ShowOlder,
                "A short list does not offer Show older items");
            list.ScrollIntoView(vm.FeedRows[0]);
            listHost.UpdateLayout();
            var first = list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem ?? throw new InvalidOperationException("The first feed row was not made.");
            var rowTitle = Descendants(first).OfType<TextBlock>().FirstOrDefault(t => t.Name == "RowTitle") ?? throw new InvalidOperationException("A feed row has no title.");
            var rowSource = Descendants(first).OfType<TextBlock>().First(t => t.Name == "RowSource");
            var rowDot = Descendants(first).OfType<System.Windows.Shapes.Ellipse>().First(e => e.Name == "RowDot");
            Assert(rowTitle.Text == "Metro line opens" && rowTitle.FontWeight == FontWeights.Bold && rowDot.Visibility == Visibility.Visible
                && rowSource.Text == FeedText.Source("Morning Brief", "City"), "An unread row is bold with the blue dot, and names its feed and section");
            Assert(Descendants(first).OfType<CheckBox>().Any(c => c.Name == "RowTick" && c.Visibility == Visibility.Visible), "A row of a feed's list has a tick box");

            // ── the bar of ticked items ──
            vm.FeedRows[0].IsTicked = true;
            vm.FeedRows[1].IsTicked = true;
            vm.RefreshFeedTicks();
            Settle();
            Assert(vm.HasFeedTicks && vm.FeedTickedText == FeedText.Ticked(2) && listView.FindName("FeedBulkBar") is Border { Visibility: Visibility.Visible },
                "Ticking two items shows the bar of ticked items");
            vm.FeedBulkCommand.Execute("read");
            Assert(!vm.HasFeedTicks && engine.Feeds.UnreadCounts().GetValueOrDefault(brief.Id) == 1 && !vm.FeedRows[0].IsUnread && !vm.FeedRows[1].IsUnread,
                "Mark read on the bar marks both and clears the ticks");
            PumpUntil(() => vm.FeedHeadText == FeedText.UnreadLine(1) && briefLine.Count == 1);

            // ── Remove, then Undo ──
            vm.FeedRows[1].IsTicked = true;
            vm.RefreshFeedTicks();
            vm.FeedBulkCommand.Execute("remove");
            Assert(engine.Feeds.Items(new FeedQuery { FeedIds = new List<string> { brief.Id } }).Count == 2, "Remove takes the item out of the feed");
            PumpUntil(() => vm.FeedRows.Count == 2);
            var toast = vm.Toasts.LastOrDefault(t => t.UndoAction != null);
            Assert(toast != null && toast.HasButtons, "Remove offers Undo");
            vm.UndoSendCommand.Execute(toast);
            Assert(engine.Feeds.Items(new FeedQuery { FeedIds = new List<string> { brief.Id } }).Count == 3, "Undo brings the item back");
            PumpUntil(() => vm.FeedRows.Count == 3);
            listHost.Close();

            // ── a folder of feeds, the Pinned list, another feed ──
            vm.NavigateCommand.Execute(vm.FeedNav.First(n => n.IsFeedFolder));
            Assert(vm.IsFeedView && vm.FeedRows.Count == 3 && vm.FeedRows.All(r => r.Feed.Id == brief.Id), "A folder lists the items of its feeds");

            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Pinned));
            Assert(vm.IsPinnedView && !vm.IsFeedView && vm.ShowThreadList && vm.ShowPinnedFeedRows && vm.PinnedFeedRows.Count == 1 && vm.PinnedFeedRows[0].Title == rates.Title,
                "The Pinned list shows the pinned feed item above the pinned emails");
            Assert(vm.ShowMailReader && !vm.ShowFeedReader, "In Pinned the reading pane is the email reader until a feed item is opened");
            var pinnedEmails = engine.Store.CountThreads(engine.AllMailFolderIds(), DateTimeOffset.Now, flaggedOnly: true).Total;
            PumpUntil(() => vm.Smart.First(n => n.Kind == NavKind.Pinned).Count == pinnedEmails + 1);   // the number on the Pinned line counts the feed item too
            vm.FeedSelected = vm.PinnedFeedRows[0];
            Assert(vm.ShowFeedReader && !vm.ShowMailReader && vm.Selected == null && vm.FeedReader.Title == rates.Title, "Opening the pinned feed item turns the pane into the feed reader");
            vm.FeedSelected = null;
            Assert(vm.ShowMailReader && vm.FeedReader.NoItem, "Closing it gives the pane back to emails");

            // The search box in Pinned: the emails keep Esc and Down; Down goes to the pinned feed items only when no email was found.
            var pinnedListed = vm.Threads.Count;
            if (pinnedListed > 0)
                Assert(vm.FeedSearchKey(down: true) == FeedSearchKeyList.None && vm.FeedSearchKey(down: false) == FeedSearchKeyList.None && vm.FeedSelected == null,
                    "In Pinned with a pinned email, Esc and Down in the search box stay with the emails");
            vm.SearchText = "Rates held";
            PumpUntil(() => vm.Threads.Count == 0 && vm.PinnedFeedRows.Count == 1);
            Assert(vm.FeedSearchKey(down: false) == FeedSearchKeyList.None && vm.SearchText == "Rates held" && vm.FeedSelected == null,
                "Esc there is still the emails' key");
            Assert(vm.FeedSearchKey(down: true) == FeedSearchKeyList.PinnedGroup && vm.FeedSelected == vm.PinnedFeedRows[0] && vm.Selected == null,
                "A search in Pinned that finds only a feed item: Down opens that item");
            vm.FeedSelected = null;
            vm.SearchText = "";
            PumpUntil(() => vm.Threads.Count == pinnedListed && vm.PinnedFeedRows.Count == 1);

            Assert(vm.GoToFeed(quiet.Id) && vm.IsFeedView && vm.FeedRows.Count == 1 && !vm.FeedRows[0].HasLink, "Go to feed opens the other feed's list");
            vm.FeedSelected = vm.FeedRows[0];
            Assert(!vm.FeedReader.CanOpen && vm.FeedReader.Page.Contains("Only words, no address", StringComparison.Ordinal), "An item without an address cannot be opened in the browser");

            // ── search inside a feed ──
            vm.GoToFeed(brief.Id);
            vm.SearchText = "monsoon";
            PumpUntil(() => vm.FeedRows.Count == 1 && vm.FeedRows[0].Title == "Monsoon arrives early");
            Assert(vm.IsFeedView, "Searching in a feed stays in the feed");
            // Esc and Down in the search box go to the feed's list: the list of emails is hidden here and cannot take the keyboard.
            Assert(!vm.ShowThreadList && vm.FeedSelected == null, "In a feed view the list of emails is hidden and nothing is open after the search");
            Assert(vm.FeedSearchKey(down: true) == FeedSearchKeyList.FeedView && vm.FeedSelected == vm.FeedRows[0] && vm.Selected == null && vm.SearchText == "monsoon",
                "Down in the search box of a feed opens the first item found");
            var keyView = new FeedListView { DataContext = vm };
            var keyHost = new Window { Content = keyView, Width = 420, Height = 420, ShowActivated = false, ShowInTaskbar = false, Left = -3000, Top = -3000 };
            windows.Add(keyHost);
            keyHost.Show();
            keyHost.UpdateLayout();
            Settle();
            var keyList = (ListBox)keyView.FindName("FeedList");
            var took = keyView.TakeKeyboard();
            Assert(took is ListBoxItem { IsVisible: true, Focusable: true, IsEnabled: true } tookRow && ReferenceEquals(tookRow.DataContext, vm.FeedRows[0]),
                "The feed's list gives the keyboard to the row of the open item (" + took.GetType().Name + ")");
            var found = vm.FeedRows[0];
            Assert(vm.FeedSearchKey(down: true) == FeedSearchKeyList.FeedView && ReferenceEquals(vm.FeedSelected, found), "Down again keeps the open item");
            vm.SearchText = "zebra";
            PumpUntil(() => vm.FeedRows.Count == 0 && vm.FeedEmptyText == FeedText.EmptySearch);
            Assert(vm.FeedSearchKey(down: true) == FeedSearchKeyList.FeedView && vm.FeedSelected == null, "Down with nothing found opens nothing and still leaves the search box");
            Settle();
            Assert(ReferenceEquals(keyView.TakeKeyboard(), keyList) && keyList is { IsVisible: true, Focusable: true }, "With no item open the list itself takes the keyboard");
            keyHost.Close();
            Assert(vm.FeedSearchKey(down: false) == FeedSearchKeyList.FeedView && vm.SearchText.Length == 0, "Esc in the search box of a feed clears the search");
            PumpUntil(() => vm.FeedRows.Count == 3);

            // ── the three menus use the design's words, in its order ──
            static List<string> Words(ItemsControl menu) => menu.Items.OfType<MenuItem>().Select(i => i.Header as string ?? "").ToList();
            var feedMenu = new ContextMenu();
            FeedActions.FillFeedMenu(feedMenu, vm, brief);
            Assert(Words(feedMenu).SequenceEqual(FeedText.FeedMenu.Where(w => w != null)!) && feedMenu.Items.OfType<Separator>().Any(), "Right-click a feed: the design's lines (" + string.Join(" | ", Words(feedMenu)) + ")");
            var move = feedMenu.Items.OfType<MenuItem>().First(i => i.Header as string == FeedText.MoveToFolder);
            Assert(Words(move).SequenceEqual(new[] { FeedText.NoFolder, "News", FeedText.AddFolder }) && move.Items.OfType<MenuItem>().Single(i => i.IsChecked).Header as string == "News",
                "Move to folder lists No folder, the folders (the feed's own ticked) and a new one");
            var headingMenu = new ContextMenu();
            FeedActions.FillHeadingMenu(headingMenu, vm);
            Assert(Words(headingMenu).SequenceEqual(FeedText.HeadingMenu.Where(w => w != null)!), "Right-click the Feeds heading: the design's lines (" + string.Join(" | ", Words(headingMenu)) + ")");
            var folderMenu = new ContextMenu();
            FeedActions.FillFolderMenu(folderMenu, vm, "News");
            Assert(Words(folderMenu).SequenceEqual(FeedText.FolderMenu.Where(w => w != null)!), "Right-click a folder of feeds: its lines (" + string.Join(" | ", Words(folderMenu)) + ")");
            var itemMenu = new ContextMenu();
            var pinnedRow = vm.FeedRows.First(r => r.IsPinned);
            FeedActions.FillItemMenu(itemMenu, vm, pinnedRow);
            var itemWords = Words(itemMenu);
            Assert(itemWords.Count == FeedText.ItemMenu.Count(w => w != null) && itemWords[0] == FeedText.OpenInBrowser && itemWords.Contains(FeedText.Unpin) && !itemWords.Contains(FeedText.Pin)
                && itemWords.Contains(pinnedRow.IsUnread ? FeedText.MarkRead : FeedText.MarkUnread) && itemWords[^1] == FeedText.Remove,
                "Right-click an item: the design's lines, with Unpin and the read line following the item (" + string.Join(" | ", itemWords) + ")");

            // ── Add a feed: Look first, pick, add ──
            var offers = new FeedLook
            {
                FromPage = true,
                Offers =
                {
                    new FeedOffer { Url = "https://paper.example.test/all.xml", Name = "The Paper", Site = "https://paper.example.test", NewestTitle = "Budget day", NewestWhen = now.AddHours(-5), Items = 20 },
                    new FeedOffer { Url = "https://paper.example.test/sport.xml", Name = "The Paper · Sport", Site = "https://paper.example.test", NewestTitle = "Final over", NewestWhen = now.AddHours(-1), Items = 20 },
                },
            };
            var asked = new List<string>();
            FeedDialog.Looker = (typed, _) => { asked.Add(typed); return Task.FromResult(offers); };
            var add = FeedDialog.Build(owner, null, "", "", out var addResult);
            windows.Add(add);
            add.ShowActivated = false;
            add.Show();
            Settle();
            var ok = (Button)add.FindName("FeedOk");
            var status = (TextBlock)add.FindName("FeedLookStatus");
            Assert(ok.Content as string == FeedText.AddButton && add.FindName("FeedLook") is Button { Content: FeedText.Look } && add.FindName("FeedCancel") is Button { IsCancel: true }
                && add.FindName("FeedAddress") is TextBox { IsReadOnly: false }, "Add a feed has the address, Look, Cancel and Add feed");
            Assert(add.FindName("FeedScroll") is ScrollViewer { Content: StackPanel } fields && add.FindName("FeedButtons") is DockPanel bar && !ReferenceEquals(bar.Parent, fields.Content)
                && add.MaxHeight <= SystemParameters.WorkArea.Height && add.ActualHeight <= add.MaxHeight,
                "Add a feed never grows past the screen: its fields scroll and its buttons stay under them");
            Press(ok);
            Assert(add.IsVisible && status.Visibility == Visibility.Visible && status.Text == FeedText.LookFirst && addResult() == null, "Add feed without looking first asks to press Look");
            ((TextBox)add.FindName("FeedAddress")).Text = "paper.example.test";
            Press((Button)add.FindName("FeedLook"));
            Settle();
            var offerList = (StackPanel)add.FindName("FeedOffers");
            Assert(asked.SequenceEqual(new[] { "paper.example.test" }) && offerList.Visibility == Visibility.Visible && offerList.Children.OfType<RadioButton>().Count() == 2
                && offerList.Children.OfType<RadioButton>().First().IsChecked == true, "Look lists the two feeds the page offers and picks the first");
            Assert(add.FindName("FeedOffersHead") is TextBlock { Visibility: Visibility.Visible } offersHead && offersHead.Text == FeedText.Offers(2)
                && ((TextBox)add.FindName("FeedName")).Text == "The Paper", "It says \"This page offers 2 feeds\" and fills the name");
            offerList.Children.OfType<RadioButton>().Last().IsChecked = true;
            Assert(((TextBox)add.FindName("FeedName")).Text == "The Paper · Sport", "Picking the other feed changes the name that was not typed");
            Assert(add.FindName("FeedCheck") is ComboBox { Items.Count: 5 } && add.FindName("FeedKeep") is ComboBox { Items.Count: 4 } && add.FindName("FeedPicturesChoice") is ComboBox { Items.Count: 3 }
                && add.FindName("FeedNotify") is ComboBox { SelectedIndex: 0 } && add.FindName("FeedFolder") is ComboBox { Items.Count: 2, SelectedIndex: 0 },
                "The window has Folder, Check every, Keep items for, Pictures and Tell me about new items (off)");
            ((ComboBox)add.FindName("FeedNotify")).SelectedIndex = 1;
            Press(ok);
            var sport = addResult();
            Assert(sport != null && !add.IsVisible && sport.Url == "https://paper.example.test/sport.xml" && sport.Name == "The Paper · Sport" && sport.Notify && sport.Folder.Length == 0
                && book.List.Count == 3, "Add feed adds the picked feed with the choices made");

            var again = FeedDialog.Build(owner, null, "", "paper.example.test", out var againResult);
            windows.Add(again);
            again.ShowActivated = false;
            again.Show();
            Press((Button)again.FindName("FeedLook"));
            Settle();
            ((StackPanel)again.FindName("FeedOffers")).Children.OfType<RadioButton>().Last().IsChecked = true;
            Press((Button)again.FindName("FeedOk"));
            Assert(again.IsVisible && againResult() == null && ((TextBlock)again.FindName("FeedLookStatus")).Text == FeedText.AlreadyThere && book.List.Count == 3,
                "A feed that is already in the list is not added twice");
            again.Close();

            // A look that is still on its way when the address is changed must not pick a feed for the new address.
            var slow = new TaskCompletionSource<FeedLook>();
            FeedDialog.Looker = (_, _) => slow.Task;
            var late = FeedDialog.Build(owner, null, "", "paper.example.test", out var lateResult);
            windows.Add(late);
            late.ShowActivated = false;
            late.Show();
            var lateLook = (Button)late.FindName("FeedLook");
            Press(lateLook);
            Assert(!lateLook.IsEnabled, "While Magpie looks, Look is off");
            ((TextBox)late.FindName("FeedAddress")).Text = "other.example.test";
            Assert(lateLook.IsEnabled && lateLook.Content as string == FeedText.Look, "Changing the address ends the look that was on its way");
            slow.SetResult(offers);
            Settle();
            Assert(((StackPanel)late.FindName("FeedOffers")).Visibility == Visibility.Collapsed, "The late answer for the old address lists nothing");
            Press((Button)late.FindName("FeedOk"));
            Assert(late.IsVisible && lateResult() == null && ((TextBlock)late.FindName("FeedLookStatus")).Text == FeedText.LookFirst && Book().List.Count == 3,
                "Add feed then asks to look first: the feed of the old address is not added");
            late.Close();

            var edit = FeedDialog.Build(owner, sport!, sport!.Folder, sport.Url, out var editResult);
            windows.Add(edit);
            edit.ShowActivated = false;
            edit.Show();
            Assert(edit.FindName("FeedAddress") is TextBox { IsReadOnly: true } && edit.FindName("FeedOk") is Button { Content: FeedText.SaveButton } && edit.FindName("FeedNotify") is ComboBox { SelectedIndex: 1 },
                "Edit feed shows the feed's choices; its address cannot be changed");
            ((TextBox)edit.FindName("FeedName")).Text = "Sport";
            ((ComboBox)edit.FindName("FeedFolder")).SelectedIndex = 1;
            Press((Button)edit.FindName("FeedOk"));
            Assert(!edit.IsVisible && editResult() != null && sport.Name == "Sport" && sport.Folder == "News", "Save keeps the new name and folder");
            vm.EnsureFeedNav();
            Assert(vm.FeedNav.Count == 4 && vm.FeedNav.Count(n => n.IsFeed && n.Depth == 1) == 2 && vm.IsFeedView && vm.Current?.Path == brief.Id,
                "The sidebar follows the list of feeds and the open feed stays open");

            // ── Settings → Feeds ──
            var settings = new SettingsWindow(FeedText.SettingsPage) { Owner = owner, ShowActivated = false };
            windows.Add(settings);
            settings.Show();
            Settle();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowFeeds") is FeedSettingsView { IsVisible: true } page && page.FindName("FeedLineList") is ItemsControl { Items.Count: 4 }
                && page.FindName("AddFeedHere") is Button && page.FindName("BringInFeeds") is Button && page.FindName("SaveFeedList") is Button { IsEnabled: true },
                "Settings has the Feeds page with your feeds and the three list buttons");
            Assert(svm.FeedsShowInSidebar && svm.FeedLines.Count == 4 && svm.FeedLines[0] is { IsFolder: true, Name: "News" } && svm.FeedLines[1].Name == "Morning Brief"
                && svm.FeedLines[2].Name == "Sport" && svm.FeedLines[3].Name == "Quiet Blog" && !svm.NoFeedsYet && !svm.HasChanges, "The page lists the folder and the feeds as the sidebar does");
            Assert(SettingsViewModel.Search("rss").Any(h => h.Page == "Feeds" && h.Anchor == "RowFeeds") && SettingsViewModel.Search("opml").Any(h => h.Page == "Feeds"),
                "Settings search finds Feeds under RSS and OPML");
            svm.MoveFeedLineDownCommand.Execute(svm.FeedLines[1]);
            Assert(svm.FeedLines[1].Name == "Sport" && svm.FeedLines[2].Name == "Morning Brief" && FeedBook.In(book, "News")[0].Id == sport.Id, "A feed moves down among the feeds of its folder, at once");
            Settle();
            Assert(!svm.HasChanges, "Reordering the feeds is not a change that waits for Apply");
            var keepWas = book.KeepDays;
            svm.FeedsKeepDays = 90;
            svm.FeedsShowInSidebar = false;
            PumpUntil(() => svm.HasChanges);
            Assert(book.KeepDays == keepWas && book.ShowInSidebar, "The Feeds choices wait for Apply");
            svm.ApplyCommand.Execute(null);
            book = Book();
            Assert(!svm.HasChanges && book.KeepDays == 90 && !book.ShowInSidebar && book.List.Count == 3 && book.Folders.Count == 1, "Apply saves the choices and leaves the list of feeds alone");
            vm.EnsureFeedNav();
            PumpUntil(() => vm.FeedNav.Count == 0 && !vm.ShowFeeds && !vm.IsFeedView);
            Assert(vm.Current?.Kind == NavKind.Inbox && vm.ShowThreadList, "Switching the section off closes the open feed and goes back to the Inbox");
            svm.FeedsShowInSidebar = true;
            svm.FeedsKeepDays = keepWas;
            PumpUntil(() => svm.HasChanges);
            svm.ApplyCommand.Execute(null);
            Assert(!svm.HasChanges && Book().ShowInSidebar && Book().KeepDays == keepWas, "Apply switches the section on again");
            vm.EnsureFeedNav();
            PumpUntil(() => vm.FeedNav.Count == 4);
            settings.Close();
        }
        finally
        {
            FeedDialog.Looker = looker;
            foreach (var w in windows)
                if (w.IsVisible) w.Close();
            // Leave the profile as the other stages expect it: no feeds, no section.
            book = Book();
            foreach (var feed in book.List.ToList()) engine.Feeds.Remove(feed.Id);
            book.Folders.Clear();
            book.ShowInSidebar = false;
            book.Pictures = FeedPictures.Default;
            engine.Feeds.Saved();
            vm.SearchText = "";
            vm.EnsureFeedNav();
        }
        Assert(vm.FeedNav.Count == 0 && !vm.IsFeedView && engine.Feeds.Items(new FeedQuery()).Count == 0, "Removing the feeds removes their items and the section");
        Console.WriteLine("FEEDS_SMOKE_PASSED");
    }
}
