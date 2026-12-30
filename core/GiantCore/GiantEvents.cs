using GiantCore.Motion;

namespace GiantCore;

/// <summary>Etwas, das in genau diesem Schritt passiert ist. Ansicht und Ton reagieren nur hierauf und auf den Zustand.</summary>
public abstract record GiantEvent(long Tick);

public sealed record PhaseChanged(long Tick, string From, string To) : GiantEvent(Tick);

public sealed record OmenStarted(long Tick, Omen Omen) : GiantEvent(Tick);

/// <summary>Das Auge öffnet sich.</summary>
public sealed record WakeStarted(long Tick, long StandUpTick) : GiantEvent(Tick);

/// <summary>Der Riese steht, das Aufwachen ist abgeschlossen.</summary>
public sealed record StoodUp(long Tick) : GiantEvent(Tick);
