namespace Kakuro;

internal class Solver(Grid grid)
{
    private enum ConstraintResult { Stuck, Progress, Contradiction }

    // The possibilities of all tiles before a guess, so we can go back if the guess was wrong.
    private record Guess(VarTile Tile, Queue<int> DigitsToTry, List<Possibilities> SavedState);

    private readonly Grid _grid = grid;
    private readonly List<VarTile> _varTiles = grid.Constraints
        .SelectMany(c => c.VarTiles)
        .Distinct()
        .ToList();

    /// <summary>
    /// Solves the grid by narrowing down tiles and guessing when stuck.
    /// It stops after finding the given number of solutions, or when there are no more.
    /// Returns the number of solutions found. If there is at least one, the tiles hold the first one afterwards.
    /// </summary>
    /// <exception cref="OperationCanceledException">The token was cancelled. The tiles are left partially solved.</exception>
    public int Solve(int maxSolutions, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSolutions, 1);

        // Solve as much as possible by constraint propagation.
        // If a contradiction was found, the puzzle canot be solved.
        if (!Propagate(cancellationToken))
            return 0;

        int solutions = 0;
        List<Possibilities>? firstSolution = null;

        // Each entry is a guess we are currently trying, the last one is the newest.
        Stack<Guess> guesses = [];
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // If there are no open tiles left, we found a solution.
            // Else, we pick the next var tile with the least amount of possibilities,
            // guess a value for it, and try to continue.
            VarTile? tile = _varTiles
                .Where(t => !t.Value.HasValue)
                .MinBy(t => t.Possibilities.Count());
            if (tile is null)
            {
                solutions++;
                firstSolution ??= SaveState();

                // Without guesses there is nothing left to try, so this solution is the only one.
                if (solutions == maxSolutions || guesses.Count == 0)
                    break;

                // To look for another solution, we go on as if the newest guess had been wrong.
            }
            else
            {
                // Guessing the tile with the fewest possibilities keeps the number of guesses low.
                guesses.Push(new Guess(tile, new Queue<int>(tile.Possibilities.GetValues()), SaveState()));
            }

            if (!GoToNextGuess(guesses, cancellationToken))
                break;
        }

        if (firstSolution is not null)
            RestoreState(firstSolution);

        return solutions;
    }

    /// <summary>
    /// Tries the next digit of the newest guess. If all digits of it fail, it was a wrong guess earlier on:
    /// go back one guess. Returns false if there is no guess left to try.
    /// </summary>
    private bool GoToNextGuess(Stack<Guess> guesses, CancellationToken cancellationToken)
    {
        while (guesses.Count > 0)
        {
            if (TryNextDigit(guesses.Peek(), cancellationToken))
                return true;

            RestoreState(guesses.Pop().SavedState);
        }

        return false;
    }

    /// <summary>
    /// Tries the remaining digits of the guess until one does not lead to a contradiction.
    /// </summary>
    private bool TryNextDigit(Guess guess, CancellationToken cancellationToken)
    {
        while (guess.DigitsToTry.Count > 0)
        {
            RestoreState(guess.SavedState);

            int digit = guess.DigitsToTry.Dequeue();
            guess.Tile.Possibilities = new Possibilities([digit]);

            if (Propagate(cancellationToken))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Repeats the constraint pass until nothing changes anymore.
    /// Returns false if a contradiction was found.
    /// </summary>
    private bool Propagate(CancellationToken cancellationToken)
    {
        bool progress;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();

            progress = false;
            foreach (var constraint in _grid.Constraints)
            {
                ConstraintResult result = SolveConstraint(constraint);
                if (result == ConstraintResult.Contradiction)
                    return false;
                if (result == ConstraintResult.Progress)
                    progress = true;
            }
        } while (progress);

        return true;
    }

    private List<Possibilities> SaveState() =>
        _varTiles
            .Select(t => t.Possibilities.Copy())
            .ToList();

    private void RestoreState(List<Possibilities> state)
    {
        for (int i = 0; i < _varTiles.Count; i++)
        {
            // Copy, because the saved state is needed again for the next digit.
            _varTiles[i].Possibilities = state[i].Copy();
        }
    }

    /// <summary>
    /// Narrows down the tiles of one constraint.
    /// A tile that gets narrowed down counts as progress, because its other constraint might profit from it.
    /// </summary>
    private static ConstraintResult SolveConstraint(Constraint constraint)
    {
        // Each line has unique values, so the values already found are used up.
        List<int> usedValues = [];
        foreach (var varTile in constraint.VarTiles)
        {
            if (varTile.Value is int value)
                usedValues.Add(value);
        }

        // A combination is only possible if every tile can get its own digit out of it.
        // Tiles with a value have exactly one possibility left, so this also covers the used values.
        // Everything the possible combinations contain, except the used values, is a candidate for the open tiles.
        Possibilities candidates = Possibilities.None();
        bool anyCombinationPossible = false;
        foreach (var combination in constraint.AllPossibilities)
        {
            if (CanAssignDigits(constraint.VarTiles, combination))
            {
                candidates.AddAll(combination);
                anyCombinationPossible = true;
            }
        }

        // No way left to fill this constraint, so an earlier guess must have been wrong.
        if (!anyCombinationPossible)
            return ConstraintResult.Contradiction;

        foreach (var usedValue in usedValues)
            candidates.RemoveValue(usedValue);

        // Update possible values of all var tiles of the constraint.
        // A tile with only one possibility left has its value, which the next pass uses as a used value.
        bool progress = false;
        foreach (var varTile in constraint.VarTiles)
        {
            if (varTile.Value.HasValue)
                continue;

            int countBefore = varTile.Possibilities.Count();
            varTile.Possibilities.RetainAll(candidates);
            int countAfter = varTile.Possibilities.Count();

            if (countAfter == 0)
                return ConstraintResult.Contradiction;
            if (countAfter < countBefore)
                progress = true;
        }

        return progress ? ConstraintResult.Progress : ConstraintResult.Stuck;
    }

    /// <summary>
    /// Checks if every tile can get its own digit out of the combination,
    /// using only digits the tile can still have.
    /// </summary>
    private static bool CanAssignDigits(IReadOnlyList<VarTile> tiles, Possibilities combination)
    {
        // Each entry is one way the tiles so far can use up digits (one bit per digit).
        // Different tiles may end up with the same set, so a set keeps this small.
        HashSet<short> usedDigitSets = [0];

        foreach (var tile in tiles)
        {
            HashSet<short> nextDigitSets = [];
            foreach (var usedDigits in usedDigitSets)
            {
                for (int digit = 1; digit <= 9; digit++)
                {
                    short bit = (short)(1 << digit);
                    bool isFree = (usedDigits & bit) == 0;

                    if (isFree && combination.ContainsValue(digit) && tile.Possibilities.ContainsValue(digit))
                        nextDigitSets.Add((short)(usedDigits | bit));
                }
            }

            // This tile can't get any digit, so the combination is impossible.
            if (nextDigitSets.Count == 0)
                return false;

            usedDigitSets = nextDigitSets;
        }

        return true;
    }
}
