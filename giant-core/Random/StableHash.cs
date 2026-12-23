namespace GiantCore.Random;

/// <summary>
/// Einzige Zufallsquelle: derselbe Startwert, Schritt und Zweck ergeben immer dieselbe Zahl.
/// Damit lässt sich ein Lauf aus Startwert und Befehlen exakt wiederholen.
/// Das Verfahren (FNV-1a für den Zweck, SplitMix64 zum Mischen) darf sich nicht mehr ändern, sonst ändern sich alle Läufe.
/// </summary>
public static class StableHash
{
    public static ulong Hash(ulong seed, long tick, string purpose)
    {
        var text = 14695981039346656037UL;
        foreach (var c in purpose)
        {
            text = unchecked((text ^ c) * 1099511628211UL);
        }

        return Mix(Mix(Mix(seed) ^ unchecked((ulong)tick)) ^ text);
    }

    /// <summary>Gleichverteilte Zahl von 0 (einschließlich) bis 1 (ausschließlich).</summary>
    public static double Unit(ulong seed, long tick, string purpose) =>
        (Hash(seed, tick, purpose) >> 11) * (1.0 / (1UL << 53));

    public static double Range(ulong seed, long tick, string purpose, double min, double max) =>
        min + (max - min) * Unit(seed, tick, purpose);

    private static ulong Mix(ulong z)
    {
        unchecked
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
