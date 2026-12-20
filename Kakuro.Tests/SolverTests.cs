using Xunit.Sdk;

namespace Kakuro.Tests;

public class SolverTests
{
    [Fact]
    public void Solve_UniquePuzzle_FindsTheOnlySolution()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-unique.kkr");
        int?[,] expected =
        {
            { null, null, null, null, null },
            { null, null, null, 7, 9 },
            { null, 1, 2, 3, 4 },
            { null, 3, 1, 9, 8 },
            { null, 9, 8, null, null },
        };

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle);

        // Assert
        Assert.Equal(SolveStatus.Solved, result.Status);
        for (int row = 0; row < result.Rows; row++)
        {
            for (int column = 0; column < result.Columns; column++)
                Assert.Equal(expected[row, column], result[row, column]);
        }
    }

    [Fact]
    public void Solve_PuzzleWithSeveralSolutions_FindsAValidSolution()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-full-block.kkr");

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle);

        // Assert
        Assert.Equal(SolveStatus.Solved, result.Status);
        AssertAllSumsHold(puzzle, result);
    }

    [Theory]
    [InlineData("rectangular-5x7.kkr", 5, 7)]
    [InlineData("rectangular-7x5.kkr", 7, 5)]
    public void Solve_RectangularPuzzle_FillsEveryWhiteTile(string file, int rows, int columns)
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle(file);

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle);

        // Assert
        Assert.Equal(SolveStatus.Solved, result.Status);
        Assert.Equal(rows, result.Rows);
        Assert.Equal(columns, result.Columns);
        AssertAllSumsHold(puzzle, result);

        int filledTiles = Enumerable.Range(0, rows)
            .SelectMany(row => Enumerable.Range(0, columns).Select(column => result[row, column]))
            .Count(value => value.HasValue);
        Assert.Equal(rows * columns - puzzle.Clues.Count, filledTiles);
    }

    [Fact]
    public void Solve_PuzzleWithoutSolution_ReturnsNoSolutionWithoutValues()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-unsolvable.kkr");

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle);

        // Assert
        Assert.Equal(SolveStatus.NoSolution, result.Status);
        Assert.Equal(5, result.Rows);
        Assert.Equal(5, result.Columns);
        for (int row = 0; row < result.Rows; row++)
        {
            for (int column = 0; column < result.Columns; column++)
                Assert.Null(result[row, column]);
        }
    }

    [Theory]
    [InlineData("5x5-unique.kkr", true)]
    [InlineData("5x5-full-block.kkr", false)]
    public void Solve_ByDefault_ReportsIfTheSolutionIsUnique(string file, bool expectedIsUnique)
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle(file);

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle);

        // Assert
        Assert.Equal(SolveStatus.Solved, result.Status);
        Assert.Equal(expectedIsUnique, result.IsUnique);
    }

    [Fact]
    public void Solve_PuzzleWithSeveralSolutions_ReturnsTheFirstSolutionFound()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-full-block.kkr");

        // Act
        SolveResult checkedResult = KakuroSolver.Solve(puzzle, new SolveOptions(CheckUniqueness: true));
        SolveResult uncheckedResult = KakuroSolver.Solve(puzzle, new SolveOptions(CheckUniqueness: false));

        // Assert: searching for a second solution doesn't change which one is returned.
        for (int row = 0; row < puzzle.Rows; row++)
        {
            for (int column = 0; column < puzzle.Columns; column++)
                Assert.Equal(uncheckedResult[row, column], checkedResult[row, column]);
        }
        AssertAllSumsHold(puzzle, checkedResult);
    }

    [Fact]
    public void Solve_WithoutUniquenessCheck_LeavesIsUniqueUnknown()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-unique.kkr");

        // Act
        SolveResult result = KakuroSolver.Solve(puzzle, new SolveOptions(CheckUniqueness: false));

        // Assert
        Assert.Equal(SolveStatus.Solved, result.Status);
        Assert.Null(result.IsUnique);
    }

    [Fact]
    public void Solve_PuzzleWithoutSolution_LeavesIsUniqueUnknown()
    {
        // Act
        SolveResult result = KakuroSolver.Solve(LoadPuzzle("5x5-unsolvable.kkr"));

        // Assert
        Assert.Null(result.IsUnique);
    }

    [Fact]
    public void Solve_CancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        PuzzleDefinition puzzle = LoadPuzzle("5x5-unique.kkr");
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        // Act & Assert
        Assert.Throws<OperationCanceledException>(() => KakuroSolver.Solve(puzzle, cancellationToken: cancellation.Token));
    }

    [Fact]
    public void Solve_InvalidPuzzle_Throws()
    {
        // Arrange: four tiles can't add up to 45.
        PuzzleDefinition puzzle = new(5, 5, [new(new(0, 0), 45, null)]);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => KakuroSolver.Solve(puzzle));
    }

    private static PuzzleDefinition LoadPuzzle(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Solver", fileName);

        var result = PuzzleFile.Parse(File.ReadAllText(path));

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Problems));
        return result.Puzzle!;
    }

    private static void AssertAllSumsHold(PuzzleDefinition puzzle, SolveResult result)
    {
        HashSet<Position> blackCells = puzzle.Clues
            .Select(clue => clue.Position)
            .ToHashSet();

        foreach (Clue clue in puzzle.Clues)
        {
            AssertRunHolds(clue.RightSum, clue.Position, rowStep: 0, columnStep: 1);
            AssertRunHolds(clue.DownSum, clue.Position, rowStep: 1, columnStep: 0);
        }

        void AssertRunHolds(int? sum, Position origin, int rowStep, int columnStep)
        {
            if (sum is null)
                return;

            List<int> values = [];
            Position position = new(origin.Row + rowStep, origin.Column + columnStep);
            while (position.Row < result.Rows && position.Column < result.Columns && !blackCells.Contains(position))
            {
                values.Add(result[position.Row, position.Column]
                    ?? throw new XunitException($"Tile ({position.Row}, {position.Column}) has no value."));
                position = new(position.Row + rowStep, position.Column + columnStep);
            }

            Assert.Equal(sum.Value, values.Sum());
            Assert.Equal(values.Count, values.Distinct().Count());
        }
    }
}
