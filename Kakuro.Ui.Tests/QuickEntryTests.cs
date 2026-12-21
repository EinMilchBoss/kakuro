using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class QuickEntryTests
{
    [Fact]
    public void MoveSelection_WithoutSelection_SelectsTheFirstCell()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.MoveSelection(0, 1);

        // Assert
        Assert.Same(viewModel.Cells[0], viewModel.SelectedCell);
    }

    [Fact]
    public void MoveSelection_AtTheBorder_StaysInTheGrid()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];

        // Act
        viewModel.MoveSelection(-1, -1);
        CellViewModel atTopLeft = viewModel.SelectedCell!;
        viewModel.MoveSelection(10, 10);

        // Assert
        Assert.Equal((0, 0), (atTopLeft.Row, atTopLeft.Column));
        Assert.Equal((4, 4), (viewModel.SelectedCell!.Row, viewModel.SelectedCell.Column));
    }

    [Fact]
    public void ToggleSelectedCell_SwitchesBetweenBlackAndWhite()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[1 * 5 + 1];

        // Act
        viewModel.ToggleSelectedCell();
        bool afterFirst = viewModel.SelectedCell.IsBlack;
        viewModel.ToggleSelectedCell();

        // Assert
        Assert.True(afterFirst);
        Assert.False(viewModel.SelectedCell.IsBlack);
    }

    [Fact]
    public void TypeDigit_OnWhiteCell_DoesNothing()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[1 * 5 + 1];

        // Act
        viewModel.TypeDigit(5);

        // Assert
        Assert.False(viewModel.SelectedCell.IsEditing);
    }

    [Fact]
    public void TypeDigit_OnBlackCell_StartsWithTheDownSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];

        // Act
        viewModel.TypeDigit(1);
        viewModel.TypeDigit(9);
        viewModel.Confirm();

        // Assert
        Assert.Equal(19, viewModel.Cells[0].DownSum);
        Assert.Null(viewModel.Cells[0].RightSum);
    }

    [Fact]
    public void EditNextSum_WithoutEditing_StartsWithTheRightSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[2 * 5];

        // Act
        viewModel.EditNextSum();
        viewModel.TypeDigit(1);
        viewModel.TypeDigit(0);
        viewModel.Confirm();

        // Assert
        Assert.Null(viewModel.Cells[2 * 5].DownSum);
        Assert.Equal(10, viewModel.Cells[2 * 5].RightSum);
    }

    [Fact]
    public void EditNextSum_AfterTheRightSum_GoesBackToTheDownSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];
        viewModel.TypeDigit(7);
        viewModel.EditNextSum();
        viewModel.TypeDigit(8);

        // Act
        viewModel.EditNextSum();

        // Assert
        Assert.Equal((7, 8), (viewModel.Cells[0].DownSum, viewModel.Cells[0].RightSum));
        Assert.True(viewModel.Cells[0].IsEditingDown);
        Assert.Same(viewModel.Cells[0], viewModel.SelectedCell);
    }

    [Fact]
    public void EditNextSum_WithoutTyping_KeepsBothSums()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel cell = viewModel.Cells[0];
        cell.DownSum = 13;
        cell.RightSum = 16;
        viewModel.SelectedCell = cell;

        // Act: down -> right -> down and then confirm without typing.
        viewModel.EditNextSum();
        viewModel.EditNextSum();
        viewModel.EditNextSum();
        viewModel.Confirm();

        // Assert
        Assert.Equal((13, 16), (cell.DownSum, cell.RightSum));
    }

    [Fact]
    public void Confirm_AtTheEndOfARow_GoesOnWithTheNextRow()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[4];

        // Act
        viewModel.Confirm();

        // Assert
        Assert.Same(viewModel.Cells[5], viewModel.SelectedCell);
    }

    [Fact]
    public void Confirm_AtTheLastCell_ConfirmsTheSumAndStays()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel last = viewModel.Cells[^1];
        viewModel.SelectedCell = last;
        viewModel.ToggleSelectedCell();
        viewModel.TypeDigit(6);

        // Act
        viewModel.Confirm();

        // Assert
        Assert.Equal(6, last.DownSum);
        Assert.Same(last, viewModel.SelectedCell);
    }

    [Fact]
    public void CancelEdit_DiscardsTheTypedSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];
        viewModel.TypeDigit(9);

        // Act
        viewModel.CancelEdit();
        viewModel.Confirm();

        // Assert
        Assert.Null(viewModel.Cells[0].DownSum);
    }

    [Fact]
    public void SelectingAnotherCell_ConfirmsTheTypedSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];
        viewModel.TypeDigit(9);

        // Act
        viewModel.SelectedCell = viewModel.Cells[1];

        // Assert
        Assert.Equal(9, viewModel.Cells[0].DownSum);
    }

    [Fact]
    public void RemoveDigit_WhileEditing_RemovesTheLastDigit()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];
        viewModel.TypeDigit(1);
        viewModel.TypeDigit(2);

        // Act
        viewModel.RemoveDigit();
        viewModel.Confirm();

        // Assert
        Assert.Equal(1, viewModel.Cells[0].DownSum);
    }

    [Fact]
    public void RemoveDigit_WithoutEditing_RemovesBothSums()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel cell = viewModel.Cells[0];
        cell.DownSum = 12;
        cell.RightSum = 14;
        viewModel.SelectedCell = cell;

        // Act
        viewModel.RemoveDigit();

        // Assert
        Assert.Null(cell.DownSum);
        Assert.Null(cell.RightSum);
    }

    [Fact]
    public void EnteringTheSamplePuzzleWithKeysOnly_CreatesAPuzzleThatCanBeSolved()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[0];

        // Act: the 5x5 sample of the plan, cell by cell in reading order.
        // Row 0
        Skip(viewModel, 3);
        Sum(viewModel, "19");
        Sum(viewModel, "21");
        // Row 1
        Skip(viewModel, 1);
        Black(viewModel); Sum(viewModel, "13");
        Black(viewModel); Sum(viewModel, "11", "16");
        Skip(viewModel, 2);
        // Rows 2 to 4
        Sum(viewModel, null, "10"); Skip(viewModel, 4);
        Sum(viewModel, null, "21"); Skip(viewModel, 4);
        Sum(viewModel, null, "17"); Skip(viewModel, 2);
        Black(viewModel); viewModel.Confirm();
        Black(viewModel); viewModel.Confirm();

        // Assert
        PuzzleDefinition expected = new(5, 5,
        [
            new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
            new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
            new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
        ]);
        PuzzleDefinition puzzle = viewModel.ToPuzzle();
        Assert.Equal(expected.Clues, puzzle.Clues);

        SolveResult result = KakuroSolver.Solve(puzzle);
        Assert.Equal(SolveStatus.Solved, result.Status);
        Assert.True(result.IsUnique);
        Assert.Equal(1, result[2, 1]);
    }

    private static void Skip(MainViewModel viewModel, int count)
    {
        for (int i = 0; i < count; i++)
            viewModel.Confirm();
    }

    private static void Black(MainViewModel viewModel) =>
        viewModel.ToggleSelectedCell();

    // Types the down sum and the right sum of the selected cell (null leaves a sum out) and goes on to the next cell.
    private static void Sum(MainViewModel viewModel, string? down, string? right = null)
    {
        if (down is not null)
            Type(viewModel, down);
        if (right is not null || down is null)
        {
            viewModel.EditNextSum();
            Type(viewModel, right ?? "");
        }
        viewModel.Confirm();
    }

    private static void Type(MainViewModel viewModel, string digits)
    {
        foreach (char digit in digits)
            viewModel.TypeDigit(digit - '0');
    }
}
