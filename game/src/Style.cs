using System;
using Godot;

namespace SleepingGiant;

/// <summary>Gemeinsames Aussehen der Oberfläche: gemaltes Holz, Messing und Pergament aus tools/oberflaeche/.</summary>
public static class Style
{
    private const string SizeMeta = "schriftgroesse";

    public static Color Gold { get; } = new(1, 0.82f, 0.34f);

    public static Color Paper { get; } = new(0.96f, 0.91f, 0.78f);

    public static Color Faded { get; } = new(0.72f, 0.64f, 0.52f);

    public static Color Ink { get; } = new(0.20f, 0.12f, 0.08f);

    public static Color Warning { get; } = new(0.95f, 0.48f, 0.36f);

    /// <summary>Schrift für Überschriften und Zahlen.</summary>
    public static Font Display { get; } = WithSymbols("nunito-black");

    private static Font Body { get; } = WithSymbols("nunito-extrabold");

    public static Theme Theme { get; } = Build();

    public static Texture2D Picture(string name) => GD.Load<Texture2D>($"res://assets/oberflaeche/{name}.png");

    /// <summary>Gestreckter Rahmen. Der Rand bleibt stehen, die Mitte wird gekachelt.</summary>
    /// <param name="edge">Rand des Bilds in Bildpunkten.</param>
    /// <param name="padding">Abstand des Inhalts vom Rahmen.</param>
    public static StyleBoxTexture Frame(string name, float edge, float padding)
    {
        var box = new StyleBoxTexture
        {
            Texture = Picture(name),
            AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Tile,
            AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Tile,
        };
        box.SetTextureMarginAll(edge);
        box.SetContentMarginAll(padding);
        return box;
    }

    /// <summary>Knopf aus tools/oberflaeche/rahmen.py: unten sitzt eine dicke Kante, gedrückt rutscht die Platte darauf.</summary>
    public static StyleBoxTexture ButtonFrame(string name)
    {
        var box = Frame(name, 12, 12);
        var down = name.EndsWith("_tief", StringComparison.Ordinal);
        (box.TextureMarginBottom, box.TextureMarginTop) = (18, 18);
        (box.ContentMarginTop, box.ContentMarginBottom) = down ? (12, 6) : (6, 12);
        return box;
    }

    /// <summary>Holzknopf in einer Farbe: leer, "gold" oder "rot".</summary>
    public static Button Button(string text, string color, Action pressed)
    {
        var name = color.Length == 0 ? "knopf" : $"knopf_{color}";
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 58) };
        button.Pressed += pressed;
        if (color.Length > 0)
        {
            button.AddThemeStyleboxOverride("normal", ButtonFrame(name));
            button.AddThemeStyleboxOverride("hover", ButtonFrame($"{name}_hell"));
            button.AddThemeStyleboxOverride("pressed", ButtonFrame($"{name}_tief"));
        }

        if (color == "gold")
        {
            foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            {
                button.AddThemeColorOverride(state, Ink);
            }

            button.AddThemeConstantOverride("outline_size", 0);
        }

        return button;
    }

    /// <summary>Text in der Schrift für Überschriften, mit dunklem Umriss.</summary>
    public static Label Title(string text, int size, Color? color = null)
    {
        var label = Text(text, size, color ?? Gold);
        label.AddThemeFontOverride("font", Display);
        label.AddThemeColorOverride("font_outline_color", new Color(0.07f, 0.04f, 0.03f));
        label.AddThemeConstantOverride("outline_size", Math.Max(6, size / 4));
        return label;
    }

    public static Label Text(string text, int size, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", Sized(size));
        label.SetMeta(SizeMeta, size);
        label.AddThemeColorOverride("font_color", color ?? Paper);
        return label;
    }

    /// <summary>Mit „Große Schrift“ wachsen die kleinen Texte. Überschriften und Zahlen sind schon groß.</summary>
    public static int Sized(int size) => Options.BigText && size <= 20 ? (int)Math.Round(size * 1.2) : size;

    /// <summary>Zieht die Schriftgröße nach, wenn sich die Einstellung ändert.</summary>
    public static void Resize(Node root)
    {
        foreach (var node in root.FindChildren("*", nameof(Label), true, false))
        {
            if (node.HasMeta(SizeMeta))
            {
                ((Label)node).AddThemeFontSizeOverride("font_size", Sized(node.GetMeta(SizeMeta).AsInt32()));
            }
        }
    }

    /// <summary>Bild in fester Größe. Symbole sind 72 Bildpunkte groß, kleine 32.</summary>
    public static TextureRect Icon(string name, float size) => new()
    {
        Texture = Picture(name), CustomMinimumSize = new Vector2(size, size), Size = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
    };

    /// <summary>Holztafel oder Pergament als Behälter mit Innenabstand.</summary>
    public static PanelContainer Panel(string name, float edge, float padding, Control content)
    {
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", Frame(name, edge, padding));
        panel.AddChild(content);
        return panel;
    }

    public static T Row<T>(int separation, params Control[] children)
        where T : BoxContainer, new()
    {
        var box = new T { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", separation);
        foreach (var child in children)
        {
            box.AddChild(child);
        }

        return box;
    }

    private static Font WithSymbols(string file) => new FontVariation
    {
        BaseFont = GD.Load<Font>($"res://assets/schriften/{file}.ttf"), Fallbacks = [ThemeDB.FallbackFont],
    };

    private static Theme Build()
    {
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = 18 };
        foreach (var type in new[] { "Button", "CheckButton" })
        {
            foreach (var state in new[] { "font_color", "font_focus_color" })
            {
                theme.SetColor(state, type, Paper);
            }

            foreach (var state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
            {
                theme.SetColor(state, type, Colors.White);
            }

            theme.SetColor("font_disabled_color", type, Faded);
            var focus = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color(1, 0.93f, 0.7f), AntiAliasing = false };
            focus.SetBorderWidthAll(2);
            focus.SetExpandMarginAll(2);
            theme.SetStylebox("focus", type, focus);
        }

        theme.SetFont("font", "Button", Display);
        theme.SetFontSize("font_size", "Button", 22);
        theme.SetColor("font_outline_color", "Button", new Color(0.07f, 0.04f, 0.03f));
        theme.SetConstant("outline_size", "Button", 6);
        theme.SetStylebox("normal", "Button", ButtonFrame("knopf"));
        theme.SetStylebox("hover", "Button", ButtonFrame("knopf_hell"));
        theme.SetStylebox("pressed", "Button", ButtonFrame("knopf_tief"));
        theme.SetStylebox("hover_pressed", "Button", ButtonFrame("knopf_tief"));
        theme.SetStylebox("disabled", "Button", ButtonFrame("knopf_aus"));

        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            theme.SetStylebox(state, "CheckButton", new StyleBoxEmpty());
        }

        theme.SetIcon("checked", "CheckButton", Picture("schalter_an"));
        theme.SetIcon("unchecked", "CheckButton", Picture("schalter_aus"));

        theme.SetStylebox("slider", "HSlider", Frame("rinne", 6, 9));
        theme.SetStylebox("grabber_area", "HSlider", Frame("fuellung", 6, 9));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Frame("fuellung", 6, 9));
        theme.SetIcon("grabber", "HSlider", Picture("knauf"));
        theme.SetIcon("grabber_highlight", "HSlider", Picture("knauf_hell"));

        theme.SetColor("font_color", "Label", Paper);
        theme.SetStylebox("panel", "PanelContainer", Frame("tafel", 24, 28));
        return theme;
    }
}
