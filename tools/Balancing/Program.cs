// Bot-Simulator: spielt viele Läufe mit festen Strategien und prüft die Balancing-Ziele aus Konzept Abschnitt 3.
// Rückgabe 1, wenn ein Ziel verletzt ist. Schreibt bots.csv.
//   dotnet run -c Release --project tools/Balancing -- [--laeufe=300] [--out=sim-out] [--daten=game/data]
using System.Globalization;
using GiantCore;
using GiantCore.Random;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

const double Overhead = 60;  // Rüstzeit je Lauf in Sekunden, wie im Rechenmodell der Konzeptphase
const double Misread = 6;    // So weit liegt der Spieler beim Lesen der Unruhe höchstens daneben

string Option(string name, string fallback) =>
    args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? fallback;

var runs = int.Parse(Option("laeufe", "300"));
var folder = Option("daten", "game/data");
var failed = new List<string>();
Directory.CreateDirectory(Option("out", "sim-out"));
using var csv = new StreamWriter(Path.Combine(Option("out", "sim-out"), "bots.csv"));
csv.WriteLine("riese;wagen;seilbahnen;zonen;strategie;gold_pro_minute;erwachen_prozent;sekunden");

foreach (var giant in Directory.GetFiles(Path.Combine(folder, "giants"), "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).Order())
{
    var data = GameData.Load(name => File.ReadAllText(Path.Combine(folder, name)), giant);
    var stock = data.Balance.Reference;
    Console.WriteLine($"\n{giant}: {runs} Läufe je Strategie, {string.Join(", ", stock.Machines.Select(m => $"{m.Value} {m.Key}"))}");
    Console.WriteLine("| Wagen | Seilbahnen | Zonen | beste Bohrgrenze | Gold/min | Erwachen | vorsichtig (40) | blinde Gier | Gier: Erwachen | Manipulator |");
    Console.WriteLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");

    // Jede Wagenzahl mit den Zonen vom Anfang und einmal mit allen, die es zu kaufen gibt, dazu eine und zwei Seilbahnen.
    IReadOnlyList<string> all = [.. data.Balance.Zones, .. data.Balance.ZoneOffers.Select(z => z.Key)];
    foreach (var (carts, ropes, zones) in new[] { stock.Carts, stock.Carts + 1, stock.Carts + 2 }
                 .SelectMany(c => new[] { data.Balance.Zones, all }, (c, z) => (c, 0, z)).Append((stock.Carts, 1, all)).Append((stock.Carts, 2, all)))
    {
        var machines = new Dictionary<string, int>(stock.Machines) { ["seilbahn"] = ropes };
        var engine = new RunEngine(data.WithZones([.. zones]), new Loadout(machines, carts, data.Tools.Keys.ToArray()));
        var readers = Enumerable.Range(6, 14).Select(i => i * 5)
            .Select(limit => (Limit: limit, Result: Measure($"Phasenleser {limit}", engine, carts, giant, limit, false))).ToArray();
        var greedy = Measure("Blinde Gier", engine, carts, giant, double.PositiveInfinity, false);
        var best = readers.MaxBy(r => r.Result.Gold);
        var careful = readers.Single(r => r.Limit == 40).Result.Gold / best.Result.Gold;
        var manipulator = Measure("Manipulator", engine, carts, giant, best.Limit, true);
        var greed = greedy.Gold / best.Result.Gold;
        Console.WriteLine($"| {carts} | {ropes} | {zones.Count} | {best.Limit} | {best.Result.Gold:0} | {best.Result.Woke:0} % | {100 * careful:0} % | {100 * greed:0} %"
            + $" | {greedy.Woke:0} % | {100 * manipulator.Gold / best.Result.Gold:0} % |");

        var dream = (From: data.Giant.Phases.Single(p => p.Key == "traum").From, To: data.Giant.Phases.Single(p => p.Key == "schwelle").From);
        Goal(best.Limit >= dream.From && best.Limit <= dream.To, $"beste Bohrgrenze {best.Limit} liegt nicht in der Traumphase");
        Goal(careful <= 0.70, $"vorsichtig bringt {100 * careful:0} % (höchstens 70 %)");
        Goal(greed <= 0.80, $"blinde Gier bringt {100 * greed:0} % (höchstens 80 %)");
        Goal(greedy.Woke >= 80, $"blinde Gier weckt nur in {greedy.Woke:0} % (mindestens 80 %)");

        void Goal(bool ok, string message)
        {
            if (!ok)
            {
                failed.Add($"{giant}, {carts} Wagen, {ropes} Seilbahnen, {zones.Count} Zonen: {message}");
            }
        }
    }
}

// Weg durch die Werkstatt: ein vorsichtiger Phasenleser kauft nach jedem Lauf immer das Billigste.
// Nur zur Orientierung, kein Ziel: So viele Läufe dauert es, bis alles gekauft ist.
var brom = GameData.Load(name => File.ReadAllText(Path.Combine(folder, name)), "brom");
var shop = new Workshop(brom);
var profile = shop.NewProfile();
var wares = brom.Machines.Keys.Append(brom.Cart.Key).Concat(brom.Tools.Keys).Concat(brom.Balance.ZoneOffers.Select(z => z.Key)).Concat(brom.Upgrades.Keys).ToArray();
double minutes = 0;
Console.WriteLine("\nWeg durch die Werkstatt (Brom)");
while (profile.Runs < 60 && wares.Any(w => shop.Check(profile, w) != Offer.Owned))
{
    var result = Play(shop.Prepare(profile), (ulong)profile.Runs, 65, false, profile.Runs == 0);
    minutes += (result.Seconds + Overhead) / 60;
    profile = profile.WithResult(result);
    var bought = new List<string>();
    while (wares.Where(w => shop.Check(profile, w) == Offer.Available).MinBy(w => shop.Price(profile, w)) is { } ware)
    {
        profile = shop.Buy(profile, ware);
        bought.Add(ware);
    }

    Console.WriteLine($"Lauf {profile.Runs}, Minute {minutes:0}: {result.Secured:0} Gold, gekauft: {string.Join(", ", bought)}");
}

Console.WriteLine(failed.Count == 0 ? "\nAlle Balancing-Ziele erfüllt" : "\nVerletzte Ziele:\n- " + string.Join("\n- ", failed));
return failed.Count == 0 ? 0 : 1;

(double Gold, double Woke) Measure(string name, RunEngine engine, int carts, string giant, double limit, bool useTools)
{
    var results = new RunResult[runs];
    Parallel.For(0, runs, i => results[i] = Play(engine, (ulong)i, limit, useTools));
    // Gold je Minute einschließlich Rüstzeit, gemittelt über die Läufe.
    var gold = results.Average(r => r.Secured / ((r.Seconds + Overhead) / 60));
    var woke = 100.0 * results.Count(r => r.Reason == EndReason.Woke) / runs;
    csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"{giant};{carts};{engine.Loadout.Machines.GetValueOrDefault("seilbahn")};{engine.Data.Giant.Zones.Count};{name};{gold:0.0};{woke:0};{results.Average(r => r.Seconds):0}"));
    return (gold, woke);
}

static RunResult Play(RunEngine engine, ulong seed, double limit, bool useTools, bool first = false)
{
    var zones = engine.Data.Giant.Zones.Select(z => z.Key).ToArray();
    var state = engine.Start(seed, first);
    var commands = new List<Command>();
    var drilling = true;
    while (state.Result is null)
    {
        commands.Clear();
        if (state.Tick == 0)
        {
            // Zwei Drittel der Maschinen und Wagen auf den Brustkorb, der Rest in die zuletzt geöffnete Zone.
            // Dass sich die Hand schließt, beachtet der Bot nicht. Ein Spieler holt aus ihr also mehr heraus.
            var index = 0;
            foreach (var (key, count) in engine.Loadout.Machines)
            {
                // Was es je Zone nur einmal gibt, kommt zuerst dorthin, wo auch die Bohrer stehen.
                commands.AddRange(Enumerable.Range(0, count).Select(i => new PlaceMachine(0, key,
                    engine.Data.Machines[key].OnePerZone ? zones[(zones.Length - i) % zones.Length] : ZoneFor(index++))));
            }

            commands.AddRange(state.Carts.Select((c, i) => new SendCart(0, c.Id, ZoneFor(i))));
        }

        // Einmal pro Sekunde hinhören, mit Fehler.
        if (state.Tick % SimTime.TicksPerSecond == 0 && state.Evacuation is null)
        {
            var heard = state.Giant.Unrest + StableHash.Range(seed, state.Tick, "bot.misread", -Misread, Misread);
            var want = heard < limit;
            if (want != drilling)
            {
                drilling = want;
                commands.AddRange(state.Machines.Where(m => engine.Data.Machines[m.Key].Switchable)
                    .Select(m => new SetDrill(state.Tick, m.Id, want)));
            }

            if (useTools && heard is > 20 and < 45 && engine.UsesLeft(state, "glocke") > 0 && state.Effects.Count == 0)
            {
                commands.Add(new UseTool(state.Tick, "glocke"));
            }
            else if (useTools && heard > 88 && engine.UsesLeft(state, "spieluhr") > 0)
            {
                commands.Add(new UseTool(state.Tick, "spieluhr"));
            }
        }

        state = engine.Step(state, commands).State;
    }

    return state.Result;

    string ZoneFor(int i) => zones[i % 3 == 2 ? zones.Length - 1 : 0];
}
