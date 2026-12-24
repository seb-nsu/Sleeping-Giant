using Godot;

namespace SleepingGiant;

/// <summary>
/// Abspann nach der geschafften Flucht: Orm legt sich wieder hin, die Kamera fährt langsam an ihm entlang, und der Text zieht nach oben.
/// Eingabe, A oder ein Klick springt ans Ende. Danach geht es zurück in die Werkstatt.
/// </summary>
public partial class CreditsScene : Control
{
    private const float BreathSeconds = 7, Speed = 46, Pitch = -14;

    // Überschrift und Text je Absatz. Eine leere Überschrift lässt nur den Text stehen.
    private static readonly (string Title, string Text)[] Parts =
    [
        ("", "CREDITS_SLEEPS"), ("CREDITS_GAME", "CREDITS_GAME_TEXT"), ("CREDITS_GIANTS", "CREDITS_GIANTS_TEXT"), ("CREDITS_TOOLS", "CREDITS_TOOLS_TEXT"),
        ("CREDITS_SOUND", "CREDITS_AI"), ("", "CREDITS_THANKS"),
    ];

    private readonly GiantView _giant = new() { Kind = "orm" };
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 7.2f, RotationDegrees = new Vector3(Pitch, 0, 0) };
    private VBoxContainer _roll = null!;
    private Control _panel = null!;
    private Button _more = null!;
    private float _time, _way;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, MouseFilter) = (Style.Theme, MouseFilterEnum.Ignore);
        AddChild(new Scenery());
        AddChild(_giant);
        AddChild(_camera);
        var pixels = Look.Pixels();
        (pixels.Layer, pixels.Visible) = (-1, Options.CoarsePixels);
        AddChild(pixels);
        var shade = new ColorRect { Color = new Color(0.03f, 0.02f, 0.06f, 0.55f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var title = Style.Title(ProjectSettings.GetSetting("application/config/name").AsString(), 76);
        title.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        _roll = Style.Row<VBoxContainer>(10, title);
        foreach (var (head, text) in Parts)
        {
            _roll.AddChild(new Control { CustomMinimumSize = new Vector2(0, 40) });
            if (head.Length > 0)
            {
                Line(Style.Title(head, 30));
            }

            Line(Style.Text(text, 22));
        }

        AddChild(_roll);
        BuildPanel();
        Music.Play(this, "tief");
        Move(0);
    }

    public override void _Process(double delta)
    {
        Move((float)delta);
        _giant.Animate((float)delta, 0, _time / BreathSeconds % 1, false);
        Session.Test?.CreditsFrame(this, _time, _panel.Visible);
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        var skips = @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || Options.IsToggle(@event)
            || @event.IsActionPressed("ui_accept") || @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.A };
        if (skips && !_panel.Visible)
        {
            _way = float.MaxValue;
            GetViewport().SetInputAsHandled();
        }
    }

    private void Line(Label label)
    {
        (label.HorizontalAlignment, label.AutowrapMode, label.CustomMinimumSize) = (HorizontalAlignment.Center, TextServer.AutowrapMode.WordSmart, new Vector2(760, 0));
        _roll.AddChild(label);
    }

    private void Move(float delta)
    {
        _time += delta;
        _way = Mathf.Min(_way + delta * Speed, float.MaxValue);
        var size = GetViewport().GetVisibleRect().Size;
        _roll.Position = new Vector2((size.X - _roll.Size.X) / 2, size.Y * 0.78f - Mathf.Min(_way, 100000));
        // Vom Kopf bis zu den Füßen und wieder zurück.
        _camera.Position = new Vector3(3.2f * Mathf.Cos(_time * 0.05f), 8.6f, 0) + new Vector3(0, 0, 29.7f);
        if (!_panel.Visible && _roll.Position.Y + _roll.Size.Y < size.Y * 0.1f)
        {
            _panel.Visible = true;
            _more.GrabFocus();
        }
    }

    private void BuildPanel()
    {
        var profile = Session.Profile;
        var title = Style.Title("CREDITS_END", 44);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        _more = Style.Button("FINALE_MORE", "gold", () => GetTree().ChangeSceneToFile(Boot.WorkshopScene));
        var again = Style.Text("CREDITS_AGAIN", 20);
        (again.AutowrapMode, again.CustomMinimumSize, again.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(460, 0), HorizontalAlignment.Center);
        _panel = Style.Panel("tafel", 24, 30, Style.Row<VBoxContainer>(14, title, again, Number("FINALE_NIGHTS", profile.Runs.ToString()), Number("RESULT_BEST", ((int)profile.Best).ToString()),
            Number("RESULT_FLIGHT_BEST", ResultPanel.Seconds(profile.Flight)), _more, Style.Button("OPTIONS_TITLE", "", () => GetTree().ChangeSceneToFile(Boot.TitleScene))));
        AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.Minsize);
        (_panel.GrowHorizontal, _panel.GrowVertical, _panel.Visible) = (GrowDirection.Both, GrowDirection.Both, false);

        static HBoxContainer Number(string name, string value)
        {
            var label = Style.Text(name, 20);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return Style.Row<HBoxContainer>(12, label, Style.Title(value, 24));
        }
    }
}
