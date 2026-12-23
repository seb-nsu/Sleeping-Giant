using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Leiste, Lauf-Timer, Lagerstand und Abrechnung. Unruhe und Phase tauchen hier nie auf (Konzept Abschnitt 5).</summary>
public partial class Hud : CanvasLayer
{
    // Tasten auf Tastatur und Gamepad.
    private static readonly Dictionary<string, (string Key, string Pad)> Keys = new()
    {
        ["hacke"] = ("1", "←"), ["bohrer"] = ("2", "↑"), ["wagen"] = ("3", "X"), ["daempfer"] = ("4", "→"),
        ["glocke"] = ("Q", "LB"), ["spieluhr"] = ("E", "RB"),
    };

    private readonly Dictionary<string, Button> _tools = [];
    private readonly Panel _pointer = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(26, 26), Visible = false };
    private readonly Label _timer = new(), _storage = new(), _hint = new(), _zone = new(), _title = new(), _result = new();
    private readonly PanelContainer _panel = new();
    private readonly SubViewportContainer _eye = new() { Stretch = true };
    private readonly HBoxContainer _bar = new();
    private readonly VBoxContainer _left = new(), _right = new();
    private readonly Dictionary<string, Button> _edges = [];
    private Button _retreat = null!, _next = null!;

    public event Action<string>? ToolPressed;
    public event Action? RetreatPressed;
    public event Action<string>? PlacePressed;
    public event Action? ContinuePressed;

    /// <summary>Die Abrechnung. Nach dem Erwachen erscheint sie erst, wenn Brom steht.</summary>
    public bool ResultVisible
    {
        get => _panel.Visible;
        set => _panel.Visible = value;
    }

    public Camera3D EyeCamera { get; } = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.6f };

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Style.Theme };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        Put(root, _timer, Control.LayoutPreset.TopLeft, new Vector2(24, 16), 26);
        Put(root, _storage, Control.LayoutPreset.TopLeft, new Vector2(24, 52), 32);
        _storage.AddThemeColorOverride("font_color", Style.Gold);
        // Rechts unten, damit der Hinweis weder das Lager noch den Weg der Wagen verdeckt.
        Put(root, _hint, Control.LayoutPreset.BottomRight, new Vector2(-690, -170), 16);
        _hint.GrowVertical = Control.GrowDirection.Begin;
        (_hint.OffsetRight, _hint.OffsetBottom, _hint.VerticalAlignment, _hint.HorizontalAlignment, _hint.AutowrapMode) =
            (-24, -88, VerticalAlignment.Bottom, HorizontalAlignment.Right, TextServer.AutowrapMode.WordSmart);
        Put(root, _zone, Control.LayoutPreset.TopLeft, Vector2.Zero, 20);

        var bar = _bar;
        bar.AddThemeConstantOverride("separation", 10);
        root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        (bar.OffsetLeft, bar.OffsetRight, bar.OffsetTop, bar.OffsetBottom) = (24, -24, -80, -24);
        foreach (var key in Keys.Keys)
        {
            _tools[key] = MakeButton(() => ToolPressed?.Invoke(key));
            _tools[key].ToggleMode = key is not ("glocke" or "spieluhr");
            bar.AddChild(_tools[key]);
        }

        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        _retreat = MakeButton(() => RetreatPressed?.Invoke());
        bar.AddChild(_retreat);

        foreach (var (side, preset) in new[] { (_left, Control.LayoutPreset.CenterLeft), (_right, Control.LayoutPreset.CenterRight) })
        {
            side.AddThemeConstantOverride("separation", 8);
            side.MouseFilter = Control.MouseFilterEnum.Ignore;
            root.AddChild(side);
            side.SetAnchorsAndOffsetsPreset(preset);
            side.GrowVertical = Control.GrowDirection.Both;
        }

        (_left.OffsetLeft, _right.OffsetLeft, _right.OffsetRight, _right.GrowHorizontal) = (12, -12, -12, Control.GrowDirection.Begin);

        // Das Auge im Vordergrund, sobald evakuiert wird. Zeigt dieselbe Welt mit einer zweiten Kamera.
        var viewport = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        viewport.AddChild(EyeCamera);
        _eye.AddChild(viewport);
        root.AddChild(_eye);
        _eye.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _eye.Position = new Vector2(300, 20);
        _eye.Size = new Vector2(320, 190);
        _eye.MouseFilter = Control.MouseFilterEnum.Ignore;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 16);
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 28);
        }

        _title.AddThemeFontSizeOverride("font_size", 34);
        _result.AddThemeFontSizeOverride("font_size", 24);
        _next = MakeButton(() => ContinuePressed?.Invoke());
        box.AddChild(_title);
        box.AddChild(_result);
        box.AddChild(_next);
        margin.AddChild(box);
        _panel.AddChild(margin);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        center.AddChild(_panel);
        ResultVisible = false;

        var ring = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.12f), BorderColor = new Color(1, 0.85f, 0.4f), AntiAliasing = true };
        ring.SetBorderWidthAll(3);
        ring.SetCornerRadiusAll(13);
        _pointer.AddThemeStyleboxOverride("panel", ring);
        root.AddChild(_pointer);
    }

    public void Show(RunEngine engine, RunState state, string? selected, bool cartSelected)
    {
        var left = Math.Max(0, engine.Data.Balance.RunSeconds - GiantCore.SimTime.ToSeconds(state.Tick));
        _timer.Text = Format("RUN_TIMER", TimeSpan.FromSeconds(Math.Ceiling(left)).ToString(@"m\:ss"));
        _storage.Text = Format("STORAGE", (int)state.Secured);
        foreach (var (key, button) in _tools)
        {
            var isTool = engine.Data.Tools.ContainsKey(key);
            var remaining = key == "wagen" ? 1 : isTool ? engine.UsesLeft(state, key) : engine.Remaining(state, key);
            button.Visible = key == "wagen" || (isTool ? engine.Loadout.Tools.Contains(key) : engine.Loadout.Machines.GetValueOrDefault(key) > 0);
            button.Text = $"{(Pad.Active ? Keys[key].Pad : Keys[key].Key)}  " + (key == "wagen" ? Tr("CART") : $"{Tr($"ITEM_{key.ToUpperInvariant()}")} ({remaining})");
            button.Disabled = state.Result is not null || (key != "wagen" && (remaining == 0 || state.Evacuation is not null));
            button.SetPressedNoSignal(selected == key || (key == "wagen" && cartSelected));
        }

        _retreat.Disabled = state.Evacuation is not null;
        _retreat.Text = Tr(Pad.Active ? "RETREAT_PAD" : "RETREAT");
        _next.Text = Tr(Pad.Active ? "TO_WORKSHOP_PAD" : "TO_WORKSHOP");
        _hint.Text = Tr((state.Evacuation is not null ? "HINT_EVACUATE" : cartSelected || selected == "wagen" ? "HINT_CART" : selected is null ? "HINT_DIG" : "HINT_PLACE")
            + (Pad.Active ? "_PAD" : ""));
        _hint.Visible = _bar.Visible = _timer.Visible = state.Result is null;
        // Ist sein Gesicht im Bild, braucht es das zweite Fenster nicht.
        _eye.Visible = state.Evacuation is not null && state.Result is null && _edges.TryGetValue("kopf", out var face) && face.Visible;
    }

    /// <summary>
    /// Knöpfe am Bildrand für alles, was gerade außerhalb des Bilds liegt. Ein Ausrufezeichen meldet nur, was man dort
    /// auch sehen könnte: eine offene Ader oder einen Muskel, der sich spannt.
    /// </summary>
    /// <param name="places">Ort, Seite (unter 0 links, über 0 rechts, 0 im Bild) und ob dort etwas geschieht.</param>
    public void ShowEdges(IEnumerable<(string Place, int Side, bool Alert)> places)
    {
        foreach (var (place, side, alert) in places)
        {
            if (!_edges.TryGetValue(place, out var button))
            {
                button = _edges[place] = MakeButton(() => PlacePressed?.Invoke(place));
                _left.AddChild(button);
            }

            button.Visible = side != 0;
            var parent = side > 0 ? _right : _left;
            if (side != 0 && button.GetParent() != parent)
            {
                button.Reparent(parent);
            }

            var name = Tr($"ZONE_{place.ToUpperInvariant()}") + (alert ? " !" : "");
            button.Text = side < 0 ? $"◄ {name}" : $"{name} ►";
            button.Modulate = alert ? new Color(1.6f, 1.35f, 0.7f) : Colors.White;
        }
    }

    /// <summary>Mitte des Randknopfs, für den Klick-Test. Ist er nicht zu sehen, ein Punkt außerhalb.</summary>
    public Vector2 EdgeCenter(string place) =>
        _edges.TryGetValue(place, out var button) && button.Visible ? button.GetGlobalRect().GetCenter() : new Vector2(-1, -1);

    /// <summary>Zeiger für das Gamepad, null blendet ihn aus.</summary>
    public void ShowPointer(Vector2? at)
    {
        _pointer.Visible = at is not null;
        _pointer.Position = (at ?? Vector2.Zero) - _pointer.Size / 2;
    }

    public void ShowZone(string? zone, Vector2 at)
    {
        _zone.Visible = zone is not null;
        if (zone is not null)
        {
            _zone.Text = Tr($"ZONE_{zone.ToUpperInvariant()}");
            _zone.Position = at + new Vector2(-_zone.Size.X / 2, -110);
        }
    }

    public void SetResult(RunResult result, int best)
    {
        _title.Text = Tr(result.Reason switch
        {
            EndReason.Woke => "WOKE_TITLE",
            EndReason.Morning => "MORNING_TITLE",
            _ => "RETREAT_TITLE",
        });
        _result.Text = string.Join("\n",
            Format("RESULT_SECURED", (int)result.Secured), Format("RESULT_LOST", (int)result.Lost), Format("RESULT_BEST", best));
    }

    private string Format(string key, object value) => string.Format(Tr(key), value);

    private static void Put(Control root, Label label, Control.LayoutPreset preset, Vector2 position, int size)
    {
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        root.AddChild(label);
        label.SetAnchorsPreset(preset);
        label.OffsetLeft = position.X;
        label.OffsetTop = position.Y;
    }

    private static Button MakeButton(Action pressed)
    {
        // Kein Fokus: Sonst löst die Leertaste den zuletzt geklickten Knopf aus statt den Rückzug.
        var button = new Button { CustomMinimumSize = new Vector2(150, 56), FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 20);
        button.Pressed += pressed;
        return button;
    }
}
