using GiantCore;
using SleepingGiant.Core.Mining;

namespace SleepingGiant.Core.Run;

public abstract record RunEvent(long Tick);

/// <summary>Reicht ein Ereignis des Riesen weiter.</summary>
public sealed record GiantDid(long Tick, GiantEvent Event) : RunEvent(Tick);

public sealed record MachinePlaced(long Tick, Machine Machine) : RunEvent(Tick);

public sealed record MachineTaken(long Tick, Machine Machine) : RunEvent(Tick);

/// <summary>Ein Zucken hat eine neue Ader freigelegt.</summary>
public sealed record VeinRevealed(long Tick, Vein Vein) : RunEvent(Tick);

public sealed record CartLoaded(long Tick, int CartId, double Amount) : RunEvent(Tick);

/// <summary>Ladung im Lager. <see cref="Amount"/> ist ihr Wert in Gold, Kristalle eingerechnet.</summary>
public sealed record GoldSecured(long Tick, int CartId, double Amount, double Crystals) : RunEvent(Tick);

/// <summary>Beim Zucken heruntergefallen und verloren, als Wert in Gold.</summary>
public sealed record GoldDropped(long Tick, string ZoneKey, double Amount) : RunEvent(Tick);

public sealed record ToolUsed(long Tick, string ToolKey) : RunEvent(Tick);

public sealed record EvacuationStarted(long Tick, EndReason Reason, long EndTick) : RunEvent(Tick);

public sealed record RunEnded(long Tick, RunResult Result) : RunEvent(Tick);

/// <summary>Ein Befehl war nicht möglich, zum Beispiel weil keine Maschine mehr übrig ist.</summary>
public sealed record CommandRejected(long Tick, Command Command) : RunEvent(Tick);
