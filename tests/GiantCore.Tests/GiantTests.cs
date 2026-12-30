using GiantCore.Motion;
using GiantCore.Sleep;
using GiantCore.Wake;

namespace GiantCore.Tests;

public class GiantTests
{
    private const long FullRun = 7200;

    [Fact]
    public void Advance_SameSeedAndNoise_GivesSameEventLog()
    {
        static double Noise(long t) => t % 700 < 400 ? 4 : 0.6;
        var a = Giants.Run(Giants.Brom, Noise, 42, FullRun);
        var b = Giants.Run(Giants.Brom, Noise, 42, FullRun);
        var other = Giants.Run(Giants.Brom, Noise, 43, FullRun);

        Assert.NotEmpty(a.SelectMany(s => s.Events));
        Assert.Equal(a.SelectMany(s => s.Events), b.SelectMany(s => s.Events));
        Assert.Equal(a.Select(s => s.State.Unrest), b.Select(s => s.State.Unrest));
        Assert.NotEqual(a.SelectMany(s => s.Events), other.SelectMany(s => s.Events));
    }

    [Fact]
    public void Advance_DoesNotChangeItsInput()
    {
        var def = Giants.Brom;
        var state = SleepState.Initial(def) with { Unrest = 59.9, Omens = [new Omen(OmenKind.Dream, 0, null)] };
        var first = Giant.Advance(state, def, new GiantInput(5), 1, 0);
        var second = Giant.Advance(state, def, new GiantInput(5), 1, 0);

        Assert.Equal(59.9, state.Unrest);
        Assert.Single(state.Omens);
        Assert.Equal(first.Events, second.Events);
    }

    [Theory]
    [MemberData(nameof(Giants.AllKeys), MemberType = typeof(Giants))]
    public void Advance_NoNoise_NeverWakes(string key)
    {
        var def = Giants.Load(key);
        for (ulong seed = 0; seed < 300; seed++)
        {
            Assert.DoesNotContain(Giants.Run(def, _ => 0, seed, FullRun), s => s.State.Wake is not null);
        }
    }

    /// <summary>Zufallsläufe allein beweisen kein „nie“. Hier kommt jeder Traumstoß so früh und so stark wie möglich.</summary>
    [Theory]
    [MemberData(nameof(Giants.AllKeys), MemberType = typeof(Giants))]
    public void Advance_NoNoiseAndWorstPossibleDreams_NeverWakes(string key)
    {
        var def = Giants.Load(key);
        var worst = def with { Dream = def.Dream with { ChancePerSecond = 1, Min = def.Dream.Max } };
        var steps = Giants.Run(worst, _ => 0, 1, FullRun);

        Assert.True(steps.SelectMany(s => s.Events).OfType<DreamPulse>().Count() > 50);
        Assert.DoesNotContain(steps, s => s.State.Wake is not null);
    }

    [Fact]
    public void Advance_ConstantNoise_SettlesAtRestPlusNoiseOverPull()
    {
        var steps = Giants.Run(Giants.Flat(20), _ => 3, 1, FullRun);
        Assert.Equal(20 + 3 / 0.10, steps[^1].State.Unrest, 6);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Advance_InvalidNoise_Throws(double noise) =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Giant.Advance(SleepState.Initial(Giants.Brom), Giants.Brom, new GiantInput(noise), 1, 0));

    [Fact]
    public void PhaseChanged_UnrestRisesAndFalls_ReportsEveryPhaseInBothDirections()
    {
        // 9 Lärm bringt die Unruhe Richtung 100, dann Stille. Kurz vor dem Aufwachen aufhören.
        var def = Giants.Flat(10);
        var changes = Giants.Run(def, t => t < 350 ? 9 : 0, 1, 1200).SelectMany(s => s.Events).OfType<PhaseChanged>();

        Assert.Equal(
            ["tief>unruhig", "unruhig>traum", "traum>schwelle", "schwelle>traum", "traum>unruhig", "unruhig>tief"],
            changes.Select(c => $"{c.From}>{c.To}"));
    }

    [Fact]
    public void Dream_SighComesFirstAndPulsesKeepTheirDistance()
    {
        var def = Giants.Brom;
        var events = Enumerable.Range(0, 400)
            .SelectMany(seed => Giants.Run(def, _ => 0, (ulong)seed, FullRun).SelectMany(s => s.Events).Append(new StoodUp(-1)))
            .ToList();
        var pulses = 0;
        long? announced = null;
        long last = -1000;
        foreach (var e in events)
        {
            switch (e)
            {
                case StoodUp: // Trenner zwischen zwei Läufen
                    (announced, last) = (null, -1000);
                    break;
                case OmenStarted { Omen: { Kind: OmenKind.Dream } omen }:
                    Assert.True(e.Tick >= last + 50);
                    Assert.Equal(15, omen.DueTick - e.Tick); // 1,5 Sekunden zum Reagieren
                    announced = omen.DueTick;
                    break;
                case DreamPulse pulse:
                    Assert.Equal(announced, pulse.Tick);
                    Assert.InRange(pulse.Amount, 5, 15);
                    (last, pulses) = (pulse.Tick, pulses + 1);
                    break;
            }
        }

        // 1,33 % pro Sekunde plus 6,5 s Vorlauf und Pause: im Mittel alle rund 82 s, also rund 8,8 je Lauf.
        Assert.InRange(pulses / 400.0, 8.3, 9.3);
    }

    [Fact]
    public void Twitch_CrossingThreshold_TwitchesOnceAfterOmenInAnnouncedZone()
    {
        // Pendelt sich bei 65 ein: über 60, unter 80.
        var events = Giants.Run(Giants.Flat(15), _ => 5, 7, 2000).SelectMany(s => s.Events).ToList();
        var omen = Assert.Single(events.OfType<OmenStarted>());
        var twitch = Assert.Single(events.OfType<Twitch>());

        Assert.Equal(OmenKind.Twitch, omen.Omen.Kind);
        Assert.Equal(omen.Tick + 30, twitch.Tick);
        Assert.Equal(omen.Omen.ZoneKey, twitch.ZoneKey);
    }

    [Theory]
    [InlineData(50, 1)] // fällt nur auf 50: Schwelle 60 bleibt verbraucht
    [InlineData(40, 2)] // fällt unter 45: wieder scharf
    public void Twitch_RearmsOnlyAfterFallingFarEnough(double fallTo, int expected)
    {
        var def = Giants.Flat(0);
        double Noise(long t) => t is >= 1000 and < 2000 ? fallTo * 0.1 : 6.5;
        var events = Giants.Run(def, Noise, 7, 3000).SelectMany(s => s.Events);
        Assert.Equal(expected, events.OfType<Twitch>().Count());
    }

    [Fact]
    public void Twitch_ShoulderTwitchesAboutTwiceAsOftenAsChest()
    {
        var def = Giants.Brom;
        var zones = Enumerable.Range(0, 4000).Select(i => TwitchZone(def, (ulong)i)).CountBy(z => z).ToDictionary();
        Assert.InRange((double)zones["schulter"] / zones["brustkorb"], 1.8, 2.2);
        Assert.InRange((double)zones["hand"] / zones["brustkorb"], 0.9, 1.1);
    }

    private static string TwitchZone(GiantDefinition def, ulong seed)
    {
        var state = SleepState.Initial(def) with { Unrest = 61, PhaseKey = "unruhig" };
        return Giant.Advance(state, def, new GiantInput(0), seed, 0).State.Omens.Single(o => o.Kind == OmenKind.Twitch).ZoneKey!;
    }

    [Fact]
    public void Hand_EnteringTheDream_ClosesOnceAfterOmenAndOpensAgain()
    {
        // Pendelt sich bei 70 ein und bleibt im Traum.
        var steps = Giants.Run(Giants.Flat(10), _ => 6, 7, 2000);
        var events = steps.SelectMany(s => s.Events).ToList();
        var dream = Assert.Single(events.OfType<PhaseChanged>(), p => p.To == "traum");
        var omen = Assert.Single(events.OfType<OmenStarted>(), o => o.Omen.Kind == OmenKind.HandClose);
        var closed = Assert.Single(events.OfType<HandClosed>());
        var opened = Assert.Single(events.OfType<HandOpened>());

        Assert.Equal((dream.Tick, dream.Tick + 40, closed.Tick + SimTime.ToTicks(Giants.Brom.HandClose!.ClosedSeconds)), (omen.Tick, closed.Tick, opened.Tick));
        Assert.Equal("hand", steps[(int)closed.Tick].State.Hand.ClosedZone);
        Assert.Null(steps[(int)opened.Tick].State.Hand.ClosedZone);
    }

    [Theory]
    [InlineData(55, 1)] // fällt nur auf 55: noch derselbe Traum
    [InlineData(40, 2)] // fällt unter 50: neuer Traum
    public void Hand_ClosesAgainOnlyInANewDream(double fallTo, int expected)
    {
        double Noise(long t) => t is >= 1000 and < 2000 ? fallTo * 0.1 : 7;
        var events = Giants.Run(Giants.Flat(0), Noise, 7, 3000).SelectMany(s => s.Events);
        Assert.Equal(expected, events.OfType<HandClosed>().Count());
    }

    [Fact]
    public void Hand_ClosedWhenHeWakes_Opens()
    {
        var def = Giants.Dreamless;
        var state = SleepState.Initial(def) with { Unrest = 99.9, Hand = new HandState(true, "hand", 500) };
        var step = Giant.Advance(state, def, new GiantInput(20), 1, 0);
        Assert.Single(step.Events.OfType<WakeStarted>());
        Assert.Single(step.Events.OfType<HandOpened>());
        Assert.Null(step.State.Hand.ClosedZone);
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(50, 3.85)]
    public void Breath_TakesTheConfiguredSeconds(double rest, double seconds)
    {
        var def = Giants.Flat(rest) with { StartUnrest = rest };
        var steps = Giants.Run(def, _ => 0, 1, 600);
        var breaths = steps.Zip(steps.Skip(1)).Count(p => p.Second.State.Breath < p.First.State.Breath);
        Assert.InRange(breaths, 60 / seconds - 1, 60 / seconds + 1);
        Assert.InRange(steps.Count(s => s.State.IsExhaling) / 600.0, 0.4, 0.6);
    }

    [Fact]
    public void Breath_AtTheThreshold_Falters()
    {
        var def = Giants.Flat(90) with { StartUnrest = 90 };
        var steps = Giants.Run(def, _ => 0, 1, 600);
        var speeds = steps.Zip(steps.Skip(1)).Select(p => p.Second.State.Breath - p.First.State.Breath).Where(d => d > 0).ToArray();
        Assert.InRange(speeds.Max() / speeds.Min(), 6, 7.5);
    }

    [Fact]
    public void Wake_TooMuchNoise_OpensEyeThenStandsUpAndCannotBeStopped()
    {
        var steps = Giants.Run(Giants.Dreamless, t => t < 600 ? 12 : 0, 1, FullRun);
        var events = steps.SelectMany(s => s.Events).ToList();
        var wake = Assert.Single(events.OfType<WakeStarted>());
        var stood = Assert.Single(events.OfType<StoodUp>());

        Assert.Equal(wake.Tick + 120, stood.Tick);
        Assert.Equal(stood, events[^1]);
        Assert.Equal(100, steps[^1].State.Unrest);
        Assert.Equal(new WakeSequence(stood.Tick, true), steps[^1].State.Wake);
        Assert.Empty(steps[^1].State.Omens);
    }

    /// <summary>Er dreht sich höchstens einmal je Traum um, immer mit Vorzeichen. Danach liegt die andere Seite oben.</summary>
    [Fact]
    public void TurnOver_ComesAfterItsOmen_OncePerDream()
    {
        var orm = Giants.Load("orm");
        var def = orm with { Dream = orm.Dream with { ChancePerSecond = 0 }, Cycle = new Cycle(120, 70, 70), TwitchAt = [], TurnOver = orm.TurnOver! with { Chance = 1, AgainSeconds = 0 } };
        var start = SleepState.Initial(def) with { Unrest = 60, PhaseKey = "unruhig" };
        var steps = Giants.Run(def, _ => 0, 1, 3000, start);

        var events = steps.SelectMany(s => s.Events).ToArray();
        var omen = Assert.Single(events.OfType<OmenStarted>(), o => o.Omen.Kind == OmenKind.TurnOver);
        var turned = Assert.Single(events.OfType<TurnedOver>());
        Assert.Equal((omen.Tick + SimTime.ToTicks(orm.TurnOver!.OmenSeconds), true, false), (turned.Tick, turned.Turned, turned.Soft));
        Assert.True(steps[^1].State.Turn.Turned);
    }

    /// <summary>Bleibt er lange im selben Traum, dreht er sich nach der Wartezeit noch einmal.</summary>
    [Fact]
    public void TurnOver_InALongDream_HappensAgainAfterTheWait()
    {
        var orm = Giants.Load("orm");
        var def = orm with { Dream = orm.Dream with { ChancePerSecond = 0 }, Cycle = new Cycle(120, 70, 70), TwitchAt = [], TurnOver = orm.TurnOver! with { Chance = 1, AgainSeconds = 100 } };
        var steps = Giants.Run(def, _ => 0, 1, 2500, SleepState.Initial(def) with { Unrest = 70, PhaseKey = "traum" });
        var turns = steps.SelectMany(s => s.Events).OfType<TurnedOver>().ToArray();
        Assert.Equal([true, false, true], turns.Select(t => t.Turned));
        Assert.All(turns.Zip(turns.Skip(1)), t => Assert.Equal(1000, t.Second.Tick - t.First.Tick));
    }

    private static GiantDefinition Singer(double rest) => Giants.Load("ilse") with
    {
        Dream = Giants.Load("ilse").Dream with { ChancePerSecond = 0 }, Cycle = new Cycle(120, rest, rest), TwitchAt = [], Hum = new HumRule(65, 0.9, 20, 30),
    };

    [Fact]
    public void Hum_LastsItsTime_ThenPauses()
    {
        var def = Singer(20);
        var steps = Giants.Run(def, _ => 0, 1, 1500, SleepState.Initial(def));
        var events = steps.SelectMany(s => s.Events).ToArray();
        var (starts, ends) = (events.OfType<HumStarted>().ToArray(), events.OfType<HumEnded>().ToArray());
        Assert.True(starts.Length >= 2);
        Assert.Equal((starts[0].Tick + 200, false), (ends[0].Tick, ends[0].Disturbed));
        Assert.True(starts[1].Tick >= ends[0].Tick + 300);
    }

    /// <summary>Im Traum summt sie nicht, und wird es dabei zu laut, bricht das Lied ab.</summary>
    [Fact]
    public void Hum_StopsWhenItGetsLoud_AndNeverStartsInADream()
    {
        var def = Singer(75);
        var events = Giants.Run(def, _ => 0, 1, 1500, SleepState.Initial(def) with { Unrest = 50, PhaseKey = "unruhig" }).SelectMany(s => s.Events).ToArray();
        Assert.Single(events.OfType<HumStarted>());
        Assert.True(Assert.Single(events.OfType<HumEnded>()).Disturbed);
    }

    [Fact]
    public void TurnOver_WhenForced_ComesForSureAndLandsSoftly()
    {
        var orm = Giants.Load("orm");
        var def = orm with { Dream = orm.Dream with { ChancePerSecond = 0 }, Cycle = new Cycle(120, 70, 70), TwitchAt = [], TurnOver = orm.TurnOver! with { Chance = 0 } };
        var start = SleepState.Initial(def) with { Unrest = 60, PhaseKey = "unruhig", Turn = TurnState.Start with { Forced = true } };
        var turned = Assert.Single(Giants.Run(def, _ => 0, 1, 3000, start).SelectMany(s => s.Events).OfType<TurnedOver>());
        Assert.True(turned.Soft);
    }
}
