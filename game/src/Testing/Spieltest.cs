// Baustein nach RunScript/TestScripts aus Two behind the wheel und You are not allowed, 23.12.2026 verallgemeinert.
// Kopie aus der Spiele-Basis vom 29.12.2026, unverändert bis auf diese Zeile.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Bausteine.Testing;

/// <summary>
/// Ein Testlauf im echten Spiel, gestartet über die Kommandozeile (<c>-- --spieltest=name</c>). Er steuert das Spiel,
/// prüft das Ergebnis und endet mit der Zeile „SPIELTEST name OK“ oder „SPIELTEST name FEHLER“ und Exit-Code 0 oder 1.
/// <c>tools/spieltests.py</c> startet alle eingetragenen Läufe mit Zeitlimit und sucht diese Zeile.
/// </summary>
public abstract partial class Spieltest : Node
{
    private static readonly SortedDictionary<string, Func<Spieltest>> s_tests = new(StringComparer.Ordinal);
    private double _elapsed;
    private bool _done;

    public string TestName { get; private set; } = "";

    /// <summary>Danach gilt der Lauf als hängen geblieben (Spielzeit in Sekunden).</summary>
    protected virtual double TimeoutSeconds => 90;

    /// <summary>Test eintragen, am besten im ersten Autoload vor <see cref="Start"/>.</summary>
    public static void Register(string name, Func<Spieltest> create) => s_tests[name] = create;

    /// <summary>
    /// Startet den Test aus der Kommandozeile, falls einer verlangt ist. <c>--spieltest-liste</c> gibt die Namen aus.
    /// Gibt true zurück, wenn ein Testlauf läuft (das Spiel kann dann z. B. das Menü überspringen).
    /// </summary>
    public static bool Start(Node parent)
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--spieltest-liste"))
        {
            GD.Print("SPIELTESTS " + string.Join(" ", s_tests.Keys));
            parent.GetTree().Quit(0);
            return true;
        }
        if (Arg("spieltest") is not { } name) return false;
        if (!s_tests.TryGetValue(name, out var create))
        {
            GD.PrintErr($"SPIELTEST {name} FEHLER: unbekannt, es gibt {string.Join(", ", s_tests.Keys)}");
            parent.GetTree().Quit(1);
            return true;
        }
        var test = create();
        test.TestName = name;
        test.Name = "Spieltest";
        test.ProcessMode = ProcessModeEnum.Always;
        parent.CallDeferred(Node.MethodName.AddChild, test);
        return true;
    }

    /// <summary>Wert eines Schalters <c>--name=wert</c> aus der Kommandozeile oder null.</summary>
    public static string? Arg(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))?[(name.Length + 3)..];

    public override void _Process(double delta)
    {
        if (_done) return;
        _elapsed += delta;
        if (_elapsed > TimeoutSeconds) { Finish(false, $"Zeitlimit {TimeoutSeconds:0} s"); return; }
        try { Tick(delta); }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    /// <summary>Jedes Bild: Spiel steuern, prüfen und am Ende <see cref="Finish"/> rufen.</summary>
    protected abstract void Tick(double delta);

    /// <summary>Beendet das Programm mit dem Ergebnis; weitere Aufrufe zählen nicht.</summary>
    protected void Finish(bool ok, string text)
    {
        if (_done) return;
        _done = true;
        string line = $"SPIELTEST {TestName} {(ok ? "OK" : "FEHLER")}: {text}";
        if (ok) GD.Print(line);
        else GD.PrintErr(line);
        SleepingGiant.Music.Quit(this, ok ? 0 : 1); // Hält erst den Ton an, sonst meldet Godot belegte Ressourcen als Fehler.
    }
}

/// <summary>
/// Bild der laufenden Szene für Sichtprüfungen: <c>--spieltest=bild --bild=pfad.png [--bild-nach=45]</c>. Braucht einen
/// echten Renderer (nicht <c>--headless</c>), ohne Bildschirm mit <c>xvfb-run</c>.
/// </summary>
public partial class BildTest : Spieltest
{
    private int _frame;

    protected override void Tick(double delta)
    {
        if (DisplayServer.GetName() == "headless") { Finish(false, "headless zeichnet nichts"); return; }
        if (++_frame < (int.TryParse(Arg("bild-nach"), out int n) ? n : 45)) return;
        string path = Arg("bild") ?? "user://bild.png";
        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(path);
        Finish(error == Error.Ok, $"{path}, {image.GetWidth()}x{image.GetHeight()}, {error}");
    }
}
