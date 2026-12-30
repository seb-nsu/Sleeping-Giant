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

    /// <summary>Alles, woran man seinen Schlaf hört: Herz, Atem, Stimme und die Vorzeichen.</summary>
    public const string GiantBus = "Riese";
    private const string SavePath = "user://einstellungen.cfg";
    private const string Section = "spiel";

    /// <summary>Bilder je Sekunde. 0 folgt dem Bildschirm, -1 ist unbegrenzt.</summary>
    private static readonly int[] Rates = [0, 30, 60, 120, -1];

    private static readonly Vector2I[] Windows = [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)];

    private static readonly ConfigFile Saved = new();
    private static Vector2I s_window;
    private static bool s_loaded;

    private readonly Action? _changed;
    private readonly string? _leave;
    private readonly bool _inTitle;
    private Button _back = null!, _credits = null!, _creditsBack = null!;
    private Control _menu = null!, _creditsPage = null!;
    private RichTextLabel _creditsText = null!;
    private Label _help = null!, _keysHelp = null!;
    private Control _keysPage = null!;
    private Button _keys = null!, _rate = null!, _window = null!, _device = null!;
    private bool _pad;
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

    /// <summary>Kleine Texte ein Fünftel größer.</summary>
    public static bool BigText => Get("grosse_schrift", false);

    /// <summary>Zeichen über Adern, angespannten Muskeln und Tieren.</summary>
    public static bool Marks => Get("zeichen", false);

    /// <summary>Geräusche als Text.</summary>
    public static bool Captions => Get("untertitel", false);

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

        foreach (var bus in new[] { MusicBus, EffectsBus, GiantBus })
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, bus);
        }

        // Ein wenig Hall, damit Riese und Geräusche in derselben Nacht liegen. Wenig, sonst verschwimmt der Herzschlag.
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(GiantBus), Hall(0.1f));
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(EffectsBus), Hall(0.07f));
        // Fallen Donner, Einschlag und Gebrüll zusammen, übersteuert trotzdem nichts. Die 7 dB Luft gehören davor, sonst drückt er jeden Herzschlag.
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { PreGainDb = -7, CeilingDb = -1 });

        Apply();
    }

    private static AudioEffectReverb Hall(float wet) => new() { RoomSize = 0.55f, Damping = 0.65f, Hipass = 0.25f, PredelayMsec = 35, PredelayFeedback = 0.1f, Dry = 1, Wet = wet };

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
        var box = Style.Row<VBoxContainer>(8, title);
        box.CustomMinimumSize = new Vector2(1040, 0);
        var panel = Style.Panel("tafel", 24, 28, box);
        center.AddChild(panel);
        // Links hören und lesen, rechts sehen.
        var (left, right) = (Style.Row<VBoxContainer>(4), Style.Row<VBoxContainer>(4));
        (left.SizeFlagsHorizontal, right.SizeFlagsHorizontal) = (Control.SizeFlags.ExpandFill, Control.SizeFlags.ExpandFill);
        (left.CustomMinimumSize, right.CustomMinimumSize) = (new Vector2(500, 0), new Vector2(500, 0));
        box.AddChild(Style.Row<HBoxContainer>(36, left, right));
        AddSlider(left, "OPTION_VOLUME", "lautstaerke", 1);
        AddSlider(left, "OPTION_GIANT", "riese", 1);
        AddSlider(left, "OPTION_EFFECTS", "geraeusche", 0.9f);
        AddSlider(left, "OPTION_MUSIC", "musik", 0.7f);
        AddSwitch(left, "OPTION_CAPTIONS", "untertitel", false);
        AddSwitch(left, "OPTION_BIG_TEXT", "grosse_schrift", false);
        AddLanguage(left);
        AddSlider(right, "OPTION_SHAKE", "wackeln", 1);
        AddSwitch(right, "OPTION_MARKS", "zeichen", false);
        AddSwitch(right, "OPTION_PIXELS", "grobe_punkte", true);
        AddSwitch(right, "OPTION_GLOW", "schein", false);
        AddSwitch(right, "OPTION_FULLSCREEN", "vollbild", false);
        _window = Style.Button("", "", NextWindow);
        _rate = Style.Button("", "", NextRate);
        foreach (var choice in new[] { _window, _rate })
        {
            (choice.CustomMinimumSize, choice.SizeFlagsHorizontal) = (new Vector2(0, 48), Control.SizeFlags.ExpandFill);
            right.AddChild(choice);
        }

        NameChoices();
        _help = Style.Text("", 14, Style.Faded);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(_help);
        _back = Style.Button(_inTitle ? "CREDITS_BACK" : "OPTIONS_BACK", "gold", Toggle);
        box.AddChild(_back);
        _keys = Style.Button("OPTIONS_KEYS", "", () => ShowKeys(true));
        _credits = Style.Button("OPTIONS_CREDITS", "", () => ShowCredits(true));
        Line(_keys, _credits, Style.Button("OPTIONS_LOG", "", ShowLogs));
        if (_leave is not null)
        {
            Line(Style.Button(_leave, "", () =>
            {
                Toggle(); // Speichert die Einstellungen.
                GetTree().ChangeSceneToFile(Boot.TitleScene);
            }), Style.Button("OPTIONS_QUIT", "rot", () =>
            {
                Toggle();
                Music.Quit(this);
            }));
        }

        void Line(params Button[] buttons)
        {
            foreach (var button in buttons)
            {
                (button.SizeFlagsHorizontal, button.CustomMinimumSize) = (Control.SizeFlags.ExpandFill, new Vector2(290, 54));
            }

            box.AddChild(Style.Row<HBoxContainer>(12, buttons));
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
            NameChoices();
            ShowHelp();
        });
        button.CustomMinimumSize = new Vector2(200, 44);
        box.AddChild(Style.Row<HBoxContainer>(12, name, button));
    }

    public void NextRate()
    {
        Change("bildrate", Rates[(Array.IndexOf(Rates, Get("bildrate", 0)) + 1) % Rates.Length]);
        NameChoices();
    }

    /// <summary>Die nächste Fenstergröße, die auf den Bildschirm passt.</summary>
    private void NextWindow()
    {
        var room = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size;
        var fits = Windows.Where((w, i) => i == 0 || (w.X <= room.X && w.Y <= room.Y)).ToArray();
        Change("fenster", (Array.IndexOf(fits, WindowSize) + 1) % fits.Length);
        NameChoices();
    }

    private static Vector2I WindowSize => Windows[Math.Clamp(Get("fenster", 0), 0, Windows.Length - 1)];

    private void NameChoices()
    {
        _window.Text = string.Format(Tr("OPTION_WINDOW"), WindowSize.X, WindowSize.Y);
        var value = Get("bildrate", 0);
        _rate.Text = string.Format(Tr("OPTION_RATE"), value switch { 0 => Tr("RATE_SCREEN"), -1 => Tr("RATE_FREE"), _ => value.ToString() });
    }

    private Control BuildKeys()
    {
        var title = Style.Title("OPTIONS_KEYS", 36);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // Schaltet dieselbe Tafel zwischen Tastatur und Gamepad um.
        _device = Style.Button("", "", () => ShowDevice(!_pad));
        _device.CustomMinimumSize = new Vector2(300, 52);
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
            ShowDevice(_pad);
        });
        var back = Style.Button("CREDITS_BACK", "gold", () => ShowKeys(false));
        reset.SizeFlagsHorizontal = back.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var page = Style.Panel("tafel", 24, 28, Style.Row<VBoxContainer>(10, Style.Row<HBoxContainer>(12, title, _device), grid, _keysHelp, Style.Row<HBoxContainer>(12, reset, back)));
        page.Visible = false;
        return page;
    }

    public void ShowKeys(bool show)
    {
        (_menu.Visible, _keysPage.Visible, _asking) = (!show, show, null);
        if (show)
        {
            ShowDevice(Pad.Active);
            _keyButtons[Keys.All[0].Action].GrabFocus();
        }
        else
        {
            ShowHelp();
            _keys.GrabFocus();
        }
    }

    /// <summary>Zeigt die Tasten oder die Knöpfe am Gamepad.</summary>
    public void ShowDevice(bool pad)
    {
        (_pad, _asking) = (pad, null);
        _device.Text = pad ? "KEYS_SHOW_KEYBOARD" : "KEYS_SHOW_PAD";
        NameKeys(Help);
    }

    /// <summary>Knopf in Worten. Pfeile gibt es in der Schrift der Knöpfe nicht.</summary>
    private static string PadName(string action) => Keys.PadOf(action) switch
    {
        JoyButton.DpadLeft => "PAD_LEFT",
        JoyButton.DpadUp => "PAD_UP",
        JoyButton.DpadRight => "PAD_RIGHT",
        JoyButton.DpadDown => "PAD_DOWN",
        null => "PAD_NONE",
        _ => Keys.PadLabel(action),
    };

    private string Help => _pad ? "PAD_HELP" : "KEYS_HELP";

    /// <summary>Wartet auf die neue Taste für eine Aktion.</summary>
    public void Ask(string action)
    {
        NameKeys(_pad ? "PAD_PRESS" : "KEYS_PRESS");
        _asking = action;
        _keyButtons[action].Text = "…";
    }

    private void NameKeys(string help)
    {
        foreach (var (action, button) in _keyButtons)
        {
            button.Text = !_pad ? Keys.Label(action) : Keys.PadBindable(action) ? PadName(action) : "PAD_STICK";
            button.Disabled = _pad && !Keys.PadBindable(action);
        }

        _keysHelp.Text = help;
    }

    public override void _Input(InputEvent @event)
    {
        if (_asking is not { } action)
        {
            return;
        }

        if (_pad && @event is InputEventJoypadButton { Pressed: true } press && Keys.PadAllows(press.ButtonIndex))
        {
            _asking = null;
            var swapped = Keys.BindPad(action, press.ButtonIndex);
            NameKeys(swapped is null ? Help : string.Format(Tr("KEYS_SWAPPED"), Tr(Keys.All.First(a => a.Action == swapped).Text), Tr(PadName(swapped))));
            GetViewport().SetInputAsHandled();
        }
        // Escape, ein Klick oder ein anderer Knopf am Gamepad lassen alles, wie es war.
        else if (!_pad && @event is InputEventKey { Pressed: true, Echo: false } key)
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
            NameKeys(other is null ? Help : string.Format(Tr("KEYS_SWAPPED"), Tr(Keys.All.First(a => a.Action == other).Text), Keys.Label(other)));
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true } or InputEventKey { Pressed: true })
        {
            _asking = null;
            NameKeys(Help);
            GetViewport().SetInputAsHandled();
        }
    }

    private void ShowHelp() => _help.Text = _inTitle ? "" : Keys.DigHint();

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
        name.CustomMinimumSize = new Vector2(150, 38);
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
        if (key == "grosse_schrift")
        {
            Style.Resize(GetTree().Root);
        }

        _changed?.Invoke();
    }

    private static void Apply()
    {
        // Reserve, damit Herz, Atem, Grollen und Musik zusammen nicht übersteuern.
        AudioServer.SetBusVolumeLinear(0, Get("lautstaerke", 1f));
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(MusicBus), Get("musik", 0.7f));
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(EffectsBus), Get("geraeusche", 0.9f));
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(GiantBus), Get("riese", 1f));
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
            s_window = default;
        }

        // Prüfläufe und Fenster, die der Spieler selbst gezogen hat, bleiben, wie sie sind: Gesetzt wird nur, was sich in den Einstellungen geändert hat.
        if (mode == DisplayServer.WindowMode.Windowed && Session.Test is null && s_window != WindowSize && (s_window != default || Saved.HasSectionKey(Section, "fenster")))
        {
            DisplayServer.WindowSetSize(WindowSize);
            var room = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
            DisplayServer.WindowSetPosition(room.Position + ((room.Size - WindowSize) / 2).Max(Vector2I.Zero));
        }

        s_window = WindowSize;
    }

    private static T Get<[MustBeVariant] T>(string key, T fallback) => Session.Test?.Forces(key) == true ? Variant.From(true).As<T>() : Session.Test?.Forces($"ohne_{key}") == true ? Variant.From(0f).As<T>() : Saved.GetValue(Section, key, Variant.From(fallback)).As<T>();
}
