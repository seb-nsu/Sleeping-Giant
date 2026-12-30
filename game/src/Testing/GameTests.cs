using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bausteine.Testing;
using Godot;

namespace SleepingGiant.Testing;

/// <summary>
/// Trägt die Läufe für tools/pruefen ein. Jeder Lauf spielt sich mit <see cref="TestRun"/> bis zu einer festen Stelle vor und hält die Nacht dort an,
/// damit jede Messung und jedes Bild dasselbe zeigt. Atem, Augen, Maschinen und Teilchen bewegen sich weiter.
/// </summary>
public static class GameTests
{
    /// <summary>Szenen für <c>--fall=</c> mit den Optionen des Prüflaufs.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Cases = new Dictionary<string, string[]>
    {
        ["nacht"] = ["--spaeter-lauf", "--tempo=20"],
        ["traum"] = ["--spaeter-lauf", "--voll", "--tempo=5", "--ansicht=0,10"],
        ["stern"] = ["--spaeter-lauf", "--letzte-nacht", "--tempo=20"],
        ["aufstehen"] = ["--spaeter-lauf", "--tempo=40"],
    };

    /// <summary>Startet den verlangten Lauf. Er hängt an der Wurzel, damit er den Szenenwechsel übersteht.</summary>
    public static bool Start(Node node)
    {
        Spieltest.Register("leistung", () => new Leistungsmessung { Bereit = () => Session.Test!.Held, Eigene = Own(node.GetTree()) });
        Spieltest.Register("stimmung", () => new AtmosphereShots());
        Spieltest.Register("texte", () => new TextsFit());
        return Spieltest.Start(node.GetTree().Root);
    }

    private static List<Leistungsmessung.Effekt> Own(SceneTree tree)
    {
        return
        [
            new("bildpunkte", () => Pixels().Any(p => p.Visible), () => Show(false), () => Show(true)),
            // Wie bildpunkte, nur die 3D-Szene rechnet wieder in voller Auflösung.
            new("grobe-aufloesung", () => tree.Root.Scaling3DScale < 1, () => tree.Root.Scaling3DScale = 1, () => Pixels().First().Fit()),
        ];

        IEnumerable<PixelLayer> Pixels() => tree.GetNodesInGroup(Look.PixelGroup).OfType<PixelLayer>();
        void Show(bool on)
        {
            foreach (var layer in Pixels())
            {
                layer.Visible = on;
            }
        }
    }
}

/// <summary>
/// Vergleichsbilder derselben Stelle: ohne und mit Lichtschein. <c>--spieltest=stimmung --fall=traum --ordner=pfad</c>.
/// Jedes Bild entsteht an derselben Stelle im Atemzug.
/// </summary>
public partial class AtmosphereShots : Spieltest
{
    private const float At = 0.78f;
    private readonly string[] _steps = ["aus", "schein"];
    private double _since;
    private float _before = 1;
    private int _step = -1;

    protected override double TimeoutSeconds => 180;

    protected override void Tick(double delta)
    {
        if (DisplayServer.GetName() == "headless")
        {
            Finish(true, "übersprungen, ohne Fenster gibt es keine Bilder");
            return;
        }

        if (!Session.Test!.Held)
        {
            return;
        }

        if (_step < 0)
        {
            Next();
        }

        _since += delta;
        var breath = Session.Test.HeldBreath;
        var due = _since > 2.5 && _before < At && breath >= At; // So lange braucht eine Atemwolke, bis sie wieder verschwunden ist.
        _before = breath;
        if (!due)
        {
            return;
        }

        var path = Path.Combine(Arg("ordner") ?? ".", $"{Arg("fall")}-{_steps[_step]}.png");
        if (GetViewport().GetTexture().GetImage().SavePng(path) is var error and not Error.Ok)
        {
            Finish(false, $"{path}: {error}");
        }
        else if (_step == _steps.Length - 1)
        {
            Finish(true, $"{_steps.Length} Bilder");
        }
        else
        {
            Next();
        }
    }

    private void Next()
    {
        (_since, _step) = (0, _step + 1);
        Atmosphere.SetGlow(_steps[_step] == "schein");
    }
}

/// <summary>Passt jeder Text in seinen Knopf und ins Bild? Auf Deutsch und Englisch, in allen Szenen mit Oberfläche. Läuft auch ohne Fenster.</summary>
public partial class TextsFit : Spieltest
{
    private readonly List<string> _found = [];
    private readonly Queue<(string Language, string Name, string Scene, Action<TextsFit> Do)> _pages = [];
    private int _frame;
    private bool _started;

    protected override double TimeoutSeconds => 120;

    public override void _Ready()
    {
        foreach (var language in new[] { "de", "en" })
        {
            _pages.Enqueue((language, "Titelmenü", Boot.TitleScene, _ => { }));
            _pages.Enqueue((language, "Einstellungen", Boot.TitleScene, t => t.Settings().Toggle()));
            _pages.Enqueue((language, "Tasten", Boot.TitleScene, t => { t.Settings().Toggle(); t.Settings().ShowKeys(true); }));
            _pages.Enqueue((language, "Herausforderungen", Boot.ChallengeScene, _ => { }));
            _pages.Enqueue((language, "Werkstatt", Boot.WorkshopScene, _ => Session.Test!.ShowsUpgrades = false));
            _pages.Enqueue((language, "Verbesserungen", Boot.WorkshopScene, _ => Session.Test!.ShowsUpgrades = true));
            _pages.Enqueue((language, "Gamepad", Boot.TitleScene, t => { t.Settings().Toggle(); t.Settings().ShowKeys(true); t.Settings().ShowDevice(true); }));
            if (Session.Full)
            {
                _pages.Enqueue((language, "Ruhm", Boot.WorkshopScene, _ => (Session.Test!.ShowsUpgrades, Session.Test.ShowsFame) = (false, true)));
            }

            _pages.Enqueue((language, "Zahlen", Boot.TitleScene, t => ((TitleScene)t.GetTree().CurrentScene).ShowRecords(true)));
            _pages.Enqueue((language, "Nacht", Boot.RunScene, _ => Session.Test!.ShowsFame = false));
            _pages.Enqueue((language, "Pause", Boot.RunScene, t => t.Settings().Toggle()));
        }
    }

    protected override void Tick(double delta)
    {
        if (!_pages.TryPeek(out var page))
        {
            Finish(_found.Count == 0 && TextFit.Checked > 100, $"{TextFit.Checked} Texte geprüft{string.Concat(_found.Select(f => "\n  " + f))}");
            return;
        }

        switch (++_frame)
        {
            case 3 when !_started:
                _started = true;
                GetTree().Paused = false;
                TranslationServer.SetLocale(page.Language);
                GetTree().ChangeSceneToFile(page.Scene);
                break;
            case 8:
                page.Do(this);
                break;
            // Container ordnen sich erst nach ein paar Bildern, dann steht jede Größe fest.
            case 20:
                _found.AddRange(TextFit.Check(GetTree().CurrentScene, GetTree().Root.GetVisibleRect()).Select(f => $"{page.Language} {page.Name}: {f}"));
                // Auch die Tafel der Einstellungen selbst muss ins Bild passen, nicht nur ihre Texte.
                _found.AddRange(GetTree().CurrentScene.GetChildren().OfType<Options>().SelectMany(o => o.FindChildren("*", nameof(PanelContainer), true, false)).OfType<Control>()
                    .Where(p => p.IsVisibleInTree() && !GetTree().Root.GetVisibleRect().Encloses(p.GetGlobalRect())).Select(p => $"{page.Language} {page.Name}: Tafel ragt aus dem Bild, {p.GetGlobalRect()}"));
                (_frame, _started) = (0, false);
                _pages.Dequeue();
                break;
        }
    }

    private Options Settings() => GetTree().CurrentScene.GetChildren().OfType<Options>().Single();
}
