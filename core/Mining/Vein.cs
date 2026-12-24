namespace SleepingGiant.Core.Mining;

/// <summary>Regel für Adern: Jedes Zucken legt eine frei. Solange sie offen ist, bringt der Abbau in ihrer Zone mehr.</summary>
public sealed record VeinRule(double Seconds, double Yield);

/// <summary>
/// Regel für Kristalle: Ein Teil des Abbaus ist Kristall und so viel mehr wert als Gold. Den Anteil gibt die Schlafphase vor
/// (<c>crystals</c> beim Riesen), er wächst über <see cref="RampSeconds"/> von null auf den vollen Wert.
/// In einer Kristallader ist er immer mindestens <see cref="VeinShare"/>.
/// </summary>
public sealed record CrystalRule(double Value, double RampSeconds, double VeinShare)
{
    internal double DepthAt(long tick) => RampSeconds > 0 ? Math.Min(1, GiantCore.SimTime.ToSeconds(tick) / RampSeconds) : 1;
}

/// <summary>Freigelegte Ader, offen bis <see cref="EndTick"/>. Eine Kristallader bringt nicht mehr, aber Wertvolleres.</summary>
public sealed record Vein(int Id, string ZoneKey, long EndTick, bool IsCrystal = false);
