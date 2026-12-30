using GiantCore.Random;

namespace GiantCore.Motion;

/// <summary>
/// Der Riese dreht sich um: höchstens einmal, wenn er in <see cref="PhaseKey"/> kommt, mit der Wahrscheinlichkeit <see cref="Chance"/>.
/// Neu gewürfelt wird, wenn die Unruhe um <see cref="RearmBelow"/> unter die Phase gefallen ist, oder nach <see cref="AgainSeconds"/> in derselben Phase.
/// </summary>
public sealed record TurnRule(string PhaseKey, double Chance, double RearmBelow, double OmenSeconds, double AgainSeconds = 0)
{
    internal bool Starts(ulong seed, long tick) => StableHash.Unit(seed, tick, "turn.start") < Chance;
}

/// <param name="Spent">Für diese Phase ist schon gewürfelt.</param>
/// <param name="Turned">Er liegt auf dem Bauch, sein Rücken ist oben.</param>
/// <param name="Forced">Beim nächsten Traum dreht er sich sicher um (Kissen).</param>
/// <param name="AgainTick">Liegt er bis dahin noch in dieser Phase, wird neu gewürfelt.</param>
public sealed record TurnState(bool Spent, bool Turned, bool Forced, long AgainTick = 0)
{
    public static TurnState Start { get; } = new(false, false, false);
}

/// <summary>Er hat sich umgedreht. Was auf der alten Seite lag, entscheidet das Spiel.</summary>
/// <param name="Soft">Er liegt auf dem Kissen, nichts fällt herunter.</param>
public sealed record TurnedOver(long Tick, bool Turned, bool Soft) : GiantEvent(Tick);
