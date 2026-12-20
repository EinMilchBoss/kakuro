namespace Kakuro;

public static class KakuroSolver
{
    /// <summary>
    /// Fills the white cells of the puzzle with digits so that every sum is reached
    /// with different digits. If there are several solutions, one of them is returned.
    /// Without options, the uniqueness of the solution is checked.
    /// </summary>
    /// <exception cref="ArgumentException">The puzzle has errors, see <see cref="PuzzleValidator"/>.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static SolveResult Solve(
        PuzzleDefinition puzzle,
        SolveOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        List<string> errors = PuzzleValidator.Validate(puzzle)
            .Where(issue => issue.Severity == IssueSeverity.Error)
            .Select(issue => issue.Message)
            .ToList();
        if (errors.Count > 0)
            throw new ArgumentException($"The puzzle is invalid: {string.Join(" ", errors)}", nameof(puzzle));

        options ??= new SolveOptions();

        Grid grid = Grid.FromPuzzle(puzzle);

        // Finding a second solution is enough to know that the first one isn't unique.
        int maxSolutions = options.CheckUniqueness ? 2 : 1;
        int solutions = new Solver(grid).Solve(maxSolutions, cancellationToken);

        if (solutions == 0)
            return SolveResult.NoSolution(puzzle.Rows, puzzle.Columns);

        return SolveResult.Solved(grid, options.CheckUniqueness ? solutions == 1 : null);
    }
}
