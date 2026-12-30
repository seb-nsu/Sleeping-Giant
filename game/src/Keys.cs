using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SleepingGiant;

/// <summary>
/// Tastenbelegung im Lauf. Gemeint ist immer die Stelle auf der Tastatur, angezeigt wird, was dort aufgedruckt ist.
/// Escape und Eingabe sind fest, damit man aus jedem Menü herauskommt.
/// </summary>
public static class Keys
{
    public const string Drills = "alle_bohrer", Repeat = "letzte_nacht", Retreat = "rueckzug", Left = "links", Right = "rechts", Horn = "horn";
    private const string Section = "tasten", PadSection = "gamepad";

    /// <summary>Kommt mit dem fertigen Spiel dazu.</summary>
    private static readonly (string Action, string Text, Key Fallback)[] Added =
    [
        ("sammler", "ITEM_SAMMLER", Key.Key6), ("taktbohrer", "ITEM_TAKTBOHRER", Key.Key7), ("klemmkeil", "ITEM_KLEMMKEIL", Key.Key8),
        ("schlafmittel", "ITEM_SCHLAFMITTEL", Key.F), ("feder", "ITEM_FEDER", Key.G), ("kissen", "ITEM_KISSEN", Key.H),
        (Horn, "ACTION_HORN", Key.B),
    ];

    private static readonly Key[] Spare = [Key.Key9, Key.Key0, Key.H, Key.J, Key.K, Key.L, Key.U, Key.I, Key.O, Key.P, Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M];

    /// <summary>Aktion, Beschriftung in den Einstellungen und Vorgabe. Werkzeuge heißen wie in den Spieldaten.</summary>
    public static readonly (string Action, string Text, Key Fallback)[] All =
    [
        ("hacke", "ITEM_HACKE", Key.Key1), ("bohrer", "ITEM_BOHRER", Key.Key2), ("wagen", "ITEM_WAGEN", Key.Key3),
        ("daempfer", "ITEM_DAEMPFER", Key.Key4), ("seilbahn", "ITEM_SEILBAHN", Key.Key5), ("glocke", "ITEM_GLOCKE", Key.Q),
        ("spieluhr", "ITEM_SPIELUHR", Key.E), (Drills, "ACTION_DRILLS", Key.R), (Repeat, "REPEAT_NIGHT", Key.T),
        (Retreat, "ACTION_RETREAT", Key.Space), (Left, "ACTION_LEFT", Key.A), (Right, "ACTION_RIGHT", Key.D),
        .. Session.Full ? Added : [],
    ];

    /// <summary>Schon ermittelte Beschriftungen, denn die Leiste fragt in jedem Bild danach.</summary>
    private static readonly Dictionary<(Key Place, string Language), string> Names = [];

    private static Dictionary<string, Key> s_bound = Defaults();

    /// <summary>Vorgabe am Gamepad. Was hier fehlt, erreichen die Trigger; man kann es auch auf einen Knopf legen.</summary>
    private static readonly (string Action, JoyButton Button)[] PadFallback =
    [
        ("hacke", JoyButton.DpadLeft), ("bohrer", JoyButton.DpadUp), ("daempfer", JoyButton.DpadRight), ("seilbahn", JoyButton.DpadDown), ("wagen", JoyButton.X),
        ("glocke", JoyButton.LeftShoulder), ("spieluhr", JoyButton.RightShoulder), (Drills, JoyButton.RightStick), (Repeat, JoyButton.LeftStick), (Retreat, JoyButton.Y),
        .. Session.Full ? new[] { (Horn, JoyButton.Back) } : [],
    ];

    private static Dictionary<string, JoyButton> s_pad = PadDefaults();

    /// <summary>Der Knopf am Gamepad, null ohne eigenen Knopf.</summary>
    public static JoyButton? PadOf(string action) => s_pad.TryGetValue(action, out var button) ? button : null;

    public static string? PadActionFor(JoyButton button) => s_pad.FirstOrDefault(b => b.Value == button).Key;

    /// <summary>A, B und Menü sind fest, damit man immer wählen, abbrechen und anhalten kann. Fahren geht nur mit dem Stick.</summary>
    public static bool PadAllows(JoyButton button) => button is JoyButton.X or JoyButton.Y or JoyButton.LeftShoulder or JoyButton.RightShoulder or JoyButton.LeftStick or JoyButton.RightStick
        or JoyButton.DpadLeft or JoyButton.DpadUp or JoyButton.DpadRight or JoyButton.DpadDown or JoyButton.Back;

    public static bool PadBindable(string action) => action is not (Left or Right);

    /// <summary>Legt eine Aktion auf einen Knopf. War er vergeben, bekommt die andere Aktion den bisherigen Knopf oder keinen.</summary>
    /// <returns>Die Aktion, mit der getauscht wurde.</returns>
    public static string? BindPad(string action, JoyButton button)
    {
        var other = PadActionFor(button);
        if (other == action)
        {
            return null;
        }

        if (other is not null)
        {
            s_pad.Remove(other);
            if (PadOf(action) is { } before)
            {
                s_pad[other] = before;
            }
        }

        s_pad[action] = button;
        return other;
    }

    /// <summary>Beschriftung des Knopfs, leer ohne Knopf.</summary>
    public static string PadLabel(string action) => PadOf(action) switch
    {
        JoyButton.X => "X",
        JoyButton.Y => "Y",
        JoyButton.LeftShoulder => "LB",
        JoyButton.RightShoulder => "RB",
        JoyButton.LeftStick => "L3",
        JoyButton.RightStick => "R3",
        JoyButton.DpadLeft => "←",
        JoyButton.DpadUp => "↑",
        JoyButton.DpadRight => "→",
        JoyButton.DpadDown => "↓",
        JoyButton.Back => TranslationServer.Translate("KEY_VIEW").ToString(),
        _ => "",
    };

    public static Key Of(string action) => s_bound[action];

    public static string? ActionFor(Key key) => s_bound.FirstOrDefault(b => b.Value == key).Key;

    /// <summary>Die Stelle auf der Tastatur, zu der ein Tastendruck gehört.</summary>
    public static Key Place(InputEventKey e) => e.PhysicalKeycode != Key.None ? e.PhysicalKeycode : e.Keycode;

    public static bool Allows(Key key) => key is not (Key.None or Key.Escape or Key.Enter or Key.KpEnter);

    /// <summary>Die Pfeiltasten fahren zusätzlich an Brom entlang, solange sie nichts anderes tun.</summary>
    public static bool Holds(string action)
    {
        var arrow = action switch { Left => Key.Left, Right => Key.Right, _ => Key.None };
        return Input.IsPhysicalKeyPressed(Of(action)) || (arrow != Key.None && ActionFor(arrow) is null && Input.IsPhysicalKeyPressed(arrow));
    }

    /// <summary>Legt eine Aktion auf eine Taste. War sie schon vergeben, tauschen die beiden Aktionen.</summary>
    /// <returns>Die Aktion, mit der getauscht wurde.</returns>
    public static string? Bind(string action, Key key)
    {
        var other = ActionFor(key);
        if (other == action)
        {
            return null;
        }

        if (other is not null)
        {
            s_bound[other] = s_bound[action];
        }

        s_bound[action] = key;
        return other;
    }

    public static void Reset() => (s_bound, s_pad) = (Defaults(), PadDefaults());

    /// <summary>Ist die gespeicherte Belegung unvollständig oder doppelt, gelten die Vorgaben.</summary>
    public static void Load(ConfigFile file)
    {
        var bound = All.ToDictionary(a => a.Action, a => (Key)file.GetValue(Section, a.Action, (long)a.Fallback).AsInt64());
        // Wer in der Demo eine Taste belegt hat, die jetzt etwas Neues will, behält sie. Das Neue weicht aus.
        foreach (var (action, _, fallback) in Added.Where(a => bound.ContainsKey(a.Action) && !file.HasSectionKey(Section, a.Action)))
        {
            if (bound.Any(b => b.Key != action && b.Value == fallback))
            {
                bound[action] = Spare.First(k => !bound.ContainsValue(k));
            }
        }

        s_bound = bound.Values.Distinct().Count() == bound.Count && bound.Values.All(Allows) ? bound : Defaults();
        if (file.HasSection(PadSection))
        {
            var pad = file.GetSectionKeys(PadSection).Where(a => All.Any(k => k.Action == a) && PadBindable(a)).ToDictionary(a => a, a => (JoyButton)file.GetValue(PadSection, a).AsInt64());
            s_pad = pad.Values.Distinct().Count() == pad.Count && pad.Values.All(PadAllows) ? pad : PadDefaults();
        }
    }

    public static void Store(ConfigFile file)
    {
        foreach (var (action, key) in s_bound)
        {
            file.SetValue(Section, action, (long)key);
        }

        if (file.HasSection(PadSection))
        {
            file.EraseSection(PadSection); // Wer keinen Knopf mehr hat, soll auch keinen alten behalten.
        }

        foreach (var (action, button) in s_pad)
        {
            file.SetValue(PadSection, action, (long)button);
        }
    }

    public static string Label(string action)
    {
        var place = Of(action);
        var language = TranslationServer.GetLocale();
        return Names.TryGetValue((place, language), out var known) ? known : Names[(place, language)] = Name(place);
    }

    /// <summary>Nach einem Wechsel der Tastatur im System die Aufdrucke neu lesen.</summary>
    public static void Forget() => Names.Clear();

    private static string Name(Key place)
    {
        // Ohne Fenster (Prüfläufe) gibt es keine Tastatur, dann gilt der Name der Stelle.
        var printed = DisplayServer.GetName() == "headless" ? Key.None : DisplayServer.KeyboardGetLabelFromPhysical(place);
        var name = OS.GetKeycodeString(printed == Key.None ? place : printed);
        var text = $"KEYNAME_{name.ToUpperInvariant()}";
        var translated = TranslationServer.Translate(text).ToString();
        return translated == text ? name : translated;
    }

    /// <summary>Kurze Anleitung mit den Tasten oder Knöpfen, die gerade gelten.</summary>
    public static string DigHint() => Pad.Active ? string.Format(TranslationServer.Translate(Session.Words("HINT_DIG_PAD")).ToString(), PadLabel(Drills)) : string.Format(TranslationServer.Translate(Session.Words("HINT_DIG")).ToString(), Label(Drills), Label(Left), Label(Right));

    private static Dictionary<string, JoyButton> PadDefaults() => PadFallback.ToDictionary(p => p.Action, p => p.Button);

    private static Dictionary<string, Key> Defaults() => All.ToDictionary(a => a.Action, a => a.Fallback);
}
