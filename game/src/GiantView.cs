using System;
using System.Collections.Generic;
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
    private float _breath;
    private float _time;
    private float _open;

    /// <summary>Luftstrom: über 0 Einatmen, unter 0 Ausatmen, Betrag bis 1.</summary>
    public float AirFlow { get; private set; }

    /// <summary>Wie weit das Auge offen ist, 0 bis 1. Ersetzt in der Evakuierung eine Uhr.</summary>
    public float EyeTarget { get; set; }

    public Vector3 EyePosition => Part("Auge").Node.GlobalPosition;

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://assets/modelle/brom.glb").Instantiate<Node3D>();
        AddChild(model);
        foreach (var name in new[] { "Koerper", "Brustkorb", "Schulter", "Hand", "Kopf", "Auge", "Lid" })
        {
            var node = (Node3D)model.FindChild(name, true, false);
            _parts[name] = (node, node.Scale, node.Position, node.Rotation);
        }
    }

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
        var node = (MeshInstance3D)Part(PartOf(zone)).Node;
        var faces = node.Mesh.GetFaces();
        var from = node.GlobalTransform.AffineInverse() * new Vector3(x, 20, z);
        var direction = node.GlobalTransform.Basis.Inverse() * Vector3.Down;
        var best = float.NegativeInfinity;
        for (var i = 0; i < faces.Length; i += 3)
        {
            var hit = Geometry3D.RayIntersectsTriangle(from, direction, faces[i], faces[i + 1], faces[i + 2]);
            if (hit.VariantType == Variant.Type.Vector3)
            {
                best = Mathf.Max(best, (node.GlobalTransform * hit.AsVector3()).Y);
            }
        }

        return float.IsFinite(best) ? best : throw new InvalidOperationException($"Kein Körper bei {zone} ({x}, {z}).");
    }

    /// <summary>Verschiebt einen Ruhepunkt so, wie sich die Zone gerade bewegt.</summary>
    public Vector3 Follow(string zone, Vector3 rest)
    {
        var part = Part(PartOf(zone));
        return part.Node.Position + (rest - part.Position) * (part.Node.Scale / part.Scale);
    }

    public void Animate(float delta, float unrest, bool awake)
    {
        _time += delta;
        var u = unrest / 100;
        // Atem: 6 s tief im Schlaf, unter 2 s und flach kurz vor dem Erwachen. An der Schwelle stockt er.
        var speed = 1 / Mathf.Lerp(6f, 1.7f, u);
        if (unrest >= 85 && !awake)
        {
            speed *= Wobble("breath", 3) > 0.35f ? 1.3f : 0.15f;
        }

        _breath = (_breath + speed * delta) % 1;
        var lungs = (1 - Mathf.Cos(_breath * Mathf.Tau)) / 2;
        AirFlow = Mathf.Sin(_breath * Mathf.Tau);
        var depth = Mathf.Lerp(0.085f, 0.03f, u);

        Set("Brustkorb", new Vector3(1 + lungs * depth * 0.3f, 1 + lungs * depth, 1 + lungs * depth * 0.4f), Shake("brustkorb", delta));
        Set("Schulter", Vector3.One, Shake("schulter", delta) + Vector3.Up * lungs * depth * 0.8f);
        Set("Kopf", Vector3.One, Vector3.Up * lungs * depth * 0.4f);

        // Finger zucken ab „unruhig“.
        var fingers = unrest >= 40 && Wobble("hand", 5) > 0.75f ? 0.12f : 0;
        var hand = Part("Hand");
        hand.Node.Rotation = hand.Node.Rotation.Lerp(hand.Rotation + new Vector3(0, fingers, fingers), delta * 18);

        // Augen rollen unter dem Lid ab dem Traum, das Lid flattert an der Schwelle.
        _open = Mathf.MoveToward(_open, EyeTarget, delta * 0.5f);
        var flutter = unrest >= 85 && !awake ? Mathf.Max(0, Mathf.Sin(_time * 31)) * 0.22f * Wobble("lid", 4) : 0;
        var roll = unrest >= 65 && !awake ? Mathf.Sin(_time * 5) * 0.09f : 0;
        var lid = Part("Lid");
        lid.Node.Rotation = lid.Rotation + new Vector3(-1.75f * Mathf.Max(_open, flutter), 0, roll);
        lid.Node.Scale = lid.Scale * new Vector3(1 + Mathf.Abs(roll) * 0.8f, 1, 1);
        var eye = Part("Auge");
        eye.Node.Rotation = eye.Rotation + new Vector3(0, awake ? Mathf.Sin(_time * 1.3f) * 0.35f * _open : roll * 3, 0);
    }

    private static string PartOf(string zone) => zone switch
    {
        "brustkorb" => "Brustkorb",
        "schulter" => "Schulter",
        "hand" => "Hand",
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
