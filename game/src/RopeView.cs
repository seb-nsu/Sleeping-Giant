using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>Seilbahnen: zwei Seile vom Mast auf Brom zum Mast am Lager, daran Kübel im Umlauf. Nur Anzeige, das Gold rechnet der Kern.</summary>
public partial class RopeView : Node3D
{
    // Höhe und Halbmesser des Umlenkrads im Modell, Abstand der Kübel und ihr Tempo in Metern.
    private const float WheelHeight = 2.2f * MineView.Small, WheelRadius = 0.40f * MineView.Small, Gap = 0.95f, Speed = 0.55f;
    private const int Pieces = 10;

    private static readonly Mesh RopeMesh = new CylinderMesh { TopRadius = 0.009f, BottomRadius = 0.009f, Height = 1, RadialSegments = 4, Rings = 0 };

    private readonly Dictionary<int, Line> _lines = [];
    private Node3D _valley = null!;
    private float _pale;

    /// <summary>Ein voller Kübel kommt am Lager an.</summary>
    public event Action? Arrived;

    private sealed class Line
    {
        public required MeshInstance3D[] Rope { get; init; }
        public required Node3D[] Buckets { get; init; }
        public required bool[] Full { get; init; }
        public float Way { get; set; }
        public float Pace { get; set; }
    }

    public void Setup(Vector3 valley)
    {
        _valley = Look.Load("seilbahn");
        (_valley.Position, _valley.Scale, _valley.Visible) = (valley, Vector3.One * MineView.Small, false);
        AddChild(_valley);
    }

    /// <inheritdoc cref="WorksView.Fade"/>
    public void Fade(float pale)
    {
        if (Mathf.IsEqualApprox(pale, _pale))
        {
            return;
        }

        _pale = pale;
        foreach (var piece in _lines.Values.SelectMany(l => l.Rope))
        {
            piece.SetInstanceShaderParameter("pale", pale);
        }
    }

    /// <param name="mast">Mast auf Brom, dessen Rad sich mitdreht.</param>
    /// <param name="running">Es gibt etwas zu holen und die Zone ist offen.</param>
    public void Show(int id, Node3D mast, bool running, float delta)
    {
        var (top, bottom) = (mast.Position + Vector3.Up * WheelHeight, _valley.Position + Vector3.Up * WheelHeight);
        var side = (bottom - top).Cross(Vector3.Up).Normalized() * WheelRadius;
        var length = top.DistanceTo(bottom);
        if (!_lines.TryGetValue(id, out var line))
        {
            line = _lines[id] = Build(Math.Max(2, Mathf.RoundToInt(2 * length / Gap)));
            _pale = -1; // Das neue Seil bekommt im nächsten Bild dieselbe Blässe.
        }

        _valley.Visible = true;
        // Läuft weich an und aus, statt bei jedem Krümel Gold zu ruckeln.
        line.Pace = Mathf.MoveToward(line.Pace, running ? Speed : 0, delta * 0.4f);
        line.Way = (line.Way + line.Pace * delta / length) % 2;
        foreach (var node in new[] { mast, _valley })
        {
            ((Node3D)node.FindChild("Umlenkrad", true, false)).RotateY(-line.Pace * delta / WheelRadius);
        }

        Vector3 At(float way, float half) => top.Lerp(bottom, way) + side * half + Vector3.Down * 0.22f * length * way * (1 - way);
        for (var i = 0; i < line.Rope.Length; i++)
        {
            var (half, step) = (i < Pieces ? 1 : -1, i % Pieces);
            var (from, to) = (At((float)step / Pieces, half), At((step + 1f) / Pieces, half));
            var along = to - from;
            var third = along.Cross(Vector3.Back).Normalized();
            line.Rope[i].Transform = new Transform3D(new Basis(third, along, third.Cross(along).Normalized()), (from + to) / 2);
        }

        for (var i = 0; i < line.Buckets.Length; i++)
        {
            // 0 bis 1: voll hinunter, 1 bis 2: leer hinauf.
            var way = (line.Way + 2f * i / line.Buckets.Length) % 2;
            var down = way < 1;
            if (down && way < 0.1f && running)
            {
                line.Full[i] = true;
            }
            else if (!down && line.Full[i])
            {
                line.Full[i] = false;
                Arrived?.Invoke();
            }

            var bucket = line.Buckets[i];
            bucket.Position = At(down ? way : 2 - way, down ? 1 : -1);
            bucket.Rotation = new Vector3(0, 0, Mathf.Sin(line.Way * 40 + i * 2) * 0.05f * line.Pace / Speed);
            ((Node3D)bucket.FindChild("Ladung", true, false)).Visible = line.Full[i];
        }
    }

    public void Remove(int id)
    {
        if (_lines.Remove(id, out var line))
        {
            foreach (var node in line.Rope.Concat(line.Buckets))
            {
                node.QueueFree();
            }
        }

        _valley.Visible = _lines.Count > 0;
    }

    /// <summary>Brom steht auf: Die Seile reißen, die Kübel fallen zu Boden.</summary>
    public void Collapse()
    {
        foreach (var line in _lines.Values)
        {
            foreach (var piece in line.Rope)
            {
                piece.Visible = false;
            }

            foreach (var bucket in line.Buckets)
            {
                var height = bucket.Position.Y;
                var fall = CreateTween().SetParallel();
                fall.TweenProperty(bucket, "position:y", 0.12f, 0.25 + 0.2 * Mathf.Sqrt(height)).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                fall.TweenProperty(bucket, "rotation:z", 1.4f, 0.5);
            }
        }
    }

    private Line Build(int count)
    {
        T Add<T>(T node)
            where T : Node3D
        {
            AddChild(node);
            return node;
        }

        var material = Look.Material("seil", new Color(0.62f, 0.55f, 0.42f));
        return new Line
        {
            Rope = [.. Enumerable.Range(0, Pieces * 2).Select(_ => Add(new MeshInstance3D { Mesh = RopeMesh, MaterialOverride = material }))],
            Buckets = [.. Enumerable.Range(0, count).Select(_ =>
            {
                var bucket = Add(Look.Load("gondel"));
                bucket.Scale = Vector3.One * MineView.Small;
                return bucket;
            })],
            Full = new bool[count],
        };
    }
}
