namespace Kakuro;

public static class KakuroSolver
{
    /// <summary>
    /// Fills the white cells of the puzzle with digits so that every sum is reached
    /// with different digits. If there are several solutions, one of them is returned.
    /// </summary>
    /// <exception cref="ArgumentException">The puzzle has errors, see <see cref="PuzzleValidator"/>.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static SolveResult Solve(PuzzleDefinition puzzle, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        List<string> errors = PuzzleValidator.Validate(puzzle)
            .Where(issue => issue.Severity == IssueSeverity.Error)
            .Select(issue => issue.Message)
            .ToList();
        if (errors.Count > 0)
            throw new ArgumentException($"The puzzle is invalid: {string.Join(" ", errors)}", nameof(puzzle));

        Grid grid = Grid.FromPuzzle(puzzle);

        return new Solver(grid).Solve(cancellationToken)
            ? SolveResult.Solved(grid)
            : SolveResult.NoSolution(puzzle.Rows, puzzle.Columns);
    }
}
