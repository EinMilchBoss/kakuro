using System.Text;

namespace Kakuro;

public class Constraint(int sum, IReadOnlyList<VarTile> varTiles) : IPrintable
{
    public int Sum { get; } = sum;
    public IReadOnlyList<VarTile> VarTiles { get; } = varTiles;
    private List<Possibilities> AllPossibilities { get; } =
        PossiblitiesCalculator.CalculatePossibilities(sum, varTiles.Count);

    public string Print()
    {
        StringBuilder sb = new();

        sb.Append(Sum);
        sb.Append(": ");

        sb.Append('[');
        sb.AppendLine();

        foreach (Possibilities possibilities in AllPossibilities)
        {
            // Add one level of indentation for the inner lists
            // to increase readability.
            sb.Append('\t');

            sb.Append('[');
            sb.Append(string.Join(", ", possibilities.Print()));
            sb.Append(']');

            // Each list has it's own line.
            sb.AppendLine();
        }

        sb.Append(']');

        return sb.ToString();
    }
}