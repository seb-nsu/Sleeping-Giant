namespace GiantCore.Sleep;

/// <summary>Schlafzyklus: Der Ruhewert schwingt weich zwischen <see cref="Low"/> und <see cref="High"/> und beginnt unten.</summary>
public sealed record Cycle(double Seconds, double Low, double High)
{
    public double RestAt(long tick)
    {
        var turn = SimTime.ToSeconds(tick) / Seconds;
        return Low + (High - Low) * (1 - Math.Cos(2 * Math.PI * turn)) / 2;
    }
}
