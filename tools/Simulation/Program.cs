// Simuliert den Schlaf eines Riesen bei gleichbleibendem Lärm und schreibt CSV-Dateien (Trennzeichen ;, Punkt als Komma):
//   verlauf.csv     Unruhe und Phase, ein Wert pro Sekunde
//   ereignisse.csv  jedes Ereignis
//   laeufe.csv      eine Zeile je Lauf
// Aufruf aus der Projekt-Wurzel:
//   dotnet run -c Release --project tools/Simulation -- [--riese=game/data/giants/brom.json] [--laeufe=300]
//                                                      [--sekunden=480] [--laerm=0,1,3,5] [--out=build/sim-out]
using GiantCore;
using GiantCore.Motion;
using GiantCore.Sleep;

string Option(string name, string fallback) =>
    args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? fallback;

var known = new[] { "riese", "laeufe", "sekunden", "laerm", "out" };
if (args.FirstOrDefault(a => !known.Any(k => a.StartsWith($"--{k}="))) is { } unknown)
{
    Console.Error.WriteLine($"Unbekannte Option: {unknown}");
    return 2;
}

var def = GiantDefinition.Parse(File.ReadAllText(Option("riese", "game/data/giants/brom.json")));
var runs = int.Parse(Option("laeufe", "300"));
var ticks = SimTime.ToTicks(double.Parse(Option("sekunden", "480")));
var noises = Option("laerm", "0,1,3,5").Split(',').Select(double.Parse).ToArray();
var folder = Directory.CreateDirectory(Option("out", "build/sim-out")).FullName;

using var trace = new StreamWriter(Path.Combine(folder, "verlauf.csv"));
using var log = new StreamWriter(Path.Combine(folder, "ereignisse.csv"));
using var summary = new StreamWriter(Path.Combine(folder, "laeufe.csv"));
trace.WriteLine("laerm;lauf;sekunde;unruhe;phase");
log.WriteLine("laerm;lauf;sekunde;ereignis;einzelheit");
summary.WriteLine("laerm;lauf;mittel;maximum;traumstoesse;zucken;aufgewacht_nach");

Console.WriteLine($"{def.Key}: {runs} Läufe von {SimTime.ToSeconds(ticks)} s je Lärmwert");
Console.WriteLine("| Lärm/s | Unruhe Mittel | Maximum | " + string.Join(" | ", def.Phases.Select(p => p.Key))
    + " | Traumstöße | Zucken | Erwachen | im Mittel nach |");
Console.WriteLine("|" + string.Concat(Enumerable.Repeat("---:|", 7 + def.Phases.Count)));

foreach (var noise in noises)
{
    var phaseTicks = def.Phases.ToDictionary(p => p.Key, _ => 0L);
    var wakes = new List<double>();
    double sum = 0, highest = 0;
    long asleep = 0;
    int pulses = 0, twitches = 0;

    for (var run = 0; run < runs; run++)
    {
        var state = SleepState.Initial(def);
        double runSum = 0, runMax = 0;
        long runTicks = 0;
        int runPulses = 0, runTwitches = 0;
        double? wokeAt = null;

        for (long tick = 0; tick < ticks && state.Wake is not { IsStanding: true }; tick++)
        {
            var step = Giant.Advance(state, def, new GiantInput(noise), (ulong)run, tick);
            state = step.State;
            var second = SimTime.ToSeconds(tick);

            foreach (var e in step.Events)
            {
                runPulses += e is DreamPulse ? 1 : 0;
                runTwitches += e is Twitch ? 1 : 0;
                wokeAt = e is WakeStarted ? second : wokeAt;
                log.WriteLine($"{noise};{run};{second:0.0};{e.GetType().Name};{Detail(e)}");
            }

            // Statistik nur über den Schlaf, nicht über die Zeit mit offenem Auge.
            if (state.Wake is null)
            {
                runTicks++;
                runSum += state.Unrest;
                phaseTicks[state.PhaseKey]++;
            }

            runMax = Math.Max(runMax, state.Unrest);
            if (tick % SimTime.TicksPerSecond == 0)
            {
                trace.WriteLine($"{noise};{run};{second:0};{state.Unrest:0.00};{state.PhaseKey}");
            }
        }

        summary.WriteLine($"{noise};{run};{runSum / runTicks:0.00};{runMax:0.00};{runPulses};{runTwitches};{wokeAt:0.0}");
        (sum, asleep, highest) = (sum + runSum, asleep + runTicks, Math.Max(highest, runMax));
        (pulses, twitches) = (pulses + runPulses, twitches + runTwitches);
        if (wokeAt is { } w)
        {
            wakes.Add(w);
        }
    }

    Console.WriteLine($"| {noise} | {sum / asleep:0.0} | {highest:0.0} | "
        + string.Join(" | ", def.Phases.Select(p => $"{100.0 * phaseTicks[p.Key] / asleep:0} %"))
        + $" | {(double)pulses / runs:0.0} | {(double)twitches / runs:0.0} | {100.0 * wakes.Count / runs:0} %"
        + $" | {(wakes.Count > 0 ? $"{wakes.Average():0} s" : "–")} |");
}

Console.WriteLine($"\nCSV-Dateien: {folder}");
return 0;

static string Detail(GiantEvent e) => e switch
{
    PhaseChanged p => $"{p.From}>{p.To}",
    OmenStarted o => o.Omen.ZoneKey is { } zone ? $"{o.Omen.Kind} {zone}" : $"{o.Omen.Kind}",
    DreamPulse d => $"{d.Amount:0.0}",
    Twitch t => t.ZoneKey,
    _ => "",
};
