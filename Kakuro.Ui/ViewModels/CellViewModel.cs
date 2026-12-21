using CommunityToolkit.Mvvm.ComponentModel;

namespace Kakuro.Ui.ViewModels;

/// <summary>
/// A cell of the grid. A black cell holds the sums of its clue, a white cell can hold a digit of the solution.
/// </summary>
public partial class CellViewModel : ViewModelBase
{
    // Nine different digits add up to at most 45.
    private const int MaxSum = 45;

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
    [NotifyPropertyChangedFor(nameof(DownSumText))]
    public partial int? DownSum { get; set; }

    /// <summary>
    /// Null means that there is no sum in that direction.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RightSumText))]
    public partial int? RightSum { get; set; }

    /// <summary>
    /// The digit of the solution, null if there is none.
    /// </summary>
    [ObservableProperty]
    public partial int? Value { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Whether the cell is part of a problem that makes the puzzle unsolvable.
    /// </summary>
    [ObservableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Whether the cell is part of a problem that doesn't prevent solving, and has no error.
    /// </summary>
    [ObservableProperty]
    public partial bool HasWarning { get; set; }

    /// <summary>
    /// The description of the problems of the cell, null if there are none.
    /// </summary>
    [ObservableProperty]
    public partial string? IssueMessage { get; set; }

    /// <summary>
    /// The sum that is being typed, null if no sum is being edited.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing), nameof(IsEditingDown), nameof(IsEditingRight), nameof(DownSumText), nameof(RightSumText))]
    public partial ClueDirection? EditingDirection { get; set; }

    /// <summary>
    /// The digits typed so far for the sum that is being edited.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DownSumText), nameof(RightSumText))]
    public partial string EditText { get; set; } = "";

    public bool IsEditing => EditingDirection is not null;

    public bool IsEditingDown => EditingDirection == ClueDirection.Down;

    public bool IsEditingRight => EditingDirection == ClueDirection.Right;

    /// <summary>
    /// The down sum as shown: the digits typed so far while it is edited, an empty text if there is no sum.
    /// </summary>
    public string DownSumText => GetSumText(ClueDirection.Down, DownSum);

    /// <summary>
    /// The right sum as shown: the digits typed so far while it is edited, an empty text if there is no sum.
    /// </summary>
    public string RightSumText => GetSumText(ClueDirection.Right, RightSum);

    public CellViewModel(int row, int column, bool isBlack = false, int? downSum = null, int? rightSum = null)
    {
        Row = row;
        Column = column;
        IsBlack = isBlack;
        DownSum = downSum;
        RightSum = rightSum;
    }

    /// <summary>
    /// Starts typing a new value for the sum. A sum that was edited before is confirmed.
    /// </summary>
    public void BeginEdit(ClueDirection direction)
    {
        CommitEdit();
        EditingDirection = direction;
        EditText = "";
    }

    /// <summary>
    /// Adds a digit to the sum that is being edited. Digits that would lead to a sum
    /// outside of 1 to 45 are ignored.
    /// </summary>
    public void AppendDigit(int digit)
    {
        if (!IsEditing || digit is < 0 or > 9)
            return;

        int sum = int.Parse(EditText + digit);
        if (sum is < 1 or > MaxSum)
            return;

        EditText += digit;
    }

    public void RemoveLastDigit()
    {
        if (IsEditing && EditText.Length > 0)
            EditText = EditText[..^1];
    }

    /// <summary>
    /// Takes over the typed sum. Without any digits, the sum is removed.
    /// </summary>
    public void CommitEdit()
    {
        if (EditingDirection is not ClueDirection direction)
            return;

        int? sum = EditText.Length == 0 ? null : int.Parse(EditText);
        if (direction == ClueDirection.Down)
            DownSum = sum;
        else
            RightSum = sum;

        CancelEdit();
    }

    /// <summary>
    /// Discards the typed sum and keeps the previous one.
    /// </summary>
    public void CancelEdit()
    {
        EditingDirection = null;
        EditText = "";
    }

    private string GetSumText(ClueDirection direction, int? sum)
    {
        if (EditingDirection != direction)
            return sum?.ToString() ?? "";

        // An underscore shows that the sum is being edited, even though nothing is typed yet.
        return EditText.Length == 0 ? "_" : EditText;
    }
}
