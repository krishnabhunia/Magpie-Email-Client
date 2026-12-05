using System.Text.Json;

namespace Magpie.Core.SendWith;

/// <summary>One right-click: a mode and the files / folders it was used on.</summary>
public sealed class SendRequest
{
    public SendMode Mode { get; set; }
    public List<string> Paths { get; set; } = new();
    public DateTimeOffset At { get; set; } = DateTimeOffset.Now;
}

/// <summary>
/// Design SM1/SM2: how a right-click reaches Magpie. Explorer starts <c>Magpie.exe --send-with-magpie zip "C:\a.pdf"</c>
/// once per selected file; the Mac Quick Action runs a script with all of them. Each start drops a small request file in
/// <c>send-requests</c> under Magpie's data folder (written before anything else, so nothing is lost while Magpie is still
/// starting), and the running Magpie collects the files that arrive close together into one email.
/// </summary>
public static class SendRequests
{
    public const string Argument = "--send-with-magpie";
    public const string FolderName = "send-requests";
    /// <summary>Explorer starts one process per selected file: files that arrive this close together are one email.</summary>
    public static readonly TimeSpan GatherWindow = TimeSpan.FromMilliseconds(1200);

    public static string Folder(AppPaths paths) => Path.Combine(paths.Root, FolderName);

    public static string Token(SendMode m) => m switch
    {
        SendMode.Separate => "separate",
        SendMode.Zip => "zip",
        SendMode.SevenZip => "7z",
        SendMode.Rar => "rar",
        SendMode.TarGz => "targz",
        SendMode.TarXz => "tarxz",
        SendMode.ZipEach => "zipeach",
        _ => "options",
    };

    public static SendMode? ParseMode(string? token) => (token ?? "").Trim().ToLowerInvariant() switch
    {
        "separate" => SendMode.Separate,
        "zip" => SendMode.Zip,
        "7z" or "sevenzip" => SendMode.SevenZip,
        "rar" => SendMode.Rar,
        "targz" or "tar.gz" => SendMode.TarGz,
        "tarxz" or "tar.xz" => SendMode.TarXz,
        "zipeach" => SendMode.ZipEach,
        "options" => SendMode.Options,
        _ => null,
    };

    /// <summary><c>--send-with-magpie &lt;mode&gt; path…</c> → the request, or null when the arguments aren't one.</summary>
    public static SendRequest? Parse(IReadOnlyList<string> args)
    {
        var i = -1;
        for (var k = 0; k < args.Count; k++) if (string.Equals(args[k], Argument, StringComparison.OrdinalIgnoreCase)) { i = k; break; }
        if (i < 0 || i + 1 >= args.Count) return null;
        if (ParseMode(args[i + 1]) is not { } mode) return null;
        var paths = args.Skip(i + 2).Where(a => !string.IsNullOrWhiteSpace(a) && !a.StartsWith("--", StringComparison.Ordinal))
            .Select(a => a.Trim().Trim('"')).Where(a => a.Length > 0).ToList();
        return paths.Count == 0 ? null : new SendRequest { Mode = mode, Paths = paths };
    }

    /// <summary>Writes a request file (atomic: written under a temporary name, then renamed).</summary>
    public static string Write(string folder, SendRequest request)
    {
        Directory.CreateDirectory(folder);
        var name = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
        var tmp = Path.Combine(folder, name + ".tmp");
        var final = Path.Combine(folder, name + ".json");
        File.WriteAllText(tmp, JsonSerializer.Serialize(request));
        File.Move(tmp, final);
        return final;
    }

    /// <summary>Reads and removes every finished request, oldest first. Broken files are removed and skipped.</summary>
    public static List<SendRequest> TakeAll(string folder)
    {
        var list = new List<SendRequest>();
        if (!Directory.Exists(folder)) return list;
        var files = Directory.GetFiles(folder, "*.json").Concat(Directory.GetFiles(folder, "*.txt"))
            .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal);
        foreach (var f in files)
        {
            try
            {
                var r = f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                    ? ParseText(File.ReadAllLines(f), new DateTimeOffset(File.GetLastWriteTimeUtc(f), TimeSpan.Zero))
                    : JsonSerializer.Deserialize<SendRequest>(File.ReadAllText(f));
                if (r != null && r.Paths is { Count: > 0 }) list.Add(r);
            }
            catch (Exception ex) { Log.Warn("send request skipped: " + ex.Message); }
            try { File.Delete(f); } catch { }
        }
        // A .tmp left by a crashed writer an hour ago will never finish.
        foreach (var f in Directory.GetFiles(folder, "*.tmp"))
            try { if (File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddHours(-1)) File.Delete(f); } catch { }
        return list;
    }

    /// <summary>The Mac Quick Action's file: the mode on the first line, then one path per line.</summary>
    public static SendRequest? ParseText(IReadOnlyList<string> lines, DateTimeOffset at)
    {
        if (lines.Count < 2 || ParseMode(lines[0]) is not { } mode) return null;
        var paths = lines.Skip(1).Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToList();
        return paths.Count == 0 ? null : new SendRequest { Mode = mode, Paths = paths, At = at };
    }

    /// <summary>
    /// Requests that arrived within <see cref="GatherWindow"/> of each other with the same mode become one email,
    /// paths in order and each only once. A gap or a different mode starts the next email.
    /// </summary>
    public static List<SendRequest> Group(IEnumerable<SendRequest> requests)
    {
        var groups = new List<SendRequest>();
        SendRequest? current = null;
        foreach (var r in requests.OrderBy(r => r.At))
        {
            if (current != null && current.Mode == r.Mode && r.At - current.At <= GatherWindow)
            {
                foreach (var p in r.Paths) if (!current.Paths.Contains(p, PathComparer)) current.Paths.Add(p);
                current.At = r.At;   // the window slides: 30 files over 3 seconds are still one email
                continue;
            }
            current = new SendRequest { Mode = r.Mode, At = r.At, Paths = r.Paths.Distinct(PathComparer).ToList() };
            groups.Add(current);
        }
        return groups;
    }

    public static StringComparer PathComparer => OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}
