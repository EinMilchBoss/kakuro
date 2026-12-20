namespace Kakuro;

public static class PuzzleLimits
{
    /// <summary>Smallest allowed number of rows or columns.</summary>
    public const int MinSize = 5;

    /// <summary>Largest allowed number of rows or columns.</summary>
    public const int MaxSize = 30;

    /// <summary>Checks a number of rows or columns against the limits.</summary>
    public static bool IsValidSize(int size) =>
        size is >= MinSize and <= MaxSize;
}
