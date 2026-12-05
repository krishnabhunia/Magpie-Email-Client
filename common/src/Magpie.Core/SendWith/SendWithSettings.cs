namespace Magpie.Core.SendWith;

/// <summary>Design SM1–SM5: what "Send with Magpie" (right-click in Explorer / Finder) does.</summary>
public enum SendMode
{
    /// <summary>Each file is its own attachment (a folder: every file inside it).</summary>
    Separate,
    Zip,
    SevenZip,
    Rar,
    TarGz,
    TarXz,
    /// <summary>One ZIP per selected file.</summary>
    ZipEach,
    /// <summary>"Compress with options…" — the SM3 dialog.</summary>
    Options,
}

public enum ArchiveFormat { Zip, SevenZip, Rar, TarGz, TarXz }

public enum ArchiveLevel { Store, Fast, Normal, Maximum }

/// <summary>Design SM5: Settings → Right-click menu.</summary>
public sealed class SendWithSettings
{
    public const int DefaultCleanAfterDays = 7;

    /// <summary>Show "Send with Magpie" in File Explorer (Windows) / Finder Quick Actions (Mac).</summary>
    public bool MenuEnabled { get; set; } = true;
    public ArchiveFormat DefaultFormat { get; set; } = ArchiveFormat.Zip;
    public ArchiveLevel Level { get; set; } = ArchiveLevel.Normal;
    /// <summary>Account id to send from; empty = the first account.</summary>
    public string SendFrom { get; set; } = "";
    /// <summary>Split size in MB; 0 = the account's limit minus 5 MB.</summary>
    public int SplitMb { get; set; }
    public bool KeepFolderStructure { get; set; } = true;
    public bool IncludeHidden { get; set; }
    /// <summary>Leave out .DS_Store, Thumbs.db, desktop.ini and __MACOSX.</summary>
    public bool SkipSystemFiles { get; set; } = true;
    /// <summary>At start, remove temporary archives no longer in use and older than <see cref="CleanAfterDays"/>.</summary>
    public bool CleanLeftovers { get; set; } = true;
    public int CleanAfterDays { get; set; } = DefaultCleanAfterDays;
    /// <summary>"Remember as default" in the options dialog sets this.</summary>
    public bool SplitWhenOverLimit { get; set; } = true;

    public void Normalise()
    {
        if (!Enum.IsDefined(DefaultFormat)) DefaultFormat = ArchiveFormat.Zip;
        if (!Enum.IsDefined(Level)) Level = ArchiveLevel.Normal;
        SendFrom ??= "";
        SplitMb = Math.Clamp(SplitMb, 0, 2000);
        CleanAfterDays = CleanAfterDays is < 1 or > 365 ? DefaultCleanAfterDays : CleanAfterDays;
    }

    public SendWithSettings Clone() => (SendWithSettings)MemberwiseClone();
}
