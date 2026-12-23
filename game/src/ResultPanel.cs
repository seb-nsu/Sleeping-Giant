using System;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Abrechnung nach einem Lauf. Die Beute zählt hoch, ein neuer Bestwert bekommt ein Schild.</summary>
public partial class ResultPanel : ColorRect
{
    private const float CountSeconds = 0.9f;

    private readonly Label _title = Style.Title("", 44), _secured = Style.Title("0", 60), _lost = Number(), _best = Number(), _record = Style.Title("RESULT_RECORD", 24, Style.Paper);
    private readonly TextureRect _picture = Style.Icon("symbol_rueckzug", 144);
    private Control _panel = null!, _recordTag = null!;
    private int _gold;
    private CenterContainer _center = null!;
    private double _open;

    public event Action? ContinuePressed;

    public override void _Ready()
    {
        (Color, Visible, MouseFilter) = (new Color(0.02f, 0.015f, 0.04f, 0.55f), false, MouseFilterEnum.Ignore);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var next = Style.Button("", "gold", () => ContinuePressed?.Invoke());
        // Kein Fokus: Eingabe und A löst der Lauf selbst aus.
        (next.FocusMode, next.CustomMinimumSize) = (FocusModeEnum.None, new Vector2(420, 70));
        var label = Style.Text("TO_WORKSHOP", 28, Style.Ink);
        label.AddThemeFontOverride("font", Style.Display);
        Hud.Fill(next, Style.Row<HBoxContainer>(14, label, new KeyCap("KEY_ENTER", "A")));

        _recordTag = Style.Panel("knopf_rot", 14, 12, _record);
        _recordTag.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var loot = Style.Row<HBoxContainer>(14, Style.Icon("symbol_gold", 72), _secured);
        loot.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var secured = Style.Text("RESULT_SECURED", 18, Style.Faded);
        foreach (var centered in new[] { _title, secured })
        {
            centered.HorizontalAlignment = HorizontalAlignment.Center;
        }

        var page = Style.Row<VBoxContainer>(10, new Control { CustomMinimumSize = new Vector2(0, 30) }, _title, Style.Row<VBoxContainer>(-4, secured, loot), _recordTag,
            Line("RESULT_LOST", _lost), Line("RESULT_BEST", _best), new Control { CustomMinimumSize = new Vector2(0, 4) }, next);
        _panel = Style.Panel("tafel", 24, 30, page);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        center.OffsetTop = 60;
        AddChild(center);
        _center = center;
        center.AddChild(_panel);

        // Das Bild sitzt auf der Oberkante der Tafel.
        var holder = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _panel.AddChild(holder);
        holder.AddChild(_picture);
        (_picture.AnchorLeft, _picture.AnchorRight, _picture.OffsetLeft, _picture.OffsetRight, _picture.OffsetTop, _picture.OffsetBottom) = (0.5f, 0.5f, -72, 72, -110, 34);
    }

    public void Fill(RunResult result, int best, bool record)
    {
        var (title, picture) = result.Reason switch
        {
            EndReason.Woke => ("WOKE_TITLE", "symbol_vorahnung"),
            EndReason.Morning => ("MORNING_TITLE", "sonne"),
            _ => ("RETREAT_TITLE", "symbol_rueckzug"),
        };
        // Neben dem stehenden Brom statt vor ihm.
        _center.OffsetLeft = result.Reason == EndReason.Woke ? 420 : 0;
        _title.Text = title;
        _picture.Texture = Style.Picture(picture);
        _gold = (int)result.Secured;
        (_lost.Text, _best.Text, _recordTag.Visible) = (((int)result.Lost).ToString(), best.ToString(), record);
    }

    /// <summary>Beginnt von vorn: Tafel springt auf, Beute zählt hoch. Prüfläufe zeigen gleich das Ende.</summary>
    public void Open() => _open = Session.Test is null ? 0 : 10;

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _open += delta;
        var pop = Mathf.Clamp((float)_open / 0.28f, 0, 1);
        _panel.PivotOffset = _panel.Size / 2;
        _panel.Scale = Vector2.One * (1 + 1.9f * Mathf.Pow(pop - 1, 3) + 0.9f * Mathf.Pow(pop - 1, 2) + 0.12f * (pop - 1));
        var counted = Mathf.SmoothStep(0, 1, Mathf.Clamp(((float)_open - 0.25f) / CountSeconds, 0, 1));
        _secured.Text = ((int)(_gold * counted)).ToString();
        _recordTag.Modulate = new Color(1, 1, 1, counted >= 1 ? 1 : 0);
        _recordTag.PivotOffset = _recordTag.Size / 2;
        _recordTag.Scale = Vector2.One * (1 + 0.03f * (float)Math.Sin(_open * 5));
    }

    private static Label Number() => Style.Title("", 26, Style.Paper);

    private static HBoxContainer Line(string text, Label number)
    {
        var name = Style.Text(text, 20);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Style.Row<HBoxContainer>(8, name, number, Style.Icon("symbol_muenze", 32));
    }
}
