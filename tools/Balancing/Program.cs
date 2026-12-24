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
var allRuns = Enumerable.Range(0, runs).ToArray();

foreach (var giant in Directory.GetFiles(Path.Combine(folder, "giants"), "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).Order())
{
    var data = GameData.Load(name => File.ReadAllText(Path.Combine(folder, name)), giant);
    var stock = data.Balance.Reference;
    Console.WriteLine($"\n{giant}: {runs} Läufe je Strategie, {string.Join(", ", stock.Machines.Select(m => $"{m.Value} {m.Key}"))}");
    Console.WriteLine("| Wagen | Seilbahnen | Zonen | beste Bohrgrenze | Gold/min | Erwachen | Rückzug bei | Gehen statt bleiben | Nichtstun | vorsichtig (40) | blinde Gier | Gier: Erwachen | Glocke | Spieluhr |");
    Console.WriteLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");

    // Jede Wagenzahl mit den Zonen vom Anfang und einmal mit allen, die es zu kaufen gibt, dazu eine und zwei Seilbahnen.
    IReadOnlyList<string> all = [.. data.Balance.Zones, .. data.Balance.ZoneOffers.Select(z => z.Key)];
    foreach (var (carts, ropes, zones) in new[] { stock.Carts, stock.Carts + 1, stock.Carts + 2 }
                 .SelectMany(c => new[] { data.Balance.Zones, all }, (c, z) => (c, 0, z)).Append((stock.Carts, 1, all)).Append((stock.Carts, 2, all)))
    {
        var machines = new Dictionary<string, int>(stock.Machines) { ["seilbahn"] = ropes };
        var engine = new RunEngine(data.WithZones([.. zones]), new Loadout(machines, carts, data.Tools.Keys.ToArray()));
        var readers = Enumerable.Range(6, 14).Select(i => i * 5)
            .Select(limit => (Limit: limit, Leaves: 0.0, Result: Measure($"Phasenleser {limit}", engine, carts, giant, new Plan(limit)))).ToArray();
        // Leiser Rückzug nach Uhr, für die mutigen Grenzen. Bleibt jemand bis zum Schluss, steht 0 als Zeit.
        var leavers = new[] { 65, 70, 75, 80, 85 }.SelectMany(limit => new[] { 480.0, 540, 600, 660 }
            .Select(at => (Limit: limit, Leaves: at, Result: Measure($"Phasenleser {limit}, Rückzug {at}", engine, carts, giant, new Plan(limit, LeaveAt: at))))).ToArray();
        // Nichtstun: einmal aufstellen, dann nur zusehen. Es zählt die beste Zahl von Bohrern.
        var idle = Enumerable.Range(1, stock.Machines["bohrer"])
            .Max(drills => Measure($"Nichtstun mit {drills} Bohrern", engine, carts, giant, new Plan(double.PositiveInfinity, Drills: drills)).Gold);
        var greedy = Measure("Blinde Gier", engine, carts, giant, new Plan(double.PositiveInfinity));
        var stay = readers.MaxBy(r => r.Result.Gold);
        var leave = leavers.MaxBy(r => r.Result.Gold);
        var best = leave.Result.Gold > stay.Result.Gold ? leave : stay;
        var careful = readers.Single(r => r.Limit == 40).Result.Gold / best.Result.Gold;
        var bell = Measure("Mit Glocke", engine, carts, giant, new Plan(best.Limit, Bell: true, LeaveAt: best.Leaves));
        // Mit der Spieluhr als Rettung darf man näher an die Grenze und länger bleiben.
        var box = new[] { 85, 90, 95 }.SelectMany(limit => new[] { 600.0, 645, 690 }
            .Select(at => Measure($"Mit Spieluhr {limit}, Rückzug {at}", engine, carts, giant, new Plan(limit, Box: true, LeaveAt: at)))).MaxBy(r => r.Gold);
        var greed = greedy.Gold / best.Result.Gold;
        Console.WriteLine($"| {carts} | {ropes} | {zones.Count} | {best.Limit} | {best.Result.Gold:0} | {best.Result.Woke:0} % | {leave.Leaves:0} s | {100 * (leave.Result.Gold / stay.Result.Gold - 1):+0;-0;0} % | {100 * idle / best.Result.Gold:0} % | {100 * careful:0} % | {100 * greed:0} %"
            + $" | {greedy.Woke:0} % | {100 * (bell.Gold / best.Result.Gold - 1):+0;-0;0} % | {100 * (box.Gold / best.Result.Gold - 1):+0;-0;0} % |");

        var dream = (From: data.Giant.Phases.Single(p => p.Key == "traum").From, To: data.Giant.Phases.Single(p => p.Key == "schwelle").From);
        Goal(best.Limit >= dream.From && best.Limit <= dream.To, $"beste Bohrgrenze {best.Limit} liegt nicht in der Traumphase");
        Goal(leave.Result.Gold >= 1.05 * stay.Result.Gold, $"Gehen vor dem Morgen bringt nur {100 * (leave.Result.Gold / stay.Result.Gold - 1):0} % mehr (mindestens 5 %)");
        Goal(idle <= 0.70 * best.Result.Gold, $"Nichtstun bringt {100 * idle / best.Result.Gold:0} % (höchstens 70 %)");
        Goal(bell.Gold >= 1.05 * best.Result.Gold, $"die Glocke bringt nur {100 * (bell.Gold / best.Result.Gold - 1):0} % (mindestens 5 %)");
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

// Launen mit Vergleichsausstattung: Jede soll sich anders spielen, aber keine darf Nichtstun lohnend machen.
{
    var data = GameData.Load(name => File.ReadAllText(Path.Combine(folder, name)), "brom");
    var stock = data.Balance.Reference;
    Console.WriteLine("\n| Laune | beste Bohrgrenze | Gold/min | Erwachen | Nichtstun |\n|---|---:|---:|---:|---:|");
    foreach (var mood in data.Moods.Prepend(null))
    {
        var engine = new RunEngine(mood is null ? data : data.With(mood), new Loadout(stock.Machines, stock.Carts, []));
        var name = mood?.Key ?? "keine";
        var best = new[] { 65, 70, 75, 80, 85, 90 }.SelectMany(limit => new[] { 540.0, 600, 660 }
            .Select(at => (Limit: limit, Result: Measure($"Laune {name}, Leser {limit}, Rückzug {at}", engine, stock.Carts, "brom", new Plan(limit, LeaveAt: at))))).MaxBy(r => r.Result.Gold);
        var idle = Enumerable.Range(1, stock.Machines["bohrer"])
            .Max(drills => Measure($"Laune {name}, Nichtstun {drills}", engine, stock.Carts, "brom", new Plan(double.PositiveInfinity, Drills: drills)).Gold) / best.Result.Gold;
        Console.WriteLine($"| {name} | {best.Limit} | {best.Result.Gold:0} | {best.Result.Woke:0} % | {100 * idle:0} % |");
        if (idle > 0.8)
        {
            failed.Add($"Laune {name}: Nichtstun bringt {100 * idle:0} % (höchstens 80 %)");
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
    var result = Play(shop.Prepare(profile), (ulong)profile.Runs, new Plan(65, LeaveAt: 600), profile.Runs == 0);
    minutes += (result.Seconds + Overhead) / 60;
    profile = shop.WithNextMood(profile.WithResult(result), (ulong)profile.Runs);
    var bought = new List<string>();
    while (wares.Where(w => shop.Check(profile, w) == Offer.Available).MinBy(w => shop.Price(profile, w)) is { } ware)
    {
        profile = shop.Buy(profile, ware);
        bought.Add(ware);
    }

    Console.WriteLine($"Lauf {profile.Runs}, Minute {minutes:0}: {result.Secured:0} Gold, gekauft: {string.Join(", ", bought)}");
}

// Länge der Demo: Wer bis zu einer Nacht alles Billige kauft und danach auf das Kletterseil spart, soll es in 5 bis 6 Nächten haben.
// Der Bot verschenkt nichts, ein Mensch braucht eher länger.
Console.WriteLine("\nNacht, nach der das Kletterseil bezahlt ist (Mittel aus 40 Spielständen)\n| Spieler | kauft bis Nacht 1 | 2 | 3 | 4 | 5 | 6 |\n|---|---:|---:|---:|---:|---:|---:|");
foreach (var (name, plan) in new[] { ("mutig", new Plan(65, LeaveAt: 600)), ("vorsichtig", new Plan(40, LeaveAt: 600)) })
{
    var nights = Enumerable.Range(1, 6).Select(last => Enumerable.Range(0, 40).AsParallel().Average(seed => (double)NightsToRope(plan, last, (ulong)seed * 1000))).ToArray();
    Console.WriteLine($"| {name} | {string.Join(" | ", nights.Select(n => n.ToString("0.0")))} |");
    if (name == "mutig" && (nights.Min() < 3.9 || nights[2] < 4.5 || nights[3] > 6.5))
    {
        failed.Add($"Kletterseil: {nights[2]:0.0} oder {nights[3]:0.0} Nächte nach drei oder vier Einkäufen (Ziel 5 bis 6), schnellster Weg {nights.Min():0.0} (mindestens 4)");
    }
}

int NightsToRope(Plan plan, int lastShopping, ulong seed)
{
    var p = shop.NewProfile();
    while (p.Runs < 30)
    {
        p = shop.AfterNight(p, Play(shop.Prepare(p), seed + (ulong)p.Runs, plan, p.Runs == 0), seed + (ulong)p.Runs);
        if (shop.Check(p, brom.Balance.Finale.Key) == Offer.Available)
        {
            return p.Runs;
        }

        while (p.Runs <= lastShopping && wares.Where(w => shop.Check(p, w) == Offer.Available).MinBy(w => shop.Price(p, w)) is { } ware)
        {
            p = shop.Buy(p, ware);
        }
    }

    return p.Runs;
}

Console.WriteLine(failed.Count == 0 ? "\nAlle Balancing-Ziele erfüllt" : "\nVerletzte Ziele:\n- " + string.Join("\n- ", failed));
return failed.Count == 0 ? 0 : 1;

(double Gold, double Woke) Measure(string name, RunEngine engine, int carts, string giant, Plan plan)
{
    var results = new RunResult[runs];
    Parallel.ForEach(allRuns, i => results[i] = Play(engine, (ulong)i, plan));
    // Gold je Minute einschließlich Rüstzeit, gemittelt über die Läufe.
    var gold = results.Average(r => r.Secured / ((r.Seconds + Overhead) / 60));
    var woke = 100.0 * results.Count(r => r.Reason == EndReason.Woke) / runs;
    csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"{giant};{carts};{engine.Loadout.Machines.GetValueOrDefault("seilbahn")};{engine.Data.Giant.Zones.Count};{name};{gold:0.0};{woke:0};{results.Average(r => r.Seconds):0}"));
    return (gold, woke);
}

static RunResult Play(RunEngine engine, ulong seed, Plan plan, bool first = false)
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
                commands.AddRange(Enumerable.Range(0, key == "bohrer" ? Math.Min(plan.Drills, count) : count).Select(i => new PlaceMachine(0, key,
                    engine.Data.Machines[key].OnePerZone ? zones[(zones.Length - i) % zones.Length] : ZoneFor(index++))));
            }

            commands.AddRange(state.Carts.Select((c, i) => new SendCart(0, c.Id, ZoneFor(i))));
        }

        if (plan.LeaveAt > 0 && state.Evacuation is null && SimTime.ToSeconds(state.Tick) >= plan.LeaveAt)
        {
            commands.Add(new Retreat(state.Tick));
        }

        // Die Eule darf rufen, solange noch Luft bis zur eigenen Grenze ist. Wer keine Grenze kennt, beachtet sie nicht.
        if (state.Owl is not null && state.Giant.Unrest > plan.Limit - 20)
        {
            commands.Add(new ShooOwl(state.Tick));
        }

        // Einmal pro Sekunde hinhören, mit Fehler.
        if (state.Tick % SimTime.TicksPerSecond == 0 && state.Evacuation is null)
        {
            var heard = state.Giant.Unrest + StableHash.Range(seed, state.Tick, "bot.misread", -Misread, Misread);
            var want = heard < plan.Limit;
            if (want != drilling)
            {
                drilling = want;
                commands.AddRange(state.Machines.Where(m => engine.Data.Machines[m.Key].Switchable)
                    .Select(m => new SetDrill(state.Tick, m.Id, want)));
            }

            if (plan.Bell && heard is > 20 and < 45 && engine.UsesLeft(state, "glocke") > 0 && state.Effects.Count == 0)
            {
                commands.Add(new UseTool(state.Tick, "glocke"));
            }
            else if (plan.Box && heard > 90 && engine.UsesLeft(state, "spieluhr") > 0)
            {
                commands.Add(new UseTool(state.Tick, "spieluhr"));
            }
        }

        state = engine.Step(state, commands).State;
    }

    return state.Result;

    string ZoneFor(int i) => zones[i % 3 == 2 ? zones.Length - 1 : 0];
}

/// <summary>Strategie eines Bots.</summary>
/// <param name="Limit">Bis zu dieser Unruhe laufen die Bohrer.</param>
/// <param name="LeaveAt">Sekunde des leisen Rückzugs, 0 heißt bleiben.</param>
/// <param name="Drills">Höchstens so viele Bohrer aufstellen.</param>
internal sealed record Plan(double Limit, bool Bell = false, bool Box = false, double LeaveAt = 0, int Drills = int.MaxValue);
