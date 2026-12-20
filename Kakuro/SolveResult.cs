namespace Kakuro;

public enum SolveStatus { Solved, NoSolution }

/// <summary>
/// The outcome of solving a puzzle. It doesn't change after it has been created.
/// </summary>
public sealed class SolveResult
{
    /// <summary>
    /// The digit at the position, or null if there is none:
    /// for black cells, for white cells that are part of no sum, and if there is no solution.
    /// </summary>
    public int? this[int row, int column] => _values[row, column];

    public SolveStatus Status { get; }
    public int Rows { get; }
    public int Columns { get; }

    private readonly int?[,] _values;

    private SolveResult(SolveStatus status, int?[,] values)
    {
        Status = status;
        Rows = values.GetLength(0);
        Columns = values.GetLength(1);
        _values = values;
    }

    internal static SolveResult Solved(Grid grid)
    {
        int?[,] values = new int?[grid.Rows, grid.Columns];
        for (int row = 0; row < grid.Rows; row++)
        {
            for (int column = 0; column < grid.Columns; column++)
                values[row, column] = (grid[row, column] as VarTile)?.Value;
        }

        return new(SolveStatus.Solved, values);
    }

    internal static SolveResult NoSolution(int rows, int columns) =>
        new(SolveStatus.NoSolution, new int?[rows, columns]);
}
