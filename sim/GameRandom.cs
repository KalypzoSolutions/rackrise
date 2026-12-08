namespace RackRise.Sim;

/// <summary>
/// Zufall mit speicherbarem Zustand (SplitMix64). Liegt im Spielstand, damit Laden denselben Verlauf ergibt
/// und Tests reproduzierbar sind (docs/features/customers/design.md, Regel 14).
/// </summary>
public sealed class GameRandom
{
    public GameRandom(ulong state) => State = state;

    /// <summary>Neuer Zufall mit einem Startwert aus der Uhr.</summary>
    public static GameRandom FromTime() => new((ulong)DateTime.UtcNow.Ticks);

    public ulong State { get; private set; }

    public ulong NextULong()
    {
        var z = State += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>Zahl in [0, 1).</summary>
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

    /// <summary>Ganze Zahl in [min, maxInclusive].</summary>
    public int Range(int min, int maxInclusive) => min + (int)(NextULong() % (ulong)(maxInclusive - min + 1));

    /// <summary>True mit <paramref name="percent"/> % Wahrscheinlichkeit.</summary>
    public bool Chance(double percent) => NextDouble() * 100 < percent;

    public T Pick<T>(IReadOnlyList<T> items) => items[Range(0, items.Count - 1)];
}
