using System.Text.Json;
using GiantCore;
using GiantCore.Noise;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Tools;

namespace SleepingGiant.Core;

/// <summary>Maschine aus machines.json. Lärm und Ertrag pro Sekunde, <see cref="ZoneNoise"/> unter 1 dämpft allen Lärm ihrer Zone,
/// <see cref="Haul"/> bringt so viel Gold pro Sekunde ohne Wagen ins Lager.</summary>
public sealed record MachineDefinition(int Id, string Key, double Noise, double ZoneNoise, double Yield, double Haul, double Cost, bool Switchable)
{
    /// <summary>Dämpfer und Seilbahn: Eine zweite in derselben Zone brächte nichts oder hätte keinen Platz.</summary>
    public bool OnePerZone => ZoneNoise < 1 || Haul > 0;
}

public sealed record CartDefinition(int Id, string Key, double Noise, double Capacity, double Cost);

/// <summary>Im ersten Lauf steigt der Ruhewert, damit jeder das Erwachen früh erlebt (Konzept Abschnitt 2).</summary>
public sealed record FirstRunRule(double FromSeconds, double ToSeconds, double RestRise)
{
    public double RestOffsetAt(long tick) =>
        RestRise * Math.Clamp((SimTime.ToSeconds(tick) - FromSeconds) / (ToSeconds - FromSeconds), 0, 1);
}

/// <summary>Gegen Morgen schläft der Riese leichter: Ab <see cref="FromSeconds"/> steigt sein Ruhewert bis zum Ende der Nacht.</summary>
public sealed record DawnRule(double FromSeconds, double RestRise)
{
    public double RestOffsetAt(long tick, double runSeconds) =>
        RestRise * Math.Clamp((SimTime.ToSeconds(tick) - FromSeconds) / (runSeconds - FromSeconds), 0, 1);
}

/// <summary>Leiser Rückzug: So lange bleibt für den Abtransport. Schläft der Riese bis zum Schluss, wächst das Lager um <see cref="Bonus"/>.</summary>
public sealed record RetreatRule(double Seconds, double Bonus);

/// <summary>Maschinen und Wagen: Anfangsbestand, Höchstzahl oder Vergleichsausstattung für den Bot-Simulator.</summary>
public sealed record Stock(IReadOnlyDictionary<string, int> Machines, int Carts);

/// <summary>Was für einen Lauf bereitsteht.</summary>
public sealed record Loadout(IReadOnlyDictionary<string, int> Machines, int Carts, IReadOnlyList<string> Tools);

/// <summary>Zone, die sich in der Werkstatt freischalten lässt.</summary>
public sealed record ZoneOffer(string Key, double Cost);

/// <summary>Letzter Kauf der Demo: das Seil zum Augenbereich. Danach kommt der Abschluss, die Regeln ändert es nicht.</summary>
public sealed record FinaleOffer(string Key, double Cost);

public sealed record Balance(
    double RunSeconds, double RecallSeconds, double TwitchLoss, double SlowMotion, double HandYield, FirstRunRule FirstRun,
    DawnRule Dawn, RetreatRule Retreat, CrystalRule Crystals, NightRule Night, VeinRule Vein, double ExhaleSpeed, IReadOnlyList<string> Zones, IReadOnlyList<ZoneOffer> ZoneOffers, FinaleOffer Finale, Stock Start, Stock Limits, double PriceGrowth, Stock Reference);

/// <summary>
/// Alle Spieldaten für einen Lauf auf einem bestimmten Riesen. <see cref="Giant"/> hat nur die offenen Zonen, damit er nur
/// dort zuckt, <see cref="AllZones"/> hat alle.
/// </summary>
public sealed record GameData(
    GiantDefinition Giant,
    IReadOnlyList<Zone> AllZones,
    IReadOnlySet<string> BreathZones,
    IReadOnlyDictionary<string, double> PhaseYield,
    IReadOnlyDictionary<string, double> PhaseCrystals,
    IReadOnlyDictionary<string, double> ZoneCrystals,
    IReadOnlyList<Mood> Moods,
    IReadOnlyDictionary<string, double> CartSeconds,
    IReadOnlyDictionary<string, MachineDefinition> Machines,
    CartDefinition Cart,
    IReadOnlyDictionary<string, ToolDefinition> Tools,
    IReadOnlyDictionary<string, UpgradeDefinition> Upgrades,
    Balance Balance)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private sealed record MachineFile(IReadOnlyList<MachineDefinition> Machines, CartDefinition Cart);

    private sealed record ToolFile(IReadOnlyList<ToolDefinition> Tools);

    private sealed record UpgradeFile(IReadOnlyList<UpgradeDefinition> Upgrades);

    private sealed record PhaseGold(string Key, double Yield, double Crystals);

    private sealed record ZoneGold(string Key, double CartSeconds, double Crystals, IReadOnlyList<string> Traits);

    private sealed record GiantGold(IReadOnlyList<PhaseGold> Phases, IReadOnlyList<ZoneGold> Zones, IReadOnlyList<Mood> Moods);

    /// <summary>Dateien, aus denen <see cref="Load"/> liest.</summary>
    public static IReadOnlyList<string> Files(string giant) => [$"giants/{giant}.json", "machines.json", "balance.json", "tools.json", "upgrades.json"];

    /// <summary>Liest alle Dateien aus game/data über <paramref name="read"/>, damit das Spiel aus dem Export laden kann.</summary>
    public static GameData Load(Func<string, string> read, string giant)
    {
        var giantJson = read($"giants/{giant}.json");
        var machinesJson = read("machines.json");
        var balanceJson = read("balance.json");
        var tools = Read<ToolFile>(read("tools.json")).Tools;
        var upgrades = Read<UpgradeFile>(read("upgrades.json")).Upgrades;
        var data = Combine(giantJson, machinesJson, balanceJson, tools, upgrades);

        Check(tools.All(t => t is { PerRun: > 0, Seconds: >= 0, Cost: >= 0, VeinSeconds: >= 0, DawnDelay: >= 0 }), "tools: perRun > 0, sonst nichts unter 0 erwartet");
        foreach (var upgrade in upgrades)
        {
            Check(upgrade.Requires is null || data.Upgrades.ContainsKey(upgrade.Requires), $"Upgrade '{upgrade.Key}': requires unbekannt");
            data.With(upgrade); // Wirft, wenn der Wert nicht bekannt ist.
        }

        return data;
    }

    /// <summary>Dieselben Daten mit einem angewendeten Upgrade.</summary>
    public GameData With(UpgradeDefinition upgrade)
    {
        double Change(double value) => value * upgrade.Factor + upgrade.Add;
        var parts = upgrade.Stat.Split('.');
        return parts switch
        {
            ["yield", "hand"] => this with { Balance = Balance with { HandYield = Change(Balance.HandYield) } },
            ["yield", var key] when Machines.TryGetValue(key, out var m) => WithMachine(m with { Yield = Change(m.Yield) }),
            ["noise", var key] when Machines.TryGetValue(key, out var m) => WithMachine(m with { Noise = Change(m.Noise) }),
            ["cart", "capacity"] => this with { Cart = Cart with { Capacity = Change(Cart.Capacity) } },
            ["cart", "noise"] => this with { Cart = Cart with { Noise = Change(Cart.Noise) } },
            ["cart", "seconds"] => this with { CartSeconds = CartSeconds.ToDictionary(z => z.Key, z => Change(z.Value)) },
            ["twitch", "loss"] => this with { Balance = Balance with { TwitchLoss = Change(Balance.TwitchLoss) } },
            ["twitch", "omen"] => this with { Giant = Giant with { Twitch = Giant.Twitch with { OmenSeconds = Change(Giant.Twitch.OmenSeconds) } } },
            ["dream", "omen"] => this with { Giant = Giant with { Dream = Giant.Dream with { OmenSeconds = Change(Giant.Dream.OmenSeconds) } } },
            ["uses", var key] when Tools.TryGetValue(key, out var t) => this with
            {
                Tools = new Dictionary<string, ToolDefinition>(Tools) { [key] = t with { PerRun = (int)Change(t.PerRun) } },
            },
            _ => throw new InvalidDataException($"Upgrade '{upgrade.Key}': unbekannter Wert '{upgrade.Stat}'"),
        };
    }

    /// <summary>Dieselben Daten für eine Nacht mit dieser Laune.</summary>
    public GameData With(Mood mood) => this with
    {
        Giant = Giant with
        {
            Cycle = Giant.Cycle with { Seconds = Giant.Cycle.Seconds * mood.CycleSeconds, High = Math.Max(Giant.Cycle.Low, Giant.Cycle.High * mood.CycleHigh) },
            Dream = Giant.Dream with { ChancePerSecond = Math.Min(0.9, Giant.Dream.ChancePerSecond * mood.Dreams) },
            Breath = Giant.Breath with { AlwaysHolds = mood.BreathHolds },
            Zones = Giant.Zones.Select(z => z with { Noise = z.Noise * mood.Noise }).ToArray(),
        },
        PhaseCrystals = PhaseCrystals.ToDictionary(p => p.Key, p => Math.Min(1, p.Value * mood.Crystals)),
    };

    /// <summary>Dieselben Daten mit genau diesen offenen Zonen.</summary>
    public GameData WithZones(IReadOnlyCollection<string> open) =>
        this with { Giant = Giant with { Zones = AllZones.Where(z => open.Contains(z.Key)).ToArray() } };

    private GameData WithMachine(MachineDefinition machine) =>
        this with { Machines = new Dictionary<string, MachineDefinition>(Machines) { [machine.Key] = machine } };

    private static GameData Combine(
        string giantJson, string machinesJson, string balanceJson,
        IReadOnlyList<ToolDefinition> tools, IReadOnlyList<UpgradeDefinition> upgrades)
    {
        var giant = GiantDefinition.Parse(giantJson);
        var gold = Read<GiantGold>(giantJson);
        var machines = Read<MachineFile>(machinesJson);
        var balance = Read<Balance>(balanceJson);
        var open = balance.Zones;
        var stocks = new[] { balance.Start, balance.Limits, balance.Reference };

        Check(open.Count > 0 && open.All(k => giant.Zones.Any(z => z.Key == k)), "zones: unbekannte oder keine Zone");
        Check(balance.Finale.Cost > 0, "Das Ende der Demo braucht einen Preis.");
        Check(balance.ZoneOffers.All(o => o.Cost >= 0 && !open.Contains(o.Key) && giant.Zones.Any(z => z.Key == o.Key)),
            "zoneOffers: unbekannte oder schon offene Zone");
        Check(balance.Vein is { Seconds: > 0, Yield: >= 1 } && balance.ExhaleSpeed >= 1, "vein.seconds > 0, vein.yield und exhaleSpeed >= 1 erwartet");
        Check(gold.Phases.All(p => p.Crystals is >= 0 and <= 1), "phases: crystals zwischen 0 und 1 erwartet");
        Check(balance.Crystals is { Value: >= 1, RampSeconds: >= 0, VeinShare: >= 0 and <= 1 }, "crystals: value >= 1, rampSeconds >= 0 und veinShare von 0 bis 1 erwartet");
        Check(gold.Zones.All(z => z.Crystals >= 0), "zones: crystals >= 0 erwartet");
        Check(gold.Moods.All(m => m is { CycleSeconds: > 0, CycleHigh: > 0, Dreams: >= 0, Crystals: >= 0, Noise: > 0 })
            && gold.Moods.Select(m => m.Key).Distinct().Count() == gold.Moods.Count, "moods: Faktoren über 0 und keine doppelt erwartet");
        Check(balance.Night is { FromSeconds: >= 0, SpreadSeconds: >= 0, TalkAheadSeconds: > 0, Owl: { ArriveSeconds: > 0, HootEverySeconds: > 0, Hoots: > 0 }, Star: { FallSeconds: > 0, VeinSeconds: > 0 } }
            && balance.Night.SpreadSeconds < balance.Night.EverySeconds, "night: Zeiten über 0 und spreadSeconds unter everySeconds erwartet");
        Check(balance.Dawn.FromSeconds < balance.RunSeconds && balance.Dawn.RestRise >= 0, "dawn: fromSeconds vor dem Morgen und restRise >= 0 erwartet");
        Check(balance.Retreat is { Seconds: > 0, Bonus: >= 0 }, "retreat: seconds > 0 und bonus >= 0 erwartet");
        Check(machines.Machines.All(m => m.ZoneNoise is > 0 and <= 1 && m.Haul >= 0), "machines: zoneNoise über 0 und höchstens 1, haul >= 0 erwartet");
        Check(stocks.All(s => s.Carts >= 0 && s.Machines.All(m => machines.Machines.Any(d => d.Key == m.Key) && m.Value >= 0)),
            "start, limits, reference: unbekannte Maschine oder negative Anzahl");
        Check(balance.PriceGrowth >= 1, "priceGrowth muss mindestens 1 sein");
        Check(balance.TwitchLoss is >= 0 and <= 1, "twitchLoss muss zwischen 0 und 1 liegen");
        Check(balance.RunSeconds > 0 && balance.RecallSeconds > 0 && balance.SlowMotion > 0, "Zeiten müssen > 0 sein");
        Check(balance.FirstRun.ToSeconds > balance.FirstRun.FromSeconds, "firstRun: toSeconds > fromSeconds erwartet");
        Check(machines.Cart.Capacity > 0 && gold.Zones.All(z => z.CartSeconds > 0), "Wagen: capacity und cartSeconds > 0 erwartet");

        return new GameData(
            giant with { Zones = giant.Zones.Where(z => open.Contains(z.Key)).ToArray() },
            giant.Zones,
            gold.Zones.Where(z => z.Traits.Contains("atemtakt")).Select(z => z.Key).ToHashSet(),
            gold.Phases.ToDictionary(p => p.Key, p => p.Yield),
            gold.Phases.ToDictionary(p => p.Key, p => p.Crystals),
            gold.Zones.ToDictionary(z => z.Key, z => z.Crystals),
            gold.Moods,
            gold.Zones.ToDictionary(z => z.Key, z => z.CartSeconds),
            machines.Machines.ToDictionary(m => m.Key),
            machines.Cart,
            tools.ToDictionary(t => t.Key),
            upgrades.ToDictionary(u => u.Key),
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
