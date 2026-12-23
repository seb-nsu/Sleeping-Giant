using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore;
using GiantCore.Motion;
using SleepingGiant.Core;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant;

/// <summary>
/// Ein Lauf: nimmt Eingaben an, rechnet den Kern in festen Schritten und reicht Zustand und Ereignisse an die Ansichten.
/// Prüfläufe ohne Spieler: <c>godot --path game -- --bot --tempo=20 --bild=lauf.png --bild-nach=60</c>, siehe <see cref="TestRun"/>.
/// </summary>
public partial class RunScene : Node3D
{
    private const string ProfilePath = "user://profil.cfg";

    private readonly GiantView _giant = new();
    private readonly MineView _mine = new();
    private readonly SynthAudio _audio = new();
    private readonly Hud _hud = new();
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 7.9f };
    private readonly List<Command> _commands = [];
    private readonly ConfigFile _profile = new();
    private readonly TestRun? _test = TestRun.FromCommandLine();
    private RunEngine _engine = null!;
    private RunState _state = null!;
    private double _pending;
    private double _untilPick;
    private float _shake;
    private Vector2 _mouse;
    private string? _tool;
    private int? _cart;

    public override void _Ready()
    {
        _engine = new RunEngine(GameData.Parse(
            Read("giants/brom.json"), Read("machines.json"), Read("balance.json")));
        if (_test is null)
        {
            _profile.Load(ProfilePath); // Fehlt beim ersten Start, dann bleibt das Profil leer.
        }

        var runs = (int)_profile.GetValue("profil", "laeufe", 0);
        _state = _engine.Start(_test?.Seed ?? (ulong)(Time.GetUnixTimeFromSystem() * 1000), runs == 0 && _test is not { FirstRun: false });

        BuildWorld();
        AddChild(_giant);
        AddChild(_mine);
        AddChild(_audio);
        AddChild(_hud);
        _mine.Setup(_giant, _state);
        _hud.EyeCamera.Position = _giant.EyePosition + new Vector3(0, 1.2f, 5);
        _hud.EyeCamera.LookAt(_giant.EyePosition);
        _hud.ToolPressed += Select;
        _hud.RetreatPressed += () => _commands.Add(new Retreat(_state.Tick));
        _hud.AgainPressed += Restart;
    }

    public override void _Process(double delta)
    {
        var speed = (_state.Evacuation is null ? 1 : _engine.Data.Balance.SlowMotion) * (_test?.SpeedFor(_state) ?? 1);
        _pending += delta * speed;
        while (_pending >= SimTime.StepSeconds && _state.Result is null)
        {
            _pending -= SimTime.StepSeconds;
            Tick();
        }

        var digging = DigZone(_mouse) is not null;
        _untilPick -= delta;
        if (digging && _untilPick <= 0)
        {
            _untilPick = 0.35;
            _audio.Pick();
        }

        var unrest = (float)_state.Giant.Unrest;
        var awake = _state.Evacuation is { Reason: EndReason.Woke };
        _giant.EyeTarget = _state.Evacuation is { } evacuation && awake
            ? 1 - Mathf.Clamp((float)SimTime.ToSeconds(evacuation.EndTick - _state.Tick) / (float)_engine.Data.Giant.Wake.StandUpSeconds, 0, 1) * 0.8f
            : 0;
        _giant.Animate((float)delta, unrest, awake);
        _mine.Show(_state, (float)Math.Min(1, _pending / SimTime.StepSeconds), (float)delta);
        _audio.Update(delta, unrest, _giant.AirFlow,
            _state.Evacuation is null ? _state.Machines.Count(m => m is { Key: "bohrer", On: true }) : 0, _state.Result is not null);
        _hud.Show(_engine, _state, _tool, _cart is not null);
        var zone = _state.Result is null ? ZoneAt(_mouse) : null;
        _hud.ShowZone(zone, zone is null ? default : _camera.UnprojectPosition(_mine.ZoneCenter(zone)));

        _shake = Mathf.MoveToward(_shake, 0, (float)delta * 0.6f);
        var t = Time.GetTicksMsec() / 1000f;
        (_camera.HOffset, _camera.VOffset) = (Mathf.Sin(t * 53) * _shake * 0.18f, Mathf.Sin(t * 67) * _shake * 0.25f);
        _test?.AfterFrame(this, _state);
        _test?.Clicks(this, _state, z => _camera.UnprojectPosition(_mine.ZoneCenter(z)), m => _camera.UnprojectPosition(_mine.MachinePosition(m)));
    }

    private void Tick()
    {
        if (DigZone(_mouse) is { } zone)
        {
            _commands.Add(new Dig(_state.Tick, zone));
        }

        if (_test is not null)
        {
            _commands.AddRange(_test.Play(_state));
        }

        var step = _engine.Step(_state, _commands);
        _commands.Clear();
        _state = step.State;
        foreach (var e in step.Events)
        {
            React(e);
        }
    }

    private void React(RunEvent e)
    {
        switch (e)
        {
            case GiantDid { Event: OmenStarted { Omen.Kind: OmenKind.Dream } }:
                _audio.Sigh();
                break;
            case GiantDid { Event: OmenStarted { Omen: { ZoneKey: { } zone } omen } start }:
                _audio.Rumble();
                _giant.Tense(zone, (float)SimTime.ToSeconds(omen.DueTick - start.Tick));
                break;
            case GiantDid { Event: Twitch twitch }:
                _giant.Jerk(twitch.ZoneKey);
                _audio.Crash();
                _shake = 0.5f;
                break;
            case GiantDid { Event: WakeStarted }:
                _audio.Crash();
                _shake = 1;
                break;
            case EvacuationStarted:
                _tool = null;
                break;
            case GoldSecured:
                _audio.Coin();
                break;
            case RunEnded ended:
                Finish(ended.Result);
                break;
        }
    }

    private void Finish(RunResult result)
    {
        var best = Math.Max((int)_profile.GetValue("profil", "bestwert", 0), (int)result.Secured);
        _profile.SetValue("profil", "bestwert", best);
        _profile.SetValue("profil", "laeufe", (int)_profile.GetValue("profil", "laeufe", 0) + 1);
        if (_test is null)
        {
            var error = _profile.Save(ProfilePath);
            if (error != Error.Ok)
            {
                GD.PushError($"Profil nicht gespeichert: {error}");
            }
        }

        _hud.ShowResult(result, best);
    }

    public override void _Input(InputEvent @event)
    {
        // Position aus den Ereignissen statt vom Betriebssystem, damit der Klick-Test auch im Fenster stimmt.
        if (@event is InputEventMouse mouse)
        {
            _mouse = mouse.Position;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                Click(click.Position);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
                (_tool, _cart) = (null, null);
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                Press(key.Keycode);
                break;
        }
    }

    private void Press(Key key)
    {
        switch (key)
        {
            case Key.Key1:
                Select("hacke");
                break;
            case Key.Key2:
                Select("bohrer");
                break;
            case Key.Key3:
                Select("wagen");
                break;
            case Key.Space:
                _commands.Add(new Retreat(_state.Tick));
                break;
            case Key.Escape:
                (_tool, _cart) = (null, null);
                break;
            case Key.Enter or Key.KpEnter when _state.Result is not null:
                Restart();
                break;
        }
    }

    private void Select(string tool)
    {
        _cart = null;
        var usable = tool == "wagen" || (_state.Evacuation is null && _engine.Remaining(_state, tool) > 0);
        _tool = _tool == tool || !usable ? null : tool;
    }

    private void Click(Vector2 at)
    {
        if (_state.Result is not null)
        {
            return;
        }

        var zone = ZoneAt(at);
        if (_tool is null or "wagen" && NearestCart(at) is { } cart)
        {
            (_tool, _cart) = (null, cart);
        }
        else if (zone is not null && (_cart ?? (_tool == "wagen" ? FreeCart(zone) : null)) is { } chosen)
        {
            _commands.Add(new SendCart(_state.Tick, chosen, zone));
            (_tool, _cart) = (null, null);
        }
        else if (zone is not null && _tool is "hacke" or "bohrer")
        {
            _commands.Add(new PlaceMachine(_state.Tick, _tool!, zone!));
            if (_engine.Remaining(_state, _tool!) <= 1)
            {
                _tool = null;
            }
        }
        else if (_tool is null && _state.Machines
                     .Where(m => m.Key == "bohrer" && _camera.UnprojectPosition(_mine.MachinePosition(m.Id)).DistanceTo(at) < 20)
                     .MinBy(m => _camera.UnprojectPosition(_mine.MachinePosition(m.Id)).DistanceTo(at)) is { } drill)
        {
            _commands.Add(new SetDrill(_state.Tick, drill.Id, !drill.On));
        }
    }

    /// <summary>Hacken von Hand, solange die Maustaste ohne gewähltes Werkzeug auf einer Zone gehalten wird.</summary>
    private string? DigZone(Vector2 mouse) =>
        _tool is null && _cart is null && _state.Evacuation is null && Input.IsMouseButtonPressed(MouseButton.Left) ? ZoneAt(mouse) : null;

    private string? ZoneAt(Vector2 at)
    {
        // Halbe Breite und Höhe der Zone in Metern, umgerechnet auf den Bildschirm.
        var pixels = GetViewport().GetVisibleRect().Size.Y / _camera.Size;
        Vector2 Size(string zone) => (zone == "schulter" ? new Vector2(0.85f, 0.95f) : new Vector2(1.9f, 1.1f)) * pixels;
        return _state.Unsecured.Keys
            .Select(z => (Zone: z, Distance: ((at - _camera.UnprojectPosition(_mine.ZoneCenter(z))) / Size(z)).Length()))
            .Where(z => z.Distance < 1)
            .OrderBy(z => z.Distance)
            .Select(z => z.Zone)
            .FirstOrDefault();
    }

    private int? NearestCart(Vector2 at) => _state.Carts
        .Select(c => (c.Id, Distance: _camera.UnprojectPosition(_mine.CartPosition(c.Id)).DistanceTo(at)))
        .Where(c => c.Distance < 24)
        .OrderBy(c => c.Distance)
        .Select(c => (int?)c.Id)
        .FirstOrDefault();

    /// <summary>Wagen für die Taste 3: zuerst einer ohne Auftrag, dann ein wartender, zuletzt einer aus einer anderen Zone.</summary>
    private int FreeCart(string zone) => _state.Carts
        .OrderBy(c => c.ZoneKey is null ? 0 : c.Phase == CartPhase.Parked ? 1 : c.ZoneKey != zone ? 2 : 3)
        .First().Id;

    private void Restart()
    {
        if (_state.Result is not null)
        {
            GetTree().ReloadCurrentScene();
        }
    }

    private void BuildWorld()
    {
        _camera.Position = new Vector3(2.35f, 6.75f, 20);
        _camera.RotationDegrees = new Vector3(-14, 0, 0);
        AddChild(_camera);
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -32, 0), LightColor = new Color(0.86f, 0.88f, 1), LightEnergy = 1.15f, ShadowEnabled = true,
            ShadowBias = 0.12f, ShadowNormalBias = 3,
        });
        AddChild(new OmniLight3D
        {
            Position = new Vector3(-2.7f, 0.9f, 4.8f), LightColor = new Color(1, 0.62f, 0.28f), LightEnergy = 1.6f, OmniRange = 2.6f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.055f, 0.07f, 0.13f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.55f, 0.56f, 0.66f),
                AmbientLightEnergy = 0.55f,
            },
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(60, 26) },
            Position = new Vector3(0, 0, 4),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.13f, 0.19f, 0.12f), Roughness = 1 },
        });
    }

    private static string Read(string file)
    {
        var path = $"res://data/{file}";
        return FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : throw new InvalidOperationException($"{path} fehlt.");
    }
}
