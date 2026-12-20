namespace Kakuro;

public class VarTile(int x, int y, int? value = null) : Tile(x, y)
{
    public int? Value { get; set; } = value;
    public Possibilities Possibilities { get; set; } = Possibilities.All();

    public override string Print()
    {
        return $"  {Value?.ToString() ?? " "}  ";
    }

}