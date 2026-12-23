namespace SleepingGiant.Core.Transport;

public enum CartPhase
{
    /// <summary>Steht am Lager.</summary>
    Parked,

    /// <summary>Hat einen neuen Auftrag und reagiert noch nicht (nur in der Evakuierung).</summary>
    Reacting,
    Outbound,
    Returning,
}

/// <summary>
/// Ein Wagen. <see cref="ZoneKey"/> ist sein Auftrag (null = keiner), <see cref="RouteZone"/> die Zone, deren Weg er
/// gerade fährt. Er wechselt bei <see cref="DueTick"/> in den nächsten Abschnitt.
/// </summary>
public sealed record Cart(
    int Id, string? ZoneKey, CartPhase Phase, string? RouteZone, long StartTick, long DueTick, double Load, bool Sent)
{
    public bool IsDriving => Phase is CartPhase.Outbound or CartPhase.Returning;
}
