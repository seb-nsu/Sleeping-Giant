using GiantCore;
using GiantCore.Motion;
using GiantCore.Sleep;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant.Core.Tests;

public class RunEngineTests
{
    internal static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", name));

    /// <summary>Die Spieldaten mit festen Zahlen für Bohrer, Dämpfer, Wagen, Spieluhr und Rückzug. So prüfen die Tests die Regeln und nicht das Balancing.</summary>
    internal static GameData Data
    {
        get
        {
            var data = GameData.Load(Read, "brom");
            return data with
            {
                Machines = new Dictionary<string, MachineDefinition>(data.Machines)
                {
                    ["bohrer"] = data.Machines["bohrer"] with { Noise = 1.2, Yield = 4 }, ["daempfer"] = data.Machines["daempfer"] with { ZoneNoise = 0.6 },
                },
                Cart = data.Cart with { Capacity = 28 },
                Tools = new Dictionary<string, Tools.ToolDefinition>(data.Tools) { ["spieluhr"] = data.Tools["spieluhr"] with { DawnDelay = 60 } },
                Balance = data.Balance with { Retreat = new RetreatRule(30, 0.2, 1.4) },
            };
        }
    }

    private static Loadout Reference => new(Data.Balance.Reference.Machines, Data.Balance.Reference.Carts, ["glocke", "spieluhr"]);

    /// <summary>Dieselben Daten ohne Eule, Sternschnuppe und Reden im Schlaf.</summary>
    private static GameData WithoutNightEvents(GameData data) =>
        data with { Balance = data.Balance with { Night = data.Balance.Night with { FromSeconds = 1e6 } } };

    /// <summary>Ohne Träume, ohne Atemtakt, ohne leichteren Morgenschlaf, ohne Ereignisse der Nacht und mit festem Ruhewert, damit nur die geprüfte Regel wirkt.</summary>
    private static RunEngine Calm(double rest = 10)
    {
        var data = WithoutNightEvents(Data);
        return new RunEngine(data with
        {
            Balance = data.Balance with { ExhaleSpeed = 1, Dawn = data.Balance.Dawn with { RestRise = 0 } },
            Giant = data.Giant with
            {
                Cycle = new Cycle(120, rest, rest),
                Dream = data.Giant.Dream with { ChancePerSecond = 0 },
            },
        }, Reference);
    }

    private static (RunState State, List<RunEvent> Events) Play(
        RunEngine engine, RunState state, long ticks, Func<RunState, IEnumerable<Command>>? player = null)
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

    /// <summary>Setzt am Anfang alles und lässt die Bohrer laufen.</summary>
    private static IEnumerable<Command> Greedy(RunState s) => s.Tick != 0 ? [] :
    [
        new PlaceMachine(0, "hacke", "brustkorb"), new PlaceMachine(0, "hacke", "schulter"),
        new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "bohrer", "brustkorb"),
        new PlaceMachine(0, "bohrer", "schulter"),
        new SendCart(0, 1, "brustkorb"), new SendCart(0, 2, "brustkorb"), new SendCart(0, 3, "schulter"),
    ];

    [Fact]
    public void Step_SameSeedAndCommands_GivesSameEventLog()
    {
        var engine = new RunEngine(Data, Reference);
        var a = Play(engine, engine.Start(5, false), 6000, Greedy);
        var b = Play(engine, engine.Start(5, false), 6000, Greedy);
        Assert.Equal(a.Events, b.Events);
        Assert.NotEqual(a.Events, Play(engine, engine.Start(6, false), 6000, Greedy).Events);
    }

    [Fact]
    public void Step_DoesNotChangeItsInput()
    {
        var engine = new RunEngine(Data, Reference);
        var start = engine.Start(1, false);
        engine.Step(start, Greedy(start).ToArray());
        Assert.Empty(start.Machines);
        Assert.All(start.Unsecured.Values, v => Assert.Equal(0, v));
        Assert.All(start.Carts, c => Assert.Equal(CartPhase.Parked, c.Phase));
    }

    [Fact]
    public void Mining_TenSecondsDeepSleep_GivesConceptRates()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false), 100, s => s.Tick == 0
            ? [new PlaceMachine(0, "bohrer", "brustkorb"), new Dig(0, "schulter")]
            : [new Dig(s.Tick, "schulter")]);
        // Im Tiefschlaf bringt alles das Doppelte des Grundwerts.
        Assert.Equal(80, state.Unsecured["brustkorb"], 6);
        Assert.Equal(20, state.Unsecured["schulter"], 6);
    }

    [Fact]
    public void Drill_SwitchedOff_MinesNothingAndIsQuiet()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false), 1200, s => s.Tick == 0
            ? [new PlaceMachine(0, "bohrer", "brustkorb"), new SetDrill(0, 1, false)] : []);
        Assert.Equal(0, state.Unsecured["brustkorb"]);
        Assert.Equal(10, state.Giant.Unrest, 1);
    }

    [Fact]
    public void Commands_NotPossible_AreRejectedWithoutEffect()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 1, _ =>
        [
            new PlaceMachine(0, "bohrer", "ohr"), new PlaceMachine(0, "laser", "schulter"),
            new PlaceMachine(0, "hacke", "schulter"), new SetDrill(0, 1, false), new SetDrill(0, 9, true),
            new SendCart(0, 9, "schulter"), new SendCart(0, 1, "ohr"), new Dig(0, "ohr"),
            new PlaceMachine(0, "hacke", "schulter"), new PlaceMachine(0, "hacke", "schulter"),
        ]);
        Assert.Equal(8, events.OfType<CommandRejected>().Count());
        Assert.Equal(2, state.Machines.Count);
        Assert.Equal(0, engine.Remaining(state, "hacke"));
    }

    [Fact]
    public void Cart_Sent_SecuresOnlyAfterTheFullRoundTrip()
    {
        var engine = Calm();
        var start = engine.Start(1, false) with { Unsecured = new Dictionary<string, double> { ["brustkorb"] = 60, ["schulter"] = 0 } };
        IEnumerable<Command> Player(RunState s) => s.Tick == 0 ? [new SendCart(0, 1, "brustkorb")] : [];

        var (before, _) = Play(engine, start, 80, Player);
        Assert.Equal((0, 28, 32), (before.Secured, before.Carts[0].Load, before.Unsecured["brustkorb"]));

        var (after, events) = Play(engine, start, 81, Player);
        Assert.Equal(28, after.Secured);
        Assert.Equal(80, Assert.Single(events.OfType<GoldSecured>()).Tick);
        Assert.Equal(CartPhase.Outbound, after.Carts[0].Phase); // 32 übrig: fährt von selbst wieder

        var (later, _) = Play(engine, start, 600, Player);
        Assert.Equal((56, 4, CartPhase.Parked), (later.Secured, later.Unsecured["brustkorb"], later.Carts[0].Phase));
    }

    [Fact]
    public void Twitch_DropsHalfOfTheZoneAndNeverSecuredGold()
    {
        var engine = Calm(65); // pendelt sich über der Zuckschwelle 60 ein
        var start = engine.Start(3, false) with
        {
            Secured = 77,
            Unsecured = new Dictionary<string, double> { ["brustkorb"] = 100, ["schulter"] = 100 },
        };
        var (state, events) = Play(engine, start, 1000);
        var drop = Assert.Single(events.OfType<GoldDropped>());

        Assert.Equal(50, drop.Amount);
        Assert.Equal(50, state.Unsecured[drop.ZoneKey]);
        Assert.Equal(150, state.Unsecured.Values.Sum());
        Assert.Equal(77, state.Secured);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Run_Greedy_KeepsEveryMachineAndLosesNoGoldUnaccounted(ulong seed)
    {
        var engine = new RunEngine(WithoutNightEvents(Data), Reference);
        double mined = 0;
        RunState? last = null;
        var (state, events) = Play(engine, engine.Start(seed, false), 8000, s =>
        {
            // Abgebautes Gold unabhängig vom Kern mitzählen: 9 + 5 Gold/s mal Phasenfaktor, mit offener Ader doppelt, Kristalle zum fünffachen Wert.
            if (s.Evacuation is null)
            {
                double Vein(string zone) => s.Veins.Any(v => v.ZoneKey == zone && v.EndTick > s.Tick) ? 2 : 1;
                var share = Data.PhaseCrystals[s.Giant.PhaseKey] * Math.Min(1, SimTime.ToSeconds(s.Tick) / Data.Balance.Crystals.RampSeconds);
                mined += (0.9 * Vein("brustkorb") + 0.5 * Vein("schulter")) * Data.PhaseYield[s.Giant.PhaseKey] * (1 + share * (Data.Balance.Crystals.Value - 1));
            }

            last = s;
            return Greedy(s);
        });

        Assert.Equal(5, state.Machines.Count);
        Assert.Equal(last!.Machines, state.Machines);
        Assert.Equal(mined, state.Result!.Secured + state.Result.Lost, 1e-6);
        Assert.Equal(state.Result.Secured, events.OfType<GoldSecured>().Sum(e => e.Amount), 6);
    }

    [Fact]
    public void Retreat_EndsAfterThirtySecondsAndStopsMining()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 6000, s => s.Tick switch
        {
            0 => [new PlaceMachine(0, "bohrer", "brustkorb")],
            100 => [new Retreat(100)],
            101 => [new Retreat(101), new PlaceMachine(101, "hacke", "brustkorb"), new Dig(101, "schulter")],
            _ => [],
        });
        Assert.Equal(400, Assert.Single(events.OfType<RunEnded>()).Tick);
        Assert.Equal(3, events.OfType<CommandRejected>().Count());
        Assert.Equal(new RunResult(EndReason.Retreat, 40, 0, state.Unsecured["brustkorb"], state.Unsecured["brustkorb"]), state.Result);
        Assert.Equal(80, state.Result!.Lost, 6);
        Assert.Equal(state, engine.Step(state, [new Retreat(1)]).State);
    }

    [Fact]
    public void Retreat_ForbidsToolsAndTakingMachines()
    {
        var engine = Calm();
        var start = engine.Start(1, false);
        // Vorher geht beides, sonst würde die Ablehnung unten nichts beweisen.
        Assert.Empty(Rejected(new UseTool(1, "glocke"), new TakeMachine(1, 1)));
        Assert.Equal(2, Rejected(new Retreat(1), new UseTool(1, "glocke"), new TakeMachine(1, 1)).Count);

        List<CommandRejected> Rejected(params Command[] second) =>
            [.. Play(engine, start, 2, s => s.Tick == 0 ? [new PlaceMachine(0, "bohrer", "brustkorb")] : second).Events.OfType<CommandRejected>()];
    }

    [Fact]
    public void Retreat_WhileHeSleeps_AddsTheBonus()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false) with { Secured = 100 }, 6000, s => s.Tick == 0 ? [new Retreat(0)] : []);
        Assert.Equal((EndReason.Retreat, 120, 20), (state.Result!.Reason, Math.Round(state.Result.Secured, 6), Math.Round(state.Result.Bonus, 6)));
    }

    [Theory]
    [InlineData(0, 120)] // Wacht sofort auf und steht nach 12 Sekunden.
    [InlineData(250, 300)] // Kurz vor dem Ende geweckt: Länger als 30 Sekunden dauert der Rückzug nie.
    public void Retreat_HeWakesMeanwhile_EndsEarlierWithoutBonus(long wakes, long ends)
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false) with { Secured = 100 }, wakes, s => s.Tick == 0 ? [new Retreat(0)] : []);
        state = wakes == 0 ? engine.Step(state with { Giant = state.Giant with { Unrest = 101 } }, [new Retreat(0)]).State
            : state with { Giant = state.Giant with { Unrest = 101 } };
        (state, _) = Play(engine, state, 6000);
        Assert.Equal((EndReason.Woke, 100, 0), (state.Result!.Reason, state.Result.Secured, state.Result.Bonus));
        Assert.Equal(ends, state.Tick - 1);
    }

    [Fact]
    public void Retreat_MorningComes_EndsWithoutBonus()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false) with { Secured = 100 }, 8000, s => s.Tick == 7100 ? [new Retreat(7100)] : []);
        Assert.Equal((EndReason.Morning, 732, 0), (state.Result!.Reason, state.Result.Seconds, state.Result.Bonus));
    }

    /// <summary>Riese, dessen Ruhewert ihn in einer Phase hält, 360 Sekunden nach Beginn. Ohne Zucken.</summary>
    private static (RunEngine Engine, RunState Start) Deep(double rest, long tick)
    {
        var data = Calm(rest).Data;
        var engine = new RunEngine(data with { Giant = data.Giant with { TwitchAt = [] } }, Reference with { Carts = 1 });
        var start = engine.Start(1, false);
        return (engine, start with { Tick = tick, Giant = start.Giant with { Unrest = rest, PhaseKey = Phase.At(data.Giant.Phases, rest).Key } });
    }

    [Theory]
    [InlineData(50, 3600, 0)]
    [InlineData(70, 3600, 2.5)]
    [InlineData(70, 1800, 1.25)]
    [InlineData(70, 0, 0)]
    public void Crystals_OnlyInTheDreamAndMoreOfThemDeeperInTheNight(double rest, long tick, double crystals)
    {
        var (engine, start) = Deep(rest, tick);
        var state = engine.Step(start, [new PlaceMachine(tick, "bohrer", "brustkorb")]).State;
        // Ein Schritt mit 4 Gold/s im Traum bringt 1 Einheit, davon ein Viertel Kristall.
        Assert.Equal(crystals / 10, state.Crystals["brustkorb"], 6);
        Assert.Equal(0.4 * engine.Data.PhaseYield[start.Giant.PhaseKey], state.Crystals["brustkorb"] + state.Unsecured["brustkorb"], 6);
    }

    [Fact]
    public void Crystals_AreLoadedFirstAndCountFiveTimes()
    {
        var engine = Calm();
        var start = engine.Start(1, false);
        start = start with
        {
            Unsecured = start.Unsecured.ToDictionary(z => z.Key, _ => 50.0), Crystals = start.Crystals.ToDictionary(z => z.Key, z => z.Key == "brustkorb" ? 10.0 : 0),
        };
        var (state, events) = Play(engine, start, 81, s => s.Tick == 0 ? [new SendCart(0, 1, "brustkorb")] : []);
        Assert.Equal((68, 10), (state.Secured, state.SecuredCrystals)); // 10 Kristalle zu 5 und 18 Gold
        Assert.Equal((0, 32), (state.Crystals["brustkorb"], state.Unsecured["brustkorb"]));
        Assert.Equal((68, 10), (Assert.Single(events.OfType<GoldSecured>()).Amount, events.OfType<GoldSecured>().Single().Crystals));
    }

    [Fact]
    public void Dawn_MakesHisSleepLighter()
    {
        double UnrestAt(double rise)
        {
            var data = Calm(20).Data;
            var engine = new RunEngine(data with { Balance = data.Balance with { Dawn = new DawnRule(480, rise) } }, Reference);
            var (state, _) = Play(engine, engine.Start(1, false), 4800);
            Assert.Equal(20, state.Giant.Unrest, 1);
            return Play(engine, state, 2400).State.Giant.Unrest;
        }

        Assert.Equal(20, UnrestAt(0), 1);
        Assert.InRange(UnrestAt(40), 55, 60);
    }

    [Fact]
    public void Evacuation_CartReactsAfterThreeSecondsAndTakesPartialLoads()
    {
        var engine = Calm();
        engine = new RunEngine(engine.Data with { Balance = engine.Data.Balance with { Retreat = new RetreatRule(12, 0) } }, Reference);
        var start = engine.Start(1, false) with { Unsecured = new Dictionary<string, double> { ["brustkorb"] = 7, ["schulter"] = 5 } };
        var (state, events) = Play(engine, start, 6000, s => s.Tick switch
        {
            0 => [new Retreat(0)],
            1 => [new SendCart(1, 1, "brustkorb"), new SendCart(1, 2, "schulter")],
            _ => [],
        });
        // Brustkorb: 3 s + 8 s reichen. Schulter: 3 s + 10 s sind zu lang, die Ladung geht unterwegs verloren.
        Assert.Equal(111, Assert.Single(events.OfType<GoldSecured>()).Tick);
        Assert.Equal((7, 5), (state.Result!.Secured, state.Result.Lost));
    }

    [Fact]
    public void Bell_PushesTwentyAtOnceAndWorksTwicePerRun()
    {
        var engine = Calm();
        var start = engine.Start(1, false);
        start = start with { Giant = start.Giant with { Unrest = 10 } };
        var (once, _) = Play(engine, start, 1, _ => [new UseTool(0, "glocke")]);
        Assert.Equal(30, once.Giant.Unrest, 6);

        var (_, events) = Play(engine, start, 1, _ => [new UseTool(0, "glocke"), new UseTool(0, "glocke"), new UseTool(0, "glocke")]);
        Assert.Equal(2, events.OfType<ToolUsed>().Count());
        Assert.Single(events.OfType<CommandRejected>());
    }

    [Fact]
    public void MusicBox_CalmsOverTenSecondsThenStops()
    {
        var engine = Calm(60);
        var start = engine.Start(1, false);
        start = start with { Giant = start.Giant with { Unrest = 60, SpentTwitches = [60] } };
        var (after, _) = Play(engine, start, 100, s => s.Tick == 0 ? [new UseTool(0, "spieluhr")] : []);
        Assert.Empty(after.Effects);
        // Der Zug zur Ruhe wirkt dagegen, deshalb kommen von den 35 nur rund 25 an.
        Assert.InRange(after.Giant.Unrest, 33.5, 36);
    }

    /// <summary>Bohrer auf der Schulter, damit klar ist, wo am meisten gearbeitet wird. Der Riese schläft tief.</summary>
    [Fact]
    public void Bell_OpensACrystalVeinWhereTheDrillsAre()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 2, s => s.Tick == 0
            ? [new PlaceMachine(0, "bohrer", "schulter"), new UseTool(0, "glocke")] : []);
        var vein = Assert.Single(events.OfType<VeinRevealed>()).Vein;
        Assert.Equal(("schulter", true, 300), (vein.ZoneKey, vein.IsCrystal, vein.EndTick));
        // 8 Gold/s ohne den doppelten Ertrag einer Goldader, aber 60 % davon sind Kristalle, auch ganz am Anfang der Nacht.
        Assert.Equal((0.96, 0.64), (Math.Round(state.Crystals["schulter"], 6), Math.Round(state.Unsecured["schulter"], 6)));
    }

    [Fact]
    public void MusicBox_DelaysTheLightSleepBeforeDawn()
    {
        double UnrestAt620(bool box)
        {
            var data = Calm(20).Data;
            var engine = new RunEngine(data with { Balance = data.Balance with { Dawn = new DawnRule(480, 40) } }, Reference);
            return Play(engine, engine.Start(1, false), 6200, s => box && s.Tick == 3000 ? [new UseTool(3000, "spieluhr")] : []).State.Giant.Unrest;
        }

        // 60 Sekunden später sind bei 40 Punkten in 240 Sekunden 10 Punkte weniger.
        Assert.Equal(10, UnrestAt620(false) - UnrestAt620(true), 1);
    }

    [Theory]
    [InlineData("brustkorb", 0.25)]
    [InlineData("hand", 0.375)]
    public void Crystals_AreMorePlentifulInTheHand(string zone, double share)
    {
        var (deep, _) = Deep(70, 3600);
        var engine = new RunEngine(deep.Data.WithZones(["brustkorb", "schulter", "hand"]), Reference);
        var start = engine.Start(1, false);
        start = start with { Tick = 3600, Giant = start.Giant with { Unrest = 70, PhaseKey = "traum" } };
        Assert.Equal(share, engine.Step(start, [new PlaceMachine(3600, "bohrer", zone)]).State.Crystals[zone], 6);
    }

    /// <summary>Ruhiger Riese mit Ereignissen in der Nacht. Alle Ereignisse vieler Nächte zusammen.</summary>
    private static RunEngine Eventful()
    {
        var data = Calm().Data;
        return new RunEngine(data with { Balance = data.Balance with { Night = Data.Balance.Night } }, Reference);
    }

    [Fact]
    public void Night_BringsEveryKindOfEventButNeverTheSameTwiceInARow()
    {
        var engine = Eventful();
        var seen = new HashSet<Type>();
        for (ulong seed = 0; seed < 12; seed++)
        {
            var kinds = Play(engine, engine.Start(seed, false), 7200).Events.Where(e => e is OwlCame or StarFell or SleepTalk).ToArray();
            Assert.InRange(kinds.Length, 5, 6);
            Assert.All(kinds.Zip(kinds.Skip(1)), p => Assert.NotEqual(p.First.GetType(), p.Second.GetType()));
            Assert.InRange(SimTime.ToSeconds(kinds[0].Tick), 75, 155);
            seen.UnionWith(kinds.Select(k => k.GetType()));
        }

        Assert.Equal(3, seen.Count);
        Assert.DoesNotContain(Play(engine, engine.Start(1, true), 1300).Events, e => e is OwlCame or StarFell or SleepTalk);
    }

    private static RunState WithOwl(RunEngine engine) => engine.Start(1, false) with { Owl = new Owl("schulter", 10, 3) };

    [Fact]
    public void Owl_LeftAlone_HootsThreeTimesAndMakesHimRestless()
    {
        var engine = Calm();
        var (state, events) = Play(engine, WithOwl(engine), 200);
        Assert.Equal([10, 50, 90], events.OfType<OwlHooted>().Select(e => e.Tick));
        Assert.Equal(130, Assert.Single(events.OfType<OwlLeft>()).Tick);
        Assert.Null(state.Owl);
        var quiet = Play(engine, engine.Start(1, false), 110).State.Giant.Unrest;
        Assert.InRange(Play(engine, WithOwl(engine), 110).State.Giant.Unrest - quiet, 15, 24);
    }

    [Fact]
    public void Owl_Shooed_LeavesWithoutASound()
    {
        var engine = Calm();
        var (state, events) = Play(engine, WithOwl(engine), 200, s => s.Tick is 5 or 6 ? [new ShooOwl(s.Tick)] : []);
        Assert.Empty(events.OfType<OwlHooted>());
        Assert.Equal(5, Assert.Single(events.OfType<OwlLeft>()).Tick);
        Assert.IsType<ShooOwl>(Assert.Single(events.OfType<CommandRejected>()).Command); // Beim zweiten Mal ist sie schon weg.
        Assert.Null(state.Owl);
    }

    [Fact]
    public void Star_LandsAndOpensACrystalVeinUnlessTheNightIsOver()
    {
        var engine = Calm();
        var start = engine.Start(1, false) with { Star = new FallingStar("schulter", 30) };
        var (_, events) = Play(engine, start, 100);
        var vein = Assert.Single(events.OfType<VeinRevealed>());
        Assert.Equal((30, "schulter", true, 280), (vein.Tick, vein.Vein.ZoneKey, vein.Vein.IsCrystal, vein.Vein.EndTick));
        Assert.Empty(Play(engine, start, 100, s => s.Tick == 5 ? [new Retreat(5)] : []).Events.OfType<VeinRevealed>());
    }

    [Fact]
    public void SleepTalk_TellsWhereHisSleepIsGoing()
    {
        var data = WithoutNightEvents(Data);
        var engine = new RunEngine(data with { Balance = data.Balance with { Night = Data.Balance.Night } }, Reference);
        var talks = Enumerable.Range(0, 20).SelectMany(seed => Play(engine, engine.Start((ulong)seed, false), 4000).Events.OfType<SleepTalk>()).ToArray();
        Assert.Contains(talks, t => t.Restless);
        Assert.Contains(talks, t => !t.Restless);
        // Bis Minute 6 zählt nur der Schlafzyklus, der leichte Morgenschlaf beginnt später.
        Assert.All(talks, t => Assert.Equal(data.Giant.Cycle.RestAt(t.Tick + 400) > data.Giant.Cycle.RestAt(t.Tick), t.Restless));
    }

    [Fact]
    public void Tool_NotOwned_IsRejected()
    {
        var engine = new RunEngine(Data, Reference with { Tools = [] });
        Assert.Single(engine.Step(engine.Start(1, false), [new UseTool(0, "glocke")]).Events.OfType<CommandRejected>());
    }

    /// <summary>Alle drei Zonen offen, dazu ein Dämpfer. Die Unruhe bleibt beim Ruhewert.</summary>
    private static RunEngine WithHand(double rest = 10)
    {
        var calm = Calm(rest);
        return new RunEngine(calm.Data.WithZones(["brustkorb", "schulter", "hand"]),
            Reference with { Machines = new Dictionary<string, int> { ["bohrer"] = 3, ["daempfer"] = 2 } });
    }

    private static RunState HandShut(RunEngine engine, long openTick)
    {
        var start = engine.Start(1, false);
        return start with { Giant = start.Giant with { Hand = new HandState(false, "hand", openTick) } };
    }

    [Fact]
    public void Twitch_RevealsVeinThatDoublesItsZoneForTwentySeconds()
    {
        var engine = Calm(65);
        var (_, events) = Play(engine, engine.Start(3, false), 1000);
        var vein = Assert.Single(events.OfType<VeinRevealed>());
        Assert.Equal(vein.Tick + 200, vein.Vein.EndTick);

        var quiet = Calm();
        var start = quiet.Start(1, false) with { Veins = [new Vein(1, "brustkorb", 200)] };
        var (state, _) = Play(quiet, start, 300, s => s.Tick == 0
            ? [new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "bohrer", "schulter")] : []);
        // 20 s mit Ader zu 16 Gold/s, danach 10 s zu 8.
        Assert.Equal((400, 240), (Math.Round(state.Unsecured["brustkorb"], 6), Math.Round(state.Unsecured["schulter"], 6)));
        Assert.Empty(state.Veins);
    }

    [Fact]
    public void Hand_Shut_StopsMachinesDiggingAndTaking()
    {
        var engine = WithHand();
        var (state, events) = Play(engine, HandShut(engine, 100), 100, s => s.Tick switch
        {
            0 => [new PlaceMachine(0, "bohrer", "hand"), new Dig(0, "hand")],
            50 => [new TakeMachine(50, 1), new Dig(50, "hand")],
            _ => [],
        });
        Assert.Equal(0, state.Unsecured["hand"]);
        Assert.Equal(new TakeMachine(50, 1), Assert.Single(events.OfType<CommandRejected>()).Command);

        var (later, _) = Play(engine, state, 11);
        Assert.Equal(8, later.Unsecured["hand"], 6); // Tick 100 öffnet, danach zehn Schritte Abbau.
    }

    [Fact]
    public void Hand_Shut_CartWaitsAndLoadsWhenItOpens()
    {
        var engine = WithHand();
        var start = HandShut(engine, 100) with
        {
            Unsecured = new Dictionary<string, double> { ["brustkorb"] = 0, ["schulter"] = 0, ["hand"] = 30 },
        };
        var (_, events) = Play(engine, start, 300, s => s.Tick == 0 ? [new SendCart(0, 1, "hand")] : []);
        Assert.Equal(101, events.OfType<CartLoaded>().First().Tick);
        Assert.Equal(28, events.OfType<GoldSecured>().First().Amount);
    }

    [Fact]
    public void Dream_ClosesTheHandAndTellsTheView()
    {
        var engine = WithHand(70);
        var (_, events) = Play(engine, engine.Start(1, false), 1000);
        Assert.Contains(events.OfType<GiantDid>(), e => e.Event is HandClosed { ZoneKey: "hand" });
        Assert.Contains(events.OfType<GiantDid>(), e => e.Event is HandOpened { ZoneKey: "hand" });
    }

    [Fact]
    public void TakeMachine_FreesItForAnotherZoneWithoutReusingItsNumber()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 3, s => s.Tick switch
        {
            0 => [new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "hacke", "brustkorb")],
            1 => [new TakeMachine(1, 2), new TakeMachine(1, 9)],
            _ => [new PlaceMachine(2, "bohrer", "schulter")],
        });
        Assert.Equal([1, 3], state.Machines.Select(m => m.Id));
        Assert.Equal(2, engine.Remaining(state, "hacke"));
        Assert.Equal(2, Assert.Single(events.OfType<MachineTaken>()).Machine.Id);
        Assert.Single(events.OfType<CommandRejected>());
    }

    /// <summary>Ruhiger Riese mit zwei Seilbahnen und drei offenen Zonen, in jeder liegen 30 Gold. Kein Wagen hat einen Auftrag.</summary>
    private static (RunEngine Engine, RunState Start) WithRopeways()
    {
        var engine = new RunEngine(Calm().Data.WithZones(["brustkorb", "schulter", "hand"]), Reference with { Machines = new Dictionary<string, int> { ["seilbahn"] = 2 } });
        var start = engine.Start(1, false);
        return (engine, start with { Unsecured = start.Unsecured.ToDictionary(z => z.Key, _ => 30.0) });
    }

    [Fact]
    public void Ropeway_BringsGoldHomeWithoutCarts()
    {
        var (engine, start) = WithRopeways();
        var (state, _) = Play(engine, start, 50, s => s.Tick == 0 ? [new PlaceMachine(0, "seilbahn", "brustkorb")] : []);
        Assert.Equal(15, state.Secured, 6);
        Assert.Equal(15, state.Unsecured["brustkorb"], 6);
        Assert.Equal(30, state.Unsecured["schulter"], 6);

        (state, _) = Play(engine, state, 100);
        Assert.Equal(30, state.Secured, 6);
        Assert.Equal(0, state.Unsecured["brustkorb"], 6);
    }

    [Fact]
    public void Ropeway_GoesOncePerZone()
    {
        var (engine, start) = WithRopeways();
        var step = engine.Step(start, [new PlaceMachine(0, "seilbahn", "brustkorb"), new PlaceMachine(0, "seilbahn", "brustkorb"), new PlaceMachine(0, "seilbahn", "schulter")]);
        Assert.Equal(["brustkorb", "schulter"], step.State.Machines.Select(m => m.ZoneKey));
        Assert.Single(step.Events.OfType<CommandRejected>());
    }

    [Fact]
    public void Ropeway_StopsAtTheClosedHandButRunsDuringEvacuation()
    {
        var (engine, start) = WithRopeways();
        var shut = start with { Giant = start.Giant with { Hand = new HandState(false, "hand", 1000) } };
        var (state, _) = Play(engine, shut, 50, s => s.Tick == 0 ? [new PlaceMachine(0, "seilbahn", "hand"), new PlaceMachine(0, "seilbahn", "schulter"), new Retreat(0)] : []);
        Assert.NotNull(state.Evacuation);
        Assert.Equal(30, state.Unsecured["hand"], 6);
        Assert.Equal(15, state.Secured, 6);
    }

    [Fact]
    public void Ropeway_IsOnlyHeardWhileItCarriesGold()
    {
        var (engine, start) = WithRopeways();
        double Unrest(double gold) => Play(engine, start with { Unsecured = start.Unsecured.ToDictionary(z => z.Key, _ => gold) }, 90,
            s => s.Tick == 0 ? [new PlaceMachine(0, "seilbahn", "brustkorb")] : []).State.Giant.Unrest;
        Assert.True(Unrest(30) > Unrest(0) + 0.1);
    }

    [Fact]
    public void Damper_CutsNoiseOfItsZoneOnlyAndGoesOncePerZone()
    {
        double Settled(string damped)
        {
            var engine = WithHand();
            var (state, events) = Play(engine, engine.Start(1, false), 1500, s => s.Tick == 0
                ? [new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "daempfer", damped), new PlaceMachine(0, "daempfer", damped)] : []);
            Assert.Single(events.OfType<CommandRejected>());
            return state.Giant.Unrest;
        }

        Assert.Equal(10 + 1.2 / 0.10, Settled("schulter"), 3);
        Assert.Equal(10 + 1.2 * 0.6 / 0.10, Settled("brustkorb"), 3);
    }

    [Theory]
    [InlineData("brustkorb", 0.1, 40)]
    [InlineData("brustkorb", 0.6, 31)] // 4 s / 1,3
    [InlineData("schulter", 0.6, 50)]
    public void Cart_LeavingOnTheExhale_IsFasterOnTheChestOnly(string zone, double breath, long ticks)
    {
        var engine = new RunEngine(Data, Reference);
        var start = engine.Start(1, false);
        start = start with { Giant = start.Giant with { Breath = breath } };
        var cart = engine.Step(start, [new SendCart(0, 1, zone)]).State.Carts[0];
        Assert.Equal(ticks, cart.DueTick - cart.StartTick);
    }

    [Fact]
    public void Run_NobodyActs_EndsInTheMorning()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false), 8000);
        Assert.Equal((EndReason.Morning, 732), (state.Result!.Reason, state.Result.Seconds));
    }

    [Fact]
    public void FirstRun_EvenWithoutAnyNoise_WakesWithinFourMinutes()
    {
        var engine = new RunEngine(Data, Reference);
        for (ulong seed = 0; seed < 100; seed++)
        {
            var (state, events) = Play(engine, engine.Start(seed, true), 6000);
            var evacuation = Assert.Single(events.OfType<EvacuationStarted>());
            Assert.Equal(EndReason.Woke, state.Result!.Reason);
            Assert.InRange(SimTime.ToSeconds(evacuation.Tick), 120, 240);
        }
    }

    [Theory]
    [InlineData("\"schulter\"]", "\"ohr\"]")]
    [InlineData("\"bohrer\": 3", "\"laser\": 3")]
    [InlineData("\"twitchLoss\": 0.5", "\"twitchLoss\": 2")]
    [InlineData("\"key\": \"hand\"", "\"key\": \"schulter\"")]
    [InlineData("\"exhaleSpeed\": 1.3", "\"exhaleSpeed\": 0.5")]
    [InlineData("\"value\": 5", "\"value\": 0")]
    [InlineData("\"fromSeconds\": 480", "\"fromSeconds\": 720")]
    [InlineData("\"veinShare\": 0.6", "\"veinShare\": 2")]
    [InlineData("\"spreadSeconds\": 80", "\"spreadSeconds\": 120")]
    [InlineData("\"hoots\": 3", "\"hoots\": 0")]
    [InlineData("\"bonus\": 0.2", "\"bonus\": -1")]
    public void GameData_SenselessValue_Throws(string find, string replace)
    {
        var balance = Read("balance.json");
        Assert.Contains(find, balance);
        Assert.Throws<InvalidDataException>(() =>
            GameData.Load(name => name == "balance.json" ? balance.Replace(find, replace) : Read(name), "brom"));
    }
}
