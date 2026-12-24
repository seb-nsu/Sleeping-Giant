using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Werkstatt zwischen den Läufen: links Maschinen, Werkzeuge und Zonen, rechts die drei Äste mit Upgrades. Dahinter schläft Brom.</summary>
public partial class WorkshopScene : Control
{
    private const double BreathSeconds = 7;

    private readonly Dictionary<string, OfferCard> _offers = [];
    private readonly GiantView _giant = new();
    private readonly Label _gold = Style.Title("0", 38);
    private readonly Label _name = Style.Text("", 24, Style.Ink), _info = Style.Text("", 17, Style.Ink), _state = Style.Text("", 16, new Color(0.45f, 0.22f, 0.12f));
    private readonly TextureRect _picture = Style.Icon("symbol_hacke", 72);
    private readonly Options _options = new(null, "OPTIONS_TITLE");
    private Button _start = null!;
    private string _shown = "";
    private float _shownGold;
    private double _time;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, MouseFilter) = (Style.Theme, MouseFilterEnum.Ignore);
        BuildView();

        var page = Style.Row<VBoxContainer>(12);
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 16);

        var title = Style.Title("WORKSHOP", 46, Style.Paper);
        title.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _gold.CustomMinimumSize = new Vector2(100, 0);
        _gold.HorizontalAlignment = HorizontalAlignment.Right;
        // Zwischen Titel und Gold hängt der Zettel mit der Laune der nächsten Nacht.
        var tonight = Style.Text("TONIGHT", 15, new Color(0.45f, 0.22f, 0.12f));
        var mood = Style.Text($"NOTE_LAUNE_{Session.Profile.Mood?.ToUpperInvariant()}", 20, Style.Ink);
        tonight.HorizontalAlignment = mood.HorizontalAlignment = HorizontalAlignment.Center;
        var news = Style.Panel("pergament", 16, 10, Style.Row<VBoxContainer>(0, tonight, mood));
        (news.SizeFlagsVertical, news.Visible) = (SizeFlags.ShrinkCenter, Session.Data.Moods.Any(m => m.Key == Session.Profile.Mood));
        var space = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        // Titel und Gold liegen über dem Bild und nehmen den Regalen keinen Platz weg.
        var head = Style.Row<HBoxContainer>(12, title, news, space, Style.Panel("tafel_dunkel", 24, 12, Style.Row<HBoxContainer>(10, _gold, Style.Icon("symbol_gold", 72))));
        AddChild(head);
        head.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide, LayoutPresetMode.Minsize, 16);

        var columns = Style.Row<HBoxContainer>(10);
        columns.SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkEnd;
        page.AddChild(columns);
        var data = Session.Data;
        Column(columns, "EQUIPMENT", data.Machines.Keys.Append(data.Cart.Key));
        Column(columns, "TOOLS_AND_ZONES", data.Tools.Keys.Concat(data.Balance.ZoneOffers.Select(z => z.Key)).Append(data.Balance.Finale.Key));
        foreach (var branch in data.Upgrades.Values.GroupBy(u => u.Branch))
        {
            Column(columns, $"BRANCH_{branch.Key.ToUpperInvariant()}", branch.Select(u => u.Key));
        }

        page.AddChild(BuildFoot());
        AddChild(_options);
        Music.Play(this, "werkstatt");
        _shownGold = (float)Session.Profile.Gold;
        Refresh();
        // Zuerst steht unten das Ziel der Demo, danach das erste Angebot, das man bezahlen kann.
        Describe(Session.Profile.Climbed ? _offers.OrderBy(o => o.Value.Disabled).First().Key : Session.Data.Balance.Finale.Key);
        _start.GrabFocus();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _giant.Animate((float)delta, 0, (float)(_time / BreathSeconds % 1), false);
        var gold = (float)Session.Profile.Gold;
        _shownGold = Mathf.MoveToward(_shownGold, gold, Mathf.Max(60, Mathf.Abs(gold - _shownGold) * 7) * (float)delta);
        _gold.Text = ((int)_shownGold).ToString();
        Session.Test?.WorkshopFrame(this, key => _offers[key].GetGlobalRect().GetCenter());
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Options.IsToggle(@event) && @event is not InputEventJoypadButton { ButtonIndex: JoyButton.Start })
        {
            _options.Toggle();
            return;
        }

        // Eingabe greift, wenn ein gesperrter Knopf den Fokus hat und sie deshalb nicht annimmt. Auf dem Gamepad
        // startet dafür nur die Menü-Taste, sonst begänne A auf einem zu teuren Angebot aus Versehen den Lauf.
        if (@event is InputEventKey ? @event.IsActionPressed("ui_accept") : @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start })
        {
            StartRun();
        }
    }

    private void StartRun() => GetTree().ChangeSceneToFile(Boot.RunScene);

    /// <summary>Brom schläft hinter der Werkstatt, abgedunkelt, damit die Schrift gut zu lesen bleibt.</summary>
    private void BuildView()
    {
        AddChild(new Scenery());
        AddChild(_giant);
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 9.2f, RotationDegrees = new Vector3(-14, 0, 0), Position = new Vector3(0, 6.77f, 29.7f) };
        AddChild(camera);
        var pixels = Look.Pixels();
        (pixels.Layer, pixels.Visible) = (-1, Options.CoarsePixels);
        AddChild(pixels);
        var shade = new ColorRect { Color = new Color(0.05f, 0.03f, 0.07f, 0.18f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Unten: Zettel mit dem Angebot unter dem Zeiger und der große Knopf für den nächsten Lauf.</summary>
    private HBoxContainer BuildFoot()
    {
        _name.AddThemeFontOverride("font", Style.Display);
        var text = Style.Row<VBoxContainer>(0, _name, _info, _state);
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var note = Style.Panel("pergament", 16, 14, Style.Row<HBoxContainer>(16, _picture, text));
        (note.SizeFlagsHorizontal, note.CustomMinimumSize) = (SizeFlags.ExpandFill, new Vector2(0, 108));

        _start = Style.Button("", "gold", StartRun);
        _start.CustomMinimumSize = new Vector2(380, 92);
        _start.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var label = Style.Text("START_RUN", 34, Style.Ink);
        label.AddThemeFontOverride("font", Style.Display);
        Hud.Fill(_start, Style.Row<HBoxContainer>(14, label, new KeyCap(() => "KEY_ENTER", "KEY_MENU")));
        return Style.Row<HBoxContainer>(16, note, _start);
    }

    private void Column(HBoxContainer columns, string title, IEnumerable<string> keys)
    {
        var column = Style.Row<VBoxContainer>(6, Style.Title(title, 20));
        var panel = Style.Panel("tafel_dunkel", 24, 12, column);
        (panel.SizeFlagsHorizontal, panel.SizeFlagsVertical, panel.CustomMinimumSize) = (SizeFlags.ExpandFill, SizeFlags.Fill, new Vector2(241, 0));
        columns.AddChild(panel);
        foreach (var key in keys)
        {
            var card = _offers[key] = new OfferCard(key);
            card.Pressed += () => Buy(key);
            card.MouseEntered += () => Describe(key);
            card.FocusEntered += () => Describe(key);
            column.AddChild(card);
        }
    }

    private void Buy(string key)
    {
        if (Session.Workshop.Check(Session.Profile, key) == Offer.Available)
        {
            Session.Update(Session.Workshop.Buy(Session.Profile, key));
            if (key == Session.Data.Balance.Finale.Key)
            {
                GetTree().ChangeSceneToFile(Boot.FinaleScene);
                return;
            }

            Refresh();
            Describe(key);
            _offers[key].Celebrate();
            if (!Pad.Active)
            {
                _start.GrabFocus(); // Damit Eingabe nach dem Kauf den Lauf startet.
            }
        }
    }

    private void Refresh()
    {
        foreach (var card in _offers.Values)
        {
            card.Refresh();
        }
    }

    private void Describe(string key)
    {
        _shown = key;
        var (shop, profile) = (Session.Workshop, Session.Profile);
        _picture.Texture = Style.Picture($"symbol_{OfferCard.Picture(key)}");
        _name.Text = Tr($"ITEM_{key.ToUpperInvariant()}");
        _info.Text = Tr($"INFO_{key.ToUpperInvariant()}");
        _state.Text = shop.Check(profile, _shown) switch
        {
            Offer.Available => Tr(Pad.Active ? "OFFER_BUY_PAD" : "OFFER_BUY"),
            Offer.TooExpensive => string.Format(Tr("OFFER_MISSING"), (int)System.Math.Ceiling(shop.Price(profile, key) - profile.Gold)),
            Offer.Locked => OfferCard.Needs(this, key),
            _ => Tr(OfferCard.Owned(key) > 0 ? "OFFER_FULL" : "OFFER_OWNED"),
        };
    }
}
