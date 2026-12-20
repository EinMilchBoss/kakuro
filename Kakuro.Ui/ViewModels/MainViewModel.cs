using System.ComponentModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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

    /// <summary>
    /// All cells row by row.
    /// </summary>
    public IReadOnlyList<CellViewModel> Cells { get; private set; }

    public CellViewModel? SelectedCell
    {
        get => _selectedCell;
        set
        {
            CellViewModel? previous = _selectedCell;
            if (!SetProperty(ref _selectedCell, value))
                return;

            previous?.IsSelected = false;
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
            .Select(cell => new Clue(new Position(cell.Row, cell.Column), cell.DownSum ?? 0, cell.RightSum ?? 0))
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
                    ? CreateCell(row, column, isBlack: true, ToSum(clue.DownSum), ToSum(clue.RightSum))
                    : CreateCell(row, column));
            }
        }

        _rows = puzzle.Rows;
        _columns = puzzle.Columns;
        Cells = cells;
        SelectedCell = null;

        OnPropertyChanged(nameof(Cells));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Columns));

        static int? ToSum(int sum) => sum == 0 ? null : sum;
    }

    /// <summary>
    /// Removes the digits of a solution from all cells.
    /// </summary>
    public void ClearSolution()
    {
        foreach (CellViewModel cell in Cells)
            cell.Value = null;
    }

    private CellViewModel CreateCell(int row, int column, bool isBlack = false, int? downSum = null, int? rightSum = null)
    {
        CellViewModel cell = new(row, column, isBlack, downSum, rightSum);
        cell.PropertyChanged += OnCellPropertyChanged;
        return cell;
    }

    /// <summary>
    /// A solution doesn't belong to the puzzle anymore after a change of its clues.
    /// </summary>
    private void OnCellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CellViewModel.IsBlack) or nameof(CellViewModel.DownSum) or nameof(CellViewModel.RightSum))
            ClearSolution();
    }

    [ObservableProperty]
    public partial string Result { get; set; } = "";

    // Temporary: proves that the UI can use the library. Replaced by the real editor.
    [RelayCommand]
    private void SolveSample()
    {
        PuzzleDefinition puzzle = new(5, 5,
        [
            new(new(0, 0), 0, 0), new(new(0, 1), 0, 0), new(new(0, 2), 0, 0), new(new(0, 3), 19, 0), new(new(0, 4), 21, 0),
            new(new(1, 0), 0, 0), new(new(1, 1), 13, 0), new(new(1, 2), 11, 16),
            new(new(2, 0), 0, 10), new(new(3, 0), 0, 21), new(new(4, 0), 0, 17), new(new(4, 3), 0, 0), new(new(4, 4), 0, 0),
        ]);

        SolveResult result = KakuroSolver.Solve(puzzle);

        StringBuilder text = new();
        text.AppendLine($"{result.Status}, unique: {result.IsUnique}");
        for (int row = 0; row < result.Rows; row++)
        {
            for (int column = 0; column < result.Columns; column++)
                text.Append(result[row, column]?.ToString() ?? "-").Append(' ');
            text.AppendLine();
        }
        Result = text.ToString();
    }
}
