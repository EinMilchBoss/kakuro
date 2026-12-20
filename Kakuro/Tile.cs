namespace Kakuro;

internal abstract class Tile(int row, int column)
{
    public int Row { get; init; } = row;
    public int Column { get; init; } = column;
}