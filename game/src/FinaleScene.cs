using Godot;

namespace SleepingGiant;

/// <summary>
/// Ende der Demo, nach dem Kauf des Kletterseils: Ein Zwerg klettert zu Broms Augen hinauf, dort glitzert es, dann geht ein Auge auf.
/// Eingabe, A oder ein Klick springt zur Abschlusstafel. Danach kann man weiterspielen.
/// </summary>
public partial class FinaleScene : Control
{
    private const float Climbed = 9, Opens = 14, End = 19, OpenTo = 1;

    private readonly GiantView _giant = new() { Kind = "brom" };
    private readonly Scenery _scenery = new();
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, RotationDegrees = new Vector3(-14, 0, 0) };
    private readonly Label _caption = Style.Text("", 26, Style.Ink);
    private readonly SynthAudio _audio = new();
    private Node3D _climber = null!;
    private Vector3 _foot, _top;
    private Control _note = null!, _panel = null!;
    private Button _more = null!;
    private float _time;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, MouseFilter) = (Style.Theme, MouseFilterEnum.Ignore);
        AddChild(_scenery);
        AddChild(_giant);
        AddChild(_audio);
        AddChild(_camera);
        var pixels = Look.Pixels();
        (pixels.Layer, pixels.Visible) = (-1, Options.CoarsePixels);
        AddChild(pixels);
        _giant.OneEye = true;
        BuildRope();
        BuildCrystals();

        _note = Style.Panel("pergament", 16, 16, _caption);
        AddChild(_note);
        _note.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom, LayoutPresetMode.Minsize, 60);
        (_note.GrowHorizontal, _note.GrowVertical) = (GrowDirection.Both, GrowDirection.Begin);
        BuildPanel();
        Music.Play(this, "traum");
        MoveTo(0);
    }

    public override void _Process(double delta)
    {
        MoveTo(_time + (float)delta);
        var awake = _time >= Opens;
        _giant.EyeTarget = awake ? OpenTo : 0;
        _giant.Animate((float)delta, awake ? 30 : 70, _time / 5 % 1, awake);
        _audio.Update(delta, awake ? 30 : 70, _giant.AirFlow, 0, 0, false);
        Session.Test?.FinaleFrame(this, _time, _panel.Visible);
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        var skips = @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || Options.IsToggle(@event)
            || @event.IsActionPressed("ui_accept") || @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.A };
        if (skips && _time < End)
        {
            _time = End;
            GetViewport().SetInputAsHandled();
        }
    }

    private void MoveTo(float time)
    {
        var opensNow = _time < Opens && time >= Opens;
        _time = time;
        var way = Mathf.SmoothStep(0, 1, Mathf.Clamp(_time / Climbed, 0, 1));
        // Er zieht sich ruckweise hoch.
        _climber.Position = _foot.Lerp(_top, Mathf.Clamp(way + (way is > 0 and < 1 ? 0.012f * Mathf.Sin(_time * 7) : 0), 0, 1)) + new Vector3(0, 0, 0.12f);
        _climber.Rotation = new Vector3(0, 0, way < 1 ? 0.18f * Mathf.Sin(_time * 3.5f) : 0);

        var near = Mathf.SmoothStep(0, 1, Mathf.Clamp((_time - Climbed * 0.55f) / 6, 0, 1));
        var middle = (_climber.Position + new Vector3(0.3f, 1.1f, 0)).Lerp(_giant.EyePosition + new Vector3(0, 0.1f, 0), near);
        _camera.Size = Mathf.Lerp(5.4f, 2.7f, near);
        _camera.Position = middle + _camera.Basis.Z * 25;

        var text = _time < Climbed ? "FINALE_CLIMB" : _time < Opens - 0.5f ? "FINALE_CRYSTALS" : "FINALE_EYE";
        _caption.Text = text;
        if (opensNow)
        {
            Music.Play(this, "schwelle");
            _audio.Knuckles();
        }

        if (_time >= End && !_panel.Visible)
        {
            (_panel.Visible, _note.Visible) = (true, false);
            _more.GrabFocus();
        }
    }

    /// <summary>Seil vom Boden durch den Bart bis neben das obere Auge, daran der Zwerg mit seiner Laterne.</summary>
    private void BuildRope()
    {
        _top = _giant.UpperEye + new Vector3(-0.62f, -0.12f, 0.45f);
        _foot = new Vector3(_top.X - 0.35f, 0, _top.Z + 1.1f);
        var way = _top - _foot;
        var rope = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = way.Length(), RadialSegments = 5, Rings = 0 },
            MaterialOverride = Look.Material("seil", new Color(0.80f, 0.68f, 0.46f)),
            Position = _foot + way / 2, Quaternion = new Quaternion(Vector3.Up, way.Normalized()),
        };
        AddChild(rope);
        _climber = Look.Load("hacke");
        _climber.Scale = Vector3.One * 0.62f;
        _climber.AddChild(new OmniLight3D { Position = new Vector3(0, 0.6f, 0.6f), LightColor = new Color(1, 0.75f, 0.4f), LightEnergy = 1.2f, OmniRange = 2.5f });
        AddChild(_climber);
    }

    /// <summary>Kristalle rings um beide Augen.</summary>
    private void BuildCrystals()
    {
        // Seitlich und nach oben von der Mitte zwischen den Augen, vom Blick der Kamera aus.
        foreach (var (x, y, size) in new[]
                 {
                     (-0.85f, 0.70f, 0.24f), (-0.62f, 0.98f, 0.30f), (0.62f, 0.75f, 0.30f), (0.85f, 0.42f, 0.38f), (0.62f, 0.12f, 0.24f),
                     (1.02f, 0.02f, 0.26f), (0.86f, -0.38f, 0.24f), (0.20f, -1.05f, 0.26f),
                 })
        {
            var from = _giant.EyePosition + _camera.Basis.X * x + _camera.Basis.Y * y + _camera.Basis.Z * 6;
            if (_giant.FaceHit(from, -_camera.Basis.Z) is not { } hit)
            {
                continue;
            }

            // Wächst aus der Haut heraus, etwas zur Kamera geneigt.
            var up = (hit.Normal + _camera.Basis.Z * 0.2f + Vector3.Up * 0.4f).Normalized();
            var cluster = Look.Crystals();
            AddChild(cluster);
            cluster.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, up)).Scaled(Vector3.One * size), hit.Place - up * 0.03f);
        }

        AddChild(new OmniLight3D { Position = _giant.EyePosition + new Vector3(0.5f, 0.3f, 1.4f), LightColor = new Color(0.45f, 0.85f, 1), LightEnergy = 0.8f, OmniRange = 2.6f });
    }

    private void BuildPanel()
    {
        var profile = Session.Profile;
        var title = Style.Title(Session.Full ? "FINALE_TITLE_FULL" : "FINALE_TITLE", 44);
        var text = Style.Text(Session.Full ? "FINALE_TEXT_FULL" : "FINALE_TEXT", 20);
        (text.AutowrapMode, text.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(460, 0));
        title.HorizontalAlignment = text.HorizontalAlignment = HorizontalAlignment.Center;
        _more = Style.Button("FINALE_MORE", "gold", () => GetTree().ChangeSceneToFile(Boot.WorkshopScene));
        var page = Style.Row<VBoxContainer>(14, title, text, Line("FINALE_NIGHTS", profile.Runs), Line("RESULT_BEST", (int)profile.Best),
            _more, Style.Button("OPTIONS_TITLE", "", () => GetTree().ChangeSceneToFile(Boot.TitleScene)));
        _panel = Style.Panel("tafel", 24, 30, page);
        AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.Minsize, 56);
        (_panel.GrowHorizontal, _panel.GrowVertical, _panel.Visible) = (GrowDirection.Begin, GrowDirection.Both, false);

        static HBoxContainer Line(string name, int value)
        {
            var label = Style.Text(name, 20);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return Style.Row<HBoxContainer>(12, label, Style.Title(value.ToString(), 24));
        }
    }
}
