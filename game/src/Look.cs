using System.Collections.Generic;
using Godot;

namespace SleepingGiant;

/// <summary>PS1-Look: ersetzt die einfachen Materialien der Modelle und legt grobe Bildpunkte über das 3D-Bild.</summary>
public static class Look
{
    private static readonly Shader Surface = GD.Load<Shader>("res://shaders/spatial_welt_ps1.gdshader");
    private static readonly Dictionary<string, ShaderMaterial> Cache = [];

    // Modelle bleiben geladen, samt Netzen und Materialien. Räumt .NET eines davon weg, während Godot es gerade wieder braucht,
    // meldet Godot manchmal „Handle is not initialized“. Außerdem beginnt so jede weitere Nacht schneller.
    private static readonly Dictionary<string, PackedScene> Scenes = [];
    private static readonly List<Resource> Kept = [];

    /// <summary>Gruppe aller Ebenen mit groben Bildpunkten.</summary>
    public const string PixelGroup = "bildpunkte";

    // Lampen leuchten genau so stark. Kristalle sind heller, Gold und Augen schwächer, alle drei bekommen keinen Schein.
    private const float LampGlow = 0.8f;
    private static readonly List<(ShaderMaterial Material, float Glow)> Glowing = [];
    private static readonly Color StarColor = new(0.80f, 0.97f, 1);

    /// <summary>Kopf der Sternschnuppe.</summary>
    public static readonly StandardMaterial3D Star = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = StarColor };

    /// <summary>Lädt ein Modell mit fertigen Materialien.</summary>
    /// <param name="gilded">Ganz aus Gold, für die gekaufte Pracht.</param>
    public static Node3D Load(string model, bool gilded = false)
    {
        var first = !Scenes.TryGetValue(model, out var scene);
        scene ??= Scenes[model] = GD.Load<PackedScene>($"res://assets/modelle/{model}.glb");
        var node = scene.Instantiate<Node3D>();
        foreach (var child in node.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)child;
            if (first)
            {
                Kept.Add(mesh.Mesh);
            }

            for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D flat)
                {
                    if (first)
                    {
                        Kept.Add(flat);
                    }

                    mesh.SetSurfaceOverrideMaterial(i, flat.AlbedoTexture is { } painted
                        ? Painted(painted, gilded ? Mathf.Max(0.12f, Glow(child.Name)) : Glow(child.Name), gilded)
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
        _ when part.StartsWith("Glut") || part.StartsWith("Licht") => LampGlow,
        _ => 0,
    };

    /// <summary>Zieht das Leuchten nach, wenn sich <see cref="Atmosphere.Glow"/> ändert.</summary>
    public static void Shine()
    {
        foreach (var (material, glow) in Glowing)
        {
            material.SetShaderParameter("glow", Shown(glow));
        }

        Star.AlbedoColor = Atmosphere.Glow ? StarColor * 2.5f : StarColor;
    }

    /// <summary>Lampen werden mit Schein heller als Weiß, sonst bekämen sie keinen Schein.</summary>
    private static float Shown(float glow) => Atmosphere.Glow && glow == LampGlow ? glow * 3 : glow;

    private static void SetGlow(ShaderMaterial material, float glow)
    {
        material.SetShaderParameter("glow", Shown(glow));
        if (glow > 0)
        {
            Glowing.Add((material, glow));
        }
    }

    /// <summary>Material mit gemalter Textur aus Blockbench.</summary>
    public static ShaderMaterial Painted(Texture2D texture, float glow = 0, bool gilded = false)
    {
        var key = $"{texture.GetInstanceId()} {glow} {gilded}";
        if (Cache.TryGetValue(key, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = Surface };
        material.SetShaderParameter("painted", texture);
        material.SetShaderParameter("gilt", gilded ? 0.85f : 0f);
        material.SetShaderParameter("grain", 0f);
        material.SetShaderParameter("patches", 0f);
        SetGlow(material, glow);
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
            "note" => (Vector3.One, 0f, 0f, 0.6f),
            "wolke" => (new Vector3(5, 5, 5), 0.12f, 0.25f, 0f),
            "kristall" => (new Vector3(9, 9, 9), 0.35f, 0.1f, 0.9f),
            _ => (new Vector3(16, 16, 16), 0.22f, 0.15f, 0f),
        };
        var material = new ShaderMaterial { Shader = Surface };
        material.SetShaderParameter("albedo", color);
        material.SetShaderParameter("grain_scale", scale);
        material.SetShaderParameter("grain", grain);
        material.SetShaderParameter("patches", patches);
        SetGlow(material, glow);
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

        cluster.AddChild(new OmniLight3D { Position = new Vector3(0, 0.9f, 0.6f), LightColor = new Color(0.35f, 0.85f, 1), LightEnergy = 0.9f, OmniRange = 0.9f });
        return cluster;
    }

    /// <summary>Ebene mit groben Bildpunkten. Liegt unter der Oberfläche, damit Schrift scharf bleibt.</summary>
    public static PixelLayer Pixels()
    {
        var rect = new ColorRect
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/canvas_fx_ps1.gdshader") },
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var layer = new PixelLayer { Layer = 0 };
        layer.AddChild(rect);
        layer.AddToGroup(PixelGroup);
        return layer;
    }
}
