using System.Formats.Tar;
using System.IO.Compression;
using Magpie.Core;
using Magpie.Core.Models;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Core.SendWith;

namespace Magpie.Core.Tests;

/// <summary>Designs SM1–SM5: "Send with Magpie" from the Explorer / Finder right-click menu.</summary>
public class Release2300Tests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "magpie-sm-" + Guid.NewGuid().ToString("N"));

    public Release2300Tests() => Directory.CreateDirectory(_dir);

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private string MakeFile(string rel, string text)
    {
        var p = Path.Combine(_dir, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, text);
        return p;
    }

    // ── requests ──

    [Fact]
    public void Parses_the_explorer_command_line()
    {
        var r = SendRequests.Parse(new[] { "--send-with-magpie", "zip", @"C:\Reports\Q3.pdf" });
        Assert.NotNull(r);
        Assert.Equal(SendMode.Zip, r!.Mode);
        Assert.Equal(new[] { @"C:\Reports\Q3.pdf" }, r.Paths);
        Assert.Null(SendRequests.Parse(new[] { "--send-with-magpie", "nonsense", "a" }));
        Assert.Null(SendRequests.Parse(new[] { "--send-with-magpie", "zip" }));
        Assert.Null(SendRequests.Parse(new[] { "mailto:a@b.com" }));
        foreach (var m in Enum.GetValues<SendMode>()) Assert.Equal(m, SendRequests.ParseMode(SendRequests.Token(m)));
    }

    [Fact]
    public void Requests_written_close_together_become_one_email()
    {
        var folder = Path.Combine(_dir, "requests");
        var t = DateTimeOffset.Now;
        SendRequests.Write(folder, new SendRequest { Mode = SendMode.Zip, Paths = { "a" }, At = t });
        SendRequests.Write(folder, new SendRequest { Mode = SendMode.Zip, Paths = { "b" }, At = t.AddMilliseconds(400) });
        SendRequests.Write(folder, new SendRequest { Mode = SendMode.Zip, Paths = { "b", "c" }, At = t.AddMilliseconds(900) });
        SendRequests.Write(folder, new SendRequest { Mode = SendMode.Separate, Paths = { "d" }, At = t.AddMilliseconds(950) });
        SendRequests.Write(folder, new SendRequest { Mode = SendMode.Zip, Paths = { "e" }, At = t.AddSeconds(10) });
        var taken = SendRequests.TakeAll(folder);
        Assert.Equal(5, taken.Count);
        Assert.Empty(Directory.GetFiles(folder, "*.json"));
        var groups = SendRequests.Group(taken);
        Assert.Equal(3, groups.Count);
        Assert.Equal(new[] { "a", "b", "c" }, groups[0].Paths);
        Assert.Equal(SendMode.Separate, groups[1].Mode);
        Assert.Equal(new[] { "e" }, groups[2].Paths);
    }

    [Fact]
    public void Reads_the_mac_quick_action_file()
    {
        var folder = Path.Combine(_dir, "requests");
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "20261204180000000-1-2.txt"), new[] { "7z", "/Users/k/a.pdf", "/Users/k/Folder", "" });
        var r = Assert.Single(SendRequests.TakeAll(folder));
        Assert.Equal(SendMode.SevenZip, r.Mode);
        Assert.Equal(new[] { "/Users/k/a.pdf", "/Users/k/Folder" }, r.Paths);
        Assert.Empty(Directory.GetFiles(folder));
    }

    // ── collecting and naming ──

    [Fact]
    public void Collects_files_and_folders_without_system_or_hidden_files()
    {
        var a = MakeFile("Reports/Q3.pdf", "pdf");
        MakeFile("Invoices/jan/1.txt", "one");
        MakeFile("Invoices/feb/1.txt", "two");
        MakeFile("Invoices/.DS_Store", "x");
        MakeFile("Invoices/Thumbs.db", "x");
        MakeFile("Invoices/.hidden", "x");
        var entries = ArchiveBuilder.Collect(new[] { a, Path.Combine(_dir, "Invoices") });
        Assert.Equal(new[] { "Q3.pdf", "Invoices/feb/1.txt", "Invoices/jan/1.txt" }, entries.Select(e => e.Name).OrderBy(n => n.Length).ThenBy(n => n));
        var flat = ArchiveBuilder.Collect(new[] { Path.Combine(_dir, "Invoices") }, keepStructure: false);
        Assert.Equal(new[] { "1 (2).txt", "1.txt" }, flat.Select(e => e.Name).OrderBy(n => n));
        var hidden = ArchiveBuilder.Collect(new[] { Path.Combine(_dir, "Invoices") }, includeHidden: true, skipSystem: false);
        Assert.Contains(hidden, e => e.Name.EndsWith(".DS_Store"));
        Assert.Contains(hidden, e => e.Name.EndsWith(".hidden"));
    }

    [Fact]
    public void Suggests_a_safe_name()
    {
        var a = MakeFile("Reports/Q3-report.pdf", "x");
        var b = MakeFile("Reports/Board.pptx", "x");
        Assert.Equal("Q3-report", ArchiveBuilder.SuggestName(new[] { a }, new DateTime(2026, 12, 4)));
        Assert.Equal("Reports-2026-12-04", ArchiveBuilder.SuggestName(new[] { a, b }, new DateTime(2026, 12, 4)));
        Assert.Equal("Reports", ArchiveBuilder.SuggestName(new[] { Path.Combine(_dir, "Reports") + Path.DirectorySeparatorChar }, DateTime.Today));
        Assert.Equal("a_b_c", ArchiveBuilder.SafeName("a/b:c"));
        Assert.Equal("Files", ArchiveBuilder.SafeName("  ...  "));
    }

    // ── building ──

    [Fact]
    public async Task Builds_a_zip_that_keeps_the_folder_structure()
    {
        MakeFile("Pack/a.txt", new string('a', 5000));
        MakeFile("Pack/sub/b.txt", "bee");
        var entries = ArchiveBuilder.Collect(new[] { Path.Combine(_dir, "Pack") });
        var outDir = Path.Combine(_dir, "out");
        var progress = new List<double>();
        var result = await ArchiveBuilder.BuildAsync(entries, new ArchivePlan { Name = "Pack" }, outDir, new ArchiveTools(), new SyncProgress(progress.Add), default);
        var zip = Assert.Single(result.Files);
        Assert.EndsWith("Pack.zip", zip);
        using var z = ZipFile.OpenRead(zip);
        Assert.Equal(new[] { "Pack/a.txt", "Pack/sub/b.txt" }, z.Entries.Select(e => e.FullName).OrderBy(n => n));
        Assert.True(result.ResultBytes < result.OriginalBytes);
        Assert.Equal(1, progress.Last());
        Assert.True(File.Exists(Path.Combine(_dir, "Pack", "a.txt")));   // originals untouched
    }

    [Fact]
    public async Task Builds_a_tar_gz()
    {
        var a = MakeFile("x/one.txt", "one");
        var b = MakeFile("x/two.txt", "two");
        var entries = ArchiveBuilder.Collect(new[] { a, b });
        var result = await ArchiveBuilder.BuildAsync(entries, new ArchivePlan { Name = "x", Format = ArchiveFormat.TarGz }, Path.Combine(_dir, "o"), new ArchiveTools(), null, default);
        var file = Assert.Single(result.Files);
        Assert.EndsWith(".tar.gz", file);
        using var gz = new GZipStream(File.OpenRead(file), CompressionMode.Decompress);
        using var tar = new TarReader(gz);
        var names = new List<string>();
        while (tar.GetNextEntry() is { } e) names.Add(e.Name);
        Assert.Equal(new[] { "one.txt", "two.txt" }, names);
    }

    [Fact]
    public async Task Formats_without_their_tool_say_what_to_install()
    {
        var a = MakeFile("a.txt", "a");
        var entries = ArchiveBuilder.Collect(new[] { a });
        var none = new ArchiveTools();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => ArchiveBuilder.BuildAsync(entries, new ArchivePlan { Format = ArchiveFormat.Rar }, _dir, none, null, default));
        Assert.Contains("RAR", ex.Message);
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => ArchiveBuilder.BuildAsync(entries, new ArchivePlan { Format = ArchiveFormat.SevenZip }, _dir, none, null, default));
        Assert.Contains("7-Zip", ex.Message);
        ex = await Assert.ThrowsAsync<InvalidOperationException>(() => ArchiveBuilder.BuildAsync(entries, new ArchivePlan { Format = ArchiveFormat.TarGz, Password = "x" }, _dir, none, null, default));
        Assert.Contains("password", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(none.Has(ArchiveFormat.Zip, password: true));
        Assert.True(none.Has(ArchiveFormat.Zip));
        Assert.True(new ArchiveTools { SevenZip = "7z" }.Has(ArchiveFormat.Zip, password: true));
    }

    [Fact]
    public void Splits_into_numbered_parts_and_joins_back()
    {
        var bytes = Enumerable.Range(0, 2500).Select(i => (byte)(i % 251)).ToArray();
        var f = Path.Combine(_dir, "big.zip");
        File.WriteAllBytes(f, bytes);
        var parts = ArchiveBuilder.Split(f, 1000);
        Assert.Equal(new[] { "big.zip.001", "big.zip.002", "big.zip.003" }, parts.Select(Path.GetFileName));
        Assert.False(File.Exists(f));
        Assert.Equal(bytes, parts.SelectMany(File.ReadAllBytes).ToArray());
        Assert.Equal(3, ArchiveBuilder.PartCount(2500, 1000));
        Assert.Equal(1, ArchiveBuilder.PartCount(900, 1000));
        Assert.Equal(1, ArchiveBuilder.PartCount(900, 0));
    }

    [Fact]
    public void Tool_arguments_keep_the_password_and_level()
    {
        var plan = new ArchivePlan { Format = ArchiveFormat.Zip, Level = ArchiveLevel.Maximum };
        var a = ArchiveBuilder.SevenZipArgs(plan, "pw", "out.zip", "list.txt");
        Assert.Contains("-tzip", a);
        Assert.Contains("-mx=9", a);
        Assert.Contains("-ppw", a);
        Assert.Contains("-mem=AES256", a);
        Assert.Equal("@list.txt", a[^1]);
        var s = ArchiveBuilder.SevenZipArgs(new ArchivePlan { Format = ArchiveFormat.SevenZip }, "pw", "o.7z", "l");
        Assert.Contains("-mhe=on", s);
        var r = ArchiveBuilder.RarArgs(new ArchivePlan { Format = ArchiveFormat.Rar, Level = ArchiveLevel.Store }, "pw", "o.rar", "l");
        Assert.Contains("-m0", r);
        Assert.Contains("-hppw", r);
    }

    [Fact]
    public void Relative_paths_start_at_the_shared_folder()
    {
        var a = MakeFile("Top/Pack/a.txt", "a");
        var b = MakeFile("Top/c.txt", "c");
        var entries = ArchiveBuilder.Collect(new[] { Path.Combine(_dir, "Top", "Pack"), b });
        var (baseDir, rel) = ArchiveBuilder.Relative(entries);
        Assert.Equal(Path.Combine(_dir, "Top"), baseDir);
        Assert.Contains(Path.Combine("Pack", "a.txt"), rel);
        Assert.Contains("c.txt", rel);
        _ = a;
    }

    [Fact]
    public void Estimates_by_file_kind()
    {
        var entries = new[] { new ArchiveEntry("a", "a.txt", 1_000_000), new ArchiveEntry("b", "b.jpg", 1_000_000) };
        var zip = ArchiveBuilder.Estimate(entries, ArchiveFormat.Zip);
        var seven = ArchiveBuilder.Estimate(entries, ArchiveFormat.SevenZip);
        Assert.InRange(zip, 1_200_000, 1_350_000);
        Assert.True(seven < zip);
        Assert.True(ArchiveBuilder.Estimate(entries, ArchiveFormat.Zip, ArchiveLevel.Store) >= 2_000_000);
    }

    // ── temporary archives (SM4 / SM5) ──

    [Fact]
    public void Archive_is_deleted_after_its_email_is_sent()
    {
        var temp = new SendTemp(Path.Combine(_dir, "SendTemp"));
        var job = temp.NewJob();
        var zip = Path.Combine(job, "Pack.zip");
        File.WriteAllText(zip, "z");
        Assert.True(temp.Owns(zip));
        Assert.False(temp.Owns(Path.Combine(_dir, "Pack.zip")));
        temp.MarkQueued(new[] { zip, Path.Combine(_dir, "other.pdf") }, "id-1@x");
        Assert.Equal(0, temp.ReleaseSent("id-2@x"));
        Assert.True(File.Exists(zip));
        Assert.Equal(1, temp.ReleaseSent("id-1@x"));
        Assert.False(Directory.Exists(job));
    }

    [Fact]
    public void Each_part_goes_with_its_own_email()
    {
        var temp = new SendTemp(Path.Combine(_dir, "SendTemp"));
        var job = temp.NewJob();
        var p1 = Path.Combine(job, "a.zip.001");
        var p2 = Path.Combine(job, "a.zip.002");
        File.WriteAllText(p1, "1");
        File.WriteAllText(p2, "2");
        temp.MarkQueued(new[] { p1 }, "m1");
        temp.MarkQueued(new[] { p2 }, "m2");
        Assert.Equal(1, temp.ReleaseSent("m1"));
        Assert.False(File.Exists(p1));
        Assert.True(File.Exists(p2));
        Assert.Equal(1, temp.ReleaseSent("m2"));
        Assert.False(Directory.Exists(job));
    }

    [Fact]
    public void Discard_keeps_an_archive_a_queued_email_needs()
    {
        var temp = new SendTemp(Path.Combine(_dir, "SendTemp"));
        var job = temp.NewJob();
        var queued = Path.Combine(job, "q.zip");
        var loose = Path.Combine(job, "l.zip");
        File.WriteAllText(queued, "q");
        File.WriteAllText(loose, "l");
        temp.MarkQueued(new[] { queued }, "m1");
        Assert.Equal(1, temp.Discard(new[] { queued, loose }, id => id == "m1"));
        Assert.True(File.Exists(queued));
        Assert.False(File.Exists(loose));
        Assert.Equal(1, temp.Discard(new[] { queued }, _ => false));
        Assert.False(Directory.Exists(job));
    }

    [Fact]
    public void Sweep_removes_old_leftovers_but_not_what_waits_to_be_sent()
    {
        var temp = new SendTemp(Path.Combine(_dir, "SendTemp"));
        var now = DateTimeOffset.Now;
        var old = temp.NewJob(now.AddDays(-10));
        File.WriteAllText(Path.Combine(old, "old.zip"), "o");
        var waiting = temp.NewJob(now.AddDays(-10));
        File.WriteAllText(Path.Combine(waiting, "w.zip"), "w");
        temp.MarkQueued(new[] { Path.Combine(waiting, "w.zip") }, "m-wait");
        var fresh = temp.NewJob(now.AddDays(-1));
        File.WriteAllText(Path.Combine(fresh, "f.zip"), "f");
        Assert.Equal(1, temp.Sweep(id => id == "m-wait", TimeSpan.FromDays(7), now));
        Assert.False(Directory.Exists(old));
        Assert.True(Directory.Exists(waiting));
        Assert.True(Directory.Exists(fresh));
        Assert.Equal((2, 2L), temp.Usage());
        // Clean now: everything not waiting and not open in a compose window.
        Assert.Equal(0, temp.Sweep(id => id == "m-wait", TimeSpan.Zero, now, inUse: f => f == fresh));
        Assert.Equal(1, temp.Sweep(id => id == "m-wait", TimeSpan.Zero, now));
        Assert.True(Directory.Exists(waiting));
    }

    [Fact]
    public void Engine_releases_the_archive_once_the_server_accepts()
    {
        using var dir = new TempDir();
        using var engine = new MailEngine(new AppPaths(dir.Path), new FakeProtector());
        var account = new Account { Id = "sm", Email = "me@example.test", Enabled = false };
        engine.Config.Accounts.Add(account);
        var job = engine.SendTemp.NewJob();
        var zip = Path.Combine(job, "Pack.zip");
        File.WriteAllText(zip, "zip");
        var draft = new Draft { AccountId = account.Id, To = "a@example.com", Subject = "s", Html = "<p>x</p>", AttachmentPaths = { zip } };
        engine.QueueSend(draft, DateTimeOffset.Now.AddMinutes(10), null);
        var item = engine.OutboxSummary().Single();
        Assert.True(engine.OutboxWaiting(item.MessageId));
        Assert.Equal(0, engine.SweepSendTemp());
        Assert.Equal(1, engine.SendTemp.ReleaseSent(item.MessageId));
        Assert.False(File.Exists(zip));
    }

    // ── planning (SM3) ──

    [Fact]
    public void Planner_turns_a_click_into_attachments_and_archives()
    {
        var a = MakeFile("P/a.txt", "a");
        var b = MakeFile("P/b.txt", "b");
        var s = new SendWithSettings();
        var gmail = new Account { Kind = AccountKind.Gmail, Email = "k@gmail.com" };
        var req = new SendRequest { Mode = SendMode.ZipEach, Paths = { a, b } };
        var c = SendPlanner.Defaults(req, s, gmail, new DateTime(2026, 12, 4));
        Assert.True(c.EachSeparately);
        Assert.Equal(ArchiveFormat.Zip, c.Format);
        var plan = SendPlanner.Build(req.Paths, c, req.Mode);
        Assert.Equal(new[] { "a.zip", "b.zip" }, plan.Archives.Select(x => x.FileName));
        var sep = SendPlanner.Build(new[] { Path.Combine(_dir, "P") }, new SendChoices { Separate = true }, SendMode.Separate);
        Assert.Equal(2, sep.SeparateFiles.Count);
        Assert.Empty(sep.Archives);
        Assert.InRange(SendPlanner.FittingPartBytes(gmail, s), 17_000_000, 18_000_000);
        Assert.Equal(5_000_000, SendPlanner.FittingPartBytes(gmail, new SendWithSettings { SplitMb = 5 }));
        Assert.True(SendPlanner.OverLimit(30_000_000, gmail));
        Assert.False(SendPlanner.OverLimit(10_000_000, gmail));
        Assert.Equal("", SendPlanner.LimitAdvice(plan, c, gmail));
    }

    [Fact]
    public void Settings_block_loads_from_old_files_and_is_normalised()
    {
        var s = new AppSettings();
        Assert.NotNull(s.SendWithMagpie);
        Assert.True(s.SendWithMagpie.MenuEnabled);
        var w = new SendWithSettings { CleanAfterDays = 0, SplitMb = -3, DefaultFormat = (ArchiveFormat)99 };
        w.Normalise();
        Assert.Equal(SendWithSettings.DefaultCleanAfterDays, w.CleanAfterDays);
        Assert.Equal(0, w.SplitMb);
        Assert.Equal(ArchiveFormat.Zip, w.DefaultFormat);
        var old = System.Text.Json.JsonSerializer.Deserialize<AppSettings>("{\"SchemaVersion\":1}")!;
        Assert.NotNull(old.SendWithMagpie);
    }

    // ── menus (SM1 / SM2) ──

    [Fact]
    public void Explorer_menu_has_a_submenu_for_files_and_one_for_folders()
    {
        var keys = ExplorerMenu.Keys(@"C:\Apps\Magpie.exe", new ArchiveTools { SevenZip = "7z.exe" });
        var files = keys.Single(k => k.Path == ExplorerMenu.FilesKey);
        Assert.Contains(files.Values, v => v.Name == "MUIVerb" && (string)v.Value == "Send with Magpie");
        Assert.Contains(files.Values, v => v.Name == "SubCommands" && (string)v.Value == "");
        var commands = keys.Where(k => k.Path.StartsWith(ExplorerMenu.FilesKey + @"\shell\") && k.Path.EndsWith(@"\command")).ToList();
        Assert.Equal(ExplorerMenu.FileModes.Length, commands.Count);
        Assert.Contains(commands, k => (string)k.Values[0].Value == "\"C:\\Apps\\Magpie.exe\" --send-with-magpie zip \"%1\"");
        var rar = keys.First(k => k.Path.EndsWith("_rar"));
        Assert.Contains(rar.Values, v => v.Name == "MUIVerb" && ((string)v.Value).Contains("install WinRAR"));
        Assert.Contains(keys, k => k.Path == ExplorerMenu.FoldersKey);
        Assert.Contains(keys, k => k.Path.StartsWith(ExplorerMenu.FoldersKey) && k.Values.Any(v => (string?)(v.Value as string) == "Send folder as ZIP"));
    }

    [Fact]
    public void Mac_quick_actions_are_written_and_removed()
    {
        var services = Path.Combine(_dir, "Services");
        var requests = "/Users/k/Library/Application Support/Magpie/send-requests";
        Assert.Equal(MacQuickActions.Modes.Length, MacQuickActions.Sync(services, true, requests, "com.krishnabhunia.magpie"));
        Assert.Equal(0, MacQuickActions.Sync(services, true, requests, "com.krishnabhunia.magpie"));
        var zip = Path.Combine(services, MacQuickActions.BundleName(SendMode.Zip), "Contents");
        Assert.Contains("Send with Magpie — ZIP", File.ReadAllText(Path.Combine(zip, "Info.plist")));
        var doc = File.ReadAllText(Path.Combine(zip, "document.wflow"));
        Assert.Contains("echo zip", doc);
        Assert.Contains("open -b", doc);
        Assert.Contains("com.apple.Automator.servicesMenu", doc);
        Assert.Equal(MacQuickActions.Modes.Length, MacQuickActions.Sync(services, false, requests, "x"));
        Assert.Empty(Directory.GetDirectories(services));
    }

    [Fact]
    public void Words_match_the_designs()
    {
        Assert.Equal("Attach as separate files", SendWithText.FileItem(SendMode.Separate));
        Assert.Equal("Send folder as ZIP", SendWithText.FolderItem(SendMode.Zip));
        Assert.Equal("Temporary · deleted after send", SendWithText.TemporaryChip);
        Assert.Equal("Q3 pack (2 of 3)", SendWithText.PartSubject("Q3 pack", 2, 3));
        Assert.Equal("Q3 pack", SendWithText.PartSubject("Q3 pack", 1, 1));
        Assert.Equal("Sent. 2 temporary archives cleaned up.", SendWithText.Cleaned(2));
        Assert.StartsWith("Ready · ", SendWithText.Ready(1000, 500));
    }

    private sealed class SyncProgress(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }
}
