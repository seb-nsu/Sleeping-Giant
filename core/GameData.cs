using System.Text.Json;
using GiantCore;

namespace SleepingGiant.Core;

/// <summary>Abbaumaschine aus machines.json. Lärm und Ertrag pro Sekunde.</summary>
public sealed record MachineDefinition(int Id, string Key, double Noise, double Yield, double Cost, bool Switchable);

public sealed record CartDefinition(int Id, string Key, double Noise, double Capacity, double Cost);

/// <summary>Im ersten Lauf steigt der Ruhewert, damit jeder das Erwachen früh erlebt (Konzept Abschnitt 2).</summary>
public sealed record FirstRunRule(double FromSeconds, double ToSeconds, double RestRise)
{
    public double RestOffsetAt(long tick) =>
        RestRise * Math.Clamp((SimTime.ToSeconds(tick) - FromSeconds) / (ToSeconds - FromSeconds), 0, 1);
}

/// <summary>Was für einen Lauf bereitsteht. Bis es die Werkstatt gibt, ist das für jeden Lauf gleich.</summary>
public sealed record Loadout(IReadOnlyList<string> Zones, IReadOnlyDictionary<string, int> Machines, int Carts);

public sealed record Balance(
    double RunSeconds, double RecallSeconds, double TwitchLoss, double SlowMotion, FirstRunRule FirstRun, Loadout Loadout);

/// <summary>Alle Spieldaten für einen Lauf auf einem bestimmten Riesen.</summary>
public sealed record GameData(
    GiantDefinition Giant,
    IReadOnlyDictionary<string, double> PhaseYield,
    IReadOnlyDictionary<string, double> CartSeconds,
    IReadOnlyDictionary<string, MachineDefinition> Machines,
    CartDefinition Cart,
    Balance Balance)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private sealed record MachineFile(IReadOnlyList<MachineDefinition> Machines, CartDefinition Cart);

    private sealed record PhaseGold(string Key, double Yield);

    private sealed record ZoneGold(string Key, double CartSeconds);

    private sealed record GiantGold(IReadOnlyList<PhaseGold> Phases, IReadOnlyList<ZoneGold> Zones);

    public static GameData Parse(string giantJson, string machinesJson, string balanceJson)
    {
        var giant = GiantDefinition.Parse(giantJson);
        var gold = Read<GiantGold>(giantJson);
        var machines = Read<MachineFile>(machinesJson);
        var balance = Read<Balance>(balanceJson);
        var open = balance.Loadout.Zones;

        Check(open.Count > 0 && open.All(k => giant.Zones.Any(z => z.Key == k)), "loadout.zones: unbekannte oder keine Zone");
        Check(balance.Loadout.Machines.All(m => machines.Machines.Any(d => d.Key == m.Key) && m.Value >= 0),
            "loadout.machines: unbekannte Maschine oder negative Anzahl");
        Check(balance.TwitchLoss is >= 0 and <= 1, "twitchLoss muss zwischen 0 und 1 liegen");
        Check(balance.RunSeconds > 0 && balance.RecallSeconds > 0 && balance.SlowMotion > 0, "Zeiten müssen > 0 sein");
        Check(balance.FirstRun.ToSeconds > balance.FirstRun.FromSeconds, "firstRun: toSeconds > fromSeconds erwartet");
        Check(machines.Cart.Capacity > 0 && gold.Zones.All(z => z.CartSeconds > 0), "Wagen: capacity und cartSeconds > 0 erwartet");

        return new GameData(
            // Der Riese zuckt nur in Zonen, die im Lauf offen sind.
            giant with { Zones = giant.Zones.Where(z => open.Contains(z.Key)).ToArray() },
            gold.Phases.ToDictionary(p => p.Key, p => p.Yield),
            gold.Zones.ToDictionary(z => z.Key, z => z.CartSeconds),
            machines.Machines.ToDictionary(m => m.Key),
            machines.Cart,
            balance);
    }

    private static T Read<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Json) ?? throw new InvalidDataException($"{typeof(T).Name} ist leer.");

    private static void Check(bool ok, string message)
    {
        if (!ok)
        {
            throw new InvalidDataException(message);
        }
    }
}
