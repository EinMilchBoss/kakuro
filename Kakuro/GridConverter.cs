namespace Kakuro;

public static class GridConverter
{
    private const int PartsPerLine = 4;
    private const int MinDimensions = 5;

    public static GridConversionResult ParseFromImport(string path, out Grid grid)
    {
        grid = default!;

        List<string> problems = [];

        string[] lines = File.ReadAllLines(path)
            .Select(line => line.Trim())
            .ToArray();

        int dimensionLineIdx = Array.FindIndex(lines, line => !IsLineIgnorable(line));
        if (dimensionLineIdx == -1)
        {
            problems.Add(Problem(1, "The file doesn't contain a line for the dimensions."));
            return new GridConversionResult(problems);
        }

        if (!TryParseDimension(dimensionLineIdx + 1, lines[dimensionLineIdx], problems, out int dimensions))
            return new GridConversionResult(problems);

        Dictionary<(int Y, int X), (SetTile Tile, int LineNumber)> setTiles = [];
        for (int i = dimensionLineIdx + 1; i < lines.Length; i++)
        {
            if (IsLineIgnorable(lines[i]))
                continue;

            int lineNumber = i + 1;
            if (!TryParseSetTile(lineNumber, lines[i], dimensions, problems, out SetTile setTile))
                continue;

            if (!setTiles.TryAdd((setTile.Y, setTile.X), (setTile, lineNumber)))
            {
                int firstLineNumber = setTiles[(setTile.Y, setTile.X)].LineNumber;
                problems.Add(Problem(lineNumber, $"The position y={setTile.Y}, x={setTile.X} is already defined in line {firstLineNumber}."));
            }
        }

        ValidateConstraints(setTiles, dimensions, problems);

        // The grid can only be created from valid tiles and constraints.
        if (problems.Count > 0)
            return new GridConversionResult(problems);

        grid = Grid.FromSetTiles(dimensions, setTiles.Values.Select(v => v.Tile));
        return new GridConversionResult(problems);
    }

    /// <summary>
    /// Each sum of a set tile needs the right amount of var tiles to be reachable with different digits.
    /// </summary>
    private static void ValidateConstraints(
        Dictionary<(int Y, int X), (SetTile Tile, int LineNumber)> setTiles,
        int dimensions,
        List<string> problems)
    {
        foreach (var (tile, lineNumber) in setTiles.Values)
        {
            if (tile.RightSum != 0)
            {
                int length = CountVarTiles(setTiles, tile, dimensions, dy: 0, dx: 1);
                ValidateConstraint(lineNumber, "right", tile.RightSum, length, problems);
            }
            if (tile.DownSum != 0)
            {
                int length = CountVarTiles(setTiles, tile, dimensions, dy: 1, dx: 0);
                ValidateConstraint(lineNumber, "down", tile.DownSum, length, problems);
            }
        }
    }

    private static int CountVarTiles(
        Dictionary<(int Y, int X), (SetTile Tile, int LineNumber)> setTiles,
        SetTile origin,
        int dimensions,
        int dy,
        int dx)
    {
        int count = 0;
        int y = origin.Y + dy;
        int x = origin.X + dx;
        while (y < dimensions && x < dimensions && !setTiles.ContainsKey((y, x)))
        {
            count += 1;
            y += dy;
            x += dx;
        }
        return count;
    }

    private static void ValidateConstraint(int lineNumber, string direction, int sum, int length, List<string> problems)
    {
        // Every constraint must at least have one var tile because
        // the sum can never be reached with no summands.
        if (length == 0)
        {
            problems.Add(Problem(lineNumber, $"The {direction} sum {sum} has no tiles to fill."));
            return;
        }

        // There has to be at least one combination of summands to
        // reach the constraints sum.
        if (PossiblitiesCalculator.CalculatePossibilities(sum, length).Count == 0)
            problems.Add(Problem(lineNumber, $"The {direction} sum {sum} can't be reached with {length} different digits from 1 to 9."));
    }

    private static bool TryParseSetTile(int lineNumber, string line, int dimensions, List<string> problems, out SetTile setTile)
    {
        setTile = default!;

        if (!TryParseLine(lineNumber, line, problems, out int[] values))
            return false;

        int y = values[0];
        int x = values[1];
        int downSum = values[2];
        int rightSum = values[3];

        if (y < 0 || y >= dimensions || x < 0 || x >= dimensions)
        {
            problems.Add(Problem(lineNumber, $"The position y={y}, x={x} is outside of the grid with dimensions {dimensions}."));
            return false;
        }

        setTile = new SetTile(x, y, rightSum, downSum);
        return true;
    }

    /// <summary>
    /// Blank lines and comments can be ignored.
    /// </summary>
    private static bool IsLineIgnorable(string line) =>
        string.IsNullOrEmpty(line) || line.StartsWith('#');

    private static bool TryParseDimension(int lineNumber, string line, List<string> problems, out int dimensions)
    {
        if (!int.TryParse(line, out dimensions) || dimensions < MinDimensions)
        {
            problems.Add(Problem(lineNumber, $"The first line that is not blank or a comment doesn't contain an integer for the dimensions of at least {MinDimensions}."));
            return false;
        }

        return true;
    }

    private static bool TryParseLine(int lineNumber, string line, List<string> problems, out int[] values)
    {
        values = new int[PartsPerLine];

        string[] parts = line.Split(',')
            .Select(part => part.Trim())
            .ToArray();
        if (parts.Length != PartsPerLine)
        {
            problems.Add(Problem(lineNumber, "Does not contain exactly 4 numbers for y, x, downSum, rightSum."));
            return false;
        }

        var allSuccessful = true;
        for (int i = 0; i < PartsPerLine; i++)
        {
            if (!int.TryParse(parts[i], out var value))
            {
                problems.Add(Problem(lineNumber, $"Part {i + 1} is not a valid integer."));
                allSuccessful = false;
                continue;
            }

            values[i] = value;
        }
        return allSuccessful;
    }

    private static string Problem(int line, string message) =>
        $"Line {line}: {message}";
}