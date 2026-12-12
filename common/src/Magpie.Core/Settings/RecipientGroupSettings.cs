namespace Magpie.Core.Settings;

/// <summary>Designs RG1–RG5: the people of one email, kept so a new email to the same To / Cc / Bcc is one click away.</summary>
public sealed class RecipientGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    /// <summary>The name of a pinned group; empty for a recent one (shown as "Rahul, Anita +3").</summary>
    public string Name { get; set; } = "";
    /// <summary>Pinned groups stay for good; recent ones are the last <see cref="RecipientGroupSettings.MaxRecent"/>.</summary>
    public bool Pinned { get; set; }
    public string AccountId { get; set; } = "";
    /// <summary>The "send as" address used last time; empty = the account's own.</summary>
    public string SenderAddress { get; set; } = "";
    public string To { get; set; } = "";
    public string Cc { get; set; } = "";
    public string Bcc { get; set; } = "";
    public DateTimeOffset LastUsed { get; set; }
    /// <summary>The subject of the email it was last used for (only to tell recent groups apart).</summary>
    public string LastSubject { get; set; } = "";
    /// <summary>False after "Don't ask again for this group" (RG4).</summary>
    public bool AskOnChange { get; set; } = true;

    public RecipientGroup Clone() => (RecipientGroup)MemberwiseClone();
}

/// <summary>Design RG9: where a group's people go when the group is added to an email being written.</summary>
public enum GroupPlacement
{
    /// <summary>Its To people to To, its Cc to Cc, its Bcc to Bcc.</summary>
    AsInGroup,
    /// <summary>Everyone onto the line whose Groups ▾ was used.</summary>
    ChosenLine,
}

/// <summary>Design RG11: when an email being written is linked to a saved group by itself.</summary>
public enum GroupLinkMode
{
    /// <summary>When its people are exactly those of a saved group.</summary>
    Exact,
    /// <summary>Also when one or two people differ.</summary>
    Near,
    /// <summary>Never by itself; the group is picked from the chip.</summary>
    Never,
}

/// <summary>Kept in settings.json on this computer only; never the subject, the text or the attachments of an email.</summary>
public sealed class RecipientGroupSettings
{
    public const int MaxRecent = 20;
    public const int MaxPinned = 200;

    /// <summary>Design RG1 A: every email sent to two or more people is kept as a recent group.</summary>
    public bool KeepRecent { get; set; } = true;
    /// <summary>Design RG8: also keep an email to one person as a recent group. Off = two or more people, as before.</summary>
    public bool RememberSingle { get; set; }
    /// <summary>Design RG6: the icon of saved groups — "pin" (default), "bookmark" or "arrow".</summary>
    public string Icon { get; set; } = "pin";
    /// <summary>Design RG6: icons on every group line (New message ▾, Contacts → Groups). Off = only "Save recipients as group…".</summary>
    public bool IconsEverywhere { get; set; } = true;
    /// <summary>Design RG7 B: tick boxes on the Contacts page, for "New group from selected". Off = type or paste only.</summary>
    public bool ContactTickBoxes { get; set; }
    /// <summary>Design RG9 A: "Groups ▾" beside To, Cc and Bcc in every window you write in.</summary>
    public bool GroupsButton { get; set; } = true;
    /// <summary>Design RG9 B: group names in the list that opens while a name is typed.</summary>
    public bool NamesWhileTyping { get; set; } = true;
    /// <summary>Design RG9: where the people of an added group go.</summary>
    public GroupPlacement Placement { get; set; } = GroupPlacement.AsInGroup;
    /// <summary>Design RG10 A: one-click group chips under To while it is empty.</summary>
    public bool ChipsWhileEmpty { get; set; } = true;
    /// <summary>Design RG10 B: "Forward to group" under Forward ▾ and in the right-click menu. Off after the update.</summary>
    public bool ForwardToGroup { get; set; }
    /// <summary>Design RG11: when an email you write is linked to a saved group.</summary>
    public GroupLinkMode LinkMode { get; set; } = GroupLinkMode.Exact;
    public List<RecipientGroup> Groups { get; set; } = new();

    public void Normalise()
    {
        Groups ??= new();
        if (!Enum.IsDefined(Placement)) Placement = GroupPlacement.AsInGroup;
        if (!Enum.IsDefined(LinkMode)) LinkMode = GroupLinkMode.Exact;
        Icon = (Icon ?? "").Trim().ToLowerInvariant() is "bookmark" or "arrow" ? Icon!.Trim().ToLowerInvariant() : "pin";
        Groups.RemoveAll(g => g == null);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var g in Groups)
        {
            if (string.IsNullOrWhiteSpace(g.Id) || !seen.Add(g.Id)) { g.Id = Guid.NewGuid().ToString("N"); seen.Add(g.Id); }
            g.Name = (g.Name ?? "").Trim();
            g.AccountId ??= "";
            g.SenderAddress ??= "";
            g.To ??= "";
            g.Cc ??= "";
            g.Bcc ??= "";
            g.LastSubject ??= "";
            if (g.Pinned && g.Name.Length == 0) g.Pinned = false;   // a pinned group always has a name
        }
        Groups.RemoveAll(g => string.IsNullOrWhiteSpace(g.To + g.Cc + g.Bcc));
        Trim();
    }

    /// <summary>Keeps every pinned group (up to <see cref="MaxPinned"/>) and the newest <see cref="MaxRecent"/> recent ones.</summary>
    public void Trim()
    {
        var keep = Groups.Where(g => g.Pinned).OrderByDescending(g => g.LastUsed).Take(MaxPinned)
            .Concat(Groups.Where(g => !g.Pinned).OrderByDescending(g => g.LastUsed).Take(MaxRecent)).ToHashSet();
        Groups.RemoveAll(g => !keep.Contains(g));
    }
}
