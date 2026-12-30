namespace GiantCore.Motion;

/// <summary>
/// Die Hand schließt sich, sobald die Unruhe <see cref="From"/> erreicht, mit <see cref="OmenSeconds"/> Vorzeichen.
/// Wieder scharf wird sie erst, wenn die Unruhe um <see cref="RearmBelow"/> darunter gefallen ist.
/// </summary>
public sealed record HandCloseRule(string ZoneKey, double From, double RearmBelow, double OmenSeconds, double ClosedSeconds);

/// <summary>Zustand der Hand. <see cref="ClosedZone"/> ist gesetzt, solange sie geschlossen ist.</summary>
public sealed record HandState(bool Spent, string? ClosedZone, long OpenTick)
{
    public static HandState Open { get; } = new(false, null, 0);
}

public sealed record HandClosed(long Tick, string ZoneKey, long OpenTick) : GiantEvent(Tick);

public sealed record HandOpened(long Tick, string ZoneKey) : GiantEvent(Tick);
