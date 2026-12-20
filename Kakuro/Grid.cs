namespace Kakuro;

public class Grid
{
    private readonly Tile[,] _tiles;
    public Tile this[int y, int x]
    {
        get => _tiles[y, x];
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

        for (int y = 0; y < puzzle.Rows; y++)
        {
            for (int x = 0; x < puzzle.Columns; x++)
            {
                tiles[y, x] = new VarTile(x, y);
            }
        }
        foreach (Clue clue in puzzle.Clues)
            tiles[clue.Row, clue.Column] = new SetTile(clue.Column, clue.Row, clue.RightSum, clue.DownSum);

        return tiles;
    }

    private static List<Constraint> CreateConstraints(Tile[,] tiles, PuzzleDefinition puzzle)
    {
        List<Constraint> constraints = [];
        foreach (Clue clue in puzzle.Clues)
        {
            if (clue.RightSum != 0)
                constraints.Add(CreateConstraint(tiles, puzzle, clue, ClueDirection.Right, clue.RightSum));
            if (clue.DownSum != 0)
                constraints.Add(CreateConstraint(tiles, puzzle, clue, ClueDirection.Down, clue.DownSum));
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
            .Find(puzzle.Rows, puzzle.Columns, clue, direction, (row, column) => tiles[row, column] is SetTile)
            .Select(cell => (VarTile)tiles[cell.Row, cell.Column])
            .ToList();

        return new(sum, varTiles);
    }
}
