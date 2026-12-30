namespace SleepingGiant.Core.Mining;

/// <summary>Eine gesetzte Maschine. Die Nummer wird in einem Lauf nie zweimal vergeben.</summary>
/// <param name="Held">So oft hat ein Keil die Hand schon offen gehalten.</param>
public sealed record Machine(int Id, string Key, string ZoneKey, bool On, int Held = 0);
