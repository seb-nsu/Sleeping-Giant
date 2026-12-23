namespace SleepingGiant.Core.Mining;

/// <summary>Regel für Adern: Jedes Zucken legt eine frei. Solange sie offen ist, bringt der Abbau in ihrer Zone mehr.</summary>
public sealed record VeinRule(double Seconds, double Yield);

/// <summary>Freigelegte Ader, offen bis <see cref="EndTick"/>.</summary>
public sealed record Vein(int Id, string ZoneKey, long EndTick);
