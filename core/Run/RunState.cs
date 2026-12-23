using GiantCore.Sleep;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Tools;
using SleepingGiant.Core.Transport;

namespace SleepingGiant.Core.Run;

public enum EndReason
{
    Woke,
    Morning,
    Retreat,
}

public sealed record Evacuation(EndReason Reason, long EndTick);

/// <summary>Abrechnung. Verloren ist alles Abgebaute, das nicht im Lager ankam.</summary>
public sealed record RunResult(EndReason Reason, double Seconds, double Secured, double Lost);

/// <summary>Vollständiger Zustand eines Laufs. Unveränderlich. <see cref="Tick"/> ist der nächste zu rechnende Schritt.</summary>
public sealed record RunState(
    ulong Seed,
    bool IsFirstRun,
    long Tick,
    SleepState Giant,
    IReadOnlyList<Machine> Machines,
    int MachinesPlaced,
    IReadOnlyList<Vein> Veins,
    int VeinsRevealed,
    IReadOnlyList<Cart> Carts,
    IReadOnlyDictionary<string, int> ToolsUsed,
    IReadOnlyList<ToolEffect> Effects,
    IReadOnlyDictionary<string, double> Unsecured,
    double Secured,
    double Dropped,
    Evacuation? Evacuation,
    RunResult? Result);

public sealed record RunStep(RunState State, IReadOnlyList<RunEvent> Events);
