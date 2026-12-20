namespace Kakuro;

internal static class PossiblitiesCalculator
{
    public static List<Possibilities> CalculatePossibilities(int sum, int n)
    {
        static IEnumerable<IEnumerable<int>> Recurse(int sum, int n, int min)
        {
            if (n == 1)
            {
                if (sum >= min && sum <= 9)
                    yield return [sum];

                yield break;
            }

            for (int i = min; i <= sum / n; i++)
            {
                foreach (var rest in Recurse(sum - i, n - 1, i + 1))
                {
                    yield return new[] { i }.Concat(rest);
                }
            }
        }

        return Recurse(sum, n, 1)
            .Select(summands => new Possibilities(summands))
            .ToList();
    }
}