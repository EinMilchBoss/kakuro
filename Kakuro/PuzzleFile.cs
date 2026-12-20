using System.Globalization;
using System.Text;

namespace Kakuro;

public sealed record PuzzleParseResult(PuzzleDefinition? Puzzle, IReadOnlyList<string> Problems)
{
    public bool IsSuccess => Puzzle is not null && Problems.Count == 0;
}

public static class PuzzleFile
{
    private const int PartsPerLine = 4;

    public static PuzzleParseResult Parse(string text)
    {
        List<string> problems = [];

        string[] lines = text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None)
            .Select(line => line.Trim())
            .ToArray();

        int sizeLineIdx = Array.FindIndex(lines, line => !IsLineIgnorable(line));
        if (sizeLineIdx == -1)
        {
            problems.Add(Problem(1, "The file doesn't contain a line for the size."));
            return new PuzzleParseResult(null, problems);
        }

        if (!TryParseSize(sizeLineIdx + 1, lines[sizeLineIdx], problems, out int rows, out int columns))
            return new PuzzleParseResult(null, problems);

        List<Clue> clues = [];
        Dictionary<Position, int> lineNumbers = [];
        for (int i = sizeLineIdx + 1; i < lines.Length; i++)
        {
            if (IsLineIgnorable(lines[i]))
                continue;

            int lineNumber = i + 1;
            if (!TryParseClue(lineNumber, lines[i], rows, columns, problems, out Clue clue))
                continue;

            if (!lineNumbers.TryAdd(clue.Position, lineNumber))
            {
                int firstLineNumber = lineNumbers[clue.Position];
                problems.Add(Problem(lineNumber, $"The position y={clue.Position.Row}, x={clue.Position.Column} is already defined in line {firstLineNumber}."));
                continue;
            }

            clues.Add(clue);
        }

        PuzzleDefinition puzzle = new(rows, columns, clues);
        problems.AddRange(ValidatePuzzle(puzzle, lineNumbers));

        // A puzzle is only returned if it is valid.
        return problems.Count > 0
            ? new PuzzleParseResult(null, problems)
            : new PuzzleParseResult(puzzle, problems);
    }

    /// <summary>
    /// Writes the size as "rows,columns" and then every clue, sorted by row and column.
    /// Clues without sums are written as well, because every position that is not listed is a white cell.
    /// A missing sum is written as 0.
    /// The puzzle is written as it is, without validating it.
    /// </summary>
    public static string Serialize(PuzzleDefinition puzzle)
    {
        StringBuilder sb = new();
        sb.AppendLine(CultureInfo.InvariantCulture, $"{puzzle.Rows},{puzzle.Columns}");

        IEnumerable<Clue> sortedClues = puzzle.Clues
            .OrderBy(clue => clue.Position.Row)
            .ThenBy(clue => clue.Position.Column);
        foreach (Clue clue in sortedClues)
            sb.AppendLine(CultureInfo.InvariantCulture, $"{clue.Position.Row},{clue.Position.Column},{clue.DownSum ?? 0},{clue.RightSum ?? 0}");

        return sb.ToString();
    }

    /// <summary>
    /// The problems of the puzzle are reported at the line of the clue they belong to.
    /// </summary>
    private static IEnumerable<string> ValidatePuzzle(
        PuzzleDefinition puzzle,
        Dictionary<Position, int> lineNumbers)
    {
        return PuzzleValidator.Validate(puzzle)
            .Where(issue => issue.Severity == IssueSeverity.Error)
            .Select(issue => issue.Position is Position position && lineNumbers.TryGetValue(position, out int line)
                ? (LineNumber: line, issue.Message)
                : (LineNumber: 0, issue.Message))
            .OrderBy(problem => problem.LineNumber)
            .Select(problem => problem.LineNumber > 0
                ? Problem(problem.LineNumber, problem.Message)
                : problem.Message);
    }

    private static bool TryParseClue(int lineNumber, string line, int rows, int columns, List<string> problems, out Clue clue)
    {
        clue = default!;

        if (!TryParseLine(lineNumber, line, problems, out int[] values))
            return false;

        int y = values[0];
        int x = values[1];
        int downSum = values[2];
        int rightSum = values[3];

        if (y < 0 || y >= rows || x < 0 || x >= columns)
        {
            problems.Add(Problem(lineNumber, $"The position y={y}, x={x} is outside of the grid with {rows} rows and {columns} columns."));
            return false;
        }

        clue = new Clue(new Position(y, x), ToSum(downSum), ToSum(rightSum));
        return true;

        // The file format uses 0 for a missing sum.
        static int? ToSum(int value) => value == 0 ? null : value;
    }

    /// <summary>
    /// Blank lines and comments can be ignored.
    /// </summary>
    private static bool IsLineIgnorable(string line) =>
        string.IsNullOrEmpty(line) || line.StartsWith('#');

    /// <summary>
    /// The size is either one integer for a square grid or "rows,columns".
    /// </summary>
    private static bool TryParseSize(int lineNumber, string line, List<string> problems, out int rows, out int columns)
    {
        rows = 0;
        columns = 0;

        string[] parts = line.Split(',')
            .Select(part => part.Trim())
            .ToArray();

        bool parsed = false;
        if (parts.Length == 1)
        {
            parsed = int.TryParse(parts[0], out rows);
            columns = rows;
        }
        else if (parts.Length == 2)
        {
            parsed = int.TryParse(parts[0], out rows) && int.TryParse(parts[1], out columns);
        }

        if (!parsed || !PuzzleLimits.IsValidSize(rows) || !PuzzleLimits.IsValidSize(columns))
        {
            problems.Add(Problem(lineNumber, $"The first line that is not blank or a comment must contain the size of the grid, either one integer or \"rows,columns\", each from {PuzzleLimits.MinSize} to {PuzzleLimits.MaxSize}."));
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
