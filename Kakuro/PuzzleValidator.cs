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
                $"The size of {puzzle.Rows} rows and {puzzle.Columns} columns is invalid, each must be from {PuzzleLimits.MinSize} to {PuzzleLimits.MaxSize}."));
            return issues;
        }

        List<Clue> clues = SelectUsableClues(puzzle, issues);
        HashSet<Position> blackCells = clues
            .Select(clue => clue.Position)
            .ToHashSet();

        HashSet<Position> coveredCells = [];
        foreach (Clue clue in clues)
        {
            if (clue.RightSum is int rightSum)
                ValidateRun(puzzle, clue, ClueDirection.Right, rightSum, blackCells, coveredCells, issues);
            if (clue.DownSum is int downSum)
                ValidateRun(puzzle, clue, ClueDirection.Down, downSum, blackCells, coveredCells, issues);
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
        HashSet<Position> positions = [];

        foreach (Clue clue in puzzle.Clues)
        {
            Position position = clue.Position;
            if (position.Row < 0 || position.Row >= puzzle.Rows || position.Column < 0 || position.Column >= puzzle.Columns)
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    $"The position y={position.Row}, x={position.Column} is outside of the grid with {puzzle.Rows} rows and {puzzle.Columns} columns.",
                    position));
                continue;
            }

            if (!positions.Add(position))
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    $"The position y={position.Row}, x={position.Column} is already defined.",
                    position));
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
        HashSet<Position> blackCells,
        HashSet<Position> coveredCells,
        List<PuzzleIssue> issues)
    {
        List<Position> run = Runs.Find(puzzle.Rows, puzzle.Columns, clue, direction, blackCells.Contains);
        coveredCells.UnionWith(run);

        string name = direction.ToString().ToLowerInvariant();

        // Every clue must at least have one white cell because
        // the sum can never be reached with no summands.
        if (run.Count == 0)
        {
            issues.Add(new(IssueSeverity.Error, $"The {name} sum {sum} has no tiles to fill.", clue.Position, direction));
            return;
        }

        // There has to be at least one combination of summands to
        // reach the sum.
        if (PossiblitiesCalculator.CalculatePossibilities(sum, run.Count).Count == 0)
        {
            issues.Add(new(
                IssueSeverity.Error,
                $"The {name} sum {sum} can't be reached with {run.Count} different digits from 1 to 9.",
                clue.Position,
                direction));
        }
    }

    private static void AddUncoveredCellWarnings(
        PuzzleDefinition puzzle,
        HashSet<Position> blackCells,
        HashSet<Position> coveredCells,
        List<PuzzleIssue> issues)
    {
        for (int row = 0; row < puzzle.Rows; row++)
        {
            for (int column = 0; column < puzzle.Columns; column++)
            {
                Position position = new(row, column);
                if (blackCells.Contains(position) || coveredCells.Contains(position))
                    continue;

                issues.Add(new(
                    IssueSeverity.Warning,
                    $"The tile at y={row}, x={column} is not part of any sum and will stay empty.",
                    position));
            }
        }
    }
}
