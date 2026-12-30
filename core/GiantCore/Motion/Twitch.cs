using GiantCore.Random;

namespace GiantCore.Motion;

/// <summary>
/// Regel fürs Zucken. Eine Schwelle löst einmal aus und wird erst wieder scharf, wenn die Unruhe
/// um <see cref="RearmBelow"/> unter sie gefallen ist.
/// </summary>
public sealed record TwitchRule(double OmenSeconds, double RearmBelow)
{
    internal static string PickZone(GiantDefinition def, ulong seed, long tick, double threshold, bool turned)
    {
        var zones = def.Reachable(turned).Where(z => z.TwitchWeight > 0).ToArray();
        // Schwelle im Zweck: Zwei Schwellen im selben Schritt sollen unabhängig voneinander wählen.
        var index = def.TwitchAt.ToList().IndexOf(threshold);
        var roll = StableHash.Unit(seed, tick, $"twitch.zone.{index}") * zones.Sum(z => z.TwitchWeight);
        foreach (var zone in zones)
        {
            roll -= zone.TwitchWeight;
            if (roll < 0)
            {
                return zone.Key;
            }
        }

        return zones[^1].Key;
    }
}

/// <summary>Die Zone zuckt jetzt. Was dabei herunterfällt, entscheidet das Spiel.</summary>
public sealed record Twitch(long Tick, string ZoneKey) : GiantEvent(Tick);
