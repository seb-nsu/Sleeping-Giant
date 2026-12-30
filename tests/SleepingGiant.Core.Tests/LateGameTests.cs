using GiantCore;
using GiantCore.Motion;
using GiantCore.Sleep;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Tests;

/// <summary>Elster, Mücke und Gewitter, eigene Launen, Ilses Summen, unruhige Nächte, Nacht des Tages, Zahlen und Erfolge.</summary>
public class LateGameTests
{
    private static readonly IReadOnlyDictionary<string, GameData> All = GameData.LoadAll(RunEngineTests.Read, true);
    private static readonly GameData Data = All["brom"];
    private static readonly Workshop Shop = new(Data, All);

    private static RunEngine Calm(GameData? data = null, double rest = 10)
    {
        data ??= Data;
        return new RunEngine(data with
        {
            Balance = data.Balance with { ExhaleSpeed = 1, Dawn = data.Balance.Dawn with { RestRise = 0 }, Night = data.Balance.Night with { FromSeconds = 1e6 } },
            Giant = data.Giant with { Cycle = new Cycle(120, rest, rest), Dream = data.Giant.Dream with { ChancePerSecond = 0 }, TwitchAt = [], Hum = null },
        }, new Loadout(data.Machines.Keys.ToDictionary(k => k, _ => 2), 3, [.. data.Tools.Keys]));
    }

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

    private static double Loose(RunState s) => s.Unsecured.Values.Sum() + s.Crystals.Values.Sum() * Data.Balance.Crystals.Value;

    private static IEnumerable<Command> Drill(RunState s, string zone = "brustkorb") => s.Tick == 0 ? [new PlaceMachine(0, "bohrer", zone)] : [];

    [Fact]
    public void Magpie_Shooed_GivesBackMoreThanSheTook()
    {
        var engine = Calm();
        var start = engine.Start(1, false);
        var (with, events) = Play(engine, start with { Magpie = new Magpie("schulter", 0, 400, 0) }, 301, s => s.Tick == 300 ? [new ShooMagpie(300)] : Drill(s));
        var (without, _) = Play(engine, start, 301, s => Drill(s));
        var left = Assert.Single(events.OfType<MagpieLeft>());
        Assert.Null(with.Magpie);
        Assert.True(left.Dropped > 0 && left.Stolen == 0);
        Assert.Equal(left.Dropped, with.Unsecured["schulter"], 6);
        // Sie nimmt ein Drittel und lässt fast das Doppelte fallen: Verscheuchen lohnt sich.
        var rule = Data.Balance.Night.Magpie!;
        Assert.Equal(1 + rule.Share * (rule.Return - 1), Loose(with) / Loose(without), 1);
    }

    [Fact]
    public void Magpie_LeftAlone_FliesAwayWithEverything()
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false) with { Magpie = new Magpie("schulter", 0, 200, 0) }, 260, s => Drill(s));
        var left = Assert.Single(events.OfType<MagpieLeft>());
        Assert.Equal((0, 0), (left.Dropped, state.Unsecured["schulter"]));
        Assert.True(left.Stolen > 0);
        Assert.Equal(left.Stolen, state.Dropped, 6);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Midge_BitesUnlessShooed_ThenTheZoneTwitches(bool shooed)
    {
        var engine = Calm();
        var (state, events) = Play(engine, engine.Start(1, false) with { Midge = new Midge("schulter", 20, 140) }, 200, s => shooed && s.Tick == 100 ? [new ShooMidge(100)] : []);
        Assert.Equal(!shooed, Assert.Single(events.OfType<MidgeLeft>()).Bit);
        Assert.Null(state.Midge);
        var twitches = events.OfType<GiantDid>().Select(e => e.Event).OfType<Twitch>().ToArray();
        Assert.Equal(shooed ? 0 : 1, twitches.Length);
        Assert.All(twitches, t => Assert.Equal((140 + SimTime.ToTicks(Data.Giant.Twitch.OmenSeconds), "schulter"), (t.Tick, t.ZoneKey)));
    }

    [Fact]
    public void ShooingNobody_IsRejected()
    {
        var engine = Calm();
        var (_, events) = Play(engine, engine.Start(1, false), 1, _ => [new ShooMagpie(0), new ShooMidge(0)]);
        Assert.Equal(2, events.OfType<CommandRejected>().Count());
    }

    [Fact]
    public void Storm_ThunderStartlesHim_ThenRainCoversTheNoise()
    {
        var engine = Calm();
        var rule = Data.Balance.Night.Storm!;
        var start = engine.Start(1, false);
        var storm = new Storm(60, 60 + SimTime.ToTicks(rule.RainSeconds));
        double At(long ticks, bool stormy, bool drill) => Play(engine, stormy ? start with { Storm = storm } : start, ticks, s => drill ? Drill(s) : []).State.Giant.Unrest;
        Assert.InRange(At(72, true, false) - At(72, false, false), rule.Unrest * 0.8, rule.Unrest);

        // Im Regen ist derselbe Bohrer leiser. Der Unterschied durch den Donner ist herausgerechnet.
        var dry = At(270, false, true) - At(270, false, false);
        var wet = At(270, true, true) - At(270, true, false);
        Assert.InRange(wet / dry, rule.Noise, 0.85);
        var (after, events) = Play(engine, start with { Storm = storm }, 300);
        Assert.False(after.Rains);
        Assert.Equal((1, 1), (events.OfType<Thundered>().Count(), events.OfType<StormPassed>().Count()));
    }

    [Fact]
    public void Night_BringsAllSixEvents_InTheDemoOnlyThree()
    {
        static HashSet<string> Seen(GameData data) => [.. Enumerable.Range(0, 12).SelectMany(seed =>
        {
            var engine = new RunEngine(data, new Loadout(new Dictionary<string, int>(), 1, []));
            return Play(engine, engine.Start((ulong)seed, false), 7300).Events.Where(e => e is OwlCame or StarFell or SleepTalk or MagpieCame or MidgeCame or StormCame).Select(e => e.GetType().Name);
        })];
        Assert.Equal(6, Seen(Data).Count);
        Assert.Equal(3, Seen(RunEngineTests.Data).Count);
    }

    [Fact]
    public void Retreat_SendsEveryGuestAway_AndTheMagpieLeavesHerLoot()
    {
        var engine = Calm();
        var start = engine.Start(1, false) with { Magpie = new Magpie("schulter", 0, 900, 50), Midge = new Midge("schulter", 0, 900), Storm = new Storm(800, 900) };
        var (state, events) = Play(engine, start, 3, s => s.Tick == 0 ? [new Retreat(0)] : []);
        Assert.Equal((null, null, null), (state.Magpie, state.Midge, state.Storm));
        Assert.True(Assert.Single(events.OfType<MagpieLeft>()).Dropped > 0);
        Assert.False(Assert.Single(events.OfType<MidgeLeft>()).Bit);
    }

    [Fact]
    public void Retreat_CartsAreFaster()
    {
        long Home(double haste)
        {
            var engine = Calm(Data with { Balance = Data.Balance with { Retreat = Data.Balance.Retreat with { Haste = haste } } });
            var start = engine.Start(1, false);
            start = start with { Unsecured = new Dictionary<string, double>(start.Unsecured) { ["schulter"] = 500 } };
            return Play(engine, start, 300, s => s.Tick == 0 ? [new Retreat(0), new SendCart(0, 1, "schulter")] : []).Events.OfType<GoldSecured>().First().Tick;
        }

        // Beladen dauert in beiden Fällen gleich lang, nur die Fahrt ist doppelt so schnell.
        Assert.InRange(Home(1) / (double)Home(2), 1.5, 2.05);
        Assert.True(Data.Balance.Retreat.Haste > 1);
    }

    [Fact]
    public void Wedge_HoldsAsOftenAsItsDataSays()
    {
        var data = Data.WithZones(["brustkorb", "schulter", "hand"]);
        var engine = Calm(data);
        var (state, breaks) = (engine.Start(1, false), 0);
        (state, _) = Play(engine, state, 1, _ => [new PlaceMachine(0, "klemmkeil", "hand")]);
        for (var grip = 1; grip <= data.Machines["klemmkeil"].Holds; grip++)
        {
            Assert.True(state.Machines[0].On);
            var due = new Omen(OmenKind.HandClose, state.Tick, "hand");
            (state, var events) = Play(engine, state with { Giant = state.Giant with { Omens = [due] } }, 260);
            breaks += events.OfType<WedgeBroke>().Count();
            Assert.Equal(grip, state.Machines[0].Held);
        }

        Assert.Equal((1, false), (breaks, state.Machines[0].On));
    }

    [Fact]
    public void Humming_LoosensMoreGold()
    {
        var engine = Calm(All["ilse"]);
        var start = engine.Start(1, false);
        double Mined(HumState hum) => Loose(Play(engine, start with { Giant = start.Giant with { Hum = hum } }, 100, s => Drill(s)).State);
        // Ohne Regel läuft das Lied hier einfach weiter, es zählt nur der Ertrag.
        Assert.Equal(All["ilse"].HumYield, Mined(new HumState(5000, 0)) / Mined(HumState.Silent), 2);
        Assert.Equal(1, Data.HumYield);
    }

    [Fact]
    public void Moods_EveryGiantHasSharedOnesAndOneOfItsOwn()
    {
        Assert.All(All.Values, g => Assert.Equal(6, g.Moods.Count));
        Assert.Equal(["kitzlig", "singlaune", "waelzt_sich"], All.Values.Select(g => g.Moods[^1].Key));
        Assert.Equal(3, RunEngineTests.Data.Moods.Count);
    }

    [Fact]
    public void Moods_ChangeExactlyTheirValues()
    {
        GameData Mooded(string giant, string mood) => All[giant].With(All[giant].Moods.Single(m => m.Key == mood));
        var early = Mooded("brom", "fruehwach").Balance;
        Assert.Equal((Data.Balance.Dawn.FromSeconds - 120, Data.Balance.Crystals.RampSeconds * 0.5), (early.Dawn.FromSeconds, early.Crystals.RampSeconds));
        var tense = Mooded("brom", "verspannt");
        Assert.Equal(Data.Giant.Pull * 0.7, tense.Giant.Pull, 9);
        Assert.Equal(Data.PhaseYield["traum"] * 1.15, tense.PhaseYield["traum"], 9);
        var ticklish = Mooded("brom", "kitzlig");
        Assert.Equal((Data.Giant.Twitch.RearmBelow * 0.4, Data.Balance.Vein.Yield * 1.6), (ticklish.Giant.Twitch.RearmBelow, ticklish.Balance.Vein.Yield));
        Assert.Equal(All["ilse"].Giant.Hum!.ChancePerSecond * 4, Mooded("ilse", "singlaune").Giant.Hum!.ChancePerSecond, 9);
        Assert.True(Mooded("orm", "waelzt_sich").Giant.TurnOver!.AgainSeconds < All["orm"].Giant.TurnOver!.AgainSeconds);
    }

    [Fact]
    public void Mood_OfAnotherGiant_BecomesTheOwnOne()
    {
        var profile = Shop.NewProfile() with { Giants = ["ilse"], Mood = "kitzlig" };
        Assert.Equal("kitzlig", Shop.MoodTonight(profile)!.Key);
        Assert.Equal("singlaune", Shop.MoodTonight(Workshop.Visit(profile, "ilse"))!.Key);
        Assert.Equal("vollmond", Shop.MoodTonight(Workshop.Visit(profile with { Mood = "vollmond" }, "ilse"))!.Key);
        Assert.Null(Shop.MoodTonight(profile with { Mood = "gibt_es_nicht" }));
    }

    private static Profile Winner => Shop.NewProfile() with { Gold = 1e7, Won = true, Horn = true, Giants = ["ilse", "orm"], Runs = 30 };

    private static RunResult Night(double secured, EndReason reason = EndReason.Retreat, int hearts = 0) => new(reason, 600, secured, 0, Hearts: hearts);

    [Fact]
    public void Restless_OpensAfterTheHorn_OneLevelAfterTheOther()
    {
        var levels = Data.Balance.Restless;
        Assert.Equal(Offer.Locked, Shop.Check(Winner with { Won = false }, levels[0].Key));
        var first = Shop.Buy(Winner, levels[0].Key);
        Assert.Equal((1, 1, 1e7 - levels[0].Cost), (first.Restless, first.Level, first.Gold));
        Assert.Equal((Offer.Owned, Offer.Locked), (Shop.Check(first, levels[0].Key), Shop.Check(first, levels[1].Key)));

        Assert.Equal(0, Shop.AfterNight(first, Night(levels[0].Goal - 1), 1).Trophies);
        Assert.Equal(0, Shop.AfterNight(first, Night(levels[0].Goal, EndReason.Horn), 1).Trophies);
        var done = Shop.AfterNight(first, Night(levels[0].Goal), 1);
        Assert.Equal((1, Offer.Available), (done.Trophies, Shop.Check(done, levels[1].Key)));
        Assert.Equal(1, Shop.AfterNight(Workshop.Choose(done, 0), Night(1e6), 1).Trophies);
        Assert.Throws<InvalidOperationException>(() => Workshop.Choose(done, 2));
        Assert.Empty(RunEngineTests.Data.Balance.Restless);
    }

    [Fact]
    public void Restless_IsLouderAndWorthMore_OnlyWhileChosen()
    {
        var level = Data.Balance.Restless[1];
        var profile = Winner with { Restless = 2, Level = 2 };
        var (loud, calm) = (Shop.Prepare(profile).Data, Shop.Prepare(profile with { Level = 0 }).Data);
        Assert.Equal(calm.Giant.Zones[0].Noise * level.Noise, loud.Giant.Zones[0].Noise, 9);
        Assert.Equal(calm.PhaseYield["traum"] * level.Yield, loud.PhaseYield["traum"], 9);
        Assert.Equal(calm.Cart.Capacity * level.Yield, loud.Cart.Capacity, 9);
        Assert.Equal(calm.Machines["seilbahn"].Haul * level.Yield, loud.Machines["seilbahn"].Haul, 9);
    }

    [Fact]
    public void GoldenGear_NeedsTheHorn_AndChangesNothing()
    {
        Assert.Equal(Offer.Locked, Shop.Check(Winner with { Horn = false }, "goldene_wagen"));
        var bought = Shop.Buy(Winner, "goldene_wagen");
        Assert.Contains("goldene_wagen", bought.Upgrades);
        Assert.Same(Data, Data.With(Data.Upgrades["goldene_wagen"]));
    }

    [Fact]
    public void Daily_IsTheSameForEveryoneOnADay_AndPlayable()
    {
        var days = Enumerable.Range(1, 28).Select(d => $"2027-01-{d:00}").ToArray();
        Assert.All(days, d => Assert.Equal(DailyKit.For(All, d), DailyKit.For(All, d)));
        var nights = days.Select(d => DailyKit.For(All, d)).ToArray();
        Assert.Equal(28, nights.Select(n => n.Seed).Distinct().Count());
        Assert.Equal(3, nights.Select(n => n.Giant).Distinct().Count());
        Assert.Equal(Data.Balance.Daily.Count, nights.Select(n => n.Machines).Distinct().Count());
        Assert.All(nights, n =>
        {
            var engine = Shop.Prepare(n.Profile(Data));
            Assert.Equal(n.Giant, engine.Data.Giant.Key);
            Assert.Equal(n.Mood, Shop.MoodTonight(n.Profile(Data))!.Key);
        });
    }

    [Fact]
    public void Leaderboard_ForgetsOldDays_ButNotGoldOrChallenges()
    {
        var fixedNight = Data.Balance.Challenges[0];
        var (board, _) = Leaderboard.Empty.Enter(fixedNight, new Score(1, "2027-01-01"));
        var days = Enumerable.Range(0, 40).Select(i => new DateOnly(2027, 1, 1).AddDays(i).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        foreach (var day in days)
        {
            (board, _) = board.Enter(DailyKit.For(All, day), new Score(day == days[0] ? 1e6 : 1, day));
        }

        Assert.Equal(Leaderboard.DaysKept + 1, board.Scores.Count);
        Assert.False(board.Scores.ContainsKey(DailyKit.Prefix + days[0]));
        Assert.True(board.Scores.ContainsKey(DailyKit.Prefix + days[^1]) && board.Scores.ContainsKey(fixedNight.Key));
        Assert.Equal([DailyKit.Prefix + days[0]], Leaderboard.Load(board.Save()).Golds);
    }

    [Fact]
    public void Stats_AddUpOverTheNights_AndSurviveSaving()
    {
        var tally = new RunEvent[] { new OwlLeft(1, "bein"), new StarFell(1, "bein", 2), new MagpieLeft(1, "bein", 5, 0), new MagpieLeft(1, "bein", 0, 5), new MidgeLeft(1, "bein", true), new Thundered(1), new GiantDid(1, new Twitch(1, "bein")) }
            .Aggregate(new NightTally(), (t, e) => t.With(e));
        Assert.Equal(new NightTally(Twitches: 1, Owls: 1, Stars: 1, Magpies: 1, Storms: 1), tally);
        var profile = Shop.AfterNight(Shop.AfterNight(Shop.NewProfile(), Night(500, EndReason.Woke, 1), 1, tally), Night(300), 2);
        var stats = Profile.Load(profile.Save()).Stats!;
        Assert.Equal((800, 1, 1, 1, 1200, 300), (stats.Gold, stats.Hearts, stats.Woke, stats.Retreats, stats.Seconds, stats.Quiet));
        Assert.Equal((1, 1), (stats.Owls, stats.Twitches));
    }

    [Fact]
    public void Achievements_AreAllReachable_AndNoneIsGiven()
    {
        Assert.DoesNotContain(Achievement.All, a => a.Earned(Shop.NewProfile(), Leaderboard.Empty));
        var stats = new Stats(Hearts: 1, Woke: 1, Retreats: 5, Quiet: 5000, Owls: 10, Stars: 5, Magpies: 5, Hums: 10);
        var done = Winner with { Best = 100_000, Climbed = true, Trophies = 5, Stats = stats };
        Assert.All(Achievement.All, a => Assert.True(a.Earned(done, Leaderboard.Empty with { Golds = ["x"] }), a.Key));
        Assert.Equal(Achievement.All.Count, Achievement.All.Select(a => a.Key).Distinct().Count());
        Assert.False(Achievement.All.Single(a => a.Key == "aufgeweckt").Earned(Shop.AfterNight(Shop.NewProfile(), Night(5), 1), Leaderboard.Empty));
    }

    [Theory]
    [InlineData("\"return\": 1.8", "\"return\": 0.5")]
    [InlineData("\"rainSeconds\": 22", "\"rainSeconds\": 0")]
    [InlineData("\"key\": \"unruhe_2\", \"cost\": 350000", "\"key\": \"unruhe_2\", \"cost\": 3")]
    [InlineData("\"dawnSeconds\": -120", "\"dawnSeconds\": -900")]
    [InlineData("\"holds\": 3", "\"holds\": 0")]
    [InlineData("\"requires\": \"horn\"", "\"requires\": \"harfe\"")]
    [InlineData("{ \"hacke\": 3, \"bohrer\": 3 }", "{ \"hacke\": 300, \"bohrer\": 3 }")]
    public void GameData_BrokenLateRules_Throw(string find, string replace)
    {
        Assert.Contains(find, RunEngineTests.Read(GameData.FullData));
        Assert.Throws<InvalidDataException>(() => GameData.Load(f => RunEngineTests.Read(f).Replace(find, replace), "brom", true));
    }
}
