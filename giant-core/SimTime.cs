namespace GiantCore;

/// <summary>Feste Schrittweite der Simulation (Konzept Abschnitt 3 und 6), unabhängig von der Bildrate.</summary>
public static class SimTime
{
    public const int TicksPerSecond = 10;
    public const double StepSeconds = 1.0 / TicksPerSecond;

    /// <summary>Rechnet Sekunden in Schritte um, mindestens einer.</summary>
    public static long ToTicks(double seconds) => Math.Max(1, (long)Math.Round(seconds * TicksPerSecond));

    public static double ToSeconds(long ticks) => (double)ticks / TicksPerSecond;
}
