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

    /// <summary>Eine Elster sammelt Funkelndes. Wer sie verscheucht, bekommt alles zurück und mehr.</summary>
    Magpie,

    /// <summary>Eine Mücke sticht ihn, dann zuckt er dort.</summary>
    Midge,

    /// <summary>Ein Donner schreckt ihn auf, danach übertönt der Regen den Lärm.</summary>
    Storm,
}

/// <summary>
/// Elster: landet nach <see cref="ArriveSeconds"/>, nimmt <see cref="Share"/> von allem, was abgebaut wird, und fliegt nach <see cref="LeastSeconds"/> bis
/// <see cref="MostSeconds"/> damit weg. In den letzten <see cref="NervousSeconds"/> hüpft sie. Verscheucht lässt sie das <see cref="Return"/>-Fache fallen.
/// </summary>
public sealed record MagpieRule(double ArriveSeconds, double LeastSeconds, double MostSeconds, double NervousSeconds, double Share, double Return);

/// <summary>Mücke: landet nach <see cref="ArriveSeconds"/> und sticht nach weiteren <see cref="BiteSeconds"/>. Dann spannt sich der Muskel wie vor jedem Zucken.</summary>
public sealed record MidgeRule(double ArriveSeconds, double BiteSeconds);

/// <summary>Gewitter: Es zieht <see cref="WarnSeconds"/> auf, der Donner bringt <see cref="Unrest"/>, danach zählt aller Lärm <see cref="RainSeconds"/> lang nur <see cref="Noise"/>.</summary>
public sealed record StormRule(double WarnSeconds, double Unrest, double RainSeconds, double Noise);

/// <summary>
/// Ereignisse der Nacht: ab <see cref="FromSeconds"/> eines je Abschnitt von <see cref="EverySeconds"/>, irgendwann in den ersten
/// <see cref="SpreadSeconds"/> davon. Zwei gleiche folgen nie aufeinander. Die erste Nacht hat keine.
/// </summary>
/// <param name="TalkAheadSeconds">So weit blickt er voraus, wenn er im Schlaf redet.</param>
public sealed record NightRule(double FromSeconds, double EverySeconds, double SpreadSeconds, OwlRule Owl, StarRule Star, double TalkAheadSeconds,
    MagpieRule? Magpie = null, MidgeRule? Midge = null, StormRule? Storm = null)
{
    /// <summary>Was in dieser Fassung vorkommt. Die Demo kennt nur die ersten drei.</summary>
    private int Kinds => Storm is null ? 3 : 6;

    /// <summary>Die drei Ereignisse des fertigen Spiels gehören zusammen.</summary>
    internal bool IsValid => (Magpie, Midge, Storm) is (null, null, null)
        or ({ ArriveSeconds: > 0, NervousSeconds: > 0, Share: > 0 and < 1, Return: >= 1 }, { ArriveSeconds: > 0, BiteSeconds: > 0 }, { WarnSeconds: > 0, RainSeconds: > 0, Noise: > 0 and <= 1 })
        && (Magpie is null || (Magpie.LeastSeconds > Magpie.NervousSeconds && Magpie.MostSeconds >= Magpie.LeastSeconds));

    /// <summary>Welches Ereignis in genau diesem Schritt beginnt, sonst null.</summary>
    internal NightEventKind? StartsAt(ulong seed, long tick)
    {
        var slot = (long)Math.Floor((SimTime.ToSeconds(tick) - FromSeconds) / EverySeconds);
        if (slot < 0 || tick != SimTime.ToTicks(FromSeconds + slot * EverySeconds + StableHash.Range(seed, slot, "night.time", 0, SpreadSeconds)))
        {
            return null;
        }

        var kinds = Kinds;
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

/// <summary>Elster auf dem Riesen, bei <see cref="LandsTick"/> gelandet, bei <see cref="LeavesTick"/> weg. <see cref="Loot"/> hat sie schon gesammelt, als Wert in Gold.</summary>
public sealed record Magpie(string ZoneKey, long LandsTick, long LeavesTick, double Loot);

/// <summary>Mücke auf dem Riesen, sticht bei <see cref="BitesTick"/>.</summary>
public sealed record Midge(string ZoneKey, long LandsTick, long BitesTick);

/// <summary>Gewitter: Donner bei <see cref="ThunderTick"/>, Regen bis <see cref="EndTick"/>.</summary>
public sealed record Storm(long ThunderTick, long EndTick);

/// <summary>Sternschnuppe im Fallen.</summary>
public sealed record FallingStar(string ZoneKey, long DueTick);

public sealed record OwlCame(long Tick, string ZoneKey, long LandsTick) : RunEvent(Tick);

public sealed record OwlHooted(long Tick, string ZoneKey) : RunEvent(Tick);

public sealed record OwlLeft(long Tick, string ZoneKey) : RunEvent(Tick);

public sealed record StarFell(long Tick, string ZoneKey, long LandsTick) : RunEvent(Tick);

public sealed record MagpieCame(long Tick, string ZoneKey) : RunEvent(Tick);

/// <param name="Dropped">So viel hat sie fallen lassen, 0 wenn sie mit allem davongeflogen ist.</param>
public sealed record MagpieLeft(long Tick, string ZoneKey, double Dropped, double Stolen) : RunEvent(Tick);

public sealed record MidgeCame(long Tick, string ZoneKey) : RunEvent(Tick);

public sealed record MidgeLeft(long Tick, string ZoneKey, bool Bit) : RunEvent(Tick);

public sealed record StormCame(long Tick, long ThunderTick) : RunEvent(Tick);

public sealed record Thundered(long Tick) : RunEvent(Tick);

public sealed record StormPassed(long Tick) : RunEvent(Tick);

/// <summary>Reden im Schlaf. <see cref="Restless"/> heißt, sein Schlaf wird in nächster Zeit leichter.</summary>
public sealed record SleepTalk(long Tick, bool Restless) : RunEvent(Tick);
