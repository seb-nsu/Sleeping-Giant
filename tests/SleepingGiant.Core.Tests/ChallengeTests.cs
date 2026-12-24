using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Tests;

/// <summary>Herausforderungen: feste Nächte, Medaillen und Bestenliste.</summary>
public class ChallengeTests
{
    private static readonly IReadOnlyDictionary<string, GameData> All = GameData.LoadAll(RunEngineTests.Read, true);
    private static readonly GameData Data = All["brom"];
    private static readonly Workshop Shop = new(Data, All);

    public static TheoryData<string> Keys => [.. Data.Balance.Challenges.Select(c => c.Key)];

    private static Challenge Get(string key) => Data.Balance.Challenges.Single(c => c.Key == key);

    private static RunResult Result(double secured, double? flight = null, bool won = false) => new(EndReason.Retreat, 600, secured, 0, FlightSeconds: flight, Won: won);

    [Fact]
    public void Demo_HasNone() => Assert.Empty(RunEngineTests.Data.Balance.Challenges);

    [Theory]
    [MemberData(nameof(Keys))]
    public void Night_IsAlwaysTheSame_WithTheGivenGear(string key)
    {
        var challenge = Get(key);
        var engine = Shop.Prepare(challenge.Profile(Data));
        Assert.Equal(challenge.Giant, engine.Data.Giant.Key);
        Assert.Equal(challenge.Timed, engine.CanBlow(engine.Start(challenge.Seed, false)));
        Assert.Equal(challenge.Everything ? Data.Balance.Limits.Carts : challenge.Carts, engine.Loadout.Carts);
        Assert.Equal(Play(), Play());

        (double, double, long) Play()
        {
            var state = engine.Start(challenge.Seed, false);
            for (var i = 0; i < 3000; i++)
            {
                state = engine.Step(state, i == 0 ? [.. engine.Loadout.Machines.Keys.Where(m => !Data.Machines[m].Wedge).Select(m => new PlaceMachine(0, m, "brustkorb")), new SendCart(0, state.Carts[0].Id, "brustkorb")] : []).State;
            }

            return (state.Secured, state.Giant.Unrest, state.Tick);
        }
    }

    [Fact]
    public void Everything_OpensAllZones_AndBringsAllUpgrades()
    {
        var profile = Get("alles_dabei").Profile(Data);
        Assert.Equal(Data.Upgrades.Count, profile.Upgrades.Count);
        Assert.Contains("augen", Shop.OpenZones(profile));
    }

    [Fact]
    public void Medals_ForGoldAndForTime()
    {
        var gold = Get("kleine_truppe");
        Assert.Equal([Medal.Gold, Medal.Gold, Medal.Silver, Medal.Bronze, Medal.None],
            new[] { gold.Medals[0] + 1, gold.Medals[0], gold.Medals[1], gold.Medals[2], gold.Medals[2] - 1 }.Select(gold.MedalFor));
        var time = Get("schnelle_flucht");
        Assert.Equal([Medal.Gold, Medal.Silver, Medal.None], new[] { time.Medals[0], time.Medals[0] + 0.1, time.Medals[2] + 0.1 }.Select(time.MedalFor));
    }

    [Fact]
    public void Score_CountsGold_OrOnlyAWonFlight()
    {
        Assert.Equal(1234, Get("kleine_truppe").Score(Result(1234.9)));
        Assert.Null(Get("kleine_truppe").Score(Result(0.5)));
        Assert.Equal(44.4, Get("schnelle_flucht").Score(Result(99999, 44.4, true)));
        Assert.Null(Get("schnelle_flucht").Score(Result(99999, 44.4)));
    }

    [Fact]
    public void Leaderboard_KeepsTheBestFive_OlderFirstWhenEqual()
    {
        var challenge = Get("kleine_truppe");
        var board = Leaderboard.Empty;
        foreach (var value in new double[] { 300, 100, 500, 200, 400 })
        {
            (board, _) = board.Enter(challenge, new Score(value, "2026-12-24"));
        }

        Assert.Equal([500, 400, 300, 200, 100], board.For(challenge).Select(s => s.Value));
        Assert.Null(board.Enter(challenge, new Score(100, "2026-12-25")).Place); // Gleichstand mit dem letzten reicht nicht.
        (board, var place) = board.Enter(challenge, new Score(400, "2026-12-25"));
        Assert.Equal(3, place);
        Assert.Equal(["2026-12-24", "2026-12-24", "2026-12-25"], board.For(challenge).Take(3).Select(s => s.Day));
        Assert.Equal(Leaderboard.Places, board.For(challenge).Count);
        Assert.Empty(board.For(Get("alles_dabei")));
        Assert.Equal(board.For(challenge), Leaderboard.Load(board.Save()).For(challenge));
    }

    [Fact]
    public void Leaderboard_PutsTheFastestFlightFirst()
    {
        var challenge = Get("schnelle_flucht");
        var (board, _) = Leaderboard.Empty.Enter(challenge, new Score(50, "2026-12-24"));
        Assert.Equal(1, board.Enter(challenge, new Score(45, "2026-12-24")).Place);
        Assert.Equal(2, board.Enter(challenge, new Score(55, "2026-12-24")).Place);
    }

    [Theory]
    [InlineData("kaputt")]
    [InlineData("{\"version\":9,\"scores\":{}}")]
    [InlineData("{}")]
    public void Leaderboard_RejectsDamagedFiles(string json) => Assert.Throws<InvalidDataException>(() => Leaderboard.Load(json));
}
