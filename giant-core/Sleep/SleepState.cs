using GiantCore.Motion;
using GiantCore.Wake;

namespace GiantCore.Sleep;

/// <summary>
/// Vollständiger Zustand des Riesen nach einem Schritt. Unveränderlich.
/// </summary>
/// <param name="Unrest">Verborgene Unruhe. Nie anzeigen (Konzept, Leitplanke 3).</param>
/// <param name="PhaseKey">Schlüssel der aktuellen Phase.</param>
/// <param name="Omens">Angekündigte, noch nicht eingetretene Ereignisse.</param>
/// <param name="DreamReadyTick">Ab diesem Schritt kann wieder ein Traumstoß beginnen.</param>
/// <param name="SpentTwitches">Zuck-Schwellen, die erst nach einem Absinken wieder auslösen.</param>
/// <param name="Wake">Gesetzt, sobald der Riese aufwacht.</param>
public sealed record SleepState(
    double Unrest,
    string PhaseKey,
    IReadOnlyList<Omen> Omens,
    long DreamReadyTick,
    IReadOnlyList<double> SpentTwitches,
    WakeSequence? Wake)
{
    public static SleepState Initial(GiantDefinition def) => new(
        def.StartUnrest,
        Phase.At(def.Phases, def.StartUnrest).Key,
        [],
        0,
        def.TwitchAt.Where(x => def.StartUnrest >= x).ToArray(),
        null);
}
