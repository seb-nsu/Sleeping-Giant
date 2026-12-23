using System.Text.Json;
using System.Text.Json.Nodes;
using GiantCore.Noise;
using GiantCore.Random;
using GiantCore.Sleep;

namespace GiantCore.Tests;

public class DefinitionTests
{
    [Theory]
    [InlineData(0, "tief")]
    [InlineData(39.99, "tief")]
    [InlineData(40, "unruhig")]
    [InlineData(64.99, "unruhig")]
    [InlineData(65, "traum")]
    [InlineData(84.99, "traum")]
    [InlineData(85, "schwelle")]
    [InlineData(100, "schwelle")]
    public void PhaseAt_Boundary_BelongsToUpperPhase(double unrest, string expected) =>
        Assert.Equal(expected, Phase.At(Giants.Brom.Phases, unrest).Key);

    [Theory]
    [InlineData(0, 10)]
    [InlineData(450, 30)]
    [InlineData(900, 50)]
    [InlineData(1800, 10)]
    public void Cycle_Brom_SwingsBetween10And50In180Seconds(long tick, double expected) =>
        Assert.Equal(expected, Giants.Brom.Cycle.RestAt(tick), 9);

    [Fact]
    public void ZoneAmplifier_SeveralSources_AddsEachWithItsZoneFactor()
    {
        NoiseSource[] sources = [new("hand", 1.0), new("hand", 0.5), new("brustkorb", 2.0)];
        Assert.Equal(1.5 * 0.8 + 2.0 * 0.667, ZoneAmplifier.Total(Giants.Brom, sources), 9);
        Assert.Throws<ArgumentException>(() => ZoneAmplifier.Total(Giants.Brom, [new NoiseSource("ohr", 1)]));
    }

    [Theory]
    [InlineData("pull", "0")]
    [InlineData("startUnrest", "100")]
    [InlineData("cycle", """{"seconds":0,"low":10,"high":50}""")]
    [InlineData("dream", """{"chancePerSecond":0.02,"min":9,"max":5,"omenSeconds":1,"restSeconds":5}""")]
    [InlineData("phases", """[{"key":"a","from":0},{"key":"b","from":50},{"key":"c","from":40}]""")]
    [InlineData("twitchAt", "[120]")]
    [InlineData("breath", """{"calmSeconds":0,"wildSeconds":1,"holdChance":0,"holdFactor":1}""")]
    [InlineData("handClose", """{"zoneKey":"ohr","from":65,"rearmBelow":15,"omenSeconds":4,"closedSeconds":20}""")]
    [InlineData("zones", """[{"key":"a","noise":1,"twitchWeight":1},{"key":"a","noise":1,"twitchWeight":1}]""")]
    public void Parse_SenselessValue_Throws(string field, string value)
    {
        var json = JsonNode.Parse(Giants.BromJson)!;
        json[field] = JsonNode.Parse(value);
        Assert.Throws<InvalidDataException>(() => GiantDefinition.Parse(json.ToJsonString()));
    }

    [Theory]
    [InlineData("wake")]
    [InlineData("pull")]
    public void Parse_MissingField_Throws(string field)
    {
        var json = JsonNode.Parse(Giants.BromJson)!.AsObject();
        json.Remove(field);
        Assert.Throws<JsonException>(() => GiantDefinition.Parse(json.ToJsonString()));
    }

    /// <summary>Werte unabhängig in Python nachgerechnet. Schlägt der Test an, würden sich alle alten Läufe ändern.</summary>
    [Theory]
    [InlineData(0UL, 0L, "", 0x7DC2C42B173EBF65UL)]
    [InlineData(42UL, 1234L, "dream.start", 0x7B1681A332D602D1UL)]
    [InlineData(ulong.MaxValue, -1L, "twitch.zone.0", 0xB73BE586D40D4408UL)]
    public void StableHash_KnownInputs_StaysTheSameForever(ulong seed, long tick, string purpose, ulong expected) =>
        Assert.Equal(expected, StableHash.Hash(seed, tick, purpose));

    [Fact]
    public void StableHash_Unit_IsEvenlySpreadAndIndependentPerPurpose()
    {
        var a = Enumerable.Range(0, 20000).Select(t => StableHash.Unit(1, t, "a")).ToArray();
        var b = Enumerable.Range(0, 20000).Select(t => StableHash.Unit(1, t, "b")).ToArray();
        Assert.All(a, x => Assert.InRange(x, 0, 0.9999999999999999));
        Assert.All(a.CountBy(x => (int)(x * 10)), g => Assert.InRange(g.Value, 1800, 2200));
        Assert.InRange(a.Zip(b, (x, y) => (x - 0.5) * (y - 0.5)).Average() * 12, -0.03, 0.03);
    }
}
