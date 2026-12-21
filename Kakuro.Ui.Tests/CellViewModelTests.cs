using Kakuro.Ui.ViewModels;

namespace Kakuro.Ui.Tests;

public class CellViewModelTests
{
    [Fact]
    public void CommitEdit_TypedDigits_BecomeTheSum()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true);
        cell.BeginEdit(ClueDirection.Down);

        // Act
        cell.AppendDigit(1);
        cell.AppendDigit(3);
        cell.CommitEdit();

        // Assert
        Assert.Equal(13, cell.DownSum);
        Assert.Null(cell.RightSum);
        Assert.False(cell.IsEditing);
    }

    [Fact]
    public void CommitEdit_WithoutTypingAnything_KeepsTheSum()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true, downSum: 13);
        cell.BeginEdit(ClueDirection.Down);

        // Act
        cell.CommitEdit();

        // Assert
        Assert.Equal(13, cell.DownSum);
    }

    [Fact]
    public void RemoveLastDigit_BeforeTypingAnything_RemovesTheWholeSum()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true, downSum: 13);
        cell.BeginEdit(ClueDirection.Down);

        // Act
        cell.RemoveLastDigit();
        cell.CommitEdit();

        // Assert
        Assert.Null(cell.DownSum);
    }

    [Fact]
    public void AppendDigit_BeforeTypingAnything_ReplacesTheSum()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true, downSum: 13);
        cell.BeginEdit(ClueDirection.Down);

        // Act
        cell.AppendDigit(2);
        cell.CommitEdit();

        // Assert
        Assert.Equal(2, cell.DownSum);
    }

    [Fact]
    public void CancelEdit_KeepsThePreviousSum()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true, rightSum: 16);
        cell.BeginEdit(ClueDirection.Right);
        cell.AppendDigit(4);

        // Act
        cell.CancelEdit();

        // Assert
        Assert.Equal(16, cell.RightSum);
        Assert.False(cell.IsEditing);
    }

    [Theory]
    [InlineData(new[] { 4, 5 }, "45")]
    [InlineData(new[] { 4, 6 }, "4")] // 46 is more than nine different digits can add up to.
    [InlineData(new[] { 0, 7 }, "7")] // A sum can't start with 0.
    [InlineData(new[] { 1, 0, 9 }, "10")] // The third digit would lead to 109.
    public void AppendDigit_IgnoresDigitsThatLeadToInvalidSums(int[] digits, string expectedText)
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true);
        cell.BeginEdit(ClueDirection.Down);

        // Act
        foreach (int digit in digits)
            cell.AppendDigit(digit);

        // Assert
        Assert.Equal(expectedText, cell.EditText);
    }

    [Fact]
    public void RemoveLastDigit_RemovesOnlyTheLastDigit()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true);
        cell.BeginEdit(ClueDirection.Down);
        cell.AppendDigit(2);
        cell.AppendDigit(1);

        // Act
        cell.RemoveLastDigit();

        // Assert
        Assert.Equal("2", cell.EditText);
    }

    [Fact]
    public void BeginEdit_OtherSum_ConfirmsTheSumEditedBefore()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true);
        cell.BeginEdit(ClueDirection.Down);
        cell.AppendDigit(9);

        // Act
        cell.BeginEdit(ClueDirection.Right);

        // Assert
        Assert.Equal(9, cell.DownSum);
        Assert.True(cell.IsEditingRight);
    }

    [Fact]
    public void SumText_ShowsThePreviousSumUntilTypingStartsAndThenTheTypedDigits()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true, downSum: 13, rightSum: 16);

        // Act & Assert
        Assert.Equal("13", cell.DownSumText);
        cell.BeginEdit(ClueDirection.Down);
        Assert.Equal("13", cell.DownSumText);
        cell.AppendDigit(7);
        Assert.Equal("7", cell.DownSumText);
        Assert.Equal("16", cell.RightSumText);
        cell.CancelEdit();
        Assert.Equal("13", cell.DownSumText);
    }

    [Fact]
    public void SumText_EditingWithoutAnySum_ShowsAnUnderscore()
    {
        // Arrange
        CellViewModel cell = new(1, 1, isBlack: true);

        // Act
        cell.BeginEdit(ClueDirection.Right);

        // Assert
        Assert.Equal("_", cell.RightSumText);
        Assert.Equal("", cell.DownSumText);
    }

    [Fact]
    public void SumText_WithoutSum_IsEmpty()
    {
        // Act
        CellViewModel cell = new(1, 1, isBlack: true);

        // Assert
        Assert.Equal("", cell.DownSumText);
        Assert.Equal("", cell.RightSumText);
    }
}
