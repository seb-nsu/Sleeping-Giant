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
public sealed record GoldSecured(long Tick, int CartId, double Amount, double Crystals, int Hearts = 0) : RunEvent(Tick);

/// <summary>Beim Abbau kurz vor dem Erwachen kam ein Herzstein zum Vorschein.</summary>
public sealed record HeartstoneFound(long Tick, string ZoneKey) : RunEvent(Tick);

/// <summary>Der Klemmkeil hat die Hand offen gehalten und ist jetzt zerbrochen.</summary>
public sealed record WedgeBroke(long Tick, int MachineId) : RunEvent(Tick);

/// <summary>Beim Zucken heruntergefallen, als Wert in Gold. Ein Teil bleibt im fertigen Spiel unten liegen.</summary>
public sealed record GoldDropped(long Tick, string ZoneKey, double Amount) : RunEvent(Tick);

/// <summary>Er hat sich umgedreht. <see cref="Slid"/> sind die Maschinen, die dabei heruntergerutscht und wieder zu haben sind (auf dem Kissen bleiben sie oben), <see cref="OnTop"/> ist die Zone, die jetzt oben liegt.</summary>
public sealed record Rolled(long Tick, bool Turned, string OnTop, IReadOnlyList<Machine> Slid) : RunEvent(Tick);

public sealed record ToolUsed(long Tick, string ToolKey) : RunEvent(Tick);

/// <summary>Das Horn hat ihn geweckt, die Herzkammer geht auf.</summary>
public sealed record HornBlown(long Tick) : RunEvent(Tick);

/// <summary>Jemand hat in die geschlossene Herzkammer geschlagen, er wird schneller wach.</summary>
public sealed record Startled(long Tick) : RunEvent(Tick);

public sealed record EvacuationStarted(long Tick, EndReason Reason, long EndTick) : RunEvent(Tick);

public sealed record RunEnded(long Tick, RunResult Result) : RunEvent(Tick);

/// <summary>Ein Befehl war nicht möglich, zum Beispiel weil keine Maschine mehr übrig ist.</summary>
public sealed record CommandRejected(long Tick, Command Command) : RunEvent(Tick);
