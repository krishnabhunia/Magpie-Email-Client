namespace Magpie.Core.Models;

/// <summary>Deterministic local palette matching. Every entered word must match a title, alias or hint.</summary>
public static class WorkspaceCommandSearch
{
    public static bool Matches(string query, string title, string details, string aliases)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var text = title + " " + details + " " + aliases;
        return words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Where a matching command goes in the list: 0 when every entered word is in the command's own name, 1 when a
    /// word is found only in its hint or its other words. The palette lists 0 before 1 and keeps its own order inside
    /// each, so "update" puts "Update or downgrade" above commands that only mention updating, and Enter runs it.
    /// With nothing entered every command is 0: the list stays as it is.
    /// </summary>
    public static int Rank(string query, string title)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.All(word => title.Contains(word, StringComparison.OrdinalIgnoreCase)) ? 0 : 1;
    }
}
