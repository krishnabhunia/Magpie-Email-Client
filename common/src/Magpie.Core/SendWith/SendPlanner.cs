using Magpie.Core.Models;
using Magpie.Core.Mail;

namespace Magpie.Core.SendWith;

/// <summary>One archive to build for an email.</summary>
public sealed class PlannedArchive
{
    public required ArchivePlan Plan { get; init; }
    public required List<ArchiveEntry> Entries { get; init; }
    public long OriginalBytes => Entries.Sum(e => e.Length);
    public string FileName => ArchiveBuilder.SafeName(Plan.Name) + SendWithText.Extension(Plan.Format);
}

/// <summary>What one right-click turns into (SM1–SM4): files attached as they are, and archives to build.</summary>
public sealed class SendPlan
{
    public SendMode Mode { get; init; }
    public List<string> SeparateFiles { get; } = new();
    public List<PlannedArchive> Archives { get; } = new();
    public long OriginalBytes => SeparateFiles.Sum(SizeOf) + Archives.Sum(a => a.OriginalBytes);

    private static long SizeOf(string f) { try { return new FileInfo(f).Length; } catch { return 0; } }
}

/// <summary>The SM3 dialog's choices, also used for one-click menu items with the Settings defaults.</summary>
public sealed class SendChoices
{
    public bool Separate { get; set; }
    public ArchiveFormat Format { get; set; } = ArchiveFormat.Zip;
    public ArchiveLevel Level { get; set; } = ArchiveLevel.Normal;
    public bool EachSeparately { get; set; }
    public string Name { get; set; } = "";
    public bool KeepFolderStructure { get; set; } = true;
    public bool IncludeHidden { get; set; }
    public bool SkipSystemFiles { get; set; } = true;
    public string? Password { get; set; }
    public bool SplitWhenOverLimit { get; set; } = true;
    public long SplitBytes { get; set; }
    public string AccountId { get; set; } = "";
}

public static class SendPlanner
{
    /// <summary>Largest raw archive part that still fits the account's limit after email encoding (base64 ≈ +37%).</summary>
    public static long FittingPartBytes(Account? account, SendWithSettings s)
    {
        if (s.SplitMb > 0) return s.SplitMb * 1_000_000L;
        var limit = ComposeSafety.SuggestedOutgoingLimitBytes(account);
        return Math.Max(1_000_000L, (long)(limit * 0.72) - 200_000L);
    }

    /// <summary>Choices for a menu item, from Settings (SM5) and the clicked mode.</summary>
    public static SendChoices Defaults(SendRequest r, SendWithSettings s, Account? account, DateTime today) => new()
    {
        Separate = r.Mode == SendMode.Separate,
        Format = SendWithText.FormatOf(r.Mode) ?? s.DefaultFormat,
        Level = s.Level,
        EachSeparately = r.Mode == SendMode.ZipEach,
        Name = ArchiveBuilder.SuggestName(r.Paths, today),
        KeepFolderStructure = s.KeepFolderStructure,
        IncludeHidden = s.IncludeHidden,
        SkipSystemFiles = s.SkipSystemFiles,
        SplitWhenOverLimit = s.SplitWhenOverLimit,
        SplitBytes = FittingPartBytes(account, s),
        AccountId = account?.Id ?? "",
    };

    /// <summary>Collects the files (folders walked). The SM3 dialog passes one that remembers its answers.</summary>
    public delegate List<ArchiveEntry> Collector(IReadOnlyList<string> paths, bool keepStructure, bool includeHidden, bool skipSystem);

    public static SendPlan Build(IReadOnlyList<string> paths, SendChoices c, SendMode mode, Collector? collect = null)
    {
        collect ??= (p, k, h, s) => ArchiveBuilder.Collect(p, k, h, s);
        var plan = new SendPlan { Mode = mode };
        if (c.Separate)
        {
            // A folder's files are attached one by one (no folders in an email).
            plan.SeparateFiles.AddRange(collect(paths, false, c.IncludeHidden, c.SkipSystemFiles).Select(e => e.Source));
            return plan;
        }
        var split = c.SplitWhenOverLimit ? c.SplitBytes : 0;
        if (c.EachSeparately)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in paths)
            {
                var entries = collect(new[] { p }, c.KeepFolderStructure, c.IncludeHidden, c.SkipSystemFiles);
                if (entries.Count == 0) continue;
                var name = ArchiveBuilder.SuggestName(new[] { p }, DateTime.Today);
                var unique = name;
                for (var n = 2; !used.Add(unique); n++) unique = $"{name} ({n})";
                plan.Archives.Add(new PlannedArchive { Entries = entries, Plan = Plan(c, unique, split) });
            }
            return plan;
        }
        var all = collect(paths, c.KeepFolderStructure, c.IncludeHidden, c.SkipSystemFiles);
        if (all.Count > 0) plan.Archives.Add(new PlannedArchive { Entries = all, Plan = Plan(c, string.IsNullOrWhiteSpace(c.Name) ? ArchiveBuilder.SuggestName(paths, DateTime.Today) : c.Name, split) });
        return plan;
    }

    private static ArchivePlan Plan(SendChoices c, string name, long split) => new()
    {
        Format = c.Format,
        Level = c.Level,
        Name = name,
        KeepFolderStructure = c.KeepFolderStructure,
        IncludeHidden = c.IncludeHidden,
        SkipSystemFiles = c.SkipSystemFiles,
        Password = string.IsNullOrEmpty(c.Password) ? null : c.Password,
        SplitBytes = split,
    };

    /// <summary>About how many bytes the email will carry (before encoding): separate files as they are, archives estimated.</summary>
    public static long Estimate(SendPlan plan) =>
        plan.SeparateFiles.Sum(f => { try { return new FileInfo(f).Length; } catch { return 0L; } })
        + plan.Archives.Sum(a => ArchiveBuilder.Estimate(a.Entries, a.Plan.Format, a.Plan.Level));

    /// <summary>True when the email would go over the account's size guidance (SM3 opens by itself then).</summary>
    public static bool OverLimit(long rawBytes, Account? account) =>
        ComposeSafety.EstimatedEncodedBytes(new[] { rawBytes }) > ComposeSafety.SuggestedOutgoingLimitBytes(account);

    /// <summary>SM3's size panel, line by line.</summary>
    public static IReadOnlyList<(string Label, string Value)> SizeLines(SendPlan plan, SendChoices c, Account? account)
    {
        var lines = new List<(string, string)> { ("Original", HtmlRenderer.FormatSize(plan.OriginalBytes)) };
        var estimate = Estimate(plan);
        if (!c.Separate) lines.Add(($"After {SendWithText.FormatName(c.Format)} (about)", HtmlRenderer.FormatSize(estimate)));
        lines.Add(($"{AccountName(account)} limit", HtmlRenderer.FormatSize(ComposeSafety.SuggestedOutgoingLimitBytes(account))));
        return lines;
    }

    /// <summary>SM3: the warning under the size panel, or "" when it fits.</summary>
    public static string LimitAdvice(SendPlan plan, SendChoices c, Account? account)
    {
        var estimate = Estimate(plan);
        if (!OverLimit(estimate, account)) return "";
        if (c.Separate) return "Too big for one email. Choose one compressed file and split it into parts, or send fewer files.";
        if (!c.SplitWhenOverLimit) return "Over the limit — the server may refuse it. Tick \"Split into parts\" to send it in several emails.";
        var parts = plan.Archives.Sum(a => ArchiveBuilder.PartCount(ArchiveBuilder.Estimate(a.Entries, a.Plan.Format, a.Plan.Level), c.SplitBytes));
        var smaller = c.Format == ArchiveFormat.Zip ? $" — or try 7Z (about {HtmlRenderer.FormatSize(plan.Archives.Sum(a => ArchiveBuilder.Estimate(a.Entries, ArchiveFormat.SevenZip, a.Plan.Level)))})" : "";
        return $"Over the limit → split into about {parts} parts of {HtmlRenderer.FormatSize(c.SplitBytes)}, sent as {parts} emails{smaller}.";
    }

    private static string AccountName(Account? a) => a?.Kind switch
    {
        AccountKind.Gmail => "Gmail",
        AccountKind.Microsoft => "Outlook",
        _ => "Account",
    };
}
