using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Tests;

public class WorkshopTests
{
    private static readonly GameData Data = RunEngineTests.Data;
    private static readonly Workshop Shop = new(Data);
    private static readonly Profile Rich = Shop.NewProfile() with { Gold = 100000 };

    [Fact]
    public void Rope_EndsTheDemoOnceAndChangesNoRules()
    {
        var cost = Data.Balance.Finale.Cost;
        var before = Shop.NewProfile() with { Gold = cost };
        var climbed = Shop.Buy(before, "kletterseil");
        Assert.True(climbed.Climbed);
        Assert.Equal((0.0, Offer.Owned), (climbed.Gold, Shop.Check(climbed, "kletterseil")));
        Assert.Equal(Offer.TooExpensive, Shop.Check(before with { Gold = cost - 1 }, "kletterseil"));
        Assert.True(Profile.Load(climbed.Save()).Climbed);
        Assert.Equal(Shop.Prepare(before).Loadout, Shop.Prepare(climbed).Loadout);
    }

    /// <summary>Spielstände von vor dem Kletterseil kennen das Feld nicht.</summary>
    [Fact]
    public void SaveWithoutRope_StillLoads()
    {
        var old = System.Text.Json.Nodes.JsonNode.Parse(Shop.NewProfile().Save())!.AsObject();
        Assert.True(old.Remove("climbed"));
        Assert.False(Profile.Load(old.ToJsonString()).Climbed);
    }

    [Fact]
    public void NewProfile_StartsWithStartStockAndNoGold()
    {
        var profile = Shop.NewProfile();
        Assert.Equal((0, 1, 1), (profile.Gold, profile.Machines["bohrer"], profile.Carts));
        Assert.Equal(Offer.TooExpensive, Shop.Check(profile, "bohrer"));
        Assert.Throws<InvalidOperationException>(() => Shop.Buy(profile, "bohrer"));
    }

    [Fact]
    public void Buy_Machine_CostsGoldGetsPricierAndIsInTheNextRun()
    {
        var profile = Shop.Buy(Rich, "bohrer");
        Assert.Equal((99950, 2), (profile.Gold, profile.Machines["bohrer"]));
        Assert.Equal(120, Shop.Price(profile, "bohrer"));
        Assert.Equal(1, Rich.Machines["bohrer"]);

        profile = Shop.Buy(profile, "wagen");
        var engine = Shop.Prepare(profile);
        var state = engine.Start(1, false);
        Assert.Equal((2, 2), (engine.Remaining(state, "bohrer"), state.Carts.Count));
    }

    [Fact]
    public void Buy_UntilTheLimit_ThenNoMore()
    {
        var profile = Rich;
        while (Shop.Check(profile, "hacke") == Offer.Available)
        {
            profile = Shop.Buy(profile, "hacke");
        }

        Assert.Equal((8, Offer.Owned), (profile.Machines["hacke"], Shop.Check(profile, "hacke")));
    }

    [Fact]
    public void Buy_Zone_OpensItInTheNextRun()
    {
        Assert.DoesNotContain("hand", Shop.Prepare(Rich).Start(1, false).Unsecured.Keys);
        var profile = Shop.Buy(Rich, "hand");
        Assert.Equal((98500, Offer.Owned), (profile.Gold, Shop.Check(profile, "hand")));
        Assert.Equal(["brustkorb", "schulter", "hand"], Shop.Prepare(profile).Start(1, false).Unsecured.Keys);
    }

    [Fact]
    public void Profile_FromVersionOne_LoadsWithoutLosingAnything()
    {
        const string old = """
            { "version": 1, "gold": 321.5, "runs": 4, "best": 900, "machines": { "hacke": 3, "bohrer": 2 }, "carts": 2,
              "tools": ["glocke"], "upgrades": ["bohrkopf"] }
            """;
        var profile = Profile.Load(old);
        Assert.Equal((Profile.CurrentVersion, 321.5, 4, 900, 2), (profile.Version, profile.Gold, profile.Runs, profile.Best, profile.Carts));
        Assert.Equal((3, "glocke", "bohrkopf"), (profile.Machines["hacke"], profile.Tools[0], profile.Upgrades[0]));
        Assert.Empty(profile.Zones);
        Assert.Empty(profile.Hints);
        Assert.Null(profile.LastNight);
        Assert.Null(profile.Mood);
    }

    [Fact]
    public void Mood_StartsWithTheThirdNightAndNeverRepeats()
    {
        var profile = Shop.NewProfile();
        var seen = new List<string?>();
        for (var night = 1; night <= 30; night++)
        {
            seen.Add(profile.Mood);
            profile = Shop.AfterNight(profile, new RunResult(EndReason.Morning, 100, 1, 0), (ulong)night);
        }

        Assert.Equal([null, null], seen.Take(2));
        Assert.Equal(Data.Moods.Select(m => m.Key).Order(), seen.Skip(2).Distinct().Order());
        Assert.All(seen.Skip(2).Zip(seen.Skip(3)), p => Assert.NotEqual(p.First, p.Second));
        Assert.Equal(profile.Mood, Profile.Load(profile.Save()).Mood);
    }

    [Fact]
    public void Prepare_Mood_ChangesTheGiantForThatNightOnly()
    {
        var moon = Shop.Prepare(Rich with { Mood = "vollmond" }).Data;
        Assert.Equal((Data.Giant.Dream.ChancePerSecond * 2.5, 0.35), (moon.Giant.Dream.ChancePerSecond, Math.Round(moon.PhaseCrystals["traum"], 6)));
        Assert.True(Shop.Prepare(Rich with { Mood = "erkaeltet" }).Data.Giant.Breath.AlwaysHolds);
        Assert.Equal(270, Shop.Prepare(Rich with { Mood = "satt" }).Data.Giant.Cycle.Seconds);
        Assert.Equal(180, Shop.Prepare(Rich with { Mood = "gibtsnicht" }).Data.Giant.Cycle.Seconds);
    }

    [Fact]
    public void LastNight_IsSavedAndRepeatedWithEverythingRunning()
    {
        var engine = Shop.Prepare(Rich with { Machines = new Dictionary<string, int> { ["bohrer"] = 2, ["hacke"] = 1 }, Carts = 2 });
        var night = engine.Step(engine.Start(1, false),
        [
            new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "bohrer", "schulter"), new SetDrill(0, 2, false), new SendCart(0, 1, "schulter"),
        ]).State;
        var loaded = Profile.Load((Rich with { LastNight = Layout.From(night), Hints = ["start"] }).Save());
        Assert.Equal(["start"], loaded.Hints);

        var next = engine.Start(2, false);
        var step = engine.Step(next, loaded.LastNight!.Repeat(next).ToArray());
        Assert.DoesNotContain(step.Events, e => e is CommandRejected);
        Assert.Equal([("bohrer", "brustkorb", true), ("bohrer", "schulter", true)], step.State.Machines.Select(m => (m.Key, m.ZoneKey, m.On)));
        Assert.Equal(["schulter", null], step.State.Carts.Select(c => c.ZoneKey));
        Assert.Null(Layout.From(next));
    }

    [Fact]
    public void Upgrades_NeedTheirPredecessorAndAreBoughtOnce()
    {
        Assert.Equal(Offer.Locked, Shop.Check(Rich, "oel"));
        var profile = Shop.Buy(Rich, "bohrkopf");
        Assert.Equal((Offer.Owned, Offer.Available), (Shop.Check(profile, "bohrkopf"), Shop.Check(profile, "oel")));
    }

    [Fact]
    public void Prepare_AllUpgrades_ChangesExactlyTheirValues()
    {
        var engine = Shop.Prepare(Rich with { Upgrades = Data.Upgrades.Keys.ToArray(), Tools = ["spieluhr"] });
        var d = engine.Data;
        Assert.Equal((5, 1.02), (d.Machines["bohrer"].Yield, Math.Round(d.Machines["bohrer"].Noise, 6)));
        Assert.Equal((34, 0.15, 6.8), (d.Cart.Capacity, d.Cart.Noise, Math.Round(d.CartSeconds["brustkorb"], 6)));
        Assert.Equal((2, 0.35), (d.Balance.HandYield, Math.Round(d.Balance.TwitchLoss, 6)));
        Assert.Equal((5, 3), (d.Giant.Twitch.OmenSeconds, d.Giant.Dream.OmenSeconds));
        Assert.Equal((2, 0), (engine.UsesLeft(engine.Start(1, false), "spieluhr"), engine.UsesLeft(engine.Start(1, false), "glocke")));
        Assert.Equal((4, 0.5), (Data.Machines["bohrer"].Yield, Data.Balance.TwitchLoss));
    }

    [Fact]
    public void Profile_SaveAndLoad_KeepsEverything()
    {
        var profile = Shop.Buy(Shop.Buy(Rich, "glocke"), "bohrkopf").WithResult(new RunResult(EndReason.Woke, 100, 432.5, 10));
        var loaded = Profile.Load(profile.Save());
        Assert.Equal(profile.Save(), loaded.Save());
        Assert.Equal((1, 432.5), (loaded.Runs, loaded.Best));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("kaputt")]
    public void Profile_Damaged_ThrowsInsteadOfStartingOver(string json) =>
        Assert.Throws<InvalidDataException>(() => Profile.Load(json));

    [Fact]
    public void Profile_FromNewerVersion_Throws() =>
        Assert.Throws<InvalidDataException>(() => Profile.Load((Rich with { Version = Profile.CurrentVersion + 1 }).Save()));

    [Theory]
    [InlineData("yield.bohrer", "yield.laser")]
    [InlineData("\"requires\": \"bohrkopf\"", "\"requires\": \"gibtsnicht\"")]
    public void GameData_BrokenUpgrade_Throws(string find, string replace) => Assert.Throws<InvalidDataException>(() =>
        GameData.Load(name => name == "upgrades.json" ? RunEngineTests.Read(name).Replace(find, replace) : RunEngineTests.Read(name), "brom"));
}
