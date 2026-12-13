using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core.Auth;

namespace Magpie.App.Views;

/// <summary>Design SI2: the sign-in waiting page (the link, Copy link, Open again, Open in ▾). Its rules are in <see cref="SignInWait"/>.</summary>
public partial class SignInWaitView : UserControl
{
    private SignInWait? _wait;

    public SignInWaitView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as SignInWait);
    }

    private void Attach(SignInWait? wait)
    {
        if (ReferenceEquals(_wait, wait)) return;
        if (_wait != null) { _wait.AskBrowser -= OpenBrowserMenu; _wait.PickProgram = null; }
        _wait = wait;
        if (wait == null) return;
        wait.AskBrowser += OpenBrowserMenu;
        wait.PickProgram = PickProgram;
    }

    /// <summary>The Open in ▾ list: the browsers on this PC, the usual one marked, and "Choose a program…".</summary>
    public ContextMenu BrowserMenu()
    {
        var menu = new ContextMenu();
        if (_wait is not { } wait) return menu;
        foreach (var browser in wait.Browsers)
        {
            var b = browser;
            menu.Items.Add(ReaderMenus.Item(b.Name, () => wait.OpenInCommand.Execute(b), b.Usual ? SignInFirst.UsualBrowser : null));
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        menu.Items.Add(ReaderMenus.Item(SignInFirst.ChooseProgram, () => wait.ChooseProgramCommand.Execute(null)));
        return menu;
    }

    private void OpenBrowserMenu()
    {
        var menu = BrowserMenu();
        menu.PlacementTarget = OpenInButton;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OnOpenIn(object sender, RoutedEventArgs e) => OpenBrowserMenu();

    private void OnLinkFocus(object sender, RoutedEventArgs e) => SignInLinkBox.SelectAll();

    private string? PickProgram()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Choose the browser to sign in with", Filter = "Programs|*.exe" };
        return dialog.ShowDialog(Window.GetWindow(this)) == true ? dialog.FileName : null;
    }
}
