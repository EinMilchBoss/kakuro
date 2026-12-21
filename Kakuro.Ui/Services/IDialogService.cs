namespace Kakuro.Ui.Services;

/// <summary>
/// Asks the user things in dialogs.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Shows a question the user answers with yes or no. Returns true for yes.
    /// </summary>
    Task<bool> ConfirmAsync(string title, string message);

    /// <summary>
    /// Shows a message the user acknowledges.
    /// </summary>
    Task ShowMessageAsync(string title, string message);
}
