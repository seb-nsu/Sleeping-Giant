using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>
/// Proben für mehr Stimmung, jede einzeln schaltbar und ohne Angabe aus. <c>-- --stimmung=atem,nebel</c> (oder <c>alle</c>) schaltet sie beim Start
/// ein, dazu wechseln F5 bis F9 im laufenden Spiel. Ohne <c>--stimmung</c> sind auch die Tasten ohne Wirkung. Was bleibt, entscheidet Sebastian.
/// Bilder und Zeiten: docs/vergleich/stimmung.md.
/// </summary>
public partial class Atmosphere : Node
{
    public const string Breath = "atem", Crystals = "kristalle", Fog = "nebel", Glow = "glow", Tone = "tonwert";

    /// <summary>Alle Proben in der Reihenfolge der Tasten F5 bis F9.</summary>
    public static readonly string[] Names = [Breath, Crystals, Fog, Glow, Tone];

    private const string Switch = "--stimmung";
    private const string CrystalLights = "kristalllicht";
    private static readonly HashSet<string> Active = [.. FromCommandLine()];
    private static Godot.Environment? s_world;

    public static bool Has(string name) => Active.Contains(name);

    /// <summary>Nur mit <c>--stimmung</c> auf der Kommandozeile, sonst null.</summary>
    public static Atmosphere? Keys() => OS.GetCmdlineUserArgs().Any(a => a == Switch || a.StartsWith(Switch + "=")) ? new Atmosphere() : null;

    public static void Set(SceneTree tree, string name, bool on)
    {
        if (on ? Active.Add(name) : Active.Remove(name))
        {
            Apply();
            tree.SetGroup(CrystalLights, Node3D.PropertyName.Visible, Has(Crystals));
        }
    }

    /// <summary>Die Welt der gerade geladenen Szene. Alles, was hier nicht eingeschaltet ist, bleibt wie im Spiel.</summary>
    public static void Bind(Godot.Environment world)
    {
        s_world = world;
        // Nebel nur in die Tiefe: Er beginnt hinter dem Riesen und lässt Berge und Waldrand zurücktreten. Der Himmel nimmt ihn nicht an.
        (world.FogMode, world.FogDepthBegin, world.FogDepthEnd, world.FogDepthCurve) = (Godot.Environment.FogModeEnum.Depth, 21, 34, 1);
        (world.FogLightColor, world.FogLightEnergy, world.FogDensity) = (new Color(0.15f, 0.19f, 0.33f), 1, 0.85f);
        // Nur was heller als Weiß ist, bekommt einen Schein. Laternen und Stern hebt Look.Shine darüber.
        (world.GlowHdrThreshold, world.GlowIntensity, world.GlowStrength, world.GlowBloom) = (1, 0.7f, 0.9f, 0);
        world.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
        Apply();
    }

    /// <summary>Licht in einem Kristallbüschel. Ohne die Probe unsichtbar und damit kostenlos.</summary>
    public static OmniLight3D CrystalLight()
    {
        var light = new OmniLight3D { Position = new Vector3(0, 0.9f, 0.6f), LightColor = new Color(0.35f, 0.85f, 1), LightEnergy = 0.9f, OmniRange = 0.9f, Visible = Has(Crystals) };
        light.AddToGroup(CrystalLights);
        return light;
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key && key.Keycode - Key.F5 is >= 0 and < 5 and var index)
        {
            Set(GetTree(), Names[index], !Has(Names[index]));
            GD.Print($"Stimmung: {(Active.Count == 0 ? "aus" : string.Join(", ", Names.Where(Has)))}");
        }
    }

    private static void Apply()
    {
        Look.Shine();
        if (s_world is not { } world || !IsInstanceValid(world))
        {
            return;
        }

        (world.FogEnabled, world.GlowEnabled) = (Has(Fog), Has(Glow));
        // Filmic hebt die Mitten an, deshalb etwas weniger Belichtung. Lichter laufen weich aus, statt hart abzuschneiden.
        (world.TonemapMode, world.TonemapWhite, world.TonemapExposure) = Has(Tone) ? (Godot.Environment.ToneMapper.Filmic, 1.6f, 0.86f) : (Godot.Environment.ToneMapper.Linear, 1, 1);
    }

    private static IEnumerable<string> FromCommandLine()
    {
        var wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(Switch + "="))?[(Switch.Length + 1)..].Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];
        foreach (var unknown in wanted.Except(Names).Where(n => n != "alle"))
        {
            GD.PushWarning($"Stimmung '{unknown}' gibt es nicht, nur alle, {string.Join(", ", Names)}");
        }

        return wanted.Contains("alle") ? Names : Names.Intersect(wanted);
    }
}
