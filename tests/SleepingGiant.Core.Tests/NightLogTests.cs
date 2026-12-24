using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Tests;

public class NightLogTests
{
    private static readonly GameData Data = RunEngineTests.Data;

    /// <summary>Spielt eine Nacht mit allen Arten von Befehlen und schreibt sie mit.</summary>
    private static (NightLog Log, RunState End, List<RunEvent> Events) Night(long ticks)
    {
        var shop = new Workshop(Data);
        var profile = shop.NewProfile() with
        {
            Runs = 4, Mood = "vollmond", Tools = ["glocke", "spieluhr"], Machines = new Dictionary<string, int> { ["bohrer"] = 2, ["hacke"] = 1 }, Carts = 2,
        };
        var engine = shop.Prepare(profile);
        var state = engine.Start(11, false);
        var log = new List<Command>();
        var events = new List<RunEvent>();
        while (state.Tick < ticks && state.Result is null)
        {
            var t = state.Tick;
            Command[] commands = t switch
            {
                0 => [new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "hacke", "schulter"), new SendCart(0, 1, "brustkorb"), new SendCart(0, 2, "schulter")],
                200 => [new SetDrill(t, 1, false), new UseTool(t, "glocke")],
                300 => [new SetDrill(t, 1, true), new TakeMachine(t, 2), new TakeMachine(t, 99)],
                2500 => [new Retreat(t)],
                _ => [],
            };
            commands = [.. commands, .. state.Owl is null ? Array.Empty<Command>() : [new ShooOwl(t)], .. t is > 20 and < 180 ? [new Dig(t, "schulter")] : Array.Empty<Command>()];
            NightLog.Append(log, t, commands);
            var step = engine.Step(state, commands);
            events.AddRange(step.Events);
            state = step.State;
        }

        return (new NightLog("test", "abc", 11, profile, state.Tick, state.Result, log), state, events);
    }

    [Theory]
    [InlineData(10000)] // bis zum Ende
    [InlineData(900)] // mitten in der Nacht aufgehört
    public void SavedNight_ReplaysExactly(long ticks)
    {
        var (log, end, events) = Night(ticks);
        var steps = NightLog.Load(log.Save()).Replay(Data).ToArray();
        Assert.Equal(events, steps.SelectMany(s => s.Events));
        Assert.Equal((end.Tick, end.Secured, end.Giant.Unrest, end.Result), (steps[^1].State.Tick, steps[^1].State.Secured, steps[^1].State.Giant.Unrest, steps[^1].State.Result));
        Assert.Equal(ticks == 900, log.Result is null);
    }

    [Fact]
    public void HeldDigging_IsOneEntry() =>
        Assert.Equal([new DigSpan(21, 179, "schulter")], Night(400).Log.Commands.OfType<DigSpan>());

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("null")]
    public void DamagedLog_Throws(string json) => Assert.Throws<InvalidDataException>(() => NightLog.Load(json));
}
