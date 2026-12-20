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
        for (int y = 0; y < grid.Dimensions; y++)
        {
            for (int x = 0; x < grid.Dimensions; x++)
                Assert.Equal(expected[y, x], (grid[y, x] as VarTile)?.Value);
        }
    }

    [Theory]
    [InlineData("3x3-two-solutions.kkr")]
    [InlineData("5x5-full-block.kkr")]
    public void Solve_PuzzleWithSeveralSolutions_FindsAValidSolution(string puzzle)
    {
        // Arrange
        Grid grid = LoadPuzzle(puzzle);

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.True(solved);
        AssertAllConstraintsHold(grid);
    }

    [Fact]
    public void Solve_PuzzleWithoutSolution_ReturnsFalse()
    {
        // Arrange
        Grid grid = LoadPuzzle("3x3-unsolvable.kkr");

        // Act
        bool solved = new Solver(grid).Solve();

        // Assert
        Assert.False(solved);
    }

    private static Grid LoadPuzzle(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Puzzles", fileName);

        var result = GridConverter.ParseFromImport(path, out Grid grid);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        return grid;
    }

    private static void AssertAllConstraintsHold(Grid grid)
    {
        foreach (var constraint in grid.Constraints)
        {
            List<int> values = constraint.VarTiles
                .Select(t => t.Value ?? throw new XunitException($"Tile ({t.Y}, {t.X}) has no value."))
                .ToList();

            Assert.Equal(constraint.Sum, values.Sum());
            Assert.Equal(values.Count, values.Distinct().Count());
        }
    }
}
