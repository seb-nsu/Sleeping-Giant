using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>
/// Die Herzkammer in seiner Brust, nach dem Horn: ein Loch mit steinernem Rand, dahinter schlägt sein Herz. Zwei Reihen Rippen schließen
/// sich davor im Takt. Kurz vorher zittern sie, und das Licht wird schwächer. Liest nur den Zustand.
/// </summary>
public partial class ChamberView : Node3D
{
    private const float HalfWidth = 0.95f, HalfHeight = 0.62f;

    /// <summary>Mitte des Lochs auf dem Körper, von vorn gesehen.</summary>
    private static readonly Vector2 Middle = new(0.95f, 1.72f);

    private readonly Node3D _heart = new();
    private readonly Node3D[] _ribs = [new(), new()];
    private readonly OmniLight3D _light = new() { LightColor = new Color(1, 0.32f, 0.22f), OmniRange = 3.2f, Position = new Vector3(0, 0, 0.9f) };
    private readonly Node3D _pile = Look.Load("haufen");
    private GiantView _giant = null!;
    private Vector3 _rest;
    private float _time, _shut = 1, _grown;

    /// <summary>Mitte der Kammer, dorthin schlägt man.</summary>
    public Vector3 Center => _giant.Follow("brustkorb", _rest);

    /// <summary>Hier laden die Wagen: unter dem Rand, vor seinem Arm.</summary>
    public Vector3 Mouth { get; private set; }

    public void Setup(GiantView giant)
    {
        _giant = giant;
        // So weit vorn, dass der Bauch nirgends durch das Loch ragt.
        var front = Enumerable.Range(0, 25).Select(i => giant.FrontAt("brustkorb", Middle.X + HalfWidth * (i % 5 - 2) / 2f, Middle.Y + HalfHeight * (i / 5 - 2) / 2f))
            .Where(float.IsFinite).DefaultIfEmpty(2.4f).Max();
        _rest = new Vector3(Middle.X, Middle.Y, front + 0.04f);
        var low = Middle.Y - HalfHeight - 0.12f;
        Mouth = new Vector3(Middle.X, low, new[] { "schulter", "hand", "brustkorb" }.Select(z => giant.FrontAt(z, Middle.X, low)).Where(float.IsFinite).Append(front).Max() + 0.16f);
        Visible = false;
        Build();
    }

    /// <param name="pulse">Schein des Herzschlags, 1 beim Schlag.</param>
    public void Show(RunState state, float delta, float pulse)
    {
        Visible = state.Chamber is not null && state.Result is null;
        if (state.Chamber is not { } chamber || !Visible)
        {
            return;
        }

        _time += delta;
        _grown = Mathf.Min(1, _grown + delta / 1.2f);
        Position = Center;
        Scale = Vector3.One * Mathf.SmoothStep(0, 1, _grown);
        _shut = Mathf.MoveToward(_shut, chamber.Open ? 0 : 1, delta * 5);
        // In der letzten Sekunde vor dem Zuschnappen zittern die Rippen und rücken schon etwas vor.
        var warns = chamber.Open && chamber.Left < 1 ? 1 - (float)chamber.Left : 0;
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1 : 1;
            _ribs[i].Position = new Vector3(side * (HalfWidth * (1 - _shut * 0.98f) - 0.16f * warns) + Mathf.Sin(_time * 55 + i) * 0.018f * warns, 0, 0.12f);
            _ribs[i].Scale = new Vector3(Mathf.Max(0.12f, _shut), 1, 1);
        }

        _heart.Scale = Vector3.One * (1 + 0.16f * pulse);
        _light.LightEnergy = (0.5f + 2.2f * (1 - _shut)) * (1 - 0.5f * warns) * (0.7f + 0.5f * pulse);
        var size = Mathf.Pow((float)state.Unsecured.GetValueOrDefault(Chamber.Zone) / 60, 1 / 3f);
        (_pile.Visible, _pile.Scale) = (size > 0.15f, Vector3.One * MineView.Small * Mathf.Clamp(size, 0.15f, 3));
    }

    private void Build()
    {
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.20f, 0.03f, 0.05f) };
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 0.04f, RadialSegments = 14, Rings = 0 }, MaterialOverride = glow,
            Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2).ScaledLocal(new Vector3(HalfWidth, 1, HalfHeight)), Vector3.Zero),
        });

        // Das Herz ist aus demselben Stein wie die Herzsteine.
        var stone = Look.Load("herzstein");
        (stone.Scale, stone.Position) = (Vector3.One * 1.05f, new Vector3(0, -0.42f, 0));
        _heart.AddChild(stone);
        _heart.Position = new Vector3(0, 0, 0.06f);
        AddChild(_heart);

        var rock = Look.Material("rippe_rand", new Color(0.36f, 0.40f, 0.47f));
        for (var i = 0; i < 16; i++)
        {
            var angle = Mathf.Tau * i / 16;
            var size = 0.17f + 0.05f * (i * 7 % 3);
            AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = size, Height = size * 1.7f, RadialSegments = 6, Rings = 3 }, MaterialOverride = rock,
                Position = new Vector3(Mathf.Cos(angle) * (HalfWidth + 0.08f), Mathf.Sin(angle) * (HalfHeight + 0.08f), 0.10f), Rotation = new Vector3(0, 0, angle),
            });
            if (i % 3 == 0)
            {
                AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.07f, Height = 0.12f, RadialSegments = 5, Rings = 2 }, MaterialOverride = Look.Material("gold", new Color(1, 0.66f, 0.08f)),
                    Position = new Vector3(Mathf.Cos(angle + 0.2f) * (HalfWidth - 0.14f), Mathf.Sin(angle + 0.2f) * (HalfHeight - 0.1f), 0.10f),
                });
            }
        }

        var bone = Look.Material("rippe", new Color(0.86f, 0.82f, 0.70f));
        for (var i = 0; i < 2; i++)
        {
            AddChild(_ribs[i]);
            for (var row = 0; row < 5; row++)
            {
                // Jede Rippe reicht vom Rand bis zur Mitte, oben und unten sind sie kürzer.
                var y = (row - 2) * 0.23f;
                var length = HalfWidth * Mathf.Sqrt(1 - Mathf.Pow(y / (HalfHeight + 0.05f), 2));
                _ribs[i].AddChild(new MeshInstance3D
                {
                    Mesh = new CapsuleMesh { Radius = 0.095f, Height = length + 0.1f, RadialSegments = 6, Rings = 1 }, MaterialOverride = bone,
                    Position = new Vector3((i == 0 ? -1 : 1) * length / 2, y, 0.05f), Rotation = new Vector3(0, 0, Mathf.Pi / 2 + (i == 0 ? 0.06f : -0.06f)),
                });
            }
        }

        AddChild(_light);
        _pile.Position = Mouth - _rest;
        AddChild(_pile);
    }
}
