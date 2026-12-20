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

        // Only the combinations that contain all used values can still be the answer.
        // Everything they contain besides the used values is a candidate for the open tiles.
        Possibilities candidates = Possibilities.None();
        foreach (var combination in constraint.AllPossibilities)
        {
            if (usedValues.All(combination.ContainsValue))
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
}
