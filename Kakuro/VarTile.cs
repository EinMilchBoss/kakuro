namespace Kakuro;

public class VarTile(int x, int y, int value = 0) : Tile(x, y)
{
    public int Value { get; set; } = value;
    public bool HasValue => Value != 0;
    public Possibilities Possibilities { get; set; } = Possibilities.All();

    public override string Print()
    {
        return $"  {Value}  ";
    }

}