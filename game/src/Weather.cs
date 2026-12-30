using System.Linq;
using Godot;
using GiantCore;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Gewitter: Wolken ziehen auf, ein Blitz mit dem Donner, danach Regen. Liest nur den Zustand.</summary>
public partial class Weather : Node3D
{
    private readonly CpuParticles3D _rain = new()
    {
        Position = new Vector3(0, 9, 2.5f), Emitting = false, Amount = 900, Lifetime = 0.75, Preprocess = 0,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(12, 1.2f, 3.5f),
        Direction = new Vector3(-0.12f, -1, 0), Spread = 1.5f, Gravity = new Vector3(0, -6, 0), InitialVelocityMin = 11, InitialVelocityMax = 14,
        Mesh = new BoxMesh
        {
            Size = new Vector3(0.018f, 0.38f, 0.018f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.62f, 0.74f, 0.95f, 0.5f),
            },
        },
    };

    private readonly DirectionalLight3D _flash = new() { RotationDegrees = new Vector3(-55, 40, 0), LightColor = new Color(0.78f, 0.86f, 1), LightEnergy = 0, Visible = false };
    private readonly Node3D _clouds = new() { Visible = false };
    private float _bright, _gather, _time;

    /// <summary>Wie dunkel die Wolken das Bild machen, 0 bis 1.</summary>
    public float Dark => _gather;

    public override void _Ready()
    {
        AddChild(_rain);
        AddChild(_flash);
        AddChild(_clouds);
        // Flache Wolken vor Mond und Bergen. Sie ziehen von beiden Seiten zusammen.
        foreach (var (x, y, wide) in new[] { (-6.2f, 7.3f, 4.6f), (-1.4f, 7.9f, 5.4f), (3.6f, 7.2f, 5f), (7.4f, 7.9f, 4.4f), (0.8f, 6.9f, 3.2f) })
        {
            var cloud = new Node3D { Position = new Vector3(x, y, -6) };
            foreach (var i in Enumerable.Range(0, 4))
            {
                cloud.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.5f, Height = 0.62f, RadialSegments = 9, Rings = 5 }, Position = new Vector3((i - 1.5f) * wide * 0.24f, 0.16f * (i % 2), 0),
                    Scale = new Vector3(wide * 0.42f, 1.15f + 0.3f * (i % 2), 1), MaterialOverride = Look.Material("wolke", new Color(0.13f, 0.15f, 0.23f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
            }

            _clouds.AddChild(cloud);
        }
    }

    /// <summary>Ein Blitz. Er wird nur einmal hell und klingt weich aus, statt zu flackern.</summary>
    public void Strike() => _bright = 1;

    public void Show(RunState state, StormRule? rule, float delta)
    {
        _time += delta;
        var storm = rule is null ? null : state.Storm;
        _gather = Mathf.MoveToward(_gather, storm is null ? 0 : 1, delta / (storm is null ? 4 : (float)(rule?.WarnSeconds ?? 6) * 0.7f));
        _rain.Emitting = storm is not null && state.Tick >= storm.ThunderTick && storm.EndTick - state.Tick > SimTime.ToTicks(1);
        _clouds.Visible = _gather > 0.01f;
        for (var i = 0; i < _clouds.GetChildCount(); i++)
        {
            var cloud = _clouds.GetChild<Node3D>(i);
            cloud.Scale = Vector3.One * Mathf.SmoothStep(0, 1, Mathf.Clamp(_gather * 1.6f - i * 0.12f, 0.001f, 1)) * (1 + 0.02f * Mathf.Sin(_time * 1.1f + i));
        }

        _bright = Mathf.MoveToward(_bright, 0, delta * 1.5f);
        (_flash.Visible, _flash.LightEnergy) = (_bright > 0, 1.5f * _bright * _bright);
    }
}
