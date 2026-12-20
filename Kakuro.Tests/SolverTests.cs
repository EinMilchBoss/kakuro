using Xunit.Sdk;

namespace Kakuro.Tests;

public class SolverTests
{
    [Fact]
    public void Solve_UniquePuzzle_FindsTheOnlySolution()
    {
        // Arrange
        Grid grid = LoadPuzzle("5x5-unique.kkr");
        int?[,] expected =
        {
            { null, null, null, null, null },
            { null, null, null, 7, 9 },
            { null, 1, 2, 3, 4 },
            { null, 3, 1, 9, 8 },
            { null, 9, 8, null, null },
        };

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.True(solved);
        for (int y = 0; y < grid.Rows; y++)
        {
            for (int x = 0; x < grid.Columns; x++)
                Assert.Equal(expected[y, x], (grid[y, x] as VarTile)?.Value);
        }
    }

    [Fact]
    public void Solve_PuzzleWithSeveralSolutions_FindsAValidSolution()
    {
        // Arrange
        Grid grid = LoadPuzzle("5x5-full-block.kkr");

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.True(solved);
        AssertAllConstraintsHold(grid);
    }

    [Theory]
    [InlineData("rectangular-5x7.kkr", 5, 7)]
    [InlineData("rectangular-7x5.kkr", 7, 5)]
    public void Solve_RectangularPuzzle_FillsEveryWhiteTile(string file, int rows, int columns)
    {
        // Arrange
        Grid grid = LoadPuzzle(file);

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.True(solved);
        Assert.Equal(rows, grid.Rows);
        Assert.Equal(columns, grid.Columns);
        AssertAllConstraintsHold(grid);
        Assert.Equal(24, grid.Constraints.SelectMany(c => c.VarTiles).Distinct().Count());
    }

    [Fact]
    public void Solve_PuzzleWithoutSolution_ReturnsFalse()
    {
        // Arrange
        Grid grid = LoadPuzzle("5x5-unsolvable.kkr");

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.False(solved);
    }

    private static Grid LoadPuzzle(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Solver", fileName);

        var result = PuzzleFile.Parse(File.ReadAllText(path));

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        return Grid.FromPuzzle(result.Puzzle!);
    }

    private static void AssertAllConstraintsHold(Grid grid)
    {
        foreach (var constraint in grid.Constraints)
        {
            List<int> values = constraint.VarTiles
                .Select(t => t.Value ?? throw new XunitException($"Tile ({t.Row}, {t.Column}) has no value."))
                .ToList();

            Assert.Equal(constraint.Sum, values.Sum());
            Assert.Equal(values.Count, values.Distinct().Count());
        }
    }
}
