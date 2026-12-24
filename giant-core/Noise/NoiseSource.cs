namespace GiantCore.Noise;

/// <summary>Körperzone. <see cref="Noise"/> verstärkt Lärm, <see cref="TwitchWeight"/> sagt, wie oft sie im Vergleich zuckt.</summary>
/// <param name="Side">„vorn“ oder „hinten“: Nur zu erreichen, wenn der Riese so liegt. Null heißt, sie ist immer da.</param>
public sealed record Zone(string Key, double Noise, double TwitchWeight, string? Side = null)
{
    public const string Front = "vorn", Back = "hinten";

    /// <summary>Liegt der Riese gerade auf dieser Zone? Am Anfang der Nacht liegt er auf dem Rücken.</summary>
    public bool IsHidden(bool turned) => Side is not null && Side == (turned ? Front : Back);
}

/// <summary>Eine Lärmquelle in einer Zone, Lärm pro Sekunde. Woher der Lärm kommt, weiß GiantCore nicht.</summary>
public sealed record NoiseSource(string ZoneKey, double PerSecond);

public static class ZoneAmplifier
{
    /// <summary>Summe aller Quellen, jede mit dem Faktor ihrer Zone verstärkt.</summary>
    public static double Total(GiantDefinition def, IEnumerable<NoiseSource> sources) =>
        sources.Sum(s => s.PerSecond * (def.Zones.FirstOrDefault(z => z.Key == s.ZoneKey)
            ?? throw new ArgumentException($"Riese '{def.Key}' hat keine Zone '{s.ZoneKey}'.", nameof(sources))).Noise);
}
