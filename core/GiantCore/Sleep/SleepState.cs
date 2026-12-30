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
/// <param name="Hand">Ob die Hand gerade geschlossen ist.</param>
/// <param name="Breath">Stelle im Atemzug von 0 bis unter 1: bis 0,5 atmet er ein, danach aus.</param>
/// <param name="Turn">Auf welcher Seite der Riese liegt.</param>
/// <param name="Hum">Ob er gerade summt. Nur bei Riesen, die das tun.</param>
public sealed record SleepState(
    double Unrest,
    string PhaseKey,
    IReadOnlyList<Omen> Omens,
    long DreamReadyTick,
    IReadOnlyList<double> SpentTwitches,
    WakeSequence? Wake,
    HandState Hand,
    double Breath,
    TurnState Turn,
    HumState Hum)
{
    public bool IsExhaling => Breath >= 0.5;

    public static SleepState Initial(GiantDefinition def) => new(
        def.StartUnrest,
        Phase.At(def.Phases, def.StartUnrest).Key,
        [],
        0,
        def.TwitchAt.Where(x => def.StartUnrest >= x).ToArray(),
        null,
        HandState.Open,
        0,
        TurnState.Start,
        HumState.Silent);
}
