using System.Globalization;
using System.IO.Compression;
using GiantCore;
using GiantCore.Motion;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

// Spielt Protokolle von Testern nach und zeigt je Nacht, was geschah.
// Aufruf: dotnet run -c Release --project tools/Protokoll -- protokoll.zip [weitere .zip, .json oder Ordner] [--daten=game/data]
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = System.Text.Encoding.UTF8;
var folder = args.FirstOrDefault(a => a.StartsWith("--daten=", StringComparison.Ordinal))?[8..] ?? "game/data";
string ReadData(string name) => File.ReadAllText(Path.Combine(folder, name));
var (demo, voll) = (GameData.Load(ReadData, "brom"), GameData.LoadAll(ReadData, true));
var fullHash = GameData.Hash(ReadData, true);
var sources = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
if (sources.Length == 0)
{
    Console.Error.WriteLine("Es fehlt eine Datei, zum Beispiel protokoll.zip.");
    return 1;
}

var damaged = false;
foreach (var source in sources)
{
    Console.WriteLine($"\n{Path.GetFileName(source)}\n| Nacht | Datei | Laune | Dauer | Ende | Gold | höchste Unruhe | erster Traum | Zucken | Eule verscheucht | Werkzeuge | Befehle | nachgespielt |");
    Console.WriteLine("|---:|---|---|---:|---|---:|---:|---:|---:|---:|---|---:|---|");
    foreach (var (name, json) in Read(source))
    {
        try
        {
            Report(name, NightLog.Load(json));
        }
        catch (Exception e) when (e is InvalidDataException or KeyNotFoundException)
        {
            damaged = true;
            Console.WriteLine($"| ? | {name} | {e.Message} {e.InnerException?.Message} |");
        }
    }
}

return damaged ? 1 : 0;

static IEnumerable<(string Name, string Json)> Read(string source)
{
    if (source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
    {
        using var zip = ZipFile.OpenRead(source);
        foreach (var entry in zip.Entries.OrderBy(e => e.Name, StringComparer.Ordinal))
        {
            using var reader = new StreamReader(entry.Open());
            yield return (entry.Name, reader.ReadToEnd());
        }

        yield break;
    }

    foreach (var file in Directory.Exists(source) ? Directory.GetFiles(source, "*.json").Order(StringComparer.Ordinal).ToArray() : [source])
    {
        yield return (Path.GetFileName(file), File.ReadAllText(file));
    }
}

void Report(string name, NightLog log)
{
    // Nach einer Änderung an den Spieldaten passt die Kennung nicht mehr. Dann verrät die Ausrüstung, dass es die Vollversion war.
    var full = log.Data == fullHash || log.Challenge is not null || log.Profile.Hearts > 0
        || log.Profile.Machines.Keys.Any(k => !demo.Machines.ContainsKey(k)) || log.Profile.Tools.Any(k => !demo.Tools.ContainsKey(k));
    var data = full ? new Workshop(voll[GameData.FirstGiant], voll).Tonight(log.Profile) : demo;
    double peak = 0;
    long? dream = null;
    var events = new List<RunEvent>();
    RunState? last = null;
    foreach (var step in log.Replay(data))
    {
        last = step.State;
        events.AddRange(step.Events);
        peak = Math.Max(peak, last.Giant.Unrest);
        dream ??= last.Giant.PhaseKey == "traum" ? last.Tick : null;
    }

    // Andere Spieldaten ergeben eine andere Nacht. Dann stimmt nur, was im Protokoll selbst steht.
    var same = last is not null && last.Tick == log.Ticks && last.Result == log.Result;
    var end = log.Result?.Reason switch { EndReason.Woke => "aufgewacht", EndReason.Retreat => "Rückzug", EndReason.Morning => "Morgen", EndReason.Horn => "Horn", _ => "abgebrochen" };
    var shooed = log.Commands.Count(c => c is ShooOwl);
    var tools = string.Join(", ", events.OfType<ToolUsed>().Select(t => $"{t.ToolKey} {Clock(t.Tick)}"));
    Console.WriteLine($"| {log.Challenge ?? $"{log.Profile.Runs + 1}"} | {name} | {log.Profile.Mood ?? "keine"} | {Clock(log.Ticks)} | {end} | {log.Result?.Secured ?? last?.Secured ?? 0:0} | {peak:0} | "
        + $"{(dream is { } d ? Clock(d) : "nie")} | {events.Count(e => e is GiantDid { Event: Twitch })} | {shooed} von {events.Count(e => e is OwlCame)} | {tools} | {log.Commands.Count} | {(same ? "ja" : $"nein, Daten {log.Data}, Spiel {log.Game}")} |");
}

static string Clock(long tick) => TimeSpan.FromSeconds(SimTime.ToSeconds(tick)).ToString(@"m\:ss");
