using System.Text.Json;
using System.Text.Json.Nodes;
using GiantCore;
using GiantCore.Noise;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Tools;

namespace SleepingGiant.Core;

/// <summary>Maschine aus machines.json. Lärm und Ertrag pro Sekunde, <see cref="ZoneNoise"/> unter 1 dämpft allen Lärm ihrer Zone,
/// <see cref="Haul"/> bringt so viel Gold pro Sekunde ohne Wagen ins Lager.</summary>
/// <param name="Gather">So viel heruntergefallenes Gold sammelt sie pro Sekunde unter ihrer Zone auf und bringt es ins Lager.</param>
/// <param name="Pulse">Schlägt einmal je Herzschlag. Bei so vielen Schlägen pro Minute gilt genau <see cref="Yield"/>. 0 heißt gleichmäßig.</param>
/// <param name="Wedge">Hält die Hand offen, wenn sie sich schließen will.</param>
/// <param name="Holds">So oft hält ein Keil, dann zerbricht er.</param>
public sealed record MachineDefinition(int Id, string Key, double Noise, double ZoneNoise, double Yield, double Haul, double Cost, bool Switchable,
    double Gather = 0, double Pulse = 0, bool Wedge = false, int Holds = 1)
{
    /// <summary>Eine zweite in derselben Zone brächte nichts oder hätte keinen Platz.</summary>
    public bool OnePerZone => ZoneNoise < 1 || Haul > 0 || Gather > 0 || Wedge;

    /// <summary>Ertrag pro Sekunde bei dieser Unruhe. Das Herz schlägt 40 bis 140 Mal pro Minute (Konzept Abschnitt 5).</summary>
    public double YieldAt(double unrest) => Pulse > 0 ? Yield * (40 + unrest) / Pulse : Yield;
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
/// <param name="Haste">So viel schneller fahren die Wagen dabei, denn alle packen mit an.</param>
public sealed record RetreatRule(double Seconds, double Bonus, double Haste = 1);

/// <summary>Maschinen und Wagen: Anfangsbestand, Höchstzahl oder Vergleichsausstattung für den Bot-Simulator.</summary>
public sealed record Stock(IReadOnlyDictionary<string, int> Machines, int Carts);

/// <summary>Was für einen Lauf bereitsteht.</summary>
public sealed record Loadout(IReadOnlyDictionary<string, int> Machines, int Carts, IReadOnlyList<string> Tools, bool Horn = false);

/// <summary>Zone, die sich in der Werkstatt freischalten lässt.</summary>
public sealed record ZoneOffer(string Key, double Cost);

/// <summary>Das Seil zum Augenbereich. Danach kommt der Abschluss.</summary>
/// <param name="Zone">Zone, die danach offen steht. In der Demo keine.</param>
public sealed record FinaleOffer(string Key, double Cost, int Hearts = 0, string? Zone = null);

/// <summary>Riese, zu dem der Weg freigekauft wird. Der erste ist von Anfang an da.</summary>
/// <param name="Zones">Zonen, die auf ihm von Anfang an zusätzlich offen sind.</param>
public sealed record GiantOffer(string Key, double Cost, IReadOnlyList<string> Zones);

/// <summary>Herzsteine: Wer in der letzten Schlafphase so viele Sekunden am Stück abbaut, findet einen.</summary>
public sealed record HeartstoneRule(double Seconds);

/// <param name="Salvage">Anteil des heruntergefallenen Golds, der unter dem Riesen liegen bleibt. Der Rest ist verloren.</param>
/// <param name="Heartstones">Null heißt, es gibt keine (Demo).</param>
/// <param name="HeartbeatYield">So viel mal mehr bringen Maschinen, die im Herzschlag arbeiten, über dem Herzen.</param>
public sealed record Balance(
    double RunSeconds, double RecallSeconds, double TwitchLoss, double SlowMotion, double HandYield, FirstRunRule FirstRun,
    DawnRule Dawn, RetreatRule Retreat, CrystalRule Crystals, NightRule Night, VeinRule Vein, double ExhaleSpeed, IReadOnlyList<string> Zones, IReadOnlyList<ZoneOffer> ZoneOffers, FinaleOffer Finale, Stock Start, Stock Limits, double PriceGrowth, Stock Reference,
    double Salvage = 0, HeartstoneRule? Heartstones = null, double HeartbeatYield = 1)
{
    /// <summary>Weitere Riesen, in der Demo keine.</summary>
    public IReadOnlyList<GiantOffer> Giants { get; init; } = [];

    /// <summary>Horn und Herzkammer, in der Demo keins.</summary>
    public HornRule? Horn { get; init; }

    /// <summary>Feste Nächte nach dem Abspann, in der Demo keine.</summary>
    public IReadOnlyList<Challenge> Challenges { get; init; } = [];

    /// <summary>Stufen der unruhigen Nächte nach dem Horn, in der Demo keine.</summary>
    public IReadOnlyList<RestlessLevel> Restless { get; init; } = [];

    /// <summary>Ausrüstungen, aus denen die Nacht des Tages wählt, in der Demo keine.</summary>
    public IReadOnlyList<DailyKit> Daily { get; init; } = [];
}

/// <summary>
/// Alle Spieldaten für einen Lauf auf einem bestimmten Riesen. <see cref="Giant"/> hat nur die offenen Zonen, damit er nur
/// dort zuckt, <see cref="AllZones"/> hat alle.
/// </summary>
public sealed record GameData(
    GiantDefinition Giant,
    IReadOnlyList<Zone> AllZones,
    IReadOnlySet<string> BreathZones,
    IReadOnlySet<string> HeartZones,
    IReadOnlyDictionary<string, double> ZoneLeastCrystals,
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
    /// <summary>So viel mehr Gold löst sich, während der Riese summt.</summary>
    public double HumYield { get; init; } = 1;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private sealed record MachineFile(IReadOnlyList<MachineDefinition> Machines, CartDefinition Cart);

    private sealed record ToolFile(IReadOnlyList<ToolDefinition> Tools);

    private sealed record UpgradeFile(IReadOnlyList<UpgradeDefinition> Upgrades);

    /// <summary>Was das fertige Spiel zur Demo dazubekommt.</summary>
    private sealed record FullFile(IReadOnlyList<MachineDefinition> Machines, IReadOnlyList<ToolDefinition> Tools, IReadOnlyList<UpgradeDefinition> Upgrades,
        IReadOnlyDictionary<string, int> Limits, double Salvage, HeartstoneRule Heartstones, FinaleOffer Finale, double HeartbeatYield,
        IReadOnlyList<ZoneOffer> ZoneOffers, IReadOnlyDictionary<string, JsonArray> Zones, IReadOnlyList<GiantOffer> Giants, HornRule Horn, IReadOnlyList<Challenge> Challenges,
        IReadOnlyDictionary<string, IReadOnlyList<Mood>> Moods, MagpieRule Magpie, MidgeRule Midge, StormRule Storm, IReadOnlyList<RestlessLevel> Restless, IReadOnlyList<DailyKit> Daily);

    /// <summary>Unter diesem Schlüssel stehen in voll.json die Launen, die alle Riesen haben.</summary>
    private const string EveryGiant = "alle";

    private sealed record PhaseGold(string Key, double Yield, double Crystals);

    private sealed record ZoneGold(string Key, double CartSeconds, double Crystals, IReadOnlyList<string> Traits, double LeastCrystals = 0);

    private sealed record GiantGold(IReadOnlyList<PhaseGold> Phases, IReadOnlyList<ZoneGold> Zones, IReadOnlyList<Mood> Moods, double HumYield = 1);

    /// <summary>Datei mit allem, was es nur im fertigen Spiel gibt. In der Demo fehlt sie.</summary>
    public const string FullData = "voll.json";

    /// <summary>Dateien, aus denen <see cref="Load"/> liest.</summary>
    public static IReadOnlyList<string> Files(IReadOnlyList<string> giants, bool full) =>
        [.. giants.Select(g => $"giants/{g}.json"), "machines.json", "balance.json", "tools.json", "upgrades.json", .. full ? [FullData] : Array.Empty<string>()];

    /// <summary>Alle Riesen, die es in dieser Fassung gibt, der erste zuerst.</summary>
    public static IReadOnlyDictionary<string, GameData> LoadAll(Func<string, string> read, bool full)
    {
        var first = Load(read, FirstGiant, full);
        return first.Balance.Giants.Select(g => Load(read, g.Key, full)).Prepend(first).ToDictionary(d => d.Giant.Key);
    }

    /// <summary>Der Riese, mit dem jedes Spiel beginnt.</summary>
    public const string FirstGiant = "brom";

    /// <summary>Prüfsumme der Spieldaten. Ein Protokoll lässt sich nur mit denselben Daten nachspielen.</summary>
    public static string Hash(Func<string, string> read, bool full) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(string.Concat(Files([FirstGiant, .. full ? Read<FullFile>(read(FullData)).Giants.Select(g => g.Key) : []], full).Select(read)).Replace("\r", "", StringComparison.Ordinal))))[..12];

    /// <summary>Liest alle Dateien aus game/data über <paramref name="read"/>, damit das Spiel aus dem Export laden kann.</summary>
    /// <param name="full">Fertiges Spiel statt Demo.</param>
    public static GameData Load(Func<string, string> read, string giant, bool full = false)
    {
        var giantJson = read($"giants/{giant}.json");
        var machinesJson = read("machines.json");
        var balanceJson = read("balance.json");
        var extra = full ? Read<FullFile>(read(FullData)) : null;
        giantJson = extra is null ? giantJson : WithMoreZones(giantJson, extra.Zones.GetValueOrDefault(giant));
        IReadOnlyList<ToolDefinition> tools = [.. Read<ToolFile>(read("tools.json")).Tools, .. extra?.Tools ?? []];
        IReadOnlyList<UpgradeDefinition> upgrades = [.. Read<UpgradeFile>(read("upgrades.json")).Upgrades, .. extra?.Upgrades ?? []];
        var data = Combine(giantJson, machinesJson, balanceJson, extra, tools, upgrades);

        Check(tools.All(t => t is { PerRun: > 0, Seconds: >= 0, Cost: >= 0, VeinSeconds: >= 0, DawnDelay: >= 0, TwitchSeconds: >= 0 }), "tools: perRun > 0, sonst nichts unter 0 erwartet");
        foreach (var upgrade in upgrades)
        {
            Check(upgrade.Hearts >= 0, $"Upgrade '{upgrade.Key}': hearts >= 0 erwartet");
            Check(upgrade.Requires is null || data.Upgrades.ContainsKey(upgrade.Requires) || upgrade.Requires == data.Balance.Horn?.Key, $"Upgrade '{upgrade.Key}': requires unbekannt");
            data.With(upgrade); // Wirft, wenn der Wert nicht bekannt ist.
        }

        foreach (var challenge in data.Balance.Challenges)
        {
            Check(challenge.IsValid(data), $"Herausforderung '{challenge.Key}': unbekannter Riese, Laune oder Ware, zu viel Ausrüstung oder Medaillen nicht von Gold nach Bronze geordnet");
        }

        foreach (var (kit, i) in data.Balance.Daily.Select((k, i) => (k, i)))
        {
            Check(kit.Medals.Keys.Order().SequenceEqual(data.Balance.Giants.Select(g => g.Key).Append(FirstGiant).Order()) && kit.Medals.Keys.All(g => kit.On(g, "tag", 0, null).IsValid(data)), $"daily: Ausrüstung {i + 1} passt nicht zu den Spieldaten");
        }

        Check(data.Balance.Challenges.DistinctBy(c => c.Key).Count() == data.Balance.Challenges.Count, "challenges: Schlüssel doppelt");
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
            ["zoneNoise", var key] when Machines.TryGetValue(key, out var m) => WithMachine(m with { ZoneNoise = Change(m.ZoneNoise) }),
            ["haul", var key] when Machines.TryGetValue(key, out var m) => WithMachine(m with { Haul = Change(m.Haul) }),
            ["gather", var key] when Machines.TryGetValue(key, out var m) => WithMachine(m with { Gather = Change(m.Gather) }),
            ["crystals", "value"] => this with { Balance = Balance with { Crystals = Balance.Crystals with { Value = Change(Balance.Crystals.Value) } } },
            ["vein", "seconds"] => this with { Balance = Balance with { Vein = Balance.Vein with { Seconds = Change(Balance.Vein.Seconds) } } },
            ["vein", "yield"] => this with { Balance = Balance with { Vein = Balance.Vein with { Yield = Change(Balance.Vein.Yield) } } },
            ["hearts", "seconds"] when Balance.Heartstones is { } h => this with { Balance = Balance with { Heartstones = h with { Seconds = Change(h.Seconds) } } },
            ["salvage", "share"] => this with { Balance = Balance with { Salvage = Change(Balance.Salvage) } },
            ["retreat", "bonus"] => this with { Balance = Balance with { Retreat = Balance.Retreat with { Bonus = Change(Balance.Retreat.Bonus) } } },
            ["dawn", "from"] => this with { Balance = Balance with { Dawn = Balance.Dawn with { FromSeconds = Change(Balance.Dawn.FromSeconds) } } },
            ["dream", "strength"] => this with { Giant = Giant with { Dream = Giant.Dream with { Min = Change(Giant.Dream.Min), Max = Change(Giant.Dream.Max) } } },
            ["cart", "exhale"] => this with { Balance = Balance with { ExhaleSpeed = Change(Balance.ExhaleSpeed) } },
            ["cart", "capacity"] => this with { Cart = Cart with { Capacity = Change(Cart.Capacity) } },
            ["cart", "noise"] => this with { Cart = Cart with { Noise = Change(Cart.Noise) } },
            ["cart", "seconds"] => this with { CartSeconds = CartSeconds.ToDictionary(z => z.Key, z => Change(z.Value)) },
            ["twitch", "loss"] => this with { Balance = Balance with { TwitchLoss = Change(Balance.TwitchLoss) } },
            ["twitch", "omen"] => this with { Giant = Giant with { Twitch = Giant.Twitch with { OmenSeconds = Change(Giant.Twitch.OmenSeconds) } } },
            ["turn", "omen"] => this with { Giant = Giant with { TurnOver = Giant.TurnOver is { } t ? t with { OmenSeconds = Change(t.OmenSeconds) } : null } },
            ["dream", "omen"] => this with { Giant = Giant with { Dream = Giant.Dream with { OmenSeconds = Change(Giant.Dream.OmenSeconds) } } },
            ["look", _] => this, // Schmuck, ändert nichts an der Nacht.
            ["uses", var key] when Tools.TryGetValue(key, out var t) => WithTool(t with { PerRun = (int)Change(t.PerRun) }),
            ["seconds", var key] when Tools.TryGetValue(key, out var t) => WithTool(t with { Seconds = Change(t.Seconds) }),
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
            Pull = Giant.Pull * mood.Pull,
            Twitch = Giant.Twitch with { RearmBelow = Giant.Twitch.RearmBelow * mood.Rearm },
            Hum = Giant.Hum is { } hum ? hum with { ChancePerSecond = Math.Min(0.9, hum.ChancePerSecond * mood.Hums) } : null,
            TurnOver = Giant.TurnOver is { } turn ? turn with { Chance = Math.Min(1, turn.Chance * mood.Turns), AgainSeconds = turn.AgainSeconds / mood.Turns } : null,
            Breath = Giant.Breath with { AlwaysHolds = mood.BreathHolds },
            Zones = Giant.Zones.Select(z => z with { Noise = z.Noise * mood.Noise }).ToArray(),
        },
        PhaseCrystals = PhaseCrystals.ToDictionary(p => p.Key, p => Math.Min(1, p.Value * mood.Crystals)),
        PhaseYield = PhaseYield.ToDictionary(p => p.Key, p => p.Value * mood.Yield),
        Balance = Balance with
        {
            Vein = Balance.Vein with { Yield = Balance.Vein.Yield * mood.Veins },
            Dawn = Balance.Dawn with { FromSeconds = Balance.Dawn.FromSeconds + mood.DawnSeconds },
            Crystals = Balance.Crystals with { RampSeconds = Balance.Crystals.RampSeconds * mood.Depth },
        },
    };

    /// <summary>Dieselben Daten für eine unruhige Nacht: Es gibt mehr zu holen, aber jeder Schritt ist lauter.</summary>
    public GameData With(RestlessLevel level) => this with
    {
        Giant = Giant with { Zones = Giant.Zones.Select(z => z with { Noise = z.Noise * level.Noise }).ToArray() },
        PhaseYield = PhaseYield.ToDictionary(p => p.Key, p => p.Value * level.Yield),
        // Das Gold ist reiner, nicht mehr: Wagen, Seilbahnen und Sammler schaffen deshalb im gleichen Verhältnis mehr weg.
        Cart = Cart with { Capacity = Cart.Capacity * level.Yield },
        Machines = Machines.ToDictionary(m => m.Key, m => m.Value with { Haul = m.Value.Haul * level.Yield, Gather = m.Value.Gather * level.Yield }),
    };

    /// <summary>Dieselben Daten mit genau diesen offenen Zonen.</summary>
    public GameData WithZones(IReadOnlyCollection<string> open) =>
        this with { Giant = Giant with { Zones = AllZones.Where(z => open.Contains(z.Key)).ToArray() } };

    private GameData WithMachine(MachineDefinition machine) =>
        this with { Machines = new Dictionary<string, MachineDefinition>(Machines) { [machine.Key] = machine } };

    private GameData WithTool(ToolDefinition tool) => this with { Tools = new Dictionary<string, ToolDefinition>(Tools) { [tool.Key] = tool } };

    /// <summary>Hängt die Zonen des fertigen Spiels an die des Riesen.</summary>
    private static string WithMoreZones(string giantJson, JsonArray? more)
    {
        var node = JsonNode.Parse(giantJson)!;
        foreach (var zone in more ?? [])
        {
            node["zones"]!.AsArray().Add(zone!.DeepClone());
        }

        return node.ToJsonString();
    }

    private static GameData Combine(
        string giantJson, string machinesJson, string balanceJson, FullFile? extra,
        IReadOnlyList<ToolDefinition> tools, IReadOnlyList<UpgradeDefinition> upgrades)
    {
        var giant = GiantDefinition.Parse(giantJson);
        var gold = Read<GiantGold>(giantJson);
        var machines = Read<MachineFile>(machinesJson);
        var balance = Read<Balance>(balanceJson);
        if (extra is not null)
        {
            machines = machines with { Machines = [.. machines.Machines, .. extra.Machines] };
            balance = balance with
            {
                Limits = balance.Limits with { Machines = balance.Limits.Machines.Concat(extra.Limits).ToDictionary(m => m.Key, m => m.Value) },
                Finale = extra.Finale, Salvage = extra.Salvage, Heartstones = extra.Heartstones,
                HeartbeatYield = extra.HeartbeatYield, ZoneOffers = [.. balance.ZoneOffers, .. extra.ZoneOffers], Giants = extra.Giants, Horn = extra.Horn, Challenges = extra.Challenges,
                Night = balance.Night with { Magpie = extra.Magpie, Midge = extra.Midge, Storm = extra.Storm }, Restless = extra.Restless, Daily = extra.Daily,
            };
            gold = gold with { Moods = [.. gold.Moods, .. extra.Moods.GetValueOrDefault(EveryGiant) ?? [], .. extra.Moods.GetValueOrDefault(giant.Key) ?? []] };
            Check(extra.Restless.Zip(extra.Restless.Skip(1), (a, b) => a.Cost < b.Cost && a.Goal < b.Goal).All(ok => ok) && extra.Restless.All(l => l is { Cost: > 0, Goal: > 0, Noise: >= 1, Yield: >= 1 })
                && extra.Restless.Select(l => l.Key).Distinct().Count() == extra.Restless.Count, "restless: steigende Preise und Ziele, noise und yield >= 1 erwartet");
            Check(extra.Horn.IsValid && extra.Giants.Any(g => g.Key == extra.Horn.Giant), "horn: bekannter Riese, Zeiten und Mengen über 0 und leaveSeconds unter seconds erwartet");
            Check(extra.Giants.All(g => g.Cost >= 0) && extra.Giants.Select(g => g.Key).Append(FirstGiant).Distinct().Count() == extra.Giants.Count + 1, "giants: cost >= 0 und keiner doppelt erwartet");
            if (extra.Giants.FirstOrDefault(g => g.Key == giant.Key) is { } other)
            {
                // Nicht jeder Riese hat jede Zone. Was es auf ihm nicht gibt, bleibt für ihn weg.
                balance = balance with
                {
                    Zones = [.. balance.Zones, .. other.Zones],
                    ZoneOffers = [.. balance.ZoneOffers.Where(o => giant.Zones.Any(z => z.Key == o.Key))],
                    Finale = giant.Zones.Any(z => z.Key == balance.Finale.Zone) ? balance.Finale : balance.Finale with { Zone = null },
                };
            }
        }

        var open = balance.Zones;
        var stocks = new[] { balance.Start, balance.Limits, balance.Reference };

        Check(open.Count > 0 && open.All(k => giant.Zones.Any(z => z.Key == k)), "zones: unbekannte oder keine Zone");
        Check(balance.Finale is { Cost: > 0, Hearts: >= 0 }, "Das Kletterseil braucht einen Preis.");
        Check(balance.Finale.Zone is not { } top || (giant.Zones.Any(z => z.Key == top) && !open.Contains(top) && balance.ZoneOffers.All(o => o.Key != top)),
            "finale.zone: unbekannt oder auf anderem Weg zu haben");
        Check(balance.Salvage is >= 0 and <= 1 && balance.Heartstones is null or { Seconds: > 0 }, "salvage zwischen 0 und 1 und heartstones.seconds > 0 erwartet");
        Check(balance.ZoneOffers.All(o => o.Cost >= 0 && !open.Contains(o.Key) && giant.Zones.Any(z => z.Key == o.Key)),
            "zoneOffers: unbekannte oder schon offene Zone");
        Check(balance.Vein is { Seconds: > 0, Yield: >= 1 } && balance.ExhaleSpeed >= 1, "vein.seconds > 0, vein.yield und exhaleSpeed >= 1 erwartet");
        Check(gold.Phases.All(p => p.Crystals is >= 0 and <= 1), "phases: crystals zwischen 0 und 1 erwartet");
        Check(balance.Crystals is { Value: >= 1, RampSeconds: >= 0, VeinShare: >= 0 and <= 1 }, "crystals: value >= 1, rampSeconds >= 0 und veinShare von 0 bis 1 erwartet");
        Check(gold.Zones.All(z => z.Crystals >= 0), "zones: crystals >= 0 erwartet");
        Check(gold.Zones.All(z => z.LeastCrystals is >= 0 and <= 1) && balance.HeartbeatYield >= 1, "zones: leastCrystals zwischen 0 und 1 und heartbeatYield >= 1 erwartet");
        Check(gold.Moods.All(m => m is { CycleSeconds: > 0, CycleHigh: > 0, Dreams: >= 0, Crystals: >= 0, Noise: > 0, Pull: > 0, Yield: > 0, Rearm: > 0, Veins: > 0, Depth: >= 0, Hums: >= 0, Turns: > 0 }
            && balance.Dawn.FromSeconds + m.DawnSeconds is > 0 and var dawn && dawn < balance.RunSeconds)
            && gold.Moods.Select(m => m.Key).Distinct().Count() == gold.Moods.Count, "moods: Faktoren über 0 und keine doppelt erwartet");
        Check(balance.Night is { FromSeconds: >= 0, SpreadSeconds: >= 0, TalkAheadSeconds: > 0, Owl: { ArriveSeconds: > 0, HootEverySeconds: > 0, Hoots: > 0 }, Star: { FallSeconds: > 0, VeinSeconds: > 0 } }
            && balance.Night.SpreadSeconds < balance.Night.EverySeconds, "night: Zeiten über 0 und spreadSeconds unter everySeconds erwartet");
        Check(balance.Night.IsValid, "magpie, midge, storm: alle drei oder keins, Zeiten und Anteile über 0 erwartet");
        Check(gold.HumYield >= 1, "humYield >= 1 erwartet");
        Check(balance.Dawn.FromSeconds < balance.RunSeconds && balance.Dawn.RestRise >= 0, "dawn: fromSeconds vor dem Morgen und restRise >= 0 erwartet");
        Check(balance.Retreat is { Seconds: > 0, Bonus: >= 0, Haste: >= 1 }, "retreat: seconds > 0, bonus >= 0 und haste >= 1 erwartet");
        Check(machines.Machines.All(m => m.ZoneNoise is > 0 and <= 1 && m is { Haul: >= 0, Gather: >= 0, Pulse: >= 0, Holds: >= 1 }), "machines: zoneNoise über 0 und höchstens 1, holds >= 1, haul, gather und pulse >= 0 erwartet");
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
            gold.Zones.Where(z => z.Traits.Contains("herztakt")).Select(z => z.Key).ToHashSet(),
            gold.Zones.ToDictionary(z => z.Key, z => z.LeastCrystals),
            gold.Phases.ToDictionary(p => p.Key, p => p.Yield),
            gold.Phases.ToDictionary(p => p.Key, p => p.Crystals),
            gold.Zones.ToDictionary(z => z.Key, z => z.Crystals),
            gold.Moods,
            gold.Zones.ToDictionary(z => z.Key, z => z.CartSeconds),
            machines.Machines.ToDictionary(m => m.Key),
            machines.Cart,
            tools.ToDictionary(t => t.Key),
            upgrades.ToDictionary(u => u.Key),
            balance) { HumYield = gold.HumYield };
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
