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
        // Copies saved on this PC (design VP1 revision 2): two of them can be installed and get the mark; 9.0.0 cannot
        // be installed and 13.0.0 has no file on its release, so neither is marked although a copy is here.
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "12.0.0-beta002", "10.0.0", "9.0.0", "13.0.0" };

        // One window with ONE list (design UD2 revision 4, option B): newest first, the new versions on top, the
        // current version in its place (light yellow), the old versions below; two tags on every line; three filters.
        var opened = new List<string>();
        RunVersionWindow(owner, current, choices, kept, opened, window =>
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

            // "On this PC" is a mark at the end of the line, beside the date; it is not a third tag (design VP1 revision 2, option A).
            Assert(window.OnThisPcShown.SequenceEqual(["12.0.0-beta002", "10.0.0"]),
                "Only versions saved on this PC that can be installed have the mark: " + string.Join(", ", window.OnThisPcShown));
            foreach (var row in Rows())
            {
                var version = (string)row.Tag;
                var marked = window.OnThisPcShown.Contains(version);
                var words = Words(row);
                Assert(words.Contains("On this PC") == marked && (!marked || words[^1] == "On this PC"),
                    $"The line of {version} {(marked ? "ends with" : "has no")} On this PC; it reads {string.Join(" | ", words)}");
                Assert(VersionTags(row).Count == (words.Contains("Latest") ? 3 : 2) && !VersionTags(row).Contains("On this PC"),
                    $"The line of {version} keeps its two tags: {string.Join(", ", VersionTags(row))}");
            }
            var marked10 = Row("10.0.0");
            var mark = VersionMark(marked10)!;
            var markWords = VersionBlocks(mark).Single();
            var markDate = VersionBlocks(marked10).First();
            var markChannel = VersionBlocks(marked10).Single(t => t.Text == "Release");
            Assert(Left(mark) > Left(markChannel) + markChannel.ActualWidth && Left(mark) + mark.ActualWidth <= Left(markDate) + 0.5
                   && Math.Abs(Top(markWords) - Top(markDate)) < 3,
                $"The mark stands at the end of the line, just before the date: mark {Left(mark):0}–{Left(mark) + mark.ActualWidth:0}, date from {Left(markDate):0}");
            Assert(mark.ToolTip is string tip && tip == VersionPicker.OnThisPcTip(AppVersion.TryParse("10.0.0")!) && tip.Contains("checks it against the published file", StringComparison.Ordinal),
                "Pointing at the mark says the copy is checked first: " + mark.ToolTip);
            Assert(System.Windows.Automation.AutomationProperties.GetName(VersionPick(marked10)) == "Old · v10.0.0 · Release · On this PC",
                "A screen reader hears the mark after the two tags: " + System.Windows.Automation.AutomationProperties.GetName(VersionPick(marked10)));
            Assert(marked10.ActualHeight >= 35.5 && marked10.ActualHeight <= 40, "A line with the mark is still 36 high, it is " + marked10.ActualHeight.ToString("0.#"));
            Assert(VersionMark(Row("9.0.0")) == null && VersionMark(Row("13.0.0")) == null && VersionMark(CurrentLine()) == null,
                "A version that cannot be installed, and the current version, have no mark");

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
        }, picked => Assert(picked.Selection?.Version.ToString() == "12.0.0" && !picked.IsRollback && !picked.IsBeta
                            && picked.SelectedChoice?.Release.Version.ToString() == "12.0.0" && !picked.SelectedOnThisPc
                            && !VersionPicker.Asks(current, picked.SelectedChoice!, older: false),
            "The button returns exactly the chosen newer release, which installs without a question"));

        // The same window returns an older version only when the user chose one.
        VersionChoice? downgrade = null;
        IReadOnlyList<VersionChoice> listed = [];
        DateTimeOffset? currentPublished = null;
        RunVersionWindow(owner, current, choices, kept, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            Assert(window.SelectVersion("10.0.0") && select.Content.ToString() == "Downgrade to v10.0.0", "Downgrade to v10.0.0 is offered: " + select.Content);
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, picked =>
        {
            Assert(picked.Selection?.Version.ToString() == "10.0.0" && picked.IsRollback && !picked.IsBeta,
                "Only the explicit action returns the exact selected older version");
            Assert(picked.SelectedChoice?.Release.Version.ToString() == "10.0.0" && picked.SelectedOnThisPc && picked.Choices.Count == 8
                   && picked.CurrentPublished == new DateTimeOffset(2026, 10, 30, 12, 0, 0, TimeSpan.Zero),
                "The list hands the confirm screen the chosen line, its mark, every version and the current version's date");
            (downgrade, listed, currentPublished) = (picked.SelectedChoice, picked.Choices, picked.CurrentPublished);
        });

        // Without anything saved on this PC no line has the mark.
        RunVersionWindow(owner, current, choices, null, opened, window =>
        {
            Assert(window.OnThisPcShown.Count == 0 && ((StackPanel)window.FindName("VersionList")).Children.OfType<Border>().All(r => VersionMark(r) == null),
                "Nothing saved on this PC: no mark on any line");
            window.Close();
        }, picked => Assert(picked.Selection == null && picked.SelectedChoice == null && !picked.SelectedOnThisPc, "Closing the window chooses nothing"));

        CheckVersionConfirm(owner, output, theme, current, currentPublished, downgrade!, listed);

        // Nothing newer: the list says so above the current version, whose line is the selected one; the older versions stay.
        RunVersionWindow(owner, AppVersion.TryParse("13.0.0")!, choices, kept, opened, window =>
        {
            var select = (Button)window.FindName("SelectVersionButton");
            Assert(((TextBlock)window.FindName("NewerEmpty")).IsVisible && ((TextBlock)window.FindName("NewerEmpty")).Text.Contains("up to date", StringComparison.Ordinal)
                   && !select.IsEnabled && select.Content.ToString() == "Current version" && window.SelectedVersion == "13.0.0" && window.OlderShown.Count > 0,
                "Up to date: nothing newer, the current version selected, older versions still listed; the button reads " + select.Content);
            Capture(window, Path.Combine(output, theme + "-version-manager-empty.png"));
            window.Close();
        }, picked => Assert(picked.Selection == null, "Closing the window chooses nothing"));
    }

    /// <summary>
    /// The confirm screen (design VP1 revision 2): it stands where the Yes / No box stood, before a beta and before
    /// every downgrade. From → To, an amber note, the numbered steps, and three buttons.
    /// </summary>
    private static void CheckVersionConfirm(Window owner, string output, string theme, AppVersion current, DateTimeOffset? currentPublished,
        VersionChoice downgrade, IReadOnlyList<VersionChoice> listed)
    {
        static string[] Words(DependencyObject node) => VersionBlocks(node).Select(t => t.Text).ToArray();
        static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var when = VersionPicker.CardLine(new DateTimeOffset(2026, 10, 30, 12, 0, 0, TimeSpan.Zero), onThisPc: false);

        // A downgrade to a version saved on this PC; the way back to the list.
        Assert(VersionPicker.Asks(current, downgrade, older: true), "A downgrade always gets the confirm screen");
        RunConfirmWindow(owner, new VersionConfirmWindow(current, currentPublished, downgrade, listed, onThisPc: true, pinned: false), window =>
        {
            double Left(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), window).X;
            double Top(FrameworkElement e) => e.TranslatePoint(new Point(0, 0), window).Y;
            var from = (Border)window.FindName("ConfirmFrom");
            var to = (Border)window.FindName("ConfirmTo");
            var note = (TextBlock)window.FindName("ConfirmNote");
            var steps = (StackPanel)window.FindName("ConfirmSteps");
            var back = (Button)window.FindName("PickAgainButton");
            var go = (Button)window.FindName("ConfirmButton");
            var cancel = (Button)window.FindName("ConfirmCancel");

            Assert(window.Title == "Magpie · Downgrade" && ((TextBlock)window.FindName("ConfirmHeading")).Text == "Downgrade Magpie to v10.0.0?",
                "The screen asks about the exact version: " + ((TextBlock)window.FindName("ConfirmHeading")).Text);
            Assert(Words(from).SequenceEqual(["From", "v11.0.0", "Current", "Release", when]), "The From card: " + string.Join(" | ", Words(from)));
            Assert(Words(to).SequenceEqual(["To", "v10.0.0", "Old", "Release", when + " · On this PC"]), "The To card: " + string.Join(" | ", Words(to)));
            Assert(Left(from) < Left(to) && Math.Abs(Top(from) - Top(to)) < 1 && Math.Abs(from.ActualWidth - to.ActualWidth) < 1,
                $"From stands left of To, the same size: {Left(from):0} and {Left(to):0}");
            var yellow = ((SolidColorBrush)window.FindResource("Brush.Version.Current.Background")).Color;
            Assert(from.Background is SolidColorBrush fill && fill.Color == yellow && to.Background is SolidColorBrush plain && plain.Color != yellow,
                "The current version's card is light yellow like its line in the list; the other is not");
            Assert(to.BorderBrush is SolidColorBrush edge && edge.Color == ((SolidColorBrush)window.FindResource("Brush.Accent")).Color,
                "The chosen version's card has the accent outline");

            var noteWords = string.Concat(note.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
            var lead = note.Inlines.OfType<System.Windows.Documents.Run>().First();
            Assert(noteWords == "You are going back to an older version. Features added after v10.0.0 will be missing until you update again. "
                                + "Settings made only in newer versions may not carry back." && lead.Text == "You are going back to an older version."
                   && lead.FontWeight == FontWeights.Bold, "The amber note of a downgrade, its first words in bold: " + noteWords);
            Assert(Top(note) > Top(from) + from.ActualHeight && Top(steps) > Top(note) + note.ActualHeight, "Cards, then the note, then the steps");

            string[] expected =
            [
                "Check that v10.0.0 works with your mail, settings and installation",
                "Use the copy of v10.0.0 saved on this PC. It is checked against the published file (SHA-256) and downloaded only if it no longer matches",
                "Save a recovery copy of v11.0.0 with your mail, drafts, settings and sign-ins",
                "Close Magpie, install exactly v10.0.0 and start it again",
                "Stay on v10.0.0: automatic checks pause until you choose “Resume updates”",
            ];
            Assert(window.StepWords.SequenceEqual(expected), "What will happen: " + string.Join(" | ", window.StepWords));
            var lines = steps.Children.OfType<Grid>().ToArray();
            Assert(lines.Length == 5 && lines.Select((line, i) => Words(line).SequenceEqual([(i + 1).ToString(), expected[i]])).All(ok => ok)
                   && lines.Zip(lines.Skip(1), (above, below) => Top(above) + above.ActualHeight <= Top(below) + 0.5).All(ok => ok),
                "Five numbered steps, one under the other, none over the next");

            Assert(back.Content.ToString() == "Pick a different version" && go.Content.ToString() == "Downgrade to v10.0.0" && cancel.Content.ToString() == "Cancel",
                $"The three buttons: {back.Content}, {go.Content}, {cancel.Content}");
            Assert(Left(back) < 40 && Left(back) + back.ActualWidth < Left(go) && Left(go) + go.ActualWidth <= Left(cancel)
                   && Math.Abs(Top(back) - Top(go)) < 1 && Top(back) > Top(steps) + steps.ActualHeight,
                $"The way back at the left, the main button then Cancel at the right: {Left(back):0}, {Left(go):0}, {Left(cancel):0}");
            Assert(cancel.IsCancel && !go.IsDefault && !back.IsDefault, "Enter does not install; Esc cancels");
            var area = (FrameworkElement)window.Content;
            var corner = cancel.TranslatePoint(new Point(cancel.ActualWidth, cancel.ActualHeight), area);
            Assert(corner.X <= area.ActualWidth + 0.5 && corner.Y <= area.ActualHeight + 0.5 && Left(from) >= 0 && Top((TextBlock)window.FindName("ConfirmHeading")) >= 0,
                $"Everything fits in the window: the last button ends at {corner.X:0},{corner.Y:0} of {area.ActualWidth:0}×{area.ActualHeight:0}");
            Capture(window, Path.Combine(output, theme + "-version-confirm-downgrade.png"));
            Press(back);
        }, done => Assert(done.PickAgain && done.DialogResult != true, "Pick a different version closes the screen and asks for the list again"));

        // A test version that passes a newer release says which one it skips; here no copy is saved on this PC.
        VersionChoice Listed(string version, bool beta) => new(new ReleaseInfo
        {
            Version = AppVersion.TryParse(version)!, Tag = "v" + version, Published = new DateTimeOffset(2026, 10, 30, 12, 0, 0, TimeSpan.Zero),
            ExeUrl = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/Magpie.exe",
            ShaUrl = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/Magpie.exe.sha256",
        }, beta, new CompatibilityResult(true, "Compatible with your mail, settings and installation."));
        var beta = Listed("12.1.0-beta001", beta: true);
        IReadOnlyList<VersionChoice> withBeta = [.. listed, beta];
        Assert(VersionPicker.Asks(current, beta, older: false), "A test version gets the confirm screen");
        RunConfirmWindow(owner, new VersionConfirmWindow(current, currentPublished, beta, withBeta, onThisPc: false, pinned: false), window =>
        {
            var note = (TextBlock)window.FindName("ConfirmNote");
            var go = (Button)window.FindName("ConfirmButton");
            var noteWords = string.Concat(note.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
            Assert(window.Title == "Magpie · Update" && ((TextBlock)window.FindName("ConfirmHeading")).Text == "Install test version v12.1.0-beta001?",
                "A test version is called a test version: " + ((TextBlock)window.FindName("ConfirmHeading")).Text);
            Assert(Words((Border)window.FindName("ConfirmTo")).SequenceEqual(["To", "v12.1.0-beta001", "New", "Beta", when]),
                "The To card of a test version: " + string.Join(" | ", Words((Border)window.FindName("ConfirmTo"))));
            Assert(noteWords == "This skips the latest release, v12.0.0. A test version can have faults. You can go back to a release from this window at any time.",
                "The note names the release that is skipped: " + noteWords);
            Assert(window.StepWords.Count == 5 && window.StepWords[1] == "Download v12.1.0-beta001 from GitHub and check it against the published file (SHA-256)"
                   && window.StepWords[4] == "Your Auto update choice stays as it is", "The steps of an update: " + string.Join(" | ", window.StepWords));
            Assert(go.Content.ToString() == "Update to v12.1.0-beta001", "The main button: " + go.Content);
            Capture(window, Path.Combine(output, theme + "-version-confirm-beta.png"));
            Press(go);
        }, done => Assert(done.DialogResult == true && !done.PickAgain, "Only the main button confirms"));

        // A test version with no release between: the note has no first sentence. Cancel changes nothing.
        var near = listed.Single(c => c.Release.Version.ToString() == "12.0.0-beta003");
        RunConfirmWindow(owner, new VersionConfirmWindow(current, null, near, listed, onThisPc: false, pinned: true), window =>
        {
            var note = (TextBlock)window.FindName("ConfirmNote");
            var runs = note.Inlines.OfType<System.Windows.Documents.Run>().ToArray();
            Assert(runs.Length == 1 && runs[0].Text == "A test version can have faults. You can go back to a release from this window at any time.",
                "No release is skipped: the note starts with the test-version sentence: " + string.Concat(runs.Select(r => r.Text)));
            Assert(Words((Border)window.FindName("ConfirmFrom")).SequenceEqual(["From", "v11.0.0", "Current", "Release"]),
                "Without a date the From card has no empty line: " + string.Join(" | ", Words((Border)window.FindName("ConfirmFrom"))));
            Assert(window.StepWords[4] == "The pause from your earlier downgrade ends: automatic checks start again",
                "After an earlier downgrade, moving forward ends the pause: " + window.StepWords[4]);
            Press((Button)window.FindName("ConfirmCancel"));
        }, done => Assert(done.DialogResult != true && !done.PickAgain, "Cancel neither confirms nor goes back to the list"));
    }

    private static void RunConfirmWindow(Window owner, VersionConfirmWindow window, Action<VersionConfirmWindow> steps, Action<VersionConfirmWindow> after)
    {
        window.Owner = owner;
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

    /// <summary>The tags of a version line (the small outlined chips), left to right.</summary>
    private static List<string> VersionTags(DependencyObject node)
    {
        var found = new List<string>();
        void Walk(DependencyObject at, bool root)
        {
            if (!root && at is Border { Tag: string words, Child: TextBlock }) { found.Add(words); return; }
            foreach (var child in LogicalTreeHelper.GetChildren(at).OfType<DependencyObject>()) Walk(child, false);
        }
        Walk(node, true);
        return found;
    }

    /// <summary>The "On this PC" mark of a version line, or null when the line has none.</summary>
    private static StackPanel? VersionMark(DependencyObject node)
    {
        if (node is StackPanel { Tag: string words } mark && words == VersionPicker.OnThisPc) return mark;
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            if (VersionMark(child) is { } found) return found;
        return null;
    }

    /// <summary>The round selector of a version line.</summary>
    private static RadioButton VersionPick(DependencyObject node)
    {
        if (node is RadioButton pick) return pick;
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
        {
            try { return VersionPick(child); }
            catch (InvalidOperationException) { }
        }
        throw new InvalidOperationException("The line has no selector.");
    }

    /// <summary>Every text of a version line, in the order it was built.</summary>
    private static IEnumerable<TextBlock> VersionBlocks(DependencyObject node)
    {
        if (node is TextBlock text) { yield return text; yield break; }
        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            foreach (var found in VersionBlocks(child)) yield return found;
    }

    private static void RunVersionWindow(Window owner, AppVersion current, IReadOnlyList<VersionChoice> choices, IReadOnlySet<string>? kept,
        List<string> opened, Action<VersionHistoryWindow> steps, Action<VersionHistoryWindow> after)
    {
        var window = new VersionHistoryWindow(current, choices, kept) { Owner = owner, PageOpener = opened.Add };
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
