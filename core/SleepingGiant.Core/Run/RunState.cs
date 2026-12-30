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

    /// <summary>Er wurde mit dem Horn geweckt.</summary>
    Horn,
}

public sealed record Evacuation(EndReason Reason, long StartTick, long EndTick);

/// <summary>
/// Abrechnung, alles in Gold außer <see cref="Crystals"/>. <see cref="Lost"/> ist alles Abgebaute, das nicht im Lager ankam,
/// <see cref="Left"/> davon nur, was am Ende noch auf dem Riesen und in den Wagen lag.
/// </summary>
/// <param name="Secured">Gesichert, der Bonus ist schon dabei.</param>
/// <param name="Crystals">Zahl der gesicherten Kristalle.</param>
/// <param name="Bonus">Zuschlag für den leisen Rückzug.</param>
/// <param name="Hearts">Zahl der gesicherten Herzsteine.</param>
/// <param name="Chamber">Gold aus der Herzkammer, das nach der Flucht im Lager ist.</param>
/// <param name="FlightSeconds">Zeit vom Horn bis zur geschafften Flucht, null wenn er sie erwischt hat oder kein Horn geblasen wurde.</param>
/// <param name="Won">Genug Gold aus der Herzkammer geholt und entkommen: Das Spiel ist geschafft.</param>
public sealed record RunResult(EndReason Reason, double Seconds, double Secured, double Lost, double Left = 0, double Crystals = 0, double Bonus = 0, int Hearts = 0,
    double Chamber = 0, double? FlightSeconds = null, bool Won = false);

/// <summary>
/// Vollständiger Zustand eines Laufs. Unveränderlich. <see cref="Tick"/> ist der nächste zu rechnende Schritt.
/// <see cref="Unsecured"/> ist das lose Gold je Zone, <see cref="Crystals"/> die losen Kristalle.
/// <see cref="Hearts"/> sind die losen Herzsteine, <see cref="HeartSeconds"/> der Fortschritt zum nächsten.
/// <see cref="Fallen"/> ist das Gold, das nach einem Zucken unter der Zone liegt.
/// <see cref="ClosedZone"/> ist die Zone, in der gerade nichts geht, weil sich die Hand geschlossen hat und kein Keil sie offen hält.
/// <see cref="Hidden"/> sind die Zonen, auf denen der Riese gerade liegt.
/// <see cref="DawnDelay"/> sind die Schritte, um die sich der leichte Morgenschlaf verschoben hat.
/// </summary>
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
    IReadOnlyDictionary<string, double> Crystals,
    double Secured,
    double SecuredCrystals,
    double Dropped,
    IReadOnlyDictionary<string, int> Hearts,
    double HeartSeconds,
    int SecuredHearts,
    IReadOnlyDictionary<string, double> Fallen,
    string? ClosedZone,
    IReadOnlyList<string> Hidden,
    Owl? Owl,
    FallingStar? Star,
    long DawnDelay,
    Evacuation? Evacuation,
    Chamber? Chamber,
    RunResult? Result)
{
    /// <summary>Elster, Mücke und Gewitter gibt es nur im fertigen Spiel.</summary>
    public Magpie? Magpie { get; init; }

    public Midge? Midge { get; init; }

    public Storm? Storm { get; init; }

    /// <summary>Es regnet gerade, Lärm fällt weniger auf.</summary>
    public bool Rains => Storm is { } storm && Tick > storm.ThunderTick;

    /// <summary>Zone, in der man gerade etwas aufstellen kann.</summary>
    public bool IsOpen(string zone) => Unsecured.ContainsKey(zone) && !Hidden.Contains(zone);

    /// <summary>Alle Zonen, die gerade erreichbar sind.</summary>
    public IEnumerable<string> OpenZones => Unsecured.Keys.Where(z => !Hidden.Contains(z));
}

public sealed record RunStep(RunState State, IReadOnlyList<RunEvent> Events);
