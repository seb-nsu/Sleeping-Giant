namespace SleepingGiant.Core.Meta;

/// <summary>
/// Laune für eine Nacht, steht beim Riesen. Alle Zahlen sind Faktoren auf seine üblichen Werte.
/// </summary>
/// <param name="CycleSeconds">Länge der Schlafzyklen.</param>
/// <param name="CycleHigh">Oberster Ruhewert, darunter schläft er tiefer.</param>
/// <param name="Dreams">Häufigkeit der Traumstöße.</param>
/// <param name="Crystals">Anteil der Kristalle am Abbau.</param>
/// <param name="Noise">Wie laut ihm Lärm vorkommt.</param>
/// <param name="BreathHolds">Der Atem stockt die ganze Nacht und verrät deshalb nichts.</param>
public sealed record Mood(string Key, double CycleSeconds, double CycleHigh, double Dreams, double Crystals, double Noise, bool BreathHolds);
