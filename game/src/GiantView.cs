using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>
/// Bewegt Brom. Unruhe wird nie als Zahl gezeigt, sondern nur über Atem, Finger, Augen und Lid.
/// </summary>
public partial class GiantView : Node3D
{
    private readonly Dictionary<string, (Node3D Node, Vector3 Scale, Vector3 Position, Vector3 Rotation)> _parts = [];
    private readonly Dictionary<string, float> _tension = [];
    private readonly Dictionary<string, float> _jerk = [];

    private readonly Dictionary<string, MeshInstance3D> _bulges = [];

    private GiantRig? _rig;
    private float _time;
    private float _open;
    private float _curl;

    /// <summary>Atemwolke vor dem Mund. Zeigt das Ausatmen, nach dem sich die Wagen richten.</summary>
    private readonly CpuParticles3D _puff = new()
    {
        Position = new Vector3(5.55f, 1.35f, 1.7f), Amount = 14, Lifetime = 1.5, Emitting = false,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.12f,
        Direction = new Vector3(-1, 0.35f, 0.8f), Spread = 14, Gravity = new Vector3(0, 0.15f, 0), InitialVelocityMin = 0.45f, InitialVelocityMax = 0.8f,
        ScaleAmountMin = 0.6f, ScaleAmountMax = 1.3f, ScaleAmountCurve = Scenery.Swell(),
        Mesh = new SphereMesh
        {
            Radius = 0.12f, Height = 0.2f, RadialSegments = 7, Rings = 3,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.80f, 0.87f, 1, 0.24f),
            },
        },
    };

    /// <summary>Luftstrom: über 0 Einatmen, unter 0 Ausatmen, Betrag bis 1.</summary>
    public float AirFlow { get; private set; }

    /// <summary>Wie weit das Auge offen ist, 0 bis 1. Ersetzt in der Evakuierung eine Uhr.</summary>
    public float EyeTarget { get; set; }

    /// <summary>Nur das obere Auge geht auf, das andere schläft weiter. Für das Ende der Demo.</summary>
    public bool OneEye { get; set; }

    /// <summary>Mitte des oberen Auges.</summary>
    public Vector3 UpperEye => new[] { "Auge", "Auge2" }.Select(n => Part(n).Node.GlobalPosition).MaxBy(p => p.Y);

    /// <summary>Wie weit die Finger gekrümmt sind, 0 offen, 1 geschlossen.</summary>
    public float CurlTarget { get; set; }

    /// <summary>Die Augen rollen unter dem Lid: Er träumt.</summary>
    public bool EyesRoll { get; private set; }

    public Vector3 EyePosition => (Part("Auge").Node.GlobalPosition + Part("Auge2").Node.GlobalPosition) / 2;

    /// <summary>Welcher Riese daliegt. Alle haben denselben Körperbau, damit Wege, Zonen und Aufstehen für alle gelten.</summary>
    public string Kind { get; init; } = Session.Giant;

    public override void _Ready()
    {
        var model = Look.Load(Kind);
        AddChild(model);
        AddChild(_puff);
        foreach (var name in new[] { "Rumpf", "Beine", "Brustkorb", "Schulter", "Hand", "Finger", "Kopf", "Gesicht", "Auge", "Lid", "Auge2", "Lid2" })
        {
            var node = (Node3D)model.FindChild(name, true, false);
            _parts[name] = (node, node.Scale, node.Position, node.Rotation);
        }

        // Die Pupille wölbt das geschlossene Lid und wandert mit dem Auge, so sieht man es rollen.
        foreach (var side in new[] { "", "2" })
        {
            _bulges[side] = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.27f, Height = 0.54f, RadialSegments = 14, Rings = 7 }, Position = new Vector3(0, -0.04f, 0.235f),
                MaterialOverride = Kind == "ilse" ? Look.Material("lid_ilse", new Color(0.60f, 0.43f, 0.35f)) : Look.Material("lid", new Color(0.43f, 0.48f, 0.41f)), Visible = false,
            };
            Part("Auge" + side).Node.AddChild(_bulges[side]);
        }
    }

    /// <summary>Aufstehen, <paramref name="seconds"/> nach dem Beginn. Beim ersten Mal wechselt der Körper auf Knochen.</summary>
    public void StandUp(float seconds)
    {
        if (_rig is null)
        {
            _rig = new GiantRig();
            AddChild(_rig);
            _rig.Build(new[] { "Rumpf", "Beine", "Brustkorb", "Schulter", "Hand", "Finger", "Gesicht" }.Select(n => (n, (MeshInstance3D)Part(n).Node)), Part("Kopf").Node);
        }

        _rig.Pose(Mathf.Min(seconds, GiantRig.End), _time);
    }

    public void Dust(Vector3 place, float force) => _rig?.Dust(place, force);

    /// <summary>Muskel spannt sich: Vorzeichen eines Zuckens, 3 Sekunden vorher.</summary>
    public void Tense(string zone, float seconds) => _tension[zone] = seconds;

    public void Jerk(string zone)
    {
        _tension.Remove(zone);
        _jerk[zone] = 1;
    }

    /// <summary>Höchster Punkt des Körpers an einer Stelle, in Ruhelage. Darauf stehen Maschinen und Haufen.</summary>
    public float HeightAt(string zone, float x, float z)
    {
        var best = Reach(zone, new Vector3(x, 20, z), Vector3.Down).Y;
        return float.IsFinite(best) ? best : throw new InvalidOperationException($"Kein Körper bei {zone} ({x}, {z}).");
    }

    /// <summary>Wie weit der Körper an dieser Stelle zur Kamera reicht, in Ruhelage. Davor hängen die Bretter an seiner Flanke.</summary>
    public float FrontAt(string zone, float x, float y) => Reach(zone, new Vector3(x, y, 20), Vector3.Forward).Z;

    /// <summary>Erster Punkt des Körpers auf einem Strahl. Geht er vorbei, liegt der Punkt im Unendlichen.</summary>
    private Vector3 Reach(string zone, Vector3 start, Vector3 way)
    {
        var name = PartOf(zone);
        var node = (MeshInstance3D)Part(name == "Kopf" ? "Gesicht" : name).Node;
        var faces = node.Mesh.GetFaces();
        var from = node.GlobalTransform.AffineInverse() * start;
        var direction = node.GlobalTransform.Basis.Inverse() * way;
        var best = float.PositiveInfinity;
        for (var i = 0; i < faces.Length; i += 3)
        {
            var hit = Geometry3D.RayIntersectsTriangle(from, direction, faces[i], faces[i + 1], faces[i + 2]);
            if (hit.VariantType == Variant.Type.Vector3)
            {
                best = Mathf.Min(best, start.DistanceTo(node.GlobalTransform * hit.AsVector3()));
            }
        }

        return start + way * best;
    }

    /// <summary>Wo ein Strahl das Gesicht zuerst trifft, mit der Richtung nach außen. Null, wenn er vorbeigeht.</summary>
    public (Vector3 Place, Vector3 Normal)? FaceHit(Vector3 from, Vector3 direction)
    {
        var node = (MeshInstance3D)Part("Gesicht").Node;
        var faces = node.Mesh.GetFaces();
        var (toLocal, best) = (node.GlobalTransform.AffineInverse(), float.PositiveInfinity);
        (Vector3 Place, Vector3 Normal)? found = null;
        for (var i = 0; i < faces.Length; i += 3)
        {
            var hit = Geometry3D.RayIntersectsTriangle(toLocal * from, toLocal.Basis * direction, faces[i], faces[i + 1], faces[i + 2]);
            if (hit.VariantType == Variant.Type.Vector3 && from.DistanceTo(node.GlobalTransform * hit.AsVector3()) is var far && far < best)
            {
                best = far;
                var normal = (node.GlobalTransform.Basis * (faces[i + 1] - faces[i]).Cross(faces[i + 2] - faces[i])).Normalized();
                found = (node.GlobalTransform * hit.AsVector3(), normal.Dot(direction) > 0 ? -normal : normal);
            }
        }

        return found;
    }

    /// <summary>Verschiebt einen Ruhepunkt so, wie sich die Zone gerade bewegt.</summary>
    public Vector3 Follow(string zone, Vector3 rest)
    {
        var part = Part(PartOf(zone));
        return part.Node.Position + (rest - part.Position) * (part.Node.Scale / part.Scale);
    }

    /// <param name="breath">Stelle im Atemzug aus dem Kern, 0 bis 1. Davon hängt auch das Tempo der Wagen ab.</param>
    public void Animate(float delta, float unrest, float breath, bool awake)
    {
        _time += delta;
        var u = unrest / 100;
        var lungs = (1 - Mathf.Cos(breath * Mathf.Tau)) / 2;
        AirFlow = Mathf.Sin(breath * Mathf.Tau);
        _puff.Emitting = breath is > 0.5f and < 0.85f && !awake;
        // Je unruhiger, desto stärker hebt sich die Brust. Im tiefen Schlaf geht der Atem flach und langsam.
        var depth = Mathf.Lerp(0.045f, 0.13f, u);

        Set("Brustkorb", new Vector3(1 + lungs * depth * 0.3f, 1 + lungs * depth, 1 + lungs * depth * 0.4f), Shake("brustkorb", delta) + Shake("herz", delta));
        Set("Schulter", Vector3.One, Shake("schulter", delta) + Vector3.Up * lungs * depth * 0.8f);
        Set("Beine", Vector3.One, Shake("bein", delta));
        Set("Kopf", Vector3.One, Vector3.Up * lungs * depth * 0.4f + Shake("bart", delta) + Shake("zopf", delta) + Shake("ohr", delta) + Shake("augen", delta));

        // Finger zucken ab „unruhig“.
        var twitch = unrest >= Session.Threshold("unruhig") && Wobble("hand", 5) > 0.75f ? 0.16f : 0;
        _curl = Mathf.MoveToward(_curl, CurlTarget, delta * (CurlTarget > 0.5f ? 4 : 0.35f));
        var shake = Shake("hand", delta);
        Set("Hand", Vector3.One, shake);
        Set("Finger", Vector3.One, shake);
        var finger = Part("Finger");
        finger.Node.Rotation = finger.Rotation + new Vector3(0, 0, -2.45f * _curl - twitch);

        // Augen rollen unter dem Lid ab dem Traum, das Lid flattert an der Schwelle.
        _open = Mathf.MoveToward(_open, EyeTarget, delta * 0.5f);
        var flutter = unrest >= Session.Threshold("schwelle") && !awake ? Mathf.Max(0, Mathf.Sin(_time * 31)) * 0.22f * Wobble("lid", 4) : 0;
        EyesRoll = unrest >= Session.Threshold("traum") && !awake;
        var roll = EyesRoll ? Mathf.Sin(_time * 5) * 0.09f : 0;
        var look = awake ? Mathf.Sin(_time * 1.3f) * 0.35f * _open : roll * 7;
        foreach (var side in new[] { "", "2" })
        {
            var open = OneEye && Part("Auge" + side).Node.GlobalPosition != UpperEye ? 0 : _open;
            // Der Kopf liegt schräg: Lid und Auge drehen um die Achsen des Gesichts, nicht um die der Welt.
            var lid = Part("Lid" + side);
            lid.Node.Basis = (Basis.FromEuler(lid.Rotation) * new Basis(Vector3.Right, -1.75f * Mathf.Max(open, flutter)) * new Basis(Vector3.Back, roll))
                .ScaledLocal(lid.Scale * new Vector3(1 + Mathf.Abs(roll) * 0.8f, 1, 1));
            var eye = Part("Auge" + side);
            _bulges[side].Visible = EyesRoll && _open <= 0;
            eye.Node.Basis = (Basis.FromEuler(eye.Rotation) * new Basis(Vector3.Up, look)).ScaledLocal(eye.Scale);
        }
    }

    private static string PartOf(string zone) => zone switch
    {
        "brustkorb" or "herz" => "Brustkorb",
        "bart" or "zopf" or "ohr" or "augen" => "Kopf",
        "schulter" => "Schulter",
        "hand" => "Hand",
        "bein" => "Beine",
        _ => throw new ArgumentException($"Kein Körperteil für Zone '{zone}'."),
    };

    private (Node3D Node, Vector3 Scale, Vector3 Position, Vector3 Rotation) Part(string name) => _parts[name];

    private void Set(string name, Vector3 scale, Vector3 offset)
    {
        var part = Part(name);
        part.Node.Scale = part.Scale * scale;
        part.Node.Position = part.Position + offset;
    }

    private Vector3 Shake(string zone, float delta)
    {
        var offset = Vector3.Zero;
        if (_tension.TryGetValue(zone, out var left))
        {
            offset += new Vector3(Mathf.Sin(_time * 47), Mathf.Sin(_time * 61), 0) * 0.025f;
            if ((left -= delta) <= 0)
            {
                _tension.Remove(zone);
            }
            else
            {
                _tension[zone] = left;
            }
        }

        if (_jerk.TryGetValue(zone, out var force))
        {
            offset += new Vector3(Mathf.Sin(_time * 38) * 0.2f, Mathf.Abs(Mathf.Sin(_time * 22)) * 0.4f, 0) * force;
            force -= delta * 1.6f;
            if (force <= 0)
            {
                _jerk.Remove(zone);
            }
            else
            {
                _jerk[zone] = force;
            }
        }

        return offset;
    }

    /// <summary>Unregelmäßiger Wert von 0 bis 1, wechselt <paramref name="rate"/>-mal pro Sekunde.</summary>
    private float Wobble(string purpose, float rate) => (float)StableHash.Unit(0, (long)(_time * rate), purpose);
}
