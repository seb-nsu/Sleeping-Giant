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
/// <param name="Pull">Wie schnell er sich wieder beruhigt.</param>
/// <param name="Yield">Ertrag aller Maschinen und Hände.</param>
/// <param name="Rearm">Wie weit er sich beruhigen muss, bis er an derselben Schwelle wieder zuckt.</param>
/// <param name="Veins">Ertrag der Goldadern, die ein Zucken freilegt.</param>
/// <param name="DawnSeconds">Um so viele Sekunden verschiebt sich der leichte Morgenschlaf.</param>
/// <param name="Depth">Wie lange es dauert, bis die Kristalle ihren vollen Anteil haben.</param>
/// <param name="Hums">Wie oft er summt, falls er das tut.</param>
/// <param name="Turns">Wie leicht er sich umdreht, falls er das tut.</param>
public sealed record Mood(string Key, double CycleSeconds, double CycleHigh, double Dreams, double Crystals, double Noise, bool BreathHolds,
    double Pull = 1, double Yield = 1, double Rearm = 1, double Veins = 1, double DawnSeconds = 0, double Depth = 1, double Hums = 1, double Turns = 1);
