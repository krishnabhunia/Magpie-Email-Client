using System.IO;
using System.Windows;
using System.Windows.Controls;
using Magpie.App;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using MimeKit;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Design PT1 (queue 57): Print. The print window itself is replaced — the runner has no printer — so this holds
    /// what Magpie does up to it: where Print… is, which emails go on the page, that the page loads in Magpie's Print
    /// window with scripts off, the lines about a missing email and left-out pictures, and that closing deletes the page.
    /// </summary>
    private static void CheckPrintLook(MainWindow window) =>
        Assert(window.FindName("BulkPrint") is Button { Content: "Print", Tag: "print" }, "The bar of ticked emails has a Print button");

    /// <summary>Waits until a Print window has laid its page out (or could not).</summary>
    private static async Task<bool> PrintLaidOutAsync(PrintWindow? window) =>
        window != null && await Task.WhenAny(window.Ready, Task.Delay(TimeSpan.FromSeconds(60))) == window.Ready && await window.Ready;

    private static async Task CheckPrintAsync(Window owner, MainViewModel vm, MailEngine engine, long inbox)
    {
        var (loader, report, showUi, asker, confirmer) = (EmailSaveActions.Loader, EmailSaveActions.ReportError, EmailPrintActions.ShowUi, EmailPrintActions.Asker, EmailPrintActions.Confirmer);
        var remote = engine.Config.RemoteImages;
        var trackers = engine.Config.Trackers;
        var problems = new List<string>();
        var asked = new List<string>();
        var opened = 0;
        SettingsWindow? settings = null;
        PrintWindow? window = null;
        var now = DateTimeOffset.Now;
        var rows = engine.Store.InsertMessages(Enumerable.Range(1, 3).Select(i => new MessageRow
        {
            AccountId = "A", FolderId = inbox, Uid = 9900 + i, MessageId = "print-" + i, ThreadKey = "print-talk", FromName = "Anita Rao", FromAddress = "anita@client.test",
            To = "me@example.test", Subject = i == 1 ? "Trip to Jaipur" : "Re: Trip to Jaipur", Date = now.AddHours(-4 + i), SortDate = now.AddHours(-4 + i), Flags = MessageFlags.Seen,
        }).ToArray());
        try
        {
            engine.Config.Printing = new PrintSettings();
            engine.Config.RemoteImages = RemoteImages.Ask;
            engine.Config.Trackers = new TrackerSettings();   // design TP1: trackers blocked, as a new installation has it
            EmailSaveActions.ReportError = (title, text) => problems.Add(title + ": " + text);
            EmailSaveActions.Loader = (row, _) => Task.FromResult<MimeMessage?>(PrintSmokeMime(row));
            EmailPrintActions.ShowUi = _ => opened++;
            EmailPrintActions.Asker = (_, newest, whole) => { asked.Add(newest + " / " + whole); return PrintScope.NewestEmail; };
            EmailPrintActions.Confirmer = (_, text) => { asked.Add(text); return false; };
            var what = new List<List<MessageRow>> { engine.Store.GetThread("A", "print-talk").OrderBy(r => r.Date).ToList() };
            Assert(what[0].Count == 3, "The conversation to print has three emails");

            // Where Print… is: switched off in the toolbar, so listed in ⋯; a line of the menus; a button on the bar of ticked emails.
            vm.BuildToolbar();
            Assert(vm.HiddenButtons.Any(b => b is { Id: "print" } && b.Name == EmailPrint.ButtonName && b.IconKey == "print") && vm.ToolbarButtons.All(b => b.Id != "print"),
                "Print is a toolbar button that starts switched off, so it is listed under ⋯");
            Assert(EmailPrintActions.Line(owner, vm, () => what, null) is { Header: EmailPrint.PrintWords, InputGestureText: EmailPrint.Key }
                && EmailPrintActions.Line(owner, vm, () => what, null, many: true) is { Header: EmailPrint.TickedWords },
                "The menu line reads Print… with Ctrl+P, and Print the ticked emails… with ticks");

            // The whole conversation: one page, every email, each on a new page of paper, no script.
            window = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(window != null && problems.Count == 0, "Print opens Magpie's Print window (" + string.Join(" | ", problems) + ")");
            Assert(window!.Title == "Print – Trip to Jaipur" && window.FindName("PrintBar") is TextBlock { Text: "This is what goes on paper: 3 emails, each starting on a new page." },
                "Its title and bar say what goes on paper (" + window.Title + ")");
            Assert(await PrintLaidOutAsync(window) && opened == 1, "The page loads with scripts off, and the print window is asked for once");
            Assert(window.FindName("PrintAgainButton") is Button { IsEnabled: true, Content: EmailPrint.PrintWords } && window.FindName("PrintCloseButton") is Button { Content: EmailPrint.CloseWords }
                && window.FindName("PrintWeb") != null, "The window has Print… and Close");
            var page = EmailPrintActions.LastPage;
            Assert(page.Split("<table class=\"mp-head\">").Length == 4 && page.Split("page-break-before:always").Length == 3 && !page.Contains("alert(1)", StringComparison.Ordinal),
                "The page holds the header lines of all three emails, two page breaks and no script");
            Assert(page.Contains("Attachments</td><td>tickets.pdf", StringComparison.Ordinal), "Attachments are on the page as names only");
            // Pictures from the internet are left out here (the sender is not trusted), and the window says so.
            Assert(!page.Contains(" src=\"https://maps.example.test/", StringComparison.Ordinal) && window.FindName("PrintNote") is TextBlock { Visibility: Visibility.Visible } note
                && note.Text.Contains(EmailPrint.PicturesNote, StringComparison.Ordinal), "Pictures from the internet are left out, as in the email, and the window says so");
            var file = window.PageFile;
            Assert(file != null && File.Exists(file), "The page is a file in Magpie's own render folder while the window is open");
            ((Button)window.FindName("PrintAgainButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(opened == 2, "Print… opens the print window again");
            window.Close();
            Assert(!File.Exists(file!) && PrintWindow.Current == null, "Closing the window deletes the page");

            // With "always show pictures" they are on the page, and nothing is said.
            engine.Config.RemoteImages = RemoteImages.Always;
            window = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(EmailPrintActions.LastPage.Contains(" src=\"https://maps.example.test/", StringComparison.Ordinal) && window!.FindName("PrintNote") is TextBlock { Visibility: Visibility.Collapsed },
                "With pictures always shown they are on the page");
            // Design TP1 on Print's page: the picture nobody can see is a tracker, and it is not printed (or asked for).
            Assert(!EmailPrintActions.LastPage.Contains("seen.gif", StringComparison.Ordinal), "A tracker is left out of the page Print shows, also with pictures always shown");
            Assert(await PrintLaidOutAsync(window), "That page loads with the second lock on it");
            engine.Config.Trackers.Block = false;
            window = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(EmailPrintActions.LastPage.Contains(" src=\"https://maps.example.test/seen.gif\"", StringComparison.Ordinal), "With “Block trackers” off the page is as it was before");
            engine.Config.Trackers.Block = true;
            Assert(await PrintLaidOutAsync(window), "That page loads too");
            engine.Config.RemoteImages = RemoteImages.Ask;

            // Only one Print window: a new Print… replaces it. Only the newest email: one email on the page.
            engine.Config.Printing.Scope = PrintScope.NewestEmail;
            var second = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(second != null && !ReferenceEquals(second, window) && PrintWindow.Current == second && !window!.IsVisible, "A new Print… replaces the Print window that was open");
            window = second;
            Assert(EmailPrintActions.LastPage.Split("<table class=\"mp-head\">").Length == 2 && window!.FindName("PrintBar") is TextBlock { Text: "This is what goes on paper." },
                "With “Only the newest email” one email goes on paper");
            Assert(await PrintLaidOutAsync(window), "The page of one email loads");

            // Ask each time: the question has both answers with their counts.
            engine.Config.Printing.Scope = PrintScope.Ask;
            window = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(asked.Count == 1 && asked[0] == "This email / Whole conversation (3 emails)" && EmailPrintActions.LastPage.Split("<table class=\"mp-head\">").Length == 2,
                "“Ask each time” asks This email / Whole conversation (3 emails)");
            await PrintLaidOutAsync(window);
            engine.Config.Printing.Scope = PrintScope.Conversation;

            // An email that cannot be fetched is left out and named; none at all is a message and no window.
            EmailSaveActions.Loader = (row, _) => Task.FromResult(row.MessageId == "print-2" ? null : PrintSmokeMime(row));
            window = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(window!.FindName("PrintNote") is TextBlock { Visibility: Visibility.Visible } missing && missing.Text.Contains(EmailPrint.MissingText(1), StringComparison.Ordinal)
                && EmailPrintActions.LastPage.Split("<table class=\"mp-head\">").Length == 3, "An email that could not be fetched is left out, and the window says so");
            await PrintLaidOutAsync(window);
            window.Close();
            EmailSaveActions.Loader = (_, _) => Task.FromResult<MimeMessage?>(null);
            var none = await EmailPrintActions.RunAsync(owner, vm, what, null);
            Assert(none == null && problems.Count == 1 && problems[0] == EmailPrint.Heading + ": " + EmailPrint.CouldNotFetch && PrintWindow.Current == null,
                "When no email can be fetched there is a message and no Print window");
            problems.Clear();

            // Many emails: above 20 Magpie asks (answered Cancel here), above 100 it does not start.
            EmailSaveActions.Loader = (row, _) => Task.FromResult<MimeMessage?>(PrintSmokeMime(row));
            var many = Enumerable.Range(0, 7).Select(_ => what[0]).ToList();
            Assert(await EmailPrintActions.RunAsync(owner, vm, many, null) == null && asked[^1] == EmailPrint.AskManyText(21) && problems.Count == 0, "Above 20 emails Magpie asks first");
            var tooMany = Enumerable.Range(0, 34).Select(_ => what[0]).ToList();
            Assert(await EmailPrintActions.RunAsync(owner, vm, tooMany, null) == null && problems.Count == 1 && problems[0].Contains(EmailPrint.TooManyText(102), StringComparison.Ordinal),
                "Above 100 emails Print does not start");

            // Settings → General → Printing.
            settings = new SettingsWindow("General") { Owner = owner, ShowActivated = false };
            settings.Show();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowPrinting") is Border && settings.FindName("RowPrintScope") is Border && settings.FindName("RowPrintWindow") is Border
                && settings.FindName("PrintScopeBox") is ComboBox { Items.Count: 3 } && settings.FindName("PrintWindowBox") is ComboBox { Items.Count: 2 },
                "Settings → General has Printing with its two choices");
            Assert(svm.PrintScope == PrintScope.Conversation && svm.PrintWindowKind == PrintWindowKind.Preview, "They start on the recommended choices");
            settings.Close();
            settings = null;
        }
        finally
        {
            settings?.Close();
            PrintWindow.Current?.Close();
            (EmailSaveActions.Loader, EmailSaveActions.ReportError, EmailPrintActions.ShowUi, EmailPrintActions.Asker, EmailPrintActions.Confirmer) = (loader, report, showUi, asker, confirmer);
            engine.Config.Printing = new PrintSettings();
            engine.Config.RemoteImages = remote;
            engine.Config.Trackers = trackers;
            engine.Store.DeleteUids(inbox, rows.Select(r => r.Uid).ToList());
            vm.BuildToolbar();
        }
    }

    private static MimeMessage PrintSmokeMime(MessageRow row)
    {
        var m = new MimeMessage();
        m.From.Add(new MailboxAddress(row.FromName, row.FromAddress));
        m.To.Add(MailboxAddress.Parse("me@example.test"));
        m.Subject = row.Subject;
        m.Date = row.Date;
        var b = new BodyBuilder { TextBody = "See you there.", HtmlBody = "<p>See you there.</p><script>alert(1)</script><img src=\"https://maps.example.test/jaipur.png\">"
            + "<img src=\"https://maps.example.test/seen.gif\" width=\"1\" height=\"1\">" };
        if (row.MessageId == "print-1") b.Attachments.Add("tickets.pdf", new byte[] { 1, 2, 3 }, new ContentType("application", "pdf"));
        m.Body = b.ToMessageBody();
        return m;
    }
}
