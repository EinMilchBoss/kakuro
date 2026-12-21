using System.Text;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Kakuro.Ui.Services;

/// <summary>
/// Shows the file dialogs of the system on top of a window.
/// </summary>
public class FilePickerService(Window owner) : IFilePickerService
{
    private static readonly FilePickerFileType PuzzleFileType = new("Kakuro puzzle")
    {
        Patterns = ["*.kkr"],
    };

    public async Task<TextFile?> OpenAsync()
    {
        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open puzzle",
            AllowMultiple = false,
            FileTypeFilter = [PuzzleFileType, FilePickerFileTypes.All],
        });
        if (files.Count == 0)
            return null;

        await using Stream stream = await files[0].OpenReadAsync();
        using StreamReader reader = new(stream);
        return new TextFile(files[0].Name, await reader.ReadToEndAsync());
    }

    public async Task<string?> SaveAsync(string suggestedName, string text)
    {
        IStorageFile? file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save puzzle",
            SuggestedFileName = suggestedName,
            DefaultExtension = "kkr",
            FileTypeChoices = [PuzzleFileType],
        });
        if (file is null)
            return null;

        await using Stream stream = await file.OpenWriteAsync();

        // A file that already exists can be longer than the new text.
        stream.SetLength(0);
        await using StreamWriter writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        await writer.WriteAsync(text);
        return file.Name;
    }
}
