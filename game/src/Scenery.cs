using System;
using System.Collections.Generic;
using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>Kulisse um Brom: Himmel, Berge, Wald, Wiese, Licht und Glühwürmchen. Hat keine Wirkung im Spiel.</summary>
public partial class Scenery : Node3D
{
    private const float LampEnergy = 0.9f, LampRange = 1.5f;

    // Hintere Kante der Wiese. Dahinter stehen Berge und Himmel.
    private const float Edge = -9;

    private static readonly Vector2 SkySize = new(80, 24);

    // Größe von boden.png in Metern, siehe BODEN in tools/modelle/kulisse.py.
    private static readonly Vector2 Painted = new(48, 20);

    // Grubenlampen am Gleis und am Lager (x, z).
    // Gleise vor dem Kopf (x und z), nur im fertigen Spiel.
    private static readonly Rect2 RightTrack = new(4.4f, 2.9f, 4.1f, 0.85f);

    private static readonly Vector2[] Lanterns = [new(-3.55f, 3.75f), new(-1.35f, 3.78f), new(1.3f, 3.78f), new(2.95f, 3.2f)];
    private readonly List<OmniLight3D> _lamps = [];
    private readonly List<Node3D> _posts = [];
    private readonly List<(Node3D Bird, Vector3 From, Vector3 Way, float Late)> _birds = [];
    private Godot.Environment _world = null!;
    private DirectionalLight3D _moon = null!;
    private int _roll;
    private float _swing, _flight = -1;
    private Color _mood = Calm;

    // Das Licht der Nacht folgt seinem Schlaf: blau, solange er tief schläft, violett im Traum, rötlich kurz vor dem Erwachen.
    private static readonly Color Calm = new(0.50f, 0.55f, 0.75f), Uneasy = new(0.55f, 0.54f, 0.70f), Dreaming = new(0.66f, 0.45f, 0.92f), Close = new(0.98f, 0.44f, 0.42f);

    public override void _Ready()
    {
        AddChild(_moon = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -32, 0), LightColor = new Color(0.80f, 0.86f, 1), LightEnergy = 1.25f, ShadowEnabled = true,
            ShadowBias = 0.12f, ShadowNormalBias = 3,
        });
        AddChild(new OmniLight3D
        {
            Position = new Vector3(-2.7f, 0.9f, 4.8f), LightColor = new Color(1, 0.62f, 0.28f), LightEnergy = 0.8f, OmniRange = 3.4f,
        });
        var world = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.02f, 0.03f, 0.08f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.50f, 0.55f, 0.75f),
            AmbientLightEnergy = 0.55f,
        };
        _world = world;
        Atmosphere.Bind(world);
        AddChild(new WorldEnvironment { Environment = world });
        // Unter dem gemalten Stück liegt einfarbige Wiese, falls die Kamera beim Aufstehen weiter hinaussieht.
        AddGround(new Vector2(90, 40), -0.02f, Look.Material("boden", new Color(0.09f, 0.15f, 0.09f)));
        AddGround(Painted, 0, Look.Painted(GD.Load<Texture2D>("res://assets/modelle/boden.png")));

        AddSky();
        var hills = Look.Load("berge");
        hills.Position = new Vector3(0, 0, Edge - 1);
        AddChild(hills);

        // Waldrand hinter Brom, davor Wiese. Der Weg der Wagen bleibt frei.
        Scatter(["tanne", "tanne", "fichte"], 230, new Rect2(-24, Edge + 0.3f, 48, 4.6f), 0.45f, 0.95f);
        Scatter(["stumpf"], 9, new Rect2(-20, -5.2f, 40, 1.4f), 0.5f, 0.8f);
        Scatter(["fels"], 14, new Rect2(-14, -3.6f, 28, 1.2f), 0.35f, 0.8f);
        foreach (var meadow in new[] { new Rect2(-14, 2.4f, 10, 4), new Rect2(4.6f, 2.2f, 10, 4.4f), new Rect2(-0.9f, 4.1f, 6, 2.4f) })
        {
            Scatter(["gras", "gras", "blumen"], 70, meadow, 0.4f, 0.75f);
            Scatter(["pilze"], 3, meadow, 0.4f, 0.65f);
            Scatter(["fels"], 6, meadow, 0.25f, 0.6f);
        }

        Scatter(["tanne", "fichte"], 16, new Rect2(-15, 2.9f, 8.5f, 2.5f), 0.4f, 0.75f);
        Scatter(["tanne", "fichte"], 8, new Rect2(7.5f, 2.6f, 7, 2.5f), 0.4f, 0.75f);
        foreach (var at in Session.Full ? [.. Lanterns, new Vector2(4.35f, 3.78f), new Vector2(6.75f, 3.78f)] : Lanterns)
        {
            AddLantern(at);
        }

        AddFireflies();
    }

    private void AddGround(Vector2 size, float height, Material material) => AddChild(new MeshInstance3D
    {
        Mesh = new PlaneMesh { Size = size }, Position = new Vector3(0, height, Edge + size.Y / 2), MaterialOverride = material,
    });

    private void AddLantern(Vector2 at)
    {
        var post = Look.Load("laterne");
        (post.Position, post.Scale) = (new Vector3(at.X, 0, at.Y), Vector3.One * 0.42f);
        var lamp = new OmniLight3D { Position = new Vector3(0.22f, 0.72f, 0.12f), LightColor = new Color(1, 0.66f, 0.30f), LightEnergy = LampEnergy, OmniRange = LampRange };
        post.AddChild(lamp);
        _lamps.Add(lamp);
        _posts.Add(post);
        AddChild(post);
    }

    /// <summary>Färbt das Umgebungslicht nach seinem Schlaf und dunkelt es bei Gewitter ab. Weich, damit nie ein Sprung als Zeichen gelesen wird.</summary>
    public void Tint(float unrest, float dark, float delta)
    {
        var target = unrest >= Session.Threshold("schwelle") ? Close : unrest >= Session.Threshold("traum") ? Dreaming : unrest >= Session.Threshold("unruhig") ? Uneasy : Calm;
        _mood = _mood.Lerp(target, 1 - Mathf.Exp(-0.9f * delta));
        _world.AmbientLightColor = _mood;
        _world.AmbientLightEnergy = 0.55f * (1 - 0.35f * dark);
        // Das Mondlicht nimmt halb so viel davon an, damit Haut und Moos erkennbar bleiben.
        _moon.LightColor = new Color(0.80f, 0.86f, 1).Lerp(new Color(_mood.R * 1.35f, _mood.G * 1.35f, _mood.B * 1.1f), 0.5f * Mathf.Min(1, Distance(_mood) * 4));
        _moon.LightEnergy = 1.25f * (1 - 0.35f * dark);
        _world.FogLightColor = new Color(0.15f, 0.19f, 0.33f).Lerp(new Color(_mood.R * 0.36f, _mood.G * 0.30f, _mood.B * 0.40f), 0.7f) * (1 - 0.4f * dark);
        _swing = Mathf.MoveToward(_swing, 0, delta * 0.35f);
        for (var i = 0; i < _posts.Count; i++)
        {
            _posts[i].Rotation = new Vector3(0, 0, 0.16f * _swing * Mathf.Sin(_swing * 26 + i));
        }

        FlyBirds(delta);
    }

    /// <summary>Er wacht auf: Vögel fliegen aus dem Wald auf, die Lampen schwingen.</summary>
    public void Alarm()
    {
        (_swing, _flight) = (1, 0);
        foreach (var i in System.Linq.Enumerable.Range(0, 16))
        {
            var bird = new Node3D { Visible = false };
            foreach (var side in new[] { -1, 1 })
            {
                var wing = new Node3D();
                Visitor.Box(wing, "schwarz", new Color(0.09f, 0.02f, 0.03f), new Vector3(0.20f, 0.02f, 0.09f), new Vector3(0.10f * side, 0, 0));
                bird.AddChild(wing);
            }

            AddChild(bird);
            _birds.Add((bird, new Vector3(-9 + 18 * Roll(), 0.7f, -4.6f - 2 * Roll()), new Vector3(-1.2f + 2.4f * Roll(), 2.1f + 1.1f * Roll(), 0), 0.5f * Roll()));
        }
    }

    /// <summary>Wie weit das Licht vom ruhigen Blau entfernt ist.</summary>
    private static float Distance(Color mood) => new Vector3(mood.R - Calm.R, mood.G - Calm.G, mood.B - Calm.B).Length();

    private void FlyBirds(float delta)
    {
        if (_flight < 0)
        {
            return;
        }

        _flight += delta;
        foreach (var (bird, from, way, late) in _birds)
        {
            var t = _flight - late;
            bird.Visible = t is > 0 and < 5;
            bird.Position = from + way * t;
            var flap = 0.7f * Mathf.Sin(t * 24 + late * 40);
            (((Node3D)bird.GetChild(0)).Rotation, ((Node3D)bird.GetChild(1)).Rotation) = (new Vector3(0, 0, -flap), new Vector3(0, 0, flap));
        }

        if (_flight > 6)
        {
            _flight = -1;
            _birds.ForEach(b => b.Bird.QueueFree());
            _birds.Clear();
        }
    }

    /// <summary>Die Lampen zucken im Takt seines Herzens, im tiefen Schlaf kaum, vor dem Erwachen deutlich.</summary>
    /// <param name="pulse">Schein des Herzschlags, 0 bis 1.</param>
    public void Flicker(float pulse, float unrest)
    {
        var strength = Mathf.Clamp((unrest - 20) / 65, 0, 1);
        foreach (var lamp in _lamps)
        {
            // Zwischen den Schlägen etwas dunkler, beim Schlag hell und weit.
            lamp.LightEnergy = LampEnergy * (1 - 0.35f * strength + 3.2f * strength * pulse);
            lamp.OmniRange = LampRange * (1 + 0.6f * strength * pulse);
        }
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

    /// <summary>Streut Modelle in eine Fläche. Mehrfach genannte kommen öfter vor.</summary>
    private void Scatter(string[] models, int count, Rect2 area, float small, float big)
    {
        for (var i = 0; i < count; i++)
        {
            var node = Look.Load(models[Math.Min((int)(Roll() * models.Length), models.Length - 1)]);
            node.Position = new Vector3(area.Position.X + Roll() * area.Size.X, 0, area.Position.Y + Roll() * area.Size.Y);
            node.RotateY(Roll() * Mathf.Tau);
            node.Scale = Vector3.One * Mathf.Lerp(small, big, Roll());
            if (Session.Full && RightTrack.HasPoint(new Vector2(node.Position.X, node.Position.Z)))
            {
                node.Free(); // Dort fahren Wagen zum Kopf.
                continue;
            }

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
