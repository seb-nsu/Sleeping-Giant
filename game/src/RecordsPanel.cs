using System;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;

namespace SleepingGiant;

/// <summary>Zahlen über alle Nächte und die Erfolge. Steht in der Werkstatt und im Titelmenü.</summary>
public partial class RecordsPanel : VBoxContainer
{
    /// <summary>Ein Erfolg ist unter dem Zeiger oder hat den Fokus.</summary>
    public event Action<string>? Hovered;

    /// <summary>Jeder Erfolg zeigt ein Bild, das es im Spiel schon gibt.</summary>
    public static string Picture(string achievement) => achievement switch
    {
        "erste_nacht" => "symbol_zone_kopf",
        "aufgeweckt" => "symbol_vorahnung",
        "auf_leisen_sohlen" => "symbol_rueckzug",
        "volle_wagen" => "symbol_wagen",
        "eulenschreck" => "symbol_feder",
        "sternenfaenger" => "symbol_kristallmeissel",
        "ruhige_hand" => "symbol_handschuhe",
        "elsternjagd" => "symbol_elster",
        "wiegenlied" => "symbol_spieluhr",
        "goldrausch" => "symbol_gold",
        "medaille" => "symbol_medaille_gold",
        "unruhige_nacht" => "symbol_unruhe_1",
        "meister_der_nacht" => "symbol_unruhe_5",
        _ => $"symbol_{achievement}",
    };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 6);
        var (profile, stats, earned) = (Session.Own, Session.Own.Stats ?? new Stats(), Session.Earned());
        AddChild(Style.Title("RECORDS", 20));
        var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 26);
        grid.AddThemeConstantOverride("v_separation", 0);
        AddChild(grid);
        var minutes = (int)(stats.Seconds / 60);
        Number("FINALE_NIGHTS", profile.Runs.ToString());
        Number("RECORD_TIME", string.Format(Tr("RECORD_HOURS"), minutes / 60, minutes % 60));
        Number("RECORD_GOLD", Short(stats.Gold));
        Number("RESULT_BEST", Short(profile.Best));
        Number("RECORD_CRYSTALS", Short(stats.Crystals));
        Number("RECORD_QUIET", Short(stats.Quiet));
        Number("RECORD_WOKE", stats.Woke.ToString());
        Number("RECORD_RETREATS", stats.Retreats.ToString());
        Number("RECORD_TWITCHES", stats.Twitches.ToString());
        Number("RECORD_GUESTS", (stats.Owls + stats.Magpies + stats.Midges).ToString());
        if (Session.Full)
        {
            Number("RECORD_STORMS", stats.Storms.ToString());
            Number("RECORD_TURNS", stats.Turns.ToString());
        }

        var all = Achievement.All.Where(a => Session.Full || !a.Full).ToArray();
        AddChild(Style.Title(string.Format(Tr("ACHIEVEMENTS"), earned.Count, all.Length), 20));
        var row = new GridContainer { Columns = 9, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("h_separation", 6);
        row.AddThemeConstantOverride("v_separation", 6);
        AddChild(row);
        foreach (var achievement in all)
        {
            var done = earned.Contains(achievement.Key);
            var card = new Button { CustomMinimumSize = new Vector2(56, 60), TooltipText = $"{Tr($"ACH_{achievement.Key.ToUpperInvariant()}")}: {Tr($"ACH_{achievement.Key.ToUpperInvariant()}_INFO")}" };
            card.AddThemeStyleboxOverride("normal", Style.ButtonFrame(done ? "knopf_moos" : "knopf_aus"));
            var icon = Style.Icon(Picture(achievement.Key), 46);
            card.AddChild(icon);
            (icon.Position, icon.Modulate) = (new Vector2(5, 3), done ? Colors.White : new Color(0.26f, 0.25f, 0.29f));
            card.MouseEntered += () => Hovered?.Invoke(achievement.Key);
            card.FocusEntered += () => Hovered?.Invoke(achievement.Key);
            row.AddChild(card);
        }

        void Number(string name, string value)
        {
            var label = Style.Text(name, 16);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var line = Style.Row<HBoxContainer>(10, label, Style.Title(value, 19, Style.Paper));
            line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grid.AddChild(line);
        }
    }

    /// <summary>Tausender mit schmalem Abstand. Das exportierte Spiel kennt keine Länderformate.</summary>
    private static string Short(double value)
    {
        var text = ((long)value).ToString();
        for (var i = text.Length - 3; i > 0; i -= 3)
        {
            text = text.Insert(i, "\u00a0");
        }

        return text;
    }
}
