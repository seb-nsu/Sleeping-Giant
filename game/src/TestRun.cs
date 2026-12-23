using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>
/// Automatischer Lauf für CI und Bildprüfung. Setzt alles, lässt es laufen und beendet das Spiel nach der Abrechnung.
/// Speichert nichts im Profil. Optionen nach <c>--</c>: --bot, --tempo=20, --startwert=1, --spaeter-lauf,
/// --klick-test (spielt mit echten Tasten- und Mausereignissen, Rückgabe 1 bei einem Fehler),
/// --bild=pfad.png (speichert und beendet), --bild-nach=sekunden, --bild-bei=evakuierung|ende.
/// </summary>
public sealed class TestRun
{
    private readonly string? _picture;
    private readonly string? _pictureAt;
    private readonly double _pictureAfter;
    private readonly double _speed;
    private readonly bool _clicks;
    private int _wait = 3;
    private int _step;
    private long _nextStep;

    private TestRun(string[] args)
    {
        string? Value(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        double Number(string name, double fallback) => Value(name) is { } v ? double.Parse(v, CultureInfo.InvariantCulture) : fallback;
        _speed = Number("tempo", 20);
        _clicks = args.Contains("--klick-test");
        Seed = (ulong)Number("startwert", 1);
        FirstRun = !args.Contains("--spaeter-lauf");
        _picture = Value("bild");
        _pictureAt = Value("bild-bei");
        _pictureAfter = Number("bild-nach", 0);
    }

    /// <summary>Für ein Bild der Evakuierung läuft sie fast in Echtzeit, sonst käme das Auge nicht mit.</summary>
    public double SpeedFor(RunState state) =>
        _clicks ? 1 : _pictureAt == "evakuierung" && state.Evacuation is not null ? 2 : _speed;

    public ulong Seed { get; }

    public bool FirstRun { get; }

    public static TestRun? FromCommandLine()
    {
        var args = OS.GetCmdlineUserArgs();
        return args.Contains("--bot") || args.Contains("--klick-test") ? new TestRun(args) : null;
    }

    public IEnumerable<Command> Play(RunState s) => s.Tick != 0 || _clicks ? [] :
    [
        new PlaceMachine(0, "hacke", "brustkorb"), new PlaceMachine(0, "hacke", "schulter"),
        new PlaceMachine(0, "bohrer", "brustkorb"), new PlaceMachine(0, "bohrer", "brustkorb"),
        new PlaceMachine(0, "bohrer", "schulter"),
        new SendCart(0, 1, "brustkorb"), new SendCart(0, 2, "brustkorb"), new SendCart(0, 3, "schulter"),
    ];

    /// <summary>Bedienung prüfen: jeder Schritt löst ein Eingabeereignis aus, eine halbe Sekunde Spielzeit später
    /// muss es gewirkt haben. Gezählt wird in Spielschritten, damit die Bildrate keine Rolle spielt.</summary>
    public void Clicks(Node scene, RunState state, Func<string, Vector2> zone, Func<int, Vector2> machine)
    {
        if (!_clicks)
        {
            return;
        }

        if (state.Tick < _nextStep)
        {
            return;
        }

        (string Name, Action Do, Func<bool> Worked)[] steps =
        [
            ("Warten", () => { }, () => true),
            ("Taste 2 und Klick setzt Bohrer", () => { Key(Godot.Key.Key2); Mouse(zone("brustkorb"), true); Mouse(zone("brustkorb"), false); },
                () => state.Machines is [{ Key: "bohrer", ZoneKey: "brustkorb" }]),
            ("Rechtsklick bricht ab", () => Mouse(zone("schulter"), true, MouseButton.Right), () => state.Machines.Count == 1),
            ("Halten hackt in der Schulter", () => Mouse(zone("schulter"), true), () => state.Unsecured["schulter"] > 0),
            ("Loslassen", () => Mouse(zone("schulter"), false), () => true),
            ("Klick schaltet Bohrer aus", () => { Mouse(machine(1), true); Mouse(machine(1), false); }, () => !state.Machines[0].On),
            ("Taste 3 und Klick schickt Wagen", () => { Key(Godot.Key.Key3); Mouse(zone("schulter"), true); Mouse(zone("schulter"), false); },
                () => state.Carts.Any(c => c is { RouteZone: "schulter", IsDriving: true })),
            ("Leertaste löst Rückzug aus", () => Key(Godot.Key.Space), () => state.Evacuation is { Reason: EndReason.Retreat }),
        ];
        if (_step > 0 && !steps[_step - 1].Worked())
        {
            GD.PrintErr($"ERROR: Klick-Test: {steps[_step - 1].Name}");
            scene.GetTree().Quit(1);
        }
        else if (_step == steps.Length)
        {
            GD.Print("Klick-Test bestanden");
            scene.GetTree().Quit();
        }
        else
        {
            steps[_step++].Do();
        }

        _nextStep = state.Tick + 5;

        void Key(Key key) => Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });

        void Mouse(Vector2 at, bool pressed, MouseButton button = MouseButton.Left)
        {
            var screen = scene.GetViewport().GetFinalTransform() * at;
            Input.ParseInputEvent(new InputEventMouseMotion { Position = screen, GlobalPosition = screen });
            Input.ParseInputEvent(new InputEventMouseButton { Position = screen, GlobalPosition = screen, ButtonIndex = button, Pressed = pressed });
        }
    }

    public void AfterFrame(Node scene, RunState state)
    {
        var due = _picture is not null && _pictureAt switch
        {
            "evakuierung" => state.Evacuation is { } e && state.Tick > e.EndTick - 40,
            "ende" => state.Result is not null,
            _ => state.Tick >= _pictureAfter * 10,
        };
        // Ein paar Bilder warten, damit die Anzeige zum Zustand passt.
        if (!_clicks && (due || state.Result is not null) && _wait-- <= 0)
        {
            if (_picture is not null)
            {
                scene.GetViewport().GetTexture().GetImage().SavePng(_picture);
            }

            GD.Print($"Prüflauf: Schritt {state.Tick}, gesichert {(int)state.Secured}, Ende {state.Result?.Reason.ToString() ?? "offen"}");
            scene.GetTree().Quit();
        }
    }
}
