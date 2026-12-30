using System.Text.Json;
using GiantCore.Motion;
using GiantCore.Noise;
using GiantCore.Sleep;
using GiantCore.Wake;

namespace GiantCore;

/// <summary>
/// Ein Riese aus game/data/giants/*.json. Felder, die nur das Spiel betreffen (Ertrag, Wagenzeiten),
/// überliest GiantCore absichtlich.
/// </summary>
public sealed record GiantDefinition(
    int Id,
    string Key,
    double StartUnrest,
    Cycle Cycle,
    double Pull,
    DreamRule Dream,
    IReadOnlyList<Phase> Phases,
    IReadOnlyList<double> TwitchAt,
    TwitchRule Twitch,
    WakeRule Wake,
    BreathRule Breath,
    HandCloseRule? HandClose,
    IReadOnlyList<Zone> Zones,
    TurnRule? TurnOver = null,
    HumRule? Hum = null)
{
    /// <summary>Zonen, die man erreicht, wenn der Riese so liegt.</summary>
    public IEnumerable<Zone> Reachable(bool turned) => Zones.Where(z => !z.IsHidden(turned));

    /// <summary>Die Zone, die nach dem Umdrehen oben liegt.</summary>
    public string OnTop(bool turned) => (Reachable(turned).FirstOrDefault(z => z.Side is not null) ?? Reachable(turned).First()).Key;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Liest und prüft einen Riesen. Fehlende Felder und unsinnige Werte sind ein Fehler, kein stiller Standard.</summary>
    /// <exception cref="JsonException">Das JSON ist kaputt oder ein Pflichtfeld fehlt.</exception>
    /// <exception cref="InvalidDataException">Ein Wert ergibt keinen Sinn.</exception>
    public static GiantDefinition Parse(string json)
    {
        var def = JsonSerializer.Deserialize<GiantDefinition>(json, Json)
            ?? throw new InvalidDataException("Riese ist leer.");
        def.Validate();
        return def;
    }

    private void Validate()
    {
        Check(Cycle.Seconds > 0 && Cycle.Low <= Cycle.High, "cycle: seconds > 0 und low <= high erwartet");
        Check(Pull is > 0 and < 1, "pull muss zwischen 0 und 1 liegen");
        Check(Dream.ChancePerSecond is >= 0 and < 1, "dream.chancePerSecond muss von 0 bis unter 1 liegen");
        Check(Dream.Min >= 0 && Dream.Min <= Dream.Max, "dream: 0 <= min <= max erwartet");
        Check(Dream.OmenSeconds > 0 && Dream.RestSeconds > 0, "dream: omenSeconds und restSeconds müssen > 0 sein");
        Check(Phases.Count > 0 && Phases[0].From == 0, "phases muss bei 0 beginnen");
        Check(Phases.Zip(Phases.Skip(1)).All(p => p.First.From < p.Second.From), "phases muss aufsteigend sein");
        Check(Wake.At > Phases[^1].From && Wake.StandUpSeconds > 0, "wake: at über der letzten Phase und standUpSeconds > 0 erwartet");
        Check(StartUnrest >= 0 && StartUnrest < Wake.At, "startUnrest muss unter wake.at liegen");
        Check(TwitchAt.All(x => x > 0 && x < Wake.At), "twitchAt muss zwischen 0 und wake.at liegen");
        Check(Twitch.OmenSeconds > 0 && Twitch.RearmBelow > 0, "twitch: omenSeconds und rearmBelow müssen > 0 sein");
        Check(Breath.CalmSeconds > 0 && Breath.WildSeconds > 0 && Breath.HoldChance is >= 0 and <= 1 && Breath.HoldFactor >= 0,
            "breath: Sekunden > 0, holdChance von 0 bis 1 und holdFactor >= 0 erwartet");
        Check(HandClose is null || (Zones.Any(z => z.Key == HandClose.ZoneKey) && HandClose.From < Wake.At && HandClose.RearmBelow > 0
            && HandClose.OmenSeconds > 0 && HandClose.ClosedSeconds > 0), "handClose: bekannte Zone, from unter wake.at und Zeiten > 0 erwartet");
        Check(TurnOver is null or { Chance: >= 0 and <= 1, RearmBelow: > 0, OmenSeconds: > 0, AgainSeconds: >= 0 } && (TurnOver is null || Phases.Any(p => p.Key == TurnOver.PhaseKey)), "turnOver: bekannte Phase, chance von 0 bis 1, rearmBelow und omenSeconds > 0 erwartet");
        Check(Hum is null or { Below: > 0, ChancePerSecond: >= 0 and < 1, Seconds: > 0, RestSeconds: >= 0 }, "hum: below und seconds > 0, chancePerSecond von 0 bis unter 1 und restSeconds >= 0 erwartet");
        Check(Zones.All(z => z.Side is null or Zone.Front or Zone.Back) && (TurnOver is not null || Zones.All(z => z.Side is null))
            && new[] { false, true }.All(t => Reachable(t).Any(z => z.TwitchWeight > 0)), "zones: side ist vorn, hinten oder fehlt, und nur wer sich umdreht, hat Seiten");
        Check(Zones.Count > 0 && Zones.Select(z => z.Key).Distinct().Count() == Zones.Count, "zones: mindestens eine, keine doppelt");
        Check(Zones.All(z => z.Noise > 0 && z.TwitchWeight >= 0) && Zones.Any(z => z.TwitchWeight > 0),
            "zones: noise > 0, twitchWeight >= 0 und mindestens eines > 0 erwartet");
    }

    private void Check(bool ok, string message)
    {
        if (!ok)
        {
            throw new InvalidDataException($"Riese '{Key}': {message}");
        }
    }
}
