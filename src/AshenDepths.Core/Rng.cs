namespace AshenDepths.Core;

/// <summary>
/// Seedable RNG with serializable state (xorshift64*), so a resumed run
/// continues the exact sequence instead of re-seeding from the run seed.
/// </summary>
public sealed class Rng
{
    private const ulong FallbackState = 0x9E3779B97F4A7C15UL;

    private ulong _state;

    public int Seed { get; }

    /// <summary>Current generator state; persist this to resume mid-sequence.</summary>
    public ulong State => _state;

    public Rng(int seed) : this(seed, 0)
    {
    }

    public Rng(int seed, ulong state)
    {
        Seed = seed;
        _state = state != 0 ? state : SeedState(seed);
    }

    private static ulong SeedState(int seed)
    {
        // SplitMix64-style warm-up so nearby seeds diverge immediately.
        var z = unchecked((ulong)seed + FallbackState);
        z = (z ^ (z >> 30)) * unchecked(0xBF58476D1CE4E5B9UL);
        z = (z ^ (z >> 27)) * unchecked(0x94D049BB133111EBUL);
        z ^= z >> 31;
        return z == 0 ? FallbackState : z;
    }

    private ulong NextUInt64()
    {
        var x = _state;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        _state = x;
        return x * unchecked(0x2545F4914F6CDD1DUL);
    }

    private double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    public int NextInt(int minInclusive, int maxInclusive)
    {
        if (maxInclusive < minInclusive) throw new ArgumentOutOfRangeException(nameof(maxInclusive));
        var range = (long)maxInclusive - minInclusive + 1;
        return minInclusive + (int)(NextDouble() * range);
    }

    public float NextFloat(float min, float max) => min + (float)NextDouble() * (max - min);

    /// <summary>True with the given percent chance.</summary>
    public bool Chance(int percent) => NextInt(0, 99) < percent;

    /// <summary>True with the given probability (0..1).</summary>
    public bool Chance(double probability) => NextDouble() < probability;

    public T Pick<T>(IReadOnlyList<T> list)
    {
        if (list.Count == 0) throw new InvalidOperationException("Cannot pick from an empty list.");
        return list[NextInt(0, list.Count - 1)];
    }

    public List<T> Shuffled<T>(IEnumerable<T> source)
    {
        var list = source.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = NextInt(0, i);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
