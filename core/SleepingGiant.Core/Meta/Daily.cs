using System.Globalization;
using GiantCore.Random;

namespace SleepingGiant.Core.Meta;

/// <summary>
/// Ausrüstung für die Nacht des Tages. Startwert, Riese, Laune und Ausrüstung kommen allein aus dem Datum, deshalb haben alle am selben Tag dieselbe Nacht.
/// </summary>
/// <param name="Medals">Je Riese die Grenzen für Gold, Silber und Bronze.</param>
public sealed record DailyKit(IReadOnlyDictionary<string, int> Machines, int Carts, IReadOnlyList<string> Tools, IReadOnlyList<string> Zones,
    IReadOnlyList<string> Upgrades, IReadOnlyDictionary<string, IReadOnlyList<double>> Medals)
{
    /// <summary>So beginnen die Schlüssel in der Bestenliste, dahinter steht der Tag.</summary>
    public const string Prefix = "tag_";

    internal Challenge On(string giant, string key, ulong seed, string? mood) => new(key, seed, giant, mood, Machines, Carts, Tools, Zones, Upgrades, Medals[giant]);

    /// <summary>Die Nacht zu einem Tag wie 2026-12-24.</summary>
    /// <param name="giants">Spieldaten aller Riesen, der erste zuerst.</param>
    public static Challenge For(IReadOnlyDictionary<string, GameData> giants, string day)
    {
        var date = ulong.Parse(day.Replace("-", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);
        int Pick(string what, int count) => (int)(StableHash.Unit(date, 0, what) * count);
        var kits = giants[GameData.FirstGiant].Balance.Daily;
        var giant = giants.Values.OrderBy(g => g.Giant.Id).ElementAt(Pick("daily.giant", giants.Count));
        return kits[Pick("daily.kit", kits.Count)].On(giant.Giant.Key, Prefix + day, date, giant.Moods[Pick("daily.mood", giant.Moods.Count)].Key);
    }
}
