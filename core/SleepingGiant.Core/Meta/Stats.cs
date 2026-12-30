using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Meta;

/// <summary>Was in einer Nacht vorkam und nicht im Ergebnis steht. Unveränderlich, wächst mit jedem Ereignis.</summary>
public sealed record NightTally(int Twitches = 0, int Owls = 0, int Stars = 0, int Magpies = 0, int Midges = 0, int Storms = 0, int Turns = 0, int Hums = 0)
{
    public NightTally With(RunEvent e) => e switch
    {
        GiantDid { Event: GiantCore.Motion.Twitch } => this with { Twitches = Twitches + 1 },
        OwlLeft => this with { Owls = Owls + 1 },
        StarFell => this with { Stars = Stars + 1 },
        MagpieLeft { Dropped: > 0 } => this with { Magpies = Magpies + 1 },
        MidgeLeft { Bit: false } => this with { Midges = Midges + 1 },
        Thundered => this with { Storms = Storms + 1 },
        Rolled => this with { Turns = Turns + 1 },
        GiantDid { Event: GiantCore.Motion.HumStarted } => this with { Hums = Hums + 1 },
        _ => this,
    };
}

/// <summary>Zahlen über alle Nächte dieses Spielstands, für die Zahlenseite und die Erfolge.</summary>
/// <param name="Quiet">Beste Nacht ohne ein einziges Zucken.</param>
public sealed record Stats(
    double Gold = 0, double Crystals = 0, int Hearts = 0, double Seconds = 0, int Woke = 0, int Retreats = 0, int Mornings = 0, double Quiet = 0,
    int Twitches = 0, int Owls = 0, int Stars = 0, int Magpies = 0, int Midges = 0, int Storms = 0, int Turns = 0, int Hums = 0)
{
    public Stats With(RunResult result, NightTally night) => new(
        Gold + result.Secured, Crystals + result.Crystals, Hearts + result.Hearts, Seconds + result.Seconds,
        Woke + (result.Reason == EndReason.Woke ? 1 : 0), Retreats + (result.Reason == EndReason.Retreat ? 1 : 0), Mornings + (result.Reason == EndReason.Morning ? 1 : 0),
        night.Twitches == 0 ? Math.Max(Quiet, result.Secured) : Quiet,
        Twitches + night.Twitches, Owls + night.Owls, Stars + night.Stars, Magpies + night.Magpies, Midges + night.Midges, Storms + night.Storms,
        Turns + night.Turns, Hums + night.Hums);
}

/// <summary>Erfolg. Er ergibt sich allein aus Spielstand und Bestenliste, deshalb kann er nicht verloren gehen oder doppelt zählen.</summary>
/// <param name="Full">Nur im fertigen Spiel zu schaffen.</param>
public sealed record Achievement(string Key, bool Full, Func<Profile, Leaderboard, bool> Earned)
{
    private static Stats Of(Profile p) => p.Stats ?? new Stats();

    /// <summary>Alle Erfolge in der Reihenfolge, in der man sie ungefähr schafft. Die Schlüssel sind auch die Namen für Steam.</summary>
    public static IReadOnlyList<Achievement> All { get; } =
    [
        new("erste_nacht", false, (p, _) => p.Runs >= 1),
        new("aufgeweckt", false, (p, _) => Of(p).Woke >= 1),
        new("auf_leisen_sohlen", false, (p, _) => Of(p).Retreats >= 5),
        new("volle_wagen", false, (p, _) => p.Best >= 10_000),
        new("eulenschreck", false, (p, _) => Of(p).Owls >= 10),
        new("sternenfaenger", false, (p, _) => Of(p).Stars >= 5),
        new("ruhige_hand", false, (p, _) => Of(p).Quiet >= 5_000),
        new("elsternjagd", true, (p, _) => Of(p).Magpies >= 5),
        new("herzstein", true, (p, _) => Of(p).Hearts >= 1),
        new("ilse", true, (p, _) => p.OpenGiants().Contains("ilse")),
        new("wiegenlied", true, (p, _) => Of(p).Hums >= 10),
        new("goldrausch", true, (p, _) => p.Best >= 100_000),
        new("orm", true, (p, _) => p.OpenGiants().Contains("orm")),
        new("kletterseil", false, (p, _) => p.Climbed),
        new("horn", true, (p, _) => p.Won),
        new("medaille", true, (_, b) => b.Golds.Count > 0),
        new("unruhige_nacht", true, (p, _) => p.Trophies >= 1),
        new("meister_der_nacht", true, (p, _) => p.Trophies >= 5),
    ];
}
