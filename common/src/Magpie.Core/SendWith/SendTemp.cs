using System.Text.Json;

namespace Magpie.Core.SendWith;

/// <summary>
/// Design SM4/SM5: the temporary archives of "Send with Magpie". Each right-click gets its own job folder under
/// <c>SendTemp</c> (in Magpie's local data folder, never next to the user's files). An archive is deleted when the
/// server has accepted the email carrying it; a failed send keeps it for Retry; Discard deletes it at once; anything
/// left over (crash, power cut, a draft never sent) goes at the next start once it is older than the chosen days and
/// no queued email needs it.
/// </summary>
public sealed class SendTemp
{
    public const string FolderName = "SendTemp";
    private const string JobFile = "job.json";
    private readonly object _gate = new();

    public string Root { get; }

    public SendTemp(string root) { Root = root; }

    public static SendTemp For(AppPaths paths) => new(Path.Combine(paths.LocalRoot, FolderName));

    private sealed class Job
    {
        public DateTimeOffset Created { get; set; }
        /// <summary>Archive file name (in the job folder) → Message-IDs of the queued emails carrying it.</summary>
        public Dictionary<string, List<string>> QueuedIn { get; set; } = new();
    }

    /// <summary>A new, empty job folder.</summary>
    public string NewJob(DateTimeOffset? now = null)
    {
        var at = now ?? DateTimeOffset.Now;
        var folder = Path.Combine(Root, $"{at:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}");
        Directory.CreateDirectory(folder);
        Save(folder, new Job { Created = at });
        return folder;
    }

    /// <summary>True when <paramref name="path"/> is one of these temporary archives.</summary>
    public bool Owns(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        try
        {
            var rel = Path.GetRelativePath(Path.GetFullPath(Root), Path.GetFullPath(path));
            return !rel.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(rel) && rel.Contains(Path.DirectorySeparatorChar);
        }
        catch { return false; }
    }

    private string? JobOf(string path)
    {
        if (!Owns(path)) return null;
        var rel = Path.GetRelativePath(Path.GetFullPath(Root), Path.GetFullPath(path));
        return Path.Combine(Root, rel.Split(Path.DirectorySeparatorChar)[0]);
    }

    /// <summary>The email (<paramref name="messageId"/>) carrying these attachments was queued: remember it per archive.</summary>
    public void MarkQueued(IEnumerable<string> attachmentPaths, string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return;
        lock (_gate)
        {
            foreach (var group in attachmentPaths.Where(Owns).GroupBy(p => JobOf(p)!, SendRequests.PathComparer))
            {
                var job = Load(group.Key);
                if (job == null) continue;
                foreach (var p in group)
                {
                    var name = Path.GetFileName(p);
                    if (!job.QueuedIn.TryGetValue(name, out var ids)) job.QueuedIn[name] = ids = new();
                    if (!ids.Contains(messageId)) ids.Add(messageId);
                }
                Save(group.Key, job);
            }
        }
    }

    /// <summary>
    /// The server accepted the email <paramref name="messageId"/>: delete the archives it carried (and their job folder
    /// once it holds no archive). Returns how many archives were removed.
    /// </summary>
    public int ReleaseSent(string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return 0;
        var removed = 0;
        lock (_gate)
        {
            foreach (var folder in Jobs())
            {
                var job = Load(folder);
                if (job == null) continue;
                var names = job.QueuedIn.Where(kv => kv.Value.Contains(messageId)).Select(kv => kv.Key).ToList();
                if (names.Count == 0) continue;
                foreach (var n in names)
                {
                    if (TryDelete(Path.Combine(folder, n))) removed++;
                    job.QueuedIn.Remove(n);
                }
                if (ArchivesIn(folder).Count == 0) DeleteFolder(folder);
                else Save(folder, job);
            }
        }
        if (removed > 0) Log.Info($"send with magpie: {removed} temporary archive(s) removed after sending");
        return removed;
    }

    /// <summary>The compose window was discarded: delete these archives now (never one a queued email still needs).</summary>
    public int Discard(IEnumerable<string> attachmentPaths, Func<string, bool>? messageWaiting = null)
    {
        var removed = 0;
        lock (_gate)
        {
            foreach (var group in attachmentPaths.Where(Owns).GroupBy(p => JobOf(p)!, SendRequests.PathComparer))
            {
                var job = Load(group.Key);
                foreach (var p in group)
                {
                    var name = Path.GetFileName(p);
                    if (job != null && job.QueuedIn.TryGetValue(name, out var ids) && ids.Any(id => messageWaiting?.Invoke(id) ?? true)) continue;
                    if (TryDelete(p)) removed++;
                    job?.QueuedIn.Remove(name);
                }
                if (ArchivesIn(group.Key).Count == 0) DeleteFolder(group.Key);
                else if (job != null) Save(group.Key, job);
            }
        }
        return removed;
    }

    /// <summary>
    /// Start-up clean-up (SM5 step 6): removes job folders older than <paramref name="olderThan"/> unless an email still
    /// waiting to be sent (<paramref name="messageWaiting"/>) carries one of their archives. <paramref name="olderThan"/>
    /// = zero is "Clean now": everything not waiting goes, except folders in <paramref name="inUse"/> (open compose windows).
    /// </summary>
    public int Sweep(Func<string, bool> messageWaiting, TimeSpan olderThan, DateTimeOffset now, Func<string, bool>? inUse = null)
    {
        var removed = 0;
        lock (_gate)
        {
            foreach (var folder in Jobs())
            {
                if (inUse?.Invoke(folder) == true) continue;
                var job = Load(folder);
                var created = job?.Created ?? new DateTimeOffset(Directory.GetCreationTimeUtc(folder), TimeSpan.Zero);
                if (now - created < olderThan) continue;
                if (job != null && job.QueuedIn.Values.Any(ids => ids.Any(messageWaiting))) continue;
                removed += ArchivesIn(folder).Count;
                DeleteFolder(folder);
            }
        }
        if (removed > 0) Log.Info($"send with magpie: {removed} leftover temporary archive(s) removed");
        return removed;
    }

    /// <summary>True when an archive inside <paramref name="jobFolder"/> is among <paramref name="paths"/>.</summary>
    public bool Holds(string jobFolder, IEnumerable<string> paths) =>
        paths.Any(p => JobOf(p) is { } j && SendRequests.PathComparer.Equals(Path.GetFullPath(j), Path.GetFullPath(jobFolder)));

    /// <summary>How many archives and bytes are waiting in the temp folder (Settings → Right-click menu).</summary>
    public (int Files, long Bytes) Usage()
    {
        var files = Jobs().SelectMany(ArchivesIn).ToList();
        return (files.Count, files.Sum(f => { try { return new FileInfo(f).Length; } catch { return 0L; } }));
    }

    public IReadOnlyList<string> Jobs() =>
        Directory.Exists(Root) ? Directory.GetDirectories(Root).OrderBy(d => d, StringComparer.Ordinal).ToList() : Array.Empty<string>();

    private static List<string> ArchivesIn(string folder)
    {
        try
        {
            return Directory.GetFiles(folder).Where(f => !string.Equals(Path.GetFileName(f), JobFile, StringComparison.OrdinalIgnoreCase)
                && !Path.GetFileName(f).StartsWith(".list-", StringComparison.Ordinal)).ToList();
        }
        catch { return new List<string>(); }
    }

    private static Job? Load(string folder)
    {
        try
        {
            var f = Path.Combine(folder, JobFile);
            return File.Exists(f) ? JsonSerializer.Deserialize<Job>(File.ReadAllText(f)) : null;
        }
        catch { return null; }
    }

    private static void Save(string folder, Job job)
    {
        try { File.WriteAllText(Path.Combine(folder, JobFile), JsonSerializer.Serialize(job)); }
        catch (Exception ex) { Log.Warn("send with magpie: job note: " + ex.Message); }
    }

    private static bool TryDelete(string f)
    {
        try { if (!File.Exists(f)) return false; File.Delete(f); return true; }
        catch (Exception ex) { Log.Warn("send with magpie: could not delete " + Path.GetFileName(f) + ": " + ex.Message); return false; }
    }

    private static void DeleteFolder(string folder)
    {
        try { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
        catch (Exception ex) { Log.Warn("send with magpie: could not delete " + folder + ": " + ex.Message); }
    }
}
