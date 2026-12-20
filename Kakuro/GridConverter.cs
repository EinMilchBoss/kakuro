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

        List<SetTile> setTiles = [];
        for (int i = dimensionLineIdx + 1; i < lines.Length; i++)
        {
            if (IsLineIgnorable(lines[i]))
                continue;

            if (TryParseSetTile(i + 1, lines[i], dimensions, problems, out SetTile setTile))
                setTiles.Add(setTile);
        }

        grid = Grid.FromSetTiles(dimensions, setTiles);
        return new GridConversionResult(problems);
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