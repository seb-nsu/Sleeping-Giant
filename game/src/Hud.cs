using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Werkzeugleiste, Weg der Nacht, Lagerstand und Abrechnung. Unruhe und Phase tauchen hier nie auf (Konzept Abschnitt 5).</summary>
public partial class Hud : CanvasLayer
{
    // Knöpfe am Gamepad. Die Tasten stehen in Keys.
    private static readonly Dictionary<string, string> PadLabels = new()
    {
        ["hacke"] = "←", ["bohrer"] = "↑", ["wagen"] = "X", ["daempfer"] = "→", ["seilbahn"] = "↓", ["glocke"] = "LB", ["spieluhr"] = "RB",
        ["sammler"] = "RT", ["taktbohrer"] = "RT", ["klemmkeil"] = "RT", ["schlafmittel"] = "RT", ["feder"] = "RT", ["kissen"] = "RT",
    };

    private readonly Dictionary<string, ToolSlot> _tools = [];
    private readonly Panel _pointer = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(26, 26), Visible = false };
    private readonly NightTrack _night = new();
    private readonly Label _storage = Style.Title("0", 38), _hint = Style.Text("", 14), _zone = Style.Title("", 22, Style.Paper);
    private readonly Label _repeatLabel = Style.Text("REPEAT_NIGHT", 24, Style.Ink);
    private readonly Label _note = Style.Text("", 20, Style.Ink);
    private readonly Queue<string> _notes = [];
    private readonly ColorRect _held = new() { Color = new Color(1, 0.9f, 0.6f, 0.38f), MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _toolName = Style.Title("", 22), _toolInfo = Style.Text("", 15);
    private readonly ResultPanel _result = new();
    private readonly SubViewportContainer _eye = new() { Stretch = true };
    private readonly VBoxContainer _left = Style.Row<VBoxContainer>(8), _right = Style.Row<VBoxContainer>(8);
    private readonly Dictionary<string, Button> _edges = [];
    private readonly HashSet<string> _alerts = [];
    private Control _bar = null!, _zoneTag = null!, _toolTag = null!, _eyeFrame = null!, _plaque = null!, _notePanel = null!;
    private readonly ColorRect _hornHeld = new() { Color = new Color(1, 0.9f, 0.6f, 0.38f), MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _retreatName = Style.Title("RETREAT", 24, Style.Paper), _goal = Style.Title("", 30), _goalHint = Style.Text("", 17);
    private Control _shelf = null!, _goalPanel = null!;
    private Button _horn = null!;
    private Button _retreat = null!, _pause = null!, _repeat = null!;
    private const float FaceTop = 112;
    private string? _shownNote;
    private double _noteTime;
    private float _faceTime;

    /// <summary>Sein Gesicht liegt außerhalb des Bilds.</summary>
    public bool FaceAway { get; set; }
    private int _gold;
    private float _shownGold;
    private string? _hovered;
    private double _time;

    public event Action<string>? ToolPressed;
    /// <summary>Die Aufstellung der letzten Nacht wiederholen.</summary>
    public event Action? RepeatPressed;

    /// <summary>Ein Einführungstext ist jetzt zu sehen.</summary>
    public event Action<string>? NoteShown;
    public event Action? PausePressed;
    public event Action<string>? PlacePressed;
    public event Action? ContinuePressed;

    /// <summary>Die Abrechnung. Nach dem Erwachen erscheint sie erst, wenn Brom steht.</summary>
    public bool ResultVisible
    {
        get => _result.Visible;
        set
        {
            if (value && !_result.Visible)
            {
                _result.Open();
            }

            _result.Visible = value;
        }
    }

    /// <summary>Der Knopf für den Rückzug wird gerade gedrückt gehalten.</summary>
    public bool RetreatHeld => _retreat.IsPressed() && !_retreat.Disabled;

    /// <summary>Der Knopf für das Horn wird gerade gedrückt gehalten.</summary>
    public bool HornHeld => _horn.IsPressed() && _horn.Visible;

    public Camera3D EyeCamera { get; } = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.05f };

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Style.Theme };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        BuildEye();

        // Lagerstand links oben, der Weg der Nacht in der Mitte.
        var caption = Style.Text("STORAGE", 15, Style.Faded);
        _plaque = Style.Panel("tafel_dunkel", 24, 12, Style.Row<HBoxContainer>(10, Style.Icon("symbol_gold", 72), Style.Row<VBoxContainer>(-6, caption, _storage)));
        _storage.CustomMinimumSize = new Vector2(124, 0);
        root.AddChild(_plaque);
        _plaque.Position = new Vector2(16, 12);
        root.AddChild(_night);
        Pin(_night, Control.LayoutPreset.CenterTop, -NightTrack.Length / 2, 14);
        _pause = Style.Button("II", "", () => PausePressed?.Invoke());
        (_pause.FocusMode, _pause.CustomMinimumSize) = (Control.FocusModeEnum.None, new Vector2(56, 56));
        root.AddChild(_pause);
        Pin(_pause, Control.LayoutPreset.TopRight, -72, 14);

        BuildBar(root);
        _horn = Style.Button("", "rot", () => { });
        (_horn.FocusMode, _horn.CustomMinimumSize, _horn.Visible) = (Control.FocusModeEnum.None, new Vector2(190, 66), false);
        _horn.AddChild(_hornHeld);
        _hornHeld.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (_hornHeld.AnchorRight, _hornHeld.OffsetTop, _hornHeld.OffsetBottom) = (0, 6, -12);
        Fill(_horn, Style.Row<HBoxContainer>(6, Style.Icon("symbol_horn", 48), Style.Row<VBoxContainer>(0, Style.Title("HORN", 20, Style.Paper), new KeyCap(() => string.Format(Tr("KEY_HOLD"), Session.Full ? Keys.Label(Keys.Horn) : ""), "KEY_HOLD_BACK"))));
        root.AddChild(_horn);
        Pin(_horn, Control.LayoutPreset.TopRight, -276, 10);

        // Nach dem Horn steht hier, wie viel schon draußen ist, dort wo sonst die Werkzeuge liegen.
        _goalPanel = Style.Panel("tafel_dunkel", 24, 14, Style.Row<HBoxContainer>(12, Style.Icon("symbol_gold", 60), Style.Row<VBoxContainer>(-2, _goal, _goalHint)));
        root.AddChild(_goalPanel);
        Pin(_goalPanel, Control.LayoutPreset.BottomLeft, 16, -10);
        _goalPanel.GrowVertical = Control.GrowDirection.Begin;

        _repeat = Style.Button("", "gold", () => RepeatPressed?.Invoke());
        (_repeat.FocusMode, _repeat.CustomMinimumSize, _repeat.Visible) = (Control.FocusModeEnum.None, new Vector2(330, 64), false);
        _repeatLabel.AddThemeFontOverride("font", Style.Display);
        Fill(_repeat, Style.Row<HBoxContainer>(12, _repeatLabel, new KeyCap(() => Keys.Label(Keys.Repeat), "L3")));
        root.AddChild(_repeat);
        Pin(_repeat, Control.LayoutPreset.CenterBottom, -165, -190);

        _zoneTag = Style.Panel("tafel_dunkel", 24, 10, _zone);
        root.AddChild(_zoneTag);

        foreach (var (side, preset) in new[] { (_left, Control.LayoutPreset.CenterLeft), (_right, Control.LayoutPreset.CenterRight) })
        {
            root.AddChild(side);
            side.SetAnchorsAndOffsetsPreset(preset);
            side.GrowVertical = Control.GrowDirection.Both;
        }

        (_left.OffsetLeft, _right.OffsetLeft, _right.OffsetRight, _right.GrowHorizontal) = (10, -10, -10, Control.GrowDirection.Begin);

        // Oben an der Seite ist Platz für das Fenster mit dem Gesicht, die Wegweiser beginnen darunter.
        _left.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _right.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        (_left.OffsetTop, _left.GrowVertical) = (_right.OffsetTop, _right.GrowVertical) = (FaceTop + 256, Control.GrowDirection.End);
        root.AddChild(_eyeFrame);

        root.AddChild(_result);
        root.AddChild(BuildNotice());
        _result.ContinuePressed += () => ContinuePressed?.Invoke();

        var ring = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.12f), BorderColor = new Color(1, 0.85f, 0.4f), AntiAliasing = true };
        ring.SetBorderWidthAll(3);
        ring.SetCornerRadiusAll(13);
        _pointer.AddThemeStyleboxOverride("panel", ring);
        root.AddChild(_pointer);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        // Der Zähler läuft hoch, statt zu springen, und hüpft dabei kurz.
        var before = (int)_shownGold;
        _shownGold = Mathf.MoveToward(_shownGold, _gold, Math.Max(20, Math.Abs(_gold - _shownGold) * 6) * (float)delta);
        _storage.Text = ((int)_shownGold).ToString();
        _storage.PivotOffset = new Vector2(0, _storage.Size.Y / 2);
        _storage.Scale = (int)_shownGold > before ? Vector2.One * 1.12f : _storage.Scale.Lerp(Vector2.One, 1 - Mathf.Exp(-8 * (float)delta));
        RunNotes(delta);
        var pulse = 1 + 0.25f * (0.5f + 0.5f * (float)Math.Sin(_time * 7));
        foreach (var (place, button) in _edges)
        {
            button.SelfModulate = _alerts.Contains(place) ? new Color(pulse, pulse, pulse) : Colors.White;
        }
    }

    /// <summary>Reiht einen Einführungstext ein. Jeder bleibt lange genug stehen, auch wenn der nächste schon wartet.</summary>
    public void Note(string key) => _notes.Enqueue(key);

    /// <summary>Was sofort zählt, verdrängt den Zettel, der gerade hängt.</summary>
    public void Urgent(string key)
    {
        var waiting = _notes.ToArray();
        ClearNotes();
        foreach (var note in waiting.Prepend(key))
        {
            _notes.Enqueue(note);
        }
    }

    /// <summary>Die Nacht ist vorbei, kein Text mehr.</summary>
    public void ClearNotes()
    {
        _notes.Clear();
        _shownNote = null;
    }

    /// <summary>Das nächste Fach, das gerade etwas tut. Damit wandern die Schultertasten des Gamepads durch die Leiste.</summary>
    public string? NextTool(string? from, int step)
    {
        var free = _tools.Where(t => t.Value is { Visible: true, Disabled: false }).Select(t => t.Key).ToList();
        var at = from is null ? -1 : free.IndexOf(from);
        return free.Count == 0 ? null : free[at < 0 ? step > 0 ? 0 : free.Count - 1 : (at + step + free.Count) % free.Count];
    }

    /// <summary>Wie weit der Rückzug schon gehalten ist, 0 bis 1.</summary>
    public void ShowHeld(float share) => _held.AnchorRight = share;

    public void ShowHorn(bool visible, float share) => (_horn.Visible, _hornHeld.AnchorRight) = (visible, share);

    private void RunNotes(double delta)
    {
        _noteTime += delta;
        if (_shownNote is not null && _noteTime > (_notes.Count > 0 ? 5 : 9))
        {
            _shownNote = null;
        }

        if (_shownNote is null && _notes.TryDequeue(out var next))
        {
            (_shownNote, _noteTime) = (next, 0);
            _note.Text = Tr(Session.Words($"NOTE_{next.ToUpperInvariant()}"));
            NoteShown?.Invoke(next);
        }

        _notePanel.Visible = _shownNote is not null;
        _notePanel.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_noteTime * 3, 0, 1));
    }

    /// <summary>Das Fenster bleibt nach dem Traum noch kurz offen, damit es an der Grenze nicht flackert.</summary>
    /// <param name="left">Links statt rechts, damit es die Schulter nicht verdeckt.</param>
    public void ShowFace(bool restless, bool left, float delta)
    {
        _faceTime = restless ? 2 : _faceTime - delta;
        Pin(_eyeFrame, left ? Control.LayoutPreset.TopLeft : Control.LayoutPreset.TopRight, left ? 16 : -10, FaceTop);
        _eyeFrame.GrowHorizontal = left ? Control.GrowDirection.End : Control.GrowDirection.Begin;
    }

    /// <param name="slid">Nach dem Umdrehen warten Maschinen darauf, wieder hinaufzukommen.</param>
    public void Show(RunEngine engine, RunState state, string? selected, bool cartSelected, bool slid)
    {
        var night = engine.Data.Balance.RunSeconds;
        var left = Math.Max(0, night - GiantCore.SimTime.ToSeconds(state.Tick));
        var (passed, timer) = (1 - (float)(left / night), "RUN_TIMER");
        if (state.Evacuation is { } leaving)
        {
            // Beim Abzug zählt die Leiste herunter, wie lange noch verladen werden kann.
            left = Math.Max(0, GiantCore.SimTime.ToSeconds(leaving.EndTick - state.Tick));
            (passed, timer) = (1 - (float)(left / GiantCore.SimTime.ToSeconds(leaving.EndTick - leaving.StartTick)), "EVACUATION_TIMER");
        }

        _night.Set(passed, string.Format(Tr(timer), TimeSpan.FromSeconds(Math.Ceiling(left)).ToString(@"m\:ss")));
        _gold = (int)state.Secured;
        foreach (var (key, slot) in _tools)
        {
            var isTool = engine.Data.Tools.ContainsKey(key);
            var remaining = key == "wagen" ? state.Carts.Count : isTool ? engine.UsesLeft(state, key) : engine.Remaining(state, key);
            slot.Visible = key == "wagen" || (isTool ? engine.Loadout.Tools.Contains(key) && (engine.Data.Giant.TurnOver is not null || !engine.Data.Tools[key].Turns) : engine.Loadout.Machines.GetValueOrDefault(key) > 0);
            slot.Set(remaining, selected == key || (key == "wagen" && cartSelected),
                state.Result is not null || (key != "wagen" && (remaining == 0 || state.Evacuation is not null)));
        }

        ShowChamber(engine, state);
        _retreat.Disabled = state.Evacuation is not null && state.Chamber is not { LeaveTick: null };
        var chosen = cartSelected ? "wagen" : selected;
        var quiet = state.Evacuation is { Reason: EndReason.Retreat };
        _hint.Text = (quiet ? string.Format(Tr(Session.Words("HINT_QUIET")), engine.Data.Balance.Retreat.Bonus * 100) : "") + (state.Evacuation is null && chosen is null && !Pad.Active ? Keys.DigHint() : Tr((state.Evacuation is not null ? "HINT_EVACUATE" : chosen switch { "wagen" => "HINT_CART", null => "HINT_DIG", _ when engine.Data.Tools.TryGetValue(chosen, out var tool) && tool.TwitchSeconds == 0 => "HINT_USE", _ => "HINT_PLACE" })
            + (Pad.Active ? "_PAD" : "")));
        // Wer schon ein paar Läufe hinter sich hat, kennt die Grundlagen. In der Pause stehen sie weiter.
        _hint.SelfModulate = chosen is null && state.Evacuation is null && Session.Profile.Runs >= 3 ? Colors.Transparent : Colors.White;
        _repeatLabel.Text = slid ? "PLACE_AGAIN" : "REPEAT_NIGHT";
        _repeat.Visible = slid || Session.Profile.LastNight is not null && state is { Machines.Count: 0, Evacuation: null } && state.Carts.All(c => c.ZoneKey is null);
        _hint.Visible = state.Result is null && state.Chamber is null;
        _bar.Visible = _night.Visible = _pause.Visible = _plaque.Visible = state.Result is null;

        // Name und Wirkung über der Leiste, für das Fach unter dem Zeiger oder das gewählte.
        var shown = _hovered ?? chosen;
        _toolTag.Visible = shown is not null && state.Result is null;
        if (shown is not null)
        {
            _toolName.Text = Tr($"ITEM_{shown.ToUpperInvariant()}");
            _toolInfo.Text = Tr(Session.Words($"INFO_{shown.ToUpperInvariant()}"));
        }

        _toolTag.Visible &= state.Chamber is null;

        // Das Fenster geht auf, sobald seine Augen rollen. Ist sein Gesicht im Bild, braucht es das nicht.
        _eyeFrame.Visible = (_faceTime > 0 || state.Evacuation is not null || _shownNote is "traum" or "rede_ruhig" or "rede_unruhig") && state.Result is null && FaceAway;
    }

    private void ShowChamber(RunEngine engine, RunState state)
    {
        _shelf.Visible = state.Chamber is null;
        _goalPanel.Visible = state.Chamber is not null && state.Result is null;
        _retreatName.Text = state.Chamber is null ? "RETREAT" : "FLEE";
        if (state.Chamber is not { } chamber || engine.Data.Balance.Horn is not { } rule)
        {
            return;
        }

        _goal.Text = $"{(int)chamber.Carried} / {(int)rule.Goal}";
        _goal.AddThemeColorOverride("font_color", chamber.Carried >= rule.Goal ? new Color(0.72f, 0.86f, 0.52f) : Style.Gold);
        _goalHint.Text = Tr(chamber.LeaveTick is not null ? "CHAMBER_FLEES" : chamber.Carried >= rule.Goal ? "CHAMBER_ENOUGH" : "CHAMBER_GOAL");
        _goalPanel.ResetSize();
    }

    /// <summary>
    /// Wegweiser am Bildrand für alles, was gerade außerhalb des Bilds liegt. Rot und mit Ausrufezeichen meldet er nur, was man dort
    /// auch sehen könnte: eine offene Ader oder einen Muskel, der sich spannt.
    /// </summary>
    /// <param name="places">Ort, Seite (unter 0 links, über 0 rechts, 0 im Bild) und ob dort etwas geschieht.</param>
    public void ShowEdges(IEnumerable<(string Place, int Side, bool Alert)> places)
    {
        foreach (var (place, side, alert) in places)
        {
            if (!_edges.TryGetValue(place, out var button))
            {
                button = _edges[place] = new Button
                {
                    FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 56), Icon = Style.Picture(place == "kopf" ? $"symbol_{OfferCard.Picture(Session.Giant)}" : $"symbol_zone_{place}"),
                };
                button.AddThemeConstantOverride("icon_max_width", 40);
                button.AddThemeFontSizeOverride("font_size", 20);
                button.Pressed += () => PlacePressed?.Invoke(place);
                _left.AddChild(button);
            }

            button.Visible = side != 0;
            if (side == 0)
            {
                _alerts.Remove(place);
                continue;
            }

            var parent = side > 0 ? _right : _left;
            var moved = button.GetParent() != parent;
            if (moved)
            {
                button.Reparent(parent);
            }

            if ((alert ? _alerts.Add(place) : _alerts.Remove(place)) || moved || button.Text.Length == 0)
            {
                button.Text = Tr($"ZONE_{place.ToUpperInvariant()}") + (alert ? "!" : "");
                button.SizeFlagsHorizontal = side < 0 ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ShrinkEnd;
                var sign = side < 0 ? "schild_links" : "schild_rechts";
                button.AddThemeStyleboxOverride("normal", Sign(alert ? $"{sign}_gold" : sign, side));
                button.AddThemeStyleboxOverride("hover", Sign($"{sign}_hell", side));
                button.AddThemeStyleboxOverride("pressed", Sign(sign, side));
            }
        }
    }

    /// <summary>Mitte des Wegweisers, für den Klick-Test. Ist er nicht zu sehen, ein Punkt außerhalb.</summary>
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
        _zoneTag.Visible = zone is not null;
        if (zone is not null)
        {
            _zone.Text = Tr($"ZONE_{zone.ToUpperInvariant()}");
            _zoneTag.ResetSize();
            _zoneTag.Position = (at + new Vector2(-_zoneTag.Size.X / 2, -130)).Round();
        }
    }

    /// <param name="lesson">Beim ersten Erwachen steht dabei, woran man es hätte merken können.</param>
    public void SetResult(RunResult result, int best, bool record, bool lesson, int? place = null) => _result.Fill(result, best, record, lesson, place);

    private void BuildBar(Control root)
    {
        var slots = Style.Row<HBoxContainer>(Session.Full ? 2 : 6);
        var data = Session.Data;
        // Mit dem Kissen sind es dreizehn Fächer, die passen nur etwas schmaler nebeneinander.
        var side = data.Tools.Values.Any(t => t.Turns) && Session.Workshop.Tonight(Session.Profile).Giant.TurnOver is not null ? 71 : 78;
        // Erst die Maschinen, dann die Werkzeuge.
        foreach (var (key, label) in PadLabels.Where(p => p.Key == data.Cart.Key || data.Machines.ContainsKey(p.Key) || data.Tools.ContainsKey(p.Key)).OrderBy(p => data.Tools.ContainsKey(p.Key)))
        {
            var slot = _tools[key] = new ToolSlot(key, label, side);
            slot.Pressed += () => ToolPressed?.Invoke(key);
            slot.MouseEntered += () => _hovered = key;
            slot.MouseExited += () => _hovered = _hovered == key ? null : _hovered;
            slots.AddChild(slot);
        }

        var shelf = _shelf = Style.Panel("tafel_dunkel", 24, 10, slots);
        (_retreat, var retreatContent) = (Style.Button("", "rot", () => { }),
            Style.Row<HBoxContainer>(8, Style.Icon("symbol_rueckzug", 54), Style.Row<VBoxContainer>(0, _retreatName, new KeyCap(() => string.Format(Tr("KEY_HOLD"), Keys.Label(Keys.Retreat)), "KEY_HOLD_Y"))));
        (_retreat.FocusMode, _retreat.CustomMinimumSize) = (Control.FocusModeEnum.None, new Vector2(226, 78));
        _retreat.AddChild(_held);
        _held.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (_held.AnchorRight, _held.OffsetTop, _held.OffsetBottom) = (0, 6, -12);
        Fill(_retreat, retreatContent);

        // Kein Kasten so breit wie das Bild: Daneben bleibt der Boden mit den Wagen zu sehen.
        _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hint.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.03f, 0.03f, 0.9f));
        _hint.AddThemeConstantOverride("outline_size", 5);
        _hint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        // Zwölf Fächer lassen keinen Platz daneben, dann steht der Hinweis über dem Rückzug.
        var beside = Session.Full ? new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore } : _hint;
        var bar = Style.Row<HBoxContainer>(16, shelf, beside, _retreat);
        _bar = bar;
        if (Session.Full)
        {
            root.AddChild(_hint);
            _hint.CustomMinimumSize = new Vector2(430, 0);
            _hint.HorizontalAlignment = HorizontalAlignment.Right;
            Pin(_hint, Control.LayoutPreset.BottomRight, -16, -112);
            (_hint.GrowHorizontal, _hint.GrowVertical) = (Control.GrowDirection.Begin, Control.GrowDirection.Begin);
        }

        foreach (var child in new Control[] { shelf, beside, _retreat })
        {
            child.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        }

        root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        bar.GrowVertical = Control.GrowDirection.Begin;
        (bar.OffsetLeft, bar.OffsetRight, bar.OffsetTop, bar.OffsetBottom) = (16, -16, -100, -10);

        _toolTag = Style.Panel("tafel_dunkel", 24, 12, Style.Row<HBoxContainer>(12, _toolName, _toolInfo));
        root.AddChild(_toolTag);
        Pin(_toolTag, Control.LayoutPreset.BottomLeft, 16, -112);
        _toolTag.GrowVertical = Control.GrowDirection.Begin;
    }

    /// <summary>Zettel für die Einführungstexte, oben in der Mitte.</summary>
    private Control BuildNotice()
    {
        (_note.AutowrapMode, _note.CustomMinimumSize, _note.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(600, 0), HorizontalAlignment.Center);
        _notePanel = Style.Panel("pergament", 16, 11, _note);
        _notePanel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _notePanel.Visible = false;
        var column = Style.Row<VBoxContainer>(8, _notePanel);
        column.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        column.GrowHorizontal = Control.GrowDirection.Both;
        (column.OffsetTop, column.OffsetBottom) = (56, 56);
        return column;
    }

    /// <summary>Fenster mit seinem Gesicht, oben an der Seite. Zeigt dieselbe Welt mit einer zweiten Kamera.</summary>
    private void BuildEye()
    {
        var viewport = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        viewport.AddChild(EyeCamera);
        _eye.AddChild(viewport);
        (_eye.CustomMinimumSize, _eye.MouseFilter) = (new Vector2(380, 212), Control.MouseFilterEnum.Ignore);
        _eyeFrame = Style.Panel("tafel", 24, 11, _eye);
        _eyeFrame.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    /// <summary>Hängt etwas mit festem Abstand an eine Kante oder Ecke. Die Größe folgt dem Inhalt.</summary>
    private static void Pin(Control control, Control.LayoutPreset preset, float x, float y)
    {
        control.SetAnchorsPreset(preset);
        (control.OffsetLeft, control.OffsetRight, control.OffsetTop, control.OffsetBottom) = (x, x, y, y);
    }

    /// <summary>Setzt eigenen Inhalt mittig in einen Knopf.</summary>
    internal static void Fill(Button button, Control content)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.AddChild(content);
        button.AddChild(center);
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.OffsetBottom = -6;
    }

    private static StyleBoxTexture Sign(string name, int side)
    {
        var box = Style.Frame(name, 20, 8);
        var (point, end) = (30f, 18f);
        (box.TextureMarginLeft, box.TextureMarginRight) = side < 0 ? (point, end) : (end, point);
        (box.ContentMarginLeft, box.ContentMarginRight) = side < 0 ? (point, end) : (end, point);
        (box.TextureMarginTop, box.TextureMarginBottom) = (27, 27);
        return box;
    }
}
