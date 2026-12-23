namespace GiantCore.Wake;

/// <summary>Ab <see cref="At"/> Unruhe öffnet sich das Auge, <see cref="StandUpSeconds"/> später steht der Riese auf.</summary>
public sealed record WakeRule(double At, double StandUpSeconds);

/// <summary>Laufendes Aufwachen. Es lässt sich nicht mehr aufhalten.</summary>
public sealed record WakeSequence(long StandUpTick, bool IsStanding);
