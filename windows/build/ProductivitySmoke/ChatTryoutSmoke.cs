using System.IO;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.Views;
using Magpie.Core.Chat;
using Microsoft.Web.WebView2.Core;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Design CH1 (queue 67), the first step of option A: the chat try-out window with a real web part that keeps what
    /// it stores (its own folder, not a private one). A page of this test stands in for a chat site, under a name that
    /// exists nowhere: no chat site is asked and nobody signs in. What a real site does can only be seen on a PC.
    /// </summary>
    private static async Task CheckChatTryoutAsync(string root)
    {
        const string host = "chat-tryout.magpie.invalid";
        var pages = Path.Combine(root, "chat-tryout-pages");
        Directory.CreateDirectory(pages);
        File.WriteAllText(Path.Combine(pages, "chat.html"), "<!doctype html><html><head><title>(3) Chat | Stand-in</title></head><body><p id=\"p\">Stand-in chat page</p></body></html>");
        File.WriteAllText(Path.Combine(pages, "quiet.html"), "<!doctype html><html><head><title>Chat | Stand-in</title></head><body>Nothing unread</body></html>");
        File.WriteAllText(Path.Combine(pages, "untitled.html"), "<!doctype html><html><head></head><body>No title of its own</body></html>");

        CoreWebView2Environment environment;
        try { environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(root, "chat-tryout-profile")).WaitAsync(TimeSpan.FromSeconds(45)); }
        catch (Exception ex) { throw new InvalidOperationException($"Chat try-out environment creation failed; error={ex.GetType().FullName}; hresult=0x{ex.HResult:X8}"); }

        var window = new ChatTryoutWindow(environment) { ShowActivated = false, Left = -4000, Top = -4000 };
        try
        {
            T Named<T>(string name) where T : class => window.FindName(name) as T ?? throw new InvalidOperationException("Chat try-out has no " + name);
            var sites = Named<ComboBox>("ChatSites");
            var open = Named<Button>("ChatOpen");
            var start = Named<Button>("ChatStart");
            var clear = Named<Button>("ChatClear");
            var said = Named<TextBlock>("ChatSaid");
            var siteLine = Named<TextBlock>("ChatSiteLine");
            var titleLine = Named<TextBlock>("ChatTitleLine");
            var unreadLine = Named<TextBlock>("ChatUnreadLine");
            Assert(window.Title == ChatTryout.Title && sites.Items.Count == 3 && sites.SelectedItem is ChatSite { Id: "teams-work" }
                && Named<StackPanel>("ChatSteps").Children.Count == ChatTryout.Steps.Count
                && Named<Button>("ChatCopyNotes").Content is ChatTryout.CopyNotes && clear.Content is ChatTryout.Clear
                && Named<CheckBox>("ChatPaneWidth").Content is ChatTryout.PaneWidthLabel,
                "Chat try-out has its three sites, the steps, Copy the notes, Sign out and the pane-width tick box");
            Assert(!open.IsEnabled && !start.IsEnabled && !clear.IsEnabled && !window.OpenSite(ChatTryout.Sites[0]) && !window.Go("https://" + host + "/chat.html")
                && siteLine.Text == "Site: (no site open)" && titleLine.Text == "Title: (no title yet)" && said.Text == ChatTryout.Waiting,
                "Before its web part is ready the chat try-out opens nothing");

            window.Show();
            window.UpdateLayout();
            Assert(await window.Ready.WaitAsync(TimeSpan.FromSeconds(90)), "Chat try-out starts its web part in a folder of its own");
            var core = window.Web.CoreWebView2;
            Assert(open.IsEnabled && start.IsEnabled && clear.IsEnabled, "Once the web part is ready, Open, Start a chat and Sign out can be pressed");
            Assert(!core.Profile.IsInPrivateModeEnabled, "The chat try-out's web part keeps what it stores, so a sign-in can stay");
            Assert(!core.Settings.AreHostObjectsAllowed && !core.Settings.IsWebMessageEnabled && !core.Settings.AreDevToolsEnabled
                && !core.Settings.IsPasswordAutosaveEnabled && !core.Settings.IsGeneralAutofillEnabled && core.Settings.IsScriptEnabled,
                "The page in the chat try-out gets no door into Magpie, and Magpie keeps no password or form text");
            Assert(core.Settings.UserAgent == window.FirstUserAgent && !core.Settings.UserAgent.Contains("Magpie", StringComparison.OrdinalIgnoreCase),
                "The chat try-out keeps the web part's own name towards a site");

            core.SetVirtualHostNameToFolderMapping(host, pages, CoreWebView2HostResourceAccessKind.Allow);
            async Task<bool> Until(Func<bool> done)
            {
                for (var i = 0; i < 300 && !done(); i++) await Task.Delay(100);
                return done();
            }

            Assert(window.Go("https://" + host + "/chat.html?token=SECRET-TOKEN") && await Until(() => window.PageTitle == "(3) Chat | Stand-in"),
                "Chat try-out loads an https page and reads its title");
            Assert(siteLine.Text == "Site: " + host && titleLine.Text == "Title: (3) Chat | Stand-in" && unreadLine.Text == "Unread chats read from the title: 3",
                "Chat try-out shows the site's name, the title and the number of unread chats read from it");

            Assert(window.Go("https://" + host + "/quiet.html") && await Until(() => window.PageTitle == "Chat | Stand-in")
                && unreadLine.Text.StartsWith("Unread chats read from the title: none", StringComparison.Ordinal),
                "A title without a number in brackets reads as no unread chats");

            Assert(window.Go("https://" + host + "/untitled.html?code=SECRET-CODE") && await Until(() => window.Notes.Lines.Count(l => l.EndsWith(host + ": the page loaded", StringComparison.Ordinal)) >= 1 && core.Source.Contains("untitled.html", StringComparison.Ordinal))
                && await Until(() => window.PageTitle.Length == 0) && titleLine.Text == "Title: (no title yet)",
                "A page without a title of its own never shows its address as the title");

            var before = window.Notes.Lines.Count;
            Assert(!window.Go("http://" + host + "/chat.html") && !window.Go("file:///C:/Windows/win.ini") && !window.Go("javascript:alert(1)")
                && window.Notes.Lines.Count > before && window.Notes.Lines.Any(l => l.Contains("Refused an address that is not https", StringComparison.Ordinal)),
                "Chat try-out refuses every address that is not https and notes it");

            Assert(!window.StartChat("not an address") && said.Text == ChatTryout.BadAddress && !window.StartChat("a@b.com, c@d.com"),
                "Start a chat wants one email address");

            window.SetPaneWidth(true);
            window.UpdateLayout();
            Assert(window.Web.Width == ChatTryout.PaneWidth && window.Web.HorizontalAlignment == HorizontalAlignment.Left && Named<CheckBox>("ChatPaneWidth").IsChecked == true,
                "Show at the pane's width makes the page 330 wide");
            window.SetPaneWidth(false);
            Assert(double.IsNaN(window.Web.Width) && window.Web.HorizontalAlignment == HorizontalAlignment.Stretch && Named<CheckBox>("ChatPaneWidth").IsChecked == false,
                "Without the tick the page fills its side of the window again");

            var notes = window.NotesText;
            Assert(notes.StartsWith("Magpie chat try-out (design CH1), notes\nMagpie ", StringComparison.Ordinal) && notes.Contains("Going to " + host, StringComparison.Ordinal)
                && notes.Contains("Title: \"(3) Chat | Stand-in\" · unread chats read from it: 3", StringComparison.Ordinal)
                && notes.Contains("Shown at the pane's width (330)", StringComparison.Ordinal),
                "The notes name the site, the title and what was done");
            Assert(!notes.Contains("SECRET", StringComparison.Ordinal) && !notes.Contains("chat.html", StringComparison.Ordinal) && !notes.Contains("untitled.html", StringComparison.Ordinal)
                && !notes.Contains("Stand-in chat page", StringComparison.Ordinal) && !notes.Contains("WebView2 ?", StringComparison.Ordinal),
                "The notes hold no address beyond the site's name, nothing from inside a page, and the web part's version");

            Assert(await window.ClearStoredAsync().WaitAsync(TimeSpan.FromSeconds(60)) && said.Text == ChatTryout.Cleared
                && await Until(() => siteLine.Text == "Site: (no site open)") && titleLine.Text == "Title: (no title yet)"
                && window.Notes.Lines[^1].EndsWith("Signed out and cleared what the try-out stored", StringComparison.Ordinal),
                "Sign out of chat clears what the try-out stored and leaves an empty page");
        }
        finally { window.Close(); }
        Assert(!window.Go("https://" + host + "/chat.html") && !window.OpenSite(ChatTryout.Sites[0]) && !window.StartChat("meera@company.example"),
            "A closed chat try-out opens nothing");
    }
}
