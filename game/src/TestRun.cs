using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>
/// Automatischer Lauf für CI und Bildprüfung. Setzt alles, lässt es laufen und beendet das Spiel nach der Abrechnung.
/// Speichert nichts im Profil. Optionen nach <c>--</c>: --bot, --tempo=20, --startwert=1, --spaeter-lauf, --voll, --werkstatt, --titel, --finale (Abschluss der Demo),
/// --finale-test (kauft das Kletterseil, überspringt den Abschluss und kehrt in die Werkstatt zurück),
/// --horn (Orm, der Prüflauf bläst nach fünf Sekunden das Horn und flieht), --horn-test (dasselbe mit echten Eingaben, dann Abspann und Werkstatt), --abspann,
/// --protokoll (schreibt das Protokoll der Nacht und packt es, sonst schreiben Prüfläufe keins),
/// --rueckzug=600 (leiser Rückzug in dieser Sekunde), --letzte-nacht (stellt nichts auf, die letzte Aufstellung ist gemerkt),
/// --laune=vollmond (Laune der Nacht), --demo (Demo statt fertigem Spiel), --klick-test (spielt mit echten Tasten- und Mausereignissen, Rückgabe 1 bei einem Fehler),
/// --bild=pfad.png (speichert und beendet), --bild-nach=sekunden, --bild-bei=verbesserungen (zweite Seite der Werkstatt)|herzkammer|herzkammer-zu|evakuierung|aufstehen|umdrehen|umgedreht|ende|pause|eule|elster|muecke|gewitter|summen|spannung|ruhm (dritte Seite der Werkstatt)|zahlen (Titelmenü)|stern|herzstein|kristallader|tief|traum|schwelle,
/// --bild-atem=0.5 (wartet auf diese Stelle im Atemzug)
/// (bei aufstehen zählt --bild-nach ab dem Aufstehen, --serie=0.5 macht bis dahin alle 0,5 Sekunden ein Bild pfad.png.01.png), --ansicht=x,höhe (Kamera), --ohne-leiste, --gamepad (Beschriftung und Zeiger wie mit Gamepad).
/// </summary>
public sealed class TestRun
{
    private readonly string? _picture;
    private readonly string? _view;
    private readonly string? _pictureAt;
    private readonly string[] _forced = [];
    private readonly double _pictureAfter;
    private readonly double _filmStep;
    private int _film;
    private readonly double _speed;
    private readonly bool _clicks;
    private readonly bool _laterRun;
    private readonly bool _full;
    private readonly bool _pad;
    private readonly bool _lastNight;
    private readonly double _retreatAt;
    private readonly string? _mood;
    private readonly string? _giant;
    private readonly double _breath;
    private static int StepCount => Session.Full ? 23 : 22;
    private readonly bool _finaleTest, _horn, _hornTest;
    private readonly string? _challenge;
    private readonly bool _challengeTest;
    private int _challengeFrame;
    private int _creditsFrame;
    private bool _digs;
    private int _workshopFrame, _titleFrame, _finaleFrame;
    private Vector2 _pointerBefore;
    private float _viewBefore;
    private bool _paused;
    private int _wait = 3;
    private int _step, _since;
    private long _nextStep, _repeatTick, _shooTick;
    private bool _owlWait;

    /// <summary>Szene für die Läufe aus tools/pruefen, siehe <see cref="Testing.GameTests"/>. Sonst null.</summary>
    private readonly string? _case;

    /// <summary>Leistungsmessung: ohne VSync und ohne Bildgrenze.</summary>
    public bool Measures { get; }

    /// <summary>--schein: Der Lichtschein ist von Anfang an eingeschaltet.</summary>
    public bool Glows { get; }

    /// <summary>Die Szene steht an ihrer festen Stelle, die Nacht läuft nicht weiter.</summary>
    public bool Held { get; private set; }

    /// <summary>Textprüfung: Die Werkstatt zeigt die Seite mit den Verbesserungen.</summary>
    public bool ShowsUpgrades { get; set; }

    /// <summary>Dieselbe Werkstatt auf der Seite mit unruhigen Nächten und Erfolgen (--bild-bei=ruhm).</summary>
    public bool ShowsFame { get; set; }

    /// <summary>--grosse-schrift, --zeichen und --untertitel schalten Einstellungen für einen Prüflauf ein, --ohne-musik, --ohne-geraeusche und --ohne-riese für Tonmessungen einzelne Regler ab.</summary>
    public bool Forces(string option) => _forced.Contains(option);

    /// <summary>Stelle im Atemzug, solange die Nacht angehalten ist.</summary>
    public float HeldBreath { get; private set; }

    private TestRun(string[] args)
    {
        string? Value(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        double Number(string name, double fallback) => Value(name) is { } v ? double.Parse(v, CultureInfo.InvariantCulture) : fallback;
        _case = args.Any(a => a.StartsWith("--spieltest=")) ? Value("fall") ?? "nacht" : null;
        Measures = args.Contains("--spieltest=leistung");
        Glows = args.Contains("--schein");
        _speed = Number("tempo", 20);
        _clicks = args.Contains("--klick-test");
        Seed = (ulong)Number("startwert", 1);
        _laterRun = args.Contains("--spaeter-lauf");
        WritesLog = args.Contains("--protokoll");
        _finaleTest = args.Contains("--finale-test");
        StartsInFinale = args.Contains("--finale");
        StartsInCredits = args.Contains("--abspann");
        _challenge = Value("fest");
        _challengeTest = args.Contains("--fest-test");
        StartsInChallenges = _challengeTest || _challenge is not null || args.Contains("--fest-liste");
        _hornTest = args.Contains("--horn-test");
        _horn = _hornTest || args.Contains("--horn");
        StartsInTitle = _clicks || args.Contains("--titel");
        StartsInWorkshop = _finaleTest || args.Contains("--werkstatt");
        _full = args.Contains("--voll");
        _pad = args.Contains("--gamepad");
        _forced = [.. args.Select(a => a.TrimStart('-').Replace('-', '_'))];
        _lastNight = args.Contains("--letzte-nacht");
        _breath = Number("bild-atem", -1);
        _mood = Value("laune");
        _giant = _horn ? "orm" : Value("riese");
        _retreatAt = Number("rueckzug", -1);
        HidesHud = args.Contains("--ohne-leiste");
        _picture = Value("bild");
        _view = Value("ansicht");
        _pictureAt = Value("bild-bei");
        _pictureAfter = Number("bild-nach", 0);
        _filmStep = Number("serie", 0);
    }

    /// <summary>Für ein Bild der Evakuierung läuft sie fast in Echtzeit, sonst käme das Auge nicht mit.</summary>
    public double SpeedFor(RunState state) => Held ? 0 :
        _clicks ? state.Evacuation is null && !(_owlWait && state is { Owl: null, Magpie: null, Midge: null }) ? 1 : 20 : _pictureAt is "evakuierung" or "aufstehen" && state.Evacuation is not null ? state.Result is null ? 2 : 1 : _speed;

    /// <summary>Bildmitte und Bildhöhe in Metern für Fotos, z. B. --ansicht=-5,5.2. Ohne Angabe null.</summary>
    public (float X, float Size)? View => _view?.Split(',') is [var x, var size]
        ? (float.Parse(x, CultureInfo.InvariantCulture), float.Parse(size, CultureInfo.InvariantCulture)) : null;

    /// <summary>--ohne-leiste: keine Anzeigen und Knöpfe, für Aufnahmen.</summary>
    public bool HidesHud { get; }

    public ulong Seed { get; }

    public bool StartsInWorkshop { get; }

    public bool StartsInFinale { get; }

    public bool StartsInCredits { get; }

    /// <summary>--fest-liste zeigt die Herausforderungen, --fest=schlüssel spielt eine davon, --fest-test klickt sich hindurch.</summary>
    public bool StartsInChallenges { get; }

    public bool WritesLog { get; }

    /// <summary>Niemand klickt, der Prüflauf spielt selbst.</summary>
    public bool PlaysAlone => !_clicks && !_hornTest;

    /// <summary>Prüfläufe laufen auch im Hintergrund weiter, nur der Klick-Test prüft einmal die Pause.</summary>
    public bool IgnoresFocus { get; private set; } = true;

    /// <summary>--titel, der Klick-Test beginnt auch dort.</summary>
    public bool StartsInTitle { get; }

    /// <summary>Vergleichsausstattung mit Werkzeugen, mit --voll alles, was es zu kaufen gibt.</summary>
    public Profile Profile(GameData data, Workshop shop)
    {
        var stock = _full || _horn ? data.Balance.Limits : data.Balance.Reference;
        return shop.NewProfile() with
        {
            Gold = _finaleTest ? data.Balance.Finale.Cost : 5000, Hearts = _finaleTest ? data.Balance.Finale.Hearts : 0, Runs = _laterRun ? 5 : 0, Climbed = _full && !_finaleTest && data.Balance.Finale.Zone is not null, Machines = stock.Machines, Carts = stock.Carts, Tools = data.Tools.Keys.ToArray(),
            Zones = _full ? data.Balance.ZoneOffers.Select(z => z.Key).ToArray() : _clicks && Session.Full ? ["herz"] : [],
            LastNight = _lastNight ? new Layout([new Placement("bohrer", "brustkorb")], ["brustkorb"]) : null,
            Hints = _laterRun ? ["start", "bohrer", "traum", "erwacht", "rede"] : [],
            Mood = _mood, Horn = _horn, Won = StartsInChallenges,
            Giants = _giant is not null ? [_giant] : _clicks && Session.Full ? ["ilse"] : null, Giant = _giant ?? GameData.FirstGiant,
        };
    }

    public static TestRun? FromCommandLine()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Any(a => a.StartsWith("--spieltest=")))
        {
            // Unbekannte Szenen meldet der Lauf selbst, hier zählt nur: Prüfläufe schreiben nichts in den Spielstand.
            var name = args.FirstOrDefault(a => a.StartsWith("--fall="))?["--fall=".Length..] ?? "nacht";
            return Testing.GameTests.Cases.TryGetValue(name, out var options) ? new TestRun([.. args, .. options])
                : throw new ArgumentException($"Szene '{name}' gibt es nicht, nur {string.Join(", ", Testing.GameTests.Cases.Keys)}.");
        }

        return args.Contains("--bot") || args.Contains("--klick-test") || args.Contains("--finale-test") || args.Contains("--horn-test") || args.Contains("--fest-test") ? new TestRun(args) : null;
    }

    public IEnumerable<Command> Play(RunState s) => _hornTest ? [] : (_horn || Session.Challenge is { Timed: true }) && s.Tick >= 50 ? Flee(s) : _retreatAt >= 0 && s.Tick == GiantCore.SimTime.ToTicks(_retreatAt) ? [new Retreat(s.Tick)] : s.Tick != 0 || _clicks || _lastNight ? [] :
    [
        .. Session.Profile.Machines.SelectMany(m => Enumerable.Range(0, m.Value).Select(i => new PlaceMachine(0, m.Key, Session.Data.Machines[m.Key] is var kind && kind.Wedge ? "hand" : kind.OnePerZone ? s.OpenZones.ElementAt(i % s.OpenZones.Count()) : ZoneFor(s, i)))),
        .. s.Carts.Select((c, i) => new SendCart(0, c.Id, ZoneFor(s, i))),
    ];

    /// <summary>Horn, dann im Takt hacken und mit etwas Luft fliehen.</summary>
    private static IEnumerable<Command> Flee(RunState s) => s.Chamber is not { } chamber ? s.Evacuation is null ? [new BlowHorn(s.Tick)] : []
        : ShouldFlee(s) ? [new Retreat(s.Tick)] : chamber is { Open: true, LeaveTick: null } ? [new Dig(s.Tick, Chamber.Zone)] : [];

    private static bool ShouldFlee(RunState s) => s is { Chamber.LeaveTick: null, Evacuation: { } e } && e.EndTick - s.Tick < 120;

    /// <summary>Horn mit echten Eingaben: B halten, Maus im Takt halten, Leertaste halten. Danach kommt der Abspann.</summary>
    public void HornInputs(Node scene, RunState state, Vector2 chamber, bool finished)
    {
        if (!_hornTest)
        {
            return;
        }

        Press(Godot.Key.B, state.Chamber is null && state.Tick > 5);
        Press(Godot.Key.Space, ShouldFlee(state));
        var digs = state.Chamber is { Open: true, LeaveTick: null, Left: > 0.4 };
        if (digs != _digs)
        {
            _digs = digs;
            Mouse(scene, chamber, digs);
        }

        if (finished && _since++ == 5)
        {
            if (state.Result is not { Won: true } result || !Session.Profile.Won || Session.Profile.Flight != result.FlightSeconds)
            {
                GD.PrintErr($"ERROR: Horn-Test: nicht geschafft, {state.Result}");
                Music.Quit(scene, 1);
                return;
            }

            Press(Godot.Key.Enter, true);
            Press(Godot.Key.Enter, false);
        }

        void Press(Key key, bool pressed)
        {
            if (Input.IsPhysicalKeyPressed(key) != pressed)
            {
                Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            }
        }
    }

    /// <summary>Herausforderungen: Karte anklicken, starten, nach der Nacht prüfen, ob sie in der Liste steht und der Spielstand unberührt ist.</summary>
    /// <param name="card">Mitte der Karte.</param>
    public void ChallengeFrame(Node scene, Func<string, Vector2> card, Vector2 start)
    {
        if (_case is not null)
        {
            return;
        }

        var key = _challenge ?? "nur_bohrer";
        var plays = _challengeTest || _challenge is not null;
        switch (++_challengeFrame)
        {
            case 10 when plays:
                Mouse(scene, card(key), true);
                Mouse(scene, card(key), false);
                break;
            case 20 when plays:
                Mouse(scene, start, true);
                Mouse(scene, start, false);
                break;
            case 20:
                Photograph(scene);
                Music.Quit(scene);
                break;
            case 40 when plays:
                GD.PrintErr("ERROR: Herausforderung beginnt nicht");
                Music.Quit(scene, 1);
                break;
            // Ab hier nach der Nacht, siehe ChallengeDone.
            case 1010:
                var challenge = Session.Data.Balance.Challenges.First(c => c.Key == key);
                var ok = Session.Board.For(challenge).Count == 1 && Session.Profile is { Runs: 0, Gold: 5000, Best: 0 };
                GD.Print(ok ? $"Herausforderungs-Test bestanden, {Session.Board.For(challenge)[0].Value}, {Session.Board.MedalFor(challenge)}" : "ERROR: Herausforderung steht nicht in der Liste oder hat den Spielstand geändert");
                Photograph(scene);
                Music.Quit(scene, ok ? 0 : 1);
                break;
        }
    }

    /// <summary>Nach der Nacht mit der Eingabetaste zur Bestenliste.</summary>
    public void ChallengeDone(bool finished)
    {
        if (_challengeTest && finished && _since++ == 30)
        {
            _challengeFrame = 1000;
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = false });
        }
    }

    /// <summary>Abspann: im Horn-Test überspringen und weiter in die Werkstatt, sonst ein Foto nach --bild-nach Sekunden.</summary>
    public void CreditsFrame(Node scene, double seconds, bool ended)
    {
        if (_case is not null)
        {
            return;
        }

        _creditsFrame++;
        if (!_hornTest)
        {
            if (seconds >= _pictureAfter || (ended && ++_since > 20))
            {
                Photograph(scene);
                Music.Quit(scene);
            }

            return;
        }

        if (_creditsFrame is 20 or 60)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = false });
        }
        else if (_creditsFrame == 120)
        {
            GD.PrintErr("ERROR: Horn-Test: Der Abspann endet nicht");
            Music.Quit(scene, 1);
        }
    }

    private static string ZoneFor(RunState s, int i) => s.OpenZones.Count() is > 4 and var open ? s.OpenZones.ElementAt(i % open) :
        i % 5 == 4 && s.Unsecured.ContainsKey("bein") ? "bein" : i % 4 == 3 && s.Unsecured.ContainsKey("hand") ? "hand" : i % 4 == 2 ? "schulter" : "brustkorb";

    /// <summary>Titelmenü im Klick-Test: Einstellungen auf und zu, Sprache umschalten, dann neues Spiel. Mit --bild nur ein Foto.</summary>
    /// <param name="settings">Mitte des Knopfs für die Einstellungen.</param>
    public void TitleFrame(Node scene, Options options, Vector2 settings)
    {
        if (_case is not null)
        {
            return;
        }

        switch (++_titleFrame)
        {
            case 10 when _pictureAt == "zahlen":
                ((TitleScene)scene).ShowRecords(true);
                break;
            case 10 when _clicks || _pictureAt is "pause" or "tasten":
                Mouse(scene, settings, true);
                Mouse(scene, settings, false);
                break;
            case 15 when _pictureAt == "tasten":
                options.ShowKeys(true);
                break;
            case 20 when !_clicks:
                Photograph(scene);
                Music.Quit(scene);
                break;
            case 20 when !options.Visible:
                Fail("Titelmenü: Einstellungen gehen nicht auf");
                break;
            // Bohrer auf B, dann der Wagen auf B: Sie tauschen, der Bohrer liegt danach auf der 3. So geht es im Lauf weiter.
            case 20:
                options.ShowKeys(true);
                options.Ask("bohrer");
                Tap(Godot.Key.B);
                break;
            case (>= 22 and < 30) when !_clicks:
                break;
            case 22 when Keys.Of("bohrer") != Godot.Key.B:
                Fail("Tastenbelegung: Bohrer liegt nicht auf B");
                break;
            case 22:
                options.Ask("wagen");
                Tap(Godot.Key.B);
                break;
            case 24 when Keys.Of("wagen") != Godot.Key.B || Keys.Of("bohrer") != Godot.Key.Key3:
                Fail("Tastenbelegung: Wagen und Bohrer tauschen nicht");
                break;
            case 24:
                options.Ask("glocke");
                Tap(Godot.Key.Escape);
                break;
            case 26 when Keys.Of("glocke") != Godot.Key.Q || !options.Visible:
                Fail("Tastenbelegung: Escape bricht die Frage nicht ab");
                break;
            case 26 when !KeysSurviveSaving():
                Fail("Tastenbelegung: wird nicht richtig gespeichert oder geladen");
                break;
            case 26 when !RatesWork():
                Fail("Bildrate: wird nicht umgeschaltet");
                break;
            case 26:
                Tap(Godot.Key.Escape); // Schließt die Tasten, das nächste die Einstellungen.
                Tap(Godot.Key.Escape);
                break;
            case 30 when !_clicks:
                break;
            case 30 when options.Visible:
                Fail("Titelmenü: Escape schließt die Einstellungen nicht");
                break;
            case 30:
                Mouse(scene, settings - new Vector2(0, 70), true);
                Mouse(scene, settings - new Vector2(0, 70), false);
                break;
            case 60 when _clicks:
                Fail("Titelmenü: Neues Spiel startet nicht");
                break;
        }

        static bool KeysSurviveSaving()
        {
            var file = new ConfigFile();
            Keys.Store(file);
            Keys.Reset();
            var reset = Keys.Of("wagen") == Godot.Key.Key3;
            var twice = new ConfigFile();
            twice.SetValue("tasten", "hacke", (long)Godot.Key.Q); // Dort liegt schon die Glocke.
            Keys.Load(twice);
            var refused = Keys.Of("hacke") == Godot.Key.Key1;
            Keys.Load(file);
            return reset && refused && Keys.Of("wagen") == Godot.Key.B && Keys.Of("bohrer") == Godot.Key.Key3;
        }

        bool RatesWork()
        {
            var seen = Enumerable.Range(0, 5).Select(_ =>
            {
                options.NextRate();
                return Engine.MaxFps;
            }).ToArray();
            return seen is [30, 60, 120, 0, 0];
        }

        void Tap(Key key) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });

        void Fail(string problem)
        {
            GD.PrintErr($"ERROR: Klick-Test: {problem}");
            Music.Quit(scene, 1);
        }
    }

    /// <summary>Abschluss: mit --finale-test einmal überspringen und weiterspielen, sonst ein Foto nach --bild-nach Sekunden.</summary>
    public void FinaleFrame(Node scene, double seconds, bool ended)
    {
        if (_case is not null)
        {
            return;
        }

        _finaleFrame++;
        if (!_finaleTest)
        {
            if (seconds >= _pictureAfter)
            {
                Photograph(scene);
                Music.Quit(scene);
            }

            return;
        }

        switch (_finaleFrame)
        {
            case 20 or 60:
                Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = true });
                Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = false });
                break;
            case 50 when !ended:
                GD.PrintErr("ERROR: Finale-Test: Eingabe überspringt den Abschluss nicht");
                Music.Quit(scene, 1);
                break;
            case 120:
                GD.PrintErr("ERROR: Finale-Test: Es geht nicht zurück in die Werkstatt");
                Music.Quit(scene, 1);
                break;
        }
    }

    /// <summary>Werkstatt im Klick-Test: kauft mit einem Klick, startet mit Eingabe. Mit --bild nur ein Foto.</summary>
    public void WorkshopFrame(Node scene, Func<string, Vector2> offer)
    {
        if (_case is not null)
        {
            if (ShowsFame)
            {
                offer("unruhe_1");
            }
            else if (ShowsUpgrades)
            {
                offer("handschuhe"); // Schlägt die Seite auf.
            }

            return;
        }

        if (_hornTest)
        {
            if (++_workshopFrame == 5)
            {
                GD.Print("Horn-Test bestanden");
                Music.Quit(scene);
            }

            return;
        }

        switch (++_workshopFrame)
        {
            case 5 when _pictureAt == "ruhm":
                offer("unruhe_1");
                break;
            case 5 when _clicks || _finaleTest || _pictureAt == "verbesserungen":
                offer(_finaleTest ? "kletterseil" : "handschuhe"); // Schlägt die richtige Seite auf.
                break;
            case 10 when _finaleTest:
                Mouse(scene, offer("kletterseil"), true);
                Mouse(scene, offer("kletterseil"), false);
                break;
            case > 10 when _finaleTest && _finaleFrame > 0:
                var ok = Session.Profile is { Climbed: true, Gold: 0, Hearts: 0 };
                GD.Print(ok ? "Finale-Test bestanden" : "ERROR: Finale-Test: Kletterseil nicht bezahlt");
                Music.Quit(scene, ok ? 0 : 1);
                break;
            case 60 when _finaleTest:
                GD.PrintErr("ERROR: Finale-Test: Das Kletterseil startet den Abschluss nicht");
                Music.Quit(scene, 1);
                break;
            case > 10 when _finaleTest:
                break;
            case 10 when _clicks:
                Mouse(scene, offer("handschuhe"), true);
                Mouse(scene, offer("handschuhe"), false);
                break;
            case 12 when _clicks && Session.Full:
                offer("ilse");
                break;
            case 14 when _clicks && Session.Full:
                Mouse(scene, offer("ilse"), true);
                Mouse(scene, offer("ilse"), false);
                break;
            case 18 when _clicks && Session.Full && Session.Giant != "ilse":
                GD.PrintErr("ERROR: Klick-Test: Klick auf Ilse wechselt nicht zu ihr");
                Music.Quit(scene, 1);
                break;
            case 10:
                Photograph(scene);
                Music.Quit(scene);
                break;
            case 20:
                Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Enter, Pressed = true });
                break;
            case 40:
                GD.PrintErr("ERROR: Klick-Test: Eingabe startet keinen neuen Lauf");
                Music.Quit(scene, 1);
                break;
        }
    }

    private void Photograph(Node scene)
    {
        if (_picture is not null)
        {
            scene.GetViewport().GetTexture().GetImage().SavePng(_picture);
        }
    }

    private static void Mouse(Node scene, Vector2 at, bool pressed, MouseButton button = MouseButton.Left)
    {
        var screen = scene.GetViewport().GetFinalTransform() * at;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = screen, GlobalPosition = screen });
        Input.ParseInputEvent(new InputEventMouseButton { Position = screen, GlobalPosition = screen, ButtonIndex = button, Pressed = pressed });
    }

    /// <summary>Bedienung prüfen: jeder Schritt löst ein Eingabeereignis aus, eine halbe Sekunde Spielzeit später
    /// muss es gewirkt haben. Gezählt wird in Spielschritten, damit die Bildrate keine Rolle spielt.</summary>
    public void Clicks(Node scene, RunState state, Func<string, Vector2> zone, Func<int, Vector2> machine, Func<string, Vector2> edge, Vector2 pointer, Func<Vector2?> owl)
    {
        if (!_clicks)
        {
            return;
        }

        if (_workshopFrame > 0)
        {
            // Zweiter Lauf, also hat die Werkstatt funktioniert, wenn auch der Kauf stimmt. T stellt den Bohrer wieder auf.
            if (_repeatTick == 0)
            {
                _repeatTick = state.Tick + 5;
                Hold(Godot.Key.Space, false);
                Key(Godot.Key.T);
            }
            else if (state.Tick >= _repeatTick)
            {
                var bought = Session.Profile is { Runs: 1 } p && p.Upgrades.Contains("handschuhe");
                var repeated = state.Machines is [{ Key: "bohrer", ZoneKey: "brustkorb", On: true }];
                _repeatTick = long.MaxValue;
                _owlWait = true; // Im Schnelllauf bis zum ersten Gast (Eule, Elster oder Mücke), den ein Klick verscheuchen muss.
                if (!bought || !repeated)
                {
                    End(!bought ? "Kauf in der Werkstatt" : "T wiederholt die letzte Nacht nicht");
                }
            }
            else if (_owlWait && _shooTick == 0 && owl() is { } perch)
            {
                _shooTick = state.Tick + 5;
                Mouse(scene, perch, true);
                Mouse(scene, perch, false);
            }
            else if (_owlWait && _shooTick > 0 && state.Tick >= _shooTick)
            {
                End(owl() is null ? null : "Klick verscheucht den Gast nicht");
            }
            else if (_owlWait && state.Evacuation is not null)
            {
                End("kein Gast in der ganzen Nacht");
            }

            return;
        }

        if (state.Tick < _nextStep || (_step >= StepCount && state.Result is null))
        {
            return;
        }

        (string Name, Action Do, Func<bool> Worked)[] steps =
        [
            ("Warten", () => { }, () => true),
            ("Neue Taste 3 und Klick setzt Bohrer", () => { Key(Godot.Key.Key3); Mouse(scene, zone("brustkorb"), true); Mouse(scene, zone("brustkorb"), false); },
                () => state.Machines is [{ Key: "bohrer", ZoneKey: "brustkorb" }]),
            ("Rechtsklick bricht ab", () => Mouse(scene, zone("schulter"), true, MouseButton.Right), () => state.Machines.Count == 1),
            ("Halten hackt in der Schulter", () => Mouse(scene, zone("schulter"), true), () => state.Unsecured["schulter"] > 0),
            ("Loslassen", () => Mouse(scene, zone("schulter"), false), () => true),
            ("Klick schaltet Bohrer aus", () => { Mouse(scene, machine(1), true); Mouse(scene, machine(1), false); }, () => !state.Machines[0].On),
            ("Neue Taste B und Klick schickt Wagen", () => { Key(Godot.Key.B); Mouse(scene, zone("schulter"), true); Mouse(scene, zone("schulter"), false); },
                () => state.Carts.Any(c => c is { RouteZone: "schulter", IsDriving: true })),
            ("Rechtsklick nimmt den Bohrer auf", () => Mouse(scene, machine(1), true, MouseButton.Right), () => state.Machines.Count == 0),
            ("Gamepad: Steuerkreuz und A setzen den Bohrer", () => { Button(JoyButton.DpadUp); Button(JoyButton.A); }, () => state.Machines is [{ Id: 2, Key: "bohrer" }]),
            ("Gamepad: Stick bewegt den Zeiger", () => { _pointerBefore = pointer; Stick(1); }, () => pointer.X > _pointerBefore.X + 20),
            ("Stick loslassen", () => Stick(0), () => true),
            ("Taste D fährt an Brom entlang", () => { _viewBefore = zone("brustkorb").X; Hold(Godot.Key.D, true); }, () => zone("brustkorb").X < _viewBefore - 100),
            ("Mausrad zoomt heran", () => { _viewBefore = Width(); Mouse(scene, zone("brustkorb"), true, MouseButton.WheelUp); }, () => Width() > _viewBefore * 1.05f),
            ("Taste D loslassen", () => Hold(Godot.Key.D, false), () => true),
            ("Knopf am Bildrand fährt zum Brustkorb", () => { _viewBefore = edge("brustkorb").X; Mouse(scene, edge("brustkorb"), true); Mouse(scene, edge("brustkorb"), false); },
                () => _viewBefore > 0 && zone("brustkorb").X > 300),
            ("Q läutet die Glocke", () => Key(Godot.Key.Q), () => state.ToolsUsed.GetValueOrDefault("glocke") == 1),
            ("Escape bricht die Auswahl ab", () => Key(Godot.Key.Escape), () => !scene.GetTree().Paused),
            .. Session.Full
                ? new (string, Action, Func<bool>)[] { ("G und Klick kitzeln ihn auf dem Brett über dem Herzen", () => { Key(Godot.Key.G); Mouse(scene, zone("herz"), true); Mouse(scene, zone("herz"), false); }, () => state.ToolsUsed.GetValueOrDefault("feder") == 1 && state.Giant.Omens.Any(o => o.ZoneKey == "herz")) }
                : [],
            ("Escape hält an, schließt die Lizenzen und setzt fort", Pause, () => _paused && !scene.GetTree().Paused),
            ("Ohne Fokus hält das Spiel an", LoseFocus, () => _paused && !scene.GetTree().Paused),
            ("R schaltet alle Bohrer aus", () => Key(Godot.Key.R), () => state.Machines.All(m => !m.On)),
            ("Leertaste antippen zieht nicht zurück", () => { Key(Godot.Key.Space); Hold(Godot.Key.Space, false); }, () => state.Evacuation is null),
            ("Leertaste halten löst Rückzug aus", () => Hold(Godot.Key.Space, true), () => state.Evacuation is { Reason: EndReason.Retreat }),
        ];
        if (_step > 0 && !steps[_step - 1].Worked())
        {
            GD.PrintErr($"ERROR: Klick-Test: {steps[_step - 1].Name}");
            Music.Quit(scene, 1);
        }
        else if (_step == steps.Length)
        {
            Key(Godot.Key.Enter); // Zur Werkstatt, dort geht es in WorkshopFrame weiter.
            _nextStep = long.MaxValue;
            return;
        }
        else
        {
            steps[_step++].Do();
        }

        _nextStep = state.Tick + 5;

        void End(string? problem)
        {
            _owlWait = false;
            _shooTick = long.MaxValue;
            GD.Print(problem is null ? "Klick-Test bestanden" : $"ERROR: Klick-Test: {problem}");
            Music.Quit(scene, problem is null ? 0 : 1);
        }

        // Während der Pause zählen keine Spielschritte, deshalb kommt das zweite Escape über einen Zeitgeber.
        void Pause()
        {
            Key(Godot.Key.Escape);
            scene.GetTree().CreateTimer(0.3).Timeout += () =>
            {
                _paused = scene.GetTree().Paused;
                if (_paused)
                {
                    if (_pictureAt == "pause")
                    {
                        Photograph(scene);
                        Music.Quit(scene);
                        return;
                    }

                    scene.GetChildren().OfType<Options>().Single().ShowCredits(true);
                    scene.GetTree().CreateTimer(0.5).Timeout += () =>
                    {
                        Photograph(scene);
                        Key(Godot.Key.Escape); // Schließt die Lizenzen, das nächste die Pause.
                        Key(Godot.Key.Escape);
                    };
                }
            };
        }

        void LoseFocus()
        {
            (_paused, IgnoresFocus) = (false, false);
            scene.Notification((int)Node.NotificationApplicationFocusOut);
            IgnoresFocus = true;
            _paused = scene.GetTree().Paused;
            scene.GetTree().CreateTimer(0.3).Timeout += () =>
            {
                if (_paused)
                {
                    Key(Godot.Key.Escape);
                }
            };
        }

        void Button(JoyButton button)
        {
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = true });
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = false });
        }

        float Width() => zone("schulter").X - zone("brustkorb").X;

        void Hold(Key key, bool pressed) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });

        void Stick(float x) => Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = x });

        void Key(Key key) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
    }

    /// <summary>Hält die Nacht an, sobald die Szene ihre feste Stelle erreicht hat. Danach atmet er hier gleichmäßig weiter.</summary>
    /// <returns>Stelle im Atemzug, null solange die Nacht läuft.</returns>
    public double? Hold(RunState state, double? standing, double delta)
    {
        if (_case is null)
        {
            return null;
        }

        Held |= _case switch
        {
            "nacht" => state.Tick >= 800,
            "traum" => state.Giant.Unrest >= 75 && state.Evacuation is null && state.Crystals.Values.Sum() > 1,
            "stern" => state.Star is { } star && state.Tick > star.DueTick - 14,
            _ => standing >= 7,
        };
        HeldBreath = (HeldBreath + (float)delta / 4) % 1;
        return Held ? HeldBreath : null;
    }

    private bool Inhales(RunState state) => _breath < 0 || Math.Abs(state.Giant.Breath - _breath) < 0.07;

    /// <param name="standing">Sekunden seit dem Aufstehen, null solange er liegt.</param>
    /// <param name="finished">Die Abrechnung ist zu sehen.</param>
    public void AfterFrame(Node scene, RunState state, double? standing, bool finished)
    {
        var due = _picture is not null && _pictureAt switch
        {
            "evakuierung" => state.Evacuation is { } e && state.Tick > e.EndTick - 40,
            "aufstehen" => standing >= _pictureAfter,
            "ende" => finished,
            "umdrehen" => state.Giant.Omens.Any(o => o.Kind == GiantCore.Motion.OmenKind.TurnOver && o.DueTick - state.Tick < 8) || state.Giant.Turn.Turned,
            "herzkammer" => state.Chamber is { Open: true, Carried: > 2000 },
            "herzkammer-zu" => state.Chamber is { Open: false, Carried: > 2000, Left: < 1.5 },
            "umgedreht" => state.Giant.Turn.Turned && ++_since > _pictureAfter * 60,
            "tief" => state.Giant.Unrest < 40 && state.Tick > 30 && Inhales(state),
            "traum" => state.Giant.Unrest is >= 66 and < 85 && Inhales(state) && ++_since > _pictureAfter * 60,
            "schwelle" => state.Giant.Unrest >= 85 && Inhales(state) && ++_since > _pictureAfter * 60,
            "eule" => state.Owl is { } o && o.HootsLeft < Session.Data.Balance.Night.Owl.Hoots,
            "elster" => state.Magpie is { } m && state.Tick > m.LandsTick + 40,
            "muecke" => state.Midge is { } bug && state.Tick > bug.LandsTick + 20,
            "gewitter" => state.Rains && state.Tick > state.Storm!.ThunderTick + 150,
            "summen" => state.Giant.Hum.IsHumming && ++_since > 90,
            "spannung" => state.Giant.Omens.Any(o => o.Kind == GiantCore.Motion.OmenKind.Twitch && o.DueTick - state.Tick is < 14 and > 6),
            "herzstein" => state.Hearts.Values.Any(h => h > 0),
            "stern" => state.Star is { } s && state.Tick > s.DueTick - 14,
            "kristallader" => state.Veins.Any(v => v.IsCrystal && v.EndTick - state.Tick < 270),
            _ => state.Tick >= _pictureAfter * 10,
        };
        if (_filmStep > 0 && standing >= _film * _filmStep)
        {
            scene.GetViewport().GetTexture().GetImage().SavePng($"{_picture}.{_film++:00}.png");
        }

        if (_pad && !Pad.Active)
        {
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true });
        }

        // Ein paar Bilder warten, damit die Anzeige zum Zustand passt.
        if (!_clicks && !_hornTest && !_challengeTest && (due || finished) && _wait-- == 0)
        {
            if (_pictureAt == "pause")
            {
                // Die Pause hält den Lauf an, deshalb kommt das Foto über einen Zeitgeber.
                scene.GetChildren().OfType<Options>().Single().Toggle();
                scene.GetTree().CreateTimer(0.3).Timeout += () =>
                {
                    Photograph(scene);
                    Music.Quit(scene);
                };
                return;
            }

            Photograph(scene);
            GD.Print($"Prüflauf: Schritt {state.Tick}, gesichert {(int)state.Secured}, Ende {state.Result?.Reason.ToString() ?? "offen"}, nächste Laune {Session.Profile.Mood ?? "keine"}");
            var moodMissing = Session.Challenge is null && state.Result is not null && Session.Profile is { Runs: >= 2, Mood: null };
            if (moodMissing)
            {
                GD.PrintErr("ERROR: Prüflauf: Nach der Nacht wurde keine Laune gewürfelt");
            }

            Music.Quit(scene, moodMissing ? 1 : 0);
        }
    }
}
