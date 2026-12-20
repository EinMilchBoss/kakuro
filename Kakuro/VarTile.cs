namespace Kakuro;

public class VarTile(int x, int y) : Tile(x, y)
{
    public Possibilities Possibilities { get; set; } = Possibilities.All();

    public int? Value =>
        Possibilities.IsUnambiguous()
            ? Possibilities.GetValues().Single()
            : null;

    public override string Print()
    {
        return $"  {Value?.ToString() ?? " "}  ";
    }
}