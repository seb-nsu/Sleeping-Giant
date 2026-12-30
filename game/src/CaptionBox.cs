using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>Geräusche als Text, für alle, die ohne Ton spielen. Zeigt höchstens drei Zeilen und nie etwas, das man nicht auch hört.</summary>
public partial class CaptionBox : VBoxContainer
{
    private const double Seconds = 2.6;

    private readonly Dictionary<string, (PanelContainer Line, double Left)> _lines = [];

    public CaptionBox()
    {
        (MouseFilter, Alignment) = (MouseFilterEnum.Ignore, AlignmentMode.End);
        AddThemeConstantOverride("separation", 4);
    }

    public void Say(string text)
    {
        if (_lines.TryGetValue(text, out var known))
        {
            _lines[text] = (known.Line, Seconds);
            return;
        }

        if (_lines.Count >= 3)
        {
            Remove(_lines.MinBy(l => l.Value.Left).Key);
        }

        var back = new StyleBoxFlat { BgColor = new Color(0.05f, 0.035f, 0.06f, 0.8f) };
        back.SetCornerRadiusAll(6);
        (back.ContentMarginLeft, back.ContentMarginRight, back.ContentMarginTop, back.ContentMarginBottom) = (12, 12, 3, 4);
        var line = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        line.AddThemeStyleboxOverride("panel", back);
        line.AddChild(Style.Text(text, 18));
        AddChild(line);
        _lines[text] = (line, Seconds);
    }

    public override void _Process(double delta)
    {
        foreach (var (text, (line, left)) in _lines.ToArray())
        {
            _lines[text] = (line, left - delta);
            line.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)left * 2, 0, 1));
            if (left <= delta)
            {
                Remove(text);
            }
        }
    }

    private void Remove(string text)
    {
        _lines.Remove(text, out var gone);
        gone.Line.QueueFree();
    }
}
