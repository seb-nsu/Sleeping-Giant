using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Was die Nacht bringt: Eule, Elster, Mücke, Sternschnuppe, Gewitter und das Summen. Liest nur den Zustand und rechnet keine Regeln.</summary>
public partial class NightView : Node3D
{
    // Sitzplatz der Gäste je Zone, frei von Maschinen, Haufen und Adern: x und z auf dem Körper.
    private static readonly Dictionary<string, Vector2> Perches = new()
    {
        ["brustkorb"] = new(1.5f, 1.55f), ["ruecken"] = new(1.5f, 1.55f), ["schulter"] = new(4.05f, 1.3f), ["hand"] = new(-1.65f, 2.15f), ["bein"] = new(-5.95f, 0.6f),
        ["herz"] = new(2.02f, 0.05f), ["bart"] = new(6.32f, 0.05f), ["zopf"] = new(7.05f, 2.15f), ["augen"] = new(6.95f, 0.05f), ["ohr"] = new(6.45f, 0.3f),
    };

    // Woher die Sternschnuppe kommt. Flach und vor dem Körper, damit man sie über den Bauch ziehen sieht.
    private static readonly Vector3 StarWay = new(-6.5f, 2.6f, 2.2f);

    // Dort steigen die Noten auf, wenn Ilse summt.
    private static readonly Vector3 Mouth = new(5.45f, 1.5f, 1.8f);

    private readonly Dictionary<string, Vector3> _perches = [];
    private readonly Visitor _owl = new(), _magpie = new(), _midge = new();
    private readonly Node3D _star = new() { Visible = false }, _head = new(), _beak = new(), _insect = new(), _notes = new() { Visible = false };
    private readonly Node3D[] _wings = [new(), new()], _black = [new(), new()], _gauze = [new(), new()];
    private readonly Weather _weather = new();
    private Node3D _loot = null!;
    private GiantView _giant = null!;
    private MineView _mine = null!;
    private NightRule _rule = null!;
    private float _time, _hoot, _song;

    public Vector3? OwlPosition => _owl.Seat;

    public Vector3? MagpiePosition => _magpie.Seat;

    public Vector3? MidgePosition => _midge.Seat;

    /// <inheritdoc cref="Weather.Dark"/>
    public float Dark => _weather.Dark;

    public void Setup(GiantView giant, MineView mine, NightRule rule, IEnumerable<string> zones)
    {
        (_giant, _mine, _rule) = (giant, mine, rule);
        foreach (var zone in zones)
        {
            _perches[zone] = mine.Stand(zone, Perches[zone]);
        }

        foreach (var node in new Node3D[] { _owl, _magpie, _midge, _star, _notes, _weather })
        {
            AddChild(node);
        }

        BuildOwl();
        BuildMagpie();
        BuildMidge();
        BuildStar();
        BuildNotes();
    }

    /// <summary>Sie plustert sich beim Rufen auf.</summary>
    public void Hoot() => _hoot = 1;

    public void Strike() => _weather.Strike();

    public void Show(RunState state, float delta)
    {
        _time += delta;
        ShowOwl(state, delta);
        ShowMagpie(state, delta);
        ShowMidge(state, delta);
        ShowNotes(state.Giant.Hum.IsHumming, delta);
        _weather.Show(state, _rule.Storm, delta);
        _star.Visible = state.Star is not null;
        if (state.Star is { } star)
        {
            var left = (float)SimTime.ToSeconds(star.DueTick - state.Tick) / (float)_rule.Star.FallSeconds;
            _star.Position = _mine.VeinPosition(star.ZoneKey, state.VeinsRevealed + 1) + StarWay * Mathf.Max(0, left);
        }
    }

    private Vector3 Perch(string zone) => _giant.Follow(zone, _perches[zone]);

    private static float Way(long due, long tick, double seconds) => (float)(SimTime.ToSeconds(due - tick) / seconds);

    private void Flap(Node3D[] wings, bool flies, float fast)
    {
        var spread = flies ? 1.25f + 0.75f * Mathf.Sin(_time * fast) : 0.08f;
        (wings[0].Rotation, wings[1].Rotation) = (new Vector3(0, 0, -spread), new Vector3(0, 0, spread));
    }

    private void ShowOwl(RunState state, float delta)
    {
        _hoot = Mathf.MoveToward(_hoot, 0, delta * 1.2f);
        // Vor dem ersten Ruf fliegt sie an.
        _owl.Move(state.Owl is { } owl ? Perch(owl.ZoneKey) : null, state.Owl is { } o && o.HootsLeft == _rule.Owl.Hoots ? Way(o.NextTick, state.Tick, _rule.Owl.ArriveSeconds) : 0, delta);
        Flap(_wings, _owl.Flies, 22);
        // Sitzt sie, schaut sie sich um. Beim Rufen wird sie kurz dicker.
        _head.Rotation = new Vector3(0, _owl.Flies ? 0 : 0.7f * Mathf.Sin(_time * 1.3f), 0);
        _owl.Scale = Vector3.One * (0.55f * (1 + 0.22f * Mathf.Sin(_hoot * Mathf.Pi)));
    }

    /// <summary>Sie pickt Funkelndes auf einen Haufen neben sich. Kurz bevor sie damit wegfliegt, hüpft sie.</summary>
    private void ShowMagpie(RunState state, float delta)
    {
        if (_rule.Magpie is not { } rule)
        {
            return;
        }

        var magpie = state.Magpie;
        var nervous = magpie is not null && magpie.LeavesTick - state.Tick < SimTime.ToTicks(rule.NervousSeconds);
        _magpie.Move(magpie is null ? null : Perch(magpie.ZoneKey) + (nervous ? Vector3.Up * 0.11f * Mathf.Abs(Mathf.Sin(_time * 11)) : Vector3.Zero), magpie is null ? 0 : Way(magpie.LandsTick, state.Tick, rule.ArriveSeconds), delta);
        Flap(_black, _magpie.Flies || (nervous && Mathf.Sin(_time * 11) > 0.6f), 26);
        _beak.Rotation = new Vector3(_magpie.Flies || nervous ? 0 : 0.9f * Mathf.Max(0, Mathf.Sin(_time * 4.5f)), 0, 0);
        _magpie.Scale = Vector3.One * 0.6f;
        // Der Haufen wächst mit der Beute, eine Zahl gibt es mit Absicht nicht. Verscheucht regnet er auf den Riesen, das zeigt MineView.
        var size = magpie is null ? 0 : Mathf.Pow((float)magpie.Loot / 25, 1 / 3f);
        _loot.Visible = size > 0.2f;
        _loot.Scale = Vector3.One * MineView.Small * Mathf.Clamp(size, 0.2f, 2.2f);
        _loot.Position = magpie is null ? Vector3.Zero : Perch(magpie.ZoneKey) + new Vector3(0.30f, 0, 0.10f);
    }

    /// <summary>Sie kreist, setzt sich und wird vor dem Stich immer aufgeregter.</summary>
    private void ShowMidge(RunState state, float delta)
    {
        if (_rule.Midge is not { } rule)
        {
            return;
        }

        var midge = state.Midge;
        var circle = midge is null ? 0 : 0.34f * Mathf.Clamp(Way(midge.BitesTick, state.Tick, rule.BiteSeconds), 0, 1);
        _midge.Move(midge is null ? null : Perch(midge.ZoneKey) + new Vector3(Mathf.Cos(_time * 5) * circle, 0.1f + circle * (0.9f + 0.4f * Mathf.Sin(_time * 7)), Mathf.Sin(_time * 5) * circle * 0.6f),
            midge is null ? 0 : Way(midge.LandsTick, state.Tick, rule.ArriveSeconds), delta);
        Flap(_gauze, true, 70);
        _insect.Rotation = new Vector3(0, midge is null ? 0.9f : -_time * 5 % Mathf.Tau, 0);
        _midge.Scale = Vector3.One * 0.62f;
    }

    private void ShowNotes(bool hums, float delta)
    {
        _song = Mathf.MoveToward(_song, hums ? 1 : 0, delta * 1.5f);
        _notes.Visible = _song > 0;
        for (var i = 0; i < _notes.GetChildCount(); i++)
        {
            var way = (_time * 0.28f + i / (float)_notes.GetChildCount()) % 1;
            var note = _notes.GetChild<Node3D>(i);
            note.Position = Mouth + new Vector3(-0.3f - 1.5f * way + 0.22f * Mathf.Sin(_time * 2.2f + i * 2), 0.5f + 1.9f * way, 0.4f);
            note.Rotation = new Vector3(0, 0, 0.25f * Mathf.Sin(_time * 3 + i));
            note.Scale = Vector3.One * Mathf.Max(0.001f, 0.75f * Mathf.Sin(way * Mathf.Pi) * _song);
        }
    }

    private void BuildOwl()
    {
        var brown = new Color(0.42f, 0.27f, 0.16f);
        var pale = new Color(0.80f, 0.68f, 0.50f);
        Visitor.Box(_owl, "eule", brown, new Vector3(0.42f, 0.55f, 0.36f), new Vector3(0, 0.34f, 0));
        Visitor.Box(_owl, "eule_hell", pale, new Vector3(0.28f, 0.38f, 0.04f), new Vector3(0, 0.31f, 0.19f));
        foreach (var side in new[] { -1, 1 })
        {
            Visitor.Box(_owl, "schnabel", new Color(0.95f, 0.62f, 0.18f), new Vector3(0.1f, 0.06f, 0.16f), new Vector3(0.1f * side, 0.03f, 0.12f));
            var wing = _wings[side < 0 ? 0 : 1];
            wing.Position = new Vector3(0.22f * side, 0.56f, 0);
            _owl.AddChild(wing);
            Visitor.Box(wing, "eule_dunkel", new Color(0.29f, 0.18f, 0.11f), new Vector3(0.08f, 0.5f, 0.3f), new Vector3(0.04f * side, -0.25f, 0));
            Visitor.Box(_head, "eule_hell", pale, new Vector3(0.21f, 0.22f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.2f));
            Visitor.Box(_head, "eulenauge", new Color(1, 0.80f, 0.22f), new Vector3(0.13f, 0.13f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.225f));
            Visitor.Box(_head, "schwarz", new Color(0.03f, 0.02f, 0.03f), new Vector3(0.06f, 0.07f, 0.04f), new Vector3(0.115f * side, 0.18f, 0.24f));
            Visitor.Box(_head, "eule", brown, new Vector3(0.1f, 0.14f, 0.1f), new Vector3(0.18f * side, 0.41f, 0.05f));
        }

        _head.Position = new Vector3(0, 0.6f, 0);
        _owl.AddChild(_head);
        Visitor.Box(_head, "eule", brown, new Vector3(0.5f, 0.36f, 0.38f), new Vector3(0, 0.18f, 0));
        Visitor.Box(_head, "schnabel", new Color(0.95f, 0.62f, 0.18f), new Vector3(0.07f, 0.1f, 0.08f), new Vector3(0, 0.09f, 0.23f));
    }

    /// <summary>Schwarz-weiß mit langem Schwanz, schaut nach links zur Kamera gedreht.</summary>
    private void BuildMagpie()
    {
        Color dark = new(0.09f, 0.10f, 0.15f), white = new(0.90f, 0.92f, 0.95f), blue = new(0.16f, 0.30f, 0.46f);
        var body = new Node3D { Rotation = new Vector3(0, -0.45f, 0) };
        _magpie.AddChild(body);
        Visitor.Box(body, "elster", dark, new Vector3(0.44f, 0.24f, 0.24f), new Vector3(0, 0.30f, 0));
        Visitor.Box(body, "elster_weiss", white, new Vector3(0.30f, 0.15f, 0.26f), new Vector3(0.04f, 0.20f, 0));
        Visitor.Box(body, "elster_blau", blue, new Vector3(0.52f, 0.05f, 0.10f), new Vector3(-0.44f, 0.38f, 0));
        foreach (var side in new[] { -1, 1 })
        {
            Visitor.Box(body, "schwarz", new Color(0.03f, 0.02f, 0.03f), new Vector3(0.03f, 0.14f, 0.03f), new Vector3(0.04f, 0.07f, 0.06f * side));
            var wing = _black[side < 0 ? 0 : 1];
            wing.Position = new Vector3(0, 0.40f, 0.12f * side);
            wing.RotationOrder = EulerOrder.Yxz;
            body.AddChild(wing);
            Visitor.Box(wing, "elster_blau", blue, new Vector3(0.34f, 0.20f, 0.03f), new Vector3(-0.06f, -0.09f, 0.015f * side));
            Visitor.Box(wing, "elster_weiss", white, new Vector3(0.12f, 0.10f, 0.035f), new Vector3(0.09f, -0.05f, 0.018f * side));
        }

        _beak.Position = new Vector3(0.20f, 0.42f, 0);
        body.AddChild(_beak);
        Visitor.Box(_beak, "elster", dark, new Vector3(0.21f, 0.21f, 0.20f), new Vector3(0.05f, 0.05f, 0));
        Visitor.Box(_beak, "eisen", new Color(0.30f, 0.31f, 0.36f), new Vector3(0.16f, 0.05f, 0.05f), new Vector3(0.22f, 0.03f, 0));
        Visitor.Box(_beak, "eulenauge", new Color(1, 0.80f, 0.22f), new Vector3(0.045f, 0.045f, 0.21f), new Vector3(0.09f, 0.08f, 0));
        _loot = Look.Load("haufen");
        _loot.Visible = false;
        AddChild(_loot);
    }

    private void BuildMidge()
    {
        _midge.AddChild(_insect);
        Visitor.Box(_insect, "muecke", new Color(0.24f, 0.16f, 0.20f), new Vector3(0.30f, 0.09f, 0.09f), new Vector3(-0.08f, 0.12f, 0));
        Visitor.Box(_insect, "muecke_rot", new Color(0.78f, 0.16f, 0.16f), new Vector3(0.13f, 0.14f, 0.14f), new Vector3(-0.14f, 0.10f, 0));
        Visitor.Box(_insect, "muecke", new Color(0.24f, 0.16f, 0.20f), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0.12f, 0.14f, 0));
        Visitor.Box(_insect, "eisen", new Color(0.30f, 0.31f, 0.36f), new Vector3(0.20f, 0.02f, 0.02f), new Vector3(0.24f, 0.06f, 0));
        Visitor.Box(_insect, "eulenauge", new Color(1, 0.80f, 0.22f), new Vector3(0.05f, 0.05f, 0.14f), new Vector3(0.14f, 0.17f, 0));
        var gauze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoColor = new Color(0.78f, 0.88f, 1, 0.55f),
        };
        foreach (var side in new[] { -1, 1 })
        {
            var wing = _gauze[side < 0 ? 0 : 1];
            wing.Position = new Vector3(0, 0.18f, 0);
            _midge.AddChild(wing);
            wing.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.26f, 0.14f) }, MaterialOverride = gauze, Position = new Vector3(0.03f * side, -0.14f, 0) });
        }
    }

    private void BuildStar()
    {
        var tail = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.45f, 0.85f, 1, 0.55f),
        };
        _star.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.11f, Height = 0.22f, RadialSegments = 6, Rings = 3 }, MaterialOverride = Look.Star });
        // Der Schweif zeigt dorthin, woher sie kommt.
        var from = StarWay.Normalized();
        _star.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.005f, BottomRadius = 0.09f, Height = 1.7f, RadialSegments = 5, Rings = 0 }, MaterialOverride = tail,
            Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, from)), from * 0.85f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _star.AddChild(new OmniLight3D { LightColor = new Color(0.55f, 0.9f, 1), LightEnergy = 2.2f, OmniRange = 2.5f });
    }

    private void BuildNotes()
    {
        var gold = new Color(1, 0.86f, 0.42f);
        foreach (var i in Enumerable.Range(0, 5))
        {
            var note = new Node3D();
            _notes.AddChild(note);
            Visitor.Box(note, "note", gold, new Vector3(0.20f, 0.15f, 0.05f), Vector3.Zero);
            Visitor.Box(note, "note", gold, new Vector3(0.045f, 0.46f, 0.05f), new Vector3(0.08f, 0.22f, 0));
            Visitor.Box(note, "note", gold, i % 2 == 0 ? new Vector3(0.18f, 0.08f, 0.05f) : new Vector3(0.10f, 0.14f, 0.05f), new Vector3(i % 2 == 0 ? 0.16f : 0.13f, 0.41f, 0));
        }
    }
}
