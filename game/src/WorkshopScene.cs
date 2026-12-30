using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>
/// Werkstatt zwischen den Läufen: links Maschinen, Werkzeuge und Zonen, rechts die drei Äste mit Upgrades. Dahinter schläft Brom.
/// Im fertigen Spiel passt das nicht mehr auf eine Seite, dann sind es zwei: Ausrüstung und Verbesserungen.
/// </summary>
public partial class WorkshopScene : Control
{
    private const double BreathSeconds = 7;
    private const string Splendour = "schmuck";

    private readonly Dictionary<string, OfferCard> _offers = [];
    private GiantView _giant = new();
    private readonly Label _gold = Style.Title("0", 38);
    private readonly Label? _hearts = Session.Full ? Style.Title("0", 38) : null;
    private readonly List<(Button Tab, HBoxContainer Page)> _pages = [];
    private int _page;
    private readonly Label _name = Style.Text("", 24, Style.Ink), _info = Style.Text("", 17, Style.Ink), _state = Style.Text("", 16, new Color(0.45f, 0.22f, 0.12f));
    private readonly TextureRect _picture = Style.Icon("symbol_hacke", 72);
    private readonly Options _options = new(null, "OPTIONS_TITLE");
    private readonly Label _mood = Style.Text("", Session.Full ? 17 : 20, Style.Ink);
    private Button _start = null!;
    private Control _news = null!;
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

        // Im fertigen Spiel stehen dort, wo sonst der Titel ist, die beiden Seiten.
        Control name = Session.Full ? Style.Row<HBoxContainer>(8, Tab("EQUIPMENT", 0), Tab("UPGRADES", 1), Tab("FAME", 2)) : Style.Title("WORKSHOP", 46, Style.Paper);
        name.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _gold.CustomMinimumSize = new Vector2(100, 0);
        _gold.HorizontalAlignment = HorizontalAlignment.Right;
        // Zwischen Titel und Gold hängt der Zettel mit der Laune der nächsten Nacht.
        var tonight = Style.Text("TONIGHT", 15, new Color(0.45f, 0.22f, 0.12f));
        tonight.HorizontalAlignment = _mood.HorizontalAlignment = HorizontalAlignment.Center;
        var news = Style.Panel("pergament", 16, 10, Style.Row<VBoxContainer>(0, tonight, _mood));
        news.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _news = news;
        var space = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        // Titel und Gold liegen über dem Bild und nehmen den Regalen keinen Platz weg.
        var stock = Style.Row<HBoxContainer>(10, _gold, Style.Icon("symbol_gold", 72));
        if (_hearts is not null)
        {
            stock.AddChild(_hearts);
            stock.AddChild(Style.Icon("symbol_herzstein", 48));
        }

        var head = Style.Row<HBoxContainer>(12, name, news, space, Style.Panel("tafel_dunkel", 24, 12, stock));
        AddChild(head);
        head.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide, LayoutPresetMode.Minsize, 16);

        var data = Session.Data;
        var columns = Page(page);
        Column(columns, "EQUIPMENT", [.. data.Machines.Keys, data.Cart.Key, .. Session.Full ? data.Balance.Giants.Select(g => g.Key).Prepend(data.Giant.Key) : []]);
        Column(columns, "TOOLS_AND_ZONES", data.Tools.Keys.Concat(data.Balance.ZoneOffers.Select(z => z.Key)).Append(data.Balance.Finale.Key).Concat(data.Balance.Horn is { } horn ? [horn.Key] : []));
        columns = Session.Full ? Page(page) : columns;
        foreach (var branch in data.Upgrades.Values.Where(u => u.Branch != Splendour).GroupBy(u => u.Branch))
        {
            Column(columns, $"BRANCH_{branch.Key.ToUpperInvariant()}", branch.Select(u => u.Key));
        }

        if (Session.Full)
        {
            // Dritte Seite: wofür man nach dem Horn weiterspielt, und was man schon geschafft hat.
            columns = Page(page);
            Column(columns, "RESTLESS_NIGHTS", data.Balance.Restless.Select(l => l.Key), 1);
            Column(columns, "BRANCH_SCHMUCK", data.Upgrades.Values.Where(u => u.Branch == Splendour).Select(u => u.Key), 1);
            var records = new RecordsPanel();
            records.Hovered += achievement => Tell(RecordsPanel.Picture(achievement), $"ACH_{achievement.ToUpperInvariant()}", $"ACH_{achievement.ToUpperInvariant()}_INFO", Session.Earned().Contains(achievement) ? "ACH_DONE" : "ACH_OPEN");
            (records.SizeFlagsHorizontal, records.SizeFlagsStretchRatio) = (SizeFlags.ExpandFill, 2.3f);
            columns.AddChild(Style.Panel("tafel_dunkel", 24, 12, records));
            columns.GetChild<Control>(-1).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            columns.GetChild<Control>(-1).SizeFlagsStretchRatio = 2.3f;
        }

        page.AddChild(BuildFoot());
        ShowPage(0);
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
        Session.Test?.WorkshopFrame(this, key =>
        {
            ShowPage(key);
            return _offers[key].GetGlobalRect().GetCenter();
        });
    }

    public override void _Input(InputEvent @event) => Pad.Observe(@event);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Options.IsToggle(@event) && @event is not InputEventJoypadButton { ButtonIndex: JoyButton.Start })
        {
            _options.Toggle();
            return;
        }

        if (Session.Full && @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder or JoyButton.RightShoulder })
        {
            ShowPage((_page + (@event is InputEventJoypadButton { ButtonIndex: JoyButton.LeftShoulder } ? _pages.Count - 1 : 1)) % _pages.Count);
            return;
        }

        // Eingabe greift, wenn ein gesperrter Knopf den Fokus hat und sie deshalb nicht annimmt. Auf dem Gamepad
        // startet dafür nur die Menü-Taste, sonst begänne A auf einem zu teuren Angebot aus Versehen den Lauf.
        if (@event is InputEventKey ? @event.IsActionPressed("ui_accept") : @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start })
        {
            StartRun();
        }
    }

    private Button Tab(string text, int page)
    {
        var tab = Style.Button(text, "", () => ShowPage(page));
        (tab.CustomMinimumSize, tab.ToggleMode, tab.SizeFlagsVertical) = (new Vector2(178, 56), true, SizeFlags.ShrinkCenter);
        _pages.Add((tab, null!));
        return tab;
    }

    private HBoxContainer Page(VBoxContainer parent)
    {
        var columns = Style.Row<HBoxContainer>(10);
        columns.SizeFlagsVertical = SizeFlags.Expand | SizeFlags.ShrinkEnd;
        parent.AddChild(columns);
        if (Session.Full)
        {
            var i = _pages.FindIndex(p => p.Page is null);
            _pages[i] = (_pages[i].Tab, columns);
        }

        return columns;
    }

    /// <summary>Schlägt die Seite mit diesem Angebot auf.</summary>
    private void ShowPage(string key) => ShowPage(System.Math.Max(0, _pages.FindIndex(p => p.Page.IsAncestorOf(_offers[key]))));

    private void ShowPage(int page)
    {
        _page = page;
        for (var i = 0; i < _pages.Count; i++)
        {
            _pages[i].Page.Visible = i == page;
            _pages[i].Tab.SetPressedNoSignal(i == page);
            _pages[i].Tab.SelfModulate = i == page ? new Color(1.35f, 1.3f, 1.15f) : new Color(0.7f, 0.68f, 0.72f);
        }

        _start.GrabFocus(); // Sonst bliebe der Fokus auf einer Karte, die nicht mehr zu sehen ist.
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

    private void Column(HBoxContainer columns, string title, IEnumerable<string> keys, int across = 2)
    {
        var column = Style.Row<VBoxContainer>(Session.Full ? 3 : 6, Style.Title(title, 20));
        var panel = Style.Panel("tafel_dunkel", 24, 12, column);
        (panel.SizeFlagsHorizontal, panel.SizeFlagsVertical, panel.CustomMinimumSize) = (SizeFlags.ExpandFill, SizeFlags.Fill, new Vector2(241, 0));
        columns.AddChild(panel);
        Container shelf = column;
        if (Session.Full)
        {
            shelf = new GridContainer { Columns = across };
            shelf.AddThemeConstantOverride("h_separation", 6);
            shelf.AddThemeConstantOverride("v_separation", 4);
            column.AddChild(shelf);
        }

        foreach (var key in keys)
        {
            var card = _offers[key] = new OfferCard(key);
            card.Pressed += () =>
            {
                if (OfferCard.Choosable(key))
                {
                    // Noch einmal auf dieselbe Stufe, und die nächste Nacht ist wieder eine gewöhnliche.
                    var level = OfferCard.LevelOf(key);
                    Session.Update(Core.Meta.Workshop.Choose(Session.Profile, Session.Profile.Level == level ? 0 : level));
                    Refresh();
                    Describe(key);
                }
                else if (OfferCard.Visitable(key))
                {
                    Visit(key);
                }
                else
                {
                    Buy(key);
                }
            };
            card.MouseEntered += () => Describe(key);
            card.FocusEntered += () => Describe(key);
            card.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            shelf.AddChild(card);
        }
    }

    private void Buy(string key)
    {
        if (Session.Workshop.Check(Session.Profile, key) == Offer.Available)
        {
            Session.Update(Session.Workshop.Buy(Session.Profile, key));
            ShowGiant();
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

    /// <summary>Auf einen anderen Riesen wechseln, zu dem der Weg schon offen ist.</summary>
    private void Visit(string giant)
    {
        Session.Update(Core.Meta.Workshop.Visit(Session.Profile, giant));
        ShowGiant();
        Refresh();
        Describe(giant);
        _offers[giant].Celebrate();
        if (!Pad.Active)
        {
            _start.GrabFocus();
        }
    }

    /// <summary>Hinter der Werkstatt schläft, wer als Nächstes dran ist.</summary>
    private void ShowGiant()
    {
        if (_giant.Kind == Session.Giant)
        {
            return;
        }

        var parent = _giant.GetParent();
        _giant.QueueFree();
        _giant = new GiantView();
        parent.AddChild(_giant);
    }

    private void Refresh()
    {
        var (mood, level) = (Session.Workshop.MoodTonight(Session.Profile), Session.Workshop.LevelTonight(Session.Profile));
        _mood.Text = string.Join("\n", new[] { mood is null ? "" : Tr(Session.Words($"NOTE_LAUNE_{mood.Key.ToUpperInvariant()}")), level is null ? "" : string.Format(Tr("LEVEL_TONIGHT"), Session.Profile.Level, (int)level.Goal) }.Where(t => t.Length > 0));
        _news.Visible = _mood.Text.Length > 0;
        if (_hearts is not null)
        {
            _hearts.Text = Session.Profile.Hearts.ToString();
        }

        foreach (var card in _offers.Values)
        {
            card.Refresh();
        }
    }

    private string Missing(double gold, int hearts) => string.Join(". ", new[]
    {
        gold > 0 ? string.Format(Tr("OFFER_MISSING"), (int)System.Math.Ceiling(gold)) : "",
        hearts > 0 ? string.Format(Tr("OFFER_MISSING_HEARTS"), hearts) : "",
    }.Where(t => t.Length > 0));

    private void Tell(string picture, string name, string info, string state)
    {
        _picture.Texture = Style.Picture(picture);
        (_name.Text, _info.Text, _state.Text) = (Tr(name), Tr(info), Tr(state));
    }

    private void Describe(string key)
    {
        _shown = key;
        var (shop, profile) = (Session.Workshop, Session.Profile);
        _picture.Texture = Style.Picture($"symbol_{OfferCard.Picture(key)}");
        _name.Text = Tr($"ITEM_{key.ToUpperInvariant()}");
        _info.Text = OfferCard.LevelOf(key) is > 0 and var number && Session.Data.Balance.Restless[number - 1] is var rule
            ? string.Format(Tr("LEVEL_INFO"), (int)System.Math.Round((rule.Noise - 1) * 100), (int)System.Math.Round((rule.Yield - 1) * 100), (int)rule.Goal)
            : Tr(Session.Words($"INFO_{key.ToUpperInvariant()}"));
        _state.Text = shop.Check(profile, _shown) switch
        {
            Offer.Owned when OfferCard.Choosable(key) => Tr(profile.Level == OfferCard.LevelOf(key) ? "LEVEL_LEAVE" : "LEVEL_CHOOSE"),
            Offer.Owned when OfferCard.IsGiant(key) => Tr(OfferCard.Visitable(key) ? Pad.Active ? "GIANT_VISIT_PAD" : "GIANT_VISIT" : "GIANT_TONIGHT"),
            Offer.Available => Tr(Pad.Active ? "OFFER_BUY_PAD" : "OFFER_BUY"),
            Offer.TooExpensive => Missing(shop.Price(profile, key) - profile.Gold, shop.Hearts(key) - profile.Hearts),
            Offer.Locked => OfferCard.Needs(this, key),
            _ => Tr(OfferCard.Owned(key) > 0 ? "OFFER_FULL" : "OFFER_OWNED"),
        };
    }
}
