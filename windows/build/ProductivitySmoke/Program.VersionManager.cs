using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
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

        // One window with ONE list (design UD2 revision 4, option B): newest first, the new versions on top, the
        // current version in its place (light yellow), the old versions below; two tags on every line; three filters.
        var opened = new List<string>();
        RunVersionWindow(owner, current, choices, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            var changes = (Button)window.FindName("ChangesButton");
            var list = (StackPanel)window.FindName("VersionList");
            var scroll = (ScrollViewer)window.FindName("VersionScroll");
            var status = (TextBlock)window.FindName("StatusMessage");
            string[] Filters() => Enumerable.Range(0, 3).Select(i => (string)((ToggleButton)window.FindName("Filter" + i)).Content).ToArray();
            Border[] Rows() => list.Children.OfType<Border>().ToArray();
            Border Row(string version) => Rows().Single(r => (string)r.Tag == version);
            Border CurrentLine() => (Border)window.FindName("CurrentLine");
            double Top(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), window).Y;
            double Left(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), window).X;
            static Color Fill(Border row) => row.Background is SolidColorBrush brush ? brush.Color : Colors.Transparent;
            void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            // The words of a line, left to right as written: the date first (it is docked right), then tag, version, channel.
            string[] Words(Border row) => VersionBlocks(row).Select(t => t.Text).ToArray();

            Assert(window.Title == "Magpie · Update or downgrade", "One window, with its own title: " + window.Title);
            Assert(Filters().SequenceEqual(["All   8", "Release   4", "Beta   4"]), "Three filters with their counts: " + string.Join(", ", Filters()));
            string[] expected = ["13.0.0", "12.0.0", "12.0.0-beta004", "12.0.0-beta003", "12.0.0-beta002", "11.0.0", "11.0.0-beta.4", "10.0.0", "9.0.0"];
            Assert(window.Shown.SequenceEqual(expected), "One list, newest first, the current version in its place: " + string.Join(", ", window.Shown));
            Assert(Rows().Select(r => (string)r.Tag).SequenceEqual(expected) && list.Children.Count == expected.Length,
                "The list on screen holds exactly those lines in that order and nothing else: " + string.Join(", ", Rows().Select(r => (string)r.Tag)));
            Assert(Rows().Zip(Rows().Skip(1), (above, below) => Top(above) < Top(below)).All(ok => ok), "The lines stand one under the other, newest on top");
            Assert(window.NewerShown.SequenceEqual(["13.0.0", "12.0.0", "12.0.0-beta004", "12.0.0-beta003", "12.0.0-beta002"]),
                "Above the current version: every newer version: " + string.Join(", ", window.NewerShown));
            Assert(window.OlderShown.SequenceEqual(["11.0.0-beta.4", "10.0.0", "9.0.0"]),
                "Below the current version: every older version: " + string.Join(", ", window.OlderShown));
            Assert(window.FindName("NewerHead") == null && window.FindName("OlderHead") == null && window.FindName("CurrentCard") == null,
                "No headings, nothing folds, and no separate card for the current version");

            // Two tags on every line: New / Current / Old, then Release / Beta.
            foreach (var row in Rows())
            {
                var version = (string)row.Tag;
                var words = Words(row);
                var tag = version == "11.0.0" ? "Current" : window.NewerShown.Contains(version) ? "New" : "Old";
                var channel = version.Contains("beta", StringComparison.Ordinal) ? "Beta" : "Release";
                Assert(words.Length >= 4 && words[1] == tag && words[2] == "v" + version && words[3] == channel,
                    $"The line of {version} should read {tag}, v{version}, {channel}; it reads {string.Join(" | ", words)}");
            }
            Assert(Words(Row("12.0.0")).Contains("Latest") && Rows().Count(r => Words(r).Contains("Latest")) == 1, "Only the newest installable release is marked Latest");
            Assert(Words(Row("13.0.0")).Any(w => w.Contains("missing", StringComparison.OrdinalIgnoreCase)), "A release without its file says so on its line");

            // The current version's line is light yellow; no other line is.
            var yellow = ((SolidColorBrush)window.FindResource("Brush.Version.Current.Background")).Color;
            Assert(ReferenceEquals(CurrentLine(), Row("11.0.0")) && Fill(CurrentLine()) == yellow && yellow.R > yellow.B + 30 && yellow.G > yellow.B + 20,
                "The current version's line is light yellow: " + Fill(CurrentLine()));
            Assert(Rows().Count(r => Fill(r) == yellow) == 1, "Only the current version's line is yellow");

            // Small lines: 36 high, the text size unchanged.
            var plain = Row("12.0.0-beta003");
            Assert(plain.ActualHeight >= 35.5 && plain.ActualHeight <= 40, "A version line is 36 high, it is " + plain.ActualHeight.ToString("0.#"));
            Assert(VersionBlocks(plain).Single(t => t.Text == "v12.0.0-beta003").FontSize == 15, "The version text is still 15");

            Assert(select.IsEnabled && select.Content.ToString() == "Update to v12.0.0" && window.SelectedVersion == "12.0.0",
                "The newest installable release is selected: " + select.Content);

            // "What's changed" is one common button at the bottom left; it opens the notes of the selected line.
            Assert(changes.IsVisible && changes.Content.ToString() == "What's changed" && Rows().All(r => !Words(r).Contains("What's changed")),
                "What's changed is one button, not a link on every line");
            Assert(Left(changes) < 40 && Left(changes) < Left(select) && Top(changes) >= Top(scroll) + scroll.ActualHeight,
                $"What's changed stands at the bottom left: {Left(changes):0},{Top(changes):0}");
            foreach (var version in window.Shown)
            {
                opened.Clear();
                Assert(window.SelectVersion(version), version + " can be selected");
                Press(changes);
                Assert(changes.IsEnabled && window.SelectedVersion == version && ((TextBlock)window.FindName("ChangesVersion")).Text == "v" + version
                       && opened.Count == 1 && opened[0].StartsWith("https://github.com/", StringComparison.Ordinal)
                       && opened[0].EndsWith("/releases/tag/v" + version, StringComparison.Ordinal),
                    "With " + version + " selected, What's changed opens " + string.Join(", ", opened));
            }
            window.SelectVersion("12.0.0");
            Capture(window, Path.Combine(output, theme + "-version-manager-newer.png"));

            // The current version's line can be selected for its notes; the main button is then off and says so.
            Assert(window.SelectVersion("11.0.0") && !select.IsEnabled && select.Content.ToString() == "Current version" && changes.IsEnabled
                   && status.Text.StartsWith("This is the version you have now", StringComparison.Ordinal),
                "The current version's line turns the button off: " + select.Content);
            window.UpdateLayout();
            Assert(Fill(CurrentLine()) == yellow, "The current version's line stays yellow while it is selected");
            Capture(window, Path.Combine(output, theme + "-version-manager-current.png"));

            // An older version: the same button becomes "Downgrade to".
            Assert(window.SelectVersion("10.0.0") && select.IsEnabled && select.Content.ToString() == "Downgrade to v10.0.0",
                "An older version turns the button into Downgrade: " + select.Content);
            Assert(status.Text.StartsWith("Downgrading always asks first", StringComparison.Ordinal), "A downgrade says it always asks");
            Assert(window.SelectVersion("9.0.0") && !select.IsEnabled && select.Content.ToString() == "Not available" && changes.IsEnabled
                   && ((TextBlock)window.FindName("CompatibilityMessage")).Text.Contains("cannot safely", StringComparison.OrdinalIgnoreCase),
                "An incompatible downgrade is listed with its reason and cannot be installed: " + select.Content);
            window.SelectVersion("10.0.0");
            Capture(window, Path.Combine(output, theme + "-version-manager-rollback.png"));

            // The three filters work on the whole list, and the current version stays in its place.
            window.SelectFilter(2);
            Assert(window.Shown.SequenceEqual(["12.0.0-beta004", "12.0.0-beta003", "12.0.0-beta002", "11.0.0", "11.0.0-beta.4"])
                   && select.Content.ToString() == "Update to v12.0.0-beta003", "Beta: only betas around the current version, the newest installable one selected; got "
                                                                              + string.Join(", ", window.Shown) + " and " + select.Content);
            Capture(window, Path.Combine(output, theme + "-version-manager-beta.png"));
            window.SelectFilter(1);
            Assert(window.Shown.SequenceEqual(["13.0.0", "12.0.0", "11.0.0", "10.0.0", "9.0.0"]) && select.Content.ToString() == "Update to v12.0.0",
                "Release: only releases around the current version: " + string.Join(", ", window.Shown));
            window.SelectVersion("11.0.0");
            window.SelectFilter(0);
            Assert(window.SelectedVersion == "11.0.0" && window.Shown.Count == 9, "A filter does not move the selection off the current version");

            Assert(window.SelectVersion("12.0.0"), "The release can be chosen again");
            Press(select);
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

        // Nothing newer: the list says so above the current version, whose line is the selected one; the older versions stay.
        RunVersionWindow(owner, AppVersion.TryParse("13.0.0")!, choices, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            Assert(((TextBlock)window.FindName("NewerEmpty")).IsVisible && ((TextBlock)window.FindName("NewerEmpty")).Text.Contains("up to date", StringComparison.Ordinal)
                   && !select.IsEnabled && select.Content.ToString() == "Current version" && window.SelectedVersion == "13.0.0" && window.OlderShown.Count > 0,
                "Up to date: nothing newer, the current version selected, older versions still listed; the button reads " + select.Content);
            Capture(window, Path.Combine(output, theme + "-version-manager-empty.png"));
            window.Close();
        }, picked => Assert(picked.Selection == null, "Closing the window chooses nothing"));
    }

    /// <summary>Every text of a version line, in the order it was built.</summary>
    private static IEnumerable<TextBlock> VersionBlocks(DependencyObject node)
    {
        if (node is TextBlock text) { yield return text; yield break; }
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach (var found in VersionBlocks(child)) yield return found;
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
