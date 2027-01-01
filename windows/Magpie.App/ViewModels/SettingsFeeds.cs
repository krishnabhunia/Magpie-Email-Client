using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Feeds;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>One line of "Your feeds" in Settings → Feeds: a folder heading or a feed.</summary>
public sealed partial class FeedSettingsLine : ObservableObject
{
    public string Id { get; init; } = "";
    public bool IsFolder { get; init; }
    public bool IsFeed => !IsFolder;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _detail = "";
    [ObservableProperty] private string _letter = "";
    [ObservableProperty] private string _colour = "#64748B";
    [ObservableProperty] private int _depth;
    public System.Windows.Thickness Indent => new(Depth * 18, 0, 0, 0);
    partial void OnDepthChanged(int value) => OnPropertyChanged(nameof(Indent));
}

/// <summary>A choice of a list in Settings → Feeds: the value that is saved and the words shown for it.</summary>
public sealed record FeedChoice(object Value, string Label);

/// <summary>
/// Design RS1 (section 5.2): Settings → Feeds. The four choices wait for Apply like every other setting. The list of
/// feeds does not: adding, editing, removing and reordering a feed act at once, as they do from the sidebar, so the
/// list is left out of the change check. (The switch for the taskbar count is not in the first build.)
/// </summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private bool _feedsShowInSidebar;
    [ObservableProperty] private int _feedsCheckMinutes = 60;
    [ObservableProperty] private int _feedsKeepDays = 30;
    [ObservableProperty] private FeedPictures _feedsPictures = FeedPictures.Default;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(NoFeedsYet))] private int _feedCount;

    public IReadOnlyList<FeedChoice> FeedCheckChoices { get; } = FeedSettings.CheckChoices.Select(m => new FeedChoice(m, FeedText.CheckChoice(m))).ToList();
    public IReadOnlyList<FeedChoice> FeedKeepChoices { get; } = FeedSettings.KeepChoices.Select(d => new FeedChoice(d, FeedText.KeepChoice(d))).ToList();
    public IReadOnlyList<FeedChoice> FeedPictureChoices { get; } = new[] { FeedPictures.Default, FeedPictures.Always, FeedPictures.Never }
        .Select(p => new FeedChoice(p, FeedText.PicturesChoice(p, forOneFeed: false))).ToList();
    public ObservableCollection<FeedSettingsLine> FeedLines { get; } = new();
    public bool NoFeedsYet => FeedCount == 0;

    private bool _feedsShowSaved;
    private bool _feedsListening;

    partial void LoadFeeds(AppSettings c)
    {
        var f = c.Feeds ?? new FeedSettings();
        _feedsShowSaved = _feedsShowInSidebar = f.ShowInSidebar;
        _feedsCheckMinutes = f.CheckMinutes;
        _feedsKeepDays = f.KeepDays;
        _feedsPictures = f.Pictures;
        SyncFeedLines();
        if (_feedsListening) return;
        _feedsListening = true;
        _e.Feeds.Changed += OnFeedsChangedForSettings;
    }

    partial void FeedsTo(AppSettings c)
    {
        var f = c.Feeds ??= new FeedSettings();
        f.ShowInSidebar = FeedsShowInSidebar;
        f.CheckMinutes = FeedsCheckMinutes;
        f.KeepDays = FeedsKeepDays;
        f.Pictures = FeedsPictures;
        if (ReferenceEquals(c, _e.Config)) _feedsShowSaved = f.ShowInSidebar;
    }

    partial void DetachFeeds()
    {
        if (!_feedsListening) return;
        _feedsListening = false;
        _e.Feeds.Changed -= OnFeedsChangedForSettings;
    }

    private void OnFeedsChangedForSettings() => Ui.Post(() =>
    {
        if (!_feedsListening) return;
        // The first feed switches the section on by itself: show that here, and do not count it as a change to apply.
        var live = _e.Config.Feeds.ShowInSidebar;
        if (live != _feedsShowSaved)
        {
            var clean = !HasChanges && Snapshot() == _baseline;
            _feedsShowSaved = live;
            FeedsShowInSidebar = live;
            if (clean) { _baseline = Snapshot(); HasChanges = false; }
        }
        SyncFeedLines();
    });

    /// <summary>Brings "Your feeds" in line with the list, keeping the rows that stay (a drag holds on to its row).</summary>
    private void SyncFeedLines()
    {
        var book = _e.Config.Feeds;
        var wanted = FeedBook.Lines(book);
        for (var i = 0; i < wanted.Count; i++)
        {
            var line = wanted[i];
            var id = line.IsFolder ? "folder:" + line.Folder : line.Feed!.Id;
            var at = -1;
            for (var j = i; j < FeedLines.Count; j++) if (FeedLines[j].Id == id) { at = j; break; }
            FeedSettingsLine row;
            if (at < 0) FeedLines.Insert(i, row = new FeedSettingsLine { Id = id, IsFolder = line.IsFolder });
            else { row = FeedLines[at]; if (at != i) FeedLines.Move(at, i); }
            row.Depth = line.Depth;
            if (line.IsFolder)
            {
                row.Name = line.Folder;
                var n = FeedBook.In(book, line.Folder).Count;
                row.Detail = n == 1 ? "1 feed" : n + " feeds";
            }
            else
            {
                var feed = line.Feed!;
                row.Name = feed.Name;
                row.Letter = FeedBook.Letter(feed.Name);
                row.Colour = FeedBook.Colour(feed);
                row.Detail = feed.Url + " · " + FeedText.CheckChoice(feed.CheckMinutes).ToLowerInvariant();
            }
        }
        while (FeedLines.Count > wanted.Count) FeedLines.RemoveAt(FeedLines.Count - 1);
        FeedCount = book.List.Count;
    }

    private Feed? FeedOf(FeedSettingsLine? line) => line is { IsFolder: false } ? FeedBook.Find(_e.Config.Feeds, line.Id) : null;

    [RelayCommand]
    private void AddFeedHere()
    {
        Views.FeedDialog.Add(Ui.ActiveWindow);
        SyncFeedLines();
    }

    [RelayCommand]
    private void EditFeedLine(FeedSettingsLine? line)
    {
        if (FeedOf(line) is { } feed) Views.FeedDialog.Edit(Ui.ActiveWindow, feed);
        SyncFeedLines();
    }

    [RelayCommand]
    private void RemoveFeedLine(FeedSettingsLine? line)
    {
        if (FeedOf(line) is { } feed) FeedActions.RemoveFeed(feed);
        SyncFeedLines();
    }

    [RelayCommand] private void MoveFeedLineUp(FeedSettingsLine? line) => StepFeedLine(line, -1);
    [RelayCommand] private void MoveFeedLineDown(FeedSettingsLine? line) => StepFeedLine(line, 1);

    /// <summary>One place up or down among the feeds of the same folder.</summary>
    private void StepFeedLine(FeedSettingsLine? line, int by)
    {
        if (line is not { IsFolder: false } || !FeedBook.Step(_e.Config.Feeds, line.Id, by)) return;
        _e.Feeds.Saved();
        SyncFeedLines();
    }

    [RelayCommand]
    private void BringInFeeds()
    {
        FeedActions.BringIn(null);
        SyncFeedLines();
    }

    [RelayCommand] private void SaveFeedList() => FeedActions.SaveList(null);
}
