using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>
/// Wege an Brom hinauf: Gleise am Boden, Fördertürme mit Hebebühnen, Hängebrücken und Leitern mit Bergleuten.
/// Nur Anzeige. Wie lange ein Wagen braucht, entscheidet der Kern, hier wird die Zeit auf den Weg verteilt.
/// </summary>
public partial class WorksView : Node3D
{
    // Bausteine sind im Modell 2 m lang oder hoch, im Spiel so lang:
    private const float Piece = 2 * MineView.Small;
    private const float Shaft = 0.5f * MineView.Small;

    // Hin- und Rückgleis liegen nebeneinander, z zur Kamera.
    private const float OutTrack = 3.32f, BackTrack = 3.52f;
    private const float ClimbSeconds = 9;

    // Fuß des Turms je Zone (x, z). Der Turm an der Schulter lässt das Zeichen auf dem Arm frei. Die Hand liegt tief, dort reicht eine Rampe.
    private static readonly Dictionary<string, Vector2> Feet = new()
    {
        ["brustkorb"] = new(0.45f, 2.95f), ["ruecken"] = new(0.45f, 2.95f), ["schulter"] = new(2.35f, 2.6f), ["bein"] = new(-4.45f, 1.75f), ["hand"] = new(-0.35f, 3.2f),
        ["ohr"] = new(4.75f, 2.75f), ["bart"] = new(5.7f, 3.2f), ["zopf"] = new(5.7f, 3.2f), ["herz"] = new(1.45f, 3.2f), ["augen"] = new(7.9f, 3.1f), [Core.Run.Chamber.Zone] = new(0.95f, 3.25f),
    };

    // Dort führt kein Turm hinauf: eine Rampe, und wo es steil ist, ein Seil. Mehr Türme würden sein Gesicht verdecken.
    private static readonly HashSet<string> Ramps = ["hand", "bart", "zopf", Core.Run.Chamber.Zone], Lines = ["herz", "augen"];

    // Leitern: Zone, der die Spitze folgt, Fuß (x, z), Körperteil unter dem Fuß oder null für den Boden, Spitze (x, z).
    private static readonly (string Zone, Vector2 Foot, string? On, Vector2 Top)[] Ladders =
    [
        ("schulter", new(1.55f, 2.85f), null, new(1.55f, 2.3f)),
        ("brustkorb", new(1.75f, 1.95f), "schulter", new(1.75f, 1.45f)),
        ("ruecken", new(1.75f, 1.95f), "schulter", new(1.75f, 1.45f)),
        ("schulter", new(4.2f, 2.0f), null, new(4.1f, 1.25f)),
        ("bein", new(-5.35f, 1.6f), null, new(-5.35f, 0.95f)),
    ];

    private readonly Dictionary<string, Route> _routes = [];
    private readonly List<(string Zone, Vector3 Foot, string? On, Vector3 Top, Node3D Node, Node3D Climber)> _ladders = [];
    private readonly List<(string Zone, Vector3 From, Vector3 To, Node3D Node)> _shelves = [];
    private readonly List<Node3D> _wheels = [];
    private readonly Dictionary<int, Node3D> _stages = [];
    private GiantView _giant = null!;
    private Func<string, bool> _open = _ => true;
    private float _time, _pale = 1, _shownPale = -1;
    private GeometryInstance3D[] _ways = [];

    private sealed record Route(Vector3 Foot, float Height, Vector3 Top, Node3D? Tower, Node3D Bridge);

    /// <param name="tops">Je Zone der Ruhepunkt, an dem die Wagen laden.</param>
    /// <param name="depot">Wo die Gleise beginnen.</param>
    public void Setup(GiantView giant, IReadOnlyDictionary<string, Vector3> tops, float depot)
    {
        _giant = giant;
        foreach (var (zone, top) in tops)
        {
            var foot = new Vector3(Feet[zone].X, 0, Feet[zone].Y);
            var height = Ramps.Contains(zone) || Lines.Contains(zone) ? 0 : top.Y;
            _routes[zone] = new Route(foot, height, top, height > 0 ? Tower(foot, height) : null, Lines.Contains(zone) ? Line() : Chain("steg", foot.DistanceTo(top with { Y = foot.Y + top.Y - height })));
            foreach (var side in zone is "ruecken" or Core.Run.Chamber.Zone ? [] : new[] { -Shaft, Shaft }) // Dort liegt schon das Gleis zum Brustkorb.
            {
                Track(new Vector3(foot.X + side, 0, foot.Z), new Vector3(foot.X + side, 0, side < 0 ? OutTrack : BackTrack));
            }
        }

        var (left, right) = (Math.Min(depot, _routes.Values.Min(r => r.Foot.X) - Shaft), Math.Max(depot, _routes.Values.Max(r => r.Foot.X) + Shaft));
        foreach (var z in new[] { OutTrack, BackTrack })
        {
            Track(new Vector3(left, 0, z), new Vector3(right, 0, z));
        }

        foreach (var (zone, foot, on, tip) in Ladders.Where(l => tops.ContainsKey(l.Zone) && (l.On is null || tops.ContainsKey(l.On)) && !(l.On is not null && l.Zone == "brustkorb" && tops.ContainsKey("herz")))) // Dort hängt sonst das Brett.
        {
            var from = new Vector3(foot.X, on is null ? 0 : giant.HeightAt(on, foot.X, foot.Y), foot.Y);
            var to = new Vector3(tip.X, giant.HeightAt(zone, tip.X, tip.Y), tip.Y);
            var climber = Add("hacke", this);
            ((Node3D)climber.FindChild("Pickel", true, false)).Visible = false;
            _ladders.Add((zone, from, on, to, Chain("leiter", from.DistanceTo(to)), climber));
        }

        _ways = [.. _routes.Values.SelectMany(r => new[] { r.Tower, r.Bridge }).OfType<Node3D>().Concat(_ladders.Select(l => l.Node)).SelectMany(Parts)];
    }

    internal static IEnumerable<GeometryInstance3D> Parts(Node3D node) =>
        node.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<GeometryInstance3D>();

    /// <summary>Türme, Brücken und Leitern treten zurück, solange nichts gewählt ist. Dann sieht man den Riesen und was auf ihm geschieht.</summary>
    /// <returns>Wie blass sie gerade sind, für die Seile.</returns>
    public float Fade(bool choosing, float delta)
    {
        _pale = Mathf.MoveToward(_pale, choosing ? 0 : 1, delta * 3);
        if (!Mathf.IsEqualApprox(_pale, _shownPale))
        {
            _shownPale = _pale;
            foreach (var way in _ways)
            {
                way.SetInstanceShaderParameter("pale", _pale);
            }
        }

        return _pale;
    }

    /// <param name="busy">Zonen, in denen gearbeitet wird. Nur dort klettert jemand.</param>
    /// <param name="open">Zonen, auf denen er gerade nicht liegt. Zu den anderen führt kein Weg.</param>
    public void Animate(float delta, Func<string, bool> busy, bool evacuating, Func<string, bool> open)
    {
        _time += delta;
        _open = open;
        foreach (var wheel in _wheels)
        {
            wheel.RotateZ(-delta * 2.2f);
        }

        foreach (var (zone, route) in _routes)
        {
            Stretch(route.Bridge, BridgeStart(route), _giant.Follow(zone, route.Top), Vector3.Up, true);
            route.Bridge.Visible = open(zone);
            if (route.Tower is { } tower)
            {
                tower.Visible = open(zone);
            }
        }

        foreach (var (zone, from, to, node) in _shelves)
        {
            Stretch(node, _giant.Follow(zone, from), _giant.Follow(zone, to), Vector3.Up, true);
            node.Visible = open(zone);
        }

        for (var i = 0; i < _ladders.Count; i++)
        {
            var (zone, rest, on, tip, node, climber) = _ladders[i];
            var (from, to) = (on is null ? rest : _giant.Follow(on, rest), _giant.Follow(zone, tip));
            Stretch(node, from, to, Vector3.Back, false);
            node.Visible = open(zone);
            climber.Visible = open(zone) && busy(zone) && !evacuating;
            // Hinauf, oben kurz stehen, hinunter, unten kurz stehen. Jeder zu seiner Zeit.
            var t = (_time / ClimbSeconds + i * 0.37f) % 2;
            var way = Mathf.Clamp(t < 1 ? t * 1.25f : (2 - t) * 1.25f, 0.02f, 0.95f);
            var climbs = way is > 0.02f and < 0.95f;
            climber.Position = from.Lerp(to, way) + new Vector3(0, -0.02f, 0.05f);
            climber.Rotation = new Vector3(0, Mathf.Pi, climbs ? Mathf.Sin(_time * 9 + i) * 0.13f : 0);
        }
    }

    /// <summary>Brett vor der Flanke, auf dem Maschinen stehen. Es bewegt sich mit ihm.</summary>
    public void Shelf(string zone, Vector3 from, Vector3 to) => _shelves.Add((zone, from, to, Chain("steg", from.DistanceTo(to))));

    /// <summary>Setzt einen Wagen auf seinen Weg und, solange er im Turm ist, auf eine Hebebühne.</summary>
    /// <param name="way">0 am Lager, 1 an der Ladestelle.</param>
    public void Drive(int id, Node3D cart, string zone, bool down, float way, Vector3 parked)
    {
        // Wer noch zu einer Zone unterwegs ist, auf der er jetzt liegt, nimmt den Weg zur neuen Seite, nach dem Horn den zur Herzkammer.
        zone = _open(zone) ? zone : _routes.Keys.First(z => z is "brustkorb" or "ruecken" or Core.Run.Chamber.Zone && _open(z));
        var route = _routes[zone];
        var side = route.Tower is null ? 0 : down ? Shaft : -Shaft;
        var track = down ? BackTrack : OutTrack;
        var foot = route.Foot + new Vector3(side, 0, 0);
        var deck = foot + Vector3.Up * route.Height;
        Vector3[] path = [parked, parked with { Z = track }, foot with { Z = track }, foot, deck, BridgeStart(route), _giant.Follow(zone, route.Top)];
        var left = way * path.Zip(path.Skip(1), (a, b) => a.DistanceTo(b)).Sum();
        var part = 0;
        while (part < path.Length - 2 && left > path[part].DistanceTo(path[part + 1]))
        {
            left -= path[part].DistanceTo(path[part + 1]);
            part++;
        }

        var (from, to) = (path[part], path[part + 1]);
        var length = from.DistanceTo(to);
        cart.Position = (length < 0.001f ? to : from.Lerp(to, Math.Min(1, left / length))) + Vector3.Up * 0.02f;
        var across = part is 0 or 2 or 3 or 4 or 5;
        cart.Rotation = new Vector3(0, Mathf.LerpAngle(cart.Rotation.Y, across ? Mathf.Pi / 2 : 0, 0.25f), 0);
        Stage(id, part == 3 && route.Tower is not null, cart.Position);
    }

    public void Park(int id, Node3D cart, Vector3 parked)
    {
        (cart.Position, cart.Rotation) = (parked, Vector3.Zero);
        Stage(id, false, parked);
    }

    /// <summary>Brom steht auf: Türme kippen nach vorn, Brücken und Leitern stürzen ab.</summary>
    public void Collapse()
    {
        foreach (var stage in _stages.Values)
        {
            stage.Visible = false;
        }

        foreach (var (route, i) in _routes.Values.Select((r, i) => (r, i)))
        {
            if (route.Tower is { } tower)
            {
                CreateTween().TweenProperty(tower, "rotation:x", Mathf.Pi / 2 * (i % 2 == 0 ? 0.97f : 0.94f), 1.1).SetDelay(0.25 + 0.2 * i)
                    .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            }

            Drop(route.Bridge, 0.1 * i);
        }

        foreach (var (shelf, i) in _shelves.Select((s, i) => (s, i)))
        {
            Drop(shelf.Node, 0.15 * i);
        }

        foreach (var (ladder, i) in _ladders.Select((l, i) => (l, i)))
        {
            ladder.Climber.Visible = false;
            Drop(ladder.Node, 0.12 * i);
        }
    }

    private void Drop(Node3D node, double delay)
    {
        var tween = CreateTween();
        tween.TweenProperty(node, "position:y", 0.03f, 0.55).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => node.Visible = false));
    }

    private static Vector3 BridgeStart(Route route) =>
        route.Tower is null ? route.Foot : route.Foot + new Vector3(0, route.Height, -0.45f * MineView.Small);

    private void Stage(int id, bool visible, Vector3 at)
    {
        if (!_stages.TryGetValue(id, out var stage))
        {
            stage = _stages[id] = Add("buehne", this);
        }

        (stage.Visible, stage.Position) = (visible, at);
    }

    private Node3D Tower(Vector3 foot, float height)
    {
        var tower = new Node3D { Position = foot };
        AddChild(tower);
        var floors = Math.Max(1, Mathf.RoundToInt(height / Piece));
        for (var i = 0; i < floors; i++)
        {
            var floor = Add("turm", tower);
            floor.Position = new Vector3(0, i * height / floors, 0);
            floor.Scale = new Vector3(MineView.Small, height / floors / 2, MineView.Small);
        }

        var head = Add("turmkopf", tower);
        head.Position = new Vector3(0, height, 0);
        _wheels.Add((Node3D)head.FindChild("Seilrad", true, false));
        return tower;
    }

    /// <summary>Gespanntes Seil der Länge 1, daran hängt sich der Wagen ein.</summary>
    private Node3D Line()
    {
        var line = new Node3D();
        AddChild(line);
        line.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1, 0.022f, 0.022f) }, Position = new Vector3(0.5f, 0, 0), MaterialOverride = Look.Material("seil", new Color(0.80f, 0.68f, 0.46f)),
        });
        return line;
    }

    /// <summary>Gleis auf dem Boden, aus ganzen Stücken leicht gestaucht.</summary>
    private void Track(Vector3 from, Vector3 to) => Stretch(Chain("gleis", from.DistanceTo(to)), from, to, Vector3.Up, true);

    /// <summary>Reiht Bausteine zu einer Kette der Länge 1 auf. <see cref="Stretch"/> spannt sie zwischen zwei Punkte.</summary>
    private Node3D Chain(string model, float length)
    {
        var chain = new Node3D();
        AddChild(chain);
        var count = Math.Max(1, Mathf.RoundToInt(length / Piece));
        for (var i = 0; i < count; i++)
        {
            var piece = Add(model, chain);
            if (model == "leiter")
            {
                (piece.Position, piece.Scale) = (new Vector3(0, (float)i / count, 0), new Vector3(MineView.Small, 0.5f / count, MineView.Small));
            }
            else
            {
                (piece.Position, piece.Scale) = (new Vector3((i + 0.5f) / count, 0, 0), new Vector3(0.5f / count, MineView.Small, MineView.Small));
            }
        }

        return chain;
    }

    /// <param name="side">Richtung, in die die Oberseite ungefähr zeigen soll.</param>
    /// <param name="flat">Kette läuft entlang x (Gleis, Brücke), sonst entlang y (Leiter).</param>
    private static void Stretch(Node3D chain, Vector3 from, Vector3 to, Vector3 side, bool flat)
    {
        var along = to - from;
        var third = along.Normalized().Cross(side).Normalized();
        var up = third.Cross(along.Normalized());
        chain.Transform = new Transform3D(flat ? new Basis(along, up, third) : new Basis(third, along, up).Orthonormalized().ScaledLocal(new Vector3(1, along.Length(), 1)), from);
    }

    private static Node3D Add(string model, Node3D parent)
    {
        var node = Look.Load(model);
        node.Scale = Vector3.One * MineView.Small;
        parent.AddChild(node);
        return node;
    }
}
