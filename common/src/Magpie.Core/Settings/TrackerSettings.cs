namespace Magpie.Core.Settings;

/// <summary>Design TP1 (question 2): how an email says that trackers were blocked.</summary>
public enum TrackerNotice
{
    /// <summary>"On the email (a small chip)": a chip beside the email's date.</summary>
    Chip = 0,
    /// <summary>"As a bar above the email": one bar for the conversation, under the pictures bar.</summary>
    Bar = 1,
    /// <summary>"Do not show": only a line in the email's Details card.</summary>
    None = 2,
}

/// <summary>
/// Design TP1 (queue 68): Settings → General, under "Pictures from the internet". The sender list belongs to this PC:
/// it is in the settings file (so in the settings backup) and never in the accounts copy.
/// </summary>
public sealed class TrackerSettings
{
    /// <summary>The most senders <see cref="AllowedSenders"/> keeps; the newest stay.</summary>
    public const int MaxAllowedSenders = 500;

    /// <summary>"Block trackers". Off: everything is as before TP1 — nothing is looked for, no chip, no card.</summary>
    public bool Block { get; set; } = true;
    /// <summary>"Show blocked trackers".</summary>
    public TrackerNotice Notice { get; set; } = TrackerNotice.Chip;
    /// <summary>"Take tracking additions off links" (see <see cref="Mail.LinkCleaner"/>).</summary>
    public bool CleanLinks { get; set; }
    /// <summary>"In Spam, load nothing from the internet": pictures there show only after Load images.</summary>
    public bool HoldSpam { get; set; } = true;
    /// <summary>"Always allow trackers from …": addresses in small letters, the oldest first. A list of its own,
    /// apart from <see cref="AppSettings.TrustedImageSenders"/>.</summary>
    public List<string> AllowedSenders { get; set; } = new();

    public void Normalise()
    {
        if (!Enum.IsDefined(Notice)) Notice = TrackerNotice.Chip;
        AllowedSenders = SenderList.Tidy(AllowedSenders, MaxAllowedSenders);
    }

    /// <summary>Are this sender's trackers allowed for good.</summary>
    public bool Allows(string? address) => SenderList.Has(AllowedSenders, address);

    /// <summary>Adds a sender as the newest; past <see cref="MaxAllowedSenders"/> the oldest goes. False when the
    /// address is empty or already there.</summary>
    public bool Allow(string? address) => SenderList.Add(AllowedSenders, address, MaxAllowedSenders);

    /// <summary>Takes a sender off the list (Remove in the Manage… window, Undo of the toast). False when it was not there.</summary>
    public bool Remove(string? address) => SenderList.Remove(AllowedSenders, address);

    public TrackerSettings Clone() => new()
    {
        Block = Block, Notice = Notice, CleanLinks = CleanLinks, HoldSpam = HoldSpam, AllowedSenders = new(AllowedSenders ?? new()),
    };
}

/// <summary>
/// Design TP1 (row 23): the small jobs on a list of sender addresses, for both lists of the "Senders you have
/// allowed" window — <see cref="TrackerSettings.AllowedSenders"/> and <see cref="AppSettings.TrustedImageSenders"/>.
/// Letter case and spaces around an address never matter.
/// </summary>
public static class SenderList
{
    /// <summary>An address as the lists compare it: trimmed, in small letters ("" for nothing).</summary>
    public static string Key(string? address) => (address ?? "").Trim().ToLowerInvariant();

    public static bool Has(IEnumerable<string>? list, string? address)
    {
        var key = Key(address);
        return key.Length > 0 && list != null && list.Any(a => Key(a) == key);
    }

    /// <summary>Adds the address in small letters at the end (the newest). With <paramref name="max"/> above 0 the
    /// oldest go once the list is longer. False when the address is empty or already there.</summary>
    public static bool Add(List<string> list, string? address, int max = 0)
    {
        var key = Key(address);
        if (key.Length == 0 || Has(list, key)) return false;
        list.Add(key);
        if (max > 0 && list.Count > max) list.RemoveRange(0, list.Count - max);
        return true;
    }

    /// <summary>Removes every spelling of the address. False when it was not in the list.</summary>
    public static bool Remove(List<string>? list, string? address)
    {
        var key = Key(address);
        return key.Length > 0 && list != null && list.RemoveAll(a => Key(a) == key) > 0;
    }

    /// <summary>A list as it is kept: small letters, nothing empty, nobody twice, at most <paramref name="max"/>
    /// (0 = no limit) — the newest, which are the last, stay.</summary>
    public static List<string> Tidy(IEnumerable<string>? list, int max = 0)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var tidy = (list ?? Array.Empty<string>()).Select(Key).Where(a => a.Length > 0 && seen.Add(a)).ToList();
        if (max > 0 && tidy.Count > max) tidy.RemoveRange(0, tidy.Count - max);
        return tidy;
    }

    /// <summary>The list as a window shows it: sorted, whatever the letter case.</summary>
    public static IReadOnlyList<string> Sorted(IEnumerable<string>? list) =>
        (list ?? Array.Empty<string>()).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim())
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToList();
}
