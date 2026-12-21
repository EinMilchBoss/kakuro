using Kakuro.Ui.Services;

namespace Kakuro.Ui.Tests;

/// <summary>
/// Answers every question the same way and remembers what it was asked and told.
/// </summary>
public sealed class FakeDialogService(bool answer = true) : IDialogService
{
    public int Questions { get; private set; }

    public List<(string Title, string Message)> Messages { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message)
    {
        Questions++;
        return Task.FromResult(answer);
    }

    public Task ShowMessageAsync(string title, string message)
    {
        Messages.Add((title, message));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Gives a prepared file when asked to open one, and remembers what it was asked to save.
/// </summary>
public sealed class FakeFilePickerService : IFilePickerService
{
    /// <summary>
    /// The file that is picked, null for a cancelled dialog.
    /// </summary>
    public TextFile? FileToOpen { get; set; }

    /// <summary>
    /// The name of the file that is saved, null for a cancelled dialog.
    /// </summary>
    public string? SavedFileName { get; set; } = "saved.kkr";

    /// <summary>
    /// Thrown instead of doing anything if set.
    /// </summary>
    public Exception? Failure { get; set; }

    public int OpenCalls { get; private set; }

    public List<(string SuggestedName, string Text)> Saved { get; } = [];

    public Task<TextFile?> OpenAsync()
    {
        OpenCalls++;
        return Failure is null ? Task.FromResult(FileToOpen) : Task.FromException<TextFile?>(Failure);
    }

    public Task<string?> SaveAsync(string suggestedName, string text)
    {
        Saved.Add((suggestedName, text));
        return Failure is null ? Task.FromResult(SavedFileName) : Task.FromException<string?>(Failure);
    }
}
