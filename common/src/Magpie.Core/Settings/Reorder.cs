namespace Magpie.Core.Settings;

/// <summary>
/// Design DR1 (OP2): how the ordered lists in Settings are moved with the mouse. The ↑ ↓ buttons and Alt+↑ / Alt+↓
/// work with every choice except that <see cref="WholeRow"/> hides the buttons.
/// </summary>
public enum ReorderStyle
{
    /// <summary>A grip at the left of each row; the ↑ ↓ buttons stay (the default).</summary>
    Grip = 0,
    /// <summary>The whole row is the handle; no ↑ ↓ buttons.</summary>
    WholeRow = 1,
    /// <summary>The grip and the buttons, and the buttons of the preview strip can be dragged too.</summary>
    GripAndPreview = 2,
}

/// <summary>Design DR1: the arithmetic of dragging a row to a new place, kept apart from the mouse so it can be tested.</summary>
public static class Reorder
{
    public const string GripTip = "Drag to move · Alt+↑ / Alt+↓";

    public static readonly (ReorderStyle Style, string Label)[] Choices =
    {
        (ReorderStyle.Grip, "Grip handle; ↑ ↓ stay (default)"),
        (ReorderStyle.WholeRow, "Drag the whole row; no ↑ ↓"),
        (ReorderStyle.GripAndPreview, "Grip handle, ↑ ↓, and drag in the preview"),
    };

    public static bool ShowsGrip(ReorderStyle s) => s != ReorderStyle.WholeRow;
    public static bool ShowsArrows(ReorderStyle s) => s != ReorderStyle.WholeRow;
    public static bool PreviewDrag(ReorderStyle s) => s == ReorderStyle.GripAndPreview;

    /// <summary>
    /// The gap the pointer is over: 0 = before the first row … n = after the last. <paramref name="middles"/> are the
    /// middle of each row along the list (top to bottom, or left to right), <paramref name="pointer"/> is on the same axis.
    /// </summary>
    public static int Gap(IReadOnlyList<double> middles, double pointer)
    {
        var gap = 0;
        while (gap < middles.Count && pointer > middles[gap]) gap++;
        return gap;
    }

    /// <summary>The index a row ends at when it is dropped into <paramref name="gap"/> (see <see cref="Gap"/>).</summary>
    public static int IndexAfterDrop(int from, int gap, int count)
    {
        if (count <= 0) return 0;
        var to = gap > from ? gap - 1 : gap;
        return Math.Clamp(to, 0, count - 1);
    }

    /// <summary>How many one-step moves take a row from <paramref name="from"/> to <paramref name="to"/>: below zero = up, above = down.</summary>
    public static int Steps(int from, int to) => to - from;

    /// <summary>
    /// A drop in a preview strip that shows only some rows: the row dragged should land just before the row shown at
    /// the gap (or just after the last shown one). All three are indexes in the full list; returns the index to end at.
    /// </summary>
    public static int IndexBesideShown(int from, int? before, int? after, int count)
    {
        if (count <= 0) return 0;
        int to;
        if (before is { } b) to = from < b ? b - 1 : b;
        else if (after is { } a) to = from < a ? a : a + 1;
        else to = from;
        return Math.Clamp(to, 0, count - 1);
    }
}
