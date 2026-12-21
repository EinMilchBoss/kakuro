using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class SolveStatusTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly PuzzleDefinition UniquePuzzle = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
        new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
    ]);

    private static readonly PuzzleDefinition PuzzleWithSeveralSolutions = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), 14, null), new(new(0, 2), 20, null), new(new(0, 3), 13, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, 17), new(new(2, 0), null, 13), new(new(3, 0), null, 19), new(new(4, 0), null, 19),
    ]);

    private static readonly PuzzleDefinition PuzzleWithoutSolution = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), 15, null), new(new(0, 2), 20, null), new(new(0, 3), 13, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, 17), new(new(2, 0), null, 13), new(new(3, 0), null, 19), new(new(4, 0), null, 19),
    ]);

    [Fact]
    public void New_HasNoStatus()
    {
        // Act
        MainViewModel viewModel = new();

        // Assert
        Assert.False(viewModel.HasStatus);
        Assert.Equal(StatusKind.None, viewModel.StatusKind);
    }

    [Fact]
    public async Task Solve_UniqueSolution_ReportsSuccess()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(UniquePuzzle);

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(StatusKind.Success, viewModel.StatusKind);
        Assert.True(viewModel.IsStatusSuccess);
        Assert.Contains("unique", viewModel.StatusMessage);
        Assert.True(viewModel.HasStatus);
    }

    [Fact]
    public async Task Solve_SeveralSolutions_WarnsAndStillShowsOne()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(PuzzleWithSeveralSolutions);

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(StatusKind.Warning, viewModel.StatusKind);
        Assert.True(viewModel.IsStatusWarning);
        Assert.Contains("more than one solution", viewModel.StatusMessage);
        Assert.All(viewModel.Cells.Where(cell => !cell.IsBlack), cell => Assert.NotNull(cell.Value));
    }

    [Fact]
    public async Task Solve_NoSolution_ReportsError()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(PuzzleWithoutSolution);

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(StatusKind.Error, viewModel.StatusKind);
        Assert.True(viewModel.IsStatusError);
        Assert.Contains("no solution", viewModel.StatusMessage);
        Assert.All(viewModel.Cells, cell => Assert.Null(cell.Value));
    }

    [Fact]
    public async Task Solve_Cancelled_ReportsIt()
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
        viewModel.Load(UniquePuzzle);
        Task solving = viewModel.SolveCommand.ExecuteAsync(null);
        Assert.True(started.Wait(Timeout));
        string statusWhileSolving = viewModel.StatusMessage;

        // Act
        viewModel.SolveCancelCommand.Execute(null);
        await solving;

        // Assert
        Assert.Equal("Solving…", statusWhileSolving);
        Assert.Equal(StatusKind.Info, viewModel.StatusKind);
        Assert.Contains("cancelled", viewModel.StatusMessage);
    }

    [Fact]
    public async Task Solve_WithATypedSumThatMakesThePuzzleInvalid_ReportsTheErrors()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[1];
        viewModel.TypeDigit(4);
        viewModel.TypeDigit(5);

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(StatusKind.Error, viewModel.StatusKind);
        Assert.Contains("errors", viewModel.StatusMessage);
    }

    [Fact]
    public async Task Solve_SolverThrowsUnexpectedly_ReportsItAsStatusAndStaysUsable()
    {
        // Arrange
        MainViewModel viewModel = new((puzzle, token) => throw new InvalidOperationException("Something broke."));
        viewModel.Load(UniquePuzzle);

        // Act
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(StatusKind.Error, viewModel.StatusKind);
        Assert.Contains("Something broke.", viewModel.StatusMessage);
        Assert.False(viewModel.IsSolving);
        Assert.True(viewModel.SolveCommand.CanExecute(null));
    }

    [Fact]
    public async Task ChangingThePuzzle_RemovesTheStatus()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(UniquePuzzle);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Act
        viewModel.Cells[1 * 5 + 1].DownSum = 12;

        // Assert
        Assert.False(viewModel.HasStatus);
        Assert.Equal(StatusKind.None, viewModel.StatusKind);
    }

    [Fact]
    public async Task Resize_RemovesTheStatus()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(PuzzleWithoutSolution);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Act
        viewModel.Resize(6, 6);

        // Assert
        Assert.False(viewModel.HasStatus);
    }

    [Fact]
    public async Task Load_RemovesTheStatus()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(UniquePuzzle);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Act
        viewModel.Load(PuzzleWithoutSolution);

        // Assert
        Assert.False(viewModel.HasStatus);
    }
}
