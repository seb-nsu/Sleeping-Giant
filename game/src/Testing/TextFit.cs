// Baustein aus Two behind the wheel (game/src/Testing/TextScript.cs), 23.12.2026 verallgemeinert.
// Kopie aus der Spiele-Basis vom 29.12.2026, geändert: prüft den übersetzten Text statt des Schlüssels (Atr).
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Bausteine.Testing;

/// <summary>
/// Prüft, ob Texte in ihre Steuerelemente passen. Für jedes sichtbare Label und jeden Knopf unter einem Knoten:
/// abgeschnittener Text (Knopf mit ClipText, Label mit ClipText oder Kürzung), Rand aus dem Bild (nicht in einer
/// ScrollContainer-Liste) und Zeichen ohne Schrift. Gibt die Fundstellen als lesbare Zeilen zurück.
/// </summary>
public static class TextFit
{
    /// <summary>Wie viele Texte bisher geprüft wurden (Plausibilität im Testergebnis).</summary>
    public static int Checked { get; private set; }

    public static IEnumerable<string> Check(Node root, Rect2 screen)
    {
        foreach (var c in Walk(root))
        {
            if (!c.IsVisibleInTree()) continue;
            string text = c switch { Label l => l.Text, Button b => b.Text, _ => "" };
            text = c.Atr(text);
            if (text.Length == 0) continue;
            Checked++;
            string name = $"{c.GetParent()?.Name}/{c.Name} „{Short(text)}“";
            var font = c.GetThemeFont("font");
            int size = c.GetThemeFontSize("font_size");

            var missing = text.Where(ch => !char.IsWhiteSpace(ch) && !char.IsControl(ch) && !char.IsSurrogate(ch) && !font.HasChar(ch)).Distinct().ToArray();
            if (missing.Length > 0) yield return $"{name}: keine Schrift für „{new string(missing)}“";

            float need = text.Split('\n').Max(line => font.GetStringSize(line, HorizontalAlignment.Left, -1, size).X);
            if (c is Button { AutowrapMode: TextServer.AutowrapMode.Off } btn)
            {
                var style = btn.GetThemeStylebox("normal");
                float room = btn.Size.X - (style?.GetMinimumSize().X ?? 0);
                if (need > room + 1f) yield return $"{name}: abgeschnitten, braucht {need:0} px, Platz {room:0} px";
            }
            else if (c is Label lab && lab.AutowrapMode == TextServer.AutowrapMode.Off
                     && (lab.ClipText || lab.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming) && need > lab.Size.X + 1f)
                yield return $"{name}: abgeschnitten, braucht {need:0} px, Platz {lab.Size.X:0} px";

            // Aus dem Bild: in einer Scroll-Liste nur seitlich, sonst ganz.
            var r = c.GetGlobalRect();
            bool scrolled = InScroll(c);
            bool outside = r.Position.X < screen.Position.X - 1 || r.End.X > screen.End.X + 1
                           || (!scrolled && (r.Position.Y < screen.Position.Y - 1 || r.End.Y > screen.End.Y + 1));
            if (outside) yield return $"{name}: ragt aus dem Bild ({r.Position.X:0},{r.Position.Y:0} bis {r.End.X:0},{r.End.Y:0})";
        }
    }

    /// <summary>
    /// Platzprobe ohne Szene: ein umbrechendes Label mit dieser Breite und Schriftgröße unter <paramref name="parent"/>
    /// (erbt Thema und Schrift). Gibt eine Fehlerzeile zurück, wenn der Text höher als <paramref name="maxHeight"/> wird.
    /// </summary>
    public static string? Probe(Control parent, string text, float width, int fontSize, float maxHeight)
    {
        var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Text = text, Size = new Vector2(width, 0) };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeConstantOverride("outline_size", 4);
        parent.AddChild(l);
        l.Size = new Vector2(width, 0);
        float h = l.GetMinimumSize().Y;
        string? error = h > maxHeight + 0.5f ? $"{l.GetLineCount()} Zeilen, {h:0} px hoch statt höchstens {maxHeight:0} (Breite {width:0}, {fontSize} pt)" : null;
        parent.RemoveChild(l);
        l.QueueFree();
        return error;
    }

    private static IEnumerable<Control> Walk(Node n)
    {
        foreach (var child in n.GetChildren())
        {
            if (child is Control c) yield return c;
            foreach (var d in Walk(child)) yield return d;
        }
    }

    private static bool InScroll(Node n)
    {
        for (var p = n.GetParent(); p != null; p = p.GetParent())
            if (p is ScrollContainer) return true;
        return false;
    }

    private static string Short(string s)
    {
        s = s.Replace('\n', ' ');
        return s.Length <= 40 ? s : s[..40] + "…";
    }
}
