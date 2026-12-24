using System;
using System.Linq;
using System.Text.Json;
using Godot;

namespace SleepingGiant;

/// <summary>Pause mit Einstellungen: Lautstärken, Vollbild und grobe Bildpunkte. Hält das Spiel an, solange sie offen ist.</summary>
public partial class Options : CanvasLayer
{
    public const string MusicBus = "Musik";
    public const string EffectsBus = "Geraeusche";
    private const string SavePath = "user://einstellungen.cfg";
    private const string Section = "spiel";

    private static readonly ConfigFile Saved = new();
    private static bool s_loaded;

    private readonly Action? _changed;
    private readonly string? _leave;
    private readonly bool _inTitle;
    private Button _back = null!, _credits = null!, _creditsBack = null!;
    private Control _menu = null!, _creditsPage = null!;
    private RichTextLabel _creditsText = null!;
    private Label _help = null!;

    /// <param name="changed">Wird nach jeder Änderung gerufen.</param>
    /// <param name="leave">Beschriftung des Knopfs zum Titelmenü. Ohne sie sind es die Einstellungen im Titelmenü selbst.</param>
    public Options(Action? changed, string? leave) => (_changed, _leave, _inTitle) = (changed, leave, leave is null);

    public Options()
        : this(null, null)
    {
    }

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
        var box = Style.Row<VBoxContainer>(10, title);
        box.CustomMinimumSize = new Vector2(600, 0);
        var panel = Style.Panel("tafel", 24, 28, box);
        center.AddChild(panel);
        AddSlider(box, "OPTION_VOLUME", "lautstaerke", 1);
        AddSlider(box, "OPTION_MUSIC", "musik", 0.7f);
        AddSlider(box, "OPTION_EFFECTS", "geraeusche", 1);
        AddSwitch(box, "OPTION_FULLSCREEN", "vollbild", false);
        AddSwitch(box, "OPTION_PIXELS", "grobe_punkte", true);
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
            Change("sprache", TranslationServer.GetLocale().StartsWith("de", StringComparison.Ordinal) ? "en" : "de"));
        button.CustomMinimumSize = new Vector2(200, 48);
        box.AddChild(Style.Row<HBoxContainer>(12, name, button));
    }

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
            _help.Text = _inTitle ? "" : Pad.Active ? "HINT_DIG_PAD" : "HINT_DIG";
            _back.GrabFocus();
        }
        else if (Session.Test is null)
        {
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

    private void AddSwitch(VBoxContainer box, string text, string key, bool fallback)
    {
        var button = new CheckButton { Text = text, ButtonPressed = Get(key, fallback) };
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
