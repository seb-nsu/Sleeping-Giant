using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace SleepingGiant;

/// <summary>Pause mit Einstellungen: Lautstärken, Bild und Tastenbelegung. Hält das Spiel an, solange sie offen ist.</summary>
public partial class Options : CanvasLayer
{
    public const string MusicBus = "Musik";
    public const string EffectsBus = "Geraeusche";
    private const string SavePath = "user://einstellungen.cfg";
    private const string Section = "spiel";

    /// <summary>Bilder je Sekunde. 0 folgt dem Bildschirm, -1 ist unbegrenzt.</summary>
    private static readonly int[] Rates = [0, 30, 60, 120, -1];

    private static readonly ConfigFile Saved = new();
    private static bool s_loaded;

    private readonly Action? _changed;
    private readonly string? _leave;
    private readonly bool _inTitle;
    private Button _back = null!, _credits = null!, _creditsBack = null!;
    private Control _menu = null!, _creditsPage = null!;
    private RichTextLabel _creditsText = null!;
    private Label _help = null!, _keysHelp = null!;
    private Control _keysPage = null!;
    private Button _keys = null!, _rate = null!;
    private readonly Dictionary<string, Button> _keyButtons = [];
    private string? _asking;

    /// <param name="changed">Wird nach jeder Änderung gerufen.</param>
    /// <param name="leave">Beschriftung des Knopfs zum Titelmenü. Ohne sie sind es die Einstellungen im Titelmenü selbst.</param>
    public Options(Action? changed, string? leave) => (_changed, _leave, _inTitle) = (changed, leave, leave is null);

    public Options()
        : this(null, null)
    {
    }

    /// <summary>Wie stark die Kamera bei Stößen wackelt, 0 bis 1. Das Zittern der Zonen bleibt, denn es kündigt etwas an.</summary>
    public static float Shake => Get("wackeln", 1f);

    public static bool CoarsePixels => Get("grobe_punkte", true);

    /// <summary>Legt den Bus für die Musik an und wendet die gespeicherten Einstellungen an. Beim Start einmal rufen.</summary>
    public static void Setup()
    {
        if (s_loaded)
        {
            return;
        }

        s_loaded = true;
        // Prüfläufe benutzen immer die Vorgaben, damit Einstellungen des Spielers sie nicht verändern.
        if (Session.Test is null)
        {
            Saved.Load(SavePath);
            Keys.Load(Saved);
        }

        foreach (var bus in new[] { MusicBus, EffectsBus })
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
        }

        Apply();
    }

    public override void _Ready()
    {
        (Layer, ProcessMode, Visible) = (10, ProcessModeEnum.Always, false);
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f), Theme = Style.Theme };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.AddChild(center);
        var title = Style.Title(_inTitle ? "SETTINGS" : "OPTIONS", 44);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        var box = Style.Row<VBoxContainer>(_inTitle ? 10 : 6, title); // In der Pause stehen mehr Knöpfe, sonst wird die Tafel höher als das Bild.
        box.CustomMinimumSize = new Vector2(_inTitle ? 600 : 780, 0);
        var panel = Style.Panel("tafel", 24, 28, box);
        center.AddChild(panel);
        AddSlider(box, "OPTION_VOLUME", "lautstaerke", 1);
        AddSlider(box, "OPTION_MUSIC", "musik", 0.7f);
        AddSlider(box, "OPTION_EFFECTS", "geraeusche", 1);
        AddSlider(box, "OPTION_SHAKE", "wackeln", 1);
        // Zwei Schalter in einer Zeile, sonst wird die Tafel höher als das Bild.
        var switches = Style.Row<HBoxContainer>(12);
        box.AddChild(switches);
        AddSwitch(switches, "OPTION_FULLSCREEN", "vollbild", false);
        AddSwitch(switches, "OPTION_PIXELS", "grobe_punkte", true);
        AddSwitch(box, "OPTION_GLOW", "schein", false);
        if (_inTitle)
        {
            // Nur im Titelmenü: Dort steht kein Text, der nach dem Umschalten alt wäre.
            AddLanguage(box);
        }

        _help = Style.Text("", 14, Style.Faded);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(_help);
        _back = Style.Button(_inTitle ? "CREDITS_BACK" : "OPTIONS_BACK", "gold", Toggle);
        box.AddChild(_back);
        _keys = Style.Button("OPTIONS_KEYS", "", () => ShowKeys(true));
        _rate = Style.Button("", "", NextRate);
        NameRate();
        Pair(_keys, _rate);
        _credits = Style.Button("OPTIONS_CREDITS", "", () => ShowCredits(true));
        Pair(_credits, Style.Button("OPTIONS_LOG", "", ShowLogs));
        if (_leave is not null)
        {
            Pair(Style.Button(_leave, "", () =>
            {
                Toggle(); // Speichert die Einstellungen.
                GetTree().ChangeSceneToFile(Boot.TitleScene);
            }), Style.Button("OPTIONS_QUIT", "rot", () =>
            {
                Toggle();
                Music.Quit(this);
            }));
        }

        void Pair(Button left, Button right)
        {
            left.SizeFlagsHorizontal = right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            left.CustomMinimumSize = right.CustomMinimumSize = new Vector2(290, 58);
            box.AddChild(Style.Row<HBoxContainer>(12, left, right));
        }

        _menu = panel;
        _keysPage = BuildKeys();
        center.AddChild(_keysPage);
        _creditsPage = new PanelContainer { Visible = false };
        center.AddChild(_creditsPage);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 14);
        _creditsPage.AddChild(page);
        // Der Lizenztext von Godot ist sehr lang, deshalb wird er erst beim Öffnen und nebenbei gesetzt.
        _creditsText = new RichTextLabel { CustomMinimumSize = new Vector2(1000, 540), Threaded = true, FocusMode = Control.FocusModeEnum.All };
        page.AddChild(_creditsText);
        _creditsBack = Style.Button("CREDITS_BACK", "gold", () => ShowCredits(false));
        page.AddChild(_creditsBack);
    }

    /// <summary>Packt die Protokolle und zeigt die Datei im Ordner. Verschickt wird nichts.</summary>
    private void ShowLogs()
    {
        var file = NightRecorder.Pack();
        _help.Text = Tr(file is null ? "LOG_NONE" : "LOG_READY");
        if (file is not null && Session.Test is null)
        {
            OS.ShellShowInFileManager(file);
        }
    }

    private void AddLanguage(VBoxContainer box)
    {
        var name = Style.Text("OPTION_LANGUAGE", 20);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var button = Style.Button("LANGUAGE_NAME", "", () =>
        {
            Change("sprache", TranslationServer.GetLocale().StartsWith("de", StringComparison.Ordinal) ? "en" : "de");
            NameRate();
        });
        button.CustomMinimumSize = new Vector2(200, 48);
        box.AddChild(Style.Row<HBoxContainer>(12, name, button));
    }

    public void NextRate()
    {
        Change("bildrate", Rates[(Array.IndexOf(Rates, Get("bildrate", 0)) + 1) % Rates.Length]);
        NameRate();
    }

    private void NameRate()
    {
        var value = Get("bildrate", 0);
        _rate.Text = string.Format(Tr("OPTION_RATE"), value switch { 0 => Tr("RATE_SCREEN"), -1 => Tr("RATE_FREE"), _ => value.ToString() });
    }

    private Control BuildKeys()
    {
        var title = Style.Title("OPTIONS_KEYS", 36);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        // Im fertigen Spiel sind es mehr Tasten, dann in drei schmaleren Spalten.
        var grid = new GridContainer { Columns = Session.Full ? 3 : 2 };
        grid.AddThemeConstantOverride("h_separation", Session.Full ? 18 : 28);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var (action, text, _) in Keys.All)
        {
            var name = Style.Text(text, Session.Full ? 17 : 20);
            name.CustomMinimumSize = new Vector2(Session.Full ? 200 : 230, 0);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var button = _keyButtons[action] = Style.Button("", "", () => Ask(action));
            button.CustomMinimumSize = new Vector2(Session.Full ? 124 : 170, 52);
            grid.AddChild(Style.Row<HBoxContainer>(12, name, button));
        }

        _keysHelp = Style.Text("KEYS_HELP", 16, Style.Faded);
        _keysHelp.CustomMinimumSize = new Vector2(0, 26);
        var reset = Style.Button("KEYS_RESET", "", () =>
        {
            Keys.Reset();
            _asking = null;
            NameKeys("KEYS_HELP");
        });
        var back = Style.Button("CREDITS_BACK", "gold", () => ShowKeys(false));
        reset.SizeFlagsHorizontal = back.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var page = Style.Panel("tafel", 24, 28, Style.Row<VBoxContainer>(10, title, grid, _keysHelp, Style.Row<HBoxContainer>(12, reset, back)));
        page.Visible = false;
        return page;
    }

    public void ShowKeys(bool show)
    {
        (_menu.Visible, _keysPage.Visible, _asking) = (!show, show, null);
        if (show)
        {
            NameKeys("KEYS_HELP");
            _keyButtons[Keys.All[0].Action].GrabFocus();
        }
        else
        {
            ShowHelp();
            _keys.GrabFocus();
        }
    }

    /// <summary>Wartet auf die neue Taste für eine Aktion.</summary>
    public void Ask(string action)
    {
        NameKeys("KEYS_PRESS");
        _asking = action;
        _keyButtons[action].Text = "…";
    }

    private void NameKeys(string help)
    {
        foreach (var (action, button) in _keyButtons)
        {
            button.Text = Keys.Label(action);
        }

        _keysHelp.Text = help;
    }

    public override void _Input(InputEvent @event)
    {
        if (_asking is not { } action)
        {
            return;
        }

        // Escape, ein Klick oder ein Knopf am Gamepad lassen alles, wie es war.
        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            var place = Keys.Place(key);
            if (key.Keycode != Key.Escape && !Keys.Allows(place))
            {
                _keysHelp.Text = "KEYS_RESERVED";
                GetViewport().SetInputAsHandled();
                return;
            }

            _asking = null;
            var other = key.Keycode == Key.Escape ? null : Keys.Bind(action, place);
            NameKeys(other is null ? "KEYS_HELP" : string.Format(Tr("KEYS_SWAPPED"), Tr(Keys.All.First(a => a.Action == other).Text), Keys.Label(other)));
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true })
        {
            _asking = null;
            NameKeys("KEYS_HELP");
            GetViewport().SetInputAsHandled();
        }
    }

    private void ShowHelp() => _help.Text = _inTitle ? "" : Pad.Active ? "HINT_DIG_PAD" : Keys.DigHint();

    /// <summary>Lizenzen aus game/data/lizenzen.json und der Hinweis auf KI-Inhalte.</summary>
    public void ShowCredits(bool show)
    {
        (_menu.Visible, _creditsPage.Visible) = (!show, show);
        if (!show)
        {
            _credits.GrabFocus();
            return;
        }

        if (_creditsText.Text.Length == 0)
        {
            using var json = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/lizenzen.json"));
            var parts = json.RootElement.GetProperty("teile").EnumerateArray()
                .Select(p => $"{p.GetProperty("name").GetString()}\n\n{p.GetProperty("text").GetString()}");
            _creditsText.Text = string.Join("\n\n----------\n\n", parts.Prepend(Tr("CREDITS_AI")));
        }

        _creditsBack.GrabFocus();
    }

    public void Toggle()
    {
        Visible = !Visible;
        GetTree().Paused = Visible;
        if (Visible)
        {
            Keys.Forget();
            ShowHelp();
            _back.GrabFocus();
        }
        else if (Session.Test is null)
        {
            Keys.Store(Saved);
            var error = Saved.Save(SavePath);
            if (error != Error.Ok)
            {
                GD.PushError($"Einstellungen nicht gespeichert: {error}");
            }
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && IsToggle(@event))
        {
            GetViewport().SetInputAsHandled();
            if (_creditsPage.Visible)
            {
                ShowCredits(false);
            }
            else if (_keysPage.Visible)
            {
                ShowKeys(false);
            }
            else
            {
                Toggle();
            }
        }
    }

    /// <summary>Escape, am Gamepad Menü oder Ansicht.</summary>
    public static bool IsToggle(InputEvent e) =>
        e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start or JoyButton.Back };

    private void AddSlider(VBoxContainer box, string text, string key, float fallback)
    {
        var name = Style.Text(text, 20);
        name.CustomMinimumSize = new Vector2(150, 40);
        var percent = Style.Title("", 22, Style.Paper);
        (percent.CustomMinimumSize, percent.HorizontalAlignment) = (new Vector2(64, 0), HorizontalAlignment.Right);
        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 1, Step = 0.05, Value = Get(key, fallback),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        percent.Text = $"{slider.Value * 100:0} %";
        slider.ValueChanged += v =>
        {
            percent.Text = $"{v * 100:0} %";
            Change(key, (float)v);
        };
        box.AddChild(Style.Row<HBoxContainer>(12, name, slider, percent));
    }

    private void AddSwitch(BoxContainer box, string text, string key, bool fallback)
    {
        var button = new CheckButton { Text = text, ButtonPressed = Get(key, fallback), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 20);
        button.Toggled += on => Change(key, on);
        box.AddChild(button);
    }

    private void Change(string key, Variant value)
    {
        Saved.SetValue(Section, key, value);
        Apply();
        _changed?.Invoke();
    }

    private static void Apply()
    {
        // Reserve, damit Herz, Atem, Grollen und Musik zusammen nicht übersteuern.
        AudioServer.SetBusVolumeLinear(0, Get("lautstaerke", 1f) * Mathf.DbToLinear(-7));
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(MusicBus), Get("musik", 0.7f));
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(EffectsBus), Get("geraeusche", 1f));
        Atmosphere.SetGlow(Get("schein", Session.Test?.Glows == true));
        var rate = Session.Test?.Measures == true ? -1 : Get("bildrate", 0); // Gemessen wird ohne Bremse.
        Engine.MaxFps = Math.Max(0, rate);
        var sync = rate < 0 ? DisplayServer.VSyncMode.Disabled : DisplayServer.VSyncMode.Enabled;
        if (DisplayServer.WindowGetVsyncMode() != sync)
        {
            DisplayServer.WindowSetVsyncMode(sync);
        }

        if (Get("sprache", "") is { Length: > 0 } language)
        {
            TranslationServer.SetLocale(language);
        }

        var mode = Get("vollbild", false) ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        var now = DisplayServer.WindowGetMode();
        if (now != mode && (mode == DisplayServer.WindowMode.Fullscreen || now == DisplayServer.WindowMode.Fullscreen))
        {
            DisplayServer.WindowSetMode(mode);
        }
    }

    private static T Get<[MustBeVariant] T>(string key, T fallback) => Saved.GetValue(Section, key, Variant.From(fallback)).As<T>();
}
