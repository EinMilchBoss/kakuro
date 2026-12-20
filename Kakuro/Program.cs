namespace Kakuro;

public static class Program
{
    public static int Main()
    {
        var result = GridConverter.ParseFromImport("test.kkr", out var grid);
        if (!result.IsSuccess)
        {
            Console.Error.WriteLine("Error!");
            Console.Error.WriteLine(string.Join(Environment.NewLine, result.Problems));
            return 1;
        }

        PrintGrid(grid);
        PrintConstraints(grid.Constraints);

        bool solved = new Solver(grid).Solve();
        Console.WriteLine(solved ? "Solved:" : "Could not solve completely:");
        PrintGrid(grid);

        return 0;
    }

    private static void PrintGrid(Grid grid)
    {
        for (int y = 0; y < grid.Dimensions; y++)
        {
            Console.Write('|');
            for (int x = 0; x < grid.Dimensions; x++)
            {
                Console.Write($"{grid[y, x].Print()}|");
            }
            Console.WriteLine();
        }
    }

    private static void PrintConstraints(IEnumerable<Constraint> constraints)
    {
        foreach (Constraint constraint in constraints)
            Console.WriteLine(constraint.Print());
    }
}