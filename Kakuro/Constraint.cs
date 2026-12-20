namespace Kakuro;

public class Constraint(int sum, IReadOnlyList<VarTile> varTiles)
{
    public int Sum { get; } = sum;
    public IReadOnlyList<VarTile> VarTiles { get; } = varTiles;
    public List<Possibilities> AllPossibilities { get; } =
        PossiblitiesCalculator.CalculatePossibilities(sum, varTiles.Count);
}
