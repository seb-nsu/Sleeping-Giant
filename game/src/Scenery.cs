using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>Kulisse um Brom: Himmel, Berge, Wald, Wiese, Licht und Glühwürmchen. Hat keine Wirkung im Spiel.</summary>
public partial class Scenery : Node3D
{
    // Hintere Kante der Wiese. Dahinter stehen Berge und Himmel.
    private const float Edge = -9;

    private static readonly Vector2 SkySize = new(80, 24);
    private int _roll;

    public override void _Ready()
    {
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -32, 0), LightColor = new Color(0.80f, 0.86f, 1), LightEnergy = 1.25f, ShadowEnabled = true,
            ShadowBias = 0.12f, ShadowNormalBias = 3,
        });
        AddChild(new OmniLight3D
        {
            Position = new Vector3(-2.7f, 0.9f, 4.8f), LightColor = new Color(1, 0.62f, 0.28f), LightEnergy = 0.8f, OmniRange = 3.4f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color,
                BackgroundColor = new Color(0.02f, 0.03f, 0.08f),
                AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.50f, 0.55f, 0.75f),
                AmbientLightEnergy = 0.55f,
            },
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(90, 40) },
            Position = new Vector3(0, 0, Edge + 20),
            MaterialOverride = Look.Material("boden", new Color(0.13f, 0.21f, 0.12f)),
        });

        AddSky();
        var hills = Look.Load("berge");
        (hills.Position, hills.Scale) = (new Vector3(0, 0, Edge - 1), new Vector3(0.75f, 0.42f, 0.42f));
        AddChild(hills);

        // Waldrand hinter Brom, davor Wiese. Der Weg der Wagen bleibt frei.
        Scatter("tanne", 220, new Rect2(-24, Edge + 0.3f, 46, 4.6f), 0.4f, 0.75f);
        Scatter("fels", 14, new Rect2(-14, -3.6f, 28, 1.2f), 0.35f, 0.8f);
        Scatter("gras", 90, new Rect2(-14, 2.4f, 10.5f, 4), 0.4f, 0.8f);
        Scatter("gras", 90, new Rect2(4.6f, 2.2f, 10, 4.4f), 0.4f, 0.8f);
        Scatter("fels", 7, new Rect2(-14, 3, 9.5f, 3), 0.3f, 0.65f);
        Scatter("fels", 6, new Rect2(5, 3, 8, 3), 0.3f, 0.65f);
        Scatter("tanne", 16, new Rect2(-15, 2.9f, 8.5f, 2.5f), 0.35f, 0.65f);
        AddFireflies();
    }

    private void AddSky()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/spatial_welt_nacht.gdshader") };
        const float below = 2;
        material.SetShaderParameter("size", SkySize);
        material.SetShaderParameter("horizon", SkySize.Y - below);
        material.SetShaderParameter("moon", new Vector2(SkySize.X / 2 + 3.3f, SkySize.Y - below - 1.95f));
        material.SetShaderParameter("moon_radius", 0.5f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = SkySize },
            Position = new Vector3(0, SkySize.Y / 2 - below, Edge - 3),
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private void Scatter(string model, int count, Rect2 area, float small, float big)
    {
        for (var i = 0; i < count; i++)
        {
            var node = Look.Load(model);
            node.Position = new Vector3(area.Position.X + Roll() * area.Size.X, 0, area.Position.Y + Roll() * area.Size.Y);
            node.RotateY(Roll() * Mathf.Tau);
            node.Scale = Vector3.One * Mathf.Lerp(small, big, Roll());
            AddChild(node);
        }
    }

    private void AddFireflies() => AddChild(new CpuParticles3D
    {
        Position = new Vector3(2, 0.7f, 3.2f), Amount = 26, Lifetime = 7, Preprocess = 7,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(8, 0.5f, 2),
        Direction = Vector3.Up, Spread = 180, Gravity = Vector3.Zero, InitialVelocityMin = 0.05f, InitialVelocityMax = 0.2f,
        ScaleAmountCurve = Swell(),
        Mesh = new SphereMesh
        {
            Radius = 0.014f, Height = 0.028f, RadialSegments = 4, Rings = 2,
            Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.85f, 1, 0.4f) },
        },
    });

    /// <summary>Erst wachsen, dann wieder verschwinden.</summary>
    public static Curve Swell()
    {
        var curve = new Curve();
        curve.AddPoint(new Vector2(0, 0));
        curve.AddPoint(new Vector2(0.4f, 1));
        curve.AddPoint(new Vector2(1, 0));
        return curve;
    }

    private float Roll() => (float)StableHash.Unit(0, _roll++, "scenery");
}
