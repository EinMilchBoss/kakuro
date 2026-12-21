using Kakuro.Ui.Services;
using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class GridCommandsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly PuzzleDefinition Sample = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
        new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
    ]);

    private sealed class FakeDialogService(bool answer) : IDialogService
    {
        public int Questions { get; private set; }

        public Task<bool> ConfirmAsync(string title, string message)
        {
            Questions++;
            return Task.FromResult(answer);
        }
    }

    [Fact]
    public async Task ClearSolution_KeepsTheCluesAndRemovesDigitsAndStatus()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(Sample);
        await viewModel.SolveCommand.ExecuteAsync(null);
        Assert.Equal(1, viewModel.Cells[2 * 5 + 1].Value);

        // Act
        viewModel.ClearSolutionCommand.Execute(null);

        // Assert
        Assert.All(viewModel.Cells, cell => Assert.Null(cell.Value));
        Assert.False(viewModel.HasStatus);
        Assert.Equal(Sample.Clues, viewModel.ToPuzzle().Clues);
    }

    [Fact]
    public async Task ClearSolutionAndNewGrid_CannotBeUsedWhileSolving()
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
        Task solving = viewModel.SolveCommand.ExecuteAsync(null);
        Assert.True(started.Wait(Timeout));

        // Act & Assert
        Assert.False(viewModel.ClearSolutionCommand.CanExecute(null));
        Assert.False(viewModel.NewGridCommand.CanExecute(null));

        release.Set();
        await solving;
        Assert.True(viewModel.ClearSolutionCommand.CanExecute(null));
        Assert.True(viewModel.NewGridCommand.CanExecute(null));
    }

    [Fact]
    public void HasEnteredData_OnlyCountsChangesOfTheDefaultLayout()
    {
        // Arrange
        MainViewModel viewModel = new();
        bool initially = viewModel.HasEnteredData;
        CellViewModel cell = viewModel.Cells[2 * 5 + 2];

        // Act & Assert
        cell.IsBlack = true;
        Assert.True(viewModel.HasEnteredData);
        cell.IsBlack = false;
        Assert.False(viewModel.HasEnteredData);
        viewModel.Cells[0].RightSum = 7;
        Assert.True(viewModel.HasEnteredData);
        viewModel.Cells[0].RightSum = null;
        cell.Value = 4;
        Assert.False(initially);
        Assert.False(viewModel.HasEnteredData);
    }

    [Fact]
    public async Task NewGrid_WithoutEnteredData_DoesNotAsk()
    {
        // Arrange
        FakeDialogService dialogs = new(answer: false);
        MainViewModel viewModel = new() { DialogService = dialogs };

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(0, dialogs.Questions);
    }

    [Fact]
    public async Task NewGrid_Confirmed_RestoresTheDefaultLayoutOfTheCurrentSize()
    {
        // Arrange
        FakeDialogService dialogs = new(answer: true);
        MainViewModel viewModel = new() { DialogService = dialogs };
        viewModel.Resize(7, 6);
        viewModel.Cells[1 * 6 + 1].IsBlack = true;
        viewModel.Cells[1 * 6 + 1].DownSum = 13;
        viewModel.Cells[2 * 6 + 2].Value = 5;
        viewModel.SelectedCell = viewModel.Cells[1 * 6 + 1];

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, dialogs.Questions);
        Assert.Equal((7, 6), (viewModel.Rows, viewModel.Columns));
        Assert.Equal(42, viewModel.Cells.Count);
        Assert.All(viewModel.Cells, cell =>
        {
            Assert.Equal(cell.Row == 0 || cell.Column == 0, cell.IsBlack);
            Assert.Null(cell.DownSum);
            Assert.Null(cell.RightSum);
            Assert.Null(cell.Value);
        });
        Assert.Null(viewModel.SelectedCell);
        Assert.False(viewModel.HasEnteredData);
    }

    [Fact]
    public async Task NewGrid_NotConfirmed_ChangesNothing()
    {
        // Arrange
        FakeDialogService dialogs = new(answer: false);
        MainViewModel viewModel = new() { DialogService = dialogs };
        viewModel.Load(Sample);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, dialogs.Questions);
        Assert.Equal(Sample.Clues, viewModel.ToPuzzle().Clues);
        Assert.Equal(1, viewModel.Cells[2 * 5 + 1].Value);
        Assert.True(viewModel.HasStatus);
    }

    [Fact]
    public async Task NewGrid_WithoutDialogService_ReplacesTheGridDirectly()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.Load(Sample);

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.False(viewModel.HasEnteredData);
        Assert.Equal(9, viewModel.ToPuzzle().Clues.Count);
    }

    [Fact]
    public async Task NewGrid_RemovesAnUnconfirmedTypedSum()
    {
        // Arrange
        MainViewModel viewModel = new();
        viewModel.SelectedCell = viewModel.Cells[1];
        viewModel.TypeDigit(7);

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.Null(viewModel.Cells[1].DownSum);
        Assert.All(viewModel.Cells, cell => Assert.False(cell.IsEditing));
    }
}
