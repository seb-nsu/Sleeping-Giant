using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Werkstatt zwischen den Läufen: links Maschinen und Werkzeuge, rechts die drei Äste mit Upgrades.</summary>
public partial class WorkshopScene : Control
{
    private readonly Dictionary<string, Button> _offers = [];
    private readonly Label _gold = new();
    private readonly Button _start = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var background = new ColorRect { Color = new Color(0.075f, 0.085f, 0.13f) };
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
        _gold.AddThemeColorOverride("font_color", new Color(1, 0.8f, 0.3f));
        head.AddChild(_gold);

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 18);
        page.AddChild(columns);
        var data = Session.Data;
        Column(columns, "EQUIPMENT", data.Machines.Keys.Append(data.Cart.Key).Concat(data.Tools.Keys));
        foreach (var branch in data.Upgrades.Values.GroupBy(u => u.Branch))
        {
            Column(columns, $"BRANCH_{branch.Key.ToUpperInvariant()}", branch.Select(u => u.Key));
        }

        _start.Text = Tr("START_RUN");
        _start.CustomMinimumSize = new Vector2(0, 60);
        _start.AddThemeFontSizeOverride("font_size", 24);
        _start.Pressed += StartRun;
        page.AddChild(_start);
        _start.GrabFocus();
        Refresh();
    }

    public override void _Process(double delta) =>
        Session.Test?.WorkshopFrame(this, key => _offers[key].GetGlobalRect().GetCenter());

    public override void _UnhandledInput(InputEvent @event)
    {
        // Greift, wenn ein gesperrter Knopf den Fokus hat und Eingabe deshalb nicht annimmt.
        if (@event.IsActionPressed("ui_accept"))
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
            _start.GrabFocus(); // Damit Eingabe nach dem Kauf den Lauf startet.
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
