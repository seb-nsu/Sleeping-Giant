using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

public enum MarkKind
{
    /// <summary>Goldader.</summary>
    Gold,

    /// <summary>Kristallader.</summary>
    Crystal,

    /// <summary>Hier spannt sich ein Muskel.</summary>
    Danger,

    /// <summary>Tier, das man verscheuchen kann.</summary>
    Guest,
}

/// <summary>Zeichen über Ereignissen, eine Einstellung für alle, die Farben schlecht unterscheiden. Jede Art hat ihre eigene Form.</summary>
public partial class MarkLayer : Control
{
    private const float Radius = 17;

    private static readonly Color Back = new(0.05f, 0.03f, 0.06f, 0.88f), Line = new(1, 0.97f, 0.86f);

    private (MarkKind Kind, Vector2 At)[] _marks = [];

    public void Show(IEnumerable<(MarkKind Kind, Vector2 At)> marks)
    {
        var next = marks.ToArray();
        if (next.Length > 0 || _marks.Length > 0)
        {
            _marks = next;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var (kind, place) in _marks)
        {
            var at = place + new Vector2(0, -34);
            DrawCircle(at, Radius, Back);
            DrawArc(at, Radius, 0, Mathf.Tau, 28, Line, 2, true);
            switch (kind)
            {
                case MarkKind.Gold: // Münze
                    DrawCircle(at, 7, Line);
                    break;
                case MarkKind.Crystal: // Raute
                    DrawColoredPolygon([at + new Vector2(0, -11), at + new Vector2(7, 0), at + new Vector2(0, 11), at + new Vector2(-7, 0)], Line);
                    break;
                case MarkKind.Danger: // Ausrufezeichen
                    DrawRect(new Rect2(at + new Vector2(-2.5f, -11), new Vector2(5, 13)), Line);
                    DrawRect(new Rect2(at + new Vector2(-2.5f, 5), new Vector2(5, 5)), Line);
                    break;
                case MarkKind.Guest: // Kreuz: weg damit
                    DrawLine(at + new Vector2(-6, -6), at + new Vector2(6, 6), Line, 4, true);
                    DrawLine(at + new Vector2(6, -6), at + new Vector2(-6, 6), Line, 4, true);
                    break;
            }
        }
    }
}
