namespace Kakuro;

public class Solver(Grid grid)
{
    private readonly Grid _grid = grid;

    /// <summary>
    /// Repeats the constraint pass until no new value is found.
    /// Returns true if every tile has a value afterwards.
    /// </summary>
    public bool Solve()
    {
        bool progress;
        do
        {
            // We must find at least one new value for a tile.
            // If not, we are stuck and we must abort.
            progress = false;
            foreach (var constraint in _grid.Constraints)
            {
                if (SolveConstraint(constraint))
                    progress = true;
            }
        } while (progress);

        // Check if we found a value for every var tile.
        return _grid.Constraints
            .All(c => c.VarTiles.All(t => t.Value.HasValue));
    }

    /// <summary>
    /// Narrows down the tiles of one constraint. Returns true if a new value was found.
    /// </summary>
    private static bool SolveConstraint(Constraint constraint)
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
        foreach (var combination in constraint.AllPossibilities)
        {
            if (CanAssignDigits(constraint.VarTiles, combination))
                candidates.AddAll(combination);
        }
        foreach (var usedValue in usedValues)
            candidates.RemoveValue(usedValue);

        // Update possible values of all var tiles of the constraint.
        // If only one remains, the value is unambiguous and can be assigned.
        bool foundValue = false;
        foreach (var varTile in constraint.VarTiles)
        {
            if (varTile.Value.HasValue)
                continue;

            varTile.Possibilities.RetainAll(candidates);

            // The last possibility left must be the correct value.
            // Other constraints see it in the next pass, because tiles are shared between row and column.
            if (varTile.Possibilities.IsUnambiguous())
            {
                varTile.Value = varTile.Possibilities.GetValues().Single();
                foundValue = true;
            }
        }

        return foundValue;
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
