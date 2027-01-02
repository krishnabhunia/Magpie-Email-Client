using System.Text.RegularExpressions;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Mail;

/// <summary>Design PT1, question Q57: what goes on paper when the email is part of a conversation.</summary>
public enum PrintScope { Conversation = 0, NewestEmail = 1, Ask = 2 }

/// <summary>Design PT1, question "window": which print window opens.</summary>
public enum PrintWindowKind { Preview = 0, System = 1 }

/// <summary>Settings → General → Printing (design PT1). Nothing else about printing is kept.</summary>
public sealed class PrintSettings
{
    public PrintScope Scope { get; set; } = PrintScope.Conversation;
    public PrintWindowKind Window { get; set; } = PrintWindowKind.Preview;

    public void Normalise()
    {
        if (!Enum.IsDefined(Scope)) Scope = PrintScope.Conversation;
        if (!Enum.IsDefined(Window)) Window = PrintWindowKind.Preview;
    }

    public PrintSettings Clone() => new() { Scope = Scope, Window = Window };
}

/// <summary>
/// Design PT1 (queue 57): every word and rule of Print. The page itself is the one a PDF is made from
/// (<see cref="EmailSaver.HtmlOfEmails"/>); the print window is the web view's or Windows' own.
/// </summary>
public static class EmailPrint
{
    public const string ToolbarId = "print";
    public const string Key = "Ctrl+P";
    public const string Heading = "Print";
    public const string PrintWords = "Print…";
    public const string TickedWords = "Print the ticked emails…";
    public const string ButtonName = "Print";
    public const string ButtonTip = "Print this email (Ctrl+P)";
    public const string BulkTip = "Print the ticked emails (Ctrl+P)";
    public const string CloseWords = "Close";
    public const string CancelWords = "Cancel";

    public const string Command = "Print email";
    public const string CommandDetail = "The open email, or the ticked ones, on paper.";
    public const string CommandOff = "Open an email first.";
    public const string SettingsCommand = "Printing settings";
    public const string SettingsCommandDetail = "Settings › General: what Print puts on paper and which print window opens.";
    public const string KeyLine = "Print the open email, or the ticked ones";

    public const string SettingsHeading = "PRINTING";
    public const string ScopeName = "Print a conversation as";
    public const string ScopeHelp = "Each email starts on a new page. An email that is not part of a conversation is printed as it is.";
    public const string WindowName = "Print window";
    public const string WindowHelp = "With a preview shows the pages before you print. Windows' own is the small window with the list of printers.";
    public const string SettingsHelp = "Print… is under ⋯ above an email, in the right-click menu and on the bar of ticked emails (Ctrl+P). To have a Print button on the toolbar, tick it in Toolbar & buttons.";

    public static readonly (PrintScope Scope, string Label)[] ScopeChoices =
    {
        (PrintScope.Conversation, "Every email in it"), (PrintScope.NewestEmail, "Only the newest email"), (PrintScope.Ask, "Ask each time"),
    };

    public static readonly (PrintWindowKind Kind, string Label)[] WindowChoices =
    {
        (PrintWindowKind.Preview, "With a preview"), (PrintWindowKind.System, "Windows' own"),
    };

    public const string CouldNotFetch = "The email could not be fetched — check the connection and try again.";
    public const string NeedsRuntime = "Printing needs Microsoft Edge WebView2, which is not on this PC. Save the email as a web page (.html) and print that instead.";
    public const string NoPrintWindow = "The print window could not be opened. Save the email as a PDF and print that instead.";
    public const string PicturesNote = "Pictures from the internet are left out, as in the email. To print them, press Load images above the email first.";

    /// <summary>Above this many emails Magpie asks first; above <see cref="MaxEmails"/> it does not start.</summary>
    public const int AskAbove = 20;
    public const int MaxEmails = 100;

    /// <summary>The title of Magpie's Print window.</summary>
    public static string Title(string subject, int conversations, int emails) =>
        conversations > 1 ? $"Print – {emails:N0} emails" : "Print – " + (string.IsNullOrWhiteSpace(subject) ? "(no subject)" : subject.Trim());

    public static string BarText(int emails) =>
        emails > 1 ? $"This is what goes on paper: {emails:N0} emails, each starting on a new page." : "This is what goes on paper.";

    public static string GettingText(int emails) => emails == 1 ? EmailSaver.Getting : $"Getting {emails:N0} emails ready to print…";

    public static string MissingText(int missing) =>
        missing == 1 ? "1 email could not be fetched — it is not on these pages." : $"{missing:N0} emails could not be fetched — they are not on these pages.";

    public static string AskManyText(int emails) => $"Print {emails:N0} emails? Each one starts on a new page.";

    public static string TooManyText(int emails) => $"Print takes up to {MaxEmails} emails at a time — {emails:N0} are ticked. Tick fewer and print again.";

    /// <summary>The two answers of "Ask each time": the newest email(s) first, then everything.</summary>
    public static (string Newest, string Whole) AskChoices(IReadOnlyList<int> groupSizes)
    {
        var all = groupSizes.Sum();
        return groupSizes.Count == 1
            ? ("This email", $"Whole conversation ({all:N0} emails)")
            : ($"The newest email of each ({groupSizes.Count:N0} emails)", $"Whole conversations ({all:N0} emails)");
    }

    /// <summary>"Ask each time" asks only when the answer changes something: a conversation with two or more emails.</summary>
    public static bool Asks(PrintScope scope, IReadOnlyList<int> groupSizes) => scope == PrintScope.Ask && groupSizes.Any(n => n > 1);

    /// <summary>
    /// Which emails go on paper. Each group is one conversation, oldest first (as Save takes them); the newest email
    /// of a group is its last. <see cref="PrintScope.Ask"/> is answered before this is called; unanswered it is everything.
    /// </summary>
    public static List<List<T>> Pick<T>(IEnumerable<IReadOnlyList<T>> groups, PrintScope scope) =>
        groups.Where(g => g.Count > 0).Select(g => scope == PrintScope.NewestEmail ? new List<T> { g[^1] } : g.ToList()).ToList();

    /// <summary>
    /// Pictures from the internet are on the page only when the reader shows them: Settings says always, every
    /// sender is trusted (your own emails count), or Load images was pressed for this conversation. "Never" wins
    /// only over trust, as in the reader.
    /// </summary>
    public static bool ShowsPictures(RemoteImages setting, bool sendersTrusted, bool loadedInReader) =>
        loadedInReader || setting == RemoteImages.Always || (setting == RemoteImages.Ask && sendersTrusted);

    private static readonly Regex RemotePicture = new(@"<img\b[^>]*\bsrc\s*=\s*[""']?\s*(https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled, TimeSpan.FromSeconds(2));

    /// <summary>True when an email's text asks for a picture from the internet (so leaving them out is worth a line).</summary>
    public static bool HasRemotePictures(string? html)
    {
        if (string.IsNullOrEmpty(html)) return false;
        try { return RemotePicture.IsMatch(html); }
        catch (RegexMatchTimeoutException) { return true; }
    }

    private static readonly IReadOnlyDictionary<string, string> NoInline = new Dictionary<string, string>();

    /// <summary>
    /// True when the note about pictures belongs in the Print window: this email's pictures are not shown and its text
    /// asks for one you could load. Design TP1: while trackers are blocked a tracker is not such a picture — an email
    /// whose only internet picture is a tracker has no Load images bar in the reader, so the note must not send you
    /// there. With "Block trackers" off this is <see cref="HasRemotePictures"/>, as in 33.0.0.
    /// </summary>
    public static bool PicturesLeftOut(string? html, PicturePolicy pictures)
    {
        if (pictures.AllowPictures || !HasRemotePictures(html)) return false;
        return !pictures.BlockTrackers || HtmlRenderer.SanitizeBody(html!, NoInline, pictures, logFailure: false).BlockedImages > 0;
    }
}

/// <summary>
/// Design PT1: one print job at a time is the one you asked for last. Getting the emails of a job can take a while;
/// if you ask for another one meanwhile, the older job is dropped when its emails arrive — it never takes the place
/// of the newer one's window.
/// </summary>
public sealed class PrintRequests
{
    private int _latest;

    /// <summary>A new job starts: its number.</summary>
    public int Start() => Interlocked.Increment(ref _latest);

    /// <summary>Is this still the job asked for last?</summary>
    public bool IsLatest(int request) => Volatile.Read(ref _latest) == request;
}
