using System.Windows;
using Magpie.App.ViewModels;
using Magpie.Core.Models;

namespace Magpie.App.Views;

public partial class AddAccountWindow : Window
{
    private readonly AddAccountViewModel _vm;

    public static void ShowWelcome(Window owner) => Show(owner, null, welcome: true);
    public static void ShowAdd(Window owner) => Show(owner, null, welcome: false);
    public static void ShowReauth(Window owner, Account account) => Show(owner, account, welcome: false);

    private static void Show(Window owner, Account? reauth, bool welcome)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var w = new AddAccountWindow(new AddAccountViewModel(reauth, welcome));
        if (owner is { IsVisible: true }) w.Owner = owner;
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        w.ShowDialog();
        // Design SI3 B ("add at once"): the details were skipped; one line offers them.
        if (w._vm.AddedAtOnce is { } email)
            AppServices.Main?.ShowLinkToast(Magpie.Core.Auth.SignInFirst.Added(email), Magpie.Core.Auth.SignInFirst.AddDetails, () => SettingsWindow.Open("Accounts"));
    }

    public AddAccountWindow(AddAccountViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.Done += () => { DialogResult = true; };
        vm.OfferCopy = (a, password, tokens, ct) => Services.AccountsCopyUi.OfferAsync(this, a, password, tokens, ct);   // design SY1·3
        Loaded += (_, _) =>
        {
            FocusPage();
            // Sign in again for a Google or Microsoft account: straight to the browser and the waiting page (design CN1).
            if (vm.StartsWithSignIn) vm.SignInCommand.Execute(null);
        };
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AddAccountViewModel.Page)) Dispatcher.BeginInvoke(FocusPage, System.Windows.Threading.DispatcherPriority.Input); };
        Closing += (_, _) => vm.CancelCommand.Execute(null);
    }

    /// <summary>The box a page starts in (the first page has only buttons; the waiting page its Copy link).</summary>
    private void FocusPage()
    {
        switch (_vm.Page)
        {
            case AddPage.Email: EmailFirstBox.Focus(); break;
            case AddPage.Form: if (_vm.IsReauth || !string.IsNullOrWhiteSpace(_vm.Email)) PwdBox.Focus(); else EmailBox.Focus(); break;
            case AddPage.Details: NameBox.Focus(); NameBox.SelectAll(); break;
        }
    }

    private void OnEmailFirstKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        e.Handled = true;
        _vm.ContinueWithEmailCommand.Execute(null);
    }

    private async void OnEmailDone(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) => await _vm.FillServersAsync();

    private void OnPasswordChanged(object sender, RoutedEventArgs e) => _vm.Password = PwdBox.Password;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private async void OnRestoreBackup(object sender, RoutedEventArgs e) => await Services.BackupUi.RestoreAsync(this);
}
