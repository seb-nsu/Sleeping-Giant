using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Herausforderungen nach dem Abspann: links die festen Nächte, rechts Ausrüstung, Medaillen und Bestenliste.</summary>
public partial class ChallengeScene : Control
{
    private const double BreathSeconds = 7;

    private readonly Dictionary<Challenge, (Button Card, Label Score, TextureRect Medal)> _cards = [];
    private readonly Label _name = Style.Title("", 32), _about = Style.Text("", 18), _all = Style.Text("CHALLENGE_ALL", 18, Style.Gold), _empty = Style.Text("CHALLENGE_EMPTY", 18, Style.Faded);
    private readonly HFlowContainer _gear = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly HBoxContainer _medals = Style.Row<HBoxContainer>(28);
    private readonly GridContainer _board = new() { Columns = 4, MouseFilter = MouseFilterEnum.Ignore };
    private GiantView _giant = null!;
    private Button _start = null!;
    private Challenge _shown = null!;
    private double _time;

    public override void _Ready()
    {
        var last = Session.Challenge;
        Session.EndChallenge();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, MouseFilter) = (Style.Theme, MouseFilterEnum.Ignore);
        var challenges = Session.Data.Balance.Challenges;
        // Oben die Nacht des Tages, darunter die festen.
        var daily = Session.Daily;
        challenges = [daily, .. challenges];
        _shown = challenges.FirstOrDefault(c => c.Key == last?.Key) ?? challenges[Session.Test is null ? 0 : 1];
        BuildView();

        var list = Style.Row<VBoxContainer>(8);
        list.CustomMinimumSize = new Vector2(430, 0);
        foreach (var challenge in challenges)
        {
            list.AddChild(Card(challenge));
        }

        var page = Style.Row<HBoxContainer>(12, list, Details());
        page.SizeFlagsVertical = SizeFlags.ExpandFill;
        var back = Style.Button("CREDITS_BACK", "", Back);
        back.CustomMinimumSize = new Vector2(430, 66);
        _start = Style.Button("CHALLENGE_START", "gold", Start);
        (_start.SizeFlagsHorizontal, _start.CustomMinimumSize) = (SizeFlags.ExpandFill, new Vector2(0, 66));
        var whole = Style.Row<VBoxContainer>(12, Style.Title("CHALLENGES", 42, Style.Paper), page, Style.Row<HBoxContainer>(12, back, _start));
        AddChild(whole);
        whole.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 16);
        Music.Play(this, "werkstatt");
        Describe(_shown);
        _start.GrabFocus();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _giant.Animate((float)delta, 0, (float)(_time / BreathSeconds % 1), false);
        Session.Test?.ChallengeFrame(this, key => _cards.First(c => c.Key.Key == key).Value.Card.GetGlobalRect().GetCenter(), _start.GetGlobalRect().GetCenter());
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Options.IsToggle(@event) || @event.IsActionPressed("ui_cancel"))
        {
            Back();
        }
    }

    private void Back() => GetTree().ChangeSceneToFile(Boot.TitleScene);

    private void Start()
    {
        Session.Begin(_shown);
        GetTree().ChangeSceneToFile(Boot.RunScene);
    }

    private Button Card(Challenge challenge)
    {
        var name = Style.Text(NameOf(challenge), 21);
        name.AddThemeFontOverride("font", Style.Display);
        var best = Session.Board.For(challenge);
        var score = Style.Text(best is [var first, ..] ? Written(challenge, first.Value) : "CHALLENGE_OPEN", 17, best.Count > 0 ? Style.Gold : Style.Faded);
        var text = Style.Row<VBoxContainer>(-2, name, score);
        (text.Alignment, text.SizeFlagsHorizontal) = (BoxContainer.AlignmentMode.Center, SizeFlags.ExpandFill);
        var medal = Style.Icon("symbol_medaille_gold", 60);
        ShowMedal(medal, Session.Board.MedalFor(challenge));
        // Ein Klick wählt nur aus, der Fokus springt dabei auf den Startknopf: Eingabe zweimal beginnt die Nacht.
        var card = Style.Button("", "", () =>
        {
            Describe(challenge);
            _start.GrabFocus();
        });
        card.SizeFlagsVertical = SizeFlags.ExpandFill;
        card.FocusEntered += () => Describe(challenge);
        var row = Style.Row<HBoxContainer>(12, Style.Icon($"symbol_{(challenge.Timed ? "horn" : OfferCard.Picture(challenge.Giant))}", 66), text, medal);
        card.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (row.OffsetLeft, row.OffsetRight, row.OffsetBottom) = (16, -14, -6);
        _cards[challenge] = (card, score, medal);
        return card;
    }

    private PanelContainer Details()
    {
        (_about.AutowrapMode, _about.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(0, 52));
        _gear.AddThemeConstantOverride("h_separation", 12);
        _board.AddThemeConstantOverride("h_separation", 18);
        _board.AddThemeConstantOverride("v_separation", 2);
        var panel = Style.Panel("tafel_dunkel", 24, 20, Style.Row<VBoxContainer>(6,
            _name, _about, Head("EQUIPMENT"), _all, _gear, Head("CHALLENGE_MEDALS"), _medals, Head("CHALLENGE_BOARD"), _empty, _board));
        panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return panel;

        static Label Head(string text) => Style.Text(text, 16, Style.Faded);
    }

    private void Describe(Challenge challenge)
    {
        _shown = challenge;
        foreach (var (key, card) in _cards)
        {
            card.Card.AddThemeStyleboxOverride("normal", Style.ButtonFrame(key == challenge ? "knopf_moos" : "knopf"));
        }

        _name.Text = Tr(NameOf(challenge));
        _about.Text = IsDaily(challenge)
            ? string.Format(Tr("CHALLENGE_DAILY_INFO"), Day(challenge.Key[DailyKit.Prefix.Length..]), Tr($"ITEM_{challenge.Giant.ToUpperInvariant()}"), Tr($"MOOD_{challenge.Mood?.ToUpperInvariant()}"))
            : Tr($"CHALLENGE_{challenge.Key.ToUpperInvariant()}_INFO");
        (_all.Visible, _gear.Visible) = (challenge.Everything, !challenge.Everything);
        Clear(_gear, _medals, _board);
        foreach (var (key, count) in challenge.Machines.Append(new(Session.Data.Cart.Key, challenge.Carts)))
        {
            _gear.AddChild(Style.Row<HBoxContainer>(0, Gear(key), Style.Title($"×{count}", 18, Style.Paper)));
        }

        foreach (var key in challenge.Tools.Concat(challenge.Zones).Concat(challenge.Upgrades))
        {
            _gear.AddChild(Gear(key));
        }

        foreach (var (limit, i) in challenge.Medals.Select((m, i) => (m, i)))
        {
            var icon = Style.Icon("symbol_medaille_gold", 48);
            ShowMedal(icon, (Medal)i);
            _medals.AddChild(Style.Row<HBoxContainer>(6, icon, Style.Title(Written(challenge, limit), 24, Style.Paper)));
        }

        var scores = Session.Board.For(challenge);
        _empty.Visible = scores.Count == 0;
        foreach (var (score, i) in scores.Select((s, i) => (s, i)))
        {
            var medal = Style.Icon("symbol_medaille_gold", 26);
            ShowMedal(medal, challenge.MedalFor(score.Value));
            _board.AddChild(Style.Text($"{i + 1}.", 18, Style.Faded));
            _board.AddChild(medal);
            var value = Style.Title(Written(challenge, score.Value), 20, i == 0 ? Style.Gold : Style.Paper);
            value.CustomMinimumSize = new Vector2(110, 0);
            _board.AddChild(value);
            _board.AddChild(Style.Text(Day(score.Day), 16, Style.Faded));
        }

        ShowGiant(challenge.Giant);

        // Mit dem Zeiger darauf steht der Name da.
        TextureRect Gear(string key)
        {
            var icon = Style.Icon($"symbol_{OfferCard.Picture(key)}", 48);
            (icon.MouseFilter, icon.TooltipText) = (MouseFilterEnum.Stop, Tr($"ITEM_{key.ToUpperInvariant()}"));
            return icon;
        }

        static void Clear(params Control[] boxes)
        {
            foreach (var child in boxes.SelectMany(b => b.GetChildren()))
            {
                child.GetParent().RemoveChild(child);
                child.QueueFree();
            }
        }
    }

    private static bool IsDaily(Challenge challenge) => challenge.Key.StartsWith(DailyKit.Prefix, System.StringComparison.Ordinal);

    private static string NameOf(Challenge challenge) => IsDaily(challenge) ? "CHALLENGE_DAILY" : $"CHALLENGE_{challenge.Key.ToUpperInvariant()}";

    /// <summary>Gold als Zahl, Fluchten als Zeit.</summary>
    public static string Written(Challenge challenge, double score) => challenge.Timed ? ResultPanel.Seconds(score) : ((int)score).ToString();

    /// <summary>Ohne Medaille bleibt das Bild leer, sein Platz aber frei.</summary>
    public static void ShowMedal(TextureRect picture, Medal medal)
    {
        picture.Texture = Style.Picture($"symbol_medaille_{medal switch { Medal.Gold => "gold", Medal.Silver => "silber", _ => "bronze" }}");
        picture.Modulate = medal == Medal.None ? Colors.Transparent : Colors.White;
    }

    /// <summary>2026-12-24 in der Schreibweise der eingestellten Sprache.</summary>
    private string Day(string day) => day.Split('-') is { Length: 3 } parts ? string.Format(Tr("DATE"), parts[0], parts[1], parts[2]) : day;

    private void ShowGiant(string kind)
    {
        if (_giant.Kind == kind)
        {
            return;
        }

        _giant.QueueFree();
        _giant = new GiantView { Kind = kind };
        AddChild(_giant);
    }

    private void BuildView()
    {
        AddChild(new Scenery());
        _giant = new GiantView { Kind = _shown.Giant };
        AddChild(_giant);
        AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 9.2f, RotationDegrees = new Vector3(-14, 0, 0), Position = new Vector3(0, 6.77f, 29.7f) });
        var pixels = Look.Pixels();
        (pixels.Layer, pixels.Visible) = (-1, Options.CoarsePixels);
        AddChild(pixels);
        var shade = new ColorRect { Color = new Color(0.05f, 0.03f, 0.07f, 0.35f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
}
