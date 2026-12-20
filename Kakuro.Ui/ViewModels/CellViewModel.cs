using CommunityToolkit.Mvvm.ComponentModel;

namespace Kakuro.Ui.ViewModels;

/// <summary>
/// A cell of the grid. A black cell holds the sums of its clue, a white cell can hold a digit of the solution.
/// </summary>
public partial class CellViewModel : ViewModelBase
{
    public int Row { get; }
    public int Column { get; }

    /// <summary>
    /// The sums are kept when the cell becomes white, so that making it black again restores them.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBlack { get; set; }

    /// <summary>
    /// Null means that there is no sum in that direction.
    /// </summary>
    [ObservableProperty]
    public partial int? DownSum { get; set; }

    /// <summary>
    /// Null means that there is no sum in that direction.
    /// </summary>
    [ObservableProperty]
    public partial int? RightSum { get; set; }

    /// <summary>
    /// The digit of the solution, null if there is none.
    /// </summary>
    [ObservableProperty]
    public partial int? Value { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public CellViewModel(int row, int column, bool isBlack = false, int? downSum = null, int? rightSum = null)
    {
        Row = row;
        Column = column;
        IsBlack = isBlack;
        DownSum = downSum;
        RightSum = rightSum;
    }
}
