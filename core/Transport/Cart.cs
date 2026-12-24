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
/// gerade fährt. Er wechselt bei <see cref="DueTick"/> in den nächsten Abschnitt. <see cref="Load"/> ist der Wert der Ladung
/// in Gold, <see cref="Crystals"/> die Zahl der Kristalle darin. Herzsteine brauchen keinen Platz.
/// </summary>
public sealed record Cart(
    int Id, string? ZoneKey, CartPhase Phase, string? RouteZone, long StartTick, long DueTick, double Load, double Crystals, bool Sent, int Hearts = 0)
{
    public bool IsDriving => Phase is CartPhase.Outbound or CartPhase.Returning;
}
