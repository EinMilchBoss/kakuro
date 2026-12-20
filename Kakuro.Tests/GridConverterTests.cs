namespace Kakuro.Tests;

public class GridConverterTests
{
    [Theory]
    [InlineData("dimension-too-small.kkr")]
    [InlineData("dimension-not-a-number.kkr")]
    [InlineData("empty.kkr")]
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
        Assert.Equal(5, grid.Dimensions);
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

    private static string PathOf(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "GridConverter", fileName);
}
