using System.Numerics;
using System.Text;

namespace Kakuro;

public record class Possibilities : IPrintable
{
    private const int MinValue = 1;
    private const int MaxValue = 9;
    private const ushort AllPossibilities = 0b111111111;
    private const ushort NoPossibilities = 0b000000000;

    private ushort _bits;

    public static Possibilities All() =>
        new(AllPossibilities);

    public static Possibilities None() =>
        new(NoPossibilities);

    public Possibilities(IEnumerable<int> values)
    {
        foreach (var value in values)
            AddValue(value);
    }

    private Possibilities(ushort bits)
    {
        _bits = bits;
    }

    public Possibilities Copy() =>
        new(_bits);

    public int Count() =>
        BitOperations.PopCount(_bits);

    public bool IsUnambiguous() =>
        // We check if the value is a power of two.
        _bits > 0 && (_bits & (_bits - 1)) == 0;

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

    public void RetainAll(Possibilities other)
    {
        _bits &= other._bits;
    }

    public void AddAll(Possibilities other)
    {
        _bits |= other._bits;
    }

    public string Print() =>
        string.Join(", ", GetValues());

    private static void ThrowIfInvalidValue(int value)
    {
        if (value is < MinValue or > MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value));
    }
}