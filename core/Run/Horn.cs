namespace SleepingGiant.Core.Run;

/// <summary>
/// Das Horn weckt den letzten Riesen mit Absicht. Während er aufsteht, öffnet sich seine Herzkammer im Takt: auf, zu, auf. Offen kann man
/// dort Gold losschlagen, das Wagen herausfahren. Wer in die geschlossene Kammer schlägt, macht ihn schneller wach.
/// </summary>
/// <param name="Giant">Nur auf diesem Riesen, und erst wenn der Weg zu ihm offen ist.</param>
/// <param name="Seconds">So lange braucht er, bis er steht.</param>
/// <param name="LeaveSeconds">So lange dauert die Flucht. Bis dahin angekommene Wagen zählen noch.</param>
/// <param name="CartSeconds">Hin- und Rückweg eines Wagens.</param>
/// <param name="Richness">So viel mehr als sonst ist eine Ladung aus der Kammer wert.</param>
/// <param name="DigPerSecond">Gold je Sekunde von Hand, solange sie offen ist.</param>
/// <param name="Goal">So viel Gold muss heraus, damit das Spiel geschafft ist.</param>
/// <param name="StartledSeconds">Um so viel verkürzt eine Sekunde Schlagen in die geschlossene Kammer die Zeit.</param>
/// <param name="GraceSeconds">So lange nach dem Schließen schreckt ihn ein Schlag noch nicht auf.</param>
public sealed record HornRule(
    string Key, string Giant, double Cost, int Hearts, double Seconds, double LeaveSeconds, double CartSeconds, double Richness, double DigPerSecond, double Goal,
    double FirstOpenSeconds, double OpenSeconds, double ClosedSeconds, double StartledSeconds, double GraceSeconds)
{
    /// <summary>Sekunden, bis die Kammer sich das nächste Mal öffnet (unter 0) oder schließt (über 0).</summary>
    public double Phase(double since)
    {
        var beat = (since - FirstOpenSeconds) % (OpenSeconds + ClosedSeconds);
        return since < FirstOpenSeconds ? since - FirstOpenSeconds : beat < OpenSeconds ? OpenSeconds - beat : beat - OpenSeconds - ClosedSeconds;
    }

    public bool IsValid => this is { Cost: > 0, Hearts: >= 0, CartSeconds: > 0, Richness: >= 1, DigPerSecond: > 0, Goal: > 0, FirstOpenSeconds: >= 0, OpenSeconds: > 0, ClosedSeconds: > 0, StartledSeconds: >= 0, GraceSeconds: >= 0, LeaveSeconds: > 0 }
        && LeaveSeconds < Seconds;
}

/// <summary>Die offene Herzkammer nach dem Horn.</summary>
/// <param name="Carried">Gold, das schon draußen ist. Sicher ist es erst nach der Flucht.</param>
/// <param name="LeaveTick">Dann ist die Flucht geschafft, null solange niemand flieht.</param>
/// <param name="Open">Sie steht gerade offen.</param>
/// <param name="Left">Sekunden bis zum Schließen oder Öffnen.</param>
public sealed record Chamber(long StartTick, double Carried, long? LeaveTick, bool Open, double Left)
{
    /// <summary>Name der Zone, die es nur in dieser Zeit gibt.</summary>
    public const string Zone = "herzkammer";
}
