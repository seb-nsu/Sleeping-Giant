namespace SleepingGiant.Core.Meta;

/// <summary>
/// Stufe der unruhigen Nächte: das Ziel fürs Gold, wenn das Horn geschafft ist. Der Zugang kostet einmal <see cref="Cost"/>. Wer in einer Nacht
/// <see cref="Goal"/> sichert, bekommt die Trophäe und darf die nächste Stufe kaufen.
/// </summary>
/// <param name="Noise">Aller Lärm zählt so viel mehr.</param>
/// <param name="Yield">So viel mehr ist alles wert, was sich löst.</param>
public sealed record RestlessLevel(string Key, double Cost, double Noise, double Yield, double Goal);
