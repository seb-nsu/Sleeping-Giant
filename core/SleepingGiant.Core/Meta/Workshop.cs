using System.Text.Json;
using System.Text.Json.Nodes;
using GiantCore.Random;
using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Meta;

/// <summary>Upgrade aus upgrades.json: ändert genau einen Wert zu Wert × factor + add.</summary>
public sealed record UpgradeDefinition(
    int Id, string Key, string Branch, double Cost, string? Requires, string Stat, double Factor, double Add, int Hearts = 0);

/// <summary>Was der Spieler dauerhaft besitzt. Unveränderlich, jede Änderung ergibt ein neues Profil.</summary>
/// <param name="LastNight">Aufstellung der letzten Nacht, null vor der ersten.</param>
/// <param name="Hints">Schlüssel der Einführungstexte, die schon zu sehen waren. Jeder erscheint nur einmal.</param>
/// <param name="Mood">Laune der nächsten Nacht, null heißt wie immer.</param>
/// <param name="Climbed">Das Kletterseil ist gekauft, die Demo also zu Ende gespielt. Fehlt in älteren Spielständen.</param>
/// <param name="Hearts">Herzsteine, nur im fertigen Spiel. Fehlen in älteren Spielständen.</param>
/// <param name="Giants">Riesen, zu denen der Weg gekauft ist, ohne den ersten. Fehlen in älteren Spielständen.</param>
/// <param name="Giant">Auf diesem Riesen spielt die nächste Nacht.</param>
/// <param name="Horn">Das Horn ist gekauft. Fehlt wie die beiden nächsten in älteren Spielständen.</param>
/// <param name="Won">Der Abspann war zu sehen.</param>
/// <param name="Flight">Schnellste geschaffte Flucht in Sekunden, 0 ohne.</param>
/// <param name="Restless">So viele Stufen der unruhigen Nächte sind gekauft. Fehlt wie alles Weitere in älteren Spielständen.</param>
/// <param name="Level">Stufe der nächsten Nacht, 0 ist eine gewöhnliche.</param>
/// <param name="Trophies">So viele Stufen sind geschafft, immer der Reihe nach.</param>
public sealed record Profile(
    int Version,
    double Gold,
    int Runs,
    double Best,
    IReadOnlyDictionary<string, int> Machines,
    int Carts,
    IReadOnlyList<string> Tools,
    IReadOnlyList<string> Upgrades,
    IReadOnlyList<string> Zones,
    Layout? LastNight,
    IReadOnlyList<string> Hints,
    string? Mood,
    bool Climbed = false,
    int Hearts = 0,
    IReadOnlyList<string>? Giants = null,
    string Giant = GameData.FirstGiant,
    bool Horn = false,
    bool Won = false,
    double Flight = 0,
    int Restless = 0,
    int Level = 0,
    int Trophies = 0,
    Stats? Stats = null)
{
    /// <summary>Alle Riesen, auf denen er schon abbauen darf.</summary>
    public IEnumerable<string> OpenGiants() => (Giants ?? []).Prepend(GameData.FirstGiant);

    public const int CurrentVersion = 4;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
    };

    public string Save() => JsonSerializer.Serialize(this, Json);

    /// <exception cref="InvalidDataException">Der Spielstand ist beschädigt oder stammt aus einer neueren Fassung.</exception>
    public static Profile Load(string json)
    {
        try
        {
            var node = JsonNode.Parse(json);
            if (node is JsonObject old && old["version"]?.GetValue<int>() == 1)
            {
                (old["version"], old["zones"]) = (2, new JsonArray()); // Fassung 2 kennt gekaufte Zonen.
            }

            if (node is JsonObject older && older["version"]?.GetValue<int>() == 2)
            {
                // Fassung 3 kennt die letzte Aufstellung und die gezeigten Einführungstexte.
                (older["version"], older["lastNight"], older["hints"]) = (3, null, new JsonArray());
            }

            if (node is JsonObject oldest && oldest["version"]?.GetValue<int>() == 3)
            {
                (oldest["version"], oldest["mood"]) = (4, null); // Fassung 4 kennt die Laune der nächsten Nacht.
            }

            var profile = node.Deserialize<Profile>(Json);
            return profile?.Version == CurrentVersion
                ? profile
                : throw new InvalidDataException($"Spielstand hat Fassung {profile?.Version}, erwartet {CurrentVersion}.");
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            throw new InvalidDataException("Spielstand ist beschädigt.", e);
        }
    }

    public Profile WithResult(RunResult result) =>
        this with
        {
            Gold = Gold + result.Secured, Hearts = Hearts + result.Hearts, Runs = Runs + 1, Best = Math.Max(Best, result.Secured),
            Won = Won || result.Won, Flight = result is { Won: true, FlightSeconds: { } flight } && (Flight == 0 || flight < Flight) ? flight : Flight,
        };
}

public enum Offer
{
    Available,
    TooExpensive,

    /// <summary>Ein anderes Upgrade fehlt noch.</summary>
    Locked,

    /// <summary>Schon gekauft oder Höchstzahl erreicht.</summary>
    Owned,
}

/// <summary>Kaufen zwischen den Läufen. Schlüssel sind Maschinen, „wagen“, Werkzeuge, Zonen oder Upgrades.</summary>
/// <param name="data">Der erste Riese. Preise und Angebote gelten für alle.</param>
/// <param name="all">Alle Riesen nach Schlüssel. Fehlt es, gibt es nur den ersten.</param>
public sealed class Workshop(GameData data, IReadOnlyDictionary<string, GameData>? all = null)
{
    /// <summary>Laune der nächsten Nacht auf dem gewählten Riesen, null ohne. Hat nur ein anderer Riese diese Laune, gilt hier die eigene, die letzte in der Liste.</summary>
    public Mood? MoodTonight(Profile profile)
    {
        var moods = Tonight(profile).Moods;
        // Eine Laune, die es gar nicht mehr gibt, zählt nicht. Der Spielstand soll daran nicht scheitern.
        return moods.FirstOrDefault(m => m.Key == profile.Mood)
            ?? (profile.Mood is { } other && all is not null && all.Values.Any(g => g.Moods.Any(m => m.Key == other)) ? moods[^1] : null);
    }

    /// <summary>Stufe der nächsten Nacht, null in einer gewöhnlichen.</summary>
    public RestlessLevel? LevelTonight(Profile profile) => profile.Level > 0 && profile.Level <= Math.Min(profile.Restless, data.Balance.Restless.Count) ? data.Balance.Restless[profile.Level - 1] : null;

    /// <summary>Wählt die Stufe der nächsten Nacht. Sie muss gekauft sein.</summary>
    public static Profile Choose(Profile profile, int level) =>
        level >= 0 && level <= profile.Restless ? profile with { Level = level } : throw new InvalidOperationException($"Stufe {level} ist noch nicht gekauft.");

    /// <summary>Spieldaten des Riesen für die nächste Nacht.</summary>
    public GameData Tonight(Profile profile) => profile.OpenGiants().Contains(profile.Giant) && all?.GetValueOrDefault(profile.Giant) is { } giant ? giant : data;

    /// <summary>Wählt den Riesen für die nächste Nacht. Der Weg zu ihm muss gekauft sein.</summary>
    public static Profile Visit(Profile profile, string giant) =>
        profile.OpenGiants().Contains(giant) ? profile with { Giant = giant } : throw new InvalidOperationException($"Der Weg zu '{giant}' ist noch nicht gekauft.");

    public Profile NewProfile() => new(
        Profile.CurrentVersion, 0, 0, 0, data.Balance.Start.Machines, data.Balance.Start.Carts, [], [], [], null, [], null);

    public double Price(Profile profile, string key)
    {
        if (key == data.Cart.Key)
        {
            return Grown(data.Cart.Cost, profile.Carts - data.Balance.Start.Carts);
        }

        if (data.Machines.TryGetValue(key, out var machine))
        {
            return Grown(machine.Cost, Count(profile, key) - data.Balance.Start.Machines.GetValueOrDefault(key));
        }

        return key == data.Balance.Finale.Key ? data.Balance.Finale.Cost
            : key == data.Balance.Horn?.Key ? data.Balance.Horn.Cost
            : Level(key) is var level and >= 0 ? data.Balance.Restless[level].Cost
            : data.Tools.TryGetValue(key, out var tool) ? tool.Cost
            : Zone(key) is { } zone ? zone.Cost
            : Giant(key) is { } giant ? giant.Cost
            : data.Upgrades[key].Cost;
    }

    /// <summary>So viele Herzsteine kostet es zusätzlich zum Gold.</summary>
    public int Hearts(string key) => key == data.Balance.Finale.Key ? data.Balance.Finale.Hearts : key == data.Balance.Horn?.Key ? data.Balance.Horn.Hearts : data.Upgrades.TryGetValue(key, out var upgrade) ? upgrade.Hearts : 0;

    /// <summary>Was man vorher haben muss: ein anderes Upgrade, für das Horn den Weg zu seinem Riesen. Bei den unruhigen Nächten entscheidet <see cref="Check"/>.</summary>
    public string? Requires(string key) => key == data.Balance.Horn?.Key ? data.Balance.Horn.Giant : data.Upgrades.GetValueOrDefault(key)?.Requires;

    public Offer Check(Profile profile, string key)
    {
        var limits = data.Balance.Limits;
        var full = key == data.Cart.Key ? profile.Carts >= limits.Carts
            : data.Machines.ContainsKey(key) ? Count(profile, key) >= limits.Machines.GetValueOrDefault(key)
            : key == data.Balance.Finale.Key ? profile.Climbed
            : key == data.Balance.Horn?.Key ? profile.Horn
            : Level(key) is var level and >= 0 ? profile.Restless > level
            : profile.Tools.Contains(key) || profile.Zones.Contains(key) || profile.OpenGiants().Contains(key) || profile.Upgrades.Contains(key);
        if (full)
        {
            return Offer.Owned;
        }

        var missing = Level(key) is var next and >= 0
            ? !profile.Won || profile.Trophies < next // Erst die Stufe davor schaffen.
            : Requires(key) is { } needed && !profile.Upgrades.Contains(needed) && !profile.OpenGiants().Contains(needed) && !(needed == data.Balance.Horn?.Key && profile.Horn);
        if (missing)
        {
            return Offer.Locked;
        }

        return profile.Gold >= Price(profile, key) && profile.Hearts >= Hearts(key) ? Offer.Available : Offer.TooExpensive;
    }

    public Profile Buy(Profile profile, string key)
    {
        if (Check(profile, key) != Offer.Available)
        {
            throw new InvalidOperationException($"'{key}' lässt sich gerade nicht kaufen.");
        }

        var paid = profile with { Gold = profile.Gold - Price(profile, key), Hearts = profile.Hearts - Hearts(key) };
        if (key == data.Cart.Key)
        {
            return paid with { Carts = paid.Carts + 1 };
        }

        if (key == data.Balance.Finale.Key)
        {
            return paid with { Climbed = true };
        }

        if (key == data.Balance.Horn?.Key)
        {
            return paid with { Horn = true };
        }

        if (Level(key) is var level and >= 0)
        {
            return paid with { Restless = level + 1, Level = level + 1 };
        }

        if (data.Machines.ContainsKey(key))
        {
            return paid with { Machines = new Dictionary<string, int>(paid.Machines) { [key] = Count(paid, key) + 1 } };
        }

        return data.Tools.ContainsKey(key)
            ? paid with { Tools = [.. paid.Tools, key] }
            : Zone(key) is not null ? paid with { Zones = [.. paid.Zones, key] }
            : Giant(key) is not null ? paid with { Giants = [.. paid.Giants ?? [], key], Giant = key }
            : paid with { Upgrades = [.. paid.Upgrades, key] };
    }

    /// <summary>Spielstand nach einer Nacht: Gold gutgeschrieben und die Laune der nächsten Nacht gewürfelt.</summary>
    public Profile AfterNight(Profile profile, RunResult result, ulong seed, NightTally? night = null)
    {
        var won = Reaches(profile, result);
        return WithNextMood(profile.WithResult(result) with { Stats = (profile.Stats ?? new Stats()).With(result, night ?? new NightTally()), Trophies = won ? Math.Max(profile.Trophies, profile.Level) : profile.Trophies }, seed);
    }

    /// <summary>Ob diese Nacht das Ziel ihrer Stufe geschafft hat. Das Horn zählt nicht, dort geht es um etwas anderes.</summary>
    public bool Reaches(Profile profile, RunResult result) => LevelTonight(profile) is { } level && result.Reason != EndReason.Horn && result.Secured >= level.Goal;

    /// <summary>Würfelt die Laune der nächsten Nacht, nie zweimal dieselbe. Die ersten zwei Nächte haben keine, damit man den Riesen erst kennenlernt.</summary>
    public Profile WithNextMood(Profile profile, ulong seed)
    {
        var moods = Tonight(profile).Moods.Where(m => m.Key != profile.Mood).ToArray();
        return profile with { Mood = profile.Runs < 2 || moods.Length == 0 ? null : moods[(int)(StableHash.Unit(seed, profile.Runs, "mood") * moods.Length)].Key };
    }

    /// <summary>Spieldaten mit allen gekauften Upgrades und die Ausstattung für den nächsten Lauf.</summary>
    public RunEngine Prepare(Profile profile)
    {
        var bought = profile.Upgrades.Aggregate(Tonight(profile).WithZones(OpenZones(profile)), (d, key) => d.With(data.Upgrades[key]));
        bought = LevelTonight(profile) is { } level ? bought.With(level) : bought;
        return new RunEngine(MoodTonight(profile) is { } mood ? bought.With(mood) : bought, new Loadout(profile.Machines, profile.Carts, profile.Tools, profile.Horn));
    }

    /// <summary>Zonen vom Anfang, gekaufte und nach dem Kletterseil die, zu der es führt.</summary>
    public IReadOnlyList<string> OpenZones(Profile profile) =>
        [.. Tonight(profile).Balance.Zones, .. profile.Zones, .. profile.Climbed && Tonight(profile).Balance.Finale.Zone is { } top ? [top] : Array.Empty<string>()];

    /// <summary>Nummer der Stufe ab 0, unter 0 für alles andere.</summary>
    private int Level(string key) => data.Balance.Restless.Select((l, i) => (l, i)).Where(l => l.l.Key == key).Select(l => l.i).DefaultIfEmpty(-1).First();

    private ZoneOffer? Zone(string key) => data.Balance.ZoneOffers.FirstOrDefault(z => z.Key == key);

    private GiantOffer? Giant(string key) => data.Balance.Giants.FirstOrDefault(g => g.Key == key);

    private static int Count(Profile profile, string key) => profile.Machines.GetValueOrDefault(key);

    private double Grown(double cost, int bought) => Math.Round(cost * Math.Pow(data.Balance.PriceGrowth, bought) / 5) * 5;
}
