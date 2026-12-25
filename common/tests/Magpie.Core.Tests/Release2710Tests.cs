using Magpie.Core.Updates;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 27.1.0 — the Update or downgrade window gets the "On this PC" mark and a confirm screen (design VP1 revision 2,
/// options A + A, approved by Krishna on 25 Dec 2026; queue item 90). The mark stands at the end of a line and is not
/// a third tag. The confirm screen stands where a question was asked before: a beta and every downgrade.
/// </summary>
public sealed class Release2710Tests
{
    private static AppVersion V(string version) => AppVersion.TryParse(version)!;

    private static VersionChoice Choice(string version, bool available = true, bool compatible = true)
    {
        var parsed = V(version);
        var prefix = $"https://github.com/{UpdateClient.Repo}/releases/download/v{version}/";
        var release = new ReleaseInfo
        {
            Version = parsed, Tag = "v" + version,
            Published = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero),
            ExeUrl = available ? prefix + "Magpie.exe" : "", ShaUrl = available ? prefix + "Magpie.exe.sha256" : "",
        };
        return new VersionChoice(release, parsed.IsPrerelease, new CompatibilityResult(compatible, compatible ? "Compatible." : "Cannot read the mail database."));
    }

    private static readonly VersionChoice[] Catalogue =
    [
        Choice("27.2.0-beta002"), Choice("27.1.0"), Choice("27.0.1", compatible: false), Choice("27.0.1-beta001"),
        Choice("27.0.0"), Choice("26.2.0"), Choice("26.1.0-beta004"), Choice("26.0.1"), Choice("25.0.1", available: false),
    ];

    private static readonly AppVersion Current = V("27.0.0");
    private static VersionChoice Pick(string version) => Catalogue.Single(c => c.Release.Version.ToString() == version);

    // ───────────── the "On this PC" mark ─────────────

    [Fact]
    public void The_mark_is_plain_words_and_never_one_of_the_tags()
    {
        Assert.Equal("On this PC", VersionPicker.OnThisPc);
        string[] tags = [VersionWindows.NewTag, VersionWindows.CurrentTag, VersionWindows.OldTag, VersionWindows.ChannelTag(false), VersionWindows.ChannelTag(true)];
        Assert.DoesNotContain(VersionPicker.OnThisPc, tags);
        // The words of a line still start with its two tags; the mark comes last.
        var line = VersionWindows.Line(Pick("26.2.0"), older: true, latest: false);
        Assert.Equal("Old · v26.2.0 · Release", line);
        Assert.Equal("Old · v26.2.0 · Release · On this PC", VersionPicker.Spoken(line, onThisPc: true));
        Assert.Equal(line, VersionPicker.Spoken(line, onThisPc: false));
    }

    [Fact]
    public void Pointing_at_the_mark_says_the_copy_is_checked_before_it_is_used()
    {
        Assert.Equal("A copy of v26.2.0 is saved on this PC. Magpie checks it against the published file first; it downloads only if the copy no longer matches.",
            VersionPicker.OnThisPcTip(V("26.2.0")));
    }

    [Fact]
    public void Only_a_version_that_is_kept_and_can_be_installed_gets_the_mark()
    {
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "26.2.0", "26.1.0-beta004", "27.0.1", "25.0.1" };
        Assert.True(VersionPicker.ShowsMark(Pick("26.2.0"), kept));
        Assert.True(VersionPicker.ShowsMark(Pick("26.1.0-beta004"), kept));
        Assert.False(VersionPicker.ShowsMark(Pick("26.0.1"), kept));           // not kept
        Assert.False(VersionPicker.ShowsMark(Pick("27.0.1"), kept));           // kept, but this copy cannot install it
        Assert.False(VersionPicker.ShowsMark(Pick("25.0.1"), kept));           // kept, but the release has no file to check it against
        Assert.False(VersionPicker.ShowsMark(Pick("26.2.0"), kept: null));     // nothing known about this PC
        Assert.False(VersionPicker.ShowsMark(Pick("26.2.0"), new HashSet<string>()));
    }

    // ───────────── when the confirm screen is shown ─────────────

    [Fact]
    public void The_confirm_screen_is_shown_where_a_question_was_asked_before()
    {
        // Option A of choice 2: a beta and every downgrade. A release update still installs without a question.
        Assert.False(VersionPicker.Asks(Current, Pick("27.1.0"), older: false));
        Assert.True(VersionPicker.Asks(Current, Pick("27.2.0-beta002"), older: false));
        Assert.True(VersionPicker.Asks(Current, Pick("26.2.0"), older: true));
        Assert.True(VersionPicker.Asks(Current, Pick("26.1.0-beta004"), older: true));
        foreach (var choice in Catalogue.Where(c => c.Release.Version.CompareTo(Current) != 0))
        {
            var older = choice.Release.Version.CompareTo(Current) < 0;
            Assert.Equal(VersionWindows.Question(Current, choice, older) is not null, VersionPicker.Asks(Current, choice, older));
        }
    }

    [Fact]
    public void The_title_and_the_heading_name_the_direction_and_the_exact_version()
    {
        Assert.Equal("Magpie · Downgrade", VersionPicker.Title(older: true));
        Assert.Equal("Magpie · Update", VersionPicker.Title(older: false));
        Assert.Equal("Downgrade Magpie to v26.2.0?", VersionPicker.Heading(Pick("26.2.0"), older: true));
        Assert.Equal("Downgrade Magpie to v26.1.0-beta004?", VersionPicker.Heading(Pick("26.1.0-beta004"), older: true));
        Assert.Equal("Install test version v27.2.0-beta002?", VersionPicker.Heading(Pick("27.2.0-beta002"), older: false));
        Assert.Equal("Update Magpie to v27.1.0?", VersionPicker.Heading(Pick("27.1.0"), older: false));
    }

    [Fact]
    public void The_main_button_reads_like_the_button_of_the_list()
    {
        Assert.Equal("Downgrade to v26.2.0", VersionPicker.Action(Pick("26.2.0"), older: true));
        Assert.Equal("Update to v27.2.0-beta002", VersionPicker.Action(Pick("27.2.0-beta002"), older: false));
        Assert.Equal(VersionWindows.Action(Pick("26.2.0"), older: true), VersionPicker.Action(Pick("26.2.0"), older: true));
        Assert.Equal("Pick a different version", VersionPicker.PickAgain);
        Assert.Equal("Cancel", VersionPicker.Cancel);
    }

    // ───────────── From → To ─────────────

    [Fact]
    public void Both_cards_carry_the_two_tags_of_the_list()
    {
        Assert.Equal(["Current", "Release"], VersionPicker.FromTags(Current));
        Assert.Equal(["Current", "Beta"], VersionPicker.FromTags(V("27.0.1-beta001")));
        Assert.Equal(["Old", "Release"], VersionPicker.ToTags(Pick("26.2.0"), older: true));
        Assert.Equal(["New", "Beta"], VersionPicker.ToTags(Pick("27.2.0-beta002"), older: false));
        Assert.Equal(["Old", "Beta"], VersionPicker.ToTags(Pick("26.1.0-beta004"), older: true));
        Assert.Equal("From", VersionPicker.FromLabel);
        Assert.Equal("To", VersionPicker.ToLabel);
    }

    [Fact]
    public void The_small_line_of_a_card_is_the_date_then_the_mark()
    {
        var published = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        var date = published.ToLocalTime().ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(date + " · On this PC", VersionPicker.CardLine(published, onThisPc: true));
        Assert.Equal(date, VersionPicker.CardLine(published, onThisPc: false));
        Assert.Equal("On this PC", VersionPicker.CardLine(null, onThisPc: true));
        Assert.Equal("", VersionPicker.CardLine(null, onThisPc: false));
        Assert.Equal(VersionWindows.Date(Pick("26.2.0")), VersionPicker.CardLine(Pick("26.2.0").Release.Published, onThisPc: false));
    }

    // ───────────── the amber note ─────────────

    [Fact]
    public void A_downgrade_says_what_goes_missing()
    {
        var note = VersionPicker.Note(Pick("26.2.0"), Catalogue, Current)!;
        Assert.Equal("You are going back to an older version.", note.Lead);
        Assert.Equal("Features added after v26.2.0 will be missing until you update again. Settings made only in newer versions may not carry back.", note.Rest);
        Assert.Equal(note.Lead + " " + note.Rest, note.ToString());
        // An older beta is a downgrade first.
        Assert.Equal("You are going back to an older version.", VersionPicker.Note(Pick("26.1.0-beta004"), Catalogue, Current)!.Lead);
    }

    [Fact]
    public void A_beta_that_passes_a_newer_release_says_which_release_it_skips()
    {
        Assert.Equal("27.1.0", VersionPicker.SkippedRelease(Pick("27.2.0-beta002"), Catalogue, Current)!.Version.ToString());
        var note = VersionPicker.Note(Pick("27.2.0-beta002"), Catalogue, Current)!;
        Assert.Equal("This skips the latest release, v27.1.0.", note.Lead);
        Assert.Equal("A test version can have faults. You can go back to a release from this window at any time.", note.Rest);
    }

    [Fact]
    public void A_release_this_copy_cannot_install_is_not_counted_as_skipped()
    {
        // 27.0.1 is newer than the current version and older than its beta's successor, but it is blocked.
        var without = Catalogue.Where(c => c.Release.Version.ToString() != "27.1.0").ToArray();
        Assert.Null(VersionPicker.SkippedRelease(Pick("27.2.0-beta002"), without, Current));
        // Nothing lies between the current version and this beta: the note has no first sentence.
        var note = VersionPicker.Note(Pick("27.0.1-beta001"), Catalogue, Current)!;
        Assert.Equal("", note.Lead);
        Assert.Equal("A test version can have faults. You can go back to a release from this window at any time.", note.ToString());
        // The current version itself and older releases are never "skipped".
        Assert.Null(VersionPicker.SkippedRelease(Pick("27.0.1-beta001"), Catalogue, Current));
        Assert.Null(VersionPicker.SkippedRelease(Pick("26.1.0-beta004"), Catalogue, Current));
        Assert.Null(VersionPicker.SkippedRelease(Pick("27.1.0"), Catalogue, Current));
    }

    [Fact]
    public void A_release_update_has_no_note()
    {
        Assert.Null(VersionPicker.Note(Pick("27.1.0"), Catalogue, Current));
    }

    // ───────────── what will happen ─────────────

    [Fact]
    public void The_steps_of_a_downgrade_follow_the_real_order_and_name_both_versions()
    {
        Assert.Equal("What will happen", VersionPicker.StepsHeading);
        Assert.Equal(
        [
            "Check that v26.2.0 works with your mail, settings and installation",
            "Download v26.2.0 from GitHub and check it against the published file (SHA-256)",
            "Save a recovery copy of v27.0.0 with your mail, drafts, settings and sign-ins",
            "Close Magpie, install exactly v26.2.0 and start it again",
            "Stay on v26.2.0: automatic checks pause until you choose “Resume updates”",
        ], VersionPicker.Steps(Current, Pick("26.2.0"), onThisPc: false));
    }

    [Fact]
    public void A_copy_saved_on_this_PC_changes_only_the_second_step()
    {
        var plain = VersionPicker.Steps(Current, Pick("26.2.0"), onThisPc: false);
        var kept = VersionPicker.Steps(Current, Pick("26.2.0"), onThisPc: true);
        Assert.Equal("Use the copy of v26.2.0 saved on this PC. It is checked against the published file (SHA-256) and downloaded only if it no longer matches", kept[1]);
        Assert.Equal(plain.Where((_, i) => i != 1), kept.Where((_, i) => i != 1));
    }

    [Fact]
    public void The_last_step_tells_the_truth_about_automatic_checks()
    {
        // Only a downgrade stays on its version and pauses the checks (the rule since 18.2.1).
        Assert.Equal(VersionPin.PinsAfterChange(Current, V("26.2.0")), VersionPicker.Steps(Current, Pick("26.2.0"), false)[4].StartsWith("Stay on v26.2.0", StringComparison.Ordinal));
        Assert.True(VersionPin.PinsAfterChange(Current, V("26.2.0")));
        // A newer version keeps the Auto update choice…
        Assert.False(VersionPin.PinsAfterChange(Current, V("27.2.0-beta002")));
        Assert.Equal("Your Auto update choice stays as it is", VersionPicker.Steps(Current, Pick("27.2.0-beta002"), false)[4]);
        // …unless an earlier downgrade paused the checks: moving forward ends that pause (VersionPin.PrepareForward).
        Assert.Equal("The pause from your earlier downgrade ends: automatic checks start again", VersionPicker.Steps(Current, Pick("27.2.0-beta002"), false, pinned: true)[4]);
        // A second downgrade while pinned stays pinned, on the new version.
        Assert.StartsWith("Stay on v26.0.1", VersionPicker.Steps(Current, Pick("26.0.1"), false, pinned: true)[4]);
        // The button the step names is the one the window shows while a version is pinned.
        Assert.Equal("Resume updates", VersionPicker.ResumeUpdates);
    }

    [Fact]
    public void Every_word_of_the_screen_is_plain_English()
    {
        var words = new List<string> { VersionPicker.OnThisPcTip(V("26.2.0")), VersionPicker.CheckingTitle(V("26.2.0")), VersionPicker.CheckingDetail, VersionPicker.CheckingHistory };
        foreach (var target in new[] { "26.2.0", "27.2.0-beta002", "27.0.1-beta001" })
        {
            words.Add(VersionPicker.Note(Pick(target), Catalogue, Current)!.ToString());
            foreach (var onThisPc in new[] { false, true })
            foreach (var pinned in new[] { false, true })
                words.AddRange(VersionPicker.Steps(Current, Pick(target), onThisPc, pinned));
        }
        string[] jargon = ["rollback", "roll back", "pin ", "pinned", "manifest", "snapshot", "asset", "executable", "stable", "prerelease", "cache"];
        foreach (var text in words)
        foreach (var word in jargon)
            Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Checking the saved copy of Magpie v26.2.0", VersionPicker.CheckingTitle(V("26.2.0")));
    }

    // ───────────── versions kept on this PC ─────────────

    private static AppPaths Profile(TempDir dir)
    {
        var paths = new AppPaths(dir.File("profile"));
        File.WriteAllText(paths.Settings, "{\"SchemaVersion\":1}");
        using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = paths.Database, Pooling = false }.ToString());
        c.Open();
        using var command = c.CreateCommand();
        command.CommandText = "CREATE TABLE drafts(text TEXT); PRAGMA user_version=11;";
        command.ExecuteNonQuery();
        return paths;
    }

    [Fact]
    public void Kept_versions_are_found_for_this_installation_type_only()
    {
        using var dir = new TempDir();
        var paths = Profile(dir);
        var exe = dir.File("Magpie.exe");
        File.WriteAllText(exe, "26.2.0 bytes");
        VersionBackup.Create(paths, V("26.2.0"), exe, default, UpdateInstallKinds.WindowsPerUser);
        File.WriteAllText(exe, "26.1.0 beta bytes");
        VersionBackup.Create(paths, V("26.1.0-beta004"), exe, default, UpdateInstallKinds.WindowsPortable);

        Assert.Equal(["26.2.0"], KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPerUser).ToArray());
        Assert.Equal(["26.1.0-beta004"], KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable).ToArray());
        Assert.Equal("26.2.0 bytes", File.ReadAllText(KeptVersions.Find(paths, V("26.2.0"), UpdateInstallKinds.WindowsPerUser)!));
        Assert.Null(KeptVersions.Find(paths, V("26.1.0-beta004"), UpdateInstallKinds.WindowsPerUser));
        Assert.Null(KeptVersions.Find(paths, V("26.1.0"), UpdateInstallKinds.WindowsPortable));   // a beta is not its release
        Assert.NotNull(KeptVersions.Find(paths, V("26.1.0-beta004"), UpdateInstallKinds.WindowsPortable));
        // The set answers whatever the letter case of a beta's name.
        Assert.Contains("26.1.0-BETA004", KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable));
    }

    [Fact]
    public void The_newest_copy_of_a_version_is_the_one_used()
    {
        using var dir = new TempDir();
        var paths = Profile(dir);
        var exe = dir.File("Magpie.exe");
        File.WriteAllText(exe, "first copy");
        var first = VersionBackup.Create(paths, V("26.2.0"), exe, default, UpdateInstallKinds.WindowsPortable);
        File.WriteAllText(exe, "second copy");
        var second = VersionBackup.Create(paths, V("26.2.0"), exe, default, UpdateInstallKinds.WindowsPortable);

        var found = KeptVersions.Find(paths, V("26.2.0"), UpdateInstallKinds.WindowsPortable)!;
        Assert.Contains(found, new[] { first.ApplicationPath, second.ApplicationPath });
        if (second.Created > first.Created) Assert.Equal(second.ApplicationPath, found);
        Assert.Single(KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable));
    }

    [Fact]
    public void The_mark_goes_when_the_saved_copy_is_deleted()
    {
        using var dir = new TempDir();
        var paths = Profile(dir);
        var exe = dir.File("Magpie.exe");
        File.WriteAllText(exe, "26.2.0 bytes");
        var snapshot = VersionBackup.Create(paths, V("26.2.0"), exe, default, UpdateInstallKinds.WindowsPortable);
        Assert.Contains("26.2.0", KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable));

        File.Delete(snapshot.ApplicationPath);

        Assert.Empty(KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable));
        Assert.Null(KeptVersions.Find(paths, V("26.2.0"), UpdateInstallKinds.WindowsPortable));
    }

    [Fact]
    public void An_unreadable_backup_record_leaves_nothing_kept_instead_of_failing()
    {
        using var dir = new TempDir();
        var paths = Profile(dir);
        var exe = dir.File("Magpie.exe");
        File.WriteAllText(exe, "app");
        var snapshot = VersionBackup.Create(paths, V("26.2.0"), exe, default, UpdateInstallKinds.WindowsPerUser);
        foreach (var json in Directory.GetFiles(snapshot.Folder, "*.json")) File.WriteAllText(json, "{ broken");

        Assert.Empty(KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPerUser));
        Assert.Null(KeptVersions.Find(paths, V("26.2.0"), UpdateInstallKinds.WindowsPerUser));
    }

    [Fact]
    public void A_profile_without_backups_has_nothing_on_this_PC()
    {
        using var dir = new TempDir();
        var paths = Profile(dir);
        Assert.Empty(KeptVersions.Versions(paths, UpdateInstallKinds.WindowsPortable));
        Assert.Null(KeptVersions.Find(paths, V("26.2.0"), UpdateInstallKinds.WindowsPortable));
    }

    [Fact]
    public void The_saved_copy_goes_where_the_checked_download_looks_and_never_replaces_a_file()
    {
        using var dir = new TempDir();
        var kept = dir.File("kept.exe");
        File.WriteAllText(kept, "kept bytes");
        var target = Path.Combine(dir.Path, "updates", "Magpie-26.2.0.exe");

        Assert.True(KeptVersions.Seed(kept, target));
        Assert.Equal("kept bytes", File.ReadAllText(target));
        Assert.Equal("kept bytes", File.ReadAllText(kept));               // the recovery copy itself is not touched
        Assert.Equal(["Magpie-26.2.0.exe"], Directory.GetFiles(Path.GetDirectoryName(target)!).Select(f => Path.GetFileName(f)!).ToArray());

        File.WriteAllText(target, "a download already here");
        Assert.False(KeptVersions.Seed(kept, target));
        Assert.Equal("a download already here", File.ReadAllText(target));
        Assert.False(KeptVersions.Seed(null, target));
        Assert.False(KeptVersions.Seed(dir.File("missing.exe"), dir.File("other.exe")));
        Assert.False(File.Exists(dir.File("other.exe")));
    }

    private static (UpdateClient Client, ReleaseInfo Release, Requests Seen, string Sha) Published(byte[] file)
    {
        var sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file)).ToLowerInvariant();
        var release = Pick("26.2.0").Release;
        var seen = new Requests(new()
        {
            [release.ShaUrl] = System.Text.Encoding.UTF8.GetBytes(sha + "  Magpie.exe"),
            [release.ExeUrl] = file,
        });
        return (new UpdateClient(new HttpClient(seen)), release, seen, sha);
    }

    [Fact]
    public async Task A_saved_copy_that_matches_the_published_file_is_used_without_a_download()
    {
        using var dir = new TempDir();
        var real = System.Text.Encoding.UTF8.GetBytes("the real 26.2.0");
        var (client, release, seen, sha) = Published(real);
        var folder = Path.Combine(dir.Path, "updates");
        var kept = dir.File("kept.exe");
        File.WriteAllBytes(kept, real);
        Assert.True(KeptVersions.Seed(kept, Path.Combine(folder, client.Asset.LocalFileFor(release.Version))));

        var (path, checkedSha) = await client.DownloadCheckedAsync(release, folder, null, CancellationToken.None);

        Assert.Equal(sha, checkedSha);
        Assert.Equal(real, File.ReadAllBytes(path));
        // Only the small checksum file was fetched: the application itself was not downloaded.
        Assert.Equal([release.ShaUrl], seen.Urls);
    }

    [Fact]
    public async Task A_saved_copy_that_no_longer_matches_is_replaced_by_the_download()
    {
        using var dir = new TempDir();
        var real = System.Text.Encoding.UTF8.GetBytes("the real 26.2.0");
        var (client, release, seen, sha) = Published(real);
        var folder = Path.Combine(dir.Path, "updates");
        var kept = dir.File("kept.exe");
        File.WriteAllText(kept, "a changed or damaged copy");
        Assert.True(KeptVersions.Seed(kept, Path.Combine(folder, client.Asset.LocalFileFor(release.Version))));

        var (path, checkedSha) = await client.DownloadCheckedAsync(release, folder, null, CancellationToken.None);

        Assert.Equal(sha, checkedSha);
        Assert.Equal(real, File.ReadAllBytes(path));
        Assert.Equal([release.ShaUrl, release.ExeUrl], seen.Urls);
    }

    private sealed class Requests(Dictionary<string, byte[]> files) : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var url = request.RequestUri!.ToString();
            lock (Urls) Urls.Add(url);
            return Task.FromResult(files.TryGetValue(url, out var bytes)
                ? new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(System.Net.HttpStatusCode.NotFound));
        }
    }
}
