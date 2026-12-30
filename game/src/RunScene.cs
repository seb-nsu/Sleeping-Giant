using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore;
using GiantCore.Motion;
using GiantCore.Sleep;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant;

/// <summary>
/// Ein Lauf: nimmt Eingaben an, rechnet den Kern in festen Schritten und reicht Zustand und Ereignisse an die Ansichten.
/// Prüfläufe ohne Spieler: <c>godot --path game -- --bot --tempo=20 --bild=lauf.png --bild-nach=60</c>, siehe <see cref="TestRun"/>.
/// </summary>
public partial class RunScene : Node3D
{
    // Neigung der Kamera und ihr Abstand, dazu die Bildhöhe in Metern: am Anfang, ganz nah und ganz Brom.
    private const float Pitch = -14, Distance = 20, NormalSize = 5.2f, NearSize = 3.6f, FarSize = 10;

    // So lange hält man für den Rückzug, damit ein Versehen nicht die Nacht beendet.
    private const float HoldSeconds = 0.5f, HornSeconds = 1;

    // So weit ist die Welt links und rechts zu sehen.
    private const float WorldLeft = -10.5f, WorldRight = 9.5f;

    private readonly GiantView _giant = new();
    private readonly MineView _mine = new();
    private readonly NightView _night = new();
    private readonly SynthAudio _audio = new();
    private readonly Hud _hud = new();
    private readonly Scenery _scenery = new();
    private readonly PixelLayer _pixels = Look.Pixels();
    private Options _options = null!;
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = NormalSize };
    private readonly List<Command> _commands = [];
    private readonly TestRun? _test = Session.Test;
    private RunEngine _engine = null!;
    private RunState _state = null!;
    private NightRecorder _recorder = null!;
    private double _pending;
    private double _breathBefore;
    private double? _standing;
    private (Vector3 Middle, float Size) _lying;
    private float _viewX = 0.9f;
    private float _viewSize = NormalSize;
    private float _shownX = 0.9f;
    private double _untilPick;
    private float _shake;
    private Vector2 _mouse;
    private string? _tool;
    private int? _cart;
    private IReadOnlyList<Placement> _slid = [];
    private float _held, _hornHeld;
    private Layout? _setUp;
    private double _startled;
    private NightTally _tally = new();

    // Bei Einschlägen hält das Bild einen Augenblick an. Der Kern rechnet weiter.
    private float _freeze, _heldBreath;

    public override void _Ready()
    {
        _engine = Session.Workshop.Prepare(Session.Profile);
        _state = _engine.Start(Session.Challenge?.Seed ?? _test?.Seed ?? (ulong)(Time.GetUnixTimeFromSystem() * 1000), Session.Profile.Runs == 0);

        _recorder = new NightRecorder(_state.Seed);
        BuildWorld();
        AddChild(_giant);
        AddChild(_mine);
        AddChild(_night);
        AddChild(_audio);
        AddChild(_hud);
        _mine.Setup(_giant, _state, _engine.CanBlow(_state));
        _night.Setup(_giant, _mine, _engine.Data.Balance.Night, _state.Unsecured.Keys);
        _mine.BucketArrived += _audio.Coin;
        _audio.Heard += _hud.Caption;
        _hud.EyeCamera.Position = _giant.EyePosition + new Vector3(0, 1.2f, 5);
        _hud.EyeCamera.LookAt(_giant.EyePosition);
        _hud.ToolPressed += Select;
        _hud.RepeatPressed += Repeat;
        _hud.NoteShown += key =>
        {
            // Launen und Gemurmel kommen immer wieder, nur die Einführung merkt sich der Spielstand.
            if (!key.Contains('_'))
            {
                Session.Update(Session.Profile with { Hints = [.. Session.Profile.Hints, key] });
            }
        };
        _hud.ContinuePressed += GoToWorkshop;
        _hud.PausePressed += () => _options.Toggle();
        _hud.PlacePressed += place => _viewX = PlaceCenter(place).X;
        Explain("start");
        if (Session.Giant != Core.GameData.FirstGiant)
        {
            Explain(Session.Giant);
        }

        if (_engine.CanBlow(_state))
        {
            Explain("horn");
        }

        if (Session.Workshop.MoodTonight(Session.Profile) is { } mood)
        {
            _hud.Note($"laune_{mood.Key}");
        }

        if (Session.Workshop.LevelTonight(Session.Profile) is { } level)
        {
            _hud.Say(string.Format(Tr("NOTE_STUFE"), Session.Profile.Level, level.Goal));
            _hud.Goal = level.Goal;
        }
    }

    public override void _Process(double delta)
    {
        // Zeitlupe nur, wenn es eng wird. Der leise Rückzug läuft in normalem Tempo.
        var speed = (_state.Evacuation is null or { Reason: EndReason.Retreat or EndReason.Horn } ? 1 : _engine.Data.Balance.SlowMotion) * (_test?.SpeedFor(_state) ?? 1);
        _pending += delta * speed;
        while (_pending >= SimTime.StepSeconds && _state.Result is null)
        {
            _pending -= SimTime.StepSeconds;
            Tick();
        }

        HoldRetreat((float)delta);
        HoldHorn((float)delta);
        _startled -= delta;
        MovePointer((float)delta);
        MoveCamera((float)delta);
        var digging = DigZone(_mouse) is not null;
        _untilPick -= delta;
        if (digging && _untilPick <= 0)
        {
            _untilPick = 0.35;
            _audio.Pick();
        }

        var unrest = (float)_state.Giant.Unrest;
        var awake = _state.Evacuation is { Reason: EndReason.Woke or EndReason.Horn };
        _giant.EyeTarget = _state.Evacuation is { } evacuation && awake
            ? 1 - Mathf.Clamp((float)SimTime.ToSeconds(evacuation.EndTick - _state.Tick) / (float)SimTime.ToSeconds(evacuation.EndTick - evacuation.StartTick), 0, 1) * 0.8f
            : 0;
        // Hält ein Keil die Hand offen, krümmen sich nur die Finger.
        _giant.CurlTarget = _state.ClosedZone is not null ? 1 : _state.Giant.Hand.ClosedZone is not null ? 0.4f : _state.Giant.Omens.Any(o => o.Kind == OmenKind.HandClose) ? 0.4f : 0;
        var fraction = Math.Min(1, _pending / SimTime.StepSeconds);
        var breath = (_breathBefore + (_state.Giant.Breath - _breathBefore + 1) % 1 * fraction) % 1;
        breath = _test?.Hold(_state, _standing, delta) ?? breath;
        _freeze -= (float)delta;
        var shown = _freeze > 0 ? 0 : (float)delta;
        _heldBreath = _freeze > 0 ? _heldBreath : (float)breath;
        _giant.Animate(shown, unrest, _heldBreath, awake);
        _mine.Show(_state, (float)fraction, shown, _audio.BeatShare, _audio.Pulse, _state.Evacuation is null && (_cart is not null || _tool == "wagen" || (_tool is not null && _engine.Data.Machines.ContainsKey(_tool))));
        _night.Show(_state, shown);
        _scenery.Tint(_state.Result is null ? unrest : 0, _night.Dark, _test?.Held == true ? 0 : shown);
        Music.Play(this, _state.Result is not null ? null : awake ? "schwelle" : Music.LayerAt(SimTime.ToSeconds(_state.Tick) / _engine.Data.Balance.RunSeconds));
        StandUp(delta * (_test?.SpeedFor(_state) ?? 1));
        _audio.Update(delta, unrest, _giant.AirFlow,
            _state.Evacuation is null ? Running("bohrer") : 0, _state.Evacuation is null ? Running("taktbohrer") : 0, _state.Result is not null);
        _audio.Around(delta, _state.Midge is not null, _state.Rains, _state.Giant.Hum.IsHumming && _state.Evacuation is null, Side(_state.Midge?.ZoneKey));
        _scenery.Flicker(_test?.Held == true ? 0.3f : _audio.Pulse, unrest); // Angehalten bleibt das Lampenlicht gleich, sonst lassen sich Bilder nicht vergleichen.
        _hud.ShowFace(_giant.EyesRoll || awake, SideOf("schulter") == 0, (float)delta);
        _hud.Show(_engine, _state, _tool, _cart is not null, Slid().Any());
        var zone = _state is { Result: null, Chamber: null } ? ZoneAt(_mouse) : null;
        _hud.ShowPointer(Pad.Active && _state.Result is null ? _mouse : null);
        _hud.FaceAway = SideOf("kopf") != 0;
        _hud.ShowEdges(Edges());
        _hud.ShowMarks(Options.Marks && _state.Result is null && _state.Chamber is null ? Marks() : []);
        _hud.ShowZone(zone, zone is null ? default : _camera.UnprojectPosition(_mine.ZoneCenter(zone)));

        _shake = Mathf.MoveToward(_shake, 0, (float)delta * 0.6f);
        var t = Time.GetTicksMsec() / 1000f;
        var shake = _shake * Options.Shake;
        (_camera.HOffset, _camera.VOffset) = (Mathf.Sin(t * 53) * shake * 0.18f, Mathf.Sin(t * 67) * shake * 0.25f);
        _test?.AfterFrame(this, _state, _standing, _hud.ResultVisible);
        _test?.HornInputs(this, _state, _state.Chamber is null ? default : _camera.UnprojectPosition(_mine.ZoneCenter(Chamber.Zone)), _hud.ResultVisible);
        _test?.ChallengeDone(_hud.ResultVisible);
        _test?.Clicks(this, _state, z => _camera.UnprojectPosition(_mine.ZoneCenter(z)), m => _camera.UnprojectPosition(_mine.MachinePosition(m)), _hud.EdgeCenter, _mouse,
            () => (_state is { Owl: { } owl } && owl.HootsLeft < _engine.Data.Balance.Night.Owl.Hoots ? _night.OwlPosition
                : _state.Magpie is { } magpie && _state.Tick > magpie.LandsTick ? _night.MagpiePosition : _state.Midge is { } midge && _state.Tick > midge.LandsTick ? _night.MidgePosition : null) is { } guest
                ? _camera.UnprojectPosition(guest) : null);
    }

    /// <summary>Was sonst nur Farbe oder eine kleine Bewegung zeigt, bekommt mit der Einstellung ein eigenes Zeichen. Es sind nur Dinge, die man auch ohne sieht.</summary>
    private IEnumerable<(MarkKind Kind, Vector2 At)> Marks()
    {
        foreach (var vein in _state.Veins.Where(v => _state.IsOpen(v.ZoneKey)))
        {
            yield return (vein.IsCrystal ? MarkKind.Crystal : MarkKind.Gold, _camera.UnprojectPosition(_mine.VeinPosition(vein.ZoneKey, vein.Id)));
        }

        foreach (var zone in _state.Giant.Omens.Where(o => o is { Kind: OmenKind.Twitch, ZoneKey: not null }).Select(o => o.ZoneKey!).Where(_state.IsOpen))
        {
            yield return (MarkKind.Danger, _camera.UnprojectPosition(_mine.ZoneCenter(zone) + Vector3.Up * 0.5f));
        }

        foreach (var guest in new[] { _night.OwlPosition, _night.MagpiePosition, _night.MidgePosition })
        {
            if (guest is { } seat)
            {
                yield return (MarkKind.Guest, _camera.UnprojectPosition(seat));
            }
        }
    }

    private int Running(string key) => _state.Machines.Count(m => m.Key == key && m.On && m.ZoneKey != _state.ClosedZone);

    /// <summary>Taste oder Knopf halten, der Knopf füllt sich dabei. Danach muss man erst loslassen.</summary>
    private void HoldRetreat(float delta)
    {
        var holds = (_state.Evacuation is null || _state.Chamber is { LeaveTick: null }) && (Keys.Holds(Keys.Retreat) || Pad.Holds(Keys.Retreat) || _hud.RetreatHeld);
        var before = _held;
        _held = holds ? Mathf.Min(_held + delta, HoldSeconds) : 0;
        if (_held >= HoldSeconds && before < HoldSeconds)
        {
            _commands.Add(new Retreat(_state.Tick));
        }

        _hud.ShowHeld(_held / HoldSeconds);
    }

    /// <summary>Das Horn beendet die Nacht, deshalb hält man es länger als den Rückzug.</summary>
    private void HoldHorn(float delta)
    {
        var can = _state.Result is null && _engine.CanBlow(_state);
        var before = _hornHeld;
        _hornHeld = can && (Keys.Holds(Keys.Horn) || Pad.Holds(Keys.Horn) || _hud.HornHeld) ? Mathf.Min(_hornHeld + delta, HornSeconds) : 0;
        if (_hornHeld >= HornSeconds && before < HornSeconds)
        {
            _commands.Add(new BlowHorn(_state.Tick));
        }

        _hud.ShowHorn(can, _hornHeld / HornSeconds);
    }

    /// <summary>Einführungstext, jeder nur einmal je Spielstand.</summary>
    private void Explain(string key, bool urgent = false)
    {
        if (Session.Profile.Hints.Contains(key))
        {
            return;
        }

        if (urgent)
        {
            _hud.Urgent(key);
        }
        else
        {
            _hud.Note(key);
        }
    }

    /// <summary>Was beim Umdrehen heruntergerutscht ist und noch im Lager steht.</summary>
    private IEnumerable<Placement> Slid() => _state.Evacuation is not null ? [] :
        _slid.GroupBy(p => p.Machine).SelectMany(g => g.Take(_engine.Remaining(_state, g.Key)));

    /// <summary>Stellt alles auf wie in der letzten Nacht, nach dem Umdrehen das Heruntergerutschte auf die neue Seite. Danach kann man es noch ändern.</summary>
    private void Repeat()
    {
        if (Slid().ToArray() is { Length: > 0 } slid)
        {
            _commands.AddRange(slid.Select(p => new PlaceMachine(_state.Tick, p.Machine, p.Zone)));
            (_slid, _tool, _cart) = ([], null, null);
            return;
        }

        if (Session.Profile.LastNight is { } night && _state is { Machines.Count: 0, Evacuation: null, Result: null })
        {
            _commands.AddRange(night.Repeat(_state));
            (_tool, _cart) = (null, null);
        }
    }

    /// <summary>Alle Bohrer zusammen: Läuft noch einer, gehen alle aus, sonst alle an.</summary>
    private void SwitchDrills()
    {
        var drills = _state.Machines.Where(m => _engine.Data.Machines[m.Key].Switchable).ToArray();
        if (_state.Evacuation is null)
        {
            _commands.AddRange(drills.Select(m => new SetDrill(_state.Tick, m.Id, !drills.Any(d => d.On))));
        }
    }

    /// <summary>Brom ist wach und steht auf, die Kamera weicht vor ihm zurück und senkt sich. Danach kommt die Abrechnung.</summary>
    private void StandUp(double delta)
    {
        if (_standing is not { } before)
        {
            return;
        }

        if (before < 0)
        {
            // Vom Bauch dreht er sich erst zurück, dann steht er auf.
            _standing = _hud.ResultVisible ? 0 : Math.Min(0, before + delta);
            _giant.StandUp((float)before);
            return;
        }

        // Wer klickt, überspringt den Rest.
        var skipped = _hud.ResultVisible && before < GiantRig.End;
        var now = skipped ? GiantRig.End : before + delta;
        _standing = now;
        var t = (float)now;
        _giant.StandUp(t);
        var middle = new Vector3(
            GiantRig.Track(t, (0.2f, _lying.Middle.X), (2.3f, -2.4f), (4.4f, -5.2f), (6.6f, -4.2f), (8.2f, -4.4f), (GiantRig.End, -1.2f)),
            GiantRig.Track(t, (0.2f, _lying.Middle.Y), (2.1f, 5.4f), (3.4f, 5.6f), (4.4f, 5.4f), (6.5f, 8.1f), (8.2f, 8.4f), (GiantRig.End, 8)), 0);
        _camera.Size = GiantRig.Track(t, (0.2f, _lying.Size), (2.1f, 13.6f), (4.4f, 13.4f), (6.5f, 19.2f), (8.2f, 19), (GiantRig.End, 18.4f));
        _camera.RotationDegrees = new Vector3(GiantRig.Track(t, (0.2f, Pitch), (6.6f, -5)), 0, 0);
        _camera.Position = middle + _camera.Basis.Z * Distance;
        foreach (var (at, place, force) in GiantRig.Impacts.Where(i => !skipped && before < i.At && now >= i.At))
        {
            _giant.Dust(place, force);
            _audio.Crash();
            _shake = Mathf.Max(_shake, force);
        }

        if (!skipped && before < GiantRig.Roar && now >= GiantRig.Roar)
        {
            _audio.Roar();
            _shake = 1.6f;
        }

        if (now >= GiantRig.End)
        {
            _hud.ResultVisible = true;
        }
    }

    /// <summary>Brom ist breiter als das Bild: A und D oder der rechte Stick fahren an ihm entlang, das Mausrad zoomt.</summary>
    private void MoveCamera(float delta)
    {
        if (_standing is not null)
        {
            return;
        }

        var turn = (Keys.Holds(Keys.Right) ? 1 : 0) - (Keys.Holds(Keys.Left) ? 1 : 0) + Pad.View().X;
        _viewSize = Mathf.Clamp(_viewSize * (1 + Pad.View().Y * delta), NearSize, FarSize);
        var half = _viewSize * GetViewport().GetVisibleRect().Size.Aspect() / 2;
        _viewX = Mathf.Clamp(_viewX + turn * _viewSize * 1.1f * delta, Mathf.Min(WorldLeft + half, 0), Mathf.Max(WorldRight - half, 0));
        var follow = 1 - Mathf.Exp(-9 * delta);
        _shownX = Mathf.Lerp(_shownX, _viewX, follow);
        _camera.Size = Mathf.Lerp(_camera.Size, _viewSize, follow);
        // Der Boden vor dem Lager bleibt bei jedem Zoom knapp über der Leiste.
        var angle = Mathf.DegToRad(-Pitch);
        var middle = 0.35f * _camera.Size - 1.1f;
        _camera.Position = new Vector3(_shownX, (middle + Distance * Mathf.Sin(angle)) / Mathf.Cos(angle), Distance);
    }

    /// <summary>Wegweiser: je Seite höchstens drei, zuerst dorthin, wo etwas geschieht, dann zum Nächsten. Ist am Kopf eine Zone offen, führt sie auch zum Gesicht.</summary>
    private IEnumerable<(string Place, int Side, bool Alert)> Edges()
    {
        string[] atHead = ["bart", "zopf", "ohr", "augen"];
        var places = _state.Unsecured.Keys.Where(z => z != Chamber.Zone).Append("kopf").Select(place => (Place: place, Alert: Alert(place),
            Side: _state.Result is not null || _state.Chamber is not null || (place != "kopf" && !_state.IsOpen(place)) || (place == "kopf" && _state.Unsecured.Keys.Any(atHead.Contains)) ? 0 : SideOf(place))).ToArray();
        var shown = places.Where(p => p.Side != 0).GroupBy(p => p.Side)
            .SelectMany(side => side.OrderByDescending(p => p.Alert).ThenBy(p => Mathf.Abs(PlaceCenter(p.Place).X - _camera.Position.X)).Take(3)).Select(p => p.Place).ToHashSet();
        return places.Select(p => (p.Place, shown.Contains(p.Place) ? p.Side : 0, p.Alert));
    }

    private Vector3 PlaceCenter(string place) => place == "kopf" ? _giant.EyePosition : _mine.ZoneCenter(place);

    /// <summary>Unter 0, wenn der Ort links außerhalb des Bilds liegt, über 0 rechts, sonst 0.</summary>
    private int SideOf(string place)
    {
        var x = _camera.UnprojectPosition(PlaceCenter(place)).X / GetViewport().GetVisibleRect().Size.X;
        return x < 0.02f ? -1 : x > 0.98f ? 1 : 0;
    }

    private bool Alert(string place) => _state.Veins.Any(v => v.ZoneKey == place) || _state.Owl?.ZoneKey == place || _state.Star?.ZoneKey == place || _state.Magpie?.ZoneKey == place || _state.Midge?.ZoneKey == place
        || _state.Giant.Omens.Any(o => o.Kind == OmenKind.Twitch && o.ZoneKey == place);

    /// <summary>Gamepad: Der Stick bewegt einen Zeiger, über Wagen und Maschinen läuft er langsamer.</summary>
    private void MovePointer(float delta)
    {
        var stick = Pad.Stick();
        if (stick != Vector2.Zero)
        {
            var speed = NearestCart(_mouse) is not null || NearestMachine(_mouse) is not null ? 330 : 760;
            _mouse = (_mouse + stick * speed * delta).Clamp(Vector2.Zero, GetViewport().GetVisibleRect().Size);
        }
    }

    /// <summary>Wer mitten in der Nacht aufhört, hinterlässt trotzdem ein Protokoll.</summary>
    public override void _ExitTree() => _recorder.Write();

    /// <summary>Verliert das Fenster den Fokus, hält das Spiel an.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && _test?.IgnoresFocus != true && _state is { Result: null } && _options is { Visible: false })
        {
            _options.Toggle();
        }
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

        _breathBefore = _state.Giant.Breath;
        _setUp = _state.Chamber is null ? Layout.From(_state) : _setUp;
        var step = _engine.Step(_state, _commands);
        _recorder.Record(_state.Tick, _commands, step.State);
        _commands.Clear();
        _state = step.State;
        foreach (var e in step.Events)
        {
            _tally = _tally.With(e);
            React(e);
        }
    }

    /// <summary>Wo eine Zone im Bild liegt, von -1 (links) bis 1 (rechts). Von dort kommt auch ihr Geräusch.</summary>
    private float Side(string? zone) => zone is null ? 0 : _camera.UnprojectPosition(_mine.ZoneCenter(zone)).X / GetViewport().GetVisibleRect().Size.X * 2 - 1;

    private void React(RunEvent e)
    {
        switch (e)
        {
            case MachinePlaced { Machine.Key: "bohrer" }:
                Explain("bohrer");
                break;
            case GiantDid { Event: PhaseChanged { To: "traum" } } when _state.Evacuation is null:
                Explain("traum");
                break;
            case OwlCame:
                Explain("eule");
                break;
            case OwlHooted hooted:
                _night.Hoot();
                _audio.Hoot(Side(hooted.ZoneKey));
                break;
            case StarFell fell:
                _audio.Star(Side(fell.ZoneKey));
                Explain("stern");
                break;
            case MagpieCame came:
                _audio.Chatter(Side(came.ZoneKey));
                Explain("elster");
                break;
            case MagpieLeft left:
                _audio.Chatter(Side(left.ZoneKey));
                if (left.Dropped > 0)
                {
                    _mine.Sprinkle(left.ZoneKey, _night.MagpiePosition ?? _mine.ZoneCenter(left.ZoneKey), left.Dropped);
                    _audio.Coin();
                }

                break;
            case MidgeCame:
                Explain("muecke");
                break;
            case MidgeLeft { Bit: false }:
                _audio.Swat();
                break;
            case StormCame:
                _audio.Wind();
                Explain("gewitter");
                break;
            case Thundered:
                _audio.Thunder();
                _night.Strike();
                _shake = Mathf.Max(_shake, 0.35f);
                break;
            case GiantDid { Event: HumStarted }:
                Explain("summen");
                break;
            case GiantDid { Event: DreamPulse }:
                _giant.Dream();
                break;
            case SleepTalk talk:
                _audio.Mumble();
                Explain("rede");
                _hud.Note(talk.Restless ? "rede_unruhig" : "rede_ruhig");
                break;
            case GiantDid { Event: OmenStarted { Omen.Kind: OmenKind.Dream } }:
                _audio.Sigh();
                _giant.Gasp();
                break;
            case GiantDid { Event: OmenStarted { Omen: { Kind: OmenKind.HandClose } fist } clenched }:
                _audio.Knuckles();
                _giant.Clench((float)SimTime.ToSeconds(fist.DueTick - clenched.Tick));
                break;
            case GiantDid { Event: OmenStarted { Omen: { Kind: OmenKind.TurnOver } roll } announced }:
                _audio.Sigh();
                _audio.Rumble();
                _giant.Brace((float)SimTime.ToSeconds(roll.DueTick - announced.Tick));
                Explain("umdrehen", true);
                break;
            case Rolled rolled:
                _giant.Turn(rolled.Turned);
                _mine.Slide(rolled.Slid);
                _audio.Crash();
                _shake = 1.1f;
                _slid = [.. rolled.Slid.Select(m => new Placement(m.Key, rolled.OnTop))];
                if (_slid.Count > 0)
                {
                    Explain("umgedreht", true);
                }

                if (_test?.PlaysAlone == true)
                {
                    Repeat();
                }

                break;
            case GiantDid { Event: HandClosed closed }:
                _audio.Grip();
                _giant.Grab(_mine.ZoneCenter(closed.ZoneKey));
                _shake = Mathf.Max(_shake, 0.4f);
                break;
            case GoldDropped dropped:
                _mine.Spill(dropped.ZoneKey, dropped.Amount);
                if (_engine.Data.Balance.Salvage > 0)
                {
                    Explain("sammler");
                }

                break;
            case HeartstoneFound:
                _audio.Heartstone();
                Explain("herzstein");
                break;
            case WedgeBroke:
                _audio.Knuckles();
                Explain("keil");
                break;
            case VeinRevealed revealed:
                _audio.Vein(Side(revealed.Vein.ZoneKey));
                break;
            case GiantDid { Event: OmenStarted { Omen: { ZoneKey: { } zone } omen } start }:
                _audio.Rumble(Side(zone));
                _giant.Tense(zone, (float)SimTime.ToSeconds(omen.DueTick - start.Tick), _mine.ZoneCenter(zone));
                break;
            case GiantDid { Event: Twitch twitch }:
                _giant.Jerk(twitch.ZoneKey, _mine.ZoneCenter(twitch.ZoneKey));
                _audio.Crash(Side(twitch.ZoneKey));
                (_shake, _freeze) = (0.5f, 0.06f);
                break;
            case GiantDid { Event: WakeStarted }:
                _audio.Crash();
                _audio.Birds();
                _giant.Startle();
                _scenery.Alarm();
                (_shake, _freeze) = (1, 0.1f);
                break;
            case ToolUsed used:
                _audio.PlayTool(used.ToolKey);
                break;
            case HornBlown:
                _audio.Horn();
                _audio.Crash();
                _mine.OpenChamber(_state);
                _shake = 1.4f;
                (_viewX, _viewSize, _cart, _slid) = (_mine.ZoneCenter(Chamber.Zone).X, 4.4f, null, []);
                break;
            case Startled when _startled <= 0:
                _startled = 0.5;
                _audio.Rumble();
                _shake = 0.45f;
                _hud.Urgent("aufgeschreckt");
                break;
            case EvacuationStarted { Reason: EndReason.Horn }:
                _tool = null;
                _hud.ClearNotes();
                _hud.Urgent("herzkammer");
                break;
            case EvacuationStarted:
                _tool = null;
                _hud.ClearNotes();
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
        if (Session.Challenge is { } challenge)
        {
            var known = Session.Earned();
            var place = Session.Enter(result, _setUp);
            _hud.ClearNotes();
            _hud.SetPrizes(null, Session.Earned().Except(known));
            _hud.SetResult(result, (int)(challenge.Timed ? 0 : Session.Board.For(challenge).FirstOrDefault()?.Value ?? 0), place == 1, false, place);
            Conclude(result);
            return;
        }

        var record = result.Secured > Session.Profile.Best;
        var (before, reached) = (Session.Earned(), Session.Workshop.Reaches(Session.Profile, result) ? Session.Workshop.LevelTonight(Session.Profile)!.Key : null);
        Session.Update(Session.Workshop.AfterNight(Session.Profile, result, _state.Seed, _tally) with { LastNight = _setUp ?? Session.Profile.LastNight });
        _hud.ClearNotes();
        _hud.SetPrizes(reached, Session.Earned().Except(before));
        var lesson = result.Reason == EndReason.Woke && !Session.Profile.Hints.Contains("erwacht");
        _hud.SetResult(result, (int)Session.Profile.Best, record, lesson);
        if (lesson)
        {
            Session.Update(Session.Profile with { Hints = [.. Session.Profile.Hints, "erwacht"] });
        }

        Conclude(result);
    }

    /// <summary>Zeigt die Abrechnung. Ist er wach, steht er vorher noch auf.</summary>
    private void Conclude(RunResult result)
    {
        if (result.Reason is not (EndReason.Woke or EndReason.Horn))
        {
            _hud.ResultVisible = true;
            return;
        }

        (_standing, _shake) = (-_giant.TurnsBack, 1);
        _lying = (_camera.Position - _camera.Basis.Z * Distance, _camera.Size);
        _mine.Clear(_state);
        _audio.Rumble();
    }

    public override void _Input(InputEvent @event)
    {
        Pad.Observe(@event);
        // Position aus den Ereignissen statt vom Betriebssystem, damit der Klick-Test auch im Fenster stimmt.
        if (@event is InputEventMouse mouse)
        {
            _mouse = mouse.Position;
        }

        if (@event is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Middle))
        {
            _viewX -= motion.Relative.X * _camera.Size / GetViewport().GetVisibleRect().Size.Y;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventJoypadMotion trigger:
                if (Pad.Triggered(trigger) is not 0 and var step && _hud.NextTool(_cart is not null ? "wagen" : _tool, step) is { } next)
                {
                    (_tool, _cart) = (next, null);
                }

                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                Click(click.Position);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
                CancelOrTake(_mouse);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                _viewSize = Mathf.Clamp(_viewSize * (wheel.ButtonIndex == MouseButton.WheelUp ? 0.88f : 1.14f), NearSize, FarSize);
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                Press(key);
                break;
            case InputEventJoypadButton { Pressed: true } button:
                Press(button.ButtonIndex);
                break;
        }
    }

    private void Press(InputEventKey key)
    {
        switch (key.Keycode)
        {
            case Key.Escape when _tool is null && _cart is null:
                _options.Toggle();
                break;
            case Key.Escape:
                (_tool, _cart) = (null, null);
                break;
            case Key.Enter or Key.KpEnter when _state.Result is not null:
                Continue();
                break;
            default:
                Act(Keys.ActionFor(Keys.Place(key)));
                break;
        }
    }

    /// <summary>Rückzug und Kamera fehlen hier, denn dort zählt, wie lange die Taste gehalten wird.</summary>
    private void Act(string? action)
    {
        switch (action)
        {
            case Keys.Drills:
                SwitchDrills();
                break;
            case Keys.Repeat:
                Repeat();
                break;
            case null or Keys.Retreat or Keys.Horn or Keys.Left or Keys.Right:
                break;
            default:
                Select(action);
                break;
        }
    }

    private void Press(JoyButton button)
    {
        switch (button)
        {
            case JoyButton.A when _state.Result is not null:
                Continue();
                break;
            case JoyButton.A:
                Click(_mouse);
                break;
            case JoyButton.B:
                CancelOrTake(_mouse);
                break;
            case JoyButton.Start:
                _options.Toggle();
                break;
            default:
                Act(Keys.PadActionFor(button));
                break;
        }
    }

    /// <summary>Bricht die Auswahl ab. Ist nichts gewählt, nimmt es die Maschine unter dem Zeiger wieder auf.</summary>
    private void CancelOrTake(Vector2 at)
    {
        if (_state.Chamber is not null)
        {
            return; // Dort gibt es nur noch Hacken und Weglaufen.
        }

        if (_tool is null && _cart is null && NearestMachine(at) is { } id)
        {
            _commands.Add(new TakeMachine(_state.Tick, id));
        }

        (_tool, _cart) = (null, null);
    }

    private void Select(string tool)
    {
        if (_state.Chamber is not null)
        {
            return;
        }

        var known = _engine.Data.Tools.TryGetValue(tool, out var definition);
        if (known && definition!.TwitchSeconds == 0)
        {
            _commands.Add(new UseTool(_state.Tick, tool)); // Wirkt sofort, ohne Zone. Nur die Feder braucht eine.
            return;
        }

        _cart = null;
        var usable = tool == "wagen" || (_state.Evacuation is null && (known ? _engine.UsesLeft(_state, tool) : _engine.Remaining(_state, tool)) > 0);
        _tool = _tool == tool || !usable ? null : tool;
    }

    private void Click(Vector2 at)
    {
        if (_state.Result is not null)
        {
            _hud.ResultVisible = true; // Überspringt das Aufstehen.
            return;
        }

        if (_state.Chamber is not null)
        {
            return;
        }

        if (_state.Owl is not null && Hits(_night.OwlPosition))
        {
            _commands.Add(new ShooOwl(_state.Tick));
            return;
        }

        if (_state.Magpie is not null && Hits(_night.MagpiePosition))
        {
            _commands.Add(new ShooMagpie(_state.Tick));
            return;
        }

        if (_state.Midge is not null && Hits(_night.MidgePosition))
        {
            _commands.Add(new ShooMidge(_state.Tick));
            return;
        }

        bool Hits(Vector3? guest) => guest is { } seat && _camera.UnprojectPosition(seat).DistanceTo(at) < 38;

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
        else if (_tool is not null && _engine.Data.Tools.TryGetValue(_tool, out var tool) && (zone is not null || tool.TwitchSeconds == 0))
        {
            _commands.Add(new UseTool(_state.Tick, _tool, tool.TwitchSeconds == 0 ? null : zone));
            _tool = null;
        }
        else if (zone is not null && _tool is not null && _engine.Data.Machines.ContainsKey(_tool))
        {
            _commands.Add(new PlaceMachine(_state.Tick, _tool!, zone!));
            if (_engine.Remaining(_state, _tool!) <= 1)
            {
                _tool = null;
            }
        }
        else if (_tool is null && NearestMachine(at, onlySwitchable: true) is { } id)
        {
            _commands.Add(new SetDrill(_state.Tick, id, !_state.Machines.Single(m => m.Id == id).On));
        }
    }

    /// <summary>Hacken von Hand, solange die Maustaste ohne gewähltes Werkzeug auf einer Zone gehalten wird.</summary>
    private string? DigZone(Vector2 mouse) =>
        _tool is null && _cart is null && (_state.Evacuation is null || _state.Chamber is { LeaveTick: null })
        && (Input.IsMouseButtonPressed(MouseButton.Left) || Pad.Holds(JoyButton.A))
        && ZoneAt(mouse) is { } zone && zone != _state.ClosedZone ? zone : null;

    private string? ZoneAt(Vector2 at)
    {
        // Halbe Breite und Höhe der Zone in Metern, umgerechnet auf den Bildschirm.
        var pixels = GetViewport().GetVisibleRect().Size.Y / _camera.Size;
        Vector2 Size(string zone) => zone switch
        {
            "schulter" => new Vector2(0.85f, 0.95f),
            "hand" => new Vector2(0.85f, 0.55f),
            "bein" => new Vector2(1.5f, 0.75f),
            "zopf" => new Vector2(1.2f, 0.4f),
            "herz" or "bart" or "augen" => new Vector2(0.8f, 0.5f),
            "ohr" => new Vector2(0.75f, 0.6f),
            Chamber.Zone => new Vector2(1.2f, 0.9f),
            _ => new Vector2(1.9f, 1.1f),
        } * pixels;
        return _state.OpenZones
            .Select(z => (Zone: z, Distance: ((at - _camera.UnprojectPosition(_mine.ZoneCenter(z))) / Size(z)).Length()))
            .Where(z => z.Distance < 1)
            .OrderBy(z => z.Distance)
            .Select(z => z.Zone)
            .FirstOrDefault();
    }

    private int? NearestMachine(Vector2 at, bool onlySwitchable = false) => _state.Machines
        .Where(m => !onlySwitchable || _engine.Data.Machines[m.Key].Switchable)
        .Where(m => _mine.Has(m.Id))
        .Select(m => (m.Id, Distance: _camera.UnprojectPosition(_mine.MachinePosition(m.Id)).DistanceTo(at)))
        .Where(m => m.Distance < 20)
        .OrderBy(m => m.Distance)
        .Select(m => (int?)m.Id)
        .FirstOrDefault();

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

    /// <summary>Beim Aufstehen erst zur Abrechnung springen, dann in die Werkstatt.</summary>
    private void Continue()
    {
        if (_hud.ResultVisible)
        {
            GoToWorkshop();
        }

        _hud.ResultVisible = true;
    }

    private void GoToWorkshop()
    {
        if (_state.Result is not null)
        {
            GetTree().ChangeSceneToFile(Session.Challenge is not null ? Boot.ChallengeScene : _state.Result.Won ? Boot.CreditsScene : Boot.WorkshopScene);
        }
    }

    private void BuildWorld()
    {
        _camera.RotationDegrees = new Vector3(Pitch, 0, 0);
        _hud.Visible = _test?.HidesHud != true;
        (_viewX, _viewSize) = _test?.View ?? (_viewX, _viewSize);
        (_shownX, _camera.Size) = (_viewX, _viewSize);
        MoveCamera(0);
        AddChild(_camera);
        AddChild(_scenery);
        AddChild(_pixels);
        _pixels.Visible = Options.CoarsePixels;
        _options = new Options(() => _pixels.Visible = Options.CoarsePixels, "OPTIONS_ABANDON");
        AddChild(_options);
    }
}
