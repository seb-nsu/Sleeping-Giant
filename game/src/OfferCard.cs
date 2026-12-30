using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Ein Angebot in der Werkstatt: Symbol, Name, Preis und Bestand.</summary>
public partial class OfferCard : Button
{
    private readonly string _key;
    private readonly TextureRect _icon, _badge = Style.Icon("symbol_schloss", 32), _coin = Style.Icon("symbol_muenze", 32), _heart = Style.Icon("symbol_herzstein", 32);
    private readonly Label _name = Style.Text("", 16), _price = Style.Title("", 22), _count = Style.Title("", 20, Style.Paper), _hearts = Style.Title("", 19, Style.Paper);

    public OfferCard(string key)
    {
        _key = key;
        CustomMinimumSize = new Vector2(0, Session.Full ? 65 : 70);
        ClipContents = false;
        _icon = Style.Icon($"symbol_{Picture(key)}", 72);
        AddChild(_icon);
        _icon.Position = new Vector2(6, Session.Full ? -7 : -4);
        _icon.PivotOffset = new Vector2(36, 36);
        _name.AddThemeFontOverride("font", Style.Display);
        var price = Style.Row<HBoxContainer>(4, _coin, _price);
        var text = Style.Row<VBoxContainer>(-4, _name, price);
        text.Alignment = BoxContainer.AlignmentMode.Center;
        AddChild(text);
        text.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (text.OffsetLeft, text.OffsetRight, text.OffsetBottom) = (79, -2, -8);
        AddChild(_badge);
        _badge.Position = new Vector2(50, 32);
        // Was zusätzlich Herzsteine kostet, trägt sie am Symbol.
        AddChild(_heart);
        _heart.Position = new Vector2(38, 28);
        _heart.Scale = Vector2.One * 1.15f;
        _heart.AddChild(_hearts);
        _hearts.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_hearts.HorizontalAlignment, _hearts.VerticalAlignment, _hearts.OffsetTop, _hearts.OffsetBottom) = (HorizontalAlignment.Center, VerticalAlignment.Center, -3, -3);
        AddChild(_count);
        _count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_count.HorizontalAlignment, _count.VerticalAlignment, _count.OffsetRight, _count.OffsetBottom) = (HorizontalAlignment.Right, VerticalAlignment.Bottom, -10, -10);
    }

    public OfferCard()
        : this("hacke")
    {
    }

    /// <summary>Name des Symbols. Zonen heißen im Bild anders als im Angebot.</summary>
    public static string Picture(string key) => Session.Data.Balance.ZoneOffers.Any(z => z.Key == key) ? $"zone_{key}" : key == GameData.FirstGiant ? "zone_kopf" : key;

    public static bool IsGiant(string key) => key == GameData.FirstGiant || Session.Data.Balance.Giants.Any(g => g.Key == key);

    /// <summary>Der Weg zu diesem Riesen ist offen, aber die nächste Nacht spielt auf einem anderen.</summary>
    public static bool Visitable(string key) => IsGiant(key) && Session.Giant != key && Session.Profile.OpenGiants().Contains(key);

    public static int Owned(string key) =>
        key == Session.Data.Cart.Key ? Session.Profile.Carts : Session.Profile.Machines.GetValueOrDefault(key);

    /// <summary>Stufe der unruhigen Nächte ab 1, 0 für alles andere.</summary>
    public static int LevelOf(string key) => Session.Data.Balance.Restless.TakeWhile(l => l.Key != key).Count() + 1 is var level && level <= Session.Data.Balance.Restless.Count ? level : 0;

    /// <summary>Eine gekaufte Stufe lässt sich für die nächste Nacht wählen und wieder abwählen.</summary>
    public static bool Choosable(string key) => LevelOf(key) is > 0 and var level && level <= Session.Profile.Restless;

    /// <summary>Was zuerst da sein muss, damit das Schloss aufgeht.</summary>
    private static string Missing(string key) => LevelOf(key) switch { 0 => Session.Workshop.Requires(key)!, 1 => "horn", var level => Session.Data.Balance.Restless[level - 2].Key };

    public static string Needs(Node node, string key) => LevelOf(key) switch
    {
        0 => string.Format(node.Tr("OFFER_LOCKED"), node.Tr($"ITEM_{Missing(key).ToUpperInvariant()}")),
        1 => node.Tr("LEVEL_NEEDS_HORN"),
        var level => string.Format(node.Tr("LEVEL_NEEDS"), level - 1),
    };

    public void Refresh()
    {
        var (shop, profile, owned) = (Session.Workshop, Session.Profile, Owned(_key));
        var offer = shop.Check(profile, _key);
        _name.Text = Tr($"ITEM_{_key.ToUpperInvariant()}");
        _name.AddThemeFontSizeOverride("font_size", !Session.Full ? 15 : _name.Text.Length > 14 ? 13 : 14); // Zwei Karten nebeneinander sind schmal.
        _count.Text = owned > 0 ? $"×{owned}" : "";
        var buyable = offer is Offer.Available or Offer.TooExpensive;
        // Hinter dem Schloss steht gleich, was es öffnet: kleines Bild und Name.
        (_coin.Visible, _coin.Texture) = (buyable || offer == Offer.Locked, Style.Picture(offer == Offer.Locked ? $"symbol_{Picture(Missing(_key))}" : "symbol_muenze"));
        (_heart.Visible, _hearts.Text) = (buyable && shop.Hearts(_key) > 0, shop.Hearts(_key).ToString());
        _price.Text = offer switch
        {
            Offer.Available or Offer.TooExpensive => ((int)shop.Price(profile, _key)).ToString(),
            Offer.Locked => Tr($"ITEM_{Missing(_key).ToUpperInvariant()}"),
            _ when Choosable(_key) => Tr(Session.Profile.Level == LevelOf(_key) ? "GIANT_TONIGHT" : Session.Profile.Trophies >= LevelOf(_key) ? "LEVEL_DONE" : "OFFER_OWNED"),
            _ when IsGiant(_key) => Tr(Visitable(_key) ? "GIANT_OPEN" : "GIANT_TONIGHT"),
            _ => Tr(owned > 0 ? "OFFER_FULL" : "OFFER_OWNED"),
        };
        _price.AddThemeFontSizeOverride("font_size", buyable ? 22 : offer == Offer.Locked ? 12 : 16);
        _price.AddThemeColorOverride("font_color", offer switch
        {
            Offer.Available => Style.Gold,
            Offer.TooExpensive => Style.Warning,
            Offer.Locked => Style.Faded,
            _ => new Color(0.72f, 0.86f, 0.52f),
        });
        _name.AddThemeColorOverride("font_color", offer is Offer.Locked or Offer.TooExpensive ? Style.Faded : Style.Paper);
        _badge.Visible = !buyable && !Visitable(_key);
        _badge.Texture = Style.Picture(offer == Offer.Locked ? "symbol_schloss" : LevelOf(_key) > 0 && Session.Profile.Trophies >= LevelOf(_key) ? "symbol_medaille_gold" : "symbol_haken");
        _icon.Modulate = offer switch
        {
            Offer.Locked => new Color(0.30f, 0.29f, 0.33f),
            Offer.TooExpensive => new Color(0.72f, 0.70f, 0.72f),
            _ => Colors.White,
        };
        Disabled = offer != Offer.Available && !Visitable(_key) && !Choosable(_key);
        AddThemeStyleboxOverride("disabled", Style.ButtonFrame(offer is Offer.Locked or Offer.TooExpensive ? "knopf_aus" : "knopf_moos"));
    }

    /// <summary>Kurzes Aufhüpfen nach dem Kauf.</summary>
    public void Celebrate()
    {
        _icon.Scale = Vector2.One * 1.5f;
        CreateTween().TweenProperty(_icon, "scale", Vector2.One, 0.45).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }
}
