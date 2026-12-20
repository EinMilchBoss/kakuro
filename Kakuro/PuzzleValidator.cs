namespace Kakuro;

public static class PuzzleValidator
{
    /// <summary>
    /// Checks the puzzle. Errors make the puzzle unsolvable or ill-defined, warnings don't.
    /// </summary>
    public static IReadOnlyList<PuzzleIssue> Validate(PuzzleDefinition puzzle)
    {
        List<PuzzleIssue> issues = [];

        if (!PuzzleLimits.IsValidSize(puzzle.Rows) || !PuzzleLimits.IsValidSize(puzzle.Columns))
        {
            issues.Add(new(
                IssueSeverity.Error,
                null,
                null,
                null,
                $"The size of {puzzle.Rows} rows and {puzzle.Columns} columns is invalid, each must be from {PuzzleLimits.MinSize} to {PuzzleLimits.MaxSize}."));
            return issues;
        }

        List<Clue> clues = SelectUsableClues(puzzle, issues);
        HashSet<(int Row, int Column)> blackCells = clues
            .Select(clue => (clue.Row, clue.Column))
            .ToHashSet();

        HashSet<(int Row, int Column)> coveredCells = [];
        foreach (Clue clue in clues)
        {
            if (clue.RightSum != 0)
                ValidateRun(puzzle, clue, ClueDirection.Right, clue.RightSum, blackCells, coveredCells, issues);
            if (clue.DownSum != 0)
                ValidateRun(puzzle, clue, ClueDirection.Down, clue.DownSum, blackCells, coveredCells, issues);
        }

        AddUncoveredCellWarnings(puzzle, blackCells, coveredCells, issues);

        return issues;
    }

    /// <summary>
    /// Clues outside of the grid and further clues at an already used position can't be analysed.
    /// </summary>
    private static List<Clue> SelectUsableClues(PuzzleDefinition puzzle, List<PuzzleIssue> issues)
    {
        List<Clue> usable = [];
        HashSet<(int Row, int Column)> positions = [];

        foreach (Clue clue in puzzle.Clues)
        {
            if (clue.Row < 0 || clue.Row >= puzzle.Rows || clue.Column < 0 || clue.Column >= puzzle.Columns)
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    clue.Row,
                    clue.Column,
                    null,
                    $"The position y={clue.Row}, x={clue.Column} is outside of the grid with {puzzle.Rows} rows and {puzzle.Columns} columns."));
                continue;
            }

            if (!positions.Add((clue.Row, clue.Column)))
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    clue.Row,
                    clue.Column,
                    null,
                    $"The position y={clue.Row}, x={clue.Column} is already defined."));
                continue;
            }

            usable.Add(clue);
        }

        return usable;
    }

    private static void ValidateRun(
        PuzzleDefinition puzzle,
        Clue clue,
        ClueDirection direction,
        int sum,
        HashSet<(int Row, int Column)> blackCells,
        HashSet<(int Row, int Column)> coveredCells,
        List<PuzzleIssue> issues)
    {
        List<(int Row, int Column)> run = Runs.Find(
            puzzle.Rows,
            puzzle.Columns,
            clue,
            direction,
            (row, column) => blackCells.Contains((row, column)));
        coveredCells.UnionWith(run);

        string name = direction.ToString().ToLowerInvariant();

        // Every clue must at least have one white cell because
        // the sum can never be reached with no summands.
        if (run.Count == 0)
        {
            issues.Add(new(IssueSeverity.Error, clue.Row, clue.Column, direction, $"The {name} sum {sum} has no tiles to fill."));
            return;
        }

        // There has to be at least one combination of summands to reach the sum.
        if (PossiblitiesCalculator.CalculatePossibilities(sum, run.Count).Count == 0)
        {
            issues.Add(new(
                IssueSeverity.Error,
                clue.Row,
                clue.Column,
                direction,
                $"The {name} sum {sum} can't be reached with {run.Count} different digits from 1 to 9."));
        }
    }

    private static void AddUncoveredCellWarnings(
        PuzzleDefinition puzzle,
        HashSet<(int Row, int Column)> blackCells,
        HashSet<(int Row, int Column)> coveredCells,
        List<PuzzleIssue> issues)
    {
        for (int row = 0; row < puzzle.Rows; row++)
        {
            for (int column = 0; column < puzzle.Columns; column++)
            {
                if (blackCells.Contains((row, column)) || coveredCells.Contains((row, column)))
                    continue;

                issues.Add(new(
                    IssueSeverity.Warning,
                    row,
                    column,
                    null,
                    $"The tile at y={row}, x={column} is not part of any sum and will stay empty."));
            }
        }
    }
}
