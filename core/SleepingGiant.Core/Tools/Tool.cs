namespace SleepingGiant.Core.Tools;

/// <summary>Werkzeug zur Manipulation. Verschiebt die Unruhe um <see cref="Unrest"/>, sofort oder über <see cref="Seconds"/> verteilt.</summary>
/// <param name="VeinSeconds">So lange öffnet es eine Kristallader, wo gerade am meisten gearbeitet wird. 0 heißt keine.</param>
/// <param name="DawnDelay">Um so viele Sekunden verschiebt es den leichten Morgenschlaf.</param>
/// <param name="Rest">Um so viel verschiebt es den Ruhewert, solange es wirkt.</param>
/// <param name="TwitchSeconds">Nach so vielen Sekunden zuckt der Riese in der gewählten Zone. 0 heißt, es braucht keine Zone.</param>
/// <param name="Turns">Beim nächsten Traum dreht sich der Riese sicher um, dabei fällt kein Gold herunter, und die frische Ader hält <see cref="VeinSeconds"/>. Wirkt nur bei Riesen, die sich umdrehen.</param>
public sealed record ToolDefinition(int Id, string Key, double Unrest, double Seconds, int PerRun, double Cost, double VeinSeconds, double DawnDelay,
    double Rest = 0, double TwitchSeconds = 0, bool Turns = false);

/// <summary>Laufende Wirkung: noch <see cref="TicksLeft"/> Schritte lang je <see cref="PerTick"/> Unruhe und ein um <see cref="Rest"/> verschobener Ruhewert.</summary>
public sealed record ToolEffect(string Key, double PerTick, long TicksLeft, double Rest = 0);
