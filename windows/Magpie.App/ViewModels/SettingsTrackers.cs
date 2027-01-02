using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>
/// Design TP1 (section 7): tracker protection in Settings → General, under "Pictures from the internet". The four
/// choices wait for Apply like every other setting. The two lists of senders do not: "Manage…" removes a sender at
/// once, as a card in the reading pane adds one at once, so the lists are left out of the change check.
/// Every word comes from <see cref="TrackerText"/>.
/// </summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private bool _blockTrackers = true;
    [ObservableProperty] private TrackerNotice _trackerNotice = TrackerNotice.Chip;
    [ObservableProperty] private bool _cleanLinks;
    [ObservableProperty] private bool _holdSpamPictures = true;

    public List<Choice<TrackerNotice>> TrackerNoticeChoices { get; } = TrackerText.NoticeChoices.Select(c => new Choice<TrackerNotice>(c.Value, c.Label)).ToList();

    public string BlockTrackersName => TrackerText.BlockName;
    public string BlockTrackersCaption => TrackerText.BlockCaption;
    public string TrackerNoticeName => TrackerText.NoticeName;
    public string CleanLinksName => TrackerText.CleanLinksName;
    public string CleanLinksCaption => TrackerText.CleanLinksCaption;
    public string HoldSpamName => TrackerText.HoldSpamName;
    public string HoldSpamCaption => TrackerText.HoldSpamCaption;
    public string AllowedSendersName => TrackerText.AllowedSendersName;
    /// <summary>What the window behind "Manage…" holds: "Pictures always shown · Trackers allowed".</summary>
    public string AllowedSendersCaption => TrackerText.PicturesPart + " · " + TrackerText.TrackersPart;
    public string ManageText => TrackerText.Manage;

    partial void LoadTrackers(AppSettings c)
    {
        var t = c.Trackers ?? new TrackerSettings();
        _blockTrackers = t.Block;
        _trackerNotice = t.Notice;
        _cleanLinks = t.CleanLinks;
        _holdSpamPictures = t.HoldSpam;
    }

    /// <summary>The four choices into <paramref name="c"/> (the real settings on Save, a copy for the change check).
    /// The lists of senders are not Settings' to save: they stay as they are.</summary>
    partial void TrackersTo(AppSettings c)
    {
        var t = c.Trackers ??= new TrackerSettings();
        t.Block = BlockTrackers;
        t.Notice = TrackerNotice;
        t.CleanLinks = CleanLinks;
        t.HoldSpam = HoldSpamPictures;
    }

    /// <summary>"Manage…" (row 23): the window with both lists of senders. Removing there acts at once.</summary>
    [RelayCommand]
    private void ManageAllowedSenders() => Views.AllowedSendersDialog.Open(Ui.ActiveWindow);
}
