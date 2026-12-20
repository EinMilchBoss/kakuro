namespace Kakuro;

internal class VarTile(int row, int column) : Tile(row, column)
{
    public Possibilities Possibilities { get; set; } = Possibilities.All();

    public int? Value =>
        Possibilities.IsUnambiguous()
            ? Possibilities.GetValues().Single()
            : null;
}