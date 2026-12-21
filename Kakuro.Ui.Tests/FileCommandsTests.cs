using Kakuro.Ui.Services;
using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class FileCommandsTests
{
    private static readonly PuzzleDefinition Sample = new(5, 5,
    [
        new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
        new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
        new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
    ]);

    private static MainViewModel CreateViewModel(FakeFilePickerService filePicker, FakeDialogService? dialogs = null) =>
        new() { FilePickerService = filePicker, DialogService = dialogs ?? new FakeDialogService() };

    [Fact]
    public async Task Open_ValidFile_ReplacesTheGridAndRemembersTheName()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { FileToOpen = new TextFile("sample.kkr", PuzzleFile.Serialize(Sample)) };
        MainViewModel viewModel = CreateViewModel(filePicker);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("sample.kkr", viewModel.FileName);
        Assert.Equal(Sample.Clues, viewModel.ToPuzzle().Clues);
        Assert.Equal(1, viewModel.Cells[2 * 5 + 1].Value);
        Assert.Contains("unique", viewModel.StatusMessage);
    }

    [Fact]
    public async Task Open_FileWithProblems_ShowsThemWithLineNumbersAndKeepsTheGrid()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { FileToOpen = new TextFile("broken.kkr", "5\n0,0,0,0\n1,2,3\n0,x,0,0\n") };
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        (string title, string message) = Assert.Single(dialogs.Messages);
        Assert.Contains("broken.kkr", title);
        Assert.Contains("Line 3", message);
        Assert.Contains("Line 4", message);
        Assert.Null(viewModel.FileName);
        Assert.False(viewModel.HasEnteredData);
        Assert.Equal(0, dialogs.Questions);
    }

    [Fact]
    public async Task Open_Cancelled_ChangesNothing()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { FileToOpen = null };
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);
        viewModel.Load(Sample);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, filePicker.OpenCalls);
        Assert.Equal(Sample.Clues, viewModel.ToPuzzle().Clues);
        Assert.Equal(0, dialogs.Questions);
        Assert.Empty(dialogs.Messages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Open_WithEnteredData_AsksBeforeReplacingIt(bool confirmed)
    {
        // Arrange
        FakeFilePickerService filePicker = new() { FileToOpen = new TextFile("sample.kkr", PuzzleFile.Serialize(Sample)) };
        FakeDialogService dialogs = new(answer: confirmed);
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);
        viewModel.Cells[1 * 5 + 1].IsBlack = true;
        viewModel.Cells[1 * 5 + 1].DownSum = 7;

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, dialogs.Questions);
        Assert.Equal(confirmed, viewModel.FileName == "sample.kkr");
        Assert.Equal(confirmed ? 13 : 7, viewModel.Cells[1 * 5 + 1].DownSum);
    }

    [Fact]
    public async Task Open_FileThatCantBeRead_ShowsTheReason()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { Failure = new IOException("The disk is gone.") };
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        (_, string message) = Assert.Single(dialogs.Messages);
        Assert.Equal("The disk is gone.", message);
    }

    [Fact]
    public async Task Open_WithoutFilePickerService_DoesNothing()
    {
        // Arrange
        MainViewModel viewModel = new();

        // Act & Assert
        await viewModel.OpenCommand.ExecuteAsync(null);
        Assert.Null(viewModel.FileName);
    }

    [Fact]
    public async Task Save_WritesThePuzzleInTheFileFormatAndRemembersTheName()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { SavedFileName = "mine.kkr" };
        MainViewModel viewModel = CreateViewModel(filePicker);
        viewModel.Load(Sample);

        // Act
        await viewModel.SaveCommand.ExecuteAsync(null);
        await viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("mine.kkr", viewModel.FileName);
        Assert.Equal(2, filePicker.Saved.Count);
        Assert.Equal("puzzle.kkr", filePicker.Saved[0].SuggestedName);
        Assert.Equal("mine.kkr", filePicker.Saved[1].SuggestedName);
        Assert.Equal(PuzzleFile.Serialize(Sample), filePicker.Saved[0].Text);
    }

    [Fact]
    public async Task Save_Cancelled_KeepsTheName()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { SavedFileName = null };
        MainViewModel viewModel = CreateViewModel(filePicker);
        viewModel.FileName = "old.kkr";

        // Act
        await viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("old.kkr", viewModel.FileName);
    }

    [Fact]
    public async Task Save_ConfirmsASumThatIsBeingTyped()
    {
        // Arrange
        FakeFilePickerService filePicker = new();
        MainViewModel viewModel = CreateViewModel(filePicker);
        viewModel.SelectedCell = viewModel.Cells[1];
        viewModel.TypeDigit(1);
        viewModel.TypeDigit(0);

        // Act
        await viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        Assert.Contains("0,1,10,0", filePicker.Saved.Single().Text);
    }

    [Fact]
    public async Task Save_FileThatCantBeWritten_ShowsTheReason()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { Failure = new UnauthorizedAccessException("Access denied.") };
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);

        // Act
        await viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        (_, string message) = Assert.Single(dialogs.Messages);
        Assert.Equal("Access denied.", message);
        Assert.Null(viewModel.FileName);
    }

    [Fact]
    public async Task Save_ThenOpen_RestoresTheSamePuzzle()
    {
        // Arrange
        FakeFilePickerService filePicker = new();
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);
        viewModel.Resize(7, 6);
        viewModel.Cells[1 * 6 + 2].IsBlack = true;
        viewModel.Cells[1 * 6 + 2].DownSum = 20;
        viewModel.Cells[1 * 6 + 2].RightSum = 16;
        viewModel.Cells[1].DownSum = 30;
        viewModel.Cells[1 * 6].RightSum = 5;
        PuzzleDefinition before = viewModel.ToPuzzle();
        await viewModel.SaveCommand.ExecuteAsync(null);
        filePicker.FileToOpen = new TextFile("saved.kkr", filePicker.Saved.Single().Text);
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(dialogs.Messages);
        PuzzleDefinition after = viewModel.ToPuzzle();
        Assert.Equal((before.Rows, before.Columns), (after.Rows, after.Columns));
        Assert.Equal(before.Clues, after.Clues);
        Assert.Contains(after.Clues, clue => clue.Position == new Position(1, 2) && clue.DownSum == 20 && clue.RightSum == 16);
    }

    [Theory]
    [InlineData("5x5-unique.kkr", StatusKind.Success)]
    [InlineData("5x5-full-block.kkr", StatusKind.Warning)]
    [InlineData("5x5-unsolvable.kkr", StatusKind.Error)]
    [InlineData("rectangular-5x7.kkr", StatusKind.Warning)]
    [InlineData("rectangular-7x5.kkr", StatusKind.Warning)]
    public async Task Open_ThenSolve_WorksForTheFilesOfTheLibraryTests(string fileName, StatusKind expectedStatus)
    {
        // Arrange
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Solver", fileName);
        FakeFilePickerService filePicker = new() { FileToOpen = new TextFile(fileName, await File.ReadAllTextAsync(path)) };
        FakeDialogService dialogs = new();
        MainViewModel viewModel = CreateViewModel(filePicker, dialogs);

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);
        await viewModel.SolveCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(dialogs.Messages);
        Assert.Equal(fileName, viewModel.FileName);
        Assert.Equal(expectedStatus, viewModel.StatusKind);
    }

    [Fact]
    public async Task WindowTitle_ShowsTheFileName()
    {
        // Arrange
        FakeFilePickerService filePicker = new() { FileToOpen = new TextFile("sample.kkr", PuzzleFile.Serialize(Sample)) };
        MainViewModel viewModel = CreateViewModel(filePicker);
        string without = viewModel.WindowTitle;

        // Act
        await viewModel.OpenCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("Kakuro Solver", without);
        Assert.Equal("sample.kkr – Kakuro Solver", viewModel.WindowTitle);
    }

    [Fact]
    public async Task NewGrid_ForgetsTheFileName()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel(new FakeFilePickerService());
        viewModel.FileName = "old.kkr";

        // Act
        await viewModel.NewGridCommand.ExecuteAsync(null);

        // Assert
        Assert.Null(viewModel.FileName);
    }
}
