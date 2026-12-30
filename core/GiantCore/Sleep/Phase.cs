namespace GiantCore.Sleep;

/// <summary>Schlafphase ab einer Unruhe von <see cref="From"/> bis zur nächsten Phase.</summary>
public sealed record Phase(string Key, double From)
{
    /// <summary>Findet die Phase zu einer Unruhe. Die Untergrenze gehört zur Phase.</summary>
    public static Phase At(IReadOnlyList<Phase> phases, double unrest)
    {
        for (var i = phases.Count - 1; i > 0; i--)
        {
            if (unrest >= phases[i].From)
            {
                return phases[i];
            }
        }

        return phases[0];
    }
}
