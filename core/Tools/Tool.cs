namespace SleepingGiant.Core.Tools;

/// <summary>Werkzeug zur Manipulation. Verschiebt die Unruhe um <see cref="Unrest"/>, sofort oder über <see cref="Seconds"/> verteilt.</summary>
/// <param name="VeinSeconds">So lange öffnet es eine Kristallader, wo gerade am meisten gearbeitet wird. 0 heißt keine.</param>
/// <param name="DawnDelay">Um so viele Sekunden verschiebt es den leichten Morgenschlaf.</param>
public sealed record ToolDefinition(int Id, string Key, double Unrest, double Seconds, int PerRun, double Cost, double VeinSeconds, double DawnDelay);

/// <summary>Laufende Wirkung: noch <see cref="TicksLeft"/> Schritte lang je <see cref="PerTick"/> Unruhe.</summary>
public sealed record ToolEffect(string Key, double PerTick, long TicksLeft);
