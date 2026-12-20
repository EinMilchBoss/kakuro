namespace Kakuro;

/// <summary>
/// A black cell. A sum of 0 means there is no clue in that direction.
/// </summary>
public sealed record Clue(int Row, int Column, int DownSum, int RightSum);

/// <summary>
/// Every cell that is not listed as a clue is a white cell.
/// </summary>
public sealed record PuzzleDefinition(int Rows, int Columns, IReadOnlyList<Clue> Clues);

public enum ClueDirection { Down, Right }

public enum IssueSeverity { Error, Warning }

/// <summary>
/// A problem of a puzzle. Row and Column are null if the problem is not tied to a cell.
/// </summary>
public sealed record PuzzleIssue(
    IssueSeverity Severity,
    int? Row,
    int? Column,
    ClueDirection? Direction,
    string Message);
