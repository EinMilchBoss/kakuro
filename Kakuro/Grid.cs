namespace Kakuro;

internal class Grid
{
    private readonly Tile[,] _tiles;
    public Tile this[int row, int column]
    {
        get => _tiles[row, column];
    }

    public int Rows { get; init; }
    public int Columns { get; init; }
    public IReadOnlyList<Constraint> Constraints { get; init; }

    private Grid(Tile[,] tiles, int rows, int columns, IReadOnlyList<Constraint> constraints)
    {
        _tiles = tiles;
        Rows = rows;
        Columns = columns;
        Constraints = constraints;
    }

    /// <summary>
    /// The puzzle must be valid (see <see cref="PuzzleValidator"/>).
    /// </summary>
    public static Grid FromPuzzle(PuzzleDefinition puzzle)
    {
        Tile[,] tiles = CreateTiles(puzzle);

        List<Constraint> constraints = CreateConstraints(tiles, puzzle);

        return new(tiles, puzzle.Rows, puzzle.Columns, constraints);
    }

    private static Tile[,] CreateTiles(PuzzleDefinition puzzle)
    {
        Tile[,] tiles = new Tile[puzzle.Rows, puzzle.Columns];

        for (int row = 0; row < puzzle.Rows; row++)
        {
            for (int column = 0; column < puzzle.Columns; column++)
            {
                tiles[row, column] = new VarTile(row, column);
            }
        }
        foreach (Clue clue in puzzle.Clues)
            tiles[clue.Position.Row, clue.Position.Column] = new SetTile(clue.Position.Row, clue.Position.Column, clue.DownSum, clue.RightSum);

        return tiles;
    }

    private static List<Constraint> CreateConstraints(Tile[,] tiles, PuzzleDefinition puzzle)
    {
        List<Constraint> constraints = [];
        foreach (Clue clue in puzzle.Clues)
        {
            if (clue.RightSum is int rightSum)
                constraints.Add(CreateConstraint(tiles, puzzle, clue, ClueDirection.Right, rightSum));
            if (clue.DownSum is int downSum)
                constraints.Add(CreateConstraint(tiles, puzzle, clue, ClueDirection.Down, downSum));
        }
        return constraints;
    }

    private static Constraint CreateConstraint(
        Tile[,] tiles,
        PuzzleDefinition puzzle,
        Clue clue,
        ClueDirection direction,
        int sum)
    {
        List<VarTile> varTiles = Runs
            .Find(puzzle.Rows, puzzle.Columns, clue, direction, position => tiles[position.Row, position.Column] is SetTile)
            .Select(position => (VarTile)tiles[position.Row, position.Column])
            .ToList();

        return new(sum, varTiles);
    }
}
