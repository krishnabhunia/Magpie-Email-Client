using CommunityToolkit.Mvvm.ComponentModel;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Design PT1: Settings → General → Printing. Saved through SaveMoreOptions, so in Snapshot() and SaveCore.</summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private PrintScope _printScope = PrintScope.Conversation;
    [ObservableProperty] private PrintWindowKind _printWindowKind = PrintWindowKind.Preview;

    public List<Choice<PrintScope>> PrintScopeChoices { get; } = EmailPrint.ScopeChoices.Select(c => new Choice<PrintScope>(c.Scope, c.Label)).ToList();
    public List<Choice<PrintWindowKind>> PrintWindowChoices { get; } = EmailPrint.WindowChoices.Select(c => new Choice<PrintWindowKind>(c.Kind, c.Label)).ToList();

    public string PrintHeading => EmailPrint.SettingsHeading;
    public string PrintScopeName => EmailPrint.ScopeName;
    public string PrintScopeHelp => EmailPrint.ScopeHelp;
    public string PrintWindowName => EmailPrint.WindowName;
    public string PrintWindowHelp => EmailPrint.WindowHelp;
    public string PrintHelp => EmailPrint.SettingsHelp;

    partial void LoadPrinting(AppSettings c)
    {
        _printScope = c.Printing.Scope;
        _printWindowKind = c.Printing.Window;
    }

    partial void PrintingTo(AppSettings c)
    {
        c.Printing ??= new PrintSettings();
        c.Printing.Scope = PrintScope;
        c.Printing.Window = PrintWindowKind;
    }
}
