using System.Text.Json;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Meta;

/// <summary>Medaillen von der besten zur einfachsten.</summary>
public enum Medal
{
    Gold,
    Silver,
    Bronze,
    None,
}

/// <summary>
/// Eine Nacht nach dem Abspann, die für alle gleich ist: gleicher Startwert, gleicher Riese, gleiche Ausrüstung.
/// Den Spielstand ändert sie nicht, nur die <see cref="Leaderboard"/>.
/// </summary>
/// <param name="Everything">Alles, was es zu kaufen gibt, in Höchstzahl. Die Listen bleiben dann leer.</param>
/// <param name="Timed">Es zählt die Zeit der geschafften Flucht statt des Golds, und das Horn liegt bereit.</param>
/// <param name="Medals">Grenzen für Gold, Silber und Bronze, bei <paramref name="Timed"/> in Sekunden.</param>
public sealed record Challenge(
    string Key, ulong Seed, string Giant, string? Mood, IReadOnlyDictionary<string, int> Machines, int Carts, IReadOnlyList<string> Tools,
    IReadOnlyList<string> Zones, IReadOnlyList<string> Upgrades, IReadOnlyList<double> Medals, bool Everything = false, bool Timed = false)
{
    /// <summary>Was in dieser Nacht bereitsteht, unabhängig vom eigenen Spielstand.</summary>
    /// <param name="data">Spieldaten des ersten Riesen, dort stehen alle Angebote.</param>
    public Profile Profile(GameData data)
    {
        var limits = data.Balance.Limits;
        return new Profile(
            Meta.Profile.CurrentVersion, 0, 5, 0, Everything ? limits.Machines : Machines, Everything ? limits.Carts : Carts,
            Everything ? [.. data.Tools.Keys] : Tools, Everything ? [.. data.Upgrades.Keys] : Upgrades,
            Everything ? [.. data.Balance.ZoneOffers.Select(z => z.Key)] : Zones, null, [], Mood,
            Climbed: Everything, Giants: [.. data.Balance.Giants.Select(g => g.Key)], Giant: Giant, Horn: Timed);
    }

    /// <summary>Was die Nacht für die Bestenliste wert ist, null wenn sie nicht zählt.</summary>
    public double? Score(RunResult result) =>
        Timed ? result is { Won: true, FlightSeconds: { } seconds } ? Math.Round(seconds, 1) : null
        : Math.Floor(result.Secured) is > 0 and var gold ? gold : null;

    public bool Beats(double score, double other) => Timed ? score < other : score > other;

    public Medal MedalFor(double score) => (Medal)Medals.TakeWhile(limit => Beats(limit, score)).Count();

    /// <summary>Prüft beim Laden, ob es alles gibt, was hier verlangt wird.</summary>
    internal bool IsValid(GameData data) =>
        (Giant == GameData.FirstGiant || data.Balance.Giants.Any(g => g.Key == Giant))
        && (Mood is null || data.Giant.Key != Giant || data.Moods.Any(m => m.Key == Mood)) // Jeder Riese hat eigene Launen.
        && Carts > 0 && Carts <= data.Balance.Limits.Carts
        && Machines.All(m => m.Value > 0 && m.Value <= data.Balance.Limits.Machines.GetValueOrDefault(m.Key))
        && Tools.All(data.Tools.ContainsKey) && Upgrades.All(data.Upgrades.ContainsKey)
        && Zones.All(z => data.Balance.ZoneOffers.Any(o => o.Key == z))
        && (!Timed || data.Balance.Horn?.Giant == Giant)
        && Medals.Count == 3 && Beats(Medals[0], Medals[1]) && Beats(Medals[1], Medals[2]);
}

/// <param name="Day">Tag des Eintrags, etwa 2026-12-24.</param>
public sealed record Score(double Value, string Day);

/// <summary>Die besten Ergebnisse je Herausforderung auf diesem Rechner. Unveränderlich, unabhängig vom Spielstand.</summary>
public sealed record Leaderboard(int Version, IReadOnlyDictionary<string, IReadOnlyList<Score>> Scores)
{
    /// <summary>So viele Nächte des Tages bleiben stehen, ältere fallen heraus.</summary>
    public const int DaysKept = 30;

    /// <summary>Herausforderungen und Tage mit einer Goldmedaille.</summary>
    public IReadOnlyList<string> Golds { get; init; } = [];

    /// <summary>So viele Plätze hat jede Liste.</summary>
    public const int Places = 5;

    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true, WriteIndented = true,
    };

    public static Leaderboard Empty { get; } = new(CurrentVersion, new Dictionary<string, IReadOnlyList<Score>>());

    public IReadOnlyList<Score> For(Challenge challenge) => Scores.GetValueOrDefault(challenge.Key) ?? [];

    public Medal MedalFor(Challenge challenge) => For(challenge) is [var best, ..] ? challenge.MedalFor(best.Value) : Medal.None;

    /// <summary>Trägt ein Ergebnis ein. Bei Gleichstand steht der ältere Eintrag vorn.</summary>
    /// <returns>Die neue Liste und der Platz ab 1, null wenn es nicht gereicht hat.</returns>
    public (Leaderboard Board, int? Place) Enter(Challenge challenge, Score score)
    {
        var old = For(challenge);
        var place = old.Count(s => !challenge.Beats(score.Value, s.Value));
        if (place >= Places)
        {
            return (this, null);
        }

        var scores = new Dictionary<string, IReadOnlyList<Score>>(Scores) { [challenge.Key] = [.. old.Take(place), score, .. old.Skip(place).Take(Places - place - 1)] };
        foreach (var gone in scores.Keys.Where(k => k.StartsWith(DailyKit.Prefix, StringComparison.Ordinal)).OrderDescending(StringComparer.Ordinal).Skip(DaysKept).ToArray())
        {
            scores.Remove(gone);
        }

        var golds = challenge.MedalFor(score.Value) == Medal.Gold && !Golds.Contains(challenge.Key) ? [.. Golds, challenge.Key] : Golds;
        return (this with { Scores = scores, Golds = golds }, place + 1);
    }

    public string Save() => JsonSerializer.Serialize(this, Json);

    /// <exception cref="InvalidDataException">Die Datei ist beschädigt oder stammt aus einer neueren Fassung.</exception>
    public static Leaderboard Load(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Leaderboard>(json, Json) is { Version: CurrentVersion } board ? board : throw new InvalidDataException("Bestenliste hat eine unbekannte Fassung.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            throw new InvalidDataException("Bestenliste ist beschädigt.", e);
        }
    }
}
