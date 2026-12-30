using System;
using Godot;

namespace SleepingGiant;

/// <summary>Kleine Taste, die zeigt, womit man etwas auslöst. Wechselt zwischen Tastatur und Gamepad.</summary>
public partial class KeyCap : PanelContainer
{
    private readonly Func<string> _key;
    private readonly Func<string> _pad;
    private readonly Label _label = Style.Text("", 16, Style.Ink);

    /// <param name="key">Beschriftung oder Textschlüssel für die Tastatur. Als Funktion, weil sich die Belegung ändern kann.</param>
    /// <param name="pad">Dasselbe für das Gamepad. Leer blendet die Taste aus.</param>
    public KeyCap(Func<string> key, Func<string> pad)
    {
        (_key, _pad, MouseFilter) = (key, pad, MouseFilterEnum.Ignore);
        (SizeFlagsHorizontal, SizeFlagsVertical) = (SizeFlags.ShrinkCenter, SizeFlags.ShrinkCenter);
        var box = Style.Frame("taste", 8, 7);
        (box.ContentMarginTop, box.ContentMarginBottom) = (0, 3);
        AddThemeStyleboxOverride("panel", box);
        _label.AddThemeFontOverride("font", Style.Display);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.CustomMinimumSize = new Vector2(12, 21);
        AddChild(_label);
    }

    public KeyCap(Func<string> key, string pad)
        : this(key, () => pad)
    {
    }

    public KeyCap()
        : this(() => "", "")
    {
    }

    public override void _Process(double delta)
    {
        _label.Text = Pad.Active ? _pad() : _key();
        // Durchsichtig statt unsichtbar, sonst rückt daneben alles hin und her.
        SelfModulate = _label.Text.Length == 0 ? Colors.Transparent : Colors.White;
    }
}
