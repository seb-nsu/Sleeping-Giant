using GiantCore;
using GiantCore.Random;

namespace SleepingGiant.Core.Run;

/// <summary>Eule: landet nach <see cref="ArriveSeconds"/>, ruft dann alle <see cref="HootEverySeconds"/> und macht ihn jedes Mal um <see cref="Unrest"/> unruhiger.</summary>
public sealed record OwlRule(double ArriveSeconds, double HootEverySeconds, int Hoots, double Unrest);

/// <summary>Sternschnuppe: schlägt nach <see cref="FallSeconds"/> ein und legt für <see cref="VeinSeconds"/> eine Kristallader frei.</summary>
public sealed record StarRule(double FallSeconds, double VeinSeconds);

public enum NightEventKind
{
    Owl,
    Star,

    /// <summary>Er redet im Schlaf und verrät, ob er gleich unruhiger oder ruhiger wird.</summary>
    Talk,
}

/// <summary>
/// Ereignisse der Nacht: ab <see cref="FromSeconds"/> eines je Abschnitt von <see cref="EverySeconds"/>, irgendwann in den ersten
/// <see cref="SpreadSeconds"/> davon. Zwei gleiche folgen nie aufeinander. Die erste Nacht hat keine.
/// </summary>
/// <param name="TalkAheadSeconds">So weit blickt er voraus, wenn er im Schlaf redet.</param>
public sealed record NightRule(double FromSeconds, double EverySeconds, double SpreadSeconds, OwlRule Owl, StarRule Star, double TalkAheadSeconds)
{
    /// <summary>Welches Ereignis in genau diesem Schritt beginnt, sonst null.</summary>
    internal NightEventKind? StartsAt(ulong seed, long tick)
    {
        var slot = (long)Math.Floor((SimTime.ToSeconds(tick) - FromSeconds) / EverySeconds);
        if (slot < 0 || tick != SimTime.ToTicks(FromSeconds + slot * EverySeconds + StableHash.Range(seed, slot, "night.time", 0, SpreadSeconds)))
        {
            return null;
        }

        var kinds = Enum.GetValues<NightEventKind>().Length;
        var kind = (int)(StableHash.Unit(seed, 0, "night.kind") * kinds);
        for (var i = 1L; i <= slot; i++)
        {
            kind = (kind + 1 + (int)(StableHash.Unit(seed, i, "night.kind") * (kinds - 1))) % kinds;
        }

        return (NightEventKind)kind;
    }
}

/// <summary>Eule auf dem Riesen. Bei <see cref="NextTick"/> ruft sie, nach dem letzten Ruf fliegt sie dann weg.</summary>
public sealed record Owl(string ZoneKey, long NextTick, int HootsLeft);

/// <summary>Sternschnuppe im Fallen.</summary>
public sealed record FallingStar(string ZoneKey, long DueTick);

public sealed record OwlCame(long Tick, string ZoneKey, long LandsTick) : RunEvent(Tick);

public sealed record OwlHooted(long Tick, string ZoneKey) : RunEvent(Tick);

public sealed record OwlLeft(long Tick, string ZoneKey) : RunEvent(Tick);

public sealed record StarFell(long Tick, string ZoneKey, long LandsTick) : RunEvent(Tick);

/// <summary>Reden im Schlaf. <see cref="Restless"/> heißt, sein Schlaf wird in nächster Zeit leichter.</summary>
public sealed record SleepTalk(long Tick, bool Restless) : RunEvent(Tick);
