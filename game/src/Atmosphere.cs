using Godot;

namespace SleepingGiant;

/// <summary>Nebel in der Ferne und der Schein um Lichter. Vergleich, Zeiten und Entscheidung: docs/vergleich/stimmung.md.</summary>
public static class Atmosphere
{
    private static Godot.Environment? s_world;

    /// <summary>Schein um Laternen und Sternschnuppe, aus den Einstellungen. Ohne Angabe aus, er kostet auf schwachen Rechnern viel.</summary>
    public static bool Glow { get; private set; }

    public static void SetGlow(bool on)
    {
        Glow = on;
        Look.Shine();
        if (s_world is { } world && GodotObject.IsInstanceValid(world))
        {
            world.GlowEnabled = on;
        }
    }

    /// <summary>Richtet die Welt der gerade geladenen Szene ein.</summary>
    public static void Bind(Godot.Environment world)
    {
        s_world = world;
        // Nebel nur in die Tiefe: Er beginnt hinter dem Riesen und lässt Berge und Waldrand zurücktreten. Der Himmel nimmt ihn nicht an.
        (world.FogEnabled, world.FogMode, world.FogDepthBegin, world.FogDepthEnd, world.FogDepthCurve) = (true, Godot.Environment.FogModeEnum.Depth, 21, 34, 1);
        (world.FogLightColor, world.FogLightEnergy, world.FogDensity) = (new Color(0.15f, 0.19f, 0.33f), 1, 0.85f);
        // Nur was heller als Weiß ist, bekommt einen Schein. Laternen und Stern hebt Look.Shine darüber.
        (world.GlowHdrThreshold, world.GlowIntensity, world.GlowStrength, world.GlowBloom) = (1, 0.7f, 0.9f, 0);
        (world.GlowBlendMode, world.GlowEnabled) = (Godot.Environment.GlowBlendModeEnum.Additive, Glow);
    }
}
