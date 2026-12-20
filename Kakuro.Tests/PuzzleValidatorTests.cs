namespace Kakuro.Tests;

public class PuzzleValidatorTests
{
    [Fact]
    public void Validate_UniquePuzzle_HasNoIssues()
    {
        // Arrange
        PuzzleDefinition puzzle = new(5, 5,
        [
            new(new(0, 0), null, null), new(new(0, 1), null, null), new(new(0, 2), null, null), new(new(0, 3), 19, null), new(new(0, 4), 21, null),
            new(new(1, 0), null, null), new(new(1, 1), 13, null), new(new(1, 2), 11, 16),
            new(new(2, 0), null, 10), new(new(3, 0), null, 21), new(new(4, 0), null, 17), new(new(4, 3), null, null), new(new(4, 4), null, null),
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
        Assert.Null(issue.Position);
    }

    [Fact]
    public void Validate_ClueOutsideOfGrid_ReportsErrorAtTheClue()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 7, [new(new(5, 0), null, null), new(new(0, 7), null, null)]));

        // Assert
        var errors = issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        Assert.Equal([new Position(5, 0), new Position(0, 7)], errors.Select(e => e.Position));
    }

    [Fact]
    public void Validate_TwoCluesAtTheSamePosition_ReportsError()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 5, [new(new(0, 0), null, null), new(new(0, 0), null, null)]));

        // Assert
        var error = Assert.Single(issues, i => i.Severity == IssueSeverity.Error);
        Assert.Equal(new Position(0, 0), error.Position);
    }

    [Fact]
    public void Validate_SumWithoutTiles_ReportsErrorWithDirection()
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(5, 5, [new(new(0, 4), null, 5), new(new(4, 0), 5, null)]));

        // Assert
        var errors = issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        Assert.Equal(2, errors.Count);
        Assert.Equal(ClueDirection.Right, errors[0].Direction);
        Assert.Equal(ClueDirection.Down, errors[1].Direction);
    }

    [Theory]
    [InlineData(5, 5, 0)] // A sum of 0 is not "no sum", that is null.
    [InlineData(5, 5, 45)] // Four tiles can't add up to 45.
    [InlineData(11, 5, 50)] // Ten tiles need ten different digits.
    public void Validate_SumNotReachable_ReportsErrorAtTheClue(int rows, int columns, int sum)
    {
        // Act
        var issues = PuzzleValidator.Validate(new PuzzleDefinition(rows, columns, [new(new(0, 0), sum, null)]));

        // Assert
        var error = Assert.Single(issues, i => i.Severity == IssueSeverity.Error);
        Assert.Equal((new Position(0, 0), ClueDirection.Down), (error.Position, error.Direction));
    }

    [Fact]
    public void Validate_TileInNoSum_ReportsWarningOnlyForThatTile()
    {
        // Arrange: the down sum covers column 0, so only the other tiles are uncovered.
        PuzzleDefinition puzzle = new(5, 5, [new(new(0, 0), 10, null)]);

        // Act
        var issues = PuzzleValidator.Validate(puzzle);

        // Assert
        Assert.All(issues, i => Assert.Equal(IssueSeverity.Warning, i.Severity));
        Assert.Equal(20, issues.Count);
        Assert.DoesNotContain(issues, i => i.Position?.Column == 0);
        Assert.Contains(issues, i => i.Position == new Position(0, 1));
    }
}
