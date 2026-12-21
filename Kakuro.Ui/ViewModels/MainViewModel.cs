using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kakuro.Ui.Services;

namespace Kakuro.Ui.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly Func<PuzzleDefinition, CancellationToken, SolveResult> _solve;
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
    /// Whether a puzzle is being solved. The puzzle can't be changed during that time.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearSolutionCommand), nameof(NewGridCommand), nameof(OpenCommand))]
    public partial bool IsSolving { get; set; }

    /// <summary>
    /// Used to ask the user before something they entered is discarded, and to show messages.
    /// Without it, nothing is asked or shown and the action is carried out.
    /// </summary>
    public IDialogService? DialogService { get; set; }

    /// <summary>
    /// Used to let the user choose the files to open and save. Without it, opening and saving do nothing.
    /// </summary>
    public IFilePickerService? FilePickerService { get; set; }

    /// <summary>
    /// The name of the file the puzzle was last opened from or saved to, null if there is none.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial string? FileName { get; set; }

    public string WindowTitle => FileName is null ? "Kakuro Solver" : $"{FileName} – Kakuro Solver";

    /// <summary>
    /// What happened with the last attempt to solve the puzzle. Empty if there is nothing to tell.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    public partial string StatusMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStatusSuccess), nameof(IsStatusWarning), nameof(IsStatusError))]
    public partial StatusKind StatusKind { get; set; }

    public bool HasStatus => StatusMessage.Length > 0;

    public bool IsStatusSuccess => StatusKind == StatusKind.Success;

    public bool IsStatusWarning => StatusKind == StatusKind.Warning;

    public bool IsStatusError => StatusKind == StatusKind.Error;

    /// <summary>
    /// Creates the usual layout: the first row and the first column are black, all other cells are white.
    /// </summary>
    public MainViewModel()
        : this((puzzle, cancellationToken) => KakuroSolver.Solve(puzzle, cancellationToken: cancellationToken))
    {
    }

    /// <summary>
    /// Like the parameterless constructor, but with the given way to solve a puzzle.
    /// </summary>
    public MainViewModel(Func<PuzzleDefinition, CancellationToken, SolveResult> solve)
    {
        _solve = solve;

        Cells = CreateDefaultCells(_rows, _columns);
        Validate();
    }

    /// <summary>
    /// Whether the user changed anything of the default layout: black and white cells or sums.
    /// </summary>
    public bool HasEnteredData => Cells.Any(cell =>
        cell.IsBlack != IsBlackByDefault(cell.Row, cell.Column) || cell.DownSum is not null || cell.RightSum is not null);

    private bool CanChangePuzzle => !IsSolving;

    /// <summary>
    /// Replaces all cells with the default layout of the current size. If the user entered something, they are asked first.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanChangePuzzle))]
    private async Task NewGridAsync()
    {
        SelectedCell?.CancelEdit();
        if (!await ConfirmDiscardAsync("New grid", "Discard the black cells and sums you entered?"))
            return;

        // A solve can't have started while the question was open, but this makes sure the puzzle is not replaced during one.
        if (IsSolving)
            return;

        Cells = CreateDefaultCells(_rows, _columns);
        SelectedCell = null;
        FileName = null;
        ClearSolution();
        Validate();

        OnPropertyChanged(nameof(Cells));
    }

    /// <summary>
    /// Lets the user pick a puzzle file and replaces the grid with its puzzle. A file with problems is not opened,
    /// the problems are shown instead. If the user entered something, they are asked before it is replaced.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanChangePuzzle))]
    private async Task OpenAsync()
    {
        if (FilePickerService is not { } filePicker)
            return;

        TextFile? file;
        try
        {
            file = await filePicker.OpenAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await ShowMessageAsync("The file can't be opened", exception.Message);
            return;
        }

        if (file is null)
            return;

        PuzzleParseResult result = PuzzleFile.Parse(file.Text);
        if (!result.IsSuccess)
        {
            await ShowMessageAsync($"{file.Name} is not a valid puzzle", string.Join(Environment.NewLine, result.Problems));
            return;
        }

        SelectedCell?.CancelEdit();
        if (!await ConfirmDiscardAsync("Open puzzle", "Opening the puzzle replaces the black cells and sums you entered. Continue?"))
            return;

        if (IsSolving)
            return;

        Load(result.Puzzle!);
        FileName = file.Name;
    }

    /// <summary>
    /// Lets the user choose where to save the puzzle as it is, even if it has problems.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (FilePickerService is not { } filePicker)
            return;

        SelectedCell?.CommitEdit();
        string text = PuzzleFile.Serialize(ToPuzzle());
        try
        {
            string? name = await filePicker.SaveAsync(FileName ?? "puzzle.kkr", text);
            if (name is not null)
                FileName = name;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await ShowMessageAsync("The file can't be saved", exception.Message);
        }
    }

    /// <summary>
    /// Returns false if the user entered something and doesn't want to lose it.
    /// </summary>
    private async Task<bool> ConfirmDiscardAsync(string title, string message) =>
        !HasEnteredData || DialogService is not { } dialogService || await dialogService.ConfirmAsync(title, message);

    private async Task ShowMessageAsync(string title, string message)
    {
        if (DialogService is { } dialogService)
            await dialogService.ShowMessageAsync(title, message);
    }

    private static bool IsBlackByDefault(int row, int column) =>
        row == 0 || column == 0;

    private List<CellViewModel> CreateDefaultCells(int rows, int columns)
    {
        List<CellViewModel> cells = [];
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
                cells.Add(CreateCell(row, column, isBlack: IsBlackByDefault(row, column)));
        }
        return cells;
    }

    /// <summary>
    /// Solves the puzzle without blocking the caller and shows the solution and what it means in the cells and the status.
    /// A solve that is cancelled leaves the cells without a solution.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSolve), IncludeCancelCommand = true)]
    private async Task SolveAsync(CancellationToken cancellationToken)
    {
        // The sum that is being typed belongs to the puzzle, which can make it invalid.
        SelectedCell?.CommitEdit();
        if (!CanSolve)
        {
            SetStatus(StatusKind.Error, "The puzzle has errors and can't be solved. See the problems below.");
            return;
        }

        PuzzleDefinition puzzle = ToPuzzle();
        ClearSolution();
        SetStatus(StatusKind.Info, "Solving…");
        IsSolving = true;
        try
        {
            SolveResult result = await Task.Run(() => _solve(puzzle, cancellationToken), cancellationToken);
            ShowSolution(result);
        }
        catch (OperationCanceledException)
        {
            // Cancelling is not an error, the puzzle just stays unsolved.
            SetStatus(StatusKind.Info, "Solving was cancelled.");
        }
        catch (Exception exception)
        {
            // The puzzle was checked before, so this is not expected. The user gets a message instead of a crash.
            SetStatus(StatusKind.Error, $"Solving failed unexpectedly: {exception.Message}");
        }
        finally
        {
            IsSolving = false;
        }
    }

    private void ShowSolution(SolveResult result)
    {
        if (result.Status == SolveStatus.NoSolution)
        {
            SetStatus(StatusKind.Error, "There is no solution. Check the sums for typing mistakes.");
            return;
        }

        foreach (CellViewModel cell in Cells)
            cell.Value = cell.IsBlack ? null : result[cell.Row, cell.Column];

        if (result.IsUnique == false)
            SetStatus(StatusKind.Warning, "Solved, but there is more than one solution and only one of them is shown. Check the sums for typing mistakes.");
        else if (result.IsUnique == true)
            SetStatus(StatusKind.Success, "Solved. The solution is unique.");
        else
            SetStatus(StatusKind.Success, "Solved.");
    }

    private void SetStatus(StatusKind kind, string message)
    {
        StatusKind = kind;
        StatusMessage = message;
    }

    /// <summary>
    /// Cells that still fit into the new size are kept, new cells are white.
    /// The size is adjusted to <see cref="PuzzleLimits"/>.
    /// </summary>
    public void Resize(int rows, int columns)
    {
        rows = Math.Clamp(rows, PuzzleLimits.MinSize, PuzzleLimits.MaxSize);
        columns = Math.Clamp(columns, PuzzleLimits.MinSize, PuzzleLimits.MaxSize);

        // While solving, the size stays as it is. A bound control is still told to show it again.
        if (IsSolving)
        {
            rows = _rows;
            columns = _columns;
        }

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
    /// Nothing happens while a puzzle is being solved.
    /// </summary>
    public void Load(PuzzleDefinition puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        if (!PuzzleLimits.IsValidSize(puzzle.Rows) || !PuzzleLimits.IsValidSize(puzzle.Columns))
            throw new ArgumentException("The size of the puzzle is outside of the limits.", nameof(puzzle));
        if (IsSolving)
            return;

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
        ClearSolution();
        Validate();

        OnPropertyChanged(nameof(Cells));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Columns));
    }

    /// <summary>
    /// Removes the digits of a solution from all cells, together with the message about the last attempt to solve.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanChangePuzzle))]
    public void ClearSolution()
    {
        foreach (CellViewModel cell in Cells)
            cell.Value = null;
        SetStatus(StatusKind.None, "");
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
    /// Switches the selected cell between black and white. Nothing happens while a puzzle is being solved.
    /// </summary>
    public void ToggleSelectedCell()
    {
        if (SelectedCell is null || IsSolving)
            return;

        SelectedCell.CommitEdit();
        SelectedCell.IsBlack = !SelectedCell.IsBlack;
    }

    /// <summary>
    /// Types a digit into the sum of the selected black cell. Without a sum being edited, the down sum is started.
    /// </summary>
    public void TypeDigit(int digit)
    {
        if (SelectedCell is not { IsBlack: true } cell || IsSolving)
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
        if (SelectedCell is null || IsSolving)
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
        if (SelectedCell is not { IsBlack: true } cell || IsSolving)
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
        SolveCommand.NotifyCanExecuteChanged();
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
