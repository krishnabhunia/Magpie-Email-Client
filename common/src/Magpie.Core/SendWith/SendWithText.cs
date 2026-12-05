namespace Magpie.Core.SendWith;

/// <summary>Every word of "Send with Magpie" (designs SM1–SM5), shared by Windows and Mac.</summary>
public static class SendWithText
{
    public const string MenuTitle = "Send with Magpie";
    public const string FolderMenuTitle = "Send folder with Magpie";

    public static string FormatName(ArchiveFormat f) => f switch
    {
        ArchiveFormat.Zip => "ZIP",
        ArchiveFormat.SevenZip => "7Z",
        ArchiveFormat.Rar => "RAR",
        ArchiveFormat.TarGz => "TAR.GZ",
        _ => "TAR.XZ",
    };

    public static string Extension(ArchiveFormat f) => f switch
    {
        ArchiveFormat.Zip => ".zip",
        ArchiveFormat.SevenZip => ".7z",
        ArchiveFormat.Rar => ".rar",
        ArchiveFormat.TarGz => ".tar.gz",
        _ => ".tar.xz",
    };

    public static string LevelName(ArchiveLevel l) => l switch
    {
        ArchiveLevel.Store => "Store",
        ArchiveLevel.Fast => "Fast",
        ArchiveLevel.Maximum => "Maximum",
        _ => "Normal",
    };

    /// <summary>Menu item words for files (SM1 / SM2).</summary>
    public static string FileItem(SendMode m) => m switch
    {
        SendMode.Separate => "Attach as separate files",
        SendMode.Zip => "Compress to ZIP (.zip) and send",
        SendMode.SevenZip => "Compress to 7-Zip (.7z) and send",
        SendMode.Rar => "Compress to RAR (.rar) and send",
        SendMode.TarGz => "Compress to TAR.GZ (.tar.gz) and send",
        SendMode.TarXz => "Compress to TAR.XZ (.tar.xz) and send",
        SendMode.ZipEach => "ZIP each file separately",
        _ => "Compress with options…",
    };

    /// <summary>Menu item words for a folder (SM1 / SM2, folder variant).</summary>
    public static string FolderItem(SendMode m) => m switch
    {
        SendMode.Separate => "Attach all files inside (no folders)",
        SendMode.Zip => "Send folder as ZIP",
        SendMode.SevenZip => "Send folder as 7-Zip",
        SendMode.Rar => "Send folder as RAR",
        SendMode.TarGz => "Send folder as TAR.GZ",
        SendMode.TarXz => "Send folder as TAR.XZ",
        SendMode.ZipEach => "ZIP each item separately",
        _ => "Compress with options…",
    };

    public static ArchiveFormat? FormatOf(SendMode m) => m switch
    {
        SendMode.Zip or SendMode.ZipEach => ArchiveFormat.Zip,
        SendMode.SevenZip => ArchiveFormat.SevenZip,
        SendMode.Rar => ArchiveFormat.Rar,
        SendMode.TarGz => ArchiveFormat.TarGz,
        SendMode.TarXz => ArchiveFormat.TarXz,
        _ => null,
    };

    public const string TemporaryChip = "Temporary · deleted after send";
    public static string Compressing(int files, int percent) => $"Compressing {files} {(files == 1 ? "file" : "files")}… {percent}%";
    public static string Ready(long original, long result) =>
        original > 0 && result < original
            ? $"Ready · {Mail.HtmlRenderer.FormatSize(original)} → {Mail.HtmlRenderer.FormatSize(result)} ({(int)Math.Round(100.0 * (original - result) / original)}% smaller)"
            : $"Ready · {Mail.HtmlRenderer.FormatSize(result)}";
    public const string SendWaits = "Send waits until compression finishes";
    public static string Cleaned(int count) => count == 1 ? "Sent. 1 temporary archive cleaned up." : $"Sent. {count} temporary archives cleaned up.";
    public static string PartSubject(string subject, int part, int parts) =>
        parts <= 1 ? subject : $"{(string.IsNullOrWhiteSpace(subject) ? "Files" : subject.Trim())} ({part} of {parts})";

    public static string ToolMissing(ArchiveFormat f) => f switch
    {
        ArchiveFormat.Rar => OperatingSystem.IsMacOS()
            ? "RAR needs RARLAB's rar tool (brew install rar). It is not included with Magpie because of its licence."
            : "RAR needs WinRAR installed. It is not included with Magpie because of its licence.",
        _ => "This format needs 7-Zip. Install 7-Zip (7-zip.org" + (OperatingSystem.IsMacOS() ? ", or brew install sevenzip" : "") + ") and try again.",
    };

    public const string PasswordNeeds7Zip = "A password needs 7-Zip (ZIP / 7Z) or WinRAR / rar (RAR).";
    public const string PasswordTip = "Send the password by another way (a call or a message), not in this email.";
}
