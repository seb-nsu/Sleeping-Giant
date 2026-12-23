using GiantCore.Sleep;

namespace GiantCore.Tests;

internal static class Giants
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "giants");

    public static string BromJson => File.ReadAllText(Path.Combine(Folder, "brom.json"));

    public static GiantDefinition Brom => GiantDefinition.Parse(BromJson);

    /// <summary>Brom ohne Traumstöße, damit Tests einzelne Regeln ohne Zufall prüfen.</summary>
    public static GiantDefinition Dreamless => Brom with { Dream = Brom.Dream with { ChancePerSecond = 0 } };

    /// <summary>Brom ohne Träume, mit festem Ruhewert und rundem Zug zur Ruhe, unabhängig vom Balancing.</summary>
    public static GiantDefinition Flat(double rest) => Dreamless with { Cycle = new Cycle(120, rest, rest), Pull = 0.1 };

    public static TheoryData<string> AllKeys() =>
        new(Directory.GetFiles(Folder, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!));

    public static GiantDefinition Load(string key) =>
        GiantDefinition.Parse(File.ReadAllText(Path.Combine(Folder, key + ".json")));

    public static List<GiantStep> Run(GiantDefinition def, Func<long, double> noise, ulong seed, long ticks, SleepState? from = null)
    {
        var state = from ?? SleepState.Initial(def);
        var steps = new List<GiantStep>();
        for (long tick = 0; tick < ticks; tick++)
        {
            var step = Giant.Advance(state, def, new GiantInput(noise(tick)), seed, tick);
            steps.Add(step);
            state = step.State;
        }

        return steps;
    }
}
