namespace Kakuro;

/// <summary>
/// Finds the white cells a clue applies to. 
/// </summary>
internal static class Runs
{
    /// <summary>
    /// The run starts next to the clue and ends at a black cell or the border of the grid.
    /// </summary>
    public static List<(int Row, int Column)> Find(
        int rows,
        int columns,
        Clue clue,
        ClueDirection direction,
        Func<int, int, bool> isBlack)
    {
        int rowStep = direction == ClueDirection.Down ? 1 : 0;
        int columnStep = 1 - rowStep;

        List<(int Row, int Column)> cells = [];
        int row = clue.Row + rowStep;
        int column = clue.Column + columnStep;
        while (row < rows && column < columns && !isBlack(row, column))
        {
            cells.Add((row, column));
            row += rowStep;
            column += columnStep;
        }
        return cells;
    }
}
