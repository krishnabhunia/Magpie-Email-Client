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

        // The Update window (design UD1): only newer versions; All, New Release, Beta Updates.
        RunVersionWindow(owner, current, choices, older: false, window =>
        {
            var versions = (ListBox)window.FindName("ReleaseList");
            var select = (Button)window.FindName("SelectVersionButton");
            string[] Filters() => Enumerable.Range(0, 3).Select(i => (string)((ToggleButton)window.FindName("Filter" + i)).Content).ToArray();
            string Row(int i) => (string)versions.Items[i].GetType().GetProperty("Label")!.GetValue(versions.Items[i])!;

            Assert(window.Title == "Magpie · Update", "The Update window has its own title");
            Assert(Filters().SequenceEqual(["All   5", "New Release   2", "Beta Updates   3"]), "Update filters and counts: " + string.Join(", ", Filters()));
            Assert(versions.Items.Count == 5, "The Update window lists every newer version and nothing older");
            Assert(Enumerable.Range(0, versions.Items.Count).All(i => !Row(i).StartsWith("v11.", StringComparison.Ordinal) && !Row(i).StartsWith("v10.", StringComparison.Ordinal) && !Row(i).StartsWith("v9.", StringComparison.Ordinal)),
                "No older or current version is in the Update window");
            Assert(select.IsEnabled && select.Content.ToString() == "Update to v12.0.0", "The newest installable release is selected: " + select.Content);
            Assert(Row(1).Contains("Latest", StringComparison.Ordinal) && Row(1).StartsWith("v12.0.0 ·", StringComparison.Ordinal), "Only the newest release is marked Latest");
            Assert(Row(0).Contains("missing", StringComparison.OrdinalIgnoreCase), "A release without its file says so on its line");
            Capture(window, Path.Combine(output, theme + "-version-manager-newer.png"));

            window.SelectFilter(2);
            Assert(versions.Items.Count == 3 && select.Content.ToString() == "Update to v12.0.0-beta003",
                "Beta Updates: only betas, the newest installable one selected; got " + select.Content);
            versions.SelectedIndex = 0; // 12.0.0-beta004 is incompatible.
            Assert(!select.IsEnabled && ((TextBlock)window.FindName("CompatibilityMessage")).Text.Contains("cannot safely", StringComparison.OrdinalIgnoreCase),
                "An incompatible beta is listed with its reason and cannot be chosen");
            Capture(window, Path.Combine(output, theme + "-version-manager-beta.png"));
            window.SelectFilter(1);
            Assert(versions.Items.Count == 2 && select.Content.ToString() == "Update to v12.0.0", "New Release: only releases");
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, picked => Assert(picked.Selection?.Version.ToString() == "12.0.0" && !picked.IsRollback && !picked.IsBeta,
            "The Update window returns exactly the chosen newer release"));

        // The Downgrade window: only older versions; All Older Version, Old Beta Version, Old Release Version.
        RunVersionWindow(owner, current, choices, older: true, window =>
        {
            var versions = (ListBox)window.FindName("ReleaseList");
            var select = (Button)window.FindName("SelectVersionButton");
            string[] Filters() => Enumerable.Range(0, 3).Select(i => (string)((ToggleButton)window.FindName("Filter" + i)).Content).ToArray();

            Assert(window.Title == "Magpie · Downgrade", "The Downgrade window has its own title");
            Assert(Filters().SequenceEqual(["All Older Version   3", "Old Beta Version   1", "Old Release Version   2"]), "Downgrade filters and counts: " + string.Join(", ", Filters()));
            Assert(versions.Items.Count == 3, "The Downgrade window lists only older versions");
            Assert(select.IsEnabled && select.Content.ToString() == "Downgrade to v10.0.0", "The newest older release is selected: " + select.Content);
            versions.SelectedIndex = 2; // 9.0.0 cannot read the current schema.
            Assert(!select.IsEnabled && select.Content.ToString() == "Choose a version", "An incompatible downgrade cannot be chosen");
            window.SelectFilter(1);
            Assert(versions.Items.Count == 1 && select.Content.ToString() == "Downgrade to v11.0.0-beta.4", "Old Beta Version: only the older beta");
            window.SelectFilter(2);
            Assert(versions.Items.Count == 2 && select.Content.ToString() == "Downgrade to v10.0.0", "Old Release Version: only older releases");
            Capture(window, Path.Combine(output, theme + "-version-manager-rollback.png"));
            select.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, picked => Assert(picked.Selection?.Version.ToString() == "10.0.0" && picked.IsRollback && !picked.IsBeta,
            "Only the explicit action returns the exact selected older version"));

        // Nothing newer: the Update window says so and offers nothing.
        RunVersionWindow(owner, AppVersion.TryParse("13.0.0")!, choices, older: false, window =>
        {
            Assert(((TextBlock)window.FindName("EmptyMessage")).Text.Contains("up to date", StringComparison.Ordinal)
                   && !((Button)window.FindName("SelectVersionButton")).IsEnabled, "Up to date: the Update window is empty and offers nothing");
            Capture(window, Path.Combine(output, theme + "-version-manager-empty.png"));
            window.Close();
        }, picked => Assert(picked.Selection == null, "Closing the empty window chooses nothing"));
    }

    private static void RunVersionWindow(Window owner, AppVersion current, IReadOnlyList<VersionChoice> choices, bool older,
        Action<VersionHistoryWindow> steps, Action<VersionHistoryWindow> after)
    {
        var window = new VersionHistoryWindow(current, choices, older) { Owner = owner };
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
