// Bot-Simulator: spielt viele Läufe mit festen Strategien und prüft die Balancing-Ziele aus Konzept Abschnitt 3.
// Rückgabe 1, wenn ein Ziel verletzt ist. Schreibt bots.csv.
//   dotnet run -c Release --project tools/Balancing -- [--laeufe=300] [--out=build/sim-out] [--daten=game/data] [--nur=demo|voll|zonen|riesen|weg|finale|fest|spaet|stufen|tag] [--riese=ilse|orm]
// „zonen“, „riesen“, „weg“, „finale“, „fest“ (Herausforderungen), „spaet“ (Rückzug in letzter Sekunde), „stufen“ (unruhige Nächte) und „tag“ (Nacht des Tages) sind Teile von „voll“ und lassen sich gleichzeitig starten.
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
var only = Option("nur", "");
var demo = only is "" or "demo";
var failed = new List<string>();
Directory.CreateDirectory(Option("out", "build/sim-out"));
using var csv = new StreamWriter(Path.Combine(Option("out", "build/sim-out"), "bots.csv"));
csv.WriteLine("riese;wagen;seilbahnen;zonen;strategie;gold_pro_minute;erwachen_prozent;sekunden");
var allRuns = Enumerable.Range(0, runs).ToArray();

foreach (var giant in !demo ? Array.Empty<string>() : [GameData.FirstGiant])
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
        var box = new[] { 85, 90 }.SelectMany(limit => new[] { 600.0, 645, 690 }.SelectMany(at => new[] { 0.0, 420 }
            .Select(from => Measure($"Mit Spieluhr {limit}, ab {from}, Rückzug {at}", engine, carts, giant, new Plan(limit, Box: true, LeaveAt: at, BoxFrom: from))))).MaxBy(r => r.Gold);
        var greed = greedy.Gold / best.Result.Gold;
        Console.WriteLine($"| {carts} | {ropes} | {zones.Count} | {best.Limit} | {best.Result.Gold:0} | {best.Result.Woke:0} % | {leave.Leaves:0} s | {100 * (leave.Result.Gold / stay.Result.Gold - 1):+0;-0;0} % | {100 * idle / best.Result.Gold:0} % | {100 * careful:0} % | {100 * greed:0} %"
            + $" | {greedy.Woke:0} % | {100 * (bell.Gold / best.Result.Gold - 1):+0;-0;0} % | {100 * (box.Gold / best.Result.Gold - 1):+0;-0;0} % |");

        var dream = (From: data.Giant.Phases.Single(p => p.Key == "traum").From, To: data.Giant.Phases.Single(p => p.Key == "schwelle").From);
        Goal(best.Limit >= dream.From && best.Limit <= dream.To, $"beste Bohrgrenze {best.Limit} liegt nicht in der Traumphase");
        Goal(leave.Result.Gold >= 1.05 * stay.Result.Gold, $"Gehen vor dem Morgen bringt nur {100 * (leave.Result.Gold / stay.Result.Gold - 1):0} % mehr (mindestens 5 %)");
        Goal(idle <= 0.65 * best.Result.Gold, $"Nichtstun bringt {100 * idle / best.Result.Gold:0} % (höchstens 65 %)");
        Goal(bell.Gold >= 1.05 * best.Result.Gold, $"die Glocke bringt nur {100 * (bell.Gold / best.Result.Gold - 1):0} % (mindestens 5 %)");
        Goal(ropes > 0 || carts == stock.Carts || zones.Count > 2 || box.Gold >= 1.03 * best.Result.Gold, $"die Spieluhr bringt nur {100 * (box.Gold / best.Result.Gold - 1):0} % (mindestens 3 %)");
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
if (demo)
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
        if (idle > 0.7)
        {
            failed.Add($"Laune {name}: Nichtstun bringt {100 * idle:0} % (höchstens 70 %)");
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
while (demo && profile.Runs < 60 && wares.Any(w => shop.Check(profile, w) != Offer.Owned))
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
foreach (var (name, plan) in !demo ? [] : new[] { ("mutig", new Plan(65, LeaveAt: 600)), ("vorsichtig", new Plan(40, LeaveAt: 600)) })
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

if (only is "" or "voll" or "zonen")
{
    MeasureFullGame();
}

if (only is "" or "voll" or "riesen")
{
    MeasureGiants();
}

if (only is "" or "voll" or "finale")
{
    MeasureFinale();
}

if (only is "" or "voll" or "fest")
{
    MeasureChallenges();
}

if (only is "" or "voll" or "spaet")
{
    MeasureLate();
}

if (only is "" or "voll" or "stufen")
{
    MeasureRestless();
}

if (only is "" or "voll" or "tag")
{
    MeasureDaily();
}

if (only is "" or "voll" or "weg")
{
    MeasureWay();
}

Console.WriteLine(failed.Count == 0 ? "\nAlle Balancing-Ziele erfüllt" : "\nVerletzte Ziele:\n- " + string.Join("\n- ", failed));
return failed.Count == 0 ? 0 : 1;

// Fertiges Spiel: Jede neue Maschine und jedes neue Werkzeug muss sich lohnen, die Schwelle bringt Herzsteine und kostet Gold,
// und der Weg bis zum Kletterseil dauert 3 bis 5 Stunden.
void MeasureFullGame()
{
    var data = GameData.Load(name => File.ReadAllText(Path.Combine(folder, name)), "brom", true);
    var everything = data;
    data = data.WithZones(["brustkorb", "schulter", "hand", "bein"]);
    var stock = new Dictionary<string, int>(data.Balance.Reference.Machines) { ["daempfer"] = 2, ["seilbahn"] = 1, ["sammler"] = 2, ["taktbohrer"] = 2, ["klemmkeil"] = 1 };
    const int carts = 6;
    string[] tools = ["glocke", "spieluhr"];
    var engine = new RunEngine(data, new Loadout(stock, carts, tools));
    Console.WriteLine($"\nFertiges Spiel (Brom): {runs} Läufe je Strategie, {string.Join(", ", stock.Select(m => $"{m.Value} {m.Key}"))}, {carts} Wagen");
    var best = new[] { 65, 70, 75, 80, 85, 90 }.SelectMany(limit => new[] { 540.0, 600, 660 }.Select(at => new Plan(limit, LeaveAt: at)))
        .Select(plan => (Plan: plan, Result: Measure($"Voll, Leser {plan.Limit}, Rückzug {plan.LeaveAt}", engine, carts, "brom", plan))).MaxBy(r => r.Result.Gold);
    Console.WriteLine($"Bester Leser: Grenze {best.Plan.Limit}, Rückzug {best.Plan.LeaveAt}: {best.Result.Gold:0} Gold/min, {best.Result.Woke:0} % Erwachen");
    var idle = Enumerable.Range(1, 5).Max(drills => Measure($"Voll, Nichtstun {drills}", engine, carts, "brom", new Plan(double.PositiveInfinity, Drills: drills)).Gold);
    var careful = Measure("Voll, vorsichtig", engine, carts, "brom", new Plan(40, LeaveAt: 660));
    var greedy = Measure("Voll, blinde Gier", engine, carts, "brom", new Plan(double.PositiveInfinity));
    Goal(best.Plan.Limit <= 85, $"beste Bohrgrenze {best.Plan.Limit} liegt über der Traumphase");
    Share("Nichtstun", idle, 0, 0.65);
    Share("vorsichtig", careful.Gold, 0, 0.70);
    Share($"blinde Gier ({greedy.Woke:0} % Erwachen)", greedy.Gold, 0, 0.80);
    foreach (var key in new[] { "sammler", "taktbohrer" })
    {
        var less = new RunEngine(data, new Loadout(new Dictionary<string, int>(stock) { [key] = 0 }, carts, tools));
        Share($"ohne {key}", Measure($"Voll, ohne {key}", less, carts, "brom", best.Plan).Gold, 0, 0.97);
    }

    // Der Keil lohnt nur, wenn in der Hand auch gearbeitet wird. Ohne das Bein stellt der Bot dort ein Drittel auf.
    var inHand = data.WithZones(["brustkorb", "schulter", "hand"]);
    var wedged = Enumerable.Range(0, 2).Select(n => Measure($"Voll, {n} Klemmkeile", new RunEngine(inHand, new Loadout(new Dictionary<string, int>(stock) { ["klemmkeil"] = n }, carts, tools)), carts, "brom", best.Plan).Gold).ToArray();
    Console.WriteLine($"Klemmkeil in der Hand: {100 * (wedged[1] / wedged[0] - 1):+0.0;-0.0} %");
    Goal(wedged[1] >= 1.03 * wedged[0], "der Klemmkeil bringt in der Hand keine 3 %");

    // Neue Zonen: Wer die passenden Maschinen dorthin stellt, soll mehr haben als mit dem Bein, aber keine darf alles andere überflüssig machen.
    // Gemessen mit der Ausrüstung, die man hat, wenn man die Zonen kauft.
    var late = new Loadout(new Dictionary<string, int>(stock) { ["hacke"] = 6, ["bohrer"] = 6, ["daempfer"] = 3, ["seilbahn"] = 2, ["taktbohrer"] = 3 }, 9, tools);
    var before = 0.0;
    Console.WriteLine("\n| Zone statt Bein | dort stehen | Gold gegenüber dem Bein | Bohrgrenze | Erwachen |\n|---|---|---:|---:|---:|");
    foreach (var zone in new[] { "bein", "bart", "herz", "ohr", "augen" })
    {
        var with = new RunEngine(everything.WithZones(["brustkorb", "schulter", zone]), late);
        var tries = new[] { "", "hacke:1 wagen:1", "hacke:2 wagen:1", "hacke:2 wagen:2", "hacke:4 wagen:3", "bohrer:4 wagen:4", "taktbohrer:1 wagen:2", "taktbohrer:3 wagen:4", "bohrer:3 taktbohrer:3 wagen:5" }.SelectMany(own => new[] { 65, 75, 85 }
            .Select(limit => best.Plan with { Limit = limit, Own = own })).Select(p => (Plan: p, Result: Measure($"Voll, {zone} mit {p.Own}, {p.Limit}", with, late.Carts, "brom", p))).ToArray();
        before = zone == "bein" ? tries.Max(t => t.Result.Gold) : before;
        foreach (var t in tries.GroupBy(t => t.Plan.Own).Select(g => g.MaxBy(t => t.Result.Gold)))
        {
            Console.WriteLine($"| {zone} | {(t.Plan.Own == "" ? "ein Drittel von allem" : t.Plan.Own)} | {100 * t.Result.Gold / before:0} % | {t.Plan.Limit} | {t.Result.Woke:0} % |");
        }

        var top = tries.Max(t => t.Result.Gold) / before;
        Goal(zone == "bein" || top is >= 1.03 and <= 1.4, $"Zone {zone}: {100 * top:0} % (Ziel 103 bis 140 %)");
    }

    if (only == "zonen")
    {
        return;
    }

    foreach (var (tool, plans) in new[]
             {
                 ("feder", new[] { 100, 250, 500, 900 }.Select(loose => best.Plan with { Feather = loose }).ToArray()),
                 ("schlafmittel", [.. new[] { 600.0, 645, 690 }.SelectMany(at => new[] { 300.0, 480, 540 }.Select(from => best.Plan with { Potion = from, LeaveAt = at }))]),
             })
    {
        var more = new RunEngine(data, new Loadout(stock, carts, [.. tools, tool]));
        var top = plans.Select(p => (Plan: p, Measure($"Voll, mit {tool} {p.LeaveAt} {p.Feather} {p.Potion}", more, carts, "brom", p).Gold)).MaxBy(p => p.Gold);
        Share($"mit {tool} (Rückzug {top.Plan.LeaveAt}, Feder {top.Plan.Feather}, Mittel {top.Plan.Potion})", top.Gold, 1.02, 1.3);
    }

    // Herzsteinjäger: geht je Nacht in die Schwelle, bis er so viele hat, mit der Spieluhr als Rettung.
    Console.WriteLine("\n| Herzsteine gesucht | gesichert | Gold gegenüber bestem | Erwachen |\n|---:|---:|---:|---:|");
    foreach (var count in new[] { 0, 1, 2, 3, 5, 8 })
    {
        var results = Enumerable.Range(0, runs).AsParallel().Select(i => Play(engine, (ulong)i, best.Plan with { Hunt = count, Box = true })).ToArray();
        var gold = results.Average(r => r.Secured / ((r.Seconds + Overhead) / 60)) / best.Result.Gold;
        Console.WriteLine($"| {count} | {results.Average(r => r.Hearts):0.0} | {100 * gold:0} % | {100.0 * results.Count(r => r.Reason == EndReason.Woke) / runs:0} % |");
        Goal(count != 3 || results.Average(r => r.Hearts) >= 2, "Wer drei Herzsteine sucht, bringt nicht einmal zwei heim");
        Goal(count != 0 || results.Average(r => r.Hearts) < 0.5, "Herzsteine fallen auch dem zu, der sie nicht sucht");
    }

    void Share(string name, double gold, double least, double most)
    {
        var share = gold / best.Result.Gold;
        Console.WriteLine($"{name}: {100 * share:0.0} %");
        Goal(share >= least && share <= most, $"{name}: {100 * share:0.0} % (Ziel {100 * least:0} bis {100 * most:0.#} %)");
    }

    void Goal(bool ok, string message)
    {
        if (!ok)
        {
            failed.Add($"Fertiges Spiel: {message}");
        }
    }
}

// Weitere Riesen gegen Brom mit derselben Ausrüstung: Dort gibt es mehr zu holen, aber auch dort muss man zuhören.
void MeasureGiants()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var stock = giants[GameData.FirstGiant].Balance.Reference;
    var stages = new[]
    {
        ("früh", new Loadout(stock.Machines, 3, ["glocke"])),
        ("spät", new Loadout(new Dictionary<string, int>(stock.Machines) { ["hacke"] = 6, ["bohrer"] = 6, ["daempfer"] = 3, ["seilbahn"] = 2, ["sammler"] = 2, ["taktbohrer"] = 3 }, 9, ["glocke", "spieluhr"])),
    };
    Console.WriteLine("\n| Riese | Ausrüstung | Gold/min | gegenüber Brom | Bohrgrenze | Rückzug | Erwachen | Nichtstun | vorsichtig | blinde Gier |\n|---|---|---:|---:|---:|---:|---:|---:|---:|---:|");
    foreach (var (stage, loadout) in stages)
    {
        var before = 0.0;
        foreach (var (key, data) in giants.Where(g => Option("riese", "") is var wanted && (wanted is "" || g.Key == GameData.FirstGiant || g.Key == wanted)))
        {
            string[] zones = stage == "früh" ? [.. data.Balance.Zones] : [.. data.Balance.Zones, "hand"];
            var engine = new RunEngine(data.WithZones(zones), loadout);
            var best = new[] { 60, 65, 70, 75, 80, 85, 90 }.SelectMany(limit => new[] { 540.0, 600, 660 }.Select(at => new Plan(limit, LeaveAt: at)))
                .Select(plan => (Plan: plan, Result: Measure($"{stage}, Leser {plan.Limit}, Rückzug {plan.LeaveAt}", engine, loadout.Carts, key, plan))).MaxBy(r => r.Result.Gold);
            var gold = best.Result.Gold;
            var idle = Enumerable.Range(1, 5).Max(drills => Measure($"{stage}, Nichtstun {drills}", engine, loadout.Carts, key, new Plan(double.PositiveInfinity, Drills: drills)).Gold) / gold;
            var careful = Measure($"{stage}, vorsichtig", engine, loadout.Carts, key, new Plan(40, LeaveAt: 660)).Gold / gold;
            var greedy = Measure($"{stage}, blinde Gier", engine, loadout.Carts, key, new Plan(double.PositiveInfinity)).Gold / gold;
            before = key == GameData.FirstGiant ? gold : before;
            Console.WriteLine($"| {key} | {stage} | {gold:0} | {100 * gold / before:0} % | {best.Plan.Limit} | {best.Plan.LeaveAt:0} s | {best.Result.Woke:0} % | {100 * idle:0} % | {100 * careful:0} % | {100 * greedy:0} % |");
            if (data.Giant.TurnOver is not null)
            {
                var bedded = new RunEngine(engine.Data, loadout with { Tools = [.. loadout.Tools, "kissen"] });
                var (pillow, from) = new[] { 60, 180, 300, 420 }.Select(at => (Measure($"{stage}, Kissen ab {at}", bedded, loadout.Carts, key, best.Plan with { Pillow = at }).Gold / gold, at)).Max();
                var rolls = Enumerable.Range(0, runs).AsParallel().Average(i => Rolls(engine, (ulong)i, best.Plan));
                Console.WriteLine($"{key}, {stage}: dreht sich {rolls:0.0} Mal je Nacht um, mit Kissen ab {from} s {100 * pillow:0.0} % Gold");
                Goal(pillow >= (stage == "früh" ? 1.01 : 1.05) && pillow <= 1.3, $"{key}, {stage}: Das Kissen bringt {100 * pillow:0.0} % (Ziel früh 101, spät 105 bis 130 %)");
                Goal(rolls is >= 0.5 and <= 3.5, $"{key}, {stage}: dreht sich {rolls:0.0} Mal um (Ziel 0,5 bis 3,5)");
            }

            if (key == GameData.FirstGiant)
            {
                continue;
            }

            var (least, most) = key == "ilse" ? (1.15, 1.6) : (1.3, 2.15);
            Goal(gold / before >= least && gold / before <= most, $"{key} bringt {stage} {100 * gold / before:0} % von Brom (Ziel {100 * least:0} bis {100 * most:0} %)");
            Goal(best.Plan.Limit <= 85 && idle <= 0.62 && careful <= 0.7 && greedy <= 0.8, $"{key}, {stage}: Zuhören lohnt sich zu wenig");
        }
    }

    void Goal(bool ok, string message)
    {
        if (!ok)
        {
            failed.Add($"Riesen: {message}");
        }
    }
}

// Das Horn: Wer im Takt schlägt und rechtzeitig geht, schafft es mit guter Ausrüstung meistens. Wer nur draufhält, nicht.
void MeasureFinale()
{
    var data = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true)["orm"];
    var rule = data.Balance.Horn!;
    Console.WriteLine("\n| Wagen | Ladung | Spieler | Flucht mit Sekunden Rest | geschafft | Gold aus der Kammer | Zeit |\n|---:|---:|---|---:|---:|---:|---:|");
    foreach (var (carts, capacity) in new[] { (5, 1.0), (7, 1.5), (9, 2.0) })
    {
        var engine = new RunEngine(data with { Cart = data.Cart with { Capacity = data.Cart.Capacity * capacity } }, new Loadout(data.Balance.Reference.Machines, carts, [], true));
        // Reaktion in Sekunden mit Streuung. Der Mutige geht erst knapp vor Schluss und schätzt die Zeit nur.
        foreach (var (name, slow, margin) in new[] { ("sicher", 0.35, 14.0), ("mutig", 0.35, 9), ("langsam", 0.8, 14), ("hält drauf", -1, 14) })
        {
            var results = Enumerable.Range(0, runs).AsParallel().Select(i => PlayHorn(engine, (ulong)i, slow, margin)).ToArray();
            var won = results.Average(r => r.Won ? 1.0 : 0);
            Console.WriteLine($"| {carts} | {engine.Data.Cart.Capacity:0} | {name} | {margin:0} | {100 * won:0} % | {results.Average(r => r.Chamber):0} | {results.Average(r => r.FlightSeconds ?? 0):0} s |");
            if (carts == 7)
            {
                var (least, most) = name switch { "sicher" => (0.7, 1.0), "mutig" => (0.7, 1.0), "langsam" => (0.25, 1.0), _ => (0.0, 0.05) };
                Goal(won >= least && won <= most, $"{name} schafft das Finale in {100 * won:0} % (Ziel {100 * least:0} bis {100 * most:0} %)");
            }
        }
    }

    void Goal(bool ok, string message)
    {
        if (!ok)
        {
            failed.Add($"Finale: {message}");
        }
    }
}

// Herausforderungen: immer dieselbe Nacht, deshalb viele Spielweisen statt vieler Nächte.
// Gold schaffen nur die besten Spielweisen, Bronze die meisten. Nichtstun reicht nicht für Silber.
void MeasureChallenges()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var workshop = new Workshop(giants[GameData.FirstGiant], giants);
    Console.WriteLine("\n| Herausforderung | bestes Ergebnis | bestes Zehntel | Mitte | vorsichtig | Nichtstun | Grenzen | Gold | Silber | Bronze |\n|---|---:|---:|---:|---:|---:|---|---:|---:|---:|");
    foreach (var challenge in giants[GameData.FirstGiant].Balance.Challenges)
    {
        var engine = workshop.Prepare(challenge.Profile(giants[GameData.FirstGiant]));
        double? Score(RunResult result) => challenge.Score(result);
        double?[] scores;
        double? careful, idle;
        if (challenge.Timed)
        {
            // Geübte schlagen genau im Takt und gehen, sobald es reicht. Das sind hier die kleinen Verzögerungen und verschiedene Fluchtzeiten.
            var tries = from slow in new[] { 0.15, 0.25, 0.35, 0.5 } from margin in Enumerable.Range(5, 26) from i in Enumerable.Range(0, 5) select (slow, margin, i);
            scores = [.. tries.AsParallel().Select(t => Score(PlayHorn(engine, (ulong)t.i, t.slow, t.margin)))];
            careful = Enumerable.Range(0, 20).Select(i => Score(PlayHorn(engine, (ulong)i, 0.8, 13))).Order().ElementAt(10);
            idle = Score(PlayHorn(engine, 1, -1, 14));
        }
        else
        {
            var plans = from limit in new[] { 60, 65, 70, 75, 80, 85, 90 } from at in new[] { 480.0, 540, 600, 660, 0 } from bell in new[] { false, true } from box in new[] { false, true } from pillow in new[] { 0.0, 200 }
                select new Plan(limit, bell, box, at, Pillow: pillow);
            scores = [.. plans.AsParallel().Select(p => Score(Play(engine, challenge.Seed, p)))];
            careful = new[] { 600.0, 660 }.Max(at => Score(Play(engine, challenge.Seed, new Plan(45, LeaveAt: at))));
            idle = Enumerable.Range(1, 10).Max(drills => Score(Play(engine, challenge.Seed, new Plan(double.PositiveInfinity, Drills: drills))));
        }

        var made = scores.OfType<double>().Order(Comparer<double>.Create((a, b) => challenge.Beats(a, b) ? -1 : challenge.Beats(b, a) ? 1 : 0)).ToArray();
        double Share(Medal medal) => scores.Count(s => s is { } value && challenge.MedalFor(value) <= medal) / (double)scores.Length;
        Console.WriteLine($"| {challenge.Key} | {made[0]:0.#} | {made[made.Length / 10]:0.#} | {made[made.Length / 2]:0.#} | {careful:0.#} | {idle:0.#} | {string.Join(" / ", challenge.Medals)} | {100 * Share(Medal.Gold):0} % | {100 * Share(Medal.Silver):0} % | {100 * Share(Medal.Bronze):0} % |");
        Goal(Share(Medal.Gold) is >= 0.02 and <= 0.25, $"{challenge.Key}: Gold in {100 * Share(Medal.Gold):0} % (Ziel 2 bis 25 %)");
        Goal(Share(Medal.Silver) is >= 0.25 and <= 0.7, $"{challenge.Key}: Silber in {100 * Share(Medal.Silver):0} % (Ziel 25 bis 70 %)");
        Goal(Share(Medal.Bronze) is >= 0.55 and < 1, $"{challenge.Key}: Bronze in {100 * Share(Medal.Bronze):0} % (Ziel 55 bis 99 %)");
        Goal(idle is not { } lazy || challenge.MedalFor(lazy) > Medal.Silver, $"{challenge.Key}: Nichtstun reicht für Silber");
    }

    void Goal(bool ok, string message)
    {
        if (!ok)
        {
            failed.Add($"Herausforderung {message}");
        }
    }
}

// Rückzug in letzter Sekunde: Wer bis kurz vor dem Morgen wartet, darf damit nicht besser fahren als wer rechtzeitig geht.
// Dazu, wie viel im Rückzug liegen bleibt.
void MeasureLate()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var stock = giants[GameData.FirstGiant].Balance.Reference;
    double[] times = [480, 540, 600, 645, 689, 0];
    Console.WriteLine($"\n| Riese, Ausrüstung | {string.Join(" | ", times.Select(t => t > 0 ? $"Rückzug {t}" : "bleiben"))} | bleibt liegen |\n|---|{string.Concat(times.Select(_ => "---:|"))}---:|");
    foreach (var (key, data) in giants)
    {
        foreach (var (stage, carts) in new[] { ("früh", 3), ("mehr Wagen", 7) })
        {
            var engine = new RunEngine(data.WithZones([.. data.Balance.Zones]), new Loadout(stock.Machines, carts, ["glocke"]));
            var gold = times.Select(at => new[] { 65, 75, 85 }.Select(limit => (Limit: limit, Measure($"spät {stage}, {limit}, {at}", engine, carts, key, new Plan(limit, LeaveAt: at)).Gold)).MaxBy(r => r.Gold)).ToArray();
            var best = Enumerable.Range(0, 5).MaxBy(i => gold[i].Gold);
            var left = Enumerable.Range(0, runs).AsParallel().Select(i => Play(engine, (ulong)i, new Plan(gold[best].Limit, LeaveAt: times[best]))).ToArray();
            var share = left.Sum(r => r.Left) / left.Sum(r => r.Left + r.Secured - r.Bonus);
            Console.WriteLine($"| {key}, {stage} | {string.Join(" | ", gold.Select(g => $"{100 * g.Gold / gold[best].Gold:0} % ({g.Limit})"))} | {100 * share:0} % |");
            if (gold[4].Gold > 0.97 * gold[best].Gold)
            {
                failed.Add($"{key}, {stage}: Der Rückzug in letzter Sekunde bringt {100 * gold[4].Gold / gold[best].Gold:0} % (höchstens 97 %)");
            }

            // Zu Ilse und Orm kommt niemand mit drei Wagen, dort zählt vor allem der ganze Weg (Teil „weg“).
            var most = carts > 3 ? 0.1 : key == GameData.FirstGiant ? 0.32 : 0.45;
            if (share > most)
            {
                failed.Add($"{key}, {stage}: Beim Rückzug bleiben {100 * share:0} % liegen (höchstens {100 * most:0} %)");
            }
        }
    }
}

// Unruhige Nächte mit allem, was man nach dem Horn hat: Jede Stufe bringt mehr, will aber leiser gespielt werden, und ihr Ziel ist nicht geschenkt.
void MeasureRestless()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var first = giants[GameData.FirstGiant];
    var workshop = new Workshop(first, giants);
    var everything = first.Balance.Challenges.First(c => c.Everything).Profile(first) with { Giant = "orm", Restless = first.Balance.Restless.Count, Mood = null };
    Console.WriteLine("\n| Stufe | Bohrgrenze | gesichert | Erwachen | Ziel | geschafft | Nichtstun schafft es |\n|---|---:|---:|---:|---:|---:|---:|");
    foreach (var level in Enumerable.Range(0, first.Balance.Restless.Count + 1))
    {
        var engine = workshop.Prepare(everything with { Level = level });
        var nights = new[] { 55, 65, 75, 85 }.SelectMany(limit => new[] { 540.0, 600 }.Select(at => new Plan(limit, true, true, at, Potion: 420, Feather: 250)))
            .Select(plan => (Plan: plan, Results: Enumerable.Range(0, runs).AsParallel().Select(i => Play(engine, (ulong)i, plan)).ToArray())).MaxBy(n => n.Results.Average(r => r.Secured));
        var goal = level == 0 ? 0 : first.Balance.Restless[level - 1].Goal;
        double Made(IEnumerable<RunResult> results) => results.Average(r => r.Secured >= goal ? 1.0 : 0);
        var idle = Enumerable.Range(1, 6).Max(drills => Made(Enumerable.Range(0, runs).AsParallel().Select(i => Play(engine, (ulong)i, new Plan(double.PositiveInfinity, Drills: drills))).ToArray()));
        Console.WriteLine($"| {level} | {nights.Plan.Limit} | {nights.Results.Average(r => r.Secured):0} | {100.0 * nights.Results.Count(r => r.Reason == EndReason.Woke) / runs:0} % | {goal:0} | {100 * Made(nights.Results):0} % | {100 * idle:0} % |");
        if (level > 0 && Made(nights.Results) is < 0.35 or > 0.85)
        {
            failed.Add($"Unruhige Nächte, Stufe {level}: Ziel in {100 * Made(nights.Results):0} % geschafft (Ziel 35 bis 85 %)");
        }

        if (level > 0 && idle > 0.15)
        {
            failed.Add($"Unruhige Nächte, Stufe {level}: Nichtstun schafft das Ziel in {100 * idle:0} % (höchstens 15 %)");
        }
    }
}

// Nacht des Tages: jede Ausrüstung auf jedem Riesen, über viele Startwerte und alle Launen.
void MeasureDaily()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var first = giants[GameData.FirstGiant];
    var workshop = new Workshop(first, giants);
    Console.WriteLine("\n| Ausrüstung | Riese | bestes Zehntel | bestes Viertel | Mitte | unteres Viertel | Grenzen | Gold | Silber | Bronze |\n|---:|---|---:|---:|---:|---:|---|---:|---:|---:|");
    foreach (var (kit, number) in first.Balance.Daily.Select((k, i) => (k, i + 1)))
    {
        foreach (var (giant, data) in giants)
        {
            var nights = Enumerable.Range(0, Math.Max(40, runs)).Select(i => new Challenge("tag", (ulong)(20270101 + i), giant, data.Moods[i % data.Moods.Count].Key, kit.Machines, kit.Carts, kit.Tools, kit.Zones, kit.Upgrades, kit.Medals[giant])).ToArray();
            var plans = new[] { 60, 70, 80 }.SelectMany(limit => new[] { 540.0, 630 }.Select(at => new Plan(limit, true, true, at, Potion: 420, Feather: 250))).ToArray();
            var gold = nights.AsParallel().SelectMany(n => plans.Select(p => Play(workshop.Prepare(n.Profile(first)), n.Seed, p).Secured)).OrderDescending().ToArray();
            double Share(int medal) => gold.Count(g => g >= kit.Medals[giant][medal]) / (double)gold.Length;
            Console.WriteLine($"| {number} | {giant} | {gold[gold.Length / 10]:0} | {gold[gold.Length / 4]:0} | {gold[gold.Length / 2]:0} | {gold[gold.Length * 3 / 4]:0} | {string.Join(" / ", kit.Medals[giant])} | {100 * Share(0):0} % | {100 * Share(1):0} % | {100 * Share(2):0} % |");
            if (Share(0) is < 0.05 or > 0.25 || Share(1) is < 0.3 or > 0.7 || Share(2) is < 0.6 or > 0.97)
            {
                failed.Add($"Nacht des Tages {number} auf {giant}: Gold {100 * Share(0):0} %, Silber {100 * Share(1):0} %, Bronze {100 * Share(2):0} % (Ziel 5 bis 25, 30 bis 70, 60 bis 97 %)");
            }
        }
    }
}

// Der ganze Weg im fertigen Spiel, bis alles gekauft ist, mit dem Kletterseil unterwegs.
void MeasureWay()
{
    var giants = GameData.LoadAll(name => File.ReadAllText(Path.Combine(folder, name)), true);
    var data = giants[GameData.FirstGiant];
    // Der ganze Weg: nach jeder Nacht das Billigste, zuletzt das Kletterseil. Workshop-Zeit wie im Rechenmodell.
    var full = new Workshop(data, giants);
    var goods = data.Machines.Keys.Append(data.Cart.Key).Concat(data.Tools.Keys).Concat(data.Balance.ZoneOffers.Select(z => z.Key)).Concat(data.Upgrades.Values.Where(u => u.Branch != "schmuck").Select(u => u.Key)).Concat(data.Balance.Giants.Select(g => g.Key)).Append(data.Balance.Finale.Key).Append(data.Balance.Horn!.Key).ToArray();
    Console.WriteLine("\n| Spieler | Ilse ab Nacht | Orm ab Nacht | Nächte bis zum Seil | Stunden | gekaufte Verbesserungen beim Seil | Nächte bis alles gekauft ist | Stunden |\n|---|---:|---:|---:|---:|---:|---:|---:|");
    foreach (var (name, plan) in new[] { ("mutig", new Plan(65, true, true, 600, Potion: 480, Feather: 250, Hunt: 3)), ("vorsichtig", new Plan(50, true, true, 600, Potion: 480, Feather: 250, Hunt: 2)) })
    {
        var ways = Enumerable.Range(0, 24).AsParallel().Select(seed => Way(plan, (ulong)seed * 1000, seed == 0 && name == "mutig")).ToArray();
        var (hours, all) = (ways.Average(w => w.Hours), ways.Average(w => w.AllHours));
        Console.WriteLine($"| {name} | {ways.Average(w => w.Second):0.0} | {ways.Average(w => w.Third):0.0} | {ways.Average(w => w.Nights):0.0} | {hours:0.0} | {ways.Average(w => w.Upgrades):0} | {ways.Average(w => w.All):0.0} | {all:0.0} |");
        Goal(ways.Average(w => w.Second) is >= 6 and <= 10, $"{name}: Der Weg zur zweiten Riesin ist nach {ways.Average(w => w.Second):0.0} Nächten offen (Ziel 6 bis 10)");
        Goal(ways.Average(w => w.Third) is >= 13 and <= 21, $"{name}: Der Weg zu Orm ist nach {ways.Average(w => w.Third):0.0} Nächten offen (Ziel 13 bis 21)");
        Goal(all is >= 2.75 and <= 5, $"{name}: {all:0.0} Stunden, bis alles gekauft ist (Ziel 2,75 bis 5)");
        // Was beim Abzug oben bleibt, in den Nächten, wie sie wirklich kommen: mit den Wagen, die er bis dahin gekauft hat. Wacht er auf, ist das Liegengebliebene die Strafe und zählt nicht.
        var left = new[] { (1, 1), (2, 2), (3, 5), (6, 10), (11, 80) }.Select(n => (Nights: n, Share: ways.Sum(w => w.Left[(n.Item1 - 1)..Math.Min(80, n.Item2)].Sum()) / ways.Sum(w => w.Mined[(n.Item1 - 1)..Math.Min(80, n.Item2)].Sum()))).ToArray();
        Console.WriteLine($"{name}, bleibt liegen: {string.Join(", ", left.Select(l => $"Nacht {l.Nights.Item1} bis {l.Nights.Item2} {100 * l.Share:0} %"))}");
        Goal(left.Skip(2).All(l => l.Share <= 0.2), $"{name}: Ab der dritten Nacht bleiben bis zu {100 * left.Skip(2).Max(l => l.Share):0} % liegen (höchstens 20 %)");
        Goal(hours <= 0.85 * all, $"{name}: Das Kletterseil kommt erst nach {100 * hours / all:0} % des Wegs (höchstens 85 %), vom Augenbereich hat man dann wenig");
    }

    (double Nights, double Hours, double Upgrades, double All, double AllHours, double Second, double Third, double[] Left, double[] Mined) Way(Plan plan, ulong seed, bool tell)
    {
        var p = full.NewProfile();
        var (left, mined) = (new double[80], new double[80]);
        double minutes = 0, nights = 0, hours = 0, upgrades = 0, second = 0, third = 0;
        while (p.Runs < 80 && goods.Any(w => full.Check(p, w) != Offer.Owned))
        {
            // Herzsteine sucht er erst, wenn der nächste Kauf welche braucht.
            var needs = goods.Any(w => full.Check(p, w) == Offer.TooExpensive && full.Hearts(w) > p.Hearts);
            var result = Play(full.Prepare(p), seed + (ulong)p.Runs, needs && p.Runs >= 5 ? plan : plan with { Hunt = 0 }, p.Runs == 0);
            minutes += (result.Seconds + Overhead) / 60;
            (left[p.Runs], mined[p.Runs]) = result.Reason == EndReason.Retreat || p.Runs == 0 ? (result.Left, result.Left + result.Secured - result.Bonus) : (0, 0);
            p = full.AfterNight(p, result, seed + (ulong)p.Runs);
            var bought = new List<string>();
            while (goods.Where(w => full.Check(p, w) == Offer.Available).MinBy(w => full.Price(p, w)) is { } ware)
            {
                p = full.Buy(p, ware);
                bought.Add(ware);
                second = second == 0 && p.Giants is not null ? p.Runs : second;
                third = ware == "orm" ? p.Runs : third;
                if (ware == data.Balance.Finale.Key)
                {
                    (nights, hours, upgrades) = (p.Runs, minutes / 60, p.Upgrades.Count);
                }
            }

            if (tell)
            {
                Console.WriteLine($"Nacht {p.Runs}, Minute {minutes:0}: {result.Secured:0} Gold, {result.Hearts} Herzsteine, {result.Reason}, bleibt {p.Gold:0} und {p.Hearts}, gekauft: {string.Join(", ", bought)}");
            }
        }

        return nights > 0 ? (nights, hours, upgrades, p.Runs, minutes / 60, second, third, left, mined) : (p.Runs, minutes / 60, p.Upgrades.Count, p.Runs, minutes / 60, second, third, left, mined);
    }

    void Goal(bool ok, string message)
    {
        if (!ok)
        {
            failed.Add($"Fertiges Spiel: {message}");
        }
    }
}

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

static double Rolls(RunEngine engine, ulong seed, Plan plan)
{
    var count = 0;
    Play(engine, seed, plan, false, () => count++);
    return count;
}

static RunResult PlayHorn(RunEngine engine, ulong seed, double slow, double margin)
{
    var state = engine.Start(seed, false);
    state = engine.Step(state, [new BlowHorn(0)]).State;
    double Off(string what, double size, long at) => StableHash.Range(seed, at, what, -size, size);
    var (digs, turn) = (false, 0L);
    var leave = margin + Off("bot.margin", 4, 0);
    while (state.Result is null)
    {
        var chamber = state.Chamber!;
        if (chamber.Open != digs && turn == 0)
        {
            turn = state.Tick + SimTime.ToTicks(Math.Max(0.1, slow + Off("bot.slow", 0.25, state.Tick)));
        }

        if (turn > 0 && state.Tick >= turn)
        {
            (digs, turn) = (chamber.Open, 0);
        }

        var left = SimTime.ToSeconds(state.Evacuation!.EndTick - state.Tick);
        state = engine.Step(state, chamber.LeaveTick is null && left <= leave ? [new Retreat(state.Tick)] : digs || slow < 0 ? [new Dig(state.Tick, Chamber.Zone)] : []).State;
    }

    return state.Result;
}

static RunResult Play(RunEngine engine, ulong seed, Plan plan, bool first = false, Action? rolled = null)
{
    var zones = engine.Data.Giant.Zones.Select(z => z.Key).ToArray();
    var state = engine.Start(seed, first);
    var commands = new List<Command>();
    var drilling = true;
    // Nach dem Umdrehen stellt er alles, was heruntergerutscht ist, nach ein paar Sekunden auf die neue Seite.
    var (slid, again, top) = (Array.Empty<string>(), 0L, "");
    while (state.Result is null)
    {
        commands.Clear();
        if (state.Tick == 0)
        {
            // Zwei Drittel der Maschinen und Wagen auf den Brustkorb, der Rest in die zuletzt geöffnete Zone.
            // Dass sich die Hand schließt, beachtet der Bot nicht. Ein Spieler holt aus ihr also mehr heraus.
            var index = 0;
            var own = (plan.Own ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(o => o.Split(':')).ToDictionary(o => o[0], o => int.Parse(o[1]));
            foreach (var (key, count) in engine.Loadout.Machines)
            {
                // Was es je Zone nur einmal gibt, kommt zuerst dorthin, wo auch die Bohrer stehen.
                commands.AddRange(Enumerable.Range(0, engine.Data.Machines[key].Switchable ? Math.Min(plan.Drills, count) : count).Select(i => new PlaceMachine(0, key,
                    engine.Data.Machines[key].Wedge ? "hand" : engine.Data.Machines[key].OnePerZone ? zones[own.Count == 0 || i > 1 ? (zones.Length - i) % zones.Length : i == 0 ? 0 : zones.Length - 1]
                        : own.Count == 0 ? ZoneFor(index++) : i < own.GetValueOrDefault(key) ? zones[^1] : zones[0])));
            }

            commands.AddRange(state.Carts.Select((c, i) => new SendCart(0, c.Id, own.Count == 0 ? ZoneFor(i) : i < own["wagen"] ? zones[^1] : zones[0])));
        }

        if (slid.Length > 0 && state.Tick >= again)
        {
            commands.AddRange(slid.Select(key => new PlaceMachine(state.Tick, key, top)));
            (slid, drilling) = ([], true);
        }

        if (plan.LeaveAt > 0 && state.Evacuation is null && SimTime.ToSeconds(state.Tick) >= plan.LeaveAt)
        {
            commands.Add(new Retreat(state.Tick));
        }

        // Die Elster darf sammeln, bis sie unruhig hüpft. Die Mücke fällt nach ein paar Sekunden auf. Wer nicht zuhört, beachtet beide nicht.
        if (plan.Limit < 1000 && state.Magpie is { } bird && bird.LeavesTick - state.Tick < SimTime.ToTicks(3))
        {
            commands.Add(new ShooMagpie(state.Tick));
        }

        if (plan.Limit < 1000 && state.Midge is { } midge && midge.BitesTick - state.Tick < SimTime.ToTicks(6))
        {
            commands.Add(new ShooMidge(state.Tick));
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
            // Wer Herzsteine sucht, geht nach der ersten Hälfte der Nacht bis kurz vor das Erwachen, bis er genug hat.
            var hearts = state.SecuredHearts + state.Hearts.Values.Sum() + state.Carts.Sum(c => c.Hearts);
            var hunts = hearts < plan.Hunt && SimTime.ToSeconds(state.Tick) > 240;
            var want = heard < (hunts ? Math.Max(plan.Limit, 92) : plan.Limit);
            if (want != drilling)
            {
                drilling = want;
                commands.AddRange(state.Machines.Where(m => engine.Data.Machines[m.Key].Switchable)
                    .Select(m => new SetDrill(state.Tick, m.Id, want)));
            }

            // Ist ein Keil zerbrochen, kommt der nächste in die Hand.
            if (state.ClosedZone is null && state.Machines.Any(m => m.Key == "klemmkeil") && state.Machines.All(m => m.Key != "klemmkeil" || !m.On) && engine.Remaining(state, "klemmkeil") > 0)
            {
                commands.Add(new PlaceMachine(state.Tick, "klemmkeil", "hand"));
            }

            if (plan.Pillow > 0 && SimTime.ToSeconds(state.Tick) > plan.Pillow && engine.UsesLeft(state, "kissen") > 0)
            {
                commands.Add(new UseTool(state.Tick, "kissen"));
            }

            if (plan.Bell && heard is > 20 and < 45 && engine.UsesLeft(state, "glocke") > 0 && state.Effects.Count == 0)
            {
                commands.Add(new UseTool(state.Tick, "glocke"));
            }
            else if (plan.Potion > 0 && heard > plan.Limit && SimTime.ToSeconds(state.Tick) > plan.Potion && engine.UsesLeft(state, "schlafmittel") > 0)
            {
                commands.Add(new UseTool(state.Tick, "schlafmittel"));
            }
            else if (plan.Feather > 0 && drilling && state.Veins.Count == 0 && state.Giant.Omens.Count == 0 && engine.UsesLeft(state, "feder") > 0
                && state.Unsecured[zones[0]] + state.Crystals[zones[0]] > plan.Feather && SimTime.ToSeconds(state.Tick) > 60)
            {
                commands.Add(new UseTool(state.Tick, "feder", zones[0]));
            }
            else if (plan.Box && (heard > 90 || (plan.BoxFrom > 0 && heard > plan.Limit && SimTime.ToSeconds(state.Tick) > plan.BoxFrom)) && engine.UsesLeft(state, "spieluhr") > 0)
            {
                commands.Add(new UseTool(state.Tick, "spieluhr"));
            }
        }

        var step = engine.Step(state, commands);
        state = step.State;
        if (step.Events.OfType<Rolled>().FirstOrDefault() is { } roll)
        {
            rolled?.Invoke();
            (slid, again, top) = ([.. roll.Slid.Select(m => m.Key)], state.Tick + SimTime.ToTicks(4), roll.OnTop);
        }
    }

    return state.Result;

    string ZoneFor(int i) => zones[i % 3 == 2 ? zones.Length - 1 : 0];
}

/// <summary>Strategie eines Bots.</summary>
/// <param name="Limit">Bis zu dieser Unruhe laufen die Bohrer.</param>
/// <param name="LeaveAt">Sekunde des leisen Rückzugs, 0 heißt bleiben.</param>
/// <param name="Drills">Höchstens so viele Bohrer aufstellen.</param>
/// <param name="Potion">Ab dieser Sekunde nimmt er das Schlafmittel, sobald seine Grenze erreicht ist. 0 heißt nie.</param>
/// <param name="Feather">Benutzt die Feder, sobald auf dem Brustkorb so viel liegt, denn die Sammler holen einen Teil davon ohne Wagen. 0 heißt nie.</param>
/// <param name="Own">So viele Maschinen und Wagen gehören in die zuletzt geöffnete Zone („hacke:2 wagen:1“), alle anderen auf den Brustkorb. Leer heißt, von allem ein Drittel.</param>
/// <param name="Pillow">Legt ab dieser Sekunde das Kissen hin. 0 heißt nie.</param>
/// <param name="BoxFrom">Ab dieser Sekunde nimmt er die Spieluhr schon an seiner Grenze, sonst erst kurz vor dem Erwachen.</param>
/// <param name="Hunt">So viele Herzsteine sucht er in der Schwelle.</param>
internal sealed record Plan(double Limit, bool Bell = false, bool Box = false, double LeaveAt = 0, int Drills = int.MaxValue,
    double Potion = 0, double Feather = 0, int Hunt = 0, string? Own = null, double Pillow = 0, double BoxFrom = 0);
