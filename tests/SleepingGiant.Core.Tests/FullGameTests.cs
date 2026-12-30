using GiantCore.Motion;
using GiantCore.Sleep;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Tests;

/// <summary>Was nur das fertige Spiel hat: Herzsteine, Sammler, Taktbohrer, Klemmkeil, Schlafmittel, Feder und die späten Verbesserungen.</summary>
public class FullGameTests
{
    private static readonly GameData Data = GameData.Load(RunEngineTests.Read, "brom", true);
    private static readonly GameData WithHand = Data.WithZones(["brustkorb", "schulter", "hand"]);
    private static readonly Workshop Shop = new(Data);

    /// <summary>Ohne Träume, Morgen und Ereignisse der Nacht, damit nur die geprüfte Regel wirkt.</summary>
    private static RunEngine Calm(double rest = 10) => new(WithHand with
    {
        Balance = Data.Balance with
        {
            ExhaleSpeed = 1, Dawn = Data.Balance.Dawn with { RestRise = 0 }, Night = Data.Balance.Night with { FromSeconds = 1e6 },
        },
        Giant = WithHand.Giant with
        {
            Cycle = new Cycle(120, rest, rest), Dream = Data.Giant.Dream with { ChancePerSecond = 0 }, TwitchAt = [],
        },
    }, new Loadout(Data.Machines.Keys.ToDictionary(k => k, _ => 2), 3, [.. Data.Tools.Keys]));

    private static (RunState State, List<RunEvent> Events) Play(RunEngine engine, RunState state, long ticks, Func<RunState, IEnumerable<Command>>? player = null)
    {
        var events = new List<RunEvent>();
        for (var i = 0L; i < ticks && state.Result is null; i++)
        {
            var step = engine.Step(state, player?.Invoke(state).ToArray() ?? []);
            events.AddRange(step.Events);
            state = step.State;
        }

        return (state, events);
    }

    private static RunState At(RunEngine engine, double unrest, bool first = false)
    {
        var start = engine.Start(1, first);
        return start with { Giant = start.Giant with { Unrest = unrest, PhaseKey = Data.Giant.Phases.Last(p => p.From <= unrest).Key } };
    }

    [Fact]
    public void Demo_HasNoneOfTheNewThings()
    {
        var demo = RunEngineTests.Data;
        Assert.Equal((5, 2, 10), (demo.Machines.Count + 1, demo.Tools.Count, demo.Upgrades.Count));
        Assert.Null(demo.Balance.Heartstones);
        Assert.Equal((0, 0), (demo.Balance.Salvage, demo.Balance.Finale.Hearts));
        Assert.Equal((8, 5, 34), (Data.Machines.Count + 1, Data.Tools.Count, Data.Upgrades.Count));
        Assert.NotEqual(GameData.Hash(RunEngineTests.Read, false), GameData.Hash(RunEngineTests.Read, true));
    }

    [Theory]
    [InlineData(95, false, true)]
    [InlineData(75, false, false)]
    [InlineData(95, true, false)] // In der ersten Nacht gibt es noch keine.
    public void Heartstones_AppearOnlyJustBeforeWaking(double unrest, bool first, bool found)
    {
        var engine = Calm(unrest);
        var (state, events) = Play(engine, At(engine, unrest, first), 130, s => [new Dig(s.Tick, "schulter")]);
        Assert.Equal(found, events.OfType<HeartstoneFound>().Any());
        Assert.Equal(found ? 1 : 0, state.Hearts["schulter"]);
    }

    [Fact]
    public void Heartstones_RideWithTheCartAndCountInTheResult()
    {
        var engine = Calm();
        var start = engine.Start(1, false);
        start = start with { Hearts = new Dictionary<string, int>(start.Hearts) { ["brustkorb"] = 2 }, Unsecured = new Dictionary<string, double>(start.Unsecured) { ["brustkorb"] = 20 } };
        var (state, _) = Play(engine, start, 20000, s => s.Tick == 0 ? [new SendCart(0, 1, "brustkorb")] : s.SecuredHearts == 2 ? [new Retreat(s.Tick)] : []);
        Assert.Equal(2, state.Result!.Hearts);
        Assert.Equal(2, Shop.NewProfile().WithResult(state.Result).Hearts);
    }

    [Fact]
    public void Gatherer_SavesHalfOfWhatATwitchShakesOff()
    {
        var engine = Calm();
        RunState Dropped(bool gatherer)
        {
            var start = engine.Start(1, false);
            start = start with { Unsecured = new Dictionary<string, double>(start.Unsecured) { ["schulter"] = 200 } };
            return Play(engine, start, 600, s => s.Tick == 0
                ? [new UseTool(0, "feder", "schulter"), .. gatherer ? new Command[] { new PlaceMachine(0, "sammler", "schulter") } : []] : []).State;
        }

        var (without, with) = (Dropped(false), Dropped(true));
        Assert.True(without.Fallen["schulter"] > 0);
        Assert.Equal(0, without.Secured);
        Assert.Equal(0, with.Fallen["schulter"], 6);
        // Was er nebenbei von oben holt, fehlt dort. Zusammen geht nichts verloren und nichts entsteht.
        var carried = Data.Machines["sammler"].Haul * 60;
        Assert.InRange(with.Secured, without.Fallen["schulter"] + 0.8 * carried, without.Fallen["schulter"] + carried);
        double All(RunState s) => s.Secured + s.Unsecured["schulter"] + s.Fallen["schulter"] + s.Dropped;
        Assert.Equal(200, All(without), 6);
        Assert.Equal(200, All(with), 6);
    }

    [Fact]
    public void BeatDrill_YieldsMoreTheFasterTheHeart()
    {
        var drill = Data.Machines["taktbohrer"];
        Assert.Equal(drill.Yield, drill.YieldAt(50), 6);
        Assert.Equal(drill.Yield * 130 / 90, drill.YieldAt(90), 6);
        var other = Data.Machines["bohrer"];
        Assert.Equal(other.YieldAt(0), other.YieldAt(100));
    }

    [Fact]
    public void Wedge_KeepsTheHandOpenOnceAndIsBrokenAfterwards()
    {
        var engine = Calm(70);
        var once = new Dictionary<string, MachineDefinition>(engine.Data.Machines) { ["klemmkeil"] = engine.Data.Machines["klemmkeil"] with { Holds = 1 } };
        engine = new RunEngine(engine.Data with { Machines = once }, engine.Loadout);
        var closed = false;
        var (state, events) = Play(engine, At(engine, 60), 1000, s =>
        {
            closed |= s.Machines.Any(m => m is { Key: "klemmkeil", On: true }) && s.ClosedZone is not null;
            var broken = s.Machines.FirstOrDefault(m => m is { Key: "klemmkeil", On: false });
            return s.Tick == 0 ? [new PlaceMachine(0, "klemmkeil", "hand"), new PlaceMachine(0, "klemmkeil", "schulter")] : broken is not null ? [new TakeMachine(s.Tick, broken.Id)] : [];
        });
        Assert.False(closed);
        Assert.Single(events.OfType<WedgeBroke>());
        Assert.Contains(events.OfType<VeinRevealed>(), v => v.Vein.ZoneKey == "hand");
        Assert.Contains(events.OfType<CommandRejected>(), r => r.Command is PlaceMachine { ZoneKey: "schulter" });
        Assert.Contains(events.OfType<CommandRejected>(), r => r.Command is TakeMachine);
        Assert.False(Assert.Single(state.Machines).On);
    }

    [Fact]
    public void SleepingDraught_CalmsHimWhileItLasts()
    {
        var engine = Calm(60);
        double After(long ticks, bool drunk) => Play(engine, At(engine, 60), ticks, s => drunk && s.Tick == 0 ? [new UseTool(0, "schlafmittel")] : []).State.Giant.Unrest;
        Assert.True(After(800, true) < After(800, false) - 10);
        Assert.Equal(After(6000, false), After(6000, true), 0);
    }

    [Fact]
    public void Feather_TickledZoneTwitchesAndOpensAVein()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 50, s => s.Tick switch
        {
            0 => [new UseTool(0, "feder")], // Ohne Zone geht sie nicht und bleibt übrig.
            1 => [new UseTool(1, "feder", "schulter")],
            _ => [],
        });
        Assert.Equal(new UseTool(0, "feder"), Assert.Single(events.OfType<CommandRejected>()).Command);
        Assert.Contains(events.OfType<GiantDid>(), e => e.Event is Twitch { ZoneKey: "schulter" });
        Assert.Equal("schulter", Assert.Single(events.OfType<VeinRevealed>()).Vein.ZoneKey);
        Assert.Equal(1, engine.UsesLeft(state, "feder"));
    }

    [Fact]
    public void LateUpgrades_CostHeartstones()
    {
        var rich = Shop.NewProfile() with { Gold = 1e6, Upgrades = ["bohrkopf"] };
        var price = Shop.Hearts("diamantkopf");
        Assert.True(price > 0);
        Assert.Equal(Offer.TooExpensive, Shop.Check(rich with { Hearts = price - 1 }, "diamantkopf"));
        var bought = Shop.Buy(rich with { Hearts = price + 1 }, "diamantkopf");
        Assert.Equal((1, 1e6 - Data.Upgrades["diamantkopf"].Cost), (bought.Hearts, bought.Gold));
        Assert.Equal(bought.Hearts, Profile.Load(bought.Save()).Hearts);
    }

    [Fact]
    public void EveryUpgrade_ChangesTheNight()
    {
        var plain = Shop.Prepare(Shop.NewProfile()).Data;
        foreach (var key in Data.Upgrades.Keys)
        {
            var better = Shop.Prepare(Shop.NewProfile() with { Upgrades = [key] }).Data;
            var changed = !better.Balance.Equals(plain.Balance) || !better.Cart.Equals(plain.Cart) || !better.Giant.Equals(plain.Giant)
                || better.Machines.Any(m => m.Value != plain.Machines[m.Key]) || better.Tools.Any(t => t.Value != plain.Tools[t.Key]);
            Assert.True(changed, key);
        }

        Assert.Equal(plain.Balance, Shop.Prepare(Shop.NewProfile()).Data.Balance);
    }

    [Fact]
    public void Zones_AreOnlyInTheFullGame_AndEyesComeWithTheRope()
    {
        string[] more = ["bart", "herz", "ohr", "augen"];
        Assert.DoesNotContain(RunEngineTests.Data.AllZones, z => more.Contains(z.Key));
        Assert.Equal(more, Data.AllZones.Select(z => z.Key).Skip(4));
        Assert.DoesNotContain(Data.Balance.ZoneOffers, z => z.Key == "augen");

        var profile = Shop.NewProfile() with { Zones = ["bart"], Gold = 1e6, Hearts = 10 };
        Assert.Equal(["brustkorb", "schulter", "bart"], Shop.Prepare(profile).Data.Giant.Zones.Select(z => z.Key));
        var climbed = Shop.Buy(profile, Data.Balance.Finale.Key);
        Assert.Contains("augen", Shop.Prepare(climbed).Data.Giant.Zones.Select(z => z.Key));
        Assert.Null(new Workshop(RunEngineTests.Data).OpenZones(climbed with { Zones = [] }).FirstOrDefault(z => z == "augen"));
    }

    /// <summary>Gold und Kristalle nach zehn Sekunden mit einer Maschine in dieser Zone.</summary>
    private static (double Gold, double Crystals, double Unrest) Dug(string zone, string machine, double unrest)
    {
        var calm = Calm(unrest);
        var engine = new RunEngine(calm.Data with
        {
            Giant = calm.Data.Giant with { Zones = Data.AllZones },
        }, calm.Loadout);
        var state = Play(engine, At(engine, unrest), 100, s => s.Tick == 0 ? [new PlaceMachine(0, machine, zone)] : []).State;
        return (state.Unsecured[zone], state.Crystals[zone], state.Giant.Unrest);
    }

    [Fact]
    public void Ear_HasCrystalsEvenInDeepSleep_ButHearsEverything()
    {
        Assert.Equal(0, Dug("brustkorb", "bohrer", 20).Crystals);
        var (gold, crystals, unrest) = Dug("ohr", "bohrer", 20);
        Assert.Equal(0.9, crystals / (gold + crystals), 6);
        Assert.True(unrest > Dug("brustkorb", "bohrer", 20).Unrest);
        Assert.True(Dug("bart", "bohrer", 20).Unrest < Dug("brustkorb", "bohrer", 20).Unrest);
    }

    [Theory]
    [InlineData("taktbohrer", 2.5)]
    [InlineData("bohrer", 1)]
    public void Heart_HelpsOnlyMachinesInTheBeat(string machine, double factor)
    {
        // Beide Zonen sind gleich laut, also schläft er in beiden Läufen gleich.
        Assert.Equal(factor, Dug("herz", machine, 20).Gold / Dug("brustkorb", machine, 20).Gold, 6);
    }

    [Fact]
    public void Eyes_HaveMoreCrystalsThanAnyOtherZoneInADream()
    {
        var eyes = Data.ZoneCrystals["augen"];
        Assert.True(Data.ZoneCrystals.All(z => z.Key == "augen" || z.Value < eyes));
        Assert.Equal(0, Dug("augen", "hacke", 20).Crystals);
    }

    private static readonly IReadOnlyDictionary<string, GameData> Giants = GameData.LoadAll(RunEngineTests.Read, true);
    private static readonly Workshop Both = new(Giants["brom"], Giants);

    [Fact]
    public void Demo_HasOnlyBrom()
    {
        Assert.Equal(["brom"], GameData.LoadAll(RunEngineTests.Read, false).Keys);
        Assert.Equal(["brom", "ilse", "orm"], Giants.Keys);
    }

    [Fact]
    public void Ilse_IsBoughtOnce_ThenYouChooseEachNight()
    {
        var profile = Both.NewProfile() with { Gold = Both.Price(Both.NewProfile(), "ilse") };
        Assert.Throws<InvalidOperationException>(() => Workshop.Visit(profile, "ilse"));
        Assert.Equal(Offer.Owned, Both.Check(profile, "brom"));

        var bought = Both.Buy(profile, "ilse");
        Assert.Equal((0, "ilse", Offer.Owned), (bought.Gold, bought.Giant, Both.Check(bought, "ilse")));
        Assert.Equal(["brustkorb", "schulter", "zopf"], Both.Prepare(bought).Data.Giant.Zones.Select(z => z.Key));
        Assert.Equal("ilse", Profile.Load(bought.Save()).Giant);

        var back = Workshop.Visit(bought, "brom");
        Assert.Equal(["brustkorb", "schulter"], Both.Prepare(back).Data.Giant.Zones.Select(z => z.Key));
    }

    [Fact]
    public void Ilse_HasNeitherBeardNorEyes_ButSharesTheOtherZones()
    {
        var profile = Both.NewProfile() with { Zones = ["hand", "bart"], Climbed = true, Giants = ["ilse"], Giant = "ilse" };
        Assert.Equal(["brustkorb", "schulter", "zopf", "hand"], Both.Prepare(profile).Data.Giant.Zones.Select(z => z.Key));
    }

    [Fact]
    public void LastNight_SkipsZonesTheOtherGiantDoesNotHave()
    {
        var profile = Both.NewProfile() with { Machines = new Dictionary<string, int> { ["bohrer"] = 2 }, Giants = ["ilse"], Giant = "ilse" };
        var engine = Both.Prepare(profile);
        var night = new Layout([new Placement("bohrer", "bart"), new Placement("bohrer", "schulter")], ["bart"]);
        var state = engine.Start(1, false);
        var next = engine.Step(state, [.. night.Repeat(state)]).State;
        Assert.Equal(["schulter"], next.Machines.Select(m => m.ZoneKey));
    }

    /// <summary>Orm mit allen Maschinen, kurz vor dem Traum. Zucken und Ereignisse der Nacht sind aus.</summary>
    private static (RunEngine Engine, RunState State) Orm(double chance = 1)
    {
        var data = Giants["orm"].WithZones(["brustkorb", "schulter", "ruecken", "herz"]);
        var engine = new RunEngine(data with
        {
            Balance = data.Balance with { Night = data.Balance.Night with { FromSeconds = 1e6 } },
            Giant = data.Giant with
            {
                Cycle = new Cycle(120, 70, 70), Dream = data.Giant.Dream with { ChancePerSecond = 0 }, TwitchAt = [], TurnOver = data.Giant.TurnOver! with { Chance = chance },
            },
        }, new Loadout(data.Machines.Keys.ToDictionary(k => k, _ => 2), 3, [.. data.Tools.Keys]));
        var start = engine.Start(1, false);
        return (engine, start with { Giant = start.Giant with { Unrest = 64, PhaseKey = "unruhig" } });
    }

    private static IEnumerable<Command> SetUp(RunState s) => s.Tick == 0
        ? [new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "sammler", "brustkorb"), new PlaceMachine(0, "hacke", "schulter"), new SendCart(0, 1, "brustkorb"), new PlaceMachine(0, "hacke", "ruecken")] : [];

    [Fact]
    public void Orm_RollsOver_AndEverythingSlidesOffTheOldSide()
    {
        var (engine, start) = Orm();
        Assert.Equal(["ruecken"], start.Hidden);
        var (state, events) = Play(engine, start, 400, SetUp);

        Assert.Single(events.OfType<CommandRejected>()); // Auf dem Rücken liegt er noch.
        var rolled = Assert.Single(events.OfType<Rolled>());
        Assert.Equal((true, "ruecken"), (rolled.Turned, rolled.OnTop));
        Assert.Equal(["bohrer"], rolled.Slid.Select(m => m.Key));
        Assert.Equal(["brustkorb", "herz"], state.Hidden);
        Assert.Equal([("sammler", "ruecken"), ("hacke", "schulter")], state.Machines.Select(m => (m.Key, m.ZoneKey)));
        Assert.Equal(2, engine.Remaining(state, "bohrer"));
        Assert.Equal((0, "ruecken"), (state.Unsecured["brustkorb"], state.Carts[0].ZoneKey));
        Assert.Contains(events.OfType<GoldDropped>(), d => d.ZoneKey == "brustkorb");
        Assert.Contains(events.OfType<VeinRevealed>(), v => v.Vein is { ZoneKey: "ruecken", IsCrystal: true });
        Assert.True(state.IsOpen("ruecken") && !state.IsOpen("herz"));
    }

    [Fact]
    public void Pillow_TurnsHimForSure_KeepsEverythingOnTop_AndCalmsHim()
    {
        var (engine, start) = Orm(chance: 0);
        Assert.Empty(Play(engine, start, 400, SetUp).Events.OfType<Rolled>());
        var (state, events) = Play(engine, start, 400, s => s.Tick is 1 or 2 ? [new UseTool(s.Tick, "kissen")] : SetUp(s));

        Assert.Single(events.OfType<ToolUsed>()); // Zweimal geht nicht.
        var rolled = Assert.Single(events.OfType<Rolled>());
        Assert.DoesNotContain(events.OfType<GoldDropped>(), _ => true);
        Assert.Empty(rolled.Slid);
        Assert.Contains(state.Machines, m => m is { Key: "bohrer", ZoneKey: "ruecken" });
        Assert.True(state.Unsecured["ruecken"] > 0);
        double After(IEnumerable<Command> extra) => Play(engine, start, rolled.Tick + 60, s => s.Tick == 1 ? extra : SetUp(s)).State.Giant.Unrest;
        Assert.True(After([new UseTool(1, "kissen")]) < After([]) - 10);
    }

    [Fact]
    public void Pillow_IsUselessForGiantsWhoDoNotTurn()
    {
        var engine = Calm();
        var state = engine.Start(1, false);
        Assert.Equal(0, engine.UsesLeft(state, "kissen"));
        Assert.Contains(engine.Step(state, [new UseTool(0, "kissen")]).Events, e => e is CommandRejected);
    }

    [Fact]
    public void Orm_AlwaysHasHisBack_AndLastNightSkipsWhatHeLiesOn()
    {
        var profile = Both.NewProfile() with { Machines = new Dictionary<string, int> { ["bohrer"] = 2 }, Giants = ["orm"], Giant = "orm" };
        var engine = Both.Prepare(profile);
        Assert.Equal(["brustkorb", "ruecken", "schulter"], engine.Data.Giant.Zones.Select(z => z.Key).Order());
        var night = new Layout([new Placement("bohrer", "ruecken"), new Placement("bohrer", "schulter")], ["ruecken"]);
        var state = engine.Start(1, false);
        Assert.Equal(["schulter"], engine.Step(state, [.. night.Repeat(state)]).State.Machines.Select(m => m.ZoneKey));
    }

    [Fact]
    public void Lookout_AnnouncesTheTurnEarlier()
    {
        var bought = Both.NewProfile() with { Giants = ["orm"], Giant = "orm", Upgrades = ["wachposten"] };
        Assert.Equal(Giants["orm"].Giant.TurnOver!.OmenSeconds + 3, Both.Prepare(bought).Data.Giant.TurnOver!.OmenSeconds);
        Assert.Null(Both.Prepare(bought with { Giant = "brom" }).Data.Giant.TurnOver);
    }

    [Fact]
    public void OldSave_WithoutGiants_StartsOnBrom()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(Both.NewProfile().Save())!.AsObject();
        node.Remove("giants");
        node.Remove("giant");
        var profile = Profile.Load(node.ToJsonString());
        Assert.Equal(("brom", 1), (profile.Giant, profile.OpenGiants().Count()));
    }

    [Fact]
    public void Ilse_ChangesHerSleepFasterThanBrom()
    {
        Assert.Equal(Giants["brom"].Giant.Cycle.Seconds / 2, Giants["ilse"].Giant.Cycle.Seconds);
        Assert.True(Giants["ilse"].PhaseYield.All(p => p.Value > Giants["brom"].PhaseYield[p.Key]));
        // Beide teilen die Grenzen der Phasen, sonst würden die Zeichen nicht mehr stimmen, die man bei Brom gelernt hat.
        Assert.Equal(Giants["brom"].Giant.Phases, Giants["ilse"].Giant.Phases);
    }

    [Fact]
    public void NightWithEverything_ReplaysExactly()
    {
        var profile = Shop.NewProfile() with
        {
            Machines = Data.Machines.Keys.ToDictionary(k => k, _ => 2), Tools = [.. Data.Tools.Keys], Upgrades = [.. Data.Upgrades.Keys], Zones = ["hand"], Runs = 3, Hearts = 2,
        };
        var engine = Shop.Prepare(profile);
        var state = engine.Start(7, false);
        var commands = new List<Command>();
        while (state.Result is null && state.Tick < 4000)
        {
            Command[] now = state.Tick switch
            {
                0 => [.. Data.Machines.Keys.Select(k => new PlaceMachine(0, k, "hand")), new SendCart(0, 1, "hand")],
                400 => [new UseTool(400, "feder", "hand")],
                900 => [new UseTool(900, "schlafmittel")],
                _ => [],
            };
            commands.AddRange(now);
            state = engine.Step(state, now).State;
        }

        var log = NightLog.Load(new NightLog("test", "test", 7, profile, state.Tick, state.Result, commands).Save());
        Assert.Equal(new UseTool(400, "feder", "hand"), log.Commands.OfType<UseTool>().First());
        var last = log.Replay(Data).Last().State;
        Assert.Equal((state.Tick, state.Secured, state.Giant.Unrest, state.SecuredHearts), (last.Tick, last.Secured, last.Giant.Unrest, last.SecuredHearts));
    }

    // Orm mit Horn und neun Wagen, am Anfang der Nacht.
    private static (RunEngine Engine, RunState State) WithHorn(int carts = 9)
    {
        var profile = Both.NewProfile() with { Runs = 5, Carts = carts, Giants = ["orm"], Giant = "orm", Horn = true };
        var engine = Both.Prepare(profile);
        return (engine, engine.Start(1, false));
    }

    private static IEnumerable<Command> Rhythm(RunState s, double leaveAt) => s.Chamber is not { } chamber ? s.Tick == 20 ? [new BlowHorn(20)] : []
        : chamber.LeaveTick is null && (s.Evacuation!.EndTick - s.Tick) / 10.0 <= leaveAt ? [new Retreat(s.Tick)]
        : chamber is { Open: true, LeaveTick: null } ? [new Dig(s.Tick, Chamber.Zone)] : [];

    [Fact]
    public void Horn_IsLockedWithoutOrm_AndCostsHeartstones()
    {
        var rich = Both.NewProfile() with { Gold = 1_000_000 };
        Assert.Equal(Offer.Locked, Both.Check(rich with { Hearts = 99 }, "horn"));
        Assert.Equal("orm", Both.Requires("horn"));
        rich = rich with { Giants = ["orm"] };
        Assert.Equal(Offer.TooExpensive, Both.Check(rich, "horn")); // Ohne Herzsteine kein Finale.
        var bought = Both.Buy(rich with { Hearts = 20 }, "horn");
        Assert.Equal((true, 20 - Both.Hearts("horn"), Offer.Owned), (bought.Horn, bought.Hearts, Both.Check(bought, "horn")));
        Assert.True(Profile.Load(bought.Save()).Horn);
    }

    [Fact]
    public void Horn_WorksOnlyOnOrm()
    {
        var (engine, start) = WithHorn();
        Assert.True(engine.CanBlow(start));
        var brom = Both.Prepare(Both.NewProfile() with { Giants = ["orm"], Horn = true });
        Assert.False(brom.CanBlow(brom.Start(1, false)));
        var (state, events) = Play(brom, brom.Start(1, false), 5, s => s.Tick == 1 ? [new BlowHorn(1)] : []);
        Assert.Null(state.Chamber);
        Assert.Single(events.OfType<CommandRejected>());
    }

    [Fact]
    public void Horn_InTime_BringsTheGoldAndTheCredits()
    {
        var (engine, start) = WithHorn();
        var (state, events) = Play(engine, start, 900, s => Rhythm(s, 12));
        var result = state.Result!;
        Assert.True(result.Won);
        Assert.True(result.Chamber >= engine.Data.Balance.Horn!.Goal && result.Secured >= result.Chamber);
        Assert.Single(events.OfType<HornBlown>());
        Assert.Empty(events.OfType<Startled>());
        var profile = Both.NewProfile().WithResult(result);
        Assert.Equal((true, result.FlightSeconds), (profile.Won, profile.Flight));
        // Eine langsamere Flucht ändert die Bestzeit nicht, ein Fehlschlag nimmt den Abspann nicht weg.
        Assert.Equal(profile.Flight, profile.WithResult(result with { FlightSeconds = result.FlightSeconds + 5 }).Flight);
        Assert.True(profile.WithResult(result with { Won = false, FlightSeconds = null }).Won);
    }

    [Fact]
    public void Horn_TooLate_LosesOnlyTheGoldFromTheChamber()
    {
        var (engine, start) = WithHorn();
        var (state, _) = Play(engine, start with { Secured = 777 }, 900, s => Rhythm(s, 3));
        Assert.Equal((777, 0, false), (state.Result!.Secured, state.Result.Chamber, state.Result.Won));
        Assert.Null(state.Result.FlightSeconds);
    }

    [Fact]
    public void Horn_HittingTheClosedRibs_WakesHimFaster()
    {
        var (engine, start) = WithHorn();
        var calm = Play(engine, start, 900, s => s.Tick == 20 ? [new BlowHorn(20)] : []);
        var greedy = Play(engine, start, 900, s => s.Tick == 20 ? [new BlowHorn(20)] : s.Chamber is null ? [] : [new Dig(s.Tick, Chamber.Zone)]);
        Assert.NotEmpty(greedy.Events.OfType<Startled>());
        Assert.True(greedy.State.Result!.Seconds < calm.State.Result!.Seconds - 10);
    }

    [Fact]
    public void Horn_FromHisBelly_TurnsHimBack_AndStopsEverythingElse()
    {
        var (engine, start) = WithHorn();
        start = start with { Giant = start.Giant with { Turn = start.Giant.Turn with { Turned = true } }, Hidden = ["brustkorb", "herz"] };
        var (state, events) = Play(engine, start, 40, s => s.Tick == 20 ? [new BlowHorn(20)] : s.Tick > 22 ? [new PlaceMachine(s.Tick, "hacke", "brustkorb")] : []);
        Assert.False(state.Giant.Turn.Turned);
        Assert.Equal([Chamber.Zone], state.OpenZones);
        Assert.Empty(state.Machines);
        Assert.All(state.Carts, c => Assert.Equal(Chamber.Zone, c.ZoneKey));
    }
}
