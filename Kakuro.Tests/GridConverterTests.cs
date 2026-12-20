namespace Kakuro.Tests;

public class GridConverterTests
{
    [Theory]
    [InlineData("dimension-too-small.kkr")]
    [InlineData("dimension-not-a-number.kkr")]
    [InlineData("empty.kkr")]
    [InlineData("size-too-large.kkr")]
    [InlineData("size-too-many-parts.kkr")]
    [InlineData("size-too-small-columns.kkr")]
    public void ParseFromImport_InvalidDimension_ReportsProblem(string file)
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf(file), out _);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData("trailing-newline.kkr")]
    [InlineData("trailing-blank-lines.kkr")]
    public void ParseFromImport_TrailingNewlines_AreAccepted(string file)
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf(file), out var grid);

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, grid.Rows);
        Assert.Equal(5, grid.Columns);
    }

    [Fact]
    public void ParseFromImport_RowsAndColumns_CreatesRectangularGrid()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("rectangular-size.kkr"), out var grid);

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, grid.Rows);
        Assert.Equal(7, grid.Columns);
        Assert.IsType<SetTile>(grid[0, 6]);
        Assert.IsType<VarTile>(grid[4, 6]);
    }

    [Fact]
    public void ParseFromImport_PositionOutsideOfRectangularGrid_ReportsProblemForEachLine()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("rectangular-out-of-range.kkr"), out _);

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 3", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void ParseFromImport_InvalidLine_ReportsProblemWithLineNumber()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("invalid-line.kkr"), out _);

        // Assert
        Assert.Contains("Line 3", Assert.Single(result.Problems));
    }

    [Fact]
    public void ParseFromImport_PositionOutsideOfGrid_ReportsProblemForEachLine()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("position-out-of-range.kkr"), out _);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 3", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void ParseFromImport_OnlyBlankLinesAndComments_ReportsProblem()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("only-blank-lines-and-comments.kkr"), out _);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void ParseFromImport_DimensionAfterCommentsAndBlankLines_IsAccepted()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("dimension-after-comments.kkr"), out var grid);

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, grid.Rows);
        Assert.Equal(5, grid.Columns);
        Assert.IsType<SetTile>(grid[0, 1]);
    }

    [Fact]
    public void ParseFromImport_WhitespaceAroundValues_IsAccepted()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("whitespace-around-values.kkr"), out var grid);

        // Assert
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        Assert.Equal(5, grid.Rows);
        Assert.Equal(5, grid.Columns);
        var tile = Assert.IsType<SetTile>(grid[0, 1]);
        Assert.Equal(14, tile.DownSum);
    }

    [Fact]
    public void ParseFromImport_InvalidDimensionAfterComments_ReportsLineNumberOfDimension()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("dimension-too-small-after-comments.kkr"), out _);

        // Assert
        Assert.Contains("Line 3", Assert.Single(result.Problems));
    }

    [Fact]
    public void ParseFromImport_ProblemsAfterComments_ReportLineNumbersOfTheFile()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("problems-after-comments.kkr"), out _);

        // Assert
        Assert.Equal(3, result.Problems.Count);
        Assert.Contains("Line 5", result.Problems.ElementAt(0));
        Assert.Contains("Line 6", result.Problems.ElementAt(1));
        Assert.Contains("Line 7", result.Problems.ElementAt(2));
    }

    [Fact]
    public void ParseFromImport_DuplicatePosition_ReportsProblemWithBothLines()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("duplicate-position.kkr"), out _);

        // Assert
        string problem = Assert.Single(result.Problems);
        Assert.Contains("Line 4", problem);
        Assert.Contains("line 2", problem);
    }

    [Fact]
    public void ParseFromImport_ClueWithoutTiles_ReportsProblemForEachClue()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("clue-without-tiles.kkr"), out _);

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 2", result.Problems.First());
        Assert.Contains("Line 4", result.Problems.Last());
    }

    [Fact]
    public void ParseFromImport_ClueWithMoreThanNineTiles_ReportsProblem()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("clue-with-too-many-tiles.kkr"), out _);

        // Assert
        Assert.Contains("Line 2", Assert.Single(result.Problems));
    }

    [Fact]
    public void ParseFromImport_SumNotReachable_ReportsProblemForEachClue()
    {
        // Act
        var result = GridConverter.ParseFromImport(PathOf("sum-not-reachable.kkr"), out _);

        // Assert
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("Line 2", result.Problems.First());
        Assert.Contains("Line 3", result.Problems.Last());
    }

    private static string PathOf(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "GridConverter", fileName);
}
