using Godot;

namespace SleepingGiant;

/// <summary>Ein Fach der Werkzeugleiste: Symbol, Taste und wie oft es noch geht.</summary>
public partial class ToolSlot : Button
{
    private readonly TextureRect _icon;
    private readonly Label _count = Style.Title("", 22, Style.Paper);
    private bool _selected;

    private readonly float _left;

    /// <param name="side">Breite. Das Symbol bleibt gleich groß und sitzt mittig.</param>
    public ToolSlot(string tool, float side)
    {
        // Was sofort wirkt, bleibt nicht gedrückt.
        // Kein Fokus: Sonst löst die Leertaste das zuletzt geklickte Fach aus statt den Rückzug.
        (CustomMinimumSize, FocusMode, ToggleMode) = (new Vector2(side, 78), FocusModeEnum.None, !Session.Data.Tools.TryGetValue(tool, out var once) || once.TwitchSeconds > 0);
        foreach (var (state, frame) in new[] { ("normal", "feld"), ("hover", "feld_hell"), ("pressed", "feld_aktiv"), ("hover_pressed", "feld_aktiv"), ("disabled", "feld_aus") })
        {
            AddThemeStyleboxOverride(state, Style.Frame(frame, 12, 4));
        }

        _icon = Style.Icon($"symbol_{tool}", 72);
        AddChild(_icon);
        _left = (side - 72) / 2;
        _icon.Position = new Vector2(_left, 3);
        _icon.PivotOffset = new Vector2(36, 60);
        AddChild(_count);
        _count.HorizontalAlignment = HorizontalAlignment.Right;
        _count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_count.VerticalAlignment, _count.OffsetRight, _count.OffsetBottom) = (VerticalAlignment.Bottom, -7, -1);
        var cap = new KeyCap(() => Keys.Label(tool), () => Keys.PadLabel(tool));
        AddChild(cap);
        cap.Position = new Vector2(-4, -8);
    }

    public ToolSlot()
        : this("hacke", 78)
    {
    }

    public void Set(int count, bool selected, bool disabled)
    {
        _count.Text = count.ToString();
        _count.AddThemeColorOverride("font_color", disabled ? Style.Faded : Style.Paper);
        (Disabled, _selected) = (disabled, selected);
        SetPressedNoSignal(selected);
        _icon.Modulate = disabled ? new Color(0.42f, 0.40f, 0.42f) : Colors.White;
    }

    public override void _Process(double delta)
    {
        // Gewählt hebt sich das Symbol, unter dem Zeiger wächst es ein wenig.
        var follow = 1 - Mathf.Exp(-18 * (float)delta);
        var hover = IsHovered() && !Disabled;
        _icon.Position = _icon.Position.Lerp(new Vector2(_left, _selected ? -5 : 3), follow);
        _icon.Scale = _icon.Scale.Lerp(Vector2.One * (_selected ? 1.12f : hover ? 1.06f : 1), follow);
    }
}
