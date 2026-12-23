namespace SleepingGiant.Core.Mining;

/// <summary>Eine gesetzte Maschine. Die Nummer wird in einem Lauf nie zweimal vergeben.</summary>
public sealed record Machine(int Id, string Key, string ZoneKey, bool On);
