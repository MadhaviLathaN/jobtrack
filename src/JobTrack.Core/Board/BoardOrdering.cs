using JobTrack.Core.Entities;

namespace JobTrack.Core.Board;

/// <summary>
/// Card ordering on the board. Positions in each column are always 0..n-1 with no gaps.
/// Pure logic: it only changes Status and Position on the objects it is given.
/// </summary>
public static class BoardOrdering
{
    /// <summary>
    /// Moves <paramref name="card"/> to <paramref name="targetStatus"/> at <paramref name="position"/>
    /// (clamped to the column's bounds) and renumbers the columns involved.
    /// </summary>
    /// <param name="card">The card being moved.</param>
    /// <param name="sourceColumn">All cards currently in the card's column, including the card.</param>
    /// <param name="targetColumn">All cards currently in the target column. The same list as
    /// <paramref name="sourceColumn"/> when moving within one column.</param>
    public static void Move(
        Application card,
        IReadOnlyList<Application> sourceColumn,
        IReadOnlyList<Application> targetColumn,
        ApplicationStatus targetStatus,
        int position)
    {
        var source = Ordered(sourceColumn).Where(a => a != card).ToList();
        var target = ReferenceEquals(sourceColumn, targetColumn) || card.Status == targetStatus
            ? source
            : Ordered(targetColumn).Where(a => a != card).ToList();

        target.Insert(Math.Clamp(position, 0, target.Count), card);
        card.Status = targetStatus;

        Renumber(source);
        if (!ReferenceEquals(source, target))
            Renumber(target);
    }

    /// <summary>Closes the gap a removed card leaves in its column.</summary>
    public static void Remove(Application card, IReadOnlyList<Application> column) =>
        Renumber(Ordered(column).Where(a => a != card).ToList());

    /// <summary>The position a new card gets: the end of its column.</summary>
    public static int NextPosition(IReadOnlyCollection<Application> column) => column.Count;

    private static IEnumerable<Application> Ordered(IEnumerable<Application> column) =>
        column.OrderBy(a => a.Position).ThenBy(a => a.CreatedAt);

    private static void Renumber(List<Application> column)
    {
        for (var i = 0; i < column.Count; i++)
            column[i].Position = i;
    }
}
