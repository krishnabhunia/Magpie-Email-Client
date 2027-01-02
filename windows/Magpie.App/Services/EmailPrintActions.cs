using System.Windows;
using System.Windows.Controls;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using MimeKit;

namespace Magpie.App.Services;

/// <summary>
/// Design PT1 (queue 57): Print… — the open email, its conversation or the ticked emails as one page in Magpie's
/// Print window, with the web view's print window on top. The emails are the ones Save would take
/// (<see cref="EmailSaveActions.Of(ThreadViewModel)"/>), fetched whole the same way; the page is the one a PDF is
/// made from. Every word is Core's <see cref="EmailPrint"/>.
/// </summary>
public static class EmailPrintActions
{
    private static MailEngine E => AppServices.Engine;

    public static PrintSettings S => E.Config.Printing ??= new();

    /// <summary>Opens the print window over Magpie's Print window (the smoke test replaces it: a runner has no printer).</summary>
    public static Action<PrintWindow> ShowUi { get; set; } = window => window.ShowPrintDialog();

    /// <summary>"Ask each time": the newest email(s) or everything; null = cancelled. The smoke test answers for it.</summary>
    public static Func<Window, string, string, PrintScope?> Asker { get; set; } = PrintAskDialog.Ask;

    /// <summary>The question above <see cref="EmailPrint.AskAbove"/> emails.</summary>
    public static Func<Window, string, bool> Confirmer { get; set; } = (owner, text) => Ui.Confirm(EmailPrint.Heading, text, owner);

    /// <summary>Which Print was asked for last: an older one that is still getting its emails never replaces it.</summary>
    private static readonly PrintRequests Requests = new();

    /// <summary>The page the last Print made (the smoke test reads it).</summary>
    public static string LastPage { get; private set; } = "";

    /// <summary>The Print line of a menu: ⋯ above an email, the list's right-click menu.</summary>
    public static MenuItem Line(Window owner, MainViewModel main, Func<List<List<MessageRow>>> what, ThreadViewModel? reader, bool many = false) =>
        ReaderActions.IconItem(many ? EmailPrint.TickedWords : EmailPrint.PrintWords, EmailPrint.ToolbarId, () => _ = RunAsync(owner, main, what(), reader), EmailPrint.Key);

    /// <summary>Pictures from the internet follow the reader: what you see is what is printed (design PT1, row 12).</summary>
    public static bool AllowRemote(IReadOnlyList<MessageRow> group, ThreadViewModel? reader)
    {
        var mine = E.MyAddresses;
        var trusted = group.All(r => mine.Contains(r.FromAddress.ToLowerInvariant()) || E.Config.TrustedImageSenders.Contains(r.FromAddress, StringComparer.OrdinalIgnoreCase));
        return EmailPrint.ShowsPictures(E.Config.RemoteImages, trusted, reader?.ImagesLoadedFor(group) == true);
    }

    /// <summary>
    /// Design TP1 (rows 16 and 18) on the page Print shows: whether an email's pictures are on the paper is
    /// <see cref="AllowRemote"/>'s answer as before — but for an email in Spam, while "In Spam, load nothing from the
    /// internet" is on, only after Load images was pressed for its conversation, as in the reader. Trackers are left
    /// out unless the sender's are allowed for good (a saved page has the same rule); with "Block trackers" off the
    /// page is as it was before.
    /// </summary>
    public static PicturePolicy PicturesFor(MessageRow row, bool allowRemote, bool loadedInReader) =>
        E.PicturePolicyFor(row, allowRemote && (loadedInReader || !(E.Config.Trackers.HoldSpam && E.InSpam(row))));

    public static async Task<PrintWindow?> RunAsync(Window owner, MainViewModel main, List<List<MessageRow>> what, ThreadViewModel? reader)
    {
        try { return await RunCoreAsync(owner, main, what, reader); }
        catch (Exception ex)
        {
            Log.Error("print", ex);
            EmailSaveActions.ReportError(EmailPrint.Heading, ex.Message);
            return null;
        }
    }

    private static async Task<PrintWindow?> RunCoreAsync(Window owner, MainViewModel main, List<List<MessageRow>> what, ThreadViewModel? reader)
    {
        what = what.Where(g => g.Count > 0).ToList();
        if (what.Count == 0) return null;
        if (!EmailPdf.Available) { EmailSaveActions.ReportError(EmailPrint.Heading, EmailPrint.NeedsRuntime); return null; }

        var scope = S.Scope;
        var sizes = what.Select(g => g.Count).ToList();
        if (EmailPrint.Asks(scope, sizes))
        {
            var (newest, whole) = EmailPrint.AskChoices(sizes);
            if (Asker(owner, newest, whole) is not { } answer) return null;
            scope = answer;
        }
        var groups = EmailPrint.Pick(what.Select(g => (IReadOnlyList<MessageRow>)g), scope);
        var total = groups.Sum(g => g.Count);
        if (total > EmailPrint.MaxEmails) { EmailSaveActions.ReportError(EmailPrint.Heading, EmailPrint.TooManyText(total)); return null; }
        if (total > EmailPrint.AskAbove && !Confirmer(owner, EmailPrint.AskManyText(total))) return null;
        if (total > 3 || groups.Any(g => g.Any(r => !r.BodyCached))) main.ShowNote(EmailPrint.GettingText(total), 4);

        // From here on this is the job asked for last; a job that was still getting its emails is dropped when they arrive.
        var request = Requests.Start();
        var loaded = new List<(MessageRow Row, MimeMessage Mime, PicturePolicy Pictures)>();
        var missing = 0;
        var picturesLeftOut = false;
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        foreach (var group in groups)
        {
            // The rule for pictures is the conversation's, also when only its newest email is printed.
            var whole = what.First(g => g.Contains(group[0]));
            var allow = AllowRemote(whole, reader);
            var loadedInReader = reader?.ImagesLoadedFor(whole) == true;
            foreach (var row in group)
            {
                try
                {
                    var mime = await EmailSaveActions.Loader(row, cts.Token);
                    if (mime == null) { missing++; continue; }
                    // Design TP1: each email under its own picture policy, so a tracker is not printed (or asked for) either.
                    var pictures = PicturesFor(row, allow, loadedInReader);
                    loaded.Add((row, mime, pictures));
                    if (EmailPrint.PicturesLeftOut(mime.HtmlBody, pictures)) picturesLeftOut = true;
                }
                catch (Exception ex) { missing++; Log.Warn("print (fetch): " + ex.Message); }
            }
        }
        if (!Requests.IsLatest(request)) return null;   // you asked to print something else meanwhile: that one stays
        if (loaded.Count == 0) { EmailSaveActions.ReportError(EmailPrint.Heading, EmailPrint.CouldNotFetch); return null; }

        // One conversation is named after its first email: the subject without "Re:".
        var title = EmailPrint.Title(loaded[0].Row.Subject, groups.Count, loaded.Count);
        var notes = new List<string>();
        if (missing > 0) notes.Add(EmailPrint.MissingText(missing));
        if (picturesLeftOut) notes.Add(EmailPrint.PicturesNote);
        LastPage = EmailSaver.HtmlOfEmails(loaded, title);
        return PrintWindow.Open(owner, LastPage, title, EmailPrint.BarText(loaded.Count), notes, S.Window, PageGuard.Of(loaded.Select(l => l.Pictures)));
    }
}
