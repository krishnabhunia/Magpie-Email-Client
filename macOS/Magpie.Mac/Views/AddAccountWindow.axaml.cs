using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Magpie.Core.Auth;
using Magpie.Core.Models;
using Magpie.Mac.Services;
using Magpie.Mac.ViewModels;

namespace Magpie.Mac.Views;

public partial class AddAccountWindow : Window
{
    private static AddAccountWindow? _open;

    public AddAccountViewModel ViewModel { get; }

    /// <summary>Add an account (<paramref name="reauth"/> null) or sign one in again. One such window at a time.</summary>
    public static void Open(Account? reauth)
    {
        if (_open != null) { _open.Activate(); return; }
        var w = new AddAccountWindow(reauth);
        _open = w;
        w.Closed += (_, _) => _open = null;
        var owner = Dialogs.ActiveWindow();
        if (owner is { IsVisible: true } && owner != w) w.Show(owner);
        else w.Show();
        w.Activate();
    }

    public AddAccountWindow() : this(null) { }

    public AddAccountWindow(Account? reauth)
    {
        InitializeComponent();
        ViewModel = new AddAccountViewModel(reauth);
        DataContext = ViewModel;
        MacMenus.Attach(this);
        ViewModel.Done += Close;
        EmailBox.LostFocus += async (_, _) => await ViewModel.FillServersAsync();
        // Design SI2: the waiting page's clipboard, its Open in ▾ list and "Choose a program…".
        ViewModel.Wait.Copy = async text => { if (Clipboard is { } clipboard) await clipboard.SetTextAsync(text); };
        ViewModel.Wait.PickProgram = PickProgramAsync;
        ViewModel.Wait.AskBrowser += OpenBrowserMenu;
        OpenInButton.Click += (_, _) => OpenBrowserMenu();
        ViewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AddAccountViewModel.Page)) Dispatcher.UIThread.Post(FocusPage); };
        Opened += (_, _) =>
        {
            FocusPage();
            // Sign in again for a Google or Microsoft account: straight to the browser and the waiting page (design CN1).
            if (ViewModel.StartsWithSignIn) ViewModel.SignInCommand.Execute(null);
        };
    }

    private void FocusPage()
    {
        switch (ViewModel.Page)
        {
            case AddPage.Email: EmailFirstBox.Focus(); break;
            case AddPage.Form: if (!ViewModel.IsReauth) EmailBox.Focus(); break;
            case AddPage.Details: DetailsNameBox.Focus(); DetailsNameBox.SelectAll(); break;
        }
    }

    /// <summary>The Open in ▾ list: the browsers in the Applications folders and "Choose a program…".</summary>
    public MenuFlyout BrowserMenu()
    {
        var menu = new MenuFlyout();
        foreach (var browser in ViewModel.Wait.Browsers)
        {
            var b = browser;
            var item = new MenuItem { Header = b.Name };
            item.Click += (_, _) => ViewModel.Wait.OpenInCommand.Execute(b);
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        var choose = new MenuItem { Header = SignInFirst.ChooseProgram };
        choose.Click += (_, _) => ViewModel.Wait.ChooseProgramCommand.Execute(null);
        menu.Items.Add(choose);
        return menu;
    }

    private void OpenBrowserMenu() => BrowserMenu().ShowAt(OpenInButton);

    private async Task<string?> PickProgramAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose the browser to sign in with",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Apps") { Patterns = new[] { "*.app" } } },
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    protected override void OnClosed(EventArgs e)
    {
        ViewModel.CancelCommand.Execute(null);
        base.OnClosed(e);
    }
}
