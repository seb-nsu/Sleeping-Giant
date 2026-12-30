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
    private readonly Dictionary<string, (float Left, float All)> _tension = [];
    private readonly CpuParticles3D _rubble = GiantRig.Crumbs(Vector3.Zero), _dreams = Dreams();
    private readonly CpuParticles3D _gasp = Puff(30, 2.8f, 1.15f);
    private float _clench, _clenched, _press, _startle = 9, _pulse;
    private readonly Dictionary<string, float> _jerk = [];

    private readonly Dictionary<string, MeshInstance3D> _bulges = [];

    /// <summary>Teile, die auf dem Bauch anders aussehen, für vorn und hinten. Leer bei Riesen, die sich nie umdrehen.</summary>
    private readonly Dictionary<string, Node3D[]> _sides = [];

    /// <summary>Wie weit jedes Teil gerade aus der Ruhelage verschoben ist. Damit fährt mit, was darauf steht.</summary>
    private readonly Dictionary<string, Vector3> _shift = [];

    // Um diese Achse rollt der Körper, längs durch ihn hindurch.
    private static readonly Vector3 Axis = new(0, 1.2f, -0.05f);
    private const float RollSeconds = 1.7f;

    private CpuParticles3D? _dust;
    private bool _turned;
    private float _roll = 1, _brace, _braced;

    private GiantRig? _rig;
    private float _time;
    private float _open;
    private float _curl;

    /// <summary>Kalter Atem vor dem Mund, zieht über den Bart und vergeht langsam. Zeigt das Ausatmen, nach dem sich die Wagen richten.</summary>
    private readonly CpuParticles3D _puff = Puff(34, 2.4f, 1);

    private static CpuParticles3D Puff(int amount, float seconds, float size) => new()
    {
        Position = new Vector3(5.45f, 1.4f, 1.8f), Amount = amount, Lifetime = seconds, Emitting = false,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.16f * size,
        Direction = new Vector3(-1, 0.45f, 0.7f), Spread = 16 * size, Gravity = new Vector3(0, 0.22f, 0), InitialVelocityMin = 0.5f * size, InitialVelocityMax = 1.05f * size,
        DampingMin = 0.15f, DampingMax = 0.3f, ScaleAmountMin = 0.7f * size, ScaleAmountMax = 1.9f * size, ScaleAmountCurve = Scenery.Swell(), ColorRamp = Fade(),
        Mesh = new SphereMesh
        {
            Radius = 0.13f, Height = 0.22f, RadialSegments = 7, Rings = 3,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
                AlbedoColor = new Color(0.80f, 0.88f, 1, 0.34f),
            },
        },
    };

    /// <summary>Traumfunken über seinem Kopf. Sie steigen nur auf, solange er träumt.</summary>
    private static CpuParticles3D Dreams() => new()
    {
        Position = new Vector3(6.4f, 2.5f, 0.6f), Amount = 26, Lifetime = 3.4, Emitting = false,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(1.1f, 0.25f, 0.7f),
        Direction = Vector3.Up, Spread = 24, Gravity = Vector3.Zero, InitialVelocityMin = 0.35f, InitialVelocityMax = 0.75f, OrbitVelocityMin = 0, OrbitVelocityMax = 0,
        ScaleAmountMin = 0.6f, ScaleAmountMax = 1.7f, ScaleAmountCurve = Scenery.Swell(),
        Mesh = new SphereMesh
        {
            Radius = 0.055f, Height = 0.11f, RadialSegments = 6, Rings = 3,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.80f, 0.62f, 1, 0.75f),
            },
        },
    };

    private static Gradient Fade()
    {
        var fade = new Gradient();
        fade.SetColor(0, Colors.White);
        fade.SetColor(1, new Color(1, 1, 1, 0));
        return fade;
    }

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

    /// <summary>Er dreht sich gerade um.</summary>
    public bool Rolling => _roll < 1;

    /// <summary>So lange dauert das Umdrehen, falls er mit dem Rücken nach oben liegt und aufstehen soll, sonst 0.</summary>
    public float TurnsBack => _turned ? RollSeconds : 0;

    public Vector3 EyePosition => (Part("Auge").Node.GlobalPosition + Part("Auge2").Node.GlobalPosition) / 2;

    /// <summary>Welcher Riese daliegt. Alle haben denselben Körperbau, damit Wege, Zonen und Aufstehen für alle gelten.</summary>
    public string Kind { get; init; } = Session.Giant;

    public override void _Ready()
    {
        var model = Look.Load(Kind);
        AddChild(model);
        AddChild(_puff);
        AddChild(_gasp);
        AddChild(_dreams);
        AddChild(_rubble);
        (_gasp.OneShot, _gasp.Explosiveness) = (true, 0.55f);
        (_rubble.Amount, _rubble.EmissionBoxExtents) = (22, new Vector3(0.7f, 0.12f, 0.35f));
        foreach (var name in new[] { "Rumpf", "Beine", "Brustkorb", "Schulter", "Hand", "Finger", "Kopf", "Gesicht", "Auge", "Lid", "Auge2", "Lid2" })
        {
            var node = (Node3D)model.FindChild(name, true, false);
            _parts[name] = (node, node.Scale, node.Position, node.Rotation);
        }

        if (ResourceLoader.Exists($"res://assets/modelle/{Kind}_ruecken.glb"))
        {
            var back = Look.Load($"{Kind}_ruecken");
            AddChild(back);
            _dust = GiantRig.Crumbs(new Vector3(0.6f, 1.2f, 0.4f));
            AddChild(_dust);
            foreach (var name in new[] { "Rumpf", "Beine", "Brustkorb" })
            {
                _sides[name] = [Part(name).Node, (Node3D)back.FindChild(name, true, false)];
                _sides[name][1].Visible = false;
            }
        }

        // Die Pupille wölbt das geschlossene Lid und wandert mit dem Auge, so sieht man es rollen.
        foreach (var side in new[] { "", "2" })
        {
            _bulges[side] = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.27f, Height = 0.54f, RadialSegments = 14, Rings = 7 }, Position = new Vector3(0, -0.04f, 0.235f),
                MaterialOverride = Kind switch
                {
                    "ilse" => Look.Material("lid_ilse", new Color(0.60f, 0.43f, 0.35f)),
                    "orm" => Look.Material("lid_orm", new Color(0.36f, 0.44f, 0.50f)),
                    _ => Look.Material("lid", new Color(0.43f, 0.48f, 0.41f)),
                },
                Visible = false,
            };
            Part("Auge" + side).Node.AddChild(_bulges[side]);
        }
    }

    /// <summary>Er spannt den ganzen Körper an und schaukelt, bevor er sich umdreht.</summary>
    public void Brace(float seconds) => (_brace, _braced) = (seconds, seconds);

    /// <summary>Er dreht sich um. <paramref name="turned"/>: Danach liegt er auf dem Bauch.</summary>
    public void Turn(bool turned)
    {
        if (_turned != turned && _sides.Count > 0)
        {
            (_turned, _roll, _brace) = (turned, 0, 0);
        }
    }

    /// <summary>Aufstehen, <paramref name="seconds"/> nach dem Beginn. Beim ersten Mal wechselt der Körper auf Knochen. Davor dreht er sich, wenn nötig, zurück auf den Rücken.</summary>
    public void StandUp(float seconds)
    {
        if (seconds < 0)
        {
            Turn(false);
            return;
        }

        if (_rig is null && _sides.Count > 0)
        {
            (_turned, _roll) = (false, 1);
            foreach (var name in _sides.Keys)
            {
                Set(name, Vector3.One, Vector3.Zero);
            }

            ShowSide(false, 0);
        }

        if (_rig is null)
        {
            _rig = new GiantRig();
            AddChild(_rig);
            _rig.Build(new[] { "Rumpf", "Beine", "Brustkorb", "Schulter", "Hand", "Finger", "Gesicht" }.Select(n => (n, (MeshInstance3D)Part(n).Node)), Part("Kopf").Node);
        }

        _rig.Pose(Mathf.Min(seconds, GiantRig.End), _time);
    }

    /// <summary>Staubwolke, wo etwas Schweres auftrifft.</summary>
    public void Dust(Vector3 place, float force)
    {
        if (_rig is not null)
        {
            _rig.Dust(place, force);
            return;
        }

        AddChild(GiantRig.Cloud(place, force));
    }

    /// <summary>Muskel spannt sich: Vorzeichen eines Zuckens. Die Zone zieht sich zusammen, Steinchen rieseln, die letzte halbe Sekunde ist sie ganz still.</summary>
    /// <param name="place">Mitte der Zone, dort rieselt es.</param>
    public void Tense(string zone, float seconds, Vector3 place)
    {
        _tension[zone] = (seconds, seconds);
        _rubble.Position = place + Vector3.Up * 0.1f;
    }

    /// <summary>Der Ruck selbst, danach schwingt die Zone zweimal nach.</summary>
    public void Jerk(string zone, Vector3 place)
    {
        _tension.Remove(zone);
        _jerk[zone] = 1;
        Dust(place, 0.35f);
    }

    /// <summary>Vor dem Zugreifen krümmen sich die Finger ruckweise, im Takt der knackenden Knöchel.</summary>
    public void Clench(float seconds) => (_clench, _clenched) = (seconds, seconds);

    /// <summary>Die Hand ist zu: Staub, und die Finger pressen einmal nach.</summary>
    public void Grab(Vector3 place)
    {
        (_clench, _press) = (0, 1);
        Dust(place, 0.3f);
    }

    /// <summary>Seufzer vor einem Traumstoß: eine große Atemwolke.</summary>
    public void Gasp() => _gasp.Restart();

    /// <summary>Der Traumstoß: Die Augen rollen weit, der Kopf ruckt.</summary>
    public void Dream() => _pulse = 1;

    /// <summary>Er wacht auf. Das Lid springt auf, statt aufzugleiten.</summary>
    public void Startle() => _startle = 0;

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
        var node = (MeshInstance3D)(zone == "ruecken" ? _sides[name][1] : Part(name == "Kopf" ? "Gesicht" : name).Node);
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
        return part.Position + _shift.GetValueOrDefault(PartOf(zone)) + (rest - part.Position) * (part.Node.Scale / part.Scale);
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

        // Beim Umdrehen hebt sich alles kurz und kommt wieder auf.
        _roll = Mathf.Min(1, _roll + delta / RollSeconds);
        var hop = Vector3.Up * 0.75f * Mathf.Sin(_roll * Mathf.Pi);
        var tight = _braced > 0 && _brace > 0 ? 1 - _brace / _braced : 0; // Vorher holt er tief Luft.
        (lungs, depth) = (Mathf.Lerp(lungs, 1, tight), depth + 0.12f * tight);
        // An der Schwelle bebt er am ganzen Leib.
        hop += unrest >= Session.Threshold("schwelle") && !awake ? new Vector3(Mathf.Sin(_time * 43), Mathf.Sin(_time * 57), 0) * 0.011f : Vector3.Zero;
        _rubble.Emitting = _tension.Values.Any(t => t.Left > 0.5f);
        _pulse = Mathf.MoveToward(_pulse, 0, delta * 0.8f);
        Set("Brustkorb", new Vector3(1 + lungs * depth * 0.3f, 1 + lungs * depth, 1 + lungs * depth * 0.4f) * Squeeze("Brustkorb"), Shake("brustkorb", delta) + Shake("herz", delta) + Shake("ruecken", delta) + hop);
        Set("Schulter", Vector3.One * Squeeze("Schulter"), Shake("schulter", delta) + Vector3.Up * lungs * depth * 0.8f + hop * 0.6f);
        Set("Beine", Vector3.One * Squeeze("Beine"), Shake("bein", delta) + hop * 0.5f);
        Set("Kopf", Vector3.One * Squeeze("Kopf"), Vector3.Up * lungs * depth * 0.4f + new Vector3(0.06f * Mathf.Sin(_time * 17), 0.05f * Mathf.Sin(_time * 23), 0) * _pulse + Shake("bart", delta) + Shake("zopf", delta) + Shake("ohr", delta) + Shake("augen", delta) + hop * 0.35f);

        Set("Rumpf", Vector3.One, Vector3.Zero);
        RollOver(delta);

        // Finger zucken ab „unruhig“.
        var twitch = unrest >= Session.Threshold("unruhig") && Wobble("hand", 5) > 0.75f ? 0.16f : 0;
        _clench = Mathf.Max(0, _clench - delta);
        _press = Mathf.MoveToward(_press, 0, delta * 1.4f);
        // Fünf Rucke, die immer schneller aufeinander folgen.
        var jolts = _clench > 0 ? Mathf.Floor(Mathf.Pow(1 - _clench / _clenched, 1.6f) * 5 + 1) / 5 : 1;
        _curl = Mathf.MoveToward(_curl, CurlTarget * jolts, delta * (CurlTarget > 0.5f ? 5 : _clench > 0 ? 1.6f : 0.35f));
        var shake = Shake("hand", delta) + hop * 0.6f;
        Set("Hand", Vector3.One * Squeeze("Hand"), shake);
        Set("Finger", Vector3.One * Squeeze("Hand"), shake);
        var finger = Part("Finger");
        finger.Node.Rotation = finger.Rotation + new Vector3(0, 0, -2.45f * _curl - twitch - 0.16f * Mathf.Sin(_press * Mathf.Pi));

        // Augen rollen unter dem Lid ab dem Traum, das Lid flattert an der Schwelle.
        // Beim Erwachen springt das Lid auf und fällt halb zurück, erst dann geht das Auge langsam ganz auf.
        _startle += delta;
        _open = _startle < 0.5f ? Mathf.MoveToward(_open, 0.75f, delta * 9) : Mathf.MoveToward(_open, EyeTarget, delta * 0.5f);
        var flutter = unrest >= Session.Threshold("schwelle") && !awake ? Mathf.Max(0, Mathf.Sin(_time * 31)) * 0.22f * Wobble("lid", 4) : 0;
        EyesRoll = unrest >= Session.Threshold("traum") && !awake;
        _dreams.Emitting = EyesRoll;
        var roll = EyesRoll ? Mathf.Sin(_time * 5) * (0.09f + 0.09f * _pulse) : 0.09f * _pulse * Mathf.Sin(_time * 11);
        var look = awake ? Mathf.Sin(_time * 1.3f) * 0.35f * _open : roll * 7;
        foreach (var side in new[] { "", "2" })
        {
            var open = OneEye && Part("Auge" + side).Node.GlobalPosition != UpperEye ? 0 : _open;
            // Der Kopf liegt schräg: Lid und Auge drehen um die Achsen des Gesichts, nicht um die der Welt.
            var lid = Part("Lid" + side);
            lid.Node.Basis = (Basis.FromEuler(lid.Rotation) * new Basis(Vector3.Right, -1.75f * Mathf.Max(open, flutter)) * new Basis(Vector3.Back, roll))
                .ScaledLocal(lid.Scale * new Vector3(1 + Mathf.Abs(roll) * 0.8f, 1, 1));
            var eye = Part("Auge" + side);
            _bulges[side].Visible = (EyesRoll || _pulse > 0) && _open <= 0;
            eye.Node.Basis = (Basis.FromEuler(eye.Rotation) * new Basis(Vector3.Up, look)).ScaledLocal(eye.Scale);
        }
    }

    /// <summary>Vor dem Umdrehen schaukeln, dann einmal herum. In der Mitte wechselt das Modell die Seite, der Staub verdeckt es.</summary>
    private void RollOver(float delta)
    {
        if (_sides.Count == 0)
        {
            return;
        }

        _brace = Mathf.Max(0, _brace - delta);
        var tight = _brace > 0 ? 1 - _brace / _braced : 0;
        _dust!.Emitting = _roll is > 0.3f and < 0.8f;
        var angle = Mathf.Pi * Mathf.SmoothStep(0, 1, _roll);
        var before = _roll < 1 && angle < Mathf.Pi / 2;
        ShowSide(_turned != before, _roll < 1 ? before ? angle : angle - Mathf.Pi : Mathf.Sin(_time * 5) * 0.09f * tight);
    }

    private void ShowSide(bool back, float angle)
    {
        foreach (var (name, nodes) in _sides)
        {
            nodes[back ? 0 : 1].Visible = false;
            var part = _parts[name] with { Node = nodes[back ? 1 : 0] };
            var offset = _parts[name].Node.Position - part.Position;
            var scale = _parts[name].Node.Scale;
            _parts[name] = part;
            part.Node.Visible = _rig is null;
            var turn = new Basis(Vector3.Right, angle);
            part.Node.Transform = new Transform3D(turn.ScaledLocal(scale), Axis + offset + turn * (part.Position - Axis));
        }
    }

    private static string PartOf(string zone) => zone switch
    {
        "brustkorb" or "herz" or "ruecken" or Core.Run.Chamber.Zone => "Brustkorb",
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
        _shift[name] = offset;
    }

    /// <summary>Wie eng sich ein angespannter Körperteil zusammenzieht, 1 in Ruhe.</summary>
    private float Squeeze(string part)
    {
        var tight = _tension.Where(t => PartOf(t.Key) == part).Select(t => 1 - t.Value.Left / t.Value.All).DefaultIfEmpty(0).Max();
        return 1 - 0.035f * Mathf.SmoothStep(0, 0.6f, tight);
    }

    private Vector3 Shake(string zone, float delta)
    {
        var offset = Vector3.Zero;
        if (_tension.TryGetValue(zone, out var tension))
        {
            // Das Zittern wächst, kurz vor dem Ruck hält er still.
            var left = tension.Left - delta;
            offset += left < 0.5f ? Vector3.Zero : new Vector3(Mathf.Sin(_time * 47), Mathf.Sin(_time * 61), 0) * (0.02f + 0.022f * (1 - left / tension.All));
            if (left <= 0)
            {
                _tension.Remove(zone);
            }
            else
            {
                _tension[zone] = tension with { Left = left };
            }
        }

        if (_jerk.TryGetValue(zone, out var force))
        {
            // Erst der harte Ruck, dann zwei weiche Schwünge.
            offset += force > 0.55f ? new Vector3(Mathf.Sin(_time * 38) * 0.2f, Mathf.Abs(Mathf.Sin(_time * 22)) * 0.4f, 0) * force
                : new Vector3(0, 0.10f * Mathf.Sin((0.55f - force) / 0.55f * 2 * Mathf.Tau), 0) * (force / 0.55f);
            force -= delta * (force > 0.55f ? 1.3f : 0.6f);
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
