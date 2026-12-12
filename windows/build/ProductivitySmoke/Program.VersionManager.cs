using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Magpie.App.Services;
using Magpie.Core.Updates;

namespace ProductivitySmoke;

internal static partial class Program
{
    private static void CheckVersionManager(Window owner, string output, string theme)
    {
        static VersionChoice Choice(string version, bool available = true, bool compatible = true)
        {
            var parsed = AppVersion.TryParse(version)!;
            var prefix = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/";
            var release = new ReleaseInfo
            {
                Version = parsed,
                Tag = "v" + version,
                Notes = "Release notes for " + version + ": preserves mail and drafts.",
                Published = new DateTimeOffset(2026, 10, 30, 12, 0, 0, TimeSpan.Zero),
                ExeUrl = available ? prefix + "Magpie.exe" : "",
                ShaUrl = available ? prefix + "Magpie.exe.sha256" : "",
            };
            return new VersionChoice(release, parsed.IsPrerelease,
                new CompatibilityResult(available && compatible, !available ? "The application or its checksum is missing."
                    : !compatible ? "This release cannot safely read the current mail database."
                    : "Compatible with your mail, settings and installation."));
        }

        // Supply the catalogue directly: these are the real WPF windows with no HTTP or installation side effects.
        VersionChoice[] choices =
        [
            Choice("12.0.0-beta002"), Choice("12.0.0-beta003"), Choice("12.0.0-beta004", compatible: false),
            Choice("12.0.0"), Choice("13.0.0", available: false),
            Choice("10.0.0"), Choice("11.0.0-beta.4"), Choice("9.0.0", compatible: false), Choice("11.0.0"),
        ];
        var current = AppVersion.TryParse("11.0.0")!;

        // One window for updating and downgrading (design UD2 revision 2, option B): the current version on top,
        // the newer versions first, the older ones below, and three filters for both parts.
        var opened = new List<string>();
        RunVersionWindow(owner, current, choices, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            var newerList = (StackPanel)window.FindName("NewerList");
            var olderList = (StackPanel)window.FindName("OlderList");
            string[] Filters() => Enumerable.Range(0, 3).Select(i => (string)((ToggleButton)window.FindName("Filter" + i)).Content).ToArray();
            string Words(StackPanel list, int i) => string.Concat(((TextBlock)((RadioButton)((DockPanel)((Border)list.Children[i]).Child).Children[2]).Content).Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
            double Top(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), window).Y;

            Assert(window.Title == "Magpie · Update or downgrade", "One window, with its own title: " + window.Title);
            Assert(Filters().SequenceEqual(["All   8", "Release   4", "Beta   4"]), "Three filters with their counts: " + string.Join(", ", Filters()));
            Assert(window.NewerShown.SequenceEqual(["13.0.0", "12.0.0", "12.0.0-beta004", "12.0.0-beta003", "12.0.0-beta002"]),
                "The first part lists every newer version, newest first: " + string.Join(", ", window.NewerShown));
            Assert(window.OlderShown.SequenceEqual(["11.0.0-beta.4", "10.0.0", "9.0.0"]),
                "The second part lists every older version: " + string.Join(", ", window.OlderShown));
            Assert(!window.NewerShown.Concat(window.OlderShown).Contains("11.0.0"), "The current version is not a choice");

            // The current version is labelled and stands above both parts.
            var card = (Border)window.FindName("CurrentCard");
            Assert(((TextBlock)window.FindName("CurrentBadge")).Text == "Current version"
                   && ((TextBlock)window.FindName("CurrentVersionText")).Text == "v11.0.0 · Release", "The current version is labelled");
            var newerHead = (Button)window.FindName("NewerHead");
            var olderHead = (Button)window.FindName("OlderHead");
            Assert(Top(card) < Top(newerHead) && Top(newerHead) < Top(olderHead), "Order: current version, newer versions, older versions");
            Assert(((TextBlock)window.FindName("NewerCount")).Text == "5 versions" && ((TextBlock)window.FindName("OlderCount")).Text == "3 versions",
                "Each heading shows how many versions it holds");

            // Smaller lines: 36 high (they were 48), the text size unchanged.
            var plain = (Border)newerList.Children[1];
            Assert(plain.ActualHeight >= 35.5 && plain.ActualHeight <= 40, "A version line is 36 high, it is " + plain.ActualHeight.ToString("0.#"));
            Assert(((TextBlock)((RadioButton)((DockPanel)plain.Child).Children[2]).Content).FontSize == 15, "The version text is still 15");

            Assert(select.IsEnabled && select.Content.ToString() == "Update to v12.0.0", "The newest installable release is selected: " + select.Content);
            Assert(Words(newerList, 1).StartsWith("v12.0.0 · Release · Latest", StringComparison.Ordinal), "Only the newest installable release is marked Latest: " + Words(newerList, 1));
            Assert(Words(newerList, 0).Contains("missing", StringComparison.OrdinalIgnoreCase), "A release without its file says so on its line");

            // Every line has its own "What's changed" link to that version's release notes; so has the current version.
            foreach (var version in window.NewerShown.Concat(window.OlderShown))
            {
                opened.Clear();
                Assert(window.OpenPage(version) && opened.Count == 1 && opened[0].StartsWith("https://github.com/", StringComparison.Ordinal)
                       && opened[0].EndsWith("/releases/tag/v" + version, StringComparison.Ordinal), "What's changed of " + version + " opens " + string.Join(", ", opened));
            }
            opened.Clear();
            window.OpenCurrentPage();
            Assert(opened.Count == 1 && opened[0].EndsWith("/releases/tag/v11.0.0", StringComparison.Ordinal), "What's in this version opens " + string.Join(", ", opened));
            Assert(select.Content.ToString() == "Update to v12.0.0", "Opening a link does not change the selected version");
            Capture(window, Path.Combine(output, theme + "-version-manager-newer.png"));

            // An older version: the same button becomes "Downgrade to".
            Assert(window.SelectVersion("10.0.0") && select.IsEnabled && select.Content.ToString() == "Downgrade to v10.0.0",
                "An older version turns the button into Downgrade: " + select.Content);
            Assert(((TextBlock)window.FindName("StatusMessage")).Text.StartsWith("Downgrading always asks first", StringComparison.Ordinal), "A downgrade says it always asks");
            Assert(window.SelectVersion("9.0.0") && !select.IsEnabled && select.Content.ToString() == "Choose a version"
                   && ((TextBlock)window.FindName("CompatibilityMessage")).Text.Contains("cannot safely", StringComparison.OrdinalIgnoreCase),
                "An incompatible downgrade is listed with its reason and cannot be chosen");
            window.SelectVersion("10.0.0");
            Capture(window, Path.Combine(output, theme + "-version-manager-rollback.png"));

            // The three filters work on both parts at once, and never hide the current version.
            window.SelectFilter(2);
            Assert(window.NewerShown.SequenceEqual(["12.0.0-beta004", "12.0.0-beta003", "12.0.0-beta002"]) && window.OlderShown.SequenceEqual(["11.0.0-beta.4"])
                   && select.Content.ToString() == "Update to v12.0.0-beta003", "Beta: only betas in both parts, the newest installable one selected; got " + select.Content);
            Assert(card.IsVisible, "A filter does not hide the current version");
            Capture(window, Path.Combine(output, theme + "-version-manager-beta.png"));
            window.SelectFilter(1);
            Assert(window.NewerShown.SequenceEqual(["13.0.0", "12.0.0"]) && window.OlderShown.SequenceEqual(["10.0.0", "9.0.0"])
                   && select.Content.ToString() == "Update to v12.0.0", "Release: only releases in both parts");
            window.SelectFilter(0);

            // A heading folds its part and opens it again.
            window.TogglePart(older: true);
            Assert(!olderList.IsVisible, "The older versions fold away");
            window.TogglePart(older: true);
            window.UpdateLayout();
            Assert(olderList.IsVisible, "The older versions open again");

            Assert(window.SelectVersion("12.0.0"), "The release can be chosen again");
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, picked => Assert(picked.Selection?.Version.ToString() == "12.0.0" && !picked.IsRollback && !picked.IsBeta,
            "The button returns exactly the chosen newer release"));

        // The same window returns an older version only when the user chose one.
        RunVersionWindow(owner, current, choices, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            Assert(window.SelectVersion("10.0.0") && select.Content.ToString() == "Downgrade to v10.0.0", "Downgrade to v10.0.0 is offered: " + select.Content);
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, picked => Assert(picked.Selection?.Version.ToString() == "10.0.0" && picked.IsRollback && !picked.IsBeta,
            "Only the explicit action returns the exact selected older version"));

        // Nothing newer: the first part says so, nothing is selected, and the older versions stay listed.
        RunVersionWindow(owner, AppVersion.TryParse("13.0.0")!, choices, opened, window =>
        {
            Assert(((TextBlock)window.FindName("NewerEmpty")).IsVisible && ((TextBlock)window.FindName("NewerEmpty")).Text.Contains("up to date", StringComparison.Ordinal)
                   && !((Button)window.FindName("SelectVersionButton")).IsEnabled && window.OlderShown.Count > 0,
                "Up to date: nothing newer, nothing selected, older versions still listed");
            Capture(window, Path.Combine(output, theme + "-version-manager-empty.png"));
            window.Close();
        }, picked => Assert(picked.Selection == null, "Closing the window chooses nothing"));
    }

    private static void RunVersionWindow(Window owner, AppVersion current, IReadOnlyList<VersionChoice> choices, List<string> opened,
        Action<VersionHistoryWindow> steps, Action<VersionHistoryWindow> after)
    {
        var window = new VersionHistoryWindow(current, choices) { Owner = owner, PageOpener = opened.Add };
        Exception? failure = null;
        window.Dispatcher.BeginInvoke(() =>
        {
            try { steps(window); }
            catch (Exception ex) { failure = ex; window.Close(); }
        }, DispatcherPriority.ApplicationIdle);
        window.ShowDialog();
        if (failure != null) throw failure;
        after(window);
    }
}
