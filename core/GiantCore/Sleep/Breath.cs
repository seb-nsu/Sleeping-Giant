using GiantCore.Random;

namespace GiantCore.Sleep;

/// <summary>
/// Atem: ein Zug dauert <see cref="CalmSeconds"/> bei Unruhe 0 und <see cref="WildSeconds"/> kurz vor dem Erwachen.
/// In der letzten Schlafphase stockt er, mit <see cref="AlwaysHolds"/> in jeder: mit <see cref="HoldChance"/> läuft er für eine Drittelsekunde nur mit <see cref="HoldFactor"/>.
/// </summary>
public sealed record BreathRule(double CalmSeconds, double WildSeconds, double HoldChance, double HoldFactor, bool AlwaysHolds = false)
{
    internal double Next(SleepState state, GiantDefinition def, ulong seed, long tick)
    {
        var seconds = CalmSeconds + (WildSeconds - CalmSeconds) * state.Unrest / def.Wake.At;
        var holds = state.Wake is null && (AlwaysHolds || state.PhaseKey == def.Phases[^1].Key)
            && StableHash.Unit(seed, tick / 3, "breath.hold") < HoldChance;
        return (state.Breath + SimTime.StepSeconds / seconds * (holds ? HoldFactor : 1)) % 1;
    }
}
