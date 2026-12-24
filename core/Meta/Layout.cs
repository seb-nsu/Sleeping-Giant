using SleepingGiant.Core.Run;

namespace SleepingGiant.Core.Meta;

/// <summary>Eine gesetzte Maschine in <see cref="Layout"/>.</summary>
public sealed record Placement(string Machine, string Zone);

/// <summary>Aufstellung einer Nacht: Maschinen und die Zonen der Wagen. Damit lässt sich die nächste Nacht gleich beginnen.</summary>
public sealed record Layout(IReadOnlyList<Placement> Machines, IReadOnlyList<string> Carts)
{
    /// <summary>Die Aufstellung am Ende einer Nacht. Null, wenn nichts aufgestellt war.</summary>
    public static Layout? From(RunState state)
    {
        var layout = new Layout(
            [.. state.Machines.Select(m => new Placement(m.Key, m.ZoneKey))],
            [.. state.Carts.Select(c => c.ZoneKey).OfType<string>()]);
        return layout is { Machines.Count: 0, Carts.Count: 0 } ? null : layout;
    }

    /// <summary>Befehle, die diese Aufstellung wiederholen. Alle Bohrer laufen, auch wenn sie zuletzt aus waren.</summary>
    public IEnumerable<Command> Repeat(RunState state) =>
    [
        // Auf einem anderen Riesen gibt es manche Zone nicht, und auf mancher liegt er am Anfang.
        .. Machines.Where(m => state.IsOpen(m.Zone)).Select(m => new PlaceMachine(state.Tick, m.Machine, m.Zone)),
        .. state.Carts.Zip(Carts.Where(state.IsOpen), (cart, zone) => new SendCart(state.Tick, cart.Id, zone)),
    ];
}
