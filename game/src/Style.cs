using Godot;

namespace SleepingGiant;

/// <summary>Gemeinsames Aussehen der Oberfläche: dunkles Holz, Messing und Pergament.</summary>
public static class Style
{
    private static readonly Color Brass = new(0.86f, 0.64f, 0.28f);
    private static readonly Color Paper = new(0.96f, 0.91f, 0.78f);

    public static Color Gold { get; } = new(1, 0.8f, 0.3f);

    public static Theme Theme { get; } = Build();

    private static Theme Build()
    {
        var theme = new Theme();
        theme.SetStylebox("normal", "Button", Box(new Color(0.23f, 0.15f, 0.10f, 0.94f), new Color(0.45f, 0.31f, 0.18f)));
        theme.SetStylebox("hover", "Button", Box(new Color(0.32f, 0.21f, 0.13f, 0.97f), Brass));
        theme.SetStylebox("pressed", "Button", Box(new Color(0.47f, 0.31f, 0.13f), Brass));
        theme.SetStylebox("hover_pressed", "Button", Box(new Color(0.52f, 0.35f, 0.15f), Brass));
        theme.SetStylebox("disabled", "Button", Box(new Color(0.12f, 0.10f, 0.10f, 0.82f), new Color(0.21f, 0.17f, 0.15f)));
        var focus = Box(Colors.Transparent, Paper);
        focus.DrawCenter = false;
        theme.SetStylebox("focus", "Button", focus);
        foreach (var state in new[] { "font_color", "font_focus_color" })
        {
            theme.SetColor(state, "Button", Paper);
        }

        foreach (var state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            theme.SetColor(state, "Button", Colors.White);
        }

        theme.SetColor("font_disabled_color", "Button", new Color(0.62f, 0.57f, 0.50f));
        theme.SetColor("font_color", "Label", Paper);
        theme.SetStylebox("panel", "PanelContainer", Box(new Color(0.14f, 0.095f, 0.075f, 0.96f), Brass));
        return theme;
    }

    private static StyleBoxFlat Box(Color fill, Color border)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, AntiAliasing = false };
        box.SetBorderWidthAll(2);
        box.BorderWidthBottom = 4;
        box.SetContentMarginAll(10);
        return box;
    }
}
