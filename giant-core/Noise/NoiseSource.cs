namespace GiantCore.Noise;

/// <summary>Körperzone. <see cref="Noise"/> verstärkt Lärm, <see cref="TwitchWeight"/> sagt, wie oft sie im Vergleich zuckt.</summary>
public sealed record Zone(string Key, double Noise, double TwitchWeight);

/// <summary>Eine Lärmquelle in einer Zone, Lärm pro Sekunde. Woher der Lärm kommt, weiß GiantCore nicht.</summary>
public sealed record NoiseSource(string ZoneKey, double PerSecond);

public static class ZoneAmplifier
{
    /// <summary>Summe aller Quellen, jede mit dem Faktor ihrer Zone verstärkt.</summary>
    public static double Total(GiantDefinition def, IEnumerable<NoiseSource> sources) =>
        sources.Sum(s => s.PerSecond * (def.Zones.FirstOrDefault(z => z.Key == s.ZoneKey)
            ?? throw new ArgumentException($"Riese '{def.Key}' hat keine Zone '{s.ZoneKey}'.", nameof(sources))).Noise);
}
