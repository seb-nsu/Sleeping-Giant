using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>Abrechnung nach einem Lauf. Die Beute zählt hoch, ein neuer Bestwert bekommt ein Schild.</summary>
public partial class ResultPanel : ColorRect
{
    private const float CountSeconds = 0.9f;

    private readonly Label _title = Style.Title("", 44), _secured = Style.Title("0", 60), _crystals = Number(), _hearts = Number(), _bonus = Number(), _left = Number(), _chamber = Number(), _flight = Number(), _best = Number(), _place = Style.Title("", 24, Style.Paper), _record = Style.Title("RESULT_RECORD", 24, Style.Paper);
    private readonly TextureRect _picture = Style.Icon("symbol_rueckzug", 144);
    private readonly TextureRect _medal = Style.Icon("symbol_medaille_gold", 60);
    private readonly Label _lesson = Style.Text(Session.Words("NOTE_ERWACHT"), 18, Style.Ink);
    private Control _lessonNote = null!, _bestLine = null!;
    private Control _panel = null!, _placeLine = null!, _recordTag = null!, _chamberLine = null!, _flightLine = null!, _crystalLine = null!, _heartLine = null!, _bonusLine = null!;
    private readonly HBoxContainer _prizes = Style.Row<HBoxContainer>(8);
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
        var label = Style.Text(Session.Challenge is null ? "TO_WORKSHOP" : "TO_CHALLENGES", 28, Style.Ink);
        label.AddThemeFontOverride("font", Style.Display);
        Hud.Fill(next, Style.Row<HBoxContainer>(14, label, new KeyCap(() => "KEY_ENTER", "A")));

        _recordTag = Style.Panel("knopf_rot", 14, 12, _record);
        _recordTag.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var loot = Style.Row<HBoxContainer>(14, Style.Icon("symbol_gold", 72), _secured);
        loot.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var secured = Style.Text("RESULT_SECURED", 18, Style.Faded);
        foreach (var centered in new[] { _title, secured })
        {
            centered.HorizontalAlignment = HorizontalAlignment.Center;
        }

        (_crystalLine, _bonusLine) = (Line("RESULT_CRYSTALS", _crystals, "symbol_kristall"), Line("RESULT_BONUS", _bonus));
        _placeLine = Style.Row<HBoxContainer>(10, _medal, _place);
        (_placeLine.SizeFlagsHorizontal, _placeLine.Visible) = (SizeFlags.ShrinkCenter, Session.Challenge is not null);
        _bestLine = Line("RESULT_BEST", _best);
        (_chamberLine, _flightLine) = (Line("RESULT_CHAMBER", _chamber), Line("RESULT_FLIGHT", _flight, "symbol_rueckzug"));
        _heartLine = Line("RESULT_HEARTS", _hearts, "symbol_herzstein");
        (_lesson.AutowrapMode, _lesson.CustomMinimumSize, _lesson.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(390, 0), HorizontalAlignment.Center);
        _lessonNote = Style.Panel("pergament", 16, 11, _lesson);
        var left = Line(Session.Words("RESULT_LEFT"), _left);
        left.Modulate = new Color(1, 1, 1, 0.62f); // Klein und blass: Der Blick gehört dem, was man geschafft hat.
        var page = Style.Row<VBoxContainer>(10, new Control { CustomMinimumSize = new Vector2(0, 30) }, _title, _lessonNote, Style.Row<VBoxContainer>(-4, secured, loot), _placeLine, _recordTag, _prizes,
            _chamberLine, _flightLine, _heartLine, _crystalLine, _bonusLine, _bestLine, left, new Control { CustomMinimumSize = new Vector2(0, 4) }, next);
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

    /// <summary>Was diese Nacht außer Gold gebracht hat: eine geschaffte Stufe und neue Erfolge.</summary>
    public void SetPrizes(string? level, IEnumerable<string> achievements)
    {
        var names = achievements.Select(a => (Picture: RecordsPanel.Picture(a), Text: $"ACH_{a.ToUpperInvariant()}")).ToList();
        if (level is not null)
        {
            names.Insert(0, ($"symbol_{level}", "LEVEL_DONE"));
        }

        _prizes.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _prizes.Visible = names.Count > 0;
        foreach (var (picture, text) in names.Take(2))
        {
            _prizes.AddChild(Style.Panel("pergament", 16, 8, Style.Row<HBoxContainer>(6, Style.Icon(picture, 40), Style.Text(text, 16, Style.Ink))));
        }

        if (names.Count > 2)
        {
            _prizes.AddChild(Style.Title($"+{names.Count - 2}", 22, Style.Paper));
        }
    }

    public void Fill(RunResult result, int best, bool record, bool lesson, int? place)
    {
        var (title, picture) = result.Reason switch
        {
            EndReason.Woke => (Session.Words("WOKE_TITLE"), "symbol_vorahnung"),
            EndReason.Morning => ("MORNING_TITLE", "sonne"),
            EndReason.Horn => (result.Won ? "HORN_WON" : result.FlightSeconds is null ? "HORN_CAUGHT" : "HORN_LITTLE", "symbol_horn"),
            _ => ("RETREAT_TITLE", "symbol_rueckzug"),
        };
        // Neben dem stehenden Brom statt vor ihm.
        _center.OffsetLeft = result.Reason is EndReason.Woke or EndReason.Horn ? 420 : 0;
        (_chamberLine.Visible, _flightLine.Visible) = (result.Reason == EndReason.Horn, result.FlightSeconds is not null);
        (_chamber.Text, _flight.Text) = ($"{(int)result.Chamber} / {(int)(Session.Data.Balance.Horn?.Goal ?? 0)}", Seconds(result.FlightSeconds ?? 0));
        if (Session.Challenge is { } challenge)
        {
            var medal = challenge.Score(result) is { } score ? challenge.MedalFor(score) : Medal.None;
            ChallengeScene.ShowMedal(_medal, medal);
            _medal.Visible = medal != Medal.None;
            _place.Text = place is null ? Tr("CHALLENGE_MISSED") : string.Format(Tr("CHALLENGE_PLACE"), place);
        }

        _title.Text = title;
        _picture.Texture = Style.Picture(picture);
        _gold = (int)result.Secured;
        (_crystals.Text, _bonus.Text) = (((int)result.Crystals).ToString(), $"+{(int)result.Bonus}");
        (_hearts.Text, _heartLine.Visible) = (result.Hearts.ToString(), result.Hearts > 0 && Session.Challenge is null);
        (_crystalLine.Visible, _bonusLine.Visible) = (result.Crystals >= 1, result.Bonus >= 1);
        (_left.Text, _best.Text, _recordTag.Visible) = (((int)result.Left).ToString(), best.ToString(), record && !lesson);
        (_lessonNote.Visible, _bestLine.Visible) = (lesson, !lesson && Session.Challenge is not { Timed: true }); // Beides zusammen wäre zu hoch, und beim ersten Mal ist alles Bestwert.
    }

    /// <summary>Zeit mit einer Nachkommastelle. Das exportierte Spiel kennt keine Länderformate, das Komma steht deshalb in den Texten.</summary>
    public static string Seconds(double seconds)
    {
        var tenths = (int)Math.Round(seconds * 10);
        return string.Format(TranslationServer.Translate("SECONDS"), tenths / 10, tenths % 10);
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

    private static HBoxContainer Line(string text, Label number, string picture = "symbol_muenze")
    {
        var name = Style.Text(text, 20);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Style.Row<HBoxContainer>(8, name, number, Style.Icon(picture, 32));
    }
}
