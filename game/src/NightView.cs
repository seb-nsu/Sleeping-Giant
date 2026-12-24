using System.Collections.Generic;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Eule und Sternschnuppe. Liest nur den Zustand und rechnet keine Regeln.</summary>
public partial class NightView : Node3D
{
    private const float LeaveSeconds = 1.6f;

    // Sitzplatz der Eule je Zone, frei von Maschinen, Haufen und Adern: x und z auf dem Körper.
    private static readonly Dictionary<string, Vector2> Perches = new()
    {
        ["brustkorb"] = new(1.5f, 1.55f), ["ruecken"] = new(1.5f, 1.55f), ["schulter"] = new(4.05f, 1.3f), ["hand"] = new(-1.65f, 2.15f), ["bein"] = new(-5.95f, 0.6f),
        ["herz"] = new(2.02f, 0.05f), ["bart"] = new(6.32f, 0.05f), ["zopf"] = new(7.05f, 2.15f), ["augen"] = new(6.95f, 0.05f), ["ohr"] = new(6.45f, 0.3f),
    };

    // Woher die Sternschnuppe kommt. Flach und vor dem Körper, damit man sie über den Bauch ziehen sieht.
    private static readonly Vector3 StarWay = new(-6.5f, 2.6f, 2.2f);

    private readonly Dictionary<string, Vector3> _perches = [];
    private readonly Node3D _owl = new() { Visible = false }, _star = new() { Visible = false };
    private readonly Node3D[] _wings = [new(), new()];
    private readonly Node3D _head = new();
    private GiantView _giant = null!;
    private MineView _mine = null!;
    private NightRule _rule = null!;
    private Vector3 _perch;
    private float _time, _left = LeaveSeconds, _hoot;

    /// <summary>Wo die Eule sitzt oder gerade landet, null ohne Eule.</summary>
    public Vector3? OwlPosition => _owl.Visible && _left >= LeaveSeconds ? _owl.GlobalPosition + Vector3.Up * 0.2f : null;

    public void Setup(GiantView giant, MineView mine, NightRule rule, IEnumerable<string> zones)
    {
        (_giant, _mine, _rule) = (giant, mine, rule);
        foreach (var zone in zones)
        {
            _perches[zone] = mine.Stand(zone, Perches[zone]);
        }

        AddChild(_owl);
        AddChild(_star);
        BuildOwl();
        BuildStar();
    }

    /// <summary>Sie plustert sich beim Rufen auf.</summary>
    public void Hoot() => _hoot = 1;

    public void Show(RunState state, float delta)
    {
        _time += delta;
        _hoot = Mathf.MoveToward(_hoot, 0, delta * 1.2f);
        ShowOwl(state, delta);
        _star.Visible = state.Star is not null;
        if (state.Star is { } star)
        {
            var left = (float)GiantCore.SimTime.ToSeconds(star.DueTick - state.Tick) / (float)_rule.Star.FallSeconds;
            _star.Position = _mine.VeinPosition(star.ZoneKey, state.VeinsRevealed + 1) + StarWay * Mathf.Max(0, left);
        }
    }

    private void ShowOwl(RunState state, float delta)
    {
        var flap = false;
        if (state.Owl is { } owl)
        {
            _perch = _giant.Follow(owl.ZoneKey, _perches[owl.ZoneKey]);
            _owl.Visible = true;
            // Vor dem ersten Ruf fliegt sie an.
            var way = owl.HootsLeft == _rule.Owl.Hoots ? Mathf.Clamp((float)GiantCore.SimTime.ToSeconds(owl.NextTick - state.Tick) / (float)_rule.Owl.ArriveSeconds, 0, 1) : 0;
            _owl.Position = _perch + new Vector3(-2.6f * way, 2.4f * way * way, -0.5f * way);
            flap = way > 0.02f;
            _left = LeaveSeconds;
        }
        else if (_owl.Visible)
        {
            // Weggeflogen: nach rechts oben aus dem Bild.
            _left = _left >= LeaveSeconds ? 0 : _left + delta;
            var way = _left / LeaveSeconds;
            _owl.Position = _perch + new Vector3(5 * way * way, 4 * way, -0.5f * way);
            flap = true;
            _owl.Visible = _left < LeaveSeconds;
        }

        var spread = flap ? 1.25f + 0.75f * Mathf.Sin(_time * 22) : 0.08f;
        (_wings[0].Rotation, _wings[1].Rotation) = (new Vector3(0, 0, -spread), new Vector3(0, 0, spread));
        // Sitzt sie, schaut sie sich um. Beim Rufen wird sie kurz dicker.
        _head.Rotation = new Vector3(0, flap ? 0 : 0.7f * Mathf.Sin(_time * 1.3f), 0);
        _owl.Scale = Vector3.One * (0.55f * (1 + 0.22f * Mathf.Sin(_hoot * Mathf.Pi)));
    }

    private void BuildOwl()
    {
        var brown = new Color(0.42f, 0.27f, 0.16f);
        var pale = new Color(0.80f, 0.68f, 0.50f);
        Box(_owl, "eule", brown, new Vector3(0.42f, 0.55f, 0.36f), new Vector3(0, 0.34f, 0));
        Box(_owl, "eule_hell", pale, new Vector3(0.28f, 0.38f, 0.04f), new Vector3(0, 0.31f, 0.19f));
        foreach (var side in new[] { -1, 1 })
        {
            Box(_owl, "schnabel", new Color(0.95f, 0.62f, 0.18f), new Vector3(0.1f, 0.06f, 0.16f), new Vector3(0.1f * side, 0.03f, 0.12f));
            var wing = _wings[side < 0 ? 0 : 1];
            wing.Position = new Vector3(0.22f * side, 0.56f, 0);
            _owl.AddChild(wing);
            Box(wing, "eule_dunkel", new Color(0.29f, 0.18f, 0.11f), new Vector3(0.08f, 0.5f, 0.3f), new Vector3(0.04f * side, -0.25f, 0));
            Box(_head, "eule_hell", pale, new Vector3(0.21f, 0.22f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.2f));
            Box(_head, "eulenauge", new Color(1, 0.80f, 0.22f), new Vector3(0.13f, 0.13f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.225f));
            Box(_head, "schwarz", new Color(0.03f, 0.02f, 0.03f), new Vector3(0.06f, 0.07f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.24f));
            Box(_head, "eule", brown, new Vector3(0.1f, 0.14f, 0.1f), new Vector3(0.18f * side, 0.41f, 0.05f));
        }

        _head.Position = new Vector3(0, 0.6f, 0);
        _owl.AddChild(_head);
        Box(_head, "eule", brown, new Vector3(0.5f, 0.36f, 0.38f), new Vector3(0, 0.18f, 0));
        Box(_head, "schnabel", new Color(0.95f, 0.62f, 0.18f), new Vector3(0.07f, 0.1f, 0.08f), new Vector3(0, 0.09f, 0.23f));
    }

    private void BuildStar()
    {
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.80f, 0.97f, 1) };
        var tail = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.45f, 0.85f, 1, 0.55f),
        };
        _star.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.11f, Height = 0.22f, RadialSegments = 6, Rings = 3 }, MaterialOverride = glow });
        // Der Schweif zeigt dorthin, woher sie kommt.
        var from = StarWay.Normalized();
        _star.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.005f, BottomRadius = 0.09f, Height = 1.7f, RadialSegments = 5, Rings = 0 }, MaterialOverride = tail,
            Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, from)), from * 0.85f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _star.AddChild(new OmniLight3D { LightColor = new Color(0.55f, 0.9f, 1), LightEnergy = 2.2f, OmniRange = 2.5f });
    }

    private static void Box(Node3D parent, string name, Color color, Vector3 size, Vector3 at) =>
        parent.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = Look.Material(name, color), Position = at });
}
