namespace SleepingGiant.Core.Tools;

/// <summary>Werkzeug zur Manipulation. Verschiebt die Unruhe um <see cref="Unrest"/>, sofort oder über <see cref="Seconds"/> verteilt.</summary>
public sealed record ToolDefinition(int Id, string Key, double Unrest, double Seconds, int PerRun, double Cost);

/// <summary>Laufende Wirkung: noch <see cref="TicksLeft"/> Schritte lang je <see cref="PerTick"/> Unruhe.</summary>
public sealed record ToolEffect(string Key, double PerTick, long TicksLeft);
