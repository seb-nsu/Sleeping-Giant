using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Leiste, Lauf-Timer, Lagerstand und Abrechnung. Unruhe und Phase tauchen hier nie auf (Konzept Abschnitt 5).</summary>
public partial class Hud : CanvasLayer
{
    private readonly Dictionary<string, Button> _tools = [];
    private readonly Label _timer = new(), _storage = new(), _hint = new(), _zone = new(), _title = new(), _result = new();
    private readonly PanelContainer _panel = new();
    private readonly SubViewportContainer _eye = new() { Stretch = true };
    private Button _retreat = null!;

    public event Action<string>? ToolPressed;
    public event Action? RetreatPressed;
    public event Action? AgainPressed;

    public Camera3D EyeCamera { get; } = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.6f };

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        Put(root, _timer, Control.LayoutPreset.TopLeft, new Vector2(24, 16), 26);
        Put(root, _storage, Control.LayoutPreset.TopLeft, new Vector2(24, 52), 32);
        _storage.AddThemeColorOverride("font_color", new Color(1, 0.8f, 0.3f));
        Put(root, _hint, Control.LayoutPreset.BottomLeft, new Vector2(24, -112), 18);
        Put(root, _zone, Control.LayoutPreset.TopLeft, Vector2.Zero, 20);

        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 10);
        root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        (bar.OffsetLeft, bar.OffsetRight, bar.OffsetTop, bar.OffsetBottom) = (24, -24, -80, -24);
        foreach (var key in new[] { "hacke", "bohrer", "wagen" })
        {
            _tools[key] = MakeButton(() => ToolPressed?.Invoke(key));
            _tools[key].ToggleMode = true;
            bar.AddChild(_tools[key]);
        }

        bar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        _retreat = MakeButton(() => RetreatPressed?.Invoke());
        _retreat.Text = Tr("RETREAT");
        bar.AddChild(_retreat);

        // Das Auge im Vordergrund, sobald evakuiert wird. Zeigt dieselbe Welt mit einer zweiten Kamera.
        var viewport = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        viewport.AddChild(EyeCamera);
        _eye.AddChild(viewport);
        root.AddChild(_eye);
        _eye.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _eye.Position = new Vector2(1280 - 24 - 340, 20);
        _eye.Size = new Vector2(340, 210);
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
        var again = MakeButton(() => AgainPressed?.Invoke());
        again.Text = Tr("AGAIN");
        box.AddChild(_title);
        box.AddChild(_result);
        box.AddChild(again);
        margin.AddChild(box);
        _panel.AddChild(margin);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        center.AddChild(_panel);
    }

    public void Show(RunEngine engine, RunState state, string? selected, bool cartSelected)
    {
        var left = Math.Max(0, engine.Data.Balance.RunSeconds - GiantCore.SimTime.ToSeconds(state.Tick));
        _timer.Text = Format("RUN_TIMER", TimeSpan.FromSeconds(Math.Ceiling(left)).ToString(@"m\:ss"));
        _storage.Text = Format("STORAGE", (int)state.Secured);
        foreach (var (key, button) in _tools)
        {
            var remaining = key == "wagen" ? 1 : engine.Remaining(state, key);
            button.Text = key == "wagen" ? Tr("CART") : Format($"MACHINE_{key.ToUpperInvariant()}", remaining);
            button.Disabled = state.Result is not null || (key != "wagen" && (remaining == 0 || state.Evacuation is not null));
            button.SetPressedNoSignal(selected == key || (key == "wagen" && cartSelected));
        }

        _retreat.Disabled = state.Evacuation is not null;
        _hint.Text = Tr(state.Evacuation is not null ? "HINT_EVACUATE" : selected is null ? "HINT_DIG" : "HINT_PLACE");
        _eye.Visible = state.Evacuation is not null && state.Result is null;
        _panel.Visible = state.Result is not null;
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

    public void ShowResult(RunResult result, int best)
    {
        _title.Text = Tr(result.Reason switch
        {
            EndReason.Woke => "WOKE_TITLE",
            EndReason.Morning => "MORNING_TITLE",
            _ => "RETREAT_TITLE",
        });
        _result.Text = Format("RESULT", (int)result.Secured, (int)result.Lost, best);
    }

    /// <summary>Setzt Werte in einen übersetzten Text ein (%s, %d, in dieser Reihenfolge).</summary>
    private string Format(string key, params object[] values)
    {
        var text = Tr(key).Replace("\\n", "\n");
        foreach (var value in values)
        {
            var at = text.IndexOfAny(['%']);
            text = text[..at] + value + text[(at + 2)..];
        }

        return text;
    }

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
