using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Kakuro.Ui.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Result { get; set; } = "";

    // Temporary: proves that the UI can use the library. Replaced by the real editor.
    [RelayCommand]
    private void SolveSample()
    {
        PuzzleDefinition puzzle = new(5, 5,
        [
            new(new(0, 0), 0, 0), new(new(0, 1), 0, 0), new(new(0, 2), 0, 0), new(new(0, 3), 19, 0), new(new(0, 4), 21, 0),
            new(new(1, 0), 0, 0), new(new(1, 1), 13, 0), new(new(1, 2), 11, 16),
            new(new(2, 0), 0, 10), new(new(3, 0), 0, 21), new(new(4, 0), 0, 17), new(new(4, 3), 0, 0), new(new(4, 4), 0, 0),
        ]);

        SolveResult result = KakuroSolver.Solve(puzzle);

        StringBuilder text = new();
        text.AppendLine($"{result.Status}, unique: {result.IsUnique}");
        for (int row = 0; row < result.Rows; row++)
        {
            for (int column = 0; column < result.Columns; column++)
                text.Append(result[row, column]?.ToString() ?? "-").Append(' ');
            text.AppendLine();
        }
        Result = text.ToString();
    }
}
