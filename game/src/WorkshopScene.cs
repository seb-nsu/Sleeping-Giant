using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Werkstatt zwischen den Läufen: links Maschinen, Werkzeuge und Zonen, rechts die drei Äste mit Upgrades.</summary>
public partial class WorkshopScene : Control
{
    private readonly Dictionary<string, Button> _offers = [];
    private readonly Label _gold = new();
    private readonly Button _start = new();
    private readonly Options _options = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Style.Theme;
        var background = new ColorRect { Color = new Color(0.085f, 0.06f, 0.055f) };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var page = new VBoxContainer();
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 28);
        page.AddThemeConstantOverride("separation", 18);

        var head = new HBoxContainer();
        page.AddChild(head);
        var title = new Label { Text = Tr("WORKSHOP"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 34);
        head.AddChild(title);
        _gold.AddThemeFontSizeOverride("font_size", 32);
        _gold.AddThemeColorOverride("font_color", Style.Gold);
        head.AddChild(_gold);

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 18);
        page.AddChild(columns);
        var data = Session.Data;
        Column(columns, "EQUIPMENT", data.Machines.Keys.Append(data.Cart.Key));
        Column(columns, "TOOLS_AND_ZONES", data.Tools.Keys.Concat(data.Balance.ZoneOffers.Select(z => z.Key)));
        foreach (var branch in data.Upgrades.Values.GroupBy(u => u.Branch))
        {
            Column(columns, $"BRANCH_{branch.Key.ToUpperInvariant()}", branch.Select(u => u.Key));
        }

        _start.CustomMinimumSize = new Vector2(0, 60);
        _start.AddThemeFontSizeOverride("font_size", 24);
        _start.Pressed += StartRun;
        page.AddChild(_start);
        _start.GrabFocus();
        _start.Text = Tr(Pad.Active ? "START_RUN_PAD" : "START_RUN");
        AddChild(_options);
        Music.Play(this, "werkstatt");
        Refresh();
    }

    public override void _Process(double delta) =>
        Session.Test?.WorkshopFrame(this, key => _offers[key].GetGlobalRect().GetCenter());

    public override void _Input(InputEvent @event)
    {
        Pad.Observe(@event);
        _start.Text = Tr(Pad.Active ? "START_RUN_PAD" : "START_RUN");
    }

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

    private void Column(HBoxContainer columns, string title, IEnumerable<string> keys)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 10);
        columns.AddChild(column);
        var label = new Label { Text = Tr(title) };
        label.AddThemeFontSizeOverride("font_size", 22);
        column.AddChild(label);
        foreach (var key in keys)
        {
            var button = new Button
            {
                CustomMinimumSize = new Vector2(0, 84),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Alignment = HorizontalAlignment.Left,
            };
            button.AddThemeFontSizeOverride("font_size", 16);
            button.Pressed += () => Buy(key);
            column.AddChild(button);
            _offers[key] = button;
        }
    }

    private void Buy(string key)
    {
        if (Session.Workshop.Check(Session.Profile, key) == Offer.Available)
        {
            Session.Update(Session.Workshop.Buy(Session.Profile, key));
            Refresh();
            if (!Pad.Active)
            {
                _start.GrabFocus(); // Damit Eingabe nach dem Kauf den Lauf startet.
            }
        }
    }

    private void Refresh()
    {
        var (shop, profile) = (Session.Workshop, Session.Profile);
        _gold.Text = string.Format(Tr("GOLD"), (int)profile.Gold);
        foreach (var (key, button) in _offers)
        {
            var offer = shop.Check(profile, key);
            var owned = key == Session.Data.Cart.Key ? profile.Carts : profile.Machines.GetValueOrDefault(key);
            var name = Tr($"ITEM_{key.ToUpperInvariant()}") + (owned > 0 ? $" ({owned})" : "");
            var price = offer switch
            {
                Offer.Owned => Tr(owned > 0 ? "OFFER_FULL" : "OFFER_OWNED"),
                Offer.Locked => string.Format(Tr("OFFER_LOCKED"), Tr($"ITEM_{Session.Data.Upgrades[key].Requires!.ToUpperInvariant()}")),
                _ => string.Format(Tr("GOLD"), (int)shop.Price(profile, key)),
            };
            button.Text = $"{name} · {price}\n{Tr($"INFO_{key.ToUpperInvariant()}")}";
            button.Disabled = offer != Offer.Available;
        }
    }
}
