using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore.Random;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant;

/// <summary>Maschinen, Wagen, Goldhaufen und Lager. Liest nur den Zustand und rechnet keine Regeln.</summary>
public partial class MineView : Node3D
{
    /// <summary>Verkleinert alles außer Brom. Je kleiner, desto riesiger wirkt er.</summary>
    public const float Small = 0.25f;

    /// <summary>So viele Herzsteine sieht man höchstens in einer Zone liegen.</summary>
    private const int HeartsShown = 5;

    private static readonly Vector3 Storage = new(-2.9f, 0, 3.9f);

    // Plätze für Haufen, Maschinen und Adern je Zone: x und z auf dem Körper. Die Höhe kommt aus dem Modell.
    private static readonly Dictionary<string, (Vector2 Pile, Vector2[] Slots, Vector2[] Veins)> Layout = new()
    {
        ["brustkorb"] = (new(1.0f, 1.45f),
        [
            new(0.4f, 0.9f), new(1.1f, 0.8f), new(1.8f, 0.9f), new(-0.3f, 0.9f), new(0.75f, 0.3f), new(1.45f, 0.3f), new(0.05f, 0.4f),
            new(2.1f, 0.4f), new(-0.6f, 0.4f), new(1.1f, -0.2f), new(0.4f, -0.2f), new(1.8f, -0.2f),
        ],
        [new(0.1f, 1.55f), new(1.95f, 1.5f), new(-0.4f, 1.25f)]),
        // Vor den Wirbeln, dort bleibt Platz für die Maschinen. Haufen und Gleis liegen wie am Brustkorb.
        ["ruecken"] = (new(1.0f, 1.45f),
        [
            new(0.4f, 0.9f), new(1.1f, 0.8f), new(1.8f, 0.9f), new(-0.3f, 0.9f), new(0.75f, 0.3f), new(1.45f, 0.3f), new(0.05f, 0.4f),
            new(2.1f, 0.4f), new(-0.6f, 0.4f), new(1.1f, -0.1f), new(0.4f, -0.1f), new(1.8f, -0.1f),
        ],
        [new(0.1f, 1.55f), new(1.95f, 1.5f), new(-0.4f, 1.25f)]),
        ["schulter"] = (new(3.35f, 1.65f),
        [
            new(3.1f, 1.2f), new(3.6f, 1.2f), new(3.35f, 0.8f), new(3.9f, 0.9f), new(2.85f, 0.9f), new(3.7f, 0.5f),
        ],
        [new(2.75f, 1.75f), new(3.85f, 1.6f)]),
        ["hand"] = (new(-0.95f, 2.45f),
        [
            new(-1.2f, 2.1f), new(-0.85f, 2f), new(-1.5f, 1.95f), new(-1.2f, 1.75f), new(-1.5f, 2.3f),
        ],
        [new(-1.35f, 2.45f)]),
        ["bein"] = (new(-4.9f, 0.75f),
        [
            new(-4.9f, 0.4f), new(-4.4f, 0.4f), new(-5.4f, 0.4f), new(-4.65f, 0.15f), new(-5.15f, 0.15f), new(-3.95f, 0.35f), new(-5.8f, 0.35f),
            new(-4.2f, 0.1f),
        ],
        [new(-4.4f, 0.85f), new(-5.5f, 0.8f)]),
        ["herz"] = (new(1.5f, 0.06f), Row(1.05f, 1.95f, 5), [new(1.25f, 2.15f), new(1.8f, 2.2f)]),
        ["bart"] = (new(5.75f, 0.06f), Row(5.25f, 6.25f, 6), [new(5.45f, 1.05f), new(6.1f, 1.0f)]),
        ["zopf"] = (new(5.75f, 2.5f),
        [
            new(5.25f, 2.35f), new(6.3f, 2.35f), new(6.75f, 2.2f), new(5.5f, 2.25f), new(6.05f, 2.25f), new(6.55f, 2.05f),
        ],
        [new(5.45f, 2.6f), new(6.4f, 2.6f)]),
        ["augen"] = (new(7.4f, 0.06f), Row(7.0f, 7.75f, 5), [new(7.15f, 2.3f), new(7.6f, 2.25f)]),
        ["ohr"] = (new(5.8f, 0.6f),
        [
            new(5.75f, 0.25f), new(6.05f, 0.3f), new(6.3f, 0.4f), new(5.95f, 0.05f), new(6.25f, 0.05f),
        ],
        [new(5.6f, 0.5f), new(6.1f, 0.6f)]),
    };

    // Zonen an der Flanke haben ein Brett: Höhe und wie weit es nach links und rechts reicht. Alle Plätze dort zählen in z von der Mitte des Bretts,
    // bei den Adern ist die zweite Zahl die Höhe an der Haut.
    private static readonly Dictionary<string, (float Y, float Left, float Right)> Shelves = new()
    {
        ["herz"] = (1.75f, 0.95f, 2.05f), ["bart"] = (0.6f, 5.15f, 6.35f), ["augen"] = (1.9f, 6.9f, 7.85f),
    };

    private readonly Dictionary<string, float> _shelves = [];

    // Hier steht der Mast der Seilbahn, neben dem Haufen und frei von Adern.
    private static readonly Dictionary<string, Vector2> Masts = new()
    {
        ["brustkorb"] = new(0.5f, 1.2f), ["ruecken"] = new(0.5f, 1.2f), ["schulter"] = new(3.0f, 1.45f), ["hand"] = new(-0.7f, 2.3f), ["bein"] = new(-4.15f, 0.6f),
        ["herz"] = new(1.02f, 0), ["bart"] = new(5.2f, 0), ["zopf"] = new(6.95f, 2.25f), ["augen"] = new(7.8f, 0), ["ohr"] = new(6.3f, 0.6f),
    };

    private readonly Dictionary<string, Vector3> _masts = [];
    private readonly Dictionary<string, (Vector3 Pile, Vector3[] Slots, Vector3[] Veins)> _places = [];
    private readonly Dictionary<string, Node3D> _piles = [];
    private readonly Dictionary<string, Node3D> _crystals = [];
    private readonly Dictionary<int, Node3D> _cartCrystals = [];
    private readonly Dictionary<int, Node3D> _cartHearts = [];
    private readonly Dictionary<string, Node3D[]> _hearts = [];
    private readonly Dictionary<string, Node3D> _fallen = [];
    private readonly Dictionary<int, Node3D> _machines = [];
    private readonly Dictionary<int, int> _slots = [];
    private readonly Dictionary<int, Node3D> _carts = [];
    private readonly Dictionary<int, Node3D> _veins = [];
    private readonly List<Flight> _flights = [];
    private readonly WorksView _works = new();
    private readonly RopeView _ropes = new();
    // Nur angelegt, wenn es sie gibt: Knoten, die nie im Baum hängen, lassen das exportierte Spiel beim Beenden abstürzen.
    private ChamberView? _chamber;
    private int _nuggets;
    private bool _cleared;
    private Node3D? _pillow;
    private GiantView _giant = null!;
    private float _time;

    /// <summary>Ein voller Kübel der Seilbahn ist am Lager.</summary>
    public event Action? BucketArrived;

    /// <summary>Etwas fliegt im Bogen und verschwindet eine Sekunde nach der Landung. Mit Free wird es dann auch gelöscht.</summary>
    private sealed record Flight(Node3D Node, Vector3 From, Vector3 To, float Height, float Start, float Seconds, bool Free);

    /// <param name="hasHorn">Das Horn ist gekauft und wirkt auf diesem Riesen, er hat also eine Herzkammer.</param>
    public void Setup(GiantView giant, RunState state, bool hasHorn)
    {
        _giant = giant;
        foreach (var (zone, shelf) in Shelves)
        {
            // So weit vor der Haut, dass nichts darin steckt.
            _shelves[zone] = Enumerable.Range(0, 9).Select(i => giant.FrontAt(zone, Mathf.Lerp(shelf.Left, shelf.Right, i / 8f), shelf.Y + 0.05f)).Where(float.IsFinite).Max() + 0.12f;
        }

        var storage = Load("lager");
        storage.Position = Storage;
        foreach (var zone in state.Unsecured.Keys)
        {
            _places[zone] = (Stand(zone, Layout[zone].Pile), Layout[zone].Slots.Select(p => Stand(zone, p)).ToArray(), Layout[zone].Veins.Select(p =>
                Shelves.ContainsKey(zone) ? new Vector3(p.X, p.Y, Mathf.Max(giant.FrontAt(zone, p.X, p.Y), _shelves[zone] - 0.3f)) : Stand(zone, p)).ToArray());
            _masts[zone] = Stand(zone, Masts[zone]);
            _piles[zone] = Load("haufen");
            AddChild(_crystals[zone] = Look.Crystals());
            if (Session.Full)
            {
                _hearts[zone] = [.. Enumerable.Range(0, HeartsShown).Select(_ => Load("herzstein"))];
                _fallen[zone] = Load("haufen");
            }
        }

        AddChild(_works);
        AddChild(_ropes);
        var tops = _places.ToDictionary(p => p.Key, p => p.Value.Pile + new Vector3(0, 0, 0.12f));
        if (hasHorn)
        {
            AddChild(_chamber = new ChamberView());
            _chamber.Setup(giant);
            tops[Chamber.Zone] = _chamber.Mouth;
        }

        _ropes.Setup(Storage + new Vector3(-0.42f, 0, -0.1f));
        _ropes.Arrived += () => BucketArrived?.Invoke();
        _works.Setup(giant, tops, Storage.X + 0.3f);
        foreach (var zone in state.Unsecured.Keys.Where(Shelves.ContainsKey))
        {
            _works.Shelf(zone, new Vector3(Shelves[zone].Left, Shelves[zone].Y, _shelves[zone]), new Vector3(Shelves[zone].Right, Shelves[zone].Y, _shelves[zone]));
        }

        foreach (var cart in state.Carts)
        {
            var node = _carts[cart.Id] = Load("wagen");
            var crystals = _cartCrystals[cart.Id] = Look.Crystals();
            node.AddChild(crystals);
            (crystals.Position, crystals.Scale) = (new Vector3(0, 0.42f, 0), Vector3.One * 0.62f);
            if (Session.Full)
            {
                var heart = _cartHearts[cart.Id] = Look.Load("herzstein");
                node.AddChild(heart);
                (heart.Position, heart.Scale) = (new Vector3(0, 0.55f, 0.1f), Vector3.One * 0.8f);
            }
        }
    }

    /// <summary>Fünf bis sechs Plätze nebeneinander auf einem Brett.</summary>
    private static Vector2[] Row(float left, float right, int count) =>
        [.. Enumerable.Range(0, count).Select(i => new Vector2(Mathf.Lerp(left, right, (float)i / (count - 1)), -0.05f))];

    /// <summary>Standplatz in einer Zone, in Ruhelage: auf dem Körper oder auf dem Brett davor.</summary>
    public Vector3 Stand(string zone, Vector2 at) => Shelves.TryGetValue(zone, out var shelf)
        ? new Vector3(at.X, shelf.Y, _shelves[zone] + at.Y) : new Vector3(at.X, _giant.HeightAt(zone, at.X, at.Y) - 0.01f, at.Y);

    /// <summary>Mitte einer Zone. Die Demo kennt die Hand nicht als Zone, sie greift dort trotzdem zu.</summary>
    public Vector3 ZoneCenter(string zone) => zone == Chamber.Zone ? _chamber!.Center : !_places.ContainsKey(zone) ? new Vector3(0, 0.6f, 2.6f) : _giant.Follow(zone, _places[zone].Slots[zone switch { "schulter" => 2, "hand" => 0, "herz" or "bart" or "augen" => 2, _ => 1 }]);

    /// <summary>Wo die Ader mit dieser Nummer liegt oder liegen würde.</summary>
    public Vector3 VeinPosition(string zone, int id) => _giant.Follow(zone, _places[zone].Veins[id % _places[zone].Veins.Length]);

    /// <summary>Ob die Maschine schon gezeigt wird. Eine eben gesetzte erscheint erst im nächsten Bild.</summary>
    public bool Has(int id) => _machines.ContainsKey(id);

    public Vector3 MachinePosition(int id) => _machines[id].GlobalPosition + Vector3.Up * 0.35f * Small;

    public Vector3 CartPosition(int id) => _carts[id].GlobalPosition + Vector3.Up * 0.25f * Small;

    /// <summary>Goldbrocken regnen auf den Haufen einer Zone: Die Elster lässt ihre Beute fallen.</summary>
    public void Sprinkle(string zone, Vector3 from, double amount)
    {
        for (var i = Mathf.Clamp((int)(amount / 12), 5, 22); i > 0; i--)
        {
            Fly(Nugget(), from + new Vector3(Roll("x") * 0.4f, 0.2f, 0), _giant.Follow(zone, _places[zone].Pile) + new Vector3(Roll("to") * 0.5f, 0.05f, Roll("z") * 0.3f),
                0.4f + Roll("up") * 0.3f, 0.25f * (Roll("late") + 0.5f), 0.7f, free: true);
        }
    }

    private float Roll(string axis) => (float)StableHash.Unit(0, _nuggets, axis) - 0.5f;

    private MeshInstance3D Nugget()
    {
        _nuggets++;
        var nugget = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.045f, Height = 0.08f, RadialSegments = 5, Rings = 2 },
            MaterialOverride = Look.Material("gold", new Color(1, 0.66f, 0.08f)),
        };
        AddChild(nugget);
        return nugget;
    }

    /// <summary>Goldbrocken fallen aus einer Zone auf den Boden.</summary>
    public void Spill(string zone, double amount)
    {
        var from = _giant.Follow(zone, _places[zone].Pile);
        for (var i = Mathf.Clamp((int)(amount / 8), 3, 18); i > 0; i--)
        {
            Fly(Nugget(), from + new Vector3(Roll("x") * 0.5f, 0.1f, 0), new Vector3(from.X + Roll("to") * 2.4f, 0.06f, 3.1f + Roll("z")),
                0.5f + Roll("up") * 0.5f, 0.15f * (Roll("late") + 0.5f), 0.9f, free: true);
        }
    }

    /// <summary>Er dreht sich um: Was auf der alten Seite stand, rutscht hinunter ins Lager.</summary>
    public void Slide(IEnumerable<Core.Mining.Machine> slid)
    {
        _slots.Clear(); // Wer oben bleibt, sucht sich auf der neuen Seite einen Platz.
        foreach (var machine in slid)
        {
            if (_machines.Remove(machine.Id, out var node))
            {
                _ropes.Remove(machine.Id);
                Fly(node, node.Position, Storage + new Vector3(0, 0.3f, 0.3f), 1.6f, machine.Id % 8 * 0.06f, 1.1f, free: true);
            }
        }
    }

    /// <summary>Das Horn: Alle Maschinen springen heil ins Lager, was noch oben liegt, fällt herunter. Nur die Wagen fahren weiter.</summary>
    public void OpenChamber(RunState state)
    {
        Slide(state.Machines);
        _ropes.Collapse();
        foreach (var (zone, gold) in state.Unsecured.Where(z => z.Value > 0 && z.Key != Chamber.Zone))
        {
            Spill(zone, gold);
        }
    }

    /// <summary>Kissen vor seinem Bauch. Hat er sich darauf gedreht, liegt es platt unter ihm.</summary>
    private void ShowPillow(RunState state, float delta)
    {
        if (!state.Giant.Turn.Forced && _pillow is null)
        {
            return;
        }

        if (_pillow is null)
        {
            _pillow = new Node3D();
            AddChild(_pillow);
            foreach (var (x, color) in new[] { (-0.75f, "wolle"), (0.75f, "wolle"), (0f, "kissen") })
            {
                _pillow.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.8f, Height = 0.62f, RadialSegments = 12, Rings = 6 }, Position = new Vector3(x, 0.24f, 0),
                    MaterialOverride = Look.Material(color, color == "kissen" ? new Color(0.62f, 0.26f, 0.24f) : new Color(0.86f, 0.80f, 0.68f)),
                });
            }
        }

        var under = !state.Giant.Turn.Forced;
        var follow = under ? 1 - Mathf.Exp(-5 * delta) : 1;
        _pillow.Position = _pillow.Position.Lerp(new Vector3(1.0f, 0, under ? 1.5f : 2.35f), follow);
        _pillow.Scale = _pillow.Scale.Lerp(new Vector3(1, under ? 0.6f : 1, under ? 1.2f : 0.7f), follow);
    }

    /// <summary>Ob man die Zone gerade sieht. Während er sich dreht, ist seine Mitte leer.</summary>
    private bool Shows(RunState state, string zone) => state.IsOpen(zone) && !(zone is "brustkorb" or "ruecken" or "herz" && _giant.Rolling);

    /// <summary>Brom steht auf: Maschinen springen heil ins Lager, was noch oben liegt, fällt herunter.</summary>
    public void Clear(RunState state)
    {
        _cleared = true;
        _works.Collapse();
        _ropes.Collapse();
        foreach (var machine in state.Machines.Where(m => _machines.ContainsKey(m.Id)))
        {
            Fly(_machines[machine.Id], _machines[machine.Id].Position, Storage + new Vector3(0, 0.3f, 0.3f), 2.2f, machine.Id % 8 * 0.07f, 1.1f);
        }

        foreach (var cart in state.Carts.Where(c => c.IsDriving))
        {
            Fly(_carts[cart.Id], _carts[cart.Id].Position, Parked(cart), 1.2f, 0, 0.9f);
        }

        foreach (var (zone, gold) in state.Unsecured.Where(z => z.Value > 0 && state.Chamber is null))
        {
            Spill(zone, gold);
        }

        foreach (var node in _piles.Values.Concat(_crystals.Values).Concat(_veins.Values).Concat(_fallen.Values).Concat(_hearts.Values.SelectMany(h => h)))
        {
            node.Visible = false;
        }
    }

    /// <summary>Boden unter einer Zone. Dorthin fällt das Gold beim Zucken, und dort steht der Sammler.</summary>
    private Vector3 Below(string zone) => new(_places[zone].Pile.X, 0, 3.15f);

    private void Fly(Node3D node, Vector3 from, Vector3 to, float height, float delay, float seconds, bool free = false) =>
        _flights.Add(new Flight(node, from, to, height, _time + delay, seconds, free));

    private void MoveFlights()
    {
        foreach (var f in _flights.ToArray())
        {
            var way = Mathf.Clamp((_time - f.Start) / f.Seconds, 0, 1);
            f.Node.Position = f.From.Lerp(f.To, way) + Vector3.Up * f.Height * 4 * way * (1 - way);
            f.Node.Rotation = new Vector3(0, 0, way * Mathf.Tau);
            if (_time > f.Start + f.Seconds + 1)
            {
                f.Node.Visible = false;
                if (f.Free)
                {
                    f.Node.QueueFree();
                }

                _flights.Remove(f);
            }
        }
    }

    /// <summary>Jede Maschine behält ihren Platz, auch wenn eine andere aufgenommen wird.</summary>
    private Vector3 SlotOf(Core.Mining.Machine machine, RunState state)
    {
        if (!_slots.TryGetValue(machine.Id, out var slot))
        {
            var taken = state.Machines.Where(m => m.ZoneKey == machine.ZoneKey && _slots.ContainsKey(m.Id)).Select(m => _slots[m.Id]).ToHashSet();
            slot = _slots[machine.Id] = Enumerable.Range(0, taken.Count + 1).First(i => !taken.Contains(i));
        }

        var slots = _places[machine.ZoneKey].Slots;
        // Sind alle Plätze belegt, rückt die nächste Reihe etwas zur Seite.
        return slots[slot % slots.Length] + new Vector3(0.13f, 0, 0.1f) * (slot / slots.Length);
    }

    /// <param name="beat">Wie weit es bis zum nächsten Herzschlag ist, 0 bis 1.</param>
    /// <param name="pulse">Schein des Herzschlags, 1 beim Schlag.</param>
    /// <param name="choosing">Eine Maschine oder ein Wagen ist gewählt, dann treten die Wege hervor.</param>
    public void Show(RunState state, float tickFraction, float delta, float beat, float pulse, bool choosing)
    {
        _ropes.Fade(_works.Fade(choosing, delta));
        _time += delta;
        MoveFlights();
        _chamber?.Show(state, delta, pulse);
        if (_cleared)
        {
            return;
        }

        foreach (var gone in _machines.Keys.Except(state.Machines.Select(m => m.Id)).ToArray())
        {
            _machines[gone].QueueFree();
            _machines.Remove(gone);
            _ropes.Remove(gone);
        }

        ShowVeins(state);
        ShowPillow(state, delta);
        _works.Animate(delta, zone => state.Machines.Any(m => m.ZoneKey == zone && m.On), state.Evacuation is not null, state.IsOpen);
        foreach (var machine in state.Chamber is null ? state.Machines : [])
        {
            if (!_machines.TryGetValue(machine.Id, out var node))
            {
                node = _machines[machine.Id] = Load(machine.Key);
            }

            node.Visible = machine.Key == "sammler" || Shows(state, machine.ZoneKey);
            if (machine.Key == "seilbahn")
            {
                node.Position = _giant.Follow(machine.ZoneKey, _masts[machine.ZoneKey]);
                _ropes.Show(machine.Id, node, state.Unsecured[machine.ZoneKey] + state.Crystals[machine.ZoneKey] > 0 && state.ClosedZone != machine.ZoneKey, delta);
                continue;
            }

            if (machine.Key == "sammler")
            {
                var full = state.Fallen[machine.ZoneKey] > 0;
                node.Position = Below(machine.ZoneKey) + new Vector3(0.28f, 0, 0.12f);
                ((Node3D)node.FindChild("Rechen", true, false)).Rotation = new Vector3(full ? 0.35f * Mathf.Sin(_time * 5 + machine.Id) : 0, 0, 0);
                node.Rotation = new Vector3(0, -0.7f, 0);
                continue;
            }

            node.Position = _giant.Follow(machine.ZoneKey, SlotOf(machine, state));
            var working = machine.On && state.Evacuation is null && state.ClosedZone != machine.ZoneKey;
            if (machine.Key == "bohrer")
            {
                var bit = (Node3D)node.FindChild("Spitze", true, false);
                if (working)
                {
                    bit.RotateY(delta * 14);
                    node.Position += Vector3.Up * Mathf.Sin(_time * 40) * 0.006f;
                }

                // Ausgeschaltete Bohrer ziehen die Spitze ein und kippen, damit man den Zustand von weitem sieht.
                node.Rotation = new Vector3(0, 0, machine.On ? 0 : 0.35f);
            }
            else if (machine.Key == "taktbohrer")
            {
                // Hebt sich zwischen den Schlägen und fällt genau mit dem Herzen.
                var lift = !working ? 0 : beat < 0.85f ? Mathf.SmoothStep(0, 1, beat / 0.85f) : 1 - Mathf.Pow((beat - 0.85f) / 0.15f, 2);
                ((Node3D)node.FindChild("Ramme", true, false)).Position = new Vector3(0, 0.5f + 0.34f * lift, 0);
                node.Rotation = new Vector3(0, 0, machine.On ? 0 : 0.35f);
            }
            else if (machine.Key == "klemmkeil")
            {
                node.Rotation = new Vector3(0, 0, machine.On ? 0 : 1.35f); // Zerbrochen liegt er da.
            }
            else if (working && machine.Key == "hacke")
            {
                var pick = (Node3D)node.FindChild("Pickel", true, false);
                pick.Rotation = new Vector3(0, 0, -0.55f + 0.75f * Mathf.Sin(_time * 6 + machine.Id));
            }
        }

        foreach (var (zone, pile) in _piles)
        {
            // Größe zeigt die Menge, eine Zahl gibt es mit Absicht nicht. Rauminhalt wächst mit dem Gold.
            var size = Mathf.Pow((float)state.Unsecured[zone] / 25, 1 / 3f);
            pile.Visible = size > 0.15f && Shows(state, zone);
            pile.Scale = Vector3.One * Small * Mathf.Clamp(size, 0.15f, 3.2f);
            pile.Position = _giant.Follow(zone, _places[zone].Pile);

            // Kristalle ragen vorn aus dem Haufen, auch sie nur als Menge und nicht als Zahl.
            var crystals = _crystals[zone];
            var much = Mathf.Pow((float)state.Crystals[zone] / 12, 1 / 3f);
            crystals.Visible = much > 0.25f && Shows(state, zone);
            crystals.Scale = Vector3.One * Small * Mathf.Clamp(much, 0.25f, 2.4f);
            crystals.Position = pile.Position + new Vector3(0, 0, 0.35f * pile.Scale.Z * (pile.Visible ? 1 : 0));
        }

        foreach (var (zone, pile) in _fallen)
        {
            var size = Mathf.Pow((float)state.Fallen[zone] / 25, 1 / 3f);
            (pile.Visible, pile.Scale, pile.Position) = (size > 0.15f, Vector3.One * Small * Mathf.Clamp(size, 0.15f, 2.6f), Below(zone));
        }

        foreach (var (zone, hearts) in _hearts)
        {
            // Im Halbkreis vor dem Haufen, im Takt des Herzens.
            for (var i = 0; i < hearts.Length; i++)
            {
                hearts[i].Visible = i < state.Hearts[zone] && Shows(state, zone);
                hearts[i].Position = _giant.Follow(zone, _places[zone].Pile) + new Vector3(0.24f * (i % 2 == 0 ? i / 2 : -(i + 1) / 2), 0.04f, 0.30f - 0.03f * i);
                hearts[i].Scale = Vector3.One * Small * (1.25f + 0.25f * Mathf.Exp(-beat * 5));
            }
        }

        foreach (var cart in state.Carts)
        {
            var node = _carts[cart.Id];
            if (cart.IsDriving)
            {
                var way = Mathf.Clamp((state.Tick - 1 + tickFraction - cart.StartTick) / (cart.DueTick - cart.StartTick), 0, 1);
                var down = cart.Phase == CartPhase.Returning;
                _works.Drive(cart.Id, node, cart.RouteZone!, down, down ? 1 - way : way, Parked(cart));
            }
            else
            {
                _works.Park(cart.Id, node, Parked(cart));
            }

            ((Node3D)node.FindChild("Ladung", true, false)).Visible = cart.Load > 0;
            _cartCrystals[cart.Id].Visible = cart.Crystals >= 0.5;
            if (_cartHearts.TryGetValue(cart.Id, out var heart))
            {
                heart.Visible = cart.Hearts > 0;
            }
        }
    }

    private void ShowVeins(RunState state)
    {
        foreach (var gone in _veins.Keys.Except(state.Veins.Select(v => v.Id)).ToArray())
        {
            _veins[gone].QueueFree();
            _veins.Remove(gone);
        }

        foreach (var vein in state.Veins)
        {
            if (!_veins.TryGetValue(vein.Id, out var node))
            {
                node = _veins[vein.Id] = vein.IsCrystal ? Look.Crystals() : Load("ader");
                if (vein.IsCrystal)
                {
                    AddChild(node);
                }

                node.Rotation = new Vector3(vein.IsCrystal ? 0.35f : 0.9f, 0, 0); // Zur Kamera geneigt, sie sitzt auf der Flanke.
                node.Scale = Vector3.Zero;
            }

            // Platzt auf, pulsiert und schließt sich in den letzten drei Sekunden sichtbar.
            var left = (float)GiantCore.SimTime.ToSeconds(vein.EndTick - state.Tick);
            var size = 2.2f * Small * Mathf.Clamp(left / 3, 0.05f, 1) * (1 + 0.07f * Mathf.Sin(_time * 5));
            node.Scale = node.Scale.Lerp(Vector3.One * size, 0.2f);
            node.Position = VeinPosition(vein.ZoneKey, vein.Id);
            node.Visible = Shows(state, vein.ZoneKey);
        }
    }

    private static Vector3 Parked(Cart cart) =>
        Storage + new Vector3(0.4f + 0.21f * ((cart.Id - 1) % 6), 0, 0.1f + 0.19f * ((cart.Id - 1) / 6));

    private Node3D Load(string model)
    {
        var node = Look.Load(model, Session.Profile.Upgrades.Any(u => Session.Data.Upgrades.GetValueOrDefault(u)?.Stat is { } stat && stat == (model == "taktbohrer" ? "look.bohrer" : $"look.{model}")));
        node.Scale = Vector3.One * Small;
        AddChild(node);
        return node;
    }
}
