namespace Kakuro;

internal class SetTile(int row, int column, int? downSum, int? rightSum) : Tile(row, column)
{
    public int? DownSum { get; } = downSum;
    public int? RightSum { get; } = rightSum;

    public bool IsEmpty { get; } = downSum is null && rightSum is null;
}