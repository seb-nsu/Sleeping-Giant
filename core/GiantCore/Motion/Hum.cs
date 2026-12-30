using GiantCore.Random;

namespace GiantCore.Motion;

/// <summary>
/// Er summt im Schlaf, solange er ruhig liegt: unter <see cref="Below"/> beginnt es mit <see cref="ChancePerSecond"/> und dauert <see cref="Seconds"/>.
/// Steigt die Unruhe auf <see cref="Below"/>, bricht es ab. Danach ist <see cref="RestSeconds"/> lang Ruhe.
/// </summary>
public sealed record HumRule(double Below, double ChancePerSecond, double Seconds, double RestSeconds)
{
    internal bool Starts(ulong seed, long tick) => StableHash.Unit(seed, tick, "hum.start") < ChancePerSecond * SimTime.StepSeconds;
}

/// <param name="EndTick">Bis dahin summt er, 0 heißt gar nicht.</param>
/// <param name="ReadyTick">Ab hier kann er wieder anfangen.</param>
public sealed record HumState(long EndTick, long ReadyTick)
{
    public static HumState Silent { get; } = new(0, 0);

    public bool IsHumming => EndTick > 0;
}

public sealed record HumStarted(long Tick, long EndTick) : GiantEvent(Tick);

/// <param name="Disturbed">Es war ihm zu laut, das Lied bricht ab.</param>
public sealed record HumEnded(long Tick, bool Disturbed) : GiantEvent(Tick);
