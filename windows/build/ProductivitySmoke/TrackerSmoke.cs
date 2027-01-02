using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace ProductivitySmoke;

internal static partial class Program
{
    // One email of a shop: a picture to look at, a tracker known by its address and a picture nobody can see.
    private const string TrackerOrdinary = "https://img.shop-post.example/autumn.jpg";
    private const string TrackerListed = "https://acme.us12.list-manage.com/track/open.php?u=1f&id=2a&e=3c";
    private const string TrackerInvisible = "https://img.shop-post.example/o.gif?c=77";
    private const string TrackerSender = "news@shop-post.example";

    /// <summary>
    /// Design TP1 (tracker protection) in the real WPF windows, in this theme: the five rows of Settings → General with
    /// their words, defaults, search and Apply, and the window behind "Manage…" — both lists of senders, "Nobody yet."
    /// and Remove, which acts at once. Nothing leaves this PC. The rules themselves are Core's (Release3500Tests).
    /// </summary>
    private static void CheckTrackerWindows(Window owner, MailEngine engine, string output, string theme)
    {
        var config = engine.Config;
        var trackersWas = config.Trackers;
        var picturesWas = config.TrustedImageSenders;
        SettingsWindow? settings = null;
        AllowedSendersDialog? manage = null;
        void Settle() => Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
        static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        try
        {
            config.Trackers = new TrackerSettings();
            config.TrustedImageSenders = new List<string> { "photos@friend.example" };
            Assert(config.Trackers.Allow("News@Shop-Post.example") && config.Trackers.Allow("offers@store.example") && !config.Trackers.Allow(TrackerSender),
                "A sender is kept once, in small letters, however the address is written");

            // ── Settings → General: the five rows, under "Pictures from the internet" ──
            settings = new SettingsWindow("General") { Owner = owner, ShowActivated = false };
            settings.Show();
            Settle();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowTrackers") is Border && settings.FindName("RowTrackerNotice") is Border && settings.FindName("RowLinkCleaning") is Border
                && settings.FindName("RowSpamPictures") is Border && settings.FindName("RowAllowedSenders") is Border,
                "Settings has the five tracker rows");
            Assert(settings.FindName("TrackersSwitch") is CheckBox { IsChecked: true } && settings.FindName("LinkCleaningSwitch") is CheckBox { IsChecked: false }
                && settings.FindName("SpamPicturesSwitch") is CheckBox { IsChecked: true } && settings.FindName("TrackerNoticeBox") is ComboBox { Items.Count: 3 } notice
                && Equals(notice.SelectedValue, TrackerNotice.Chip) && settings.FindName("AllowedSendersManage") is Button manageButton && Equals(manageButton.Content, TrackerText.Manage),
                "The rows show the recommended choices: block trackers, the chip, links as they are, pictures in Spam held, and Manage…");
            Assert(svm.BlockTrackers && svm.TrackerNotice == TrackerNotice.Chip && !svm.CleanLinks && svm.HoldSpamPictures && !svm.HasChanges
                && svm.BlockTrackersName == TrackerText.BlockName && svm.BlockTrackersCaption == TrackerText.BlockCaption && svm.TrackerNoticeName == TrackerText.NoticeName
                && svm.CleanLinksName == TrackerText.CleanLinksName && svm.HoldSpamName == TrackerText.HoldSpamName && svm.AllowedSendersName == TrackerText.AllowedSendersName
                && svm.TrackerNoticeChoices.Select(c => c.Label).SequenceEqual(TrackerText.NoticeChoices.Select(c => c.Label)),
                "Every recommended option is the default, and the rows carry the design's words");
            Assert(SettingsViewModel.Search("tracker").Any(h => h.Page == "General" && h.Anchor == "RowTrackers") && SettingsViewModel.Search("utm").Any(h => h.Anchor == "RowLinkCleaning")
                && SettingsViewModel.Search("junk").Any(h => h.Anchor == "RowSpamPictures") && SettingsViewModel.Search("chip").Any(h => h.Anchor == "RowTrackerNotice")
                && SettingsViewModel.Search("trusted senders").Any(h => h.Anchor == "RowAllowedSenders"),
                "Settings search finds each of the five rows by its keywords");
            Capture(settings, Path.Combine(output, theme + "-tracker-settings.png"));

            svm.BlockTrackers = false;
            svm.TrackerNotice = TrackerNotice.Bar;
            svm.CleanLinks = true;
            svm.HoldSpamPictures = false;
            PumpUntil(() => svm.HasChanges);
            Assert(config.Trackers is { Block: true, Notice: TrackerNotice.Chip, CleanLinks: false, HoldSpam: true }, "The tracker choices wait for Apply");
            svm.ApplyCommand.Execute(null);
            Assert(!svm.HasChanges && engine.Config.Trackers is { Block: false, Notice: TrackerNotice.Bar, CleanLinks: true, HoldSpam: false }, "Apply saves the four choices");
            Assert(engine.Config.Trackers.AllowedSenders.SequenceEqual(new[] { "news@shop-post.example", "offers@store.example" })
                && engine.Config.TrustedImageSenders.SequenceEqual(new[] { "photos@friend.example" }), "Apply leaves both lists of senders alone");
            svm.BlockTrackers = true;
            svm.TrackerNotice = TrackerNotice.Chip;
            svm.CleanLinks = false;
            svm.HoldSpamPictures = true;
            PumpUntil(() => svm.HasChanges);
            svm.ApplyCommand.Execute(null);
            Assert(!svm.HasChanges && engine.Config.Trackers is { Block: true, Notice: TrackerNotice.Chip, CleanLinks: false, HoldSpam: true }, "Apply puts the recommended choices back");

            // ── "Manage…": Senders you have allowed ──
            manage = new AllowedSendersDialog(owner) { ShowActivated = false };
            manage.Show();
            manage.UpdateLayout();
            var pictures = (StackPanel)manage.FindName("AllowedPictures");
            var trackers = (StackPanel)manage.FindName("AllowedTrackers");
            string[] Senders(StackPanel part) => Descendants(part).OfType<Button>().Select(b => (string)b.Tag).ToArray();
            string[] Words(Panel part) => Descendants(part).OfType<TextBlock>().Select(t => t.Text).ToArray();
            Assert(manage.Title == TrackerText.WindowTitle && manage.FindName("AllowedClose") is Button close && Equals(close.Content, TrackerText.Close),
                "The window is named “Senders you have allowed” and has Close");
            Assert(Words((Panel)pictures.Parent).Contains(TrackerText.PicturesPart) && Words((Panel)pictures.Parent).Contains(TrackerText.TrackersPart),
                "It has the two parts: pictures always shown, trackers allowed");
            Assert(Senders(pictures).SequenceEqual(new[] { "photos@friend.example" }) && Senders(trackers).SequenceEqual(new[] { "news@shop-post.example", "offers@store.example" })
                && Descendants(trackers).OfType<Button>().All(b => Equals(b.Content, TrackerText.Remove)),
                "Each part lists its senders in order, each with Remove");
            Capture(manage, Path.Combine(output, theme + "-allowed-senders.png"));

            Press(Descendants(trackers).OfType<Button>().First(b => (string)b.Tag == "news@shop-post.example"));
            manage.UpdateLayout();
            Assert(engine.Config.Trackers.AllowedSenders.SequenceEqual(new[] { "offers@store.example" }) && Senders(trackers).SequenceEqual(new[] { "offers@store.example" })
                && engine.Config.TrustedImageSenders.Count == 1, "Remove takes the sender off the trackers list at once, and only off that list");
            Settle();
            Assert(!svm.HasChanges, "Removing a sender is not a change that waits for Apply");
            Press(Descendants(pictures).OfType<Button>().Single());
            manage.UpdateLayout();
            Assert(engine.Config.TrustedImageSenders.Count == 0 && Senders(pictures).Length == 0 && Words(pictures).SequenceEqual(new[] { TrackerText.Nobody }),
                "Removing the last sender whose pictures always show leaves “Nobody yet.”");
            Press(Descendants(trackers).OfType<Button>().Single());
            manage.UpdateLayout();
            Assert(engine.Config.Trackers.AllowedSenders.Count == 0 && Words(trackers).SequenceEqual(new[] { TrackerText.Nobody }), "So does removing the last sender whose trackers were allowed");
            Capture(manage, Path.Combine(output, theme + "-allowed-senders-nobody.png"));
            Console.WriteLine("TRACKER_WINDOWS_SMOKE_PASSED theme=" + theme);
        }
        finally
        {
            manage?.Close();
            settings?.Close();
            config.Trackers = trackersWas;
            config.TrustedImageSenders = picturesWas;
            engine.Settings.Save();
        }
    }

    /// <summary>Design TP1, in this theme: the reading pane's head has the pictures bar with its Spam words and the
    /// tracker bar of pick 2-B, and the feature has its icon.</summary>
    private static void CheckTrackerLook(MainWindow window)
    {
        var head = (ReaderHeadView)window.FindName("ReaderHead");
        Assert(head.FindName("PicturesBar") is Border && head.FindName("LoadImagesButton") is Button && head.FindName("TrustSenderButton") is Button
            && head.FindName("PicturesBarText") is TextBlock && head.FindName("SpamBarText") is TextBlock, "The pictures bar has Load images, Always from this sender and the Spam words");
        Assert(head.FindName("TrackerBar") is Border && head.FindName("TrackerBarText") is TextBlock && head.FindName("TrackerShowButton") is Button
            && head.FindName("TrackerOnceButton") is Button, "The tracker bar has its words, Show and Allow once");
        var reader = ((MainViewModel)window.DataContext).Reader;
        Assert(reader.TrackerShowText == TrackerText.Show && reader.LoadImagesText == TrackerText.LoadImages && !reader.ShowTrackerBar && !reader.HasTrackers && !reader.PicturesHeldInSpam,
            "With no email open the reader offers no tracker bar, and its buttons carry the design's words");
        Assert(Icons.Has("tracker"), "Tracker protection has its icon");
    }

    /// <summary>
    /// Design TP1 in the reader's view model, which builds the page the web view shows: a conversation with one known
    /// tracker, one invisible picture and one ordinary picture carries the chip "2 trackers blocked" and no tracker
    /// address; the bar of pick 2-B; Allow once and Block again; a sender is allowed only when the email says so;
    /// pictures in Spam wait for Load images whatever the setting; and what the second lock refuses. No web view is
    /// started and nothing is fetched — a page that is shown, with a local listener counting requests, is not covered here.
    /// </summary>
    private static void CheckTrackers(MainViewModel vm, MailEngine engine, long inbox)
    {
        var config = engine.Config;
        var trackersWas = config.Trackers;
        var picturesWas = config.TrustedImageSenders;
        var remoteWas = config.RemoteImages;
        var inserted = new List<MessageRow>();
        ReaderPage? page = null;
        Action<ReaderPage> ready = value => page = value;
        vm.Reader.PageReady += ready;
        try
        {
            config.Trackers = new TrackerSettings();
            config.TrustedImageSenders = new List<string>();
            config.RemoteImages = RemoteImages.Ask;
            engine.Settings.Save();

            var now = DateTimeOffset.Now;
            var spam = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "Junk", Name = "Spam", Role = FolderRole.Junk });
            inserted.AddRange(engine.Store.InsertMessages(new[]
            {
                new MessageRow { AccountId = "A", FolderId = inbox, Uid = 9601, MessageId = "trk-1", ThreadKey = "trk", FromName = "Shop Post", FromAddress = TrackerSender,
                    To = "me@example.test", Subject = "Autumn offers", Date = now.AddMinutes(-40), SortDate = now.AddMinutes(-40), Flags = MessageFlags.Seen },
            }));
            inserted.AddRange(engine.Store.InsertMessages(new[]
            {
                new MessageRow { AccountId = "A", FolderId = spam, Uid = 9602, MessageId = "trk-2", ThreadKey = "trk-spam", FromName = "Lucky Draw", FromAddress = "win@lucky-draw.example",
                    To = "me@example.test", Subject = "You have won", Date = now.AddMinutes(-50), SortDate = now.AddMinutes(-50), Flags = MessageFlags.Seen },
            }));
            var mail = inserted[0];
            var junk = inserted[1];
            engine.Store.SaveBody(mail.Id, new MessageBody
            {
                Html = "<p>Hello from the shop.</p><p><img src=\"" + TrackerOrdinary + "\" width=\"600\" height=\"200\" alt=\"Autumn\"></p>"
                    + "<img src=\"" + TrackerListed.Replace("&", "&amp;") + "\" alt=\"\"><img src=\"" + TrackerInvisible + "\" width=\"1\" height=\"1\" alt=\"\">",
                Text = "Hello from the shop.", ImagesComplete = true,
            });
            engine.Store.SaveBody(junk.Id, new MessageBody
            {
                Html = "<p>Claim your prize.</p><p><img src=\"https://img.lucky-draw.example/prize.jpg\" width=\"400\" height=\"300\" alt=\"Prize\"></p>",
                Text = "Claim your prize.", ImagesComplete = true,
            });
            mail = engine.Store.GetThread("A", "trk").Single();
            junk = engine.Store.GetThread("A", "trk-spam").Single();
            bool Blocked(ReaderPage? p) => p is { Key: "A\ntrk", TrackersBlocked: 2, TrackersAllowed: 0 };
            void Open(ThreadRow row, string key)
            {
                page = null;
                vm.Reader.Show(row, vm);
                PumpUntil(() => page?.Key == key);
            }

            // ── row 9 and build note 7: the chip, and no tracker address in the page ──
            vm.Reader.Neighbours = Array.Empty<ThreadRow>();
            Open(new ThreadRow { AccountId = "A", ThreadKey = "trk", Count = 1, Latest = mail }, "A\ntrk");
            Assert(Blocked(page) && page!.Trackers.Count == 1 && page.Trackers[0].RowId == mail.Id && page.Html.Contains(TrackerText.Chip(2), StringComparison.Ordinal),
                "The page of an email with a known tracker and an invisible picture carries the chip “2 trackers blocked”");
            Assert(!page!.Html.Contains("open.php", StringComparison.Ordinal) && !page.Html.Contains("list-manage.com", StringComparison.Ordinal) && !page.Html.Contains("o.gif", StringComparison.Ordinal)
                && !page.Html.Contains(" src=\"http", StringComparison.Ordinal), "The page holds no tracker address, and nothing in it is fetched from the internet");
            Assert(page.BlockedImages == 1 && vm.Reader.BlockedImages == 1 && !vm.Reader.PicturesHeldInSpam && page.Html.Contains("autumn.jpg", StringComparison.Ordinal),
                "The ordinary picture is the one picture that waits for Load images; a tracker is never counted as a picture");
            Assert(vm.Reader.HasTrackers && !vm.Reader.ShowTrackerBar && page.Guard is { PicturesLoad: false, TrackersLoad: false },
                "With the chip as the notice there is no bar, and the page may load nothing from the internet");

            // ── row 17, the second lock: what it refuses for this page ──
            var guard = ReaderGuard.Detached("smoke");
            guard.Page(page.Key, page.Guard);
            Assert(guard.Judge(TrackerOrdinary, isPicture: true) == GuardVerdict.PicturesHeld && guard.Judge(TrackerListed, isPicture: true) == GuardVerdict.PicturesHeld
                && guard.Judge("https://fonts.shop-post.example/a.woff2", isPicture: false) == GuardVerdict.NotAPicture && guard.Refused == 3,
                "While pictures wait, the second lock refuses every picture and everything else from the internet");
            Assert(guard.Judge("https://" + WebHost.Host + "/reader-shell-1.html", isPicture: false) == GuardVerdict.Allow && guard.Judge("data:image/png;base64,AAAA", isPicture: true) == GuardVerdict.Allow
                && guard.Judge("about:blank", isPicture: false) == GuardVerdict.Allow && guard.Refused == 3, "It never touches the app's own page, data: or about:");

            // ── row 12: Load images shows the picture and still blocks the trackers ──
            page = null;
            vm.Reader.LoadImagesCommand.Execute(null);
            PumpUntil(() => Blocked(page) && page!.BlockedImages == 0);
            Assert(page!.Guard is { PicturesLoad: true, TrackersLoad: false } && page.Html.Contains(TrackerText.Chip(2), StringComparison.Ordinal)
                && !page.Html.Contains("open.php", StringComparison.Ordinal) && !page.Html.Contains("o.gif", StringComparison.Ordinal),
                "Load images shows the ordinary picture; both trackers stay blocked and out of the page");
            guard.Page(page.Key, page.Guard);
            Assert(guard.Judge(TrackerOrdinary, isPicture: true) == GuardVerdict.Allow && guard.Judge(TrackerListed, isPicture: true) == GuardVerdict.Tracker
                && guard.Judge("https://fonts.shop-post.example/a.woff2", isPicture: false) == GuardVerdict.NotAPicture,
                "With pictures shown the second lock lets the picture through and still refuses the known tracker");

            // ── pick 2-B: the bar, Allow once and Block again ──
            page = null;
            config.Trackers.Notice = TrackerNotice.Bar;
            engine.Settings.Save();
            PumpUntil(() => vm.Reader.ShowTrackerBar && Blocked(page));
            Assert(vm.Reader.TrackerBarText == TrackerText.Bar(2, false) && vm.Reader.TrackerBarAction == TrackerText.AllowOnce && !page!.Html.Contains(TrackerText.Chip(2), StringComparison.Ordinal),
                "With the bar as the notice the reader says “2 trackers blocked in this conversation.” and the page has no chip (" + vm.Reader.TrackerBarText + ")");
            page = null;
            vm.Reader.ToggleTrackersOnceCommand.Execute(null);
            PumpUntil(() => page is { Key: "A\ntrk", TrackersAllowed: 2, TrackersBlocked: 0 });
            Assert(vm.Reader.TrackerBarText == TrackerText.Bar(2, true) && vm.Reader.TrackerBarAction == TrackerText.BlockAgain && page!.Guard is { PicturesLoad: true, TrackersLoad: true }
                && page.BlockedImages == 0, "Allow once lets the pictures and trackers of this conversation load, and offers Block again");
            page = null;
            vm.Reader.ToggleTrackersOnceCommand.Execute(null);
            PumpUntil(() => Blocked(page));
            Assert(vm.Reader.TrackerBarAction == TrackerText.AllowOnce && page!.Guard is { TrackersLoad: false } && !page.Html.Contains("open.php", StringComparison.Ordinal),
                "Block again blocks them again");
            config.Trackers.Notice = TrackerNotice.Chip;
            engine.Settings.Save();
            PumpUntil(() => !vm.Reader.ShowTrackerBar);

            // ── row 13: a sender is allowed only when the open email is theirs ──
            Assert(vm.Reader.AllowTrackerSender(mail.Id, "someone@else.example") == null && vm.Reader.AllowTrackerSender(junk.Id, junk.FromAddress) == null
                && vm.Reader.AllowTrackerSender(mail.Id, "") == null && config.Trackers.AllowedSenders.Count == 0,
                "An address the email did not come from, and an email that is not open, allow nobody");
            page = null;
            Assert(vm.Reader.AllowTrackerSender(mail.Id, "News@Shop-Post.example") == TrackerSender && config.Trackers.Allows(TrackerSender), "The sender of the open email can be allowed");
            PumpUntil(() => page is { Key: "A\ntrk", TrackersAllowed: 2 });
            Assert(page!.Html.Contains(TrackerText.Chip(2, true), StringComparison.Ordinal), "For an allowed sender the chip says “2 trackers allowed”");
            page = null;
            vm.Reader.DisallowTrackerSender(TrackerSender);
            PumpUntil(() => Blocked(page));
            Assert(config.Trackers.AllowedSenders.Count == 0, "Undo takes the sender off the list again");

            // ── row 18: in Spam nothing loads by itself, whatever “Always load” or a list of senders says ──
            config.RemoteImages = RemoteImages.Always;
            config.TrustedImageSenders.Add(junk.FromAddress);
            engine.Settings.Save();
            Open(new ThreadRow { AccountId = "A", ThreadKey = "trk-spam", Count = 1, Latest = junk }, "A\ntrk-spam");
            PumpUntil(() => vm.Reader.PicturesHeldInSpam);
            Assert(page!.BlockedImages == 1 && vm.Reader.SpamBarText == TrackerText.SpamBar(1) && page.Guard is { PicturesLoad: false } && !page.Html.Contains(" src=\"http", StringComparison.Ordinal),
                "A picture in Spam waits, and the bar says why (" + vm.Reader.SpamBarText + ")");
            page = null;
            vm.Reader.LoadImagesCommand.Execute(null);
            PumpUntil(() => page is { Key: "A\ntrk-spam", BlockedImages: 0 });
            Assert(!vm.Reader.PicturesHeldInSpam && vm.Reader.SpamBarText == "" && page!.Guard is { PicturesLoad: true }, "Load images still works for the open conversation in Spam");
            config.Trackers.HoldSpam = false;
            engine.Settings.Save();
            Open(new ThreadRow { AccountId = "A", ThreadKey = "trk", Count = 1, Latest = mail }, "A\ntrk");
            Open(new ThreadRow { AccountId = "A", ThreadKey = "trk-spam", Count = 1, Latest = junk }, "A\ntrk-spam");
            Assert(page!.BlockedImages == 0 && !vm.Reader.PicturesHeldInSpam, "With the Spam switch off, Spam follows the pictures setting like any folder");

            // ── designs PT1 and TP1 together: Print follows the reader for the pictures, also after Allow once ──
            config.RemoteImages = RemoteImages.Ask;
            config.TrustedImageSenders = new List<string>();
            engine.Settings.Save();
            Open(new ThreadRow { AccountId = "A", ThreadKey = "trk", Count = 1, Latest = mail }, "A\ntrk");
            var one = new[] { mail };
            Assert(!vm.Reader.ImagesLoadedFor(one) && !EmailPrintActions.AllowRemote(one, vm.Reader), "Before Load images or Allow once, Print leaves the pictures of this conversation out");
            page = null;
            vm.Reader.ToggleTrackersOnceCommand.Execute(null);
            PumpUntil(() => page is { Key: "A\ntrk", TrackersAllowed: 2, TrackersBlocked: 0 });
            var onPaper = EmailPrintActions.PicturesFor(mail, EmailPrintActions.AllowRemote(one, vm.Reader), vm.Reader.ImagesLoadedFor(one));
            Assert(vm.Reader.ImagesLoadedFor(one) && PageGuard.Of(onPaper) is { PicturesLoad: true, TrackersLoad: false },
                "After Allow once Print shows the pictures the reader shows, and still leaves the trackers out");
            page = null;
            vm.Reader.ToggleTrackersOnceCommand.Execute(null);
            PumpUntil(() => Blocked(page));
            Assert(!vm.Reader.ImagesLoadedFor(one) && !EmailPrintActions.AllowRemote(one, vm.Reader), "Block again takes them off the paper again");
            Console.WriteLine("TRACKER_SMOKE_PASSED");
        }
        finally
        {
            vm.Reader.PageReady -= ready;
            foreach (var group in inserted.GroupBy(r => r.FolderId)) engine.Store.DeleteUids(group.Key, group.Select(r => r.Uid).ToList());
            config.Trackers = trackersWas;
            config.TrustedImageSenders = picturesWas;
            config.RemoteImages = remoteWas;
            engine.Settings.Save();
        }
    }
}
