using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>
/// Knochen für das Aufstehen. Im Liegen gibt es sie nicht: <see cref="Build"/> übernimmt Broms Teile genau in ihrer
/// letzten Haltung, danach stellt <see cref="Pose"/> ihn zu jedem Zeitpunkt. Beine und Arme rechnen ihre Gelenke aus
/// Fuß und Hand zurück, damit Füße stehen bleiben und Hände sich wirklich abstützen.
/// Alle Maße gelten in Ruhelage: Kopf bei +x, Bauch oben (+y), der sichtbare Arm bei +z.
/// </summary>
public partial class GiantRig : Node3D
{
    /// <summary>Ab hier steht er still und die Abrechnung kommt.</summary>
    public const float End = 9.9f;

    /// <summary>Wann er brüllt.</summary>
    public const float Roar = 7.95f;

    /// <summary>Was dabei auf den Boden trifft: Zeitpunkt, Ort und Wucht.</summary>
    public static readonly (float At, Vector3 Place, float Force)[] Impacts =
    [
        (0.6f, new(2.1f, 0.1f, 2.7f), 0.5f), (2.35f, new(-3.3f, 0.1f, 1.2f), 0.9f), (3.0f, new(-6.8f, 0.1f, 0.8f), 0.4f), (4.05f, new(-5.7f, 0.1f, 0.8f), 0.6f),
        (4.3f, new(-5.5f, 0.1f, -0.6f), 0.6f), (7.12f, new(-4.6f, 0.1f, 1.2f), 1.1f), (7.6f, new(-6f, 0.1f, 1.2f), 1.4f),
    ];

    private enum Bone
    {
        Pelvis, Belly, Chest, Head, Thigh, Shin, Foot, Thigh2, Shin2, Foot2, Upper, Fore, Hand, Finger, Upper2, Fore2, Hand2, Finger2, Jaw,
    }

    // Gelenke in Ruhelage. Das zweite Bein liegt hinten, der zweite Arm ist das Spiegelbild des ersten.
    private const float MirrorZ = -0.1f, LegSplit = -0.3f;
    private static readonly Vector3 Hips = new(-3.1f, 0.95f, -0.2f), Waist = new(-2.2f, 1.1f, -0.2f), Ribs = new(-0.6f, 1.25f, -0.1f), Neck = new(4.4f, 1.1f, -0.25f);
    private static readonly Vector3 Shoulder = new(3.65f, 1.36f, 0.98f), Elbow = new(1.65f, 0.66f, 1.9f), Wrist = new(-0.5f, 0.5f, 2.1f), Knuckles = new(-1.6f, 0.45f, 2.1f);
    // Mitte des Gesichts und Mund in Ruhelage.
    private static readonly Vector3 Skull = new(6.25f, 1.72f, -0.05f), Crown = new(0.866f, 0.5f, 0);
    private const float Lips = -0.95f;
    private static readonly Vector3 Turn = new(-5.1f, 0, -0.3f);

    // Scheitel und Blickrichtung des Kopfes in Ruhelage (KIPP in tools/modelle/brom.py).
    private static readonly Basis Face = Look(Vector3.Back, new Vector3(0.866f, 0.5f, 0));

    private readonly Transform3D[] _bones = Enumerable.Repeat(Transform3D.Identity, Enum.GetValues<Bone>().Length).ToArray();
    private readonly Skeleton3D _skeleton = new();
    private readonly Node3D _head = new();
    private readonly MeshInstance3D _mouth = new() { Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 14, Rings = 8 }, MaterialOverride = SleepingGiant.Look.Material("schwarz", new Color(0.09f, 0.02f, 0.03f)) };
    private readonly CpuParticles3D _crumbs = Crumbs(Vector3.Zero);

    /// <summary>Übernimmt die Teile. Danach zeigt nur noch dieses Skelett den Körper, der Kopf bleibt mit Augen und Lidern, wie er ist.</summary>
    public void Build(IEnumerable<(string Name, MeshInstance3D Node)> parts, Node3D head)
    {
        AddChild(_skeleton);
        AddChild(_head);
        AddChild(_crumbs);
        _head.AddChild(_mouth);
        var skin = new Skin();
        foreach (var bone in Enum.GetValues<Bone>())
        {
            _skeleton.AddBone(bone.ToString());
            skin.AddBind((int)bone, Transform3D.Identity);
        }

        foreach (var (name, node) in parts)
        {
            AddSkinned(node, skin, name, false);
            if (name is "Schulter" or "Hand" or "Finger")
            {
                AddSkinned(node, skin, name, true);
            }

            node.Visible = false;
        }

        head.Reparent(_head);
    }

    private void AddSkinned(MeshInstance3D source, Skin skin, string part, bool mirror)
    {
        var place = GlobalTransform.AffineInverse() * source.GlobalTransform;
        var turn = place.Basis.Inverse().Transposed();
        var mesh = new ArrayMesh();
        var result = new MeshInstance3D { Mesh = mesh, Skin = skin, ExtraCullMargin = 30 };
        for (var s = 0; s < source.Mesh.GetSurfaceCount(); s++)
        {
            var arrays = source.Mesh.SurfaceGetArrays(s);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var bones = new int[points.Length * 4];
            var weights = new float[points.Length * 4];
            for (var i = 0; i < points.Length; i++)
            {
                (points[i], normals[i]) = (place * points[i], (turn * normals[i]).Normalized());
                var (from, to, share) = Weigh(part, points[i]);
                if (mirror)
                {
                    points[i].Z = 2 * MirrorZ - points[i].Z;
                    normals[i].Z *= -1;
                    (from, to) = (from + 4, to + 4);
                }

                (bones[i * 4], bones[i * 4 + 1]) = ((int)from, (int)to);
                (weights[i * 4], weights[i * 4 + 1]) = (1 - share, share);
            }

            var faces = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (mirror)
            {
                for (var i = 0; i < faces.Length; i += 3)
                {
                    (faces[i], faces[i + 1]) = (faces[i + 1], faces[i]);
                }
            }

            var skinned = new Godot.Collections.Array();
            skinned.Resize((int)Mesh.ArrayType.Max);
            skinned[(int)Mesh.ArrayType.Vertex] = points;
            skinned[(int)Mesh.ArrayType.Normal] = normals;
            skinned[(int)Mesh.ArrayType.TexUV] = arrays[(int)Mesh.ArrayType.TexUV];
            skinned[(int)Mesh.ArrayType.Bones] = bones;
            skinned[(int)Mesh.ArrayType.Weights] = weights;
            skinned[(int)Mesh.ArrayType.Index] = faces;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, skinned);
            result.SetSurfaceOverrideMaterial(s, source.GetActiveMaterial(s));
        }

        _skeleton.AddChild(result);
        result.Skeleton = result.GetPathTo(_skeleton);
    }

    /// <summary>Zwischen welchen zwei Knochen ein Punkt liegt und wie viel der zweite zählt.</summary>
    private static (Bone From, Bone To, float Share) Weigh(string part, Vector3 p)
    {
        // Anteil des Knochens, der weiter weg vom Kopf liegt: 0 vor dem Gelenk, 1 dahinter.
        float Past(float joint, float soft) => Mathf.SmoothStep(joint + soft, joint - soft, p.X);
        switch (part)
        {
            case "Beine":
                var other = p.Z < LegSplit ? 3 : 0;
                return p.X > -4.4f ? (Bone.Pelvis, Bone.Thigh + other, Past(-3.3f, 0.7f))
                    : p.X > -7.2f ? (Bone.Thigh + other, Bone.Shin + other, Past(-5.85f, 0.6f))
                    : (Bone.Shin + other, Bone.Foot + other, Past(-8.25f, 0.22f));
            case "Schulter":
                return p.X > 0.5f ? (Bone.Upper, Bone.Fore, Past(Elbow.X, 0.5f)) : (Bone.Fore, Bone.Hand, Past(Wrist.X, 0.2f));
            case "Hand":
                return (Bone.Fore, Bone.Hand, Past(Wrist.X, 0.2f));
            case "Gesicht":
                var height = (p - Skull).Dot(Crown);
                return (Bone.Head, Bone.Jaw, Mathf.SmoothStep(Lips + 0.05f, Lips - 0.05f, height) * Mathf.SmoothStep(0.1f, 0.7f, p.Z));
            case "Finger":
                return (Bone.Hand, Bone.Finger, Past(Knuckles.X, 0.12f));
            default:
                return p.X > 2 ? (Bone.Head, Bone.Chest, part == "Rumpf" ? Past(4.5f, 0.45f) : 1)
                    : p.X > -1.4f ? (Bone.Chest, Bone.Belly, Past(Ribs.X, 0.75f))
                    : (Bone.Belly, Bone.Pelvis, Past(Waist.X, 0.75f));
        }
    }

    /// <param name="t">Sekunden seit Beginn des Aufstehens, höchstens <see cref="End"/>.</param>
    /// <param name="idle">Laufende Zeit für den Atem im Stehen.</param>
    public void Pose(float t, float idle)
    {
        var yaw = Around(Turn, new Basis(Vector3.Up, Mathf.DegToRad(Track(t, (6.75f, 0), (7.7f, 74), (End, 78)))));
        var breath = Mathf.Sin(idle * 1.7f) * Track(t, (2.5f, 0), (3, 1));

        // Rumpf: Becken, dann zwei Gelenke im Rücken. 90 Grad ist aufrecht, darüber beugt er sich vor.
        var hips = new Vector3(Track(t, (0, Hips.X), (3.3f, Hips.X), (4.4f, -4.35f), (5.2f, -4.95f), (6.6f, -5.1f)),
            Track(t, (0, Hips.Y), (2.2f, 1.05f), (2.45f, 0.86f), (3.3f, 0.9f), (4.3f, 2.5f), (5.0f, 2.95f), (6.45f, 6.12f), (6.8f, 5.92f), (7.4f, 5.7f), (8.1f, 5.95f), (8.7f, 5.35f), (End, 5.5f)), Hips.Z);
        var lean = Track(t, (0, 0), (0.6f, 5), (1.2f, 26), (2.3f, 80), (2.7f, 76), (3.3f, 78), (4.2f, 112), (5.0f, 110), (6.5f, 87), (7, 91), (7.7f, 98), (8.2f, 82), (8.8f, 104), (End, 99));
        var bend = Track(t, (0, 0), (0.6f, 7), (1.2f, 13), (2.3f, 10), (2.7f, 4), (3.3f, 7), (4.2f, 15), (5.2f, 13), (6.6f, -1), (7.7f, 7), (8.2f, -10), (8.8f, 10), (End, 8)) + breath * 0.8f;
        var broad = Track(t, (7.4f, 1), (8.1f, 1.16f), (End, 1.1f)); // Er pumpt sich auf.
        var pelvis = Joint(Hips, hips, Tilt(lean));
        var belly = Joint(Waist, pelvis * Waist, Tilt(lean + bend));
        var chest = Joint(Ribs, belly * Ribs, Tilt(lean + bend * 2) * Basis.FromScale(new Vector3(1, broad + 0.025f * breath, broad + 0.02f * breath)));
        var chestTurn = Tilt(lean + bend * 2);

        // Beine. Die Füße gleiten erst heran, stehen dann fest und machen beim Umdrehen je einen Schritt.
        var stance = Track(t, (6.8f, 0), (7.6f, 0.42f));
        var knee = Leg(Bone.Thigh, 0.42f, 0, pelvis, new Vector3(
            Track(t, (0.5f, -8.25f), (2.6f, -7.0f), (3, -6.8f), (3.45f, -6.8f), (4.05f, -5.4f), (6.8f, -5.4f), (7.12f, -5.1f)),
            Track(t, (0.8f, 0.52f), (2.6f, 0.95f), (3.45f, 0.95f), (3.75f, 1.3f), (4.05f, 0.95f), (6.78f, 0.95f), (6.95f, 1.6f), (7.12f, 0.95f)), 0.42f + stance),
            Track(t, (0.8f, 0), (2.2f, 55), (3, 90)));
        Leg(Bone.Thigh2, -1.05f, 0.28f, pelvis, new Vector3(
            Track(t, (0.8f, -8.25f), (2.8f, -6.6f), (3.2f, -6.4f), (3.7f, -6.4f), (4.3f, -5.0f), (7.2f, -5.0f), (7.6f, -5.1f)),
            Track(t, (1.0f, 0.52f), (2.8f, 0.95f), (3.7f, 0.95f), (4, 1.3f), (4.3f, 0.95f), (7.2f, 0.95f), (7.4f, 1.7f), (7.6f, 0.95f)), -1.05f - stance),
            Track(t, (1.0f, 0), (2.4f, 55), (3.2f, 90)));

        // Arme: hängen am Brustkorb, stützen sich auf den Boden, dann auf die Knie, und fliegen beim Brüllen hoch.
        var onKnee = Track(t, (1.9f, 0), (2.8f, 1), (5.5f, 1), (6.3f, 0));
        var roars = Track(t, (7.65f, 0), (8.15f, 1), (8.9f, 1), (9.6f, 0));
        var stands = Track(t, (1.5f, 0), (2.8f, 1));
        var shiver = roars * Mathf.Sin(idle * 43) * 0.05f;
        var fist = Track(t, (0, 0), (0.4f, 0.35f), (0.7f, 0), (5.6f, 0.1f), (6.6f, 0.2f), (7.7f, 1), (8.15f, 0.2f), (8.9f, 0.3f), (9.4f, 1.1f));
        for (var side = 0; side < 2; side++)
        {
            var hang = chest * Side(Wrist.Lerp(new Vector3(-0.35f, 1.3f, 2.75f), stands).Lerp(new Vector3(5.0f, 2.6f, 4.35f + shiver), roars), side);
            var prop = side == 0 ? Track(t, (0.2f, 0), (0.6f, 1), (1.35f, 1), (2.1f, 0)) : Track(t, (0.5f, 0), (1, 1), (1.45f, 1), (2.2f, 0));
            var target = hang.Lerp(new Vector3(1.9f, 0.3f, side == 0 ? 2.7f : -2.9f), prop).Lerp(knee + new Vector3(0.75f, 0.75f, side == 0 ? 0.1f : -1.5f), onKnee);
            Arm(side, chest, chestTurn, target, fist, Mathf.Max(prop, onKnee), stands * (1 - 0.8f * roars) * (side == 0 ? -100 : 100));
        }

        (_bones[(int)Bone.Pelvis], _bones[(int)Bone.Belly], _bones[(int)Bone.Chest]) = (pelvis, belly, chest);

        // Kopf: folgt erst dem Rumpf, sieht im Sitzen zum Spieler, beim Hochstemmen nach vorn und am Ende auf uns herab.
        var gaze = new Vector3(Track(t, (3.2f, -0.35f), (4.1f, -1.1f), (5.8f, -1.1f), (6.9f, -0.3f), (7.6f, 0)),
            Track(t, (2.4f, -0.05f), (3.2f, -0.2f), (4.2f, -0.35f), (6.3f, 0.1f), (7.5f, -0.25f), (8.15f, 0.55f), (8.8f, 0.35f), (9.5f, -0.4f)) + shiver, 1);
        var tip = new Vector3(Track(t, (2, 0.35f), (2.8f, 0.05f), (3.3f, -0.12f), (4.2f, -0.35f), (6.3f, 0), (9, 0), (End, 0.09f)), 1, 0);
        var free = new Basis((yaw.Basis * chestTurn).GetRotationQuaternion().Slerp((Look(gaze, tip) * Face.Inverse()).GetRotationQuaternion(), Track(t, (0.4f, 0), (1.4f, 0.45f), (2.7f, 1))));

        for (var i = 0; i < _bones.Length; i++)
        {
            _bones[i] = yaw * _bones[i];
        }

        _bones[(int)Bone.Head] = Joint(Neck, yaw * chest * Neck, free);
        for (var i = 0; i < _bones.Length; i++)
        {
            _skeleton.SetBonePose(i, _bones[i]);
        }

        // Beim Brüllen klappt der Kiefer samt Bart herunter, dahinter liegt der dunkle Rachen.
        var open = Track(t, (7.75f, 0), (8.05f, 1), (8.75f, 0.9f), (9.2f, 0)) * (0.55f + shiver);
        _skeleton.SetBonePose((int)Bone.Jaw, _bones[(int)Bone.Head] * new Transform3D(Basis.Identity, -Crown * open));
        _mouth.Visible = open > 0.02f;
        _mouth.Transform = new Transform3D(Face * Basis.FromScale(new Vector3(0.52f, 0.06f + open * 0.62f, 0.34f)), Skull + Crown * (Lips - open * 0.45f) + Vector3.Back * 1.22f);

        _head.Transform = _bones[(int)Bone.Head];
        _crumbs.Position = yaw * chest * new Vector3(0.8f, 1.6f, 0);
        _crumbs.Emitting = t is > 0.4f and < 6.4f or > 7.9f and < 8.8f;
    }

    /// <summary>Staub, wo etwas Schweres auf den Boden trifft.</summary>
    public void Dust(Vector3 place, float force) => AddChild(Cloud(place, force));

    /// <summary>Eine Staubwolke, die sich von selbst wieder löscht.</summary>
    internal static CpuParticles3D Cloud(Vector3 place, float force)
    {
        var dust = new CpuParticles3D
        {
            Position = place, Emitting = true, OneShot = true, Explosiveness = 0.9f, Amount = (int)(22 * force) + 8, Lifetime = 1.5,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(0.8f, 0.05f, 0.5f) * (0.5f + force),
            Direction = Vector3.Up, Spread = 82, Gravity = new Vector3(0, -0.5f, 0), InitialVelocityMin = 0.8f * force, InitialVelocityMax = 2.6f * force, DampingMin = 1, DampingMax = 2,
            ScaleAmountMin = 0.6f, ScaleAmountMax = 1.5f, ScaleAmountCurve = Scenery.Swell(),
            Mesh = new SphereMesh
            {
                Radius = 0.34f, Height = 0.6f, RadialSegments = 7, Rings = 3,
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.36f, 0.38f, 0.36f, 0.34f),
                },
            },
        };
        dust.Finished += dust.QueueFree;
        return dust;
    }

    /// <summary>Erde und Moos, die von ihm herabrieseln.</summary>
    internal static CpuParticles3D Crumbs(Vector3 place) => new()
    {
        Position = place, Emitting = false, Amount = 70, Lifetime = 1.7, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(2.2f, 1.6f, 1.4f),
        Direction = Vector3.Up, Spread = 60, Gravity = new Vector3(0, -7, 0), InitialVelocityMin = 0.2f, InitialVelocityMax = 1, ScaleAmountMin = 0.5f, ScaleAmountMax = 1.6f,
        Mesh = new BoxMesh { Size = Vector3.One * 0.1f, Material = SleepingGiant.Look.Material("moos", new Color(0.24f, 0.33f, 0.13f)) },
    };

    /// <summary>Oberschenkel, Unterschenkel und Fuß zum Knöchel. Gibt das Knie zurück.</summary>
    private Vector3 Leg(Bone thigh, float z, float lift, Transform3D pelvis, Vector3 ankle, float flex)
    {
        Vector3 hip = new(Hips.X, Hips.Y, z * 0.8f), kneeRest = new(-5.85f, 0.9f + lift, z), ankleRest = new(-8.25f, 0.52f, z);
        var from = pelvis * hip;
        var (knee, end) = Reach(from, ankle, hip.DistanceTo(kneeRest), kneeRest.DistanceTo(ankleRest), Vector3.Back.Cross(from - ankle));
        var turn = pelvis.Basis;
        _bones[(int)thigh] = Joint(hip, from, Arc(turn * (kneeRest - hip), knee - from) * turn);
        _bones[(int)thigh + 1] = Joint(kneeRest, knee, Arc(turn * (ankleRest - kneeRest), end - knee) * turn);
        _bones[(int)thigh + 2] = Joint(ankleRest, end, Tilt(flex));
        return knee;
    }

    private void Arm(int side, Transform3D chest, Basis turn, Vector3 wrist, float fist, float flat, float twist)
    {
        Vector3 shoulder = Side(Shoulder, side), elbowRest = Side(Elbow, side), wristRest = Side(Wrist, side);
        var from = chest * shoulder;
        var line = (wristRest - shoulder).Normalized();
        var outward = elbowRest - shoulder - line * line.Dot(elbowRest - shoulder);
        var (elbow, end) = Reach(from, wrist, shoulder.DistanceTo(elbowRest), elbowRest.DistanceTo(wristRest), turn * outward);
        var bone = side == 0 ? Bone.Upper : Bone.Upper2;
        _bones[(int)bone] = Joint(shoulder, from, Arc(turn * (elbowRest - shoulder), elbow - from) * turn);
        // Die Drehung nach innen teilen sich Unterarm und Hand, sonst schnürt sie das Gelenk ein.
        var axis = (wristRest - elbowRest).Normalized();
        Basis Inward(float share) => new(axis, -Mathf.DegToRad(twist * share));
        var straight = Arc(turn * (wristRest - elbowRest), end - elbow) * turn;
        var fore = straight * Inward(0.5f);
        _bones[(int)bone + 1] = Joint(elbowRest, elbow, fore);
        // Abgestützt liegt die Hand flach auf statt in Verlängerung des Arms.
        var palm = new Basis((straight * Inward(1)).GetRotationQuaternion().Slerp(new Basis(Vector3.Right, Mathf.Pi).GetRotationQuaternion(), flat * 0.85f));
        var hand = Joint(wristRest, end, palm);
        _bones[(int)bone + 2] = hand;
        _bones[(int)bone + 3] = hand * Around(Side(Knuckles, side), new Basis(Vector3.Back, -2.1f * fist));
    }

    /// <summary>Zwei Knochen von A nach B: Lage des Gelenks und der Punkt, den sie wirklich erreichen.</summary>
    private static (Vector3 Joint, Vector3 End) Reach(Vector3 a, Vector3 b, float first, float second, Vector3 outward)
    {
        var line = (b - a).Normalized();
        var length = Mathf.Clamp(a.DistanceTo(b), Mathf.Abs(first - second) + 0.05f, (first + second) * 0.999f);
        var along = (first * first - second * second + length * length) / (2 * length);
        var side = (outward - line * line.Dot(outward)).Normalized();
        return (a + line * along + side * Mathf.Sqrt(Mathf.Max(0, first * first - along * along)), a + line * length);
    }

    private static Vector3 Side(Vector3 p, int side) => side == 0 ? p : p with { Z = 2 * MirrorZ - p.Z };

    private static Basis Tilt(float degrees) => new(Vector3.Back, Mathf.DegToRad(degrees));

    private static Basis Arc(Vector3 from, Vector3 to) => new(new Quaternion(from.Normalized(), to.Normalized()));

    private static Transform3D Joint(Vector3 rest, Vector3 now, Basis turn) => new(turn, now - turn * rest);

    private static Transform3D Around(Vector3 point, Basis turn) => Joint(point, point, turn);

    /// <summary>Achsen rechts, oben und nach vorn für eine Blickrichtung.</summary>
    private static Basis Look(Vector3 forward, Vector3 up)
    {
        forward = forward.Normalized();
        var right = up.Cross(forward).Normalized();
        return new Basis(right, forward.Cross(right), forward);
    }

    /// <summary>Weiche Kurve durch Stützpunkte (Zeit, Wert). Schwingt nicht über, davor und danach bleibt der Wert stehen.</summary>
    public static float Track(float t, params ReadOnlySpan<(float At, float Value)> keys)
    {
        if (t <= keys[0].At)
        {
            return keys[0].Value;
        }

        for (var i = 1; i < keys.Length; i++)
        {
            if (t > keys[i].At)
            {
                continue;
            }

            var ((t0, a), (t1, b)) = (keys[i - 1], keys[i]);
            var span = t1 - t0;
            var way = (t - t0) / span;
            return Mathf.CubicInterpolate(a, b, b - 2 * Slope(keys, i - 1) * span, a + 2 * Slope(keys, i) * span, way);
        }

        return keys[^1].Value;
    }

    /// <summary>Steigung an einem Stützpunkt. An Umkehrpunkten und Enden null.</summary>
    private static float Slope(ReadOnlySpan<(float At, float Value)> keys, int i)
    {
        if (i == 0 || i == keys.Length - 1)
        {
            return 0;
        }

        var before = (keys[i].Value - keys[i - 1].Value) / (keys[i].At - keys[i - 1].At);
        var after = (keys[i + 1].Value - keys[i].Value) / (keys[i + 1].At - keys[i].At);
        return before * after <= 0 ? 0 : 2 * before * after / (before + after);
    }
}
