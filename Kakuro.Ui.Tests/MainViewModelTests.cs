using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class MainViewModelTests
{
    [Fact]
    public void New_HasMinimalSizeWithBlackFirstRowAndColumn()
    {
        // Act
        MainViewModel viewModel = new();

        // Assert
        Assert.Equal(PuzzleLimits.MinSize, viewModel.Rows);
        Assert.Equal(PuzzleLimits.MinSize, viewModel.Columns);
        Assert.Equal(viewModel.Rows * viewModel.Columns, viewModel.Cells.Count);
        Assert.All(viewModel.Cells, cell => Assert.Equal(cell.Row == 0 || cell.Column == 0, cell.IsBlack));
    }

    [Fact]
    public void Resize_Larger_KeepsExistingCellsAndAddsWhiteCellsInRowOrder()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel edited = viewModel.Cells[1 * viewModel.Columns + 1];
        edited.IsBlack = true;
        edited.DownSum = 13;

        // Act
        viewModel.Resize(7, 8);

        // Assert
        Assert.Equal(56, viewModel.Cells.Count);
        Assert.Same(edited, viewModel.Cells[1 * 8 + 1]);
        Assert.Equal(13, edited.DownSum);
        Assert.False(viewModel.Cells[6 * 8 + 7].IsBlack);
        for (int i = 0; i < viewModel.Cells.Count; i++)
            Assert.Equal((i / 8, i % 8), (viewModel.Cells[i].Row, viewModel.Cells[i].Column));
    }

    [Fact]
    public void Resize_Smaller_DropsCellsAndDeselectsDroppedSelection()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Resize(8, 8);
        CellViewModel kept = viewModel.Cells[2 * 8 + 2];
        viewModel.SelectedCell = viewModel.Cells[7 * 8 + 7];

        // Act
        viewModel.Resize(6, 5);

        // Assert
        Assert.Equal(30, viewModel.Cells.Count);
        Assert.Same(kept, viewModel.Cells[2 * 5 + 2]);
        Assert.Null(viewModel.SelectedCell);
    }

    [Theory]
    [InlineData(2, 99, PuzzleLimits.MinSize, PuzzleLimits.MaxSize)]
    [InlineData(PuzzleLimits.MaxSize + 1, -1, PuzzleLimits.MaxSize, PuzzleLimits.MinSize)]
    public void Resize_OutsideOfLimits_UsesNearestAllowedSize(int rows, int columns, int expectedRows, int expectedColumns)
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.Resize(rows, columns);

        // Assert
        Assert.Equal(expectedRows, viewModel.Rows);
        Assert.Equal(expectedColumns, viewModel.Columns);
        Assert.Equal(expectedRows * expectedColumns, viewModel.Cells.Count);
    }

    [Fact]
    public void SettingRowsAndColumns_ResizesTheGrid()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.Rows = 6;
        viewModel.Columns = 9;

        // Assert
        Assert.Equal(54, viewModel.Cells.Count);
    }

    [Fact]
    public void SelectedCell_Changed_MarksOnlyTheNewCellAsSelected()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.SelectedCell = viewModel.Cells[0];
        viewModel.SelectedCell = viewModel.Cells[1];

        // Assert
        Assert.False(viewModel.Cells[0].IsSelected);
        Assert.True(viewModel.Cells[1].IsSelected);
    }

    [Fact]
    public void ToPuzzle_BlackCellsBecomeCluesWithMissingSumsAsNull()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel cell = viewModel.Cells[1 * viewModel.Columns + 2];
        cell.IsBlack = true;
        cell.DownSum = 11;
        cell.RightSum = 16;

        // Act
        PuzzleDefinition puzzle = viewModel.ToPuzzle();

        // Assert: 5 + 4 cells in the first row and column, plus the edited cell.
        Assert.Equal((5, 5), (puzzle.Rows, puzzle.Columns));
        Assert.Equal(10, puzzle.Clues.Count);
        Assert.Contains(new Clue(new Position(1, 2), 11, 16), puzzle.Clues);
        Assert.Contains(new Clue(new Position(0, 0), null, null), puzzle.Clues);
        Assert.DoesNotContain(puzzle.Clues, clue => clue.Position == new Position(2, 2));
    }

    [Fact]
    public void ToPuzzle_WhiteCellKeepsNoClueEvenIfItHasSums()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel cell = viewModel.Cells[2 * viewModel.Columns + 2];
        cell.IsBlack = true;
        cell.DownSum = 7;
        cell.IsBlack = false;

        // Act
        PuzzleDefinition puzzle = viewModel.ToPuzzle();

        // Assert
        Assert.DoesNotContain(puzzle.Clues, clue => clue.Position == new Position(2, 2));
    }

    [Fact]
    public void Load_Puzzle_ReplacesAllCellsAndCanBeConvertedBack()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];
        PuzzleDefinition puzzle = new(5, 7, [new(new(0, 0), null, null), new(new(0, 6), 12, null), new(new(1, 0), null, 21)]);

        // Act
        viewModel.Load(puzzle);

        // Assert
        Assert.Equal((5, 7), (viewModel.Rows, viewModel.Columns));
        Assert.Equal(35, viewModel.Cells.Count);
        Assert.Null(viewModel.SelectedCell);
        CellViewModel cell = viewModel.Cells[6];
        Assert.True(cell.IsBlack);
        Assert.Equal(12, cell.DownSum);
        Assert.Null(cell.RightSum);
        Assert.False(viewModel.Cells[1 * 7 + 1].IsBlack);
        Assert.Equal(puzzle.Clues, viewModel.ToPuzzle().Clues);
    }

    [Fact]
    public void Load_SizeOutsideOfLimits_Throws()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => viewModel.Load(new PuzzleDefinition(4, 5, [])));
    }

    [Fact]
    public void ClearSolution_RemovesAllValues()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Cells[1 * viewModel.Columns + 1].Value = 5;

        // Act
        viewModel.ClearSolution();

        // Assert
        Assert.All(viewModel.Cells, cell => Assert.Null(cell.Value));
    }

    [Fact]
    public void ChangingClueOrCellType_ClearsTheSolution()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel clue = viewModel.Cells[0];
        CellViewModel white = viewModel.Cells[2 * viewModel.Columns + 2];
        Action[] edits =
        [
            () => clue.DownSum = 12,
            () => clue.RightSum = 14,
            () => white.IsBlack = true,
        ];

        foreach (Action edit in edits)
        {
            white.Value = 3;

            // Act
            edit();

            // Assert
            Assert.Null(white.Value);
        }
    }

    [Fact]
    public void Resize_ClearsTheSolution()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel white = viewModel.Cells[2 * viewModel.Columns + 2];
        white.Value = 3;

        // Act
        viewModel.Resize(6, 6);

        // Assert
        Assert.Null(white.Value);
    }

    [Fact]
    public void SettingAValue_DoesNotClearTheSolution()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel first = viewModel.Cells[1 * viewModel.Columns + 1];
        CellViewModel second = viewModel.Cells[1 * viewModel.Columns + 2];

        // Act
        first.Value = 4;
        second.Value = 6;

        // Assert
        Assert.Equal(4, first.Value);
    }
}
