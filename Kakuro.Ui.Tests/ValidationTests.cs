using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class ValidationTests
{
    [Fact]
    public void New_HasOnlyWarningsForTheTilesWithoutSums()
    {
        // Act
        MainViewModel viewModel = new();

        // Assert: the 4x4 white tiles are part of no sum yet.
        Assert.Equal(0, viewModel.ErrorCount);
        Assert.Equal(16, viewModel.WarningCount);
        Assert.True(viewModel.CanSolve);
        Assert.Equal("16 warnings", viewModel.ProblemsSummary);
        Assert.Equal(16, viewModel.Cells.Count(cell => cell.HasWarning));
        Assert.DoesNotContain(viewModel.Cells, cell => cell.IsBlack && (cell.HasWarning || cell.HasError));
    }

    [Fact]
    public void Load_ValidPuzzle_HasNoProblems()
    {
        // Arrange
        MainViewModel viewModel = new();
        PuzzleDefinition sample = new(5, 5,
        [
            new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
            new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
            new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
        ]);

        // Act
        viewModel.Load(sample);

        // Assert
        Assert.Equal("No problems", viewModel.ProblemsSummary);
        Assert.Empty(viewModel.Problems);
        Assert.True(viewModel.CanSolve);
        Assert.DoesNotContain(viewModel.Cells, cell => cell.HasError || cell.HasWarning || cell.IssueMessage is not null);
    }

    [Fact]
    public void SumWithoutTiles_MarksTheClueCellAndBlocksSolving()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel clue = viewModel.Cells[4]; // First row, last column: nothing to the right.

        // Act
        clue.RightSum = 5;

        // Assert
        Assert.True(clue.HasError);
        Assert.False(clue.HasWarning);
        Assert.Contains("no tiles", clue.IssueMessage);
        Assert.Equal(1, viewModel.ErrorCount);
        Assert.False(viewModel.CanSolve);
        Assert.Contains("1 error", viewModel.ProblemsSummary);
    }

    [Fact]
    public void SumNotReachable_MarksTheClueCellUntilItIsFixed()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel clue = viewModel.Cells[1];

        // Act
        clue.DownSum = 45; // Four tiles can't add up to 45.
        bool errorBefore = clue.HasError;
        clue.DownSum = 10;

        // Assert
        Assert.True(errorBefore);
        Assert.False(clue.HasError);
        Assert.Null(clue.IssueMessage);
        Assert.True(viewModel.CanSolve);
    }

    [Fact]
    public void TileInASum_NoLongerHasAWarning()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act: the down sum of the first row, second column covers the column below it.
        viewModel.Cells[1].DownSum = 10;

        // Assert
        Assert.False(viewModel.Cells[1 * 5 + 1].HasWarning);
        Assert.False(viewModel.Cells[4 * 5 + 1].HasWarning);
        Assert.True(viewModel.Cells[1 * 5 + 2].HasWarning);
        Assert.Equal(12, viewModel.WarningCount);
        Assert.NotNull(viewModel.Cells[1 * 5 + 2].IssueMessage);
    }

    [Fact]
    public void Problems_DescribeTheCellWithRowsAndColumnsCountedFromOne()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.Cells[1 * 5 + 4].IsBlack = true;
        viewModel.Cells[1 * 5 + 4].RightSum = 7;

        // Assert
        Assert.Contains(viewModel.Problems, problem => problem.StartsWith("Error in row 2, column 5: "));
    }

    [Fact]
    public void Resize_ChecksThePuzzleAgain()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act
        viewModel.Resize(6, 6);

        // Assert: 36 cells minus the 9 black ones of the first row and column, none of them in a sum.
        Assert.Equal(27, viewModel.WarningCount);
        Assert.Equal(27, viewModel.Cells.Count(cell => cell.HasWarning));
    }

    [Fact]
    public void ChangingWhileTyping_ChecksOnlyWhenTheSumIsConfirmed()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[1];
        viewModel.TypeDigit(4);
        viewModel.TypeDigit(5);
        int warningsWhileTyping = viewModel.WarningCount;

        // Act
        viewModel.Confirm();

        // Assert
        Assert.Equal(16, warningsWhileTyping);
        Assert.Equal(1, viewModel.ErrorCount);
        Assert.True(viewModel.Cells[1].HasError);
    }
}
