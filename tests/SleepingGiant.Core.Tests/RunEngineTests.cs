using GiantCore;
using GiantCore.Sleep;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant.Core.Tests;

public class RunEngineTests
{
    internal static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", name));

    internal static GameData Data => GameData.Load(Read, "brom");

    private static Loadout Reference => new(Data.Balance.Reference.Machines, Data.Balance.Reference.Carts, ["glocke", "spieluhr"]);

    /// <summary>Ohne Träume und mit festem Ruhewert, damit nur die geprüfte Regel wirkt.</summary>
    private static RunEngine Calm(double rest = 10)
    {
        var data = Data;
        return new RunEngine(data with
        {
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
        Assert.Equal(40, state.Unsecured["brustkorb"], 6);
        Assert.Equal(10, state.Unsecured["schulter"], 6);
    }

    [Fact]
    public void Drill_SwitchedOff_MinesNothingAndIsQuiet()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false), 600, s => s.Tick == 0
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
        var start = engine.Start(1, false) with { Unsecured = new Dictionary<string, double> { ["brustkorb"] = 50, ["schulter"] = 0 } };
        IEnumerable<Command> Player(RunState s) => s.Tick == 0 ? [new SendCart(0, 1, "brustkorb")] : [];

        var (before, _) = Play(engine, start, 80, Player);
        Assert.Equal((0, 24, 26), (before.Secured, before.Carts[0].Load, before.Unsecured["brustkorb"]));

        var (after, events) = Play(engine, start, 81, Player);
        Assert.Equal(24, after.Secured);
        Assert.Equal(80, Assert.Single(events.OfType<GoldSecured>()).Tick);
        Assert.Equal(CartPhase.Outbound, after.Carts[0].Phase); // 26 übrig: fährt von selbst wieder

        var (later, _) = Play(engine, start, 600, Player);
        Assert.Equal((48, 2, CartPhase.Parked), (later.Secured, later.Unsecured["brustkorb"], later.Carts[0].Phase));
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
        var engine = new RunEngine(Data, Reference);
        double mined = 0;
        RunState? last = null;
        var (state, events) = Play(engine, engine.Start(seed, false), 6000, s =>
        {
            // Abgebautes Gold unabhängig vom Kern mitzählen: 14 Gold/s mal Phasenfaktor.
            if (s.Evacuation is null)
            {
                mined += 1.4 * Data.PhaseYield[s.Giant.PhaseKey];
            }

            last = s;
            return Greedy(s);
        });

        Assert.Equal(5, state.Machines.Count);
        Assert.Equal(last!.Machines, state.Machines);
        Assert.Equal(mined, state.Result!.Secured + state.Result.Lost, 4);
        Assert.Equal(state.Result.Secured, events.OfType<GoldSecured>().Sum(e => e.Amount), 6);
    }

    [Fact]
    public void Retreat_EndsAfterTwelveSecondsAndStopsMining()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false), 6000, s => s.Tick switch
        {
            0 => [new PlaceMachine(0, "bohrer", "brustkorb")],
            100 => [new Retreat(100)],
            101 => [new Retreat(101), new PlaceMachine(101, "hacke", "brustkorb"), new Dig(101, "schulter")],
            _ => [],
        });
        Assert.Equal(220, Assert.Single(events.OfType<RunEnded>()).Tick);
        Assert.Equal(3, events.OfType<CommandRejected>().Count());
        Assert.Equal(new RunResult(EndReason.Retreat, 22, 0, state.Unsecured["brustkorb"]), state.Result);
        Assert.Equal(40, state.Result!.Lost, 6);
        Assert.Equal(state, engine.Step(state, [new Retreat(1)]).State);
    }

    [Fact]
    public void Evacuation_CartReactsAfterThreeSecondsAndTakesPartialLoads()
    {
        var engine = Calm();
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
        // Der Zug zur Ruhe wirkt dagegen, deshalb kommen von den 25 nur rund 16 an.
        Assert.InRange(after.Giant.Unrest, 43, 46);
    }

    [Fact]
    public void Tool_NotOwned_IsRejected()
    {
        var engine = new RunEngine(Data, Reference with { Tools = [] });
        Assert.Single(engine.Step(engine.Start(1, false), [new UseTool(0, "glocke")]).Events.OfType<CommandRejected>());
    }

    [Fact]
    public void Run_NobodyActs_EndsInTheMorning()
    {
        var engine = Calm();
        var (state, _) = Play(engine, engine.Start(1, false), 6000);
        Assert.Equal((EndReason.Morning, 492), (state.Result!.Reason, state.Result.Seconds));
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
    public void GameData_SenselessValue_Throws(string find, string replace)
    {
        var balance = Read("balance.json");
        Assert.Contains(find, balance);
        Assert.Throws<InvalidDataException>(() =>
            GameData.Load(name => name == "balance.json" ? balance.Replace(find, replace) : Read(name), "brom"));
    }
}
