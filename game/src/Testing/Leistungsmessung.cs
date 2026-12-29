// Baustein aus Two behind the wheel (game/src/Testing/Benchmark.cs), 23.12.2026 vom Spiel gelöst.
// 29.12.2026: Zeit der Grafikkarte und Durchgänge mit einzeln abgeschalteten Effekten.
// Kopie aus der Spiele-Basis vom 29.12.2026, hier ergänzt: Bereit.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;

namespace Bausteine.Testing;

/// <summary>
/// Leistungsmessung der laufenden Szene:
/// <c>--spieltest=leistung [--fall=name] [--csv=datei] [--sekunden=20] [--effekte=alle|ssao,glow,…]</c>.
/// Misst nach einer Anlaufzeit Bildzeit (Mittel und p99), Physikzeit, Zeichenaufrufe, Objekte und Dreiecke, dazu die
/// Zeit der Grafikkarte und die Zeichenvorbereitung auf der CPU, und zählt, was in der Szene steht. Eine Last (viele
/// Gegner, fahrende Kamera) stellt das Spiel über <see cref="Prepare"/> her.
/// Mit <c>--effekte</c> folgt je Effekt, der in der Szene an ist, ein Durchgang ohne ihn (Zeile „fall-ohne-ssao“) und am
/// Ende einer mit allem („fall-ende“). Weicht der letzte vom ersten ab, hat sich Takt oder Szene verändert, und kleine
/// Unterschiede zählen nicht.
/// Mit Fenster und ohne VSync messen; headless stimmen nur Physikzeit und Szenenzahlen, die Grafikspalten bleiben leer.
/// </summary>
public partial class Leistungsmessung : Spieltest
{
    /// <summary>Ein abschaltbarer Effekt: Ist er gerade an? Ausschalten, und danach den alten Stand herstellen.</summary>
    public sealed record Effekt(string Name, System.Func<bool> An, System.Action Aus, System.Action Zurueck);

    /// <summary>Wird einmal vor dem Messen gerufen, mit dem Wert von <c>--fall=</c> (leer, wenn nicht angegeben).</summary>
    public System.Action<string>? Prepare { get; init; }

    /// <summary>Eigene Effekte des Spiels, etwa ein Bildschirm-Shader. Sie laufen bei <c>--effekte</c> mit.</summary>
    public IReadOnlyList<Effekt> Eigene { get; init; } = System.Array.Empty<Effekt>();

    /// <summary>Erst wenn das Spiel true meldet, beginnt der Anlauf. Null heißt sofort.</summary>
    public System.Func<bool>? Bereit { get; init; }

    public double WarmupSeconds { get; init; } = 2;

    /// <summary>Namen für <c>--effekte</c>; „alle“ nimmt jeden, der in der Szene an ist.</summary>
    public static readonly string[] EffektNamen =
    {
        "ssao", "ssil", "ssr", "sdfgi", "glow", "nebel", "volumennebel", "farbkorrektur", "tonwert",
        "schatten", "lichtgroesse", "projektor", "msaa",
    };

    private double Seconds => double.TryParse(Arg("sekunden"), NumberStyles.Float, CultureInfo.InvariantCulture, out double s) ? s : 20;
    private int MaxRuns => Arg("effekte") is null ? 1 : EffektNamen.Length + Eigene.Count + 2;
    protected override double TimeoutSeconds => (WarmupSeconds + Seconds) * MaxRuns * 4 + 60;

    private readonly List<double> _frames = new(), _gpu = new();
    private double _physics, _physicsMax, _draws, _drawsMax, _objects, _primitives, _renderCpu;
    private ulong _start, _last;
    private List<Rid> _viewports = new();
    private readonly Queue<Effekt> _open = new();
    private readonly List<string> _results = new();
    private Effekt? _off;
    private bool _planned, _final;

    public override void _Ready() => Prepare?.Invoke(Arg("fall") ?? "");

    protected override void Tick(double delta)
    {
        if (_start == 0 && Bereit?.Invoke() == false) return;
        ulong now = Time.GetTicksUsec();
        if (_start == 0)
        {
            _start = now;
            MeasureViewports();
        }
        double t = (now - _start) / 1_000_000.0;
        if (t >= WarmupSeconds)
        {
            // Erst jetzt steht die Szene; Unterfenster, die in der Anlaufzeit dazukamen, zählen ab hier mit.
            if (_last == 0) MeasureViewports();
            else _frames.Add((now - _last) / 1000.0);
            _last = now;
            double physics = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
            _physics += physics;
            _physicsMax = System.Math.Max(_physicsMax, physics);
            double draws = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
            _draws += draws;
            _drawsMax = System.Math.Max(_drawsMax, draws);
            _objects += Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
            _primitives += Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
            _gpu.Add(_viewports.Sum(RenderingServer.ViewportGetMeasuredRenderTimeGpu));
            _renderCpu += _viewports.Sum(RenderingServer.ViewportGetMeasuredRenderTimeCpu) + RenderingServer.GetFrameSetupTimeCpu();
        }
        if (t < WarmupSeconds + Seconds) return;
        EndRun();
    }

    /// <summary>Durchgang auswerten und den nächsten beginnen, sonst fertig.</summary>
    private void EndRun()
    {
        if (_frames.Count == 0) { Finish(false, "keine Bilder gemessen"); return; }
        string fall = Arg("fall") ?? "szene";
        if (_off is { } off)
        {
            if (off.An()) { off.Zurueck(); Finish(false, $"das Spiel schaltet „{off.Name}“ während der Messung wieder ein"); return; }
            Report($"{fall}-ohne-{off.Name}");
            off.Zurueck();
            _off = null;
        }
        else Report(_final ? $"{fall}-ende" : fall);

        if (!_planned)
        {
            _planned = true;
            if (Plan() is { } fehler) { Finish(false, fehler); return; }
            if (Arg("effekte") is not null && _open.Count == 0) { Finish(false, "keiner der verlangten Effekte ist in der Szene an"); return; }
        }
        if (_open.TryDequeue(out var next))
        {
            _off = next;
            next.Aus();
        }
        else if (_results.Count > 1 && !_final) _final = true;
        else { Finish(true, string.Join(" | ", _results)); return; }
        Reset();
    }

    private void Reset()
    {
        _frames.Clear();
        _gpu.Clear();
        _physics = _physicsMax = _draws = _drawsMax = _objects = _primitives = _renderCpu = 0;
        _start = _last = 0;
    }

    private void Report(string fall)
    {
        int n = _frames.Count + 1; // die Summen haben ein Bild mehr als die Abstände
        _frames.Sort();
        _gpu.Sort();
        double avg = _frames.Average(), p99 = _frames[(int)(_frames.Count * 0.99)];
        // Ohne Zeichner (headless) oder ohne Zeitstempel im Treiber kommt 0: leer lassen statt eine Null zu melden.
        bool gpu = _gpu[^1] > 0;
        var (nodes, meshes, shadow, multi, bodies, lights) = Count(GetTree().Root);
        var row = new (string Head, string Value)[]
        {
            ("fall", fall), ("bild_ms", N(avg, 2)), ("bild_p99", N(p99, 2)), ("fps", N(1000 / avg, 0)),
            ("physik_ms", N(_physics / n, 3)), ("physik_max", N(_physicsMax, 3)),
            ("zeichenaufrufe", N(_draws / n, 0)), ("zeichenaufrufe_max", N(_drawsMax, 0)),
            ("objekte", N(_objects / n, 0)), ("dreiecke", N(_primitives / n, 0)),
            ("nodes", N(nodes, 0)), ("meshes", N(meshes, 0)), ("schatten", N(shadow, 0)), ("multimeshes", N(multi, 0)),
            ("koerper", N(bodies, 0)), ("lichter", N(lights, 0)),
            ("gpu_ms", gpu ? N(_gpu.Average(), 3) : ""), ("gpu_p99", gpu ? N(_gpu[(int)(_gpu.Count * 0.99)], 3) : ""),
            ("zeichnen_cpu_ms", gpu ? N(_renderCpu / n, 3) : ""),
        };
        if (Arg("csv") is { } csv)
        {
            bool fresh = !File.Exists(csv);
            using var w = new StreamWriter(csv, append: true);
            if (fresh) w.WriteLine(string.Join(";", row.Select(r => r.Head)));
            w.WriteLine(string.Join(";", row.Select(r => r.Value)));
        }
        _results.Add(string.Join(", ", row.Where(r => r.Value.Length > 0).Select(r => $"{r.Head} {r.Value}")));
    }

    /// <summary>
    /// Messung für das Hauptfenster und alle Unterfenster einschalten, die jedes Bild neu gezeichnet werden. Ein
    /// Unterfenster, das nur einmal oder nur bei Bedarf zeichnet, behielte seinen letzten Wert und zählte doppelt.
    /// </summary>
    private void MeasureViewports()
    {
        _viewports = All<Viewport>().Where(DrawsEveryFrame).Select(v => v.GetViewportRid()).ToList();
        foreach (var rid in _viewports) RenderingServer.ViewportSetMeasureRenderTime(rid, true);
    }

    private static bool DrawsEveryFrame(Viewport v) => v is not SubViewport s || s.RenderTargetUpdateMode switch
    {
        SubViewport.UpdateMode.Always => true,
        SubViewport.UpdateMode.WhenVisible or SubViewport.UpdateMode.WhenParentVisible =>
            s.GetParent() is not CanvasItem parent || parent.IsVisibleInTree(),
        _ => false,
    };

    /// <summary>Verlangte Effekte einreihen. Gibt einen Fehlertext zurück, wenn ein Name unbekannt ist.</summary>
    private string? Plan()
    {
        if (Arg("effekte") is not { } wanted) return null;
        var all = BuiltIn().Concat(Eigene).ToList();
        var names = wanted.Split(',', System.StringSplitOptions.TrimEntries | System.StringSplitOptions.RemoveEmptyEntries);
        if (!names.Contains("alle") && names.FirstOrDefault(n => all.All(e => e.Name != n)) is { } unknown)
            return $"Effekt „{unknown}“ unbekannt, es gibt alle, {string.Join(", ", all.Select(e => e.Name))}";
        foreach (var e in all.Where(e => names.Contains("alle") || names.Contains(e.Name)))
        {
            if (e.An()) _open.Enqueue(e);
            else if (names.Contains(e.Name)) GD.Print($"LEISTUNG {e.Name} ist in der Szene aus, übersprungen");
        }
        return null;
    }

    private IEnumerable<Effekt> BuiltIn()
    {
        var envs = All<WorldEnvironment>().Select(w => w.Environment)
            .Concat(All<Camera3D>().Select(c => c.Environment))
            .Concat(All<Viewport>().Select(v => v.World3D?.Environment))
            .Where(e => e is not null).Select(e => e!).Distinct().ToList();
        var lights = All<Light3D>().ToList();
        yield return Switch("ssao", envs, e => e.SsaoEnabled, (e, v) => e.SsaoEnabled = v, false);
        yield return Switch("ssil", envs, e => e.SsilEnabled, (e, v) => e.SsilEnabled = v, false);
        yield return Switch("ssr", envs, e => e.SsrEnabled, (e, v) => e.SsrEnabled = v, false);
        yield return Switch("sdfgi", envs, e => e.SdfgiEnabled, (e, v) => e.SdfgiEnabled = v, false);
        yield return Switch("glow", envs, e => e.GlowEnabled, (e, v) => e.GlowEnabled = v, false);
        yield return Switch("nebel", envs, e => e.FogEnabled, (e, v) => e.FogEnabled = v, false);
        yield return Switch("volumennebel", envs, e => e.VolumetricFogEnabled, (e, v) => e.VolumetricFogEnabled = v, false);
        yield return Switch("farbkorrektur", envs, e => e.AdjustmentEnabled, (e, v) => e.AdjustmentEnabled = v, false);
        yield return Switch("tonwert", envs, e => e.TonemapMode, (e, v) => e.TonemapMode = v, Godot.Environment.ToneMapper.Linear);
        yield return Switch("schatten", lights, l => l.ShadowEnabled, (l, v) => l.ShadowEnabled = v, false);
        yield return Switch("lichtgroesse", lights,
            l => l is DirectionalLight3D ? l.LightAngularDistance : l.LightSize,
            (l, v) => { if (l is DirectionalLight3D) l.LightAngularDistance = v; else l.LightSize = v; }, 0f);
        yield return Switch("projektor", lights, l => l.LightProjector, (l, v) => l.LightProjector = v, null);
        yield return Switch("msaa", All<Viewport>().ToList(), v => v.Msaa3D, (v, m) => v.Msaa3D = m, Viewport.Msaa.Disabled);
    }

    /// <summary>Effekt über einen Wert an mehreren Objekten; <paramref name="off"/> heißt aus. Alte Werte werden gemerkt.</summary>
    private static Effekt Switch<T, TValue>(string name, IReadOnlyList<T> targets, System.Func<T, TValue> get,
        System.Action<T, TValue> set, TValue off) where T : GodotObject
    {
        var old = new List<(T Target, TValue Value)>();
        bool IsOff(T x) => EqualityComparer<TValue>.Default.Equals(get(x), off);
        return new Effekt(name,
            () => targets.Any(x => GodotObject.IsInstanceValid(x) && !IsOff(x)),
            () =>
            {
                old = targets.Where(x => GodotObject.IsInstanceValid(x) && !IsOff(x)).Select(x => (x, get(x))).ToList();
                foreach (var (x, _) in old) set(x, off);
            },
            () => { foreach (var (x, v) in old) if (GodotObject.IsInstanceValid(x)) set(x, v); });
    }

    private IEnumerable<T> All<T>() where T : Node
    {
        var stack = new Stack<Node>();
        stack.Push(GetTree().Root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            if (n is T hit) yield return hit;
            foreach (var c in n.GetChildren()) stack.Push(c);
        }
    }

    private static string N(double v, int digits) => v.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static (int Nodes, int Meshes, int Shadow, int Multi, int Bodies, int Lights) Count(Node root)
    {
        int nodes = 0, meshes = 0, shadow = 0, multi = 0, bodies = 0, lights = 0;
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            nodes++;
            if (n is GeometryInstance3D g && g.IsVisibleInTree() && g is MeshInstance3D or MultiMeshInstance3D)
            {
                if (g is MeshInstance3D) meshes++;
                else multi++;
                if (g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) shadow++;
            }
            else if (n is PhysicsBody3D or PhysicsBody2D) bodies++;
            else if (n is Light3D l && l.IsVisibleInTree() || n is Light2D l2 && l2.IsVisibleInTree()) lights++;
            foreach (var c in n.GetChildren()) stack.Push(c);
        }
        return (nodes, meshes, shadow, multi, bodies, lights);
    }
}
