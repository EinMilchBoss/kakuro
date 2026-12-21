using System.ComponentModel;

namespace Kakuro.Ui.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private int _rows = PuzzleLimits.MinSize;
    private int _columns = PuzzleLimits.MinSize;
    private CellViewModel? _selectedCell;

    /// <summary>
    /// The number of rows, kept within <see cref="PuzzleLimits"/>. Changing it keeps the cells that still fit.
    /// </summary>
    public int Rows
    {
        get => _rows;
        set => Resize(value, _columns);
    }

    /// <summary>
    /// The number of columns, kept within <see cref="PuzzleLimits"/>. Changing it keeps the cells that still fit.
    /// </summary>
    public int Columns
    {
        get => _columns;
        set => Resize(_rows, value);
    }

    public int MinSize => PuzzleLimits.MinSize;

    public int MaxSize => PuzzleLimits.MaxSize;

    /// <summary>
    /// All cells row by row.
    /// </summary>
    public IReadOnlyList<CellViewModel> Cells { get; private set; }

    /// <summary>
    /// The problems of the puzzle, one text per problem.
    /// </summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    public int ErrorCount { get; private set; }

    public int WarningCount { get; private set; }

    public bool HasErrors => ErrorCount > 0;

    /// <summary>
    /// A puzzle with errors can't be solved, warnings don't matter.
    /// </summary>
    public bool CanSolve => !HasErrors;

    public string ProblemsSummary
    {
        get
        {
            List<string> parts = [];
            if (ErrorCount > 0)
                parts.Add(ErrorCount == 1 ? "1 error" : $"{ErrorCount} errors");
            if (WarningCount > 0)
                parts.Add(WarningCount == 1 ? "1 warning" : $"{WarningCount} warnings");

            return parts.Count == 0 ? "No problems" : string.Join(", ", parts);
        }
    }

    public CellViewModel? SelectedCell
    {
        get => _selectedCell;
        set
        {
            CellViewModel? previous = _selectedCell;
            if (!SetProperty(ref _selectedCell, value))
                return;

            previous?.IsSelected = false;
            previous?.CommitEdit();
            value?.IsSelected = true;
        }
    }

    /// <summary>
    /// Creates the usual layout: the first row and the first column are black, all other cells are white.
    /// </summary>
    public MainViewModel()
    {
        List<CellViewModel> cells = [];
        for (int row = 0; row < _rows; row++)
        {
            for (int column = 0; column < _columns; column++)
                cells.Add(CreateCell(row, column, isBlack: row == 0 || column == 0));
        }
        Cells = cells;
        Validate();
    }

    /// <summary>
    /// Cells that still fit into the new size are kept, new cells are white.
    /// The size is adjusted to <see cref="PuzzleLimits"/>.
    /// </summary>
    public void Resize(int rows, int columns)
    {
        rows = Math.Clamp(rows, PuzzleLimits.MinSize, PuzzleLimits.MaxSize);
        columns = Math.Clamp(columns, PuzzleLimits.MinSize, PuzzleLimits.MaxSize);

        // Without a change in size, the values are still reported so that a bound control shows the adjusted size.
        if (rows != _rows || columns != _columns)
        {
            List<CellViewModel> cells = [];
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    bool exists = row < _rows && column < _columns;
                    cells.Add(exists ? Cells[row * _columns + column] : CreateCell(row, column));
                }
            }

            _rows = rows;
            _columns = columns;
            Cells = cells;
            ClearSolution();
            if (SelectedCell is not null && !cells.Contains(SelectedCell))
                SelectedCell = null;
            Validate();

            OnPropertyChanged(nameof(Cells));
        }

        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Columns));
    }

    /// <summary>
    /// Describes the black cells and their sums, the white cells are all other cells.
    /// </summary>
    public PuzzleDefinition ToPuzzle()
    {
        List<Clue> clues = Cells
            .Where(cell => cell.IsBlack)
            .Select(cell => new Clue(new Position(cell.Row, cell.Column), cell.DownSum, cell.RightSum))
            .ToList();

        return new PuzzleDefinition(_rows, _columns, clues);
    }

    /// <summary>
    /// Replaces all cells with the ones of the puzzle. The size of the puzzle and the positions of its clues must be within the grid.
    /// </summary>
    public void Load(PuzzleDefinition puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        if (!PuzzleLimits.IsValidSize(puzzle.Rows) || !PuzzleLimits.IsValidSize(puzzle.Columns))
            throw new ArgumentException("The size of the puzzle is outside of the limits.", nameof(puzzle));

        Dictionary<Position, Clue> clues = puzzle.Clues.ToDictionary(clue => clue.Position);

        List<CellViewModel> cells = [];
        for (int row = 0; row < puzzle.Rows; row++)
        {
            for (int column = 0; column < puzzle.Columns; column++)
            {
                cells.Add(clues.TryGetValue(new Position(row, column), out Clue? clue)
                    ? CreateCell(row, column, isBlack: true, clue.DownSum, clue.RightSum)
                    : CreateCell(row, column));
            }
        }

        _rows = puzzle.Rows;
        _columns = puzzle.Columns;
        Cells = cells;
        SelectedCell = null;
        Validate();

        OnPropertyChanged(nameof(Cells));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Columns));
    }

    /// <summary>
    /// Removes the digits of a solution from all cells.
    /// </summary>
    public void ClearSolution()
    {
        foreach (CellViewModel cell in Cells)
            cell.Value = null;
    }

    /// <summary>
    /// Moves the selection by the given number of rows and columns, but not out of the grid.
    /// Without a selection, the first cell is selected.
    /// </summary>
    public void MoveSelection(int rowDelta, int columnDelta)
    {
        if (SelectedCell is null)
        {
            SelectedCell = Cells[0];
            return;
        }

        int row = Math.Clamp(SelectedCell.Row + rowDelta, 0, _rows - 1);
        int column = Math.Clamp(SelectedCell.Column + columnDelta, 0, _columns - 1);
        SelectedCell = Cells[row * _columns + column];
    }

    /// <summary>
    /// Switches the selected cell between black and white.
    /// </summary>
    public void ToggleSelectedCell()
    {
        if (SelectedCell is null)
            return;

        SelectedCell.CommitEdit();
        SelectedCell.IsBlack = !SelectedCell.IsBlack;
    }

    /// <summary>
    /// Types a digit into the sum of the selected black cell. Without a sum being edited, the down sum is started.
    /// </summary>
    public void TypeDigit(int digit)
    {
        if (SelectedCell is not { IsBlack: true } cell)
            return;

        if (!cell.IsEditing)
            cell.BeginEdit(ClueDirection.Down);
        cell.AppendDigit(digit);
    }

    /// <summary>
    /// Removes the last typed digit. Without a sum being edited, both sums of a black cell are removed.
    /// </summary>
    public void RemoveDigit()
    {
        if (SelectedCell is null)
            return;

        if (SelectedCell.IsEditing)
        {
            SelectedCell.RemoveLastDigit();
        }
        else if (SelectedCell.IsBlack)
        {
            SelectedCell.DownSum = null;
            SelectedCell.RightSum = null;
        }
    }

    /// <summary>
    /// Switches to the other sum of the selected black cell: from the down sum to the right sum and back.
    /// Without a sum being edited, the right sum is started.
    /// </summary>
    public void EditNextSum()
    {
        if (SelectedCell is not { IsBlack: true } cell)
            return;

        cell.BeginEdit(cell.IsEditingRight ? ClueDirection.Down : ClueDirection.Right);
    }

    /// <summary>
    /// Takes over the typed sum and selects the next cell, row by row.
    /// </summary>
    public void Confirm()
    {
        if (SelectedCell is null)
        {
            SelectedCell = Cells[0];
            return;
        }

        SelectedCell.CommitEdit();

        int next = SelectedCell.Row * _columns + SelectedCell.Column + 1;
        if (next < Cells.Count)
            SelectedCell = Cells[next];
    }

    /// <summary>
    /// Discards the typed sum.
    /// </summary>
    public void CancelEdit()
    {
        SelectedCell?.CancelEdit();
    }

    private CellViewModel CreateCell(int row, int column, bool isBlack = false, int? downSum = null, int? rightSum = null)
    {
        CellViewModel cell = new(row, column, isBlack, downSum, rightSum);
        cell.PropertyChanged += OnCellPropertyChanged;
        return cell;
    }

    /// <summary>
    /// A solution doesn't belong to the puzzle anymore after a change of its clues, and the clues have to be checked again.
    /// </summary>
    private void OnCellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(CellViewModel.IsBlack) or nameof(CellViewModel.DownSum) or nameof(CellViewModel.RightSum)))
            return;

        ClearSolution();
        Validate();
    }

    /// <summary>
    /// Marks the cells that are part of a problem and updates the list of problems.
    /// </summary>
    private void Validate()
    {
        IReadOnlyList<PuzzleIssue> issues = PuzzleValidator.Validate(ToPuzzle());
        ILookup<Position, PuzzleIssue> issuesByPosition = issues
            .Where(issue => issue.Position is not null)
            .ToLookup(issue => issue.Position!.Value);

        foreach (CellViewModel cell in Cells)
        {
            List<PuzzleIssue> cellIssues = issuesByPosition[new Position(cell.Row, cell.Column)].ToList();
            bool hasError = cellIssues.Any(issue => issue.Severity == IssueSeverity.Error);

            cell.HasError = hasError;
            cell.HasWarning = !hasError && cellIssues.Count > 0;
            cell.IssueMessage = cellIssues.Count == 0
                ? null
                : string.Join(Environment.NewLine, cellIssues.Select(issue => issue.Message));
        }

        Problems = issues.Select(DescribeIssue).ToList();
        ErrorCount = issues.Count(issue => issue.Severity == IssueSeverity.Error);
        WarningCount = issues.Count - ErrorCount;

        OnPropertyChanged(nameof(Problems));
        OnPropertyChanged(nameof(ErrorCount));
        OnPropertyChanged(nameof(WarningCount));
        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(CanSolve));
        OnPropertyChanged(nameof(ProblemsSummary));
    }

    /// <summary>
    /// Rows and columns are counted from 1 for the user.
    /// </summary>
    private static string DescribeIssue(PuzzleIssue issue)
    {
        string kind = issue.Severity == IssueSeverity.Error ? "Error" : "Warning";
        return issue.Position is Position position
            ? $"{kind} in row {position.Row + 1}, column {position.Column + 1}: {issue.Message}"
            : $"{kind}: {issue.Message}";
    }
}
