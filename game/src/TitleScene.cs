using System;
using Godot;

namespace SleepingGiant;

/// <summary>Titelmenü. Dahinter schläft Brom und atmet, die Lampen gehen mit seinem Herzen.</summary>
public partial class TitleScene : Control
{
    private const double BreathSeconds = 7;

    private readonly GiantView _giant = new();
    private readonly Options _options = new();
    private readonly CanvasLayer _pixels = Look.Pixels();
    private Button _first = null!, _new = null!, _settings = null!, _no = null!;
    private Control _menu = null!, _ask = null!;
    private double _time;

    private static bool HasProgress => Session.Profile.Runs > 0;

    public override void _Ready()
    {
        Session.EndChallenge(); // Wer eine Herausforderung abbricht, landet hier.
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, MouseFilter, ProcessMode) = (Style.Theme, MouseFilterEnum.Ignore, ProcessModeEnum.Always); // Brom atmet auch hinter den Einstellungen weiter.
        AddChild(new Scenery());
        AddChild(_giant);
        AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = 7.2f, RotationDegrees = new Vector3(-14, 0, 0), Position = new Vector3(1.6f, 8.6f, 29.7f),
        });
        _pixels.Layer = -1;
        _pixels.Visible = Options.CoarsePixels;
        AddChild(_pixels);

        var title = Style.Title(ProjectSettings.GetSetting("application/config/name").AsString(), 84);
        title.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        AddChild(title);
        title.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.Minsize, 34);
        title.GrowHorizontal = GrowDirection.Both;

        var resume = Style.Button("TITLE_CONTINUE", "gold", () => Go(Boot.WorkshopScene));
        resume.Visible = HasProgress;
        _new = Style.Button("TITLE_NEW", HasProgress ? "" : "gold", () => Ask(HasProgress));
        _settings = Style.Button("SETTINGS", "", _options.Toggle);
        var challenges = Style.Button("CHALLENGES", "", () => Go(Boot.ChallengeScene));
        challenges.Visible = Session.ChallengesOpen;
        _menu = Column(resume, challenges, _new, _settings, Style.Button("OPTIONS_QUIT", "rot", () => Music.Quit(this)));
        _first = HasProgress ? resume : _new;

        var question = Style.Text("TITLE_NEW_ASK", 20);
        (question.AutowrapMode, question.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, HorizontalAlignment.Center);
        _no = Style.Button("TITLE_NEW_NO", "gold", () => Ask(false, cancel: true));
        _ask = Column(question, _no, Style.Button("TITLE_NEW_YES", "rot", StartOver));
        _ask.Visible = false;

        var version = Style.Text(ProjectSettings.GetSetting("application/config/version").AsString() + (Session.Playground ? " Testspiel" : ""), 14, Session.Playground ? Style.Gold : Style.Faded);
        version.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        AddChild(version);
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, 12);

        AddChild(_options);
        _options.VisibilityChanged += () =>
        {
            if (!_options.Visible)
            {
                _pixels.Visible = Options.CoarsePixels;
                _settings.GrabFocus();
            }
        };
        Music.Play(this, "werkstatt");
        _first.GrabFocus();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _giant.Animate((float)delta, 0, (float)(_time / BreathSeconds % 1), false);
        Session.Test?.TitleFrame(this, _options, _settings.GetGlobalRect().GetCenter());
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_ask.Visible && (Options.IsToggle(@event) || @event.IsActionPressed("ui_cancel")))
        {
            Ask(false, cancel: true);
        }
    }

    /// <summary>Ohne Spielstand beginnt das Spiel sofort, sonst fragt es erst nach.</summary>
    private void Ask(bool show, bool cancel = false)
    {
        if (!show && !cancel)
        {
            StartOver();
            return;
        }

        (_ask.Visible, _menu.Visible) = (show, !show);
        (show ? _no : _new).GrabFocus();
    }

    private void StartOver()
    {
        Session.StartOver();
        Go(Boot.RunScene);
    }

    private void Go(string scene) => GetTree().ChangeSceneToFile(scene);

    private PanelContainer Column(params Control[] children)
    {
        var column = Style.Row<VBoxContainer>(12, children);
        column.CustomMinimumSize = new Vector2(340, 0);
        var panel = Style.Panel("tafel_dunkel", 24, 20, column);
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft, LayoutPresetMode.Minsize, 56);
        panel.GrowVertical = GrowDirection.Both;
        return panel;
    }
}
