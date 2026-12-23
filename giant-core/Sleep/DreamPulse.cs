using GiantCore.Random;

namespace GiantCore.Sleep;

/// <summary>
/// Regel für Traumstöße. Ein Seufzer kündigt den Stoß <see cref="OmenSeconds"/> vorher an. Danach träumt der Riese
/// mindestens <see cref="RestSeconds"/> lang nicht, sonst könnten gehäufte Stöße ihn ganz ohne Lärm wecken.
/// </summary>
public sealed record DreamRule(double ChancePerSecond, double Min, double Max, double OmenSeconds, double RestSeconds)
{
    /// <summary>Beginnt in diesem Schritt ein Traumstoß? Über eine Sekunde gerechnet gilt genau ChancePerSecond.</summary>
    internal bool Starts(ulong seed, long tick) =>
        StableHash.Unit(seed, tick, "dream.start") < 1 - Math.Pow(1 - ChancePerSecond, SimTime.StepSeconds);

    internal double Amount(ulong seed, long tick) => StableHash.Range(seed, tick, "dream.amount", Min, Max);
}

/// <summary>Traumstoß, der die Unruhe sofort um <see cref="Amount"/> erhöht.</summary>
public sealed record DreamPulse(long Tick, double Amount) : GiantEvent(Tick);
