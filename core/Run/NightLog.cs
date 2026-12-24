using System.Text.Json;
using System.Text.Json.Serialization;
using SleepingGiant.Core.Meta;

namespace SleepingGiant.Core.Run;

/// <summary>Eine Taste, die über viele Schritte gehalten wurde: <see cref="Dig"/> von <paramref name="Tick"/> bis <paramref name="Last"/>.</summary>
public sealed record DigSpan(long Tick, long Last, string ZoneKey) : Command(Tick);

/// <summary>
/// Protokoll einer Nacht: Startwert, Spielstand vorher und alle Befehle. Daraus lässt sich die Nacht genau nachspielen,
/// solange <see cref="Data"/> zu den Spieldaten passt. Enthält nichts über den Spieler oder seinen Rechner.
/// </summary>
/// <param name="Game">Fassung des Spiels.</param>
/// <param name="Data">Prüfsumme der Spieldaten.</param>
/// <param name="Ticks">So viele Schritte hat die Nacht gedauert.</param>
/// <param name="Result">Abrechnung, null heißt mitten in der Nacht beendet.</param>
/// <param name="Challenge">Schlüssel der Herausforderung, null in einer gewöhnlichen Nacht.</param>
public sealed record NightLog(
    string Game, string Data, ulong Seed, Profile Profile, long Ticks, RunResult? Result, IReadOnlyList<Command> Commands, string? Challenge = null)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Save() => JsonSerializer.Serialize(this, Json);

    /// <exception cref="InvalidDataException">Das Protokoll ist beschädigt.</exception>
    public static NightLog Load(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<NightLog>(json, Json) ?? throw new InvalidDataException("Protokoll ist leer.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            throw new InvalidDataException("Protokoll ist beschädigt.", e);
        }
    }

    /// <summary>Hängt die Befehle eines Schritts an. Gehaltenes Hacken wird zu einem Eintrag zusammengefasst.</summary>
    public static void Append(List<Command> log, long tick, IEnumerable<Command> commands)
    {
        foreach (var command in commands)
        {
            if (command is not Dig dig)
            {
                log.Add(command with { Tick = tick });
                continue;
            }

            var last = log.FindLastIndex(c => c is DigSpan);
            if (last >= 0 && log[last] is DigSpan span && span.Last == tick - 1 && span.ZoneKey == dig.ZoneKey)
            {
                log[last] = span with { Last = tick };
            }
            else
            {
                log.Add(new DigSpan(tick, tick, dig.ZoneKey));
            }
        }
    }

    /// <summary>Spielt die Nacht nach und gibt jeden Schritt zurück.</summary>
    public IEnumerable<RunStep> Replay(GameData data)
    {
        var engine = new Workshop(data).Prepare(Profile);
        var state = engine.Start(Seed, Profile.Runs == 0);
        var byTick = Commands.Where(c => c is not DigSpan).ToLookup(c => c.Tick);
        var digs = Commands.OfType<DigSpan>().ToArray();
        while (state.Tick < Ticks && state.Result is null)
        {
            var tick = state.Tick;
            var step = engine.Step(state, [.. byTick[tick], .. digs.Where(d => d.Tick <= tick && tick <= d.Last).Select(d => new Dig(tick, d.ZoneKey))]);
            state = step.State;
            yield return step;
        }
    }
}
