using System.Collections.Generic;
using Godot;

namespace SleepingGiant;

/// <summary>PS1-Look: ersetzt die einfachen Materialien der Modelle und legt grobe Bildpunkte über das 3D-Bild.</summary>
public static class Look
{
    private static readonly Shader Surface = GD.Load<Shader>("res://shaders/spatial_welt_ps1.gdshader");
    private static readonly Dictionary<string, ShaderMaterial> Cache = [];

    /// <summary>Gruppe aller Ebenen mit groben Bildpunkten.</summary>
    public const string PixelGroup = "bildpunkte";

    // Ab hier ist es eine Lampe. Gold und Augen leuchten schwächer.
    private const float LampGlow = 0.7f;
    private static readonly List<(ShaderMaterial Material, bool Crystal, float Glow)> Glowing = [];
    private static readonly Color StarColor = new(0.80f, 0.97f, 1);

    /// <summary>Kopf der Sternschnuppe.</summary>
    public static readonly StandardMaterial3D Star = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = StarColor };

    /// <summary>Lädt ein Modell mit fertigen Materialien.</summary>
    public static Node3D Load(string model)
    {
        var node = GD.Load<PackedScene>($"res://assets/modelle/{model}.glb").Instantiate<Node3D>();
        foreach (var child in node.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)child;
            for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D flat)
                {
                    mesh.SetSurfaceOverrideMaterial(i, flat.AlbedoTexture is { } painted
                        ? Painted(painted, Glow(child.Name))
                        : Material(flat.ResourceName, flat.AlbedoColor));
                }
            }
        }

        return node;
    }

    /// <summary>Wie stark ein gemaltes Teil von selbst leuchtet. Entscheidet der Name aus Blockbench.</summary>
    private static float Glow(string part) => part switch
    {
        _ when part.StartsWith("Auge") => 0.3f,
        _ when part.StartsWith("Gold") || part.StartsWith("Ladung") => 0.22f,
        _ when part.StartsWith("Glut") || part.StartsWith("Licht") => 0.8f,
        _ => 0,
    };

    /// <summary>Zieht das Leuchten nach, wenn sich in <see cref="Atmosphere"/> etwas ändert.</summary>
    public static void Shine()
    {
        foreach (var (material, crystal, glow) in Glowing)
        {
            material.SetShaderParameter("glow", Shown(crystal, glow));
        }

        Star.AlbedoColor = Atmosphere.Has(Atmosphere.Glow) ? StarColor * 2.5f : StarColor;
    }

    /// <summary>Kristalle leuchten mit ihrer Probe stärker, Lampen werden mit Glow heller als Weiß, sonst bekämen sie keinen Schein.</summary>
    private static float Shown(bool crystal, float glow) =>
        crystal && Atmosphere.Has(Atmosphere.Crystals) ? 0.9f : glow >= LampGlow && Atmosphere.Has(Atmosphere.Glow) ? glow * 3 : glow;

    private static void SetGlow(ShaderMaterial material, bool crystal, float glow)
    {
        material.SetShaderParameter("glow", Shown(crystal, glow));
        if (glow > 0)
        {
            Glowing.Add((material, crystal, glow));
        }
    }

    /// <summary>Material mit gemalter Textur aus Blockbench.</summary>
    public static ShaderMaterial Painted(Texture2D texture, float glow = 0)
    {
        var key = $"{texture.GetInstanceId()} {glow}";
        if (Cache.TryGetValue(key, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = Surface };
        material.SetShaderParameter("painted", texture);
        material.SetShaderParameter("grain", 0f);
        material.SetShaderParameter("patches", 0f);
        SetGlow(material, false, glow);
        return Cache[key] = material;
    }

    /// <summary>Material zu einem Farbnamen, für einfarbige Teile ohne Textur.</summary>
    public static ShaderMaterial Material(string name, Color color)
    {
        if (Cache.TryGetValue(name, out var known))
        {
            return known;
        }

        var (scale, grain, patches, glow) = name switch
        {
            "hose" => (new Vector3(11, 30, 30), 0.24f, 0.35f, 0f),
            "moos" or "nadel" or "gras" => (new Vector3(21, 21, 21), 0.5f, 0.35f, 0f),
            "boden" => (new Vector3(6, 6, 6), 0.3f, 0.5f, 0f),
            "holz" => (new Vector3(4, 26, 26), 0.4f, 0.2f, 0f),
            "schwarz" or "ferne" => (Vector3.One, 0f, 0f, 0f),
            "gold" => (new Vector3(16, 16, 16), 0.3f, 0.1f, 0.22f),
            "glut" => (new Vector3(16, 16, 16), 0.2f, 0f, 0.8f),
            "eulenauge" => (Vector3.One, 0f, 0f, 0.7f),
            "kristall" => (new Vector3(9, 9, 9), 0.35f, 0.1f, 0.22f),
            _ => (new Vector3(16, 16, 16), 0.22f, 0.15f, 0f),
        };
        var material = new ShaderMaterial { Shader = Surface };
        material.SetShaderParameter("albedo", color);
        material.SetShaderParameter("grain_scale", scale);
        material.SetShaderParameter("grain", grain);
        material.SetShaderParameter("patches", patches);
        SetGlow(material, name == "kristall", glow);
        return Cache[name] = material;
    }

    /// <summary>Büschel aus Kristallen, einen Meter breit. Steckt in Haufen und Wagen.</summary>
    public static Node3D Crystals()
    {
        var cluster = new Node3D();
        foreach (var (x, z, height, lean, turn) in new[]
                 {
                     (0f, 0f, 0.85f, 0.05f, 0f), (0.26f, 0.12f, 0.6f, 0.45f, 0.4f), (-0.27f, 0.10f, 0.65f, 0.5f, 2.8f),
                     (0.06f, 0.28f, 0.6f, 0.55f, -1.4f), (-0.10f, -0.26f, 0.7f, 0.45f, 1.7f),
                 })
        {
            // Gekippt in die Richtung, in der er vom Büschel weg steht.
            var axis = new Vector3(Mathf.Sin(-turn), 0, -Mathf.Cos(turn)).Normalized();
            cluster.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.2f, Height = height, RadialSegments = 5, Rings = 0 },
                MaterialOverride = Material("kristall", new Color(0.30f, 0.80f, 0.95f)),
                Transform = new Transform3D(new Basis(axis, lean), new Vector3(x, height * 0.4f, z)),
            });
        }

        cluster.AddChild(Atmosphere.CrystalLight());
        return cluster;
    }

    /// <summary>Ebene mit groben Bildpunkten. Liegt unter der Oberfläche, damit Schrift scharf bleibt.</summary>
    public static CanvasLayer Pixels()
    {
        var rect = new ColorRect
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/canvas_fx_ps1.gdshader") },
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var layer = new CanvasLayer { Layer = 0 };
        layer.AddChild(rect);
        layer.AddToGroup(PixelGroup);
        return layer;
    }
}
