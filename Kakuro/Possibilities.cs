using System.Text;

namespace Kakuro;

public record class Possibilities : IPrintable
{
    private const int MinValue = 1;
    private const int MaxValue = 9;
    private const ushort AllPossibilities = 0b111111111;

    private ushort _bits;

    public static Possibilities All() =>
        new(AllPossibilities);

    public Possibilities(IEnumerable<int> values)
    {
        foreach (var value in values)
            AddValue(value);
    }

    private Possibilities(ushort bits)
    {
        _bits = bits;
    }

    public IEnumerable<int> GetValues()
    {
        for (int value = MinValue; value <= MaxValue; value++)
        {
            if (ContainsValue(value))
                yield return value;
        }
    }

    public bool ContainsValue(int value)
    {
        ThrowIfInvalidValue(value);

        var result = _bits & (1 << (value - 1));
        return result > 0;
    }

    public void AddValue(int value)
    {
        ThrowIfInvalidValue(value);

        _bits |= (ushort)(1 << (value - 1));
    }

    public void RemoveValue(int value)
    {
        ThrowIfInvalidValue(value);

        _bits &= (ushort)~(1 << (value - 1));
    }

    public void RetainIntersection(Possibilities other)
    {
        for (int value = MinValue; value <= MaxValue; value++)
        {
            if (!other.ContainsValue(value))
                RemoveValue(value);
        }
    }

    private static void ThrowIfInvalidValue(int value)
    {
        if (value is < MinValue or > MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value));
    }

    public string Print() =>
        string.Join(", ", GetValues());
}