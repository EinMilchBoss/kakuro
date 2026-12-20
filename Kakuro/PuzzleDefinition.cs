namespace Kakuro;

/// <summary>
/// A cell of the grid. Row and column are counted from 0.
/// </summary>
public readonly record struct Position(int Row, int Column);

/// <summary>
/// A black cell. A sum of null means there is no clue in that direction.
/// </summary>
public sealed record Clue(Position Position, int? DownSum, int? RightSum);

/// <summary>
/// Every cell that is not listed as a clue is a white cell.
/// </summary>
public sealed record PuzzleDefinition(int Rows, int Columns, IReadOnlyList<Clue> Clues);

public enum ClueDirection { Down, Right }

public enum IssueSeverity { Error, Warning }

/// <summary>
/// A problem of a puzzle. The position is null if the problem is not tied to a cell,
/// the direction is null if it is not tied to a sum.
/// </summary>
public sealed record PuzzleIssue(
    IssueSeverity Severity,
    string Message,
    Position? Position = null,
    ClueDirection? Direction = null);
