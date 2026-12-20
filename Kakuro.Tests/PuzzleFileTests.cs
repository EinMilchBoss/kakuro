namespace Kakuro.Tests;

public class PuzzleFileTests
{
    [Theory]
    [InlineData("dimension-too-small.kkr")]
    [InlineData("dimension-not-a-number.kkr")]
    [InlineData("empty.kkr")]
    [InlineData("size-too-large.kkr")]
    [InlineData("size-too-many-parts.kkr")]
    [InlineData("size-too-small-columns.kkr")]
    public void Parse_InvalidDimension_ReportsProblem(string file)
    {
        // Act
        var result = ParseFixture(file);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData("trailing-newline.kkr")]
    [InlineData("trailing-blank-lines.kkr")]
    public void Parse_TrailingNewlines_AreAccepted(string file)
    {
        // Act
        var result = ParseFixture(file);

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, result.Puzzle!.Rows);
        Assert.Equal(5, result.Puzzle!.Columns);
    }

    [Fact]
    public void Parse_RowsAndColumns_CreatesRectangularGrid()
    {
        // Act
        var result = ParseFixture("rectangular-size.kkr");

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, result.Puzzle!.Rows);
        Assert.Equal(7, result.Puzzle!.Columns);
        Assert.Contains(result.Puzzle!.Clues, clue => clue.Position == new Position(0, 6));
    }

    [Fact]
    public void Parse_PositionOutsideOfRectangularGrid_ReportsProblemForEachLine()
    {
        // Act
        var result = ParseFixture("rectangular-out-of-range.kkr");

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 3", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void Parse_InvalidLine_ReportsProblemWithLineNumber()
    {
        // Act
        var result = ParseFixture("invalid-line.kkr");

        // Assert
        Assert.Contains("Line 3", Assert.Single(result.Problems));
    }

    [Fact]
    public void Parse_PositionOutsideOfGrid_ReportsProblemForEachLine()
    {
        // Act
        var result = ParseFixture("position-out-of-range.kkr");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 3", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void Parse_OnlyBlankLinesAndComments_ReportsProblem()
    {
        // Act
        var result = ParseFixture("only-blank-lines-and-comments.kkr");

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Parse_DimensionAfterCommentsAndBlankLines_IsAccepted()
    {
        // Act
        var result = ParseFixture("dimension-after-comments.kkr");

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, result.Puzzle!.Rows);
        Assert.Equal(5, result.Puzzle!.Columns);
        Assert.Contains(result.Puzzle!.Clues, clue => clue.Position == new Position(0, 1));
    }

    [Fact]
    public void Parse_WhitespaceAroundValues_IsAccepted()
    {
        // Act
        var result = ParseFixture("whitespace-around-values.kkr");

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, result.Puzzle!.Rows);
        Assert.Equal(5, result.Puzzle!.Columns);
        var clue = Assert.Single(result.Puzzle!.Clues, c => c.Position == new Position(0, 1));
        Assert.Equal(14, clue.DownSum);
    }

    [Fact]
    public void Parse_SumOfZero_MeansNoSum()
    {
        // Act
        var result = PuzzleFile.Parse("5\n0,0,0,0\n0,1,14,0\n1,0,0,20\n");

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(new Clue(new Position(0, 0), null, null), result.Puzzle!.Clues[0]);
        Assert.Equal(new Clue(new Position(0, 1), 14, null), result.Puzzle.Clues[1]);
        Assert.Equal(new Clue(new Position(1, 0), null, 20), result.Puzzle.Clues[2]);
    }

    [Fact]
    public void Parse_InvalidDimensionAfterComments_ReportsLineNumberOfDimension()
    {
        // Act
        var result = ParseFixture("dimension-too-small-after-comments.kkr");

        // Assert
        Assert.Contains("Line 3", Assert.Single(result.Problems));
    }

    [Fact]
    public void Parse_ProblemsAfterComments_ReportLineNumbersOfTheFile()
    {
        // Act
        var result = ParseFixture("problems-after-comments.kkr");

        // Assert
        Assert.Equal(3, result.Problems.Count);
        Assert.Contains("Line 5", result.Problems.ElementAt(0));
        Assert.Contains("Line 6", result.Problems.ElementAt(1));
        Assert.Contains("Line 7", result.Problems.ElementAt(2));
    }

    [Fact]
    public void Parse_DuplicatePosition_ReportsProblemWithBothLines()
    {
        // Act
        var result = ParseFixture("duplicate-position.kkr");

        // Assert
        string problem = Assert.Single(result.Problems);
        Assert.Contains("Line 4", problem);
        Assert.Contains("line 2", problem);
    }

    [Fact]
    public void Parse_ClueWithoutTiles_ReportsProblemForEachClue()
    {
        // Act
        var result = ParseFixture("clue-without-tiles.kkr");

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 2", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void Parse_ClueWithMoreThanNineTiles_ReportsProblem()
    {
        // Act
        var result = ParseFixture("clue-with-too-many-tiles.kkr");

        // Assert
        Assert.Contains("Line 2", Assert.Single(result.Problems));
    }

    [Fact]
    public void Parse_SumNotReachable_ReportsProblemForEachClue()
    {
        // Act
        var result = ParseFixture("sum-not-reachable.kkr");

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 2", result.Problems.First());
        Assert.Contains("Line 3", result.Problems.Last());
    }

    [Fact]
    public void Serialize_Puzzle_WritesSizeAndSortedClues()
    {
        // Arrange
        PuzzleDefinition puzzle = new(5, 7, [new(new(1, 0), null, 21), new(new(0, 6), 12, null), new(new(0, 0), null, null)]);

        // Act
        string text = PuzzleFile.Serialize(puzzle);

        // Assert
        Assert.Equal("5,7\n0,0,0,0\n0,6,12,0\n1,0,0,21\n", text);
    }

    [Theory]
    [InlineData("5x5-unique.kkr")]
    [InlineData("rectangular-5x7.kkr")]
    [InlineData("rectangular-7x5.kkr")]
    public void Serialize_ParsedPuzzle_CanBeParsedAgain(string fileName)
    {
        // Arrange
        PuzzleDefinition original = ParseSolverFixture(fileName).Puzzle!;

        // Act
        var result = PuzzleFile.Parse(PuzzleFile.Serialize(original));

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(original.Rows, result.Puzzle!.Rows);
        Assert.Equal(original.Columns, result.Puzzle.Columns);
        Assert.Equal(original.Clues.OrderBy(c => c.Position.Row).ThenBy(c => c.Position.Column), result.Puzzle.Clues);
    }

    private static PuzzleParseResult ParseSolverFixture(string fileName) =>
        PuzzleFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Solver", fileName)));

    private static PuzzleParseResult ParseFixture(string fileName) =>
        PuzzleFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "PuzzleFile", fileName)));
}
