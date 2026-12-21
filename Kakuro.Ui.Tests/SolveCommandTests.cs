using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class SolveCommandTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly PuzzleDefinition Sample = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
        new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
    ]);

    [Fact]
    public async Task Solve_ValidPuzzle_ShowsTheSolutionInTheCells()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(Sample);
        int?[,] expected =
        {
            { null, null, null, null, null },
            { null, null, null, 7, 9 },
            { null, 1, 2, 3, 4 },
            { null, 3, 1, 9, 8 },
            { null, 9, 8, null, null },
        };

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.False(viewModel.IsSolving);
        foreach (CellViewModel cell in viewModel.Cells)
            Assert.Equal(expected[cell.Row, cell.Column], cell.Value);
    }

    [Fact]
    public async Task Solve_PuzzleWithoutSolution_LeavesTheCellsEmpty()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(new PuzzleDefinition(5, 5,
        [
            new(new(0, 0), null, null), new(new(0, 1), 15, null), new(new(0, 2), 20, null), new(new(0, 3), 13, null), new(new(0, 4), 21, null),
            new(new(1, 0), null, 17), new(new(2, 0), null, 13), new(new(3, 0), null, 19), new(new(4, 0), null, 19),
        ]));

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.False(viewModel.IsSolving);
        Assert.All(viewModel.Cells, cell => Assert.Null(cell.Value));
    }

    [Fact]
    public async Task Solve_WhileSolving_BlocksEditsAndAnotherSolve()
    {
        // Arrange
        using ManualResetEventSlim started = new();
        using ManualResetEventSlim release = new();
        MainViewModel viewModel = new((puzzle, token) =>
        {
            started.Set();
            release.Wait(Timeout);
            return KakuroSolver.Solve(puzzle);
        });
        viewModel.Load(Sample);

        // Act
        Task solving = viewModel.SolveCommand.ExecuteAsync(null);
        Assert.True(started.Wait(Timeout));

        // Assert: nothing of the puzzle can be changed while it is solved.
        Assert.True(viewModel.IsSolving);
        Assert.False(viewModel.SolveCommand.CanExecute(null));
        viewModel.Resize(8, 8);
        viewModel.SelectedCell = viewModel.Cells[2 * 5 + 2];
        viewModel.ToggleSelectedCell();
        viewModel.TypeDigit(5);
        viewModel.Load(new PuzzleDefinition(6, 6, []));
        Assert.Equal((5, 5), (viewModel.Rows, viewModel.Columns));
        Assert.False(viewModel.Cells[2 * 5 + 2].IsBlack);
        Assert.False(viewModel.Cells[2 * 5 + 2].IsEditing);

        release.Set();
        await solving;
        Assert.False(viewModel.IsSolving);
        Assert.Equal(1, viewModel.Cells[2 * 5 + 1].Value);
    }

    [Fact]
    public async Task Cancel_WhileSolving_StopsWithoutASolution()
    {
        // Arrange
        using ManualResetEventSlim started = new();
        MainViewModel viewModel = new((puzzle, token) =>
        {
            started.Set();
            token.WaitHandle.WaitOne(Timeout);
            token.ThrowIfCancellationRequested();
            return KakuroSolver.Solve(puzzle);
        });
        viewModel.Load(Sample);
        Task solving = viewModel.SolveCommand.ExecuteAsync(null);
        Assert.True(started.Wait(Timeout));

        // Act
        viewModel.SolveCancelCommand.Execute(null);
        await solving;

        // Assert
        Assert.False(viewModel.IsSolving);
        Assert.All(viewModel.Cells, cell => Assert.Null(cell.Value));
        Assert.True(viewModel.SolveCommand.CanExecute(null));
    }

    [Fact]
    public void CanExecute_FollowsTheErrorsOfThePuzzle()
    {
        // Arrange
        MainViewModel viewModel = new();
        CellViewModel clue = viewModel.Cells[1];

        // Act & Assert
        Assert.True(viewModel.SolveCommand.CanExecute(null));
        clue.DownSum = 45;
        Assert.False(viewModel.SolveCommand.CanExecute(null));
        clue.DownSum = 10;
        Assert.True(viewModel.SolveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Solve_WithATypedSumThatMakesThePuzzleInvalid_DoesNotSolve()
    {
        // Arrange
        bool solverCalled = false;
        MainViewModel viewModel = new((puzzle, token) =>
        {
            solverCalled = true;
            return KakuroSolver.Solve(puzzle);
        });
        viewModel.SelectedCell = viewModel.Cells[1];
        viewModel.TypeDigit(4);
        viewModel.TypeDigit(5); // Not confirmed yet: four tiles can't add up to 45.

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.False(solverCalled);
        Assert.False(viewModel.IsSolving);
        Assert.True(viewModel.Cells[1].HasError);
    }

    [Fact]
    public async Task Solve_Again_ReplacesTheEarlierSolution()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(Sample);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Act
        viewModel.Cells[1 * 5 + 3].IsBlack = true; // Changes the puzzle, which removes the old solution.
        bool clearedByEdit = viewModel.Cells.All(cell => cell.Value is null);
        viewModel.Cells[1 * 5 + 3].IsBlack = false;
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.True(clearedByEdit);
        Assert.Equal(7, viewModel.Cells[1 * 5 + 3].Value);
    }
}
