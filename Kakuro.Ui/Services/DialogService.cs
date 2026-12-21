using Avalonia.Controls;
using Kakuro.Ui.Views;

namespace Kakuro.Ui.Services;

/// <summary>
/// Shows the dialogs on top of a window.
/// </summary>
public class DialogService(Window owner) : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message)
    {
        ConfirmDialog dialog = new(title, message);
        return await dialog.ShowDialog<bool>(owner);
    }

    public async Task ShowMessageAsync(string title, string message)
    {
        MessageDialog dialog = new(title, message);
        await dialog.ShowDialog(owner);
    }
}
