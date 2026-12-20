namespace Kakuro.Tests;

public class PuzzleValidatorTests
{
    [Fact]
    public void Validate_UniquePuzzle_HasNoIssues()
    {
        // Arrange
        PuzzleDefinition puzzle = new(5, 5,
        [
            new(0, 0, 0, 0), new(0, 1, 0, 0), new(0, 2, 0, 0), new(0, 3, 19, 0), new(0, 4, 21, 0),
            new(1, 0, 0, 0), new(1, 1, 13, 0), new(1, 2, 11, 16),
            new(2, 0, 0, 10), new(3, 0, 0, 21), new(4, 0, 0, 17), new(4, 3, 0, 0), new(4, 4, 0, 0),
        ]);

        // Act
        var issues = PuzzleValidator.Validate(puzzle);

        // Assert
        Assert.Empty(issues);
    }

    [Theory]
    [InlineData(4, 5)]
    [InlineData(5, 4)]
    [InlineData(31, 5)]
    [InlineData(5, 31)]
    public void Validate_SizeOutsideOfLimits_ReportsError(int rows, int columns)
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(rows, columns, []));

        // Assert
        var issue = Assert.Single(issues);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Null(issue.Row);
        Assert.Null(issue.Column);
    }

    [Fact]
    public void Validate_ClueOutsideOfGrid_ReportsErrorAtTheClue()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 7, [new(5, 0, 0, 0), new(0, 7, 0, 0)]));

        // Assert
        var errors = issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        Assert.Equal([(5, 0), (0, 7)], errors.Select(e => (e.Row!.Value, e.Column!.Value)));
    }

    [Fact]
    public void Validate_TwoCluesAtTheSamePosition_ReportsError()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 5, [new(0, 0, 0, 0), new(0, 0, 0, 0)]));

        // Assert
        var error = Assert.Single(issues, i => i.Severity == IssueSeverity.Error);
        Assert.Equal((0, 0), (error.Row, error.Column));
    }

    [Fact]
    public void Validate_SumWithoutTiles_ReportsErrorWithDirection()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 5, [new(0, 4, 0, 5), new(4, 0, 5, 0)]));

        // Assert
        var errors = issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        Assert.Equal(2, errors.Count);
        Assert.Equal(ClueDirection.Right, errors[0].Direction);
        Assert.Equal(ClueDirection.Down, errors[1].Direction);
    }

    [Theory]
    [InlineData(5, 5, 45)] // Four tiles can't add up to 45.
    [InlineData(11, 5, 50)] // Ten tiles need ten different digits.
    public void Validate_SumNotReachable_ReportsErrorAtTheClue(int rows, int columns, int sum)
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(rows, columns, [new(0, 0, sum, 0)]));

        // Assert
        var error = Assert.Single(issues, i => i.Severity == IssueSeverity.Error);
        Assert.Equal((0, 0, ClueDirection.Down), (error.Row, error.Column, error.Direction));
    }

    [Fact]
    public void Validate_TileInNoSum_ReportsWarningOnlyForThatTile()
    {
        // Arrange: the down sum covers column 0, so only the other tiles are uncovered.
        PuzzleDefinition puzzle = new(5, 5, [new(0, 0, 10, 0)]);

        // Act
        var issues = PuzzleValidator.Validate(puzzle);

        // Assert
        Assert.All(issues, i => Assert.Equal(IssueSeverity.Warning, i.Severity));
        Assert.Equal(20, issues.Count);
        Assert.DoesNotContain(issues, i => i.Column == 0);
        Assert.Contains(issues, i => i.Row == 0 && i.Column == 1);
    }
}
