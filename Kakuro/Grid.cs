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

    public static Grid FromSetTiles(int rows, int columns, IEnumerable<SetTile> setTiles)
    {
        Tile[,] tiles = CreateTiles(rows, columns, setTiles);

        List<Constraint> constraints = CreateConstraints(tiles, rows, columns, setTiles);

        return new(tiles, rows, columns, constraints);
    }

    private static Tile[,] CreateTiles(int rows, int columns, IEnumerable<SetTile> setTiles)
    {
        Tile[,] tiles = new Tile[rows, columns];

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                tiles[y, x] = new VarTile(x, y);
            }
        }
        foreach (SetTile setTile in setTiles)
            tiles[setTile.Y, setTile.X] = setTile;

        return tiles;
    }

    private static List<Constraint> CreateConstraints(Tile[,] tiles, int rows, int columns, IEnumerable<SetTile> setTiles)
    {
        List<Constraint> constraints = [];
        foreach (SetTile setTile in setTiles)
        {
            if (setTile.RightSum != 0)
                constraints.Add(CreateRightConstraint(tiles, columns, setTile));
            if (setTile.DownSum != 0)
                constraints.Add(CreateDownConstraint(tiles, rows, setTile));
        }
        return constraints;
    }

    private static Constraint CreateRightConstraint(Tile[,] tiles, int columns, SetTile origin) =>
        CreateConstraint(
            columns,
            origin.RightSum,
            origin.X,
            i => tiles[origin.Y, origin.X + i]
        );

    private static Constraint CreateDownConstraint(Tile[,] tiles, int rows, SetTile origin) =>
        CreateConstraint(
            rows,
            origin.DownSum,
            origin.Y,
            i => tiles[origin.Y + i, origin.X]
        );

    private static Constraint CreateConstraint(
        int length,
        int sum,
        int originComponent,
        Func<int, Tile> advance
    )
    {
        List<VarTile> varTiles = [];

        int limit = length - originComponent;
        for (int i = 1; i < limit; i++)
        {
            Tile tile = advance(i);
            if (tile is not VarTile varTile)
                break;

            varTiles.Add(varTile);
        }

        return new(sum, varTiles);
    }
}