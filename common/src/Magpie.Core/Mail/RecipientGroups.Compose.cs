using Magpie.Core.Models;
using Magpie.Core.Settings;
using MimeKit;

namespace Magpie.Core.Mail;

/// <summary>Design RG9: To / Cc / Bcc after a group was added, and how many of its people were new.</summary>
public sealed record GroupMerge(string To, string Cc, string Bcc, int Added, int AlreadyThere, int Own);

/// <summary>Design RG11: what the group chip of an email being written says.</summary>
public enum GroupChipState
{
    /// <summary>No chip: nobody, or one person while one-person emails are not remembered.</summary>
    None,
    /// <summary>"Save as group ▾": people who are no group yet.</summary>
    Offer,
    /// <summary>"Group: Q3 review team ▾".</summary>
    Linked,
    /// <summary>"Group: Q3 review team · changed ▾": someone was added or removed.</summary>
    Changed,
}

/// <summary>
/// Designs RG9–RG11 ("groups in replies and forwards"): adding a group to an email being written, the one-click
/// chips while To is empty, and the chip that saves a new group or updates one. Only the rules and the words live
/// here; the windows are in the apps.
/// </summary>
public static partial class RecipientGroups
{
    public const string GroupsButtonWords = "Groups ▾";
    public const string GroupsButtonTip = "Add everyone in a group to this email";
    public const string ForwardToWords = "Forward to";
    public const string SendToWords = "Send to";
    public const string MoreWords = "More ▾";
    public const string ForwardToGroupWords = "Forward to group";
    public const string SaveAsNewWords = "Save as a new group…";
    public const string UpdateAnotherWords = "Update another group";
    public const string UpdateExistingWords = "Update an existing group";
    public const string AddGroupWords = "Add a group";
    public const string NotAGroupWords = "Not a group for this email";
    public const string SaveAsGroupChip = "Save as group ▾";
    public const string SwitchWords = "Switch";
    public const string UndoWords = "Undo";
    public const string NoPinnedGroups = "No saved groups yet";
    public const int MaxChips = 3;

    // The words of Settings → General → Writing emails → Groups (OP3).
    public const string SettingGroupsButton = "Groups ▾ beside To, Cc and Bcc";
    public const string SettingNamesWhileTyping = "Group names while I type";
    public const string SettingPlacementHeading = "Put the people";
    public const string SettingChips = "Group chips while To is empty";
    public const string SettingForwardToGroup = "“Forward to group” in Forward ▾ and right-click";
    public const string SettingLinkHeading = "Link an email I write to a group";
    public static readonly (GroupPlacement Value, string Label)[] PlacementChoices =
    {
        (GroupPlacement.AsInGroup, "as in the group (To, Cc, Bcc)"),
        (GroupPlacement.ChosenLine, "all on the line I chose"),
    };
    public static readonly (GroupLinkMode Value, string Label)[] LinkChoices =
    {
        (GroupLinkMode.Exact, "when the people are exactly a saved group"),
        (GroupLinkMode.Near, "also when one or two people differ"),
        (GroupLinkMode.Never, "never by itself"),
    };

    /// <summary>People with a real address: a half-typed name ("rah") is not a person yet.</summary>
    private static IEnumerable<MailboxAddress> Real(string line) => People(line).Where(m => (m.Address ?? "").Contains('@'));

    private static HashSet<string> Set(string to, string cc, string bcc) =>
        Real(to).Concat(Real(cc)).Concat(Real(bcc)).Select(m => Norm(m.Address)).ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> Set(RecipientGroup g) => Set(g.To, g.Cc, g.Bcc);

    private static string PeopleWord(int n) => n == 1 ? "1 person" : $"{n} people";

    // ───────────────────────── RG9: add a group to an email ─────────────────────────

    /// <summary>
    /// Adds the people of <paramref name="g"/> to an email's To / Cc / Bcc. Someone already on any line is not added
    /// twice and stays where they are; your own addresses are left out; nobody is removed and what is typed on a line
    /// stays as it is. <paramref name="line"/> ("to", "cc", "bcc") is the line whose Groups ▾ was used.
    /// </summary>
    public static GroupMerge Merge(RecipientGroup g, string to, string cc, string bcc, string line, GroupPlacement placement, IEnumerable<string>? ownAddresses = null)
    {
        to ??= "";
        cc ??= "";
        bcc ??= "";
        var own = (ownAddresses ?? Array.Empty<string>()).Select(Norm).Where(a => a.Length > 0).ToHashSet(StringComparer.Ordinal);
        var there = Set(to, cc, bcc);
        var target = (line ?? "").Trim().ToLowerInvariant() is "cc" or "bcc" ? line!.Trim().ToLowerInvariant() : "to";
        var add = new Dictionary<string, List<string>> { ["to"] = new(), ["cc"] = new(), ["bcc"] = new() };
        int added = 0, already = 0, mine = 0;
        foreach (var (field, text) in new[] { ("to", g.To), ("cc", g.Cc), ("bcc", g.Bcc) })
            foreach (var m in Real(text))
            {
                var address = Norm(m.Address);
                if (own.Contains(address)) { mine++; continue; }
                if (!there.Add(address)) { already++; continue; }
                add[placement == GroupPlacement.ChosenLine ? target : field].Add(m.ToString());
                added++;
            }
        return new GroupMerge(Append(to, add["to"]), Append(cc, add["cc"]), Append(bcc, add["bcc"]), added, already, mine);
    }

    private static string Append(string line, List<string> entries)
    {
        if (entries.Count == 0) return line;
        var head = line.TrimEnd().TrimEnd(',', ';').TrimEnd();
        return (head.Length > 0 ? head + ", " : "") + string.Join(", ", entries);
    }

    /// <summary>"Added 3 people from “Q3 review team” · 2 were already there".</summary>
    public static string MergeText(RecipientGroup g, GroupMerge m)
    {
        var name = DisplayName(g);
        if (m.Added == 0) return m.AlreadyThere > 0 ? $"Everyone in “{name}” is already in this email" : $"“{name}” has nobody to add";
        var text = $"Added {PeopleWord(m.Added)} from “{name}”";
        return m.AlreadyThere == 0 ? text : text + (m.AlreadyThere == 1 ? " · 1 was already there" : $" · {m.AlreadyThere} were already there");
    }

    /// <summary>
    /// Design RG9 B: the groups for what is being typed — a pinned group by its name (a word of it starts with the
    /// text), a recent one by the names or addresses of its people. Pinned first, three at most.
    /// </summary>
    public static IReadOnlyList<GroupSuggestion> Suggest(RecipientGroupSettings s, string typed, int max = 3)
    {
        typed = (typed ?? "").Trim();
        if (typed.Length < 2 || !s.NamesWhileTyping) return Array.Empty<GroupSuggestion>();
        static bool WordStarts(string text, string typed) =>
            text.Split(new[] { ' ', '-', '—', '–', '_', '.', ',', '(', ')', '/', '@', '<', '>', '"' }, StringSplitOptions.RemoveEmptyEntries)
                .Any(w => w.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase));
        var pinned = s.Groups.Where(g => g.Pinned && (g.Name.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase) || WordStarts(g.Name, typed)))
            .OrderByDescending(g => g.Name.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase)).ThenByDescending(g => g.LastUsed);
        var recent = s.Groups.Where(g => !g.Pinned && Real(g.To).Concat(Real(g.Cc)).Concat(Real(g.Bcc)).Any(m => WordStarts(m.Name ?? "", typed) || m.Address.StartsWith(typed, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(g => g.LastUsed);
        return pinned.Concat(recent).Take(Math.Max(0, max))
            .Select(g => new GroupSuggestion(g.Id, DisplayName(g), "group · " + CountText(g), g.Pinned)).ToList();
    }

    // ───────────────────────── RG10: one-click chips while To is empty ─────────────────────────

    /// <summary>The chips under an empty To: the pinned groups used last, then recent ones — three at most.</summary>
    public static IReadOnlyList<RecipientGroup> Chips(RecipientGroupSettings s, int max = MaxChips) =>
        !s.ChipsWhileEmpty ? Array.Empty<RecipientGroup>()
            : s.Groups.Where(g => g.Pinned).OrderByDescending(g => g.LastUsed).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
                .Concat(s.Groups.Where(g => !g.Pinned).OrderByDescending(g => g.LastUsed)).Take(Math.Max(0, max)).ToList();

    /// <summary>The words before the chips: "Forward to" in a forward, "Send to" everywhere else.</summary>
    public static string ChipRowWords(ComposeMode mode) => mode == ComposeMode.Forward ? ForwardToWords : SendToWords;

    /// <summary>
    /// The address a group is normally written from, when it is not the one this email is being written from and can
    /// still send: the forward keeps the email's own account, and one line offers the group's. Null = nothing to offer.
    /// </summary>
    public static (Account Account, string Address)? UsualFrom(RecipientGroup g, IReadOnlyList<Account> accounts, string accountId, string senderAddress)
    {
        var usual = accounts.FirstOrDefault(a => a.Id == g.AccountId && a.Enabled);
        if (usual == null) return null;
        // An address the account can no longer send as is not offered: the account's own address is.
        var address = SenderIdentities.ForAccount(usual).FirstOrDefault(i => string.Equals(i.Address, (g.SenderAddress ?? "").Trim(), StringComparison.OrdinalIgnoreCase))?.Address ?? usual.Email;
        var current = accounts.FirstOrDefault(a => a.Id == accountId);
        var now = string.IsNullOrWhiteSpace(senderAddress) ? current?.Email ?? "" : senderAddress.Trim();
        return usual.Id == accountId && string.Equals(address, now, StringComparison.OrdinalIgnoreCase) ? null : (usual, address);
    }

    /// <summary>"Family usually hears from krishna.home@gmail.com".</summary>
    public static string UsualFromText(RecipientGroup g, string address) => $"{DisplayName(g)} usually hears from {address}";

    // ───────────────────────── RG11: the chip that saves or updates a group ─────────────────────────

    /// <summary>
    /// The saved (pinned) group an email is linked to by itself, by the choice in Settings: its people are exactly the
    /// group's — on whichever of To, Cc and Bcc — or, with "also when one or two people differ", nearly. A recent
    /// group never links by itself: nearly every reply would carry one.
    /// </summary>
    public static RecipientGroup? Match(RecipientGroupSettings s, string to, string cc, string bcc)
    {
        if (s.LinkMode == GroupLinkMode.Never) return null;
        var people = Set(to, cc, bcc);
        if (people.Count < MinToRemember(s)) return null;
        var key = Key(to, cc, bcc);
        var pinned = s.Groups.Where(g => g.Pinned).Select(g => (Group: g, People: Set(g))).ToList();
        var exact = pinned.Where(x => x.People.SetEquals(people))
            .OrderByDescending(x => Key(x.Group) == key).ThenByDescending(x => x.Group.LastUsed).Select(x => x.Group).FirstOrDefault();
        if (exact != null || s.LinkMode != GroupLinkMode.Near) return exact;
        return pinned.Select(x => (x.Group, Shared: x.People.Count(people.Contains), Differ: x.People.Count(a => !people.Contains(a)) + people.Count(a => !x.People.Contains(a))))
            .Where(x => x.Differ <= 2 && x.Shared >= 2 && x.Shared > x.Differ)
            .OrderBy(x => x.Differ).ThenByDescending(x => x.Group.LastUsed).Select(x => x.Group).FirstOrDefault();
    }

    /// <summary>
    /// What differs between a linked group and the email. <paramref name="sameLines"/>: the email was started from the
    /// group itself, so moving someone between To, Cc and Bcc counts (RG4); for a reply or a forward linked by its
    /// people only who is in the email counts — a reply seldom has them on the same lines.
    /// </summary>
    public static GroupChanges LinkChanges(RecipientGroup g, string to, string cc, string bcc, bool sameLines)
    {
        var changes = Compare(g, to, cc, bcc);
        if (!sameLines) changes.Moved.Clear();
        return changes;
    }

    public static GroupChipState ChipState(RecipientGroupSettings s, RecipientGroup? linked, string to, string cc, string bcc, bool sameLines)
    {
        if (linked != null) return LinkChanges(linked, to, cc, bcc, sameLines).Any ? GroupChipState.Changed : GroupChipState.Linked;
        return Set(to, cc, bcc).Count >= MinToRemember(s) ? GroupChipState.Offer : GroupChipState.None;
    }

    public static string ChipText(GroupChipState state, RecipientGroup? linked) => state switch
    {
        GroupChipState.Linked when linked != null => $"Group: {DisplayName(linked)} ▾",
        GroupChipState.Changed when linked != null => $"Group: {DisplayName(linked)} · changed ▾",
        GroupChipState.Offer => SaveAsGroupChip,
        _ => "",
    };

    /// <summary>"+1 −1" beside Update “…”: how many people the update adds and takes out.</summary>
    public static string ChangeBadge(GroupChanges changes)
    {
        var parts = new List<string>();
        if (changes.Added.Count > 0) parts.Add("+" + changes.Added.Count);
        if (changes.Removed.Count > 0) parts.Add("−" + changes.Removed.Count);
        if (parts.Count == 0 && changes.Moved.Count > 0) parts.Add("moved " + changes.Moved.Count);
        return string.Join(" ", parts);
    }

    /// <summary>"Save these 4 people as a group…"; "Save this person as a group…" for one.</summary>
    public static string SavePeopleWords(string to, string cc, string bcc)
    {
        var n = Set(to, cc, bcc).Count;
        return n == 1 ? "Save this person as a group…" : $"Save these {n} people as a group…";
    }

    public static string UpdateQuestion(RecipientGroup g) => $"Update “{DisplayName(g)}” with these recipients?";
    public static string UpdatedText(RecipientGroup g) => $"Updated “{DisplayName(g)}”";
    public static string SavedText(RecipientGroup g) => $"Saved the group “{DisplayName(g)}”";

    /// <summary>
    /// The lines of "Update “Family” with these recipients?": who would be added, who removed, and who stays — by
    /// first name where there is one. Only the kinds that apply.
    /// </summary>
    public static IReadOnlyList<(string Kind, string Text)> UpdateLines(RecipientGroup g, string to, string cc, string bcc)
    {
        static List<MailboxAddress> Once(IEnumerable<MailboxAddress> people)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return people.Where(m => seen.Add(Norm(m.Address))).ToList();
        }
        var before = Once(Real(g.To).Concat(Real(g.Cc)).Concat(Real(g.Bcc)));
        var after = Once(Real(to).Concat(Real(cc)).Concat(Real(bcc)));
        var was = before.Select(m => Norm(m.Address)).ToHashSet(StringComparer.Ordinal);
        var now = after.Select(m => Norm(m.Address)).ToHashSet(StringComparer.Ordinal);
        var lines = new List<(string, string)>();
        void Line(string kind, IEnumerable<MailboxAddress> people)
        {
            var names = people.Select(Short).ToList();
            if (names.Count > 0) lines.Add((kind, string.Join(", ", names)));
        }
        Line("Added", after.Where(m => !was.Contains(Norm(m.Address))));
        Line("Removed", before.Where(m => !now.Contains(Norm(m.Address))));
        Line("Stay", after.Where(m => was.Contains(Norm(m.Address))));
        return lines;
    }

    /// <summary>Undo of an update: the group is put back exactly as <paramref name="before"/> (a copy taken first).</summary>
    public static void Restore(RecipientGroupSettings s, RecipientGroup before)
    {
        s.Groups.RemoveAll(g => g.Id == before.Id);
        s.Groups.Add(before.Clone());
    }

    /// <summary>The pinned groups a chip's "Update another group ▸" lists: every one but the linked group.</summary>
    public static IReadOnlyList<RecipientGroup> UpdateChoices(RecipientGroupSettings s, RecipientGroup? linked) =>
        Pinned(s).Where(g => g.Id != linked?.Id).ToList();
}
