using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.ViewModels;

/// <summary>
/// Designs RG8, OP3 (RG9–RG11) and SE1–SE2 on the Mac: Settings → Groups &amp; saving. Saved as soon as it changes, as the other Mac
/// settings are.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static RecipientGroupSettings Groups => E.Config.RecipientGroups ??= new RecipientGroupSettings();
    private static SaveEmailSettings Saving => E.Config.SaveEmails ??= new SaveEmailSettings();

    /// <summary>Design RG1: the people of sent emails are kept as recent groups.</summary>
    public bool KeepRecentGroups
    {
        get => Groups.KeepRecent;
        set { if (Groups.KeepRecent == value) return; Groups.KeepRecent = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> RememberWhoNames { get; } = new() { RecipientGroups.RememberTwoWords, RecipientGroups.RememberOneWords };

    /// <summary>0 = emails to two or more people (the default), 1 = every email, also to one person (design RG8).</summary>
    public int RememberWhoIndex
    {
        get => Groups.RememberSingle ? 1 : 0;
        set { if (value < 0 || Groups.RememberSingle == (value == 1)) return; Groups.RememberSingle = value == 1; E.Settings.Save(); OnPropertyChanged(); }
    }

    // Design OP3 on the Mac: the choices of RG9–RG11 that the Mac has.

    /// <summary>Design RG9 A: "Groups ▾" beside To, Cc and Bcc.</summary>
    public bool GroupsButton
    {
        get => Groups.GroupsButton;
        set { if (Groups.GroupsButton == value) return; Groups.GroupsButton = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    /// <summary>Design RG10 A: one-click group chips under To while it is empty.</summary>
    public bool GroupChipsWhileEmpty
    {
        get => Groups.ChipsWhileEmpty;
        set { if (Groups.ChipsWhileEmpty == value) return; Groups.ChipsWhileEmpty = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> GroupPlacementNames { get; } = RecipientGroups.PlacementChoices.Select(c => c.Label).ToList();

    /// <summary>0 = as in the group (the default), 1 = all on the line I chose (design RG9).</summary>
    public int GroupPlacementIndex
    {
        get => (int)Groups.Placement;
        set { if (value < 0 || value >= GroupPlacementNames.Count || (int)Groups.Placement == value) return; Groups.Placement = (GroupPlacement)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> GroupLinkNames { get; } = RecipientGroups.LinkChoices.Select(c => c.Label).ToList();

    /// <summary>0 = exactly a saved group (the default), 1 = also when one or two people differ, 2 = never by itself (design RG11).</summary>
    public int GroupLinkIndex
    {
        get => (int)Groups.LinkMode;
        set { if (value < 0 || value >= GroupLinkNames.Count || (int)Groups.LinkMode == value) return; Groups.LinkMode = (GroupLinkMode)value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> SaveFormatNames { get; } = MacSaveEmail.Formats.Select(f => EmailSaver.Formats.First(x => x.Format == f).Label).ToList();

    /// <summary>The type Save Email As… starts with: an email file or text.</summary>
    public int SaveFormatIndex
    {
        get => Math.Max(0, Array.IndexOf(MacSaveEmail.Formats, MacSaveEmail.Format));
        set
        {
            if (value < 0 || value >= MacSaveEmail.Formats.Length || MacSaveEmail.Formats[value] == MacSaveEmail.Format) return;
            Saving.Format = MacSaveEmail.Formats[value];
            E.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SaveExample));
        }
    }

    public List<string> SaveNamingNames { get; } = EmailSaver.Namings.Select(n => n.Label).ToList();

    public int SaveNamingIndex
    {
        get => (int)Saving.Naming;
        set
        {
            if (value < 0 || value >= EmailSaver.Namings.Length || (int)Saving.Naming == value) return;
            Saving.Naming = (SaveNaming)value;
            E.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SaveExample));
        }
    }

    /// <summary>With text: the attachments go in a folder beside the file.</summary>
    public bool SaveAttachmentsBeside
    {
        get => Saving.AttachmentsBeside;
        set { if (Saving.AttachmentsBeside == value) return; Saving.AttachmentsBeside = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public string SaveExample => "Example: " + EmailSaver.FileName(new Magpie.Core.Models.MessageRow
    {
        FromName = "Rahul Mehta", FromAddress = "rahul@example.com", Subject = "Q3 report pack", Date = new DateTimeOffset(DateTime.Today.AddHours(14).AddMinutes(32)),
    }, Saving.Naming, MacSaveEmail.Format);
}
