namespace Kakuro;

public class Solver(Grid grid)
{
    private readonly Grid _grid = grid;

    public void Solve()
    {
        foreach (var constraint in _grid.Constraints)
        {
            // Check if we can restrict the "all possibilities" of that constraint.
            // TODO
            List<int> unambiguousValues = [];
            foreach (var varTile in constraint.VarTiles)
            {
                if (varTile.Value != 0)
                    unambiguousValues.Add(varTile.Value);
            }



            // Get all possible values based on the current constraint.
            // TODO: Don't forget to remove the values that are already found! Each line has to have unique values!
            Possibilities merged = MergeAll(constraint.AllPossibilities);

            // Retain only the possible values from before that are also in the merged possibilties.
            foreach (var varTile in constraint.VarTiles)
            {
                // Restrict possibilities further.
                varTile.Possibilities.RetainAll(merged);


                // The last possiblity left must be the correct value.
                if (varTile.Possibilities.IsUnambiguous())
                {
                    // Assign value to the remaining possibility.
                    varTile.Value = varTile.Possibilities.GetValues().Single();

                    // Update possibilities for the same row and column.
                    // TODO
                }
            }
        }
    }

    private static Possibilities MergeAll(IReadOnlyList<Possibilities> allPossibilities)
    {
        Possibilities merged = Possibilities.None();
        foreach (var possiblities in allPossibilities)
        {
            merged.AddAll(possiblities);
        }
        return merged;
    }
}