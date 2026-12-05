namespace Magpie.Core.SendWith;

/// <summary>
/// Design SM3/SM5: the outside tools some formats need. ZIP and TAR.GZ are built in. 7Z, TAR.XZ and a password need
/// 7-Zip (bundled with Magpie when the build carried it, else an installed copy); RAR needs WinRAR / RARLAB rar,
/// which can't be bundled because of its licence.
/// </summary>
public sealed class ArchiveTools
{
    public string? SevenZip { get; init; }
    public string? Rar { get; init; }

    /// <summary>Where each tool was found, for Settings → Right-click menu ("bundled", a path, or "not found").</summary>
    public bool SevenZipBundled { get; init; }

    public bool Has(ArchiveFormat f, bool password = false) => f switch
    {
        ArchiveFormat.Zip => !password || SevenZip != null,
        ArchiveFormat.TarGz => !password,
        ArchiveFormat.SevenZip or ArchiveFormat.TarXz => SevenZip != null,
        ArchiveFormat.Rar => Rar != null,
        _ => false,
    };

    public static bool SupportsPassword(ArchiveFormat f) => f is ArchiveFormat.Zip or ArchiveFormat.SevenZip or ArchiveFormat.Rar;

    public static ArchiveTools Find(string? bundled7Zip = null) => Find(bundled7Zip, Environment.GetEnvironmentVariable("PATH") ?? "", File.Exists);

    internal static ArchiveTools Find(string? bundled7Zip, string pathVariable, Func<string, bool> exists)
    {
        var bundled = !string.IsNullOrEmpty(bundled7Zip) && exists(bundled7Zip);
        var seven = bundled ? bundled7Zip : FirstExisting(SevenZipCandidates(pathVariable), exists);
        var rar = FirstExisting(RarCandidates(pathVariable), exists);
        return new ArchiveTools { SevenZip = seven, Rar = rar, SevenZipBundled = bundled };
    }

    private static string? FirstExisting(IEnumerable<string> paths, Func<string, bool> exists) =>
        paths.FirstOrDefault(p => { try { return exists(p); } catch { return false; } });

    private static IEnumerable<string> OnPath(string pathVariable, params string[] names)
    {
        foreach (var dir in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var n in names) yield return Path.Combine(dir.Trim(), n);
    }

    internal static IEnumerable<string> SevenZipCandidates(string pathVariable)
    {
        if (OperatingSystem.IsWindows())
        {
            foreach (var root in ProgramFolders()) yield return Path.Combine(root, "7-Zip", "7z.exe");
            foreach (var p in OnPath(pathVariable, "7z.exe", "7za.exe", "7zz.exe")) yield return p;
        }
        else
        {
            foreach (var d in new[] { "/opt/homebrew/bin", "/usr/local/bin", "/usr/bin" })
                foreach (var n in new[] { "7zz", "7z", "7za" }) yield return Path.Combine(d, n);
            foreach (var p in OnPath(pathVariable, "7zz", "7z", "7za")) yield return p;
        }
    }

    internal static IEnumerable<string> RarCandidates(string pathVariable)
    {
        if (OperatingSystem.IsWindows())
        {
            foreach (var root in ProgramFolders()) yield return Path.Combine(root, "WinRAR", "Rar.exe");
            foreach (var p in OnPath(pathVariable, "Rar.exe", "rar.exe")) yield return p;
        }
        else
        {
            foreach (var d in new[] { "/opt/homebrew/bin", "/usr/local/bin", "/usr/bin" }) yield return Path.Combine(d, "rar");
            foreach (var p in OnPath(pathVariable, "rar")) yield return p;
        }
    }

    private static IEnumerable<string> ProgramFolders() => new[]
        {
            Environment.GetEnvironmentVariable("ProgramW6432"),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        }.Where(s => !string.IsNullOrEmpty(s)).Distinct(StringComparer.OrdinalIgnoreCase)!;

    /// <summary>One line per tool for Settings (SM5).</summary>
    public IReadOnlyList<(string Name, string Status, bool Ok)> StatusLines() => new List<(string, string, bool)>
    {
        ("ZIP", "built in", true),
        ("TAR.GZ", "built in", true),
        ("7-Zip (7Z, TAR.XZ, passwords)", SevenZip == null ? "not found — install 7-Zip" : SevenZipBundled ? "included with Magpie" : "found: " + SevenZip, SevenZip != null),
        ("RAR", Rar == null ? (OperatingSystem.IsMacOS() ? "not found — install rar (brew install rar)" : "not found — install WinRAR") : "found: " + Rar, Rar != null),
    };
}
