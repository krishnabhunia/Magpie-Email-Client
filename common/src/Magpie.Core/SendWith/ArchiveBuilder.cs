using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace Magpie.Core.SendWith;

/// <summary>A file going into an archive: where it is and the name it gets inside.</summary>
public sealed record ArchiveEntry(string Source, string Name, long Length);

/// <summary>Design SM3: the choices for one archive.</summary>
public sealed class ArchivePlan
{
    public ArchiveFormat Format { get; set; } = ArchiveFormat.Zip;
    public ArchiveLevel Level { get; set; } = ArchiveLevel.Normal;
    /// <summary>File name without the extension.</summary>
    public string Name { get; set; } = "Files";
    public bool KeepFolderStructure { get; set; } = true;
    public bool IncludeHidden { get; set; }
    public bool SkipSystemFiles { get; set; } = true;
    public string? Password { get; set; }
    /// <summary>Split into parts of this many bytes when bigger; 0 = never.</summary>
    public long SplitBytes { get; set; }
}

public sealed class ArchiveResult
{
    /// <summary>The archive, or its parts (name.zip.001, .002, …) in order.</summary>
    public List<string> Files { get; } = new();
    public long OriginalBytes { get; init; }
    public long ResultBytes => Files.Sum(f => new FileInfo(f).Length);
}

/// <summary>Builds the archives of "Send with Magpie" (SM1–SM4). Originals are only read, never moved or changed.</summary>
public static class ArchiveBuilder
{
    private static readonly HashSet<string> SystemNames = new(StringComparer.OrdinalIgnoreCase)
        { ".DS_Store", "Thumbs.db", "desktop.ini", "ehthumbs.db", ".localized" };

    /// <summary>Already-compressed kinds: they hardly shrink.</summary>
    private static readonly HashSet<string> Packed = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".heic", ".mp4", ".mov", ".mkv", ".avi", ".mp3", ".m4a", ".aac", ".ogg",
        ".zip", ".7z", ".rar", ".gz", ".xz", ".bz2", ".tgz", ".docx", ".xlsx", ".pptx", ".odt", ".ods", ".pdf", ".apk", ".dmg",
    };

    private static readonly HashSet<string> Texty = new(StringComparer.OrdinalIgnoreCase)
        { ".txt", ".csv", ".log", ".json", ".xml", ".html", ".htm", ".md", ".sql", ".cs", ".py", ".js", ".css", ".tsv", ".eml", ".doc", ".xls", ".ppt", ".bmp", ".tif", ".tiff" };

    public static bool IsSystemFile(string name) => SystemNames.Contains(name) || name.StartsWith("._", StringComparison.Ordinal);

    private static bool IsHidden(FileSystemInfo fi) =>
        fi.Name.StartsWith('.') || (OperatingSystem.IsWindows() && fi.Attributes.HasFlag(FileAttributes.Hidden));

    /// <summary>
    /// Every file the selection stands for. A selected file keeps its name; a folder's files are named
    /// "Folder/sub/file" (or just "file" without the structure, numbered when two would clash).
    /// </summary>
    public static List<ArchiveEntry> Collect(IEnumerable<string> paths, bool keepStructure = true, bool includeHidden = false, bool skipSystem = true)
    {
        var list = new List<ArchiveEntry>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(FileInfo fi, string name)
        {
            if (skipSystem && IsSystemFile(fi.Name)) return;
            name = name.Replace('\\', '/');
            if (!used.Add(name)) name = Unique(name, used);
            list.Add(new ArchiveEntry(fi.FullName, name, fi.Length));
        }
        foreach (var raw in paths)
        {
            var p = raw.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (File.Exists(p)) { Add(new FileInfo(p), Path.GetFileName(p)); continue; }
            if (!Directory.Exists(p)) continue;
            var root = new DirectoryInfo(p);
            foreach (var fi in Walk(root, includeHidden, skipSystem))
            {
                var rel = Path.GetRelativePath(root.FullName, fi.FullName);
                Add(fi, keepStructure ? root.Name + "/" + rel : fi.Name);
            }
        }
        return list;
    }

    private static IEnumerable<FileInfo> Walk(DirectoryInfo dir, bool includeHidden, bool skipSystem)
    {
        var stack = new Stack<DirectoryInfo>();
        stack.Push(dir);
        while (stack.Count > 0)
        {
            var d = stack.Pop();
            FileSystemInfo[] items;
            try { items = d.GetFileSystemInfos(); }
            catch (Exception ex) { Log.Warn($"send with magpie: can't read {d.FullName}: {ex.Message}"); continue; }
            foreach (var item in items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (!includeHidden && IsHidden(item)) continue;
                if (item is DirectoryInfo sub)
                {
                    if (skipSystem && sub.Name == "__MACOSX") continue;
                    if (sub.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;   // never follow links out of the folder
                    stack.Push(sub);
                }
                else if (item is FileInfo f) yield return f;
            }
        }
    }

    private static string Unique(string name, HashSet<string> used)
    {
        var dir = name.Contains('/') ? name[..(name.LastIndexOf('/') + 1)] : "";
        var file = name[dir.Length..];
        var stem = Path.GetFileNameWithoutExtension(file);
        var ext = Path.GetExtension(file);
        for (var n = 2; ; n++)
        {
            var candidate = $"{dir}{stem} ({n}){ext}";
            if (used.Add(candidate)) return candidate;
        }
    }

    /// <summary>The archive's suggested name (SM3): one item → its name; several → their folder's name; then the date.</summary>
    public static string SuggestName(IReadOnlyList<string> paths, DateTime today)
    {
        string baseName;
        if (paths.Count == 1)
        {
            var p = paths[0].TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            baseName = Directory.Exists(p) ? Path.GetFileName(p) : Path.GetFileNameWithoutExtension(p);
        }
        else
        {
            var parent = paths.Select(p => Path.GetDirectoryName(p.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) ?? "")
                .Distinct(SendRequests.PathComparer).ToList();
            baseName = parent.Count == 1 && Path.GetFileName(parent[0]) is { Length: > 0 } folder ? folder : "Files";
            baseName += "-" + today.ToString("yyyy-MM-dd");
        }
        return SafeName(baseName);
    }

    /// <summary>A name that works as a file on Windows and Mac and as an attachment name.</summary>
    public static string SafeName(string? name)
    {
        var bad = new HashSet<char>(Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }));
        var s = new string((name ?? "").Select(c => bad.Contains(c) || char.IsControl(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
        if (s.Length > 120) s = s[..120].TrimEnd();
        return s.Length == 0 ? "Files" : s;
    }

    /// <summary>About how big the archive will be (SM3's size estimate). A guess from the file kinds, not a promise.</summary>
    public static long Estimate(IEnumerable<ArchiveEntry> entries, ArchiveFormat format, ArchiveLevel level = ArchiveLevel.Normal)
    {
        if (level == ArchiveLevel.Store) return entries.Sum(e => e.Length) + entries.Count() * 120L;
        double total = 0;
        foreach (var e in entries)
        {
            var ext = Path.GetExtension(e.Name);
            var ratio = Packed.Contains(ext) ? 0.97 : Texty.Contains(ext) ? 0.30 : 0.60;
            if (format is ArchiveFormat.SevenZip or ArchiveFormat.TarXz && !Packed.Contains(ext)) ratio *= 0.80;
            if (level == ArchiveLevel.Fast && !Packed.Contains(ext)) ratio *= 1.15;
            if (level == ArchiveLevel.Maximum && !Packed.Contains(ext)) ratio *= 0.92;
            total += Math.Min(1.0, ratio) * e.Length + 120;
        }
        return (long)total;
    }

    /// <summary>How many parts of <paramref name="partBytes"/> a file of <paramref name="bytes"/> needs.</summary>
    public static int PartCount(long bytes, long partBytes) => partBytes <= 0 || bytes <= partBytes ? 1 : (int)((bytes + partBytes - 1) / partBytes);

    /// <summary>
    /// Builds the archive in <paramref name="outFolder"/>. <paramref name="progress"/> gets 0–1, or -1 while a tool
    /// that doesn't report progress is working.
    /// </summary>
    public static async Task<ArchiveResult> BuildAsync(IReadOnlyList<ArchiveEntry> entries, ArchivePlan plan, string outFolder,
        ArchiveTools tools, IProgress<double>? progress, CancellationToken ct)
    {
        if (entries.Count == 0) throw new InvalidOperationException("There is nothing to compress: the files are empty, hidden or gone.");
        Directory.CreateDirectory(outFolder);
        var password = string.IsNullOrEmpty(plan.Password) ? null : plan.Password;
        if (password != null && !ArchiveTools.SupportsPassword(plan.Format))
            throw new InvalidOperationException(SendWithText.PasswordNeeds7Zip);
        if (!tools.Has(plan.Format, password != null)) throw new InvalidOperationException(SendWithText.ToolMissing(plan.Format));
        var target = Path.Combine(outFolder, SafeName(plan.Name) + SendWithText.Extension(plan.Format));
        if (File.Exists(target)) File.Delete(target);
        var total = Math.Max(1, entries.Sum(e => e.Length));
        switch (plan.Format)
        {
            case ArchiveFormat.Zip when password == null:
                await Task.Run(() => WriteZip(entries, target, plan.Level, total, progress, ct), ct);
                break;
            case ArchiveFormat.TarGz:
                await Task.Run(() => WriteTar(entries, target, gzip: true, plan.Level, total, progress, ct), ct);
                break;
            case ArchiveFormat.TarXz:
            {
                var tar = Path.Combine(outFolder, SafeName(plan.Name) + ".tar");
                await Task.Run(() => WriteTar(entries, tar, gzip: false, plan.Level, total, new Scaled(progress, 0, 0.5), ct), ct);
                try { await RunSevenZipAsync(tools.SevenZip!, outFolder, new[] { "a", "-txz", Mx(plan.Level), "-bsp1", "-y", target, tar }, new Scaled(progress, 0.5, 0.5), ct); }
                finally { TryDelete(tar); }
                break;
            }
            case ArchiveFormat.Rar:
                await RunWithListAsync(tools.Rar!, entries, outFolder, list => RarArgs(plan, password, target, list), progress, sevenZip: false, ct);
                break;
            default:   // 7Z, or ZIP with a password (AES-256 via 7-Zip)
                await RunWithListAsync(tools.SevenZip!, entries, outFolder, list => SevenZipArgs(plan, password, target, list), progress, sevenZip: true, ct);
                break;
        }
        if (!File.Exists(target)) throw new InvalidOperationException("The archive was not created.");
        progress?.Report(1);
        var result = new ArchiveResult { OriginalBytes = entries.Sum(e => e.Length) };
        if (plan.SplitBytes > 0 && new FileInfo(target).Length > plan.SplitBytes)
            result.Files.AddRange(await Task.Run(() => Split(target, plan.SplitBytes, ct), ct));
        else result.Files.Add(target);
        return result;
    }

    private static CompressionLevel ZipLevel(ArchiveLevel l) => l switch
    {
        ArchiveLevel.Store => CompressionLevel.NoCompression,
        ArchiveLevel.Fast => CompressionLevel.Fastest,
        ArchiveLevel.Maximum => CompressionLevel.SmallestSize,
        _ => CompressionLevel.Optimal,
    };

    private static string Mx(ArchiveLevel l) => l switch
    {
        ArchiveLevel.Store => "-mx=0",
        ArchiveLevel.Fast => "-mx=1",
        ArchiveLevel.Maximum => "-mx=9",
        _ => "-mx=5",
    };

    private static void WriteZip(IReadOnlyList<ArchiveEntry> entries, string target, ArchiveLevel level, long total, IProgress<double>? progress, CancellationToken ct)
    {
        long done = 0;
        var buffer = new byte[81920];
        using var fs = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);
        foreach (var e in entries)
        {
            ct.ThrowIfCancellationRequested();
            var entry = zip.CreateEntry(e.Name, ZipLevel(level));
            try { entry.LastWriteTime = File.GetLastWriteTime(e.Source); } catch { }
            using var input = new FileStream(e.Source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var output = entry.Open();
            int n;
            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                output.Write(buffer, 0, n);
                done += n;
                progress?.Report(Math.Min(0.99, (double)done / total));
            }
        }
    }

    private static void WriteTar(IReadOnlyList<ArchiveEntry> entries, string target, bool gzip, ArchiveLevel level, long total, IProgress<double>? progress, CancellationToken ct)
    {
        long done = 0;
        using var fs = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        using Stream outer = gzip ? new GZipStream(fs, ZipLevel(level)) : fs;
        using var tar = new TarWriter(outer, TarEntryFormat.Pax, leaveOpen: true);
        foreach (var e in entries)
        {
            ct.ThrowIfCancellationRequested();
            using var input = new FileStream(e.Source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var entry = new PaxTarEntry(TarEntryType.RegularFile, e.Name) { DataStream = input };
            try { entry.ModificationTime = File.GetLastWriteTimeUtc(e.Source); } catch { }
            tar.WriteEntry(entry);
            done += e.Length;
            progress?.Report(Math.Min(0.99, (double)done / total));
        }
    }

    /// <summary>The folder every entry's source sits under, and each entry's path relative to it.</summary>
    internal static (string Base, List<string> Relative) Relative(IReadOnlyList<ArchiveEntry> entries)
    {
        // An entry named "Folder/sub/a.txt" whose source is …\Folder\sub\a.txt has base …\ (the folder's parent).
        var bases = entries.Select(e =>
        {
            var depth = e.Name.Count(c => c == '/');
            var dir = Path.GetDirectoryName(e.Source) ?? "";
            for (var i = 0; i < depth; i++) dir = Path.GetDirectoryName(dir) ?? dir;
            return dir;
        }).Distinct(SendRequests.PathComparer).ToList();
        var common = bases[0];
        foreach (var b in bases.Skip(1))
            while (!IsUnder(b, common) && Path.GetDirectoryName(common) is { } up) common = up;
        return (common, entries.Select(e => Path.GetRelativePath(common, e.Source)).ToList());
    }

    private static bool IsUnder(string path, string folder)
    {
        var rel = Path.GetRelativePath(folder, path);
        return rel == "." || (!rel.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(rel));
    }

    internal static List<string> SevenZipArgs(ArchivePlan plan, string? password, string target, string listFile)
    {
        var a = new List<string> { "a", plan.Format == ArchiveFormat.Zip ? "-tzip" : "-t7z", Mx(plan.Level), "-bsp1", "-y", "-spd" };
        if (password != null)
        {
            a.Add("-p" + password);
            if (plan.Format == ArchiveFormat.Zip) a.Add("-mem=AES256");
            else a.Add("-mhe=on");   // 7Z: hide the file names too
        }
        a.Add(target);
        a.Add("@" + listFile);
        return a;
    }

    internal static List<string> RarArgs(ArchivePlan plan, string? password, string target, string listFile)
    {
        var m = plan.Level switch { ArchiveLevel.Store => "-m0", ArchiveLevel.Fast => "-m1", ArchiveLevel.Maximum => "-m5", _ => "-m3" };
        var a = new List<string> { "a", m, "-y", "-idq" };
        if (password != null) a.Add("-hp" + password);
        a.Add(target);
        a.Add("@" + listFile);
        return a;
    }

    private static async Task RunWithListAsync(string tool, IReadOnlyList<ArchiveEntry> entries, string outFolder,
        Func<string, List<string>> args, IProgress<double>? progress, bool sevenZip, CancellationToken ct)
    {
        var (baseDir, rel) = Relative(entries);
        var list = Path.Combine(outFolder, ".list-" + Guid.NewGuid().ToString("N") + ".txt");
        await File.WriteAllLinesAsync(list, rel, new System.Text.UTF8Encoding(false), ct);
        try
        {
            if (!sevenZip) progress?.Report(-1);
            await RunSevenZipAsync(tool, baseDir, args(list), sevenZip ? progress : null, ct);
        }
        finally { TryDelete(list); }
    }

    private static readonly Regex Percent = new(@"(\d{1,3})%", RegexOptions.Compiled);

    private static async Task RunSevenZipAsync(string tool, string workDir, IEnumerable<string> args, IProgress<double>? progress, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(tool)
        {
            WorkingDirectory = workDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Could not start " + Path.GetFileName(tool) + ".");
        using var reg = ct.Register(() => { try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { } });
        var err = p.StandardError.ReadToEndAsync(ct);
        var buf = new char[256];
        int n;
        while ((n = await p.StandardOutput.ReadAsync(buf.AsMemory(), ct)) > 0)
        {
            if (progress == null) continue;
            var m = Percent.Matches(new string(buf, 0, n));
            if (m.Count > 0 && int.TryParse(m[^1].Groups[1].Value, out var pc)) progress.Report(Math.Min(0.99, pc / 100.0));
        }
        await p.WaitForExitAsync(ct);
        ct.ThrowIfCancellationRequested();
        // 7-Zip: 1 = warning (a file couldn't be read but the archive is there); 2+ = error. rar: 0 ok, 1 warning.
        if (p.ExitCode > 1)
        {
            var message = (await err).Trim();
            throw new InvalidOperationException(Path.GetFileName(tool) + " could not create the archive" + (message.Length > 0 ? ": " + Last(message) : "."));
        }
        if (p.ExitCode == 1) Log.Warn("send with magpie: " + Path.GetFileName(tool) + " finished with a warning: " + Last((await err).Trim()));
    }

    private static string Last(string text) => text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length > 0) ?? text;

    /// <summary>
    /// Cuts a file into name.ext.001, .002 … of <paramref name="partBytes"/> each (the format 7-Zip and WinRAR join
    /// again: open the .001). The whole file is removed afterwards.
    /// </summary>
    public static List<string> Split(string file, long partBytes, CancellationToken ct = default)
    {
        if (partBytes <= 0) throw new ArgumentOutOfRangeException(nameof(partBytes));
        var parts = new List<string>();
        var buffer = new byte[81920];
        using (var input = new FileStream(file, FileMode.Open, FileAccess.Read))
        {
            var index = 1;
            while (input.Position < input.Length)
            {
                ct.ThrowIfCancellationRequested();
                var part = $"{file}.{index:000}";
                using (var output = new FileStream(part, FileMode.Create, FileAccess.Write))
                {
                    long written = 0;
                    while (written < partBytes)
                    {
                        var n = input.Read(buffer, 0, (int)Math.Min(buffer.Length, partBytes - written));
                        if (n <= 0) break;
                        output.Write(buffer, 0, n);
                        written += n;
                    }
                }
                parts.Add(part);
                index++;
            }
        }
        File.Delete(file);
        return parts;
    }

    private static void TryDelete(string f) { try { if (File.Exists(f)) File.Delete(f); } catch { } }

    private sealed class Scaled(IProgress<double>? inner, double start, double span) : IProgress<double>
    {
        public void Report(double value) => inner?.Report(value < 0 ? -1 : start + value * span);
    }
}
