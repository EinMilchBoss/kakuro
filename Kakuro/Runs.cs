namespace Kakuro;

internal static class Runs
{
    /// <summary>
    /// Finds the positions of the white cells a clue applies to in the given direction.
    /// The run starts next to the clue and ends at a black cell or the border of the grid.
    /// </summary>
    public static List<Position> Find(
        int rows,
        int columns,
        Clue clue,
        ClueDirection direction,
        Func<Position, bool> isBlack)
    {
        int rowStep = direction == ClueDirection.Down ? 1 : 0;
        int columnStep = 1 - rowStep;

        List<Position> positions = [];
        Position position = new(clue.Position.Row + rowStep, clue.Position.Column + columnStep);
        while (position.Row < rows && position.Column < columns && !isBlack(position))
        {
            positions.Add(position);
            position = new(position.Row + rowStep, position.Column + columnStep);
        }
        return positions;
    }
}
