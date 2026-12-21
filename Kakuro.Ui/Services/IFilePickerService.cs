namespace Kakuro.Ui.Services;

/// <summary>
/// A text file the user picked.
/// </summary>
public sealed record TextFile(string Name, string Text);

/// <summary>
/// Lets the user choose files to read from and to write to.
/// </summary>
public interface IFilePickerService
{
    /// <summary>
    /// Lets the user pick a puzzle file and reads it. Returns null if the user cancelled.
    /// </summary>
    /// <exception cref="IOException">The file couldn't be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file couldn't be accessed.</exception>
    Task<TextFile?> OpenAsync();

    /// <summary>
    /// Lets the user choose where to save the text and writes it. Returns the name of the file,
    /// or null if the user cancelled.
    /// </summary>
    /// <exception cref="IOException">The file couldn't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file couldn't be accessed.</exception>
    Task<string?> SaveAsync(string suggestedName, string text);
}
