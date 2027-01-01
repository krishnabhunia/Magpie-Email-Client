using CommunityToolkit.Mvvm.ComponentModel;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.App.ViewModels;

/// <summary>Design FC1, add-on S: Settings → General → Filter chips under the search box. Saved through SaveMoreOptions, so in Snapshot() and SaveCore.</summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private FilterChipsMode _filterChips = FilterChipsMode.Always;

    public List<Choice<FilterChipsMode>> FilterChipsChoices { get; } = SearchChips.SettingChoices.Select(c => new Choice<FilterChipsMode>(c.Mode, c.Label)).ToList();
    public string FilterChipsName => SearchChips.SettingName;
    public string FilterChipsHelp => SearchChips.SettingHelp;

    partial void LoadFilterChips(AppSettings c) => _filterChips = c.Appearance.FilterChips;

    partial void FilterChipsTo(AppSettings c) => c.Appearance.FilterChips = FilterChips;
}
