using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Core.Storage;

namespace Magpie.App.ViewModels;

/// <summary>
/// Design FC1 (queue 59): the filter chips under the search box. Every rule and word is Core's
/// (<see cref="SearchChips"/>); this part only knows what the list is showing.
/// </summary>
public partial class MainViewModel
{
    /// <summary>Your accounts, for account: words. Every search the list makes is parsed with them.</summary>
    public IReadOnlyList<(string Id, string Email)> SearchAccounts => _e.Accounts.Select(a => (a.Id, a.Email)).ToList();

    private SearchQuery ParseSearch(string? text) => SearchQuery.Parse(text, SearchAccounts);

    /// <summary>The chips are for lists of emails: not the person list, Scheduled or a feed.</summary>
    public bool ChipsApply => !IsPersonView && !IsScheduledView && !IsFeedView;

    /// <summary>The chips for what the search box (and the open saved view) holds, Unread last.</summary>
    public IReadOnlyList<ChipState> ChipStates()
    {
        var view = Current?.SavedView;
        return SearchChips.State(SearchText, SearchAccounts, view?.Query, view?.AccountId, view?.Name, ChipNameOf);
    }

    /// <summary>The name on a From / To chip: only for a whole address Magpie knows.</summary>
    private string? ChipNameOf(string value)
    {
        if (!value.Contains('@')) return null;
        var hit = _e.Contacts.Suggest(value, 1).FirstOrDefault(s => s.Address.Equals(value, StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrWhiteSpace(hit?.Name) ? null : hit.Name;
    }

    public bool ChipRowShown(bool hasKeyboard, bool anyLit) =>
        ChipsApply && SearchChips.ShowsRow(_e.Config.Appearance.FilterChips, hasKeyboard, SearchText, anyLit);

    /// <summary>The Account chip shows only with two or more accounts.</summary>
    public IReadOnlyList<ChipKind> ChipRow => SearchChips.Row(_e.Accounts.Count);

    /// <summary>The grey line under the row: where Magpie is looking. Empty while the box holds no words.</summary>
    public string ChipScopeLine
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SearchText) || Current is not { } nav || !ChipsApply) return "";
            return nav.SavedView is { } view ? SearchChips.ScopeLine(SearchChips.Scope.View, view.Name)
                : nav.Kind == NavKind.Inbox ? SearchChips.ScopeLine(SearchChips.Scope.Everywhere, "")
                : SearchChips.ScopeLine(SearchChips.Scope.Folder, nav.Label);
        }
    }

    /// <summary>Unread beside the folder name is lit by its own switch and by is:unread in the box (design FC1, U-a).</summary>
    public bool UnreadLit => UnreadOnly || ParseSearch(SearchText).Unread;

    /// <summary>The Unread button: is:unread in the box is taken out; otherwise the switch turns.</summary>
    public void ToggleUnread()
    {
        if (ParseSearch(SearchText).Unread) { SearchText = SearchChips.Clear(SearchText, ChipKind.Unread); UnreadOnly = false; }
        else UnreadOnly = !UnreadOnly;
        OnPropertyChanged(nameof(UnreadLit));
    }

    /// <summary>Has attachment, Pinned: one click on, one click off.</summary>
    public void ToggleChip(ChipKind kind) => SearchText = SearchChips.Toggle(SearchText, kind);

    public void ClearChip(ChipKind kind) => SearchText = SearchChips.Clear(SearchText, kind);
    public void SetChipPerson(ChipKind kind, string value) => SearchText = SearchChips.SetPerson(SearchText, kind, value);
    public void SetChipDate(string word) => SearchText = SearchChips.SetDate(SearchText, word);
    public void SetChipRange(DateTime? from, DateTime? to) => SearchText = SearchChips.SetRange(SearchText, from, to);
    public void SetChipAccount(string? email) => SearchText = SearchChips.SetAccount(SearchText, email);

    /// <summary>What Save view… starts with: everything that is lit.</summary>
    public ChipSave ChipWordsToSave()
    {
        var view = Current?.SavedView;
        var everywhere = !string.IsNullOrWhiteSpace(SearchText) && Current?.Kind == NavKind.Inbox || view is { InboxOnly: false };
        return SearchChips.WordsToSave(SearchText, SearchAccounts, view?.Query, view?.AccountId, UnreadOnly, everywhere);
    }

    /// <summary>People for the From / To box: the sender of the open email first, then who Magpie knows.</summary>
    public List<ContactSuggestion> ChipPeople(string typed) => _e.Contacts.Suggest(typed, 6);
}
