using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Magpie.App;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Design FC1 (queue 59): the filter chips under the search box, in the real main window. The window is built, not
    /// shown, and nobody clicks with a mouse: the check raises each chip's Click, reads the search box and the chips,
    /// and reads the lines of a chip's menu instead of opening it. The Custom… box of Date is replaced.
    /// </summary>
    private static void CheckFilterChipsLook(MainWindow window)
    {
        var vm = (MainViewModel)window.DataContext;
        var (before, unread, asker, shower) = (vm.SearchText, vm.UnreadOnly, MainWindow.ChipRangeAsker, MainWindow.ChipMenuShower);
        ToggleButton Chip(string name) => (ToggleButton)window.FindName(name);
        void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        void Pick(MenuItem line) => line.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, line));
        string Words(ToggleButton chip) => chip.Content switch
        {
            string s => s,
            TextBlock t => t.Text,
            StackPanel p => string.Concat(p.Children.OfType<TextBlock>().Select(t => t.Text)) + string.Concat(p.Children.OfType<Button>().Select(b => " " + b.Content)),
            _ => "",
        };
        try
        {
            vm.UnreadOnly = false;
            vm.SearchText = "";
            window.RefreshChips();
            Assert(window.FindName("FilterChipRow") is WrapPanel { Children.Count: 8 }, "The row has six chips, Save view… and Clear all");
            var names = new[] { "ChipFrom", "ChipTo", "ChipAttachment", "ChipDate", "ChipAccount", "ChipPinned" };
            Assert(names.All(n => window.FindName(n) is ToggleButton { IsChecked: false }), "With an empty search box no chip is lit");
            Assert(Words(Chip("ChipFrom")) == "From ▾" && Words(Chip("ChipTo")) == "To ▾" && Words(Chip("ChipAttachment")) == "Has attachment"
                && Words(Chip("ChipDate")) == "Date ▾" && Words(Chip("ChipPinned")) == "Pinned", "The chips say From ▾ · To ▾ · Has attachment · Date ▾ · Pinned");
            Assert((Chip("ChipAccount").Visibility == Visibility.Visible) == (vm.SearchAccounts.Count >= 2), "The Account chip shows only with two or more accounts");
            Assert(window.FindName("SaveViewButton") is Button { Content: SearchChips.SaveView }, "Save view… is in the row");
            Assert(window.FindName("ClearChipsLink") is Button { Content: SearchChips.ClearAll, Visibility: Visibility.Collapsed }, "Clear all is hidden while the box is empty");
            Assert(window.FindName("SearchScopeLine") is TextBlock { Visibility: Visibility.Collapsed }, "The grey line is hidden while the box is empty");
            Assert(window.FindName("UnreadChip") is ToggleButton { IsChecked: false, Content: "Unread" }, "Unread stays beside the folder name");

            // One click on, one click off; the words around stay.
            Click(Chip("ChipAttachment"));
            Assert(vm.SearchText == "has:attachment" && Chip("ChipAttachment").IsChecked == true, "A click on Has attachment writes has:attachment and lights the chip");
            Assert(window.FindName("ClearChipsLink") is Button { Visibility: Visibility.Visible }, "Clear all shows once the box holds words");
            vm.SearchText = "tax  is:flagged has:attachment";
            Assert(Chip("ChipPinned").IsChecked == true && Chip("ChipAttachment").IsChecked == true && Chip("ChipFrom").IsChecked == false, "Typing a word lights its chip, in another spelling too");
            Click(Chip("ChipPinned"));
            Assert(vm.SearchText == "tax  has:attachment" && Chip("ChipPinned").IsChecked == false, "A click on a lit Pinned takes exactly its word out");

            // A lit chip that opens something: its words, and a ✕ of its own.
            vm.SearchText = "tax from:anita date:7d";
            Assert(Words(Chip("ChipFrom")) == "From: anita ✕" && Chip("ChipFrom").IsChecked == true, "from:anita lights From with the name and a ✕");
            Assert(Words(Chip("ChipDate")) == "Last 7 days ✕" && Chip("ChipDate").IsChecked == true, "date:7d lights Date as Last 7 days");
            var clear = ((StackPanel)Chip("ChipFrom").Content).Children.OfType<Button>().Single();
            Assert(Equals(clear.ToolTip, SearchChips.ClearOneTip), "The ✕ says: " + SearchChips.ClearOneTip);
            Click(clear);
            Assert(vm.SearchText == "tax date:7d" && Chip("ChipFrom").IsChecked == false, "The ✕ clears only that chip");

            // The Date menu: six lines, the one in use ticked; Custom… writes two days, the last one included.
            ContextMenu? menu = null;
            MainWindow.ChipMenuShower = m => menu = m;
            MainWindow.ChipRangeAsker = (_, _, _) => (new DateTime(2026, 12, 1), new DateTime(2026, 12, 15));
            Click(Chip("ChipDate"));
            var lines = menu?.Items.OfType<MenuItem>().ToList() ?? new();
            Assert(lines.Select(l => l.Header as string).SequenceEqual(SearchChips.DateChoices.Select(c => c.Label)), "The Date menu: Any time · Today · Last 7 days · Last 30 days · This year · Custom…");
            Assert(lines.Count == 6 && lines.Count(l => l.IsChecked) == 1 && lines[2].IsChecked, "The choice in use has the tick");
            Pick(lines[1]);
            Assert(vm.SearchText == "tax date:today" && Words(Chip("ChipDate")) == "Today ✕", "Today changes the word where it stands");
            Click(Chip("ChipDate"));
            Pick(menu!.Items.OfType<MenuItem>().Last());
            Assert(vm.SearchText == "tax after:2026-12-01 before:2026-12-16" && Words(Chip("ChipDate")) == "1 – 15 Dec 2026 ✕", "Custom… writes after: and before:, the To day included");
            Click(Chip("ChipDate"));
            Pick(menu!.Items.OfType<MenuItem>().First());
            Assert(vm.SearchText == "tax" && Chip("ChipDate").IsChecked == false, "Any time takes the date out");

            // An account nobody has here: amber, and it says so.
            vm.SearchText = "account:nobody@nowhere.test";
            Assert(Chip("ChipAccount") is { IsChecked: true, Visibility: Visibility.Visible } && Equals(Chip("ChipAccount").ToolTip, SearchChips.NoAccountTip),
                "An account: word that names no account lights Account with: " + SearchChips.NoAccountTip);

            // Unread beside the folder name is lit by the word too, and a click takes the word out.
            vm.SearchText = "tax is:unread";
            var unreadChip = (ToggleButton)window.FindName("UnreadChip");
            Assert(unreadChip.IsChecked == true && !vm.UnreadOnly, "is:unread in the box lights Unread");
            Click(unreadChip);
            Assert(vm.SearchText == "tax" && unreadChip.IsChecked == false && !vm.UnreadOnly, "A click on Unread then takes the word out");
            Click(unreadChip);
            Assert(vm.UnreadOnly && unreadChip.IsChecked == true && vm.SearchText == "tax", "With no word in the box Unread is its own switch, as before");
            Click(unreadChip);
            Assert(!vm.UnreadOnly && unreadChip.IsChecked == false, "and turns off again");

            Click((Button)window.FindName("ClearChipsLink"));
            Assert(vm.SearchText == "" && names.All(n => Chip(n).IsChecked == false), "Clear all empties the search box");

            // The From box: the sender of the open email first, then who fits; nobody twice.
            var people = new List<ContactSuggestion> { new("Anita Rao", "anita@northwind.example", true, 4), new("", "rahul@example.in", false, 1) };
            var first = ChipPersonBox.Lines("", "anita@northwind.example", _ => people);
            Assert(first.Count == 2 && first[0].Text == "anita@northwind.example" + SearchChips.OpenSender && first[1].Address == "rahul@example.in", "Before you type, the first line is the sender of the open email");
            Assert(ChipPersonBox.Lines("an", "anita@northwind.example", _ => people)[0].Text == "Anita Rao  ·  anita@northwind.example", "Once you type, the lines are the people who fit");
            Assert(ChipDateBox.Ordered(new DateTime(2026, 12, 15), new DateTime(2026, 12, 1)) == (new DateTime(2026, 12, 1), new DateTime(2026, 12, 15)), "Two days the wrong way round are swapped");
        }
        finally
        {
            (MainWindow.ChipRangeAsker, MainWindow.ChipMenuShower) = (asker, shower);
            vm.SearchText = before;
            vm.UnreadOnly = unread;
        }
    }

    /// <summary>The same feature without a window: where Magpie looks, what Save view… keeps, the setting.</summary>
    private static void CheckFilterChips(Window owner, MainViewModel vm, MailEngine engine)
    {
        var (before, unread, mode) = (vm.SearchText, vm.UnreadOnly, engine.Config.Appearance.FilterChips);
        SettingsWindow? settings = null;
        try
        {
            vm.UnreadOnly = false;
            vm.SearchText = "";
            var inboxNav = vm.Smart.First(n => n.Kind == NavKind.Inbox);
            var trashNav = vm.Smart.First(n => n is { Kind: NavKind.Role, Role: FolderRole.Trash });
            vm.NavigateCommand.Execute(inboxNav);
            Assert(vm.ChipsApply && vm.ChipScopeLine == "", "With an empty box there is no line about where Magpie looks");
            vm.SearchText = "tax";
            Assert(vm.ChipScopeLine == SearchChips.ScopeLine(SearchChips.Scope.Everywhere, ""), "A search from Inbox says: every folder except Trash and Spam");
            vm.NavigateCommand.Execute(trashNav);
            vm.SearchText = "tax";
            Assert(vm.ChipScopeLine == SearchChips.ScopeLine(SearchChips.Scope.Folder, trashNav.Label), "A search in another folder says: that folder only");
            vm.NavigateCommand.Execute(inboxNav);

            // Save view… keeps everything that is lit.
            vm.SearchText = "from:anita account:" + engine.Accounts[0].Email;
            vm.UnreadOnly = true;
            var keep = vm.ChipWordsToSave();
            Assert(keep.Words == "from:anita is:unread" && keep.AccountId == engine.Accounts[0].Id && !keep.InboxOnly,
                "Save view… keeps the words and Unread, puts the account in its own field and leaves Inbox folders only unticked after a search of every folder");
            vm.UnreadOnly = false;

            // An account: word that names nobody finds nothing; a real one does not empty the list by itself.
            vm.SearchText = "account:nobody@nowhere.test";
            vm.ReloadList();
            Assert(vm.Threads.Count == 0, "account: with an address that is no account here finds nothing");
            Assert(vm.ChipStates().Single(c => c.Kind == ChipKind.Account) is { Lit: true, Problem: true }, "and the chip says so");
            vm.SearchText = "account:" + engine.Accounts[0].Email;
            Assert(vm.ChipStates().Single(c => c.Kind == ChipKind.Account) is { Lit: true, Problem: false }, "An account: word with one of your addresses is a plain lit chip");

            // "Only while searching": no row until the box has the keyboard, holds words or a chip is lit.
            vm.SearchText = "";
            engine.Config.Appearance.FilterChips = FilterChipsMode.WhileSearching;
            Assert(!vm.ChipRowShown(false, false) && vm.ChipRowShown(true, false) && vm.ChipRowShown(false, true), "Only while searching hides the row until you search");
            vm.SearchText = "tax";
            Assert(vm.ChipRowShown(false, false), "and shows it while the box holds words");
            engine.Config.Appearance.FilterChips = FilterChipsMode.Always;
            vm.SearchText = "";
            Assert(vm.ChipRowShown(false, false), "Always shows the row");

            // Settings → General.
            settings = new SettingsWindow("General") { Owner = owner, ShowActivated = false };
            settings.Show();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowFilterChips") is Border && settings.FindName("FilterChipsBox") is ComboBox { Items.Count: 2 }, "Settings → General has Filter chips under the search box with two choices");
            Assert(svm.FilterChips == FilterChipsMode.Always && svm.FilterChipsName == SearchChips.SettingName, "It starts on Always");
            settings.Close();
            settings = null;
        }
        finally
        {
            settings?.Close();
            engine.Config.Appearance.FilterChips = mode;
            vm.SearchText = before;
            vm.UnreadOnly = unread;
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));
        }
    }
}
