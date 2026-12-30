using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>
/// Töne im Lauf. Was der Riese von sich gibt, liegt auf dem Bus „Riese“ mit eigenem Regler. Maschinen und Musik treten zurück, je unruhiger er schläft,
/// denn gespielt wird nach dem Herz. Herz, Atem, Knöchel und die Rufe der Nacht werden beim Start berechnet, denn sie brauchen genaue
/// Zeiten. Die übrigen Geräusche sind Dateien aus tools/ton/geraeusche.py. Die Musik liegt in <see cref="Music"/>.
/// </summary>
public partial class SynthAudio : Node
{
    /// <summary>Maschinen und Schichtmusik, beide treten zurück, wenn er unruhig wird.</summary>
    public const string MachineBus = "Maschinen", OtherBus = "Nachtmusik";

    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioStreamWav> Made = [];
    private AudioStreamPlayer _heart = null!, _inhale = null!, _exhale = null!;
    private AudioStreamPlayer[] _drills = [];
    private int _machines, _others;
    private AudioStreamPlayer _sigh = null!, _rumble = null!, _bell = null!, _box = null!;
    private AudioStreamPlayer _knuckles = null!, _grip = null!, _vein = null!, _roar = null!, _horn = null!;
    private AudioStreamPlayer _hoot = null!, _star = null!, _mumble = null!;
    private AudioStreamPlayer _gulp = null!, _swish = null!, _heartstone = null!, _hammer = null!;
    private AudioStreamPlayer[] _coin = [], _pick = [], _crash = [], _creak = [];
    private int _turn;
    private readonly Dictionary<AudioStreamPlayer, (string Bus, float Pitch)> _home = [];
    private double _untilBeat;
    private double _sinceBeat = 9;
    private double _beatSeconds = 1;
    private double _untilCreak;
    private float _room;
    private float _hush, _yield;
    private int _phase;
    private AudioStreamPlayer _chatter = null!, _swat = null!, _thunder = null!, _wind = null!, _birds = null!;
    private AudioStreamPlayer _buzz = null!, _rain = null!, _hum = null!;
    private float _buzzing, _raining, _humming;

    /// <summary>Wie weit die Busse links und rechts liegen. Aus der Mitte kommt, was keinen Ort hat.</summary>
    private static readonly float[] Sides = [-0.7f, -0.35f, 0, 0.35f, 0.7f];

    /// <summary>Ein Geräusch hat begonnen, Schlüssel der Texte SOUND_…</summary>
    public event Action<string>? Heard;

    public override void _Ready()
    {
        _machines = Bus(MachineBus);
        _others = Bus(OtherBus);
        // Jeder Riese hat seine Stimme. Die berechneten Laute klingen bei Ilse höher und bei Orm tiefer.
        var giant = Session.Giant;
        var voice = giant switch { "ilse" => 1.4f, "orm" => 0.72f, _ => 1f };
        // Klopfen mit Obertönen bis 400 Hz, damit der Herzschlag auch aus kleinen Lautsprechern kommt.
        _heart = Voice(Once("heart", () => Tone(0.45, t => 0.8 * (Knock(t, 66) + 0.72 * Knock(t - 0.17, 84)))), 0);
        _inhale = Voice(Once("inhale", () => Noise(2, 0.20, 0.045, loop: true)), -80, Mathf.Sqrt(voice));
        _exhale = Voice(Once("exhale", () => Noise(2, 0.075, 0.012, loop: true)), -80, Mathf.Sqrt(voice));
        _drills = [.. new[] { "bohrer_1", "bohrer_2", "bohrertief_1" }.Select(f => Add(Load(f, loop: true), -80, MachineBus))];
        _sigh = Voice(Load(giant is "ilse" or "orm" ? $"{giant}seufzer_1" : "seufzer_1"), 0);
        _rumble = Voice(Load("grollen_1"), 0, Mathf.Sqrt(voice));
        _creak = [.. new[] { "knarren_1", "knarren_2", "knarren_3" }.Select(f => Voice(Load(f), 0))];
        _hum = Voice(Load("singen_1", loop: true), -80, voice);
        _chatter = Add(Load("elster_1"), 0);
        _swat = Add(Once("swat", () => Tone(0.18, t => 0.8 * Beat(t, 190) + 0.5 * Math.Exp(-t * 60) * Math.Sin(Math.Tau * 1400 * t))), -4);
        _thunder = Add(Load("donner_1"), 0);
        _wind = Add(Load("wind_1"), 0);
        _birds = Add(Load("voegel_1"), 0);
        _buzz = Add(Load("muecke_1", loop: true), -80);
        _rain = Add(Load("regen_1", loop: true), -80);
        _coin = [.. new[] { "muenze_1", "muenze_2", "muenze_3" }.Select(f => Add(Load(f), -8, MachineBus))];
        _pick = [.. new[] { "hacke_1", "hacke_2", "hacke_3" }.Select(f => Add(Load(f), -9, MachineBus))];
        _crash = [.. new[] { "einschlag_1", "einschlag_2" }.Select(f => Voice(Load(f), 0))];
        _bell = Add(Once("bell", () => Tone(2.5, t => 0.3 * Math.Exp(-t * 1.8) * (Math.Sin(t * Math.Tau * 520) + 0.6 * Math.Sin(t * Math.Tau * 1248)
            + 0.35 * Math.Exp(-t * 3) * Math.Sin(t * Math.Tau * 2080)))), 0);
        _box = Add(Once("box", () => Tone(10, MusicBox)), -2);
        // Knöchel knacken immer schneller, dann greift die Hand zu.
        _knuckles = Voice(Once("knuckles", () => Tone(4, t => 0.5 * Math.Exp(-(Math.Pow(t, 1.6) * 1.6 % 1) * 26) * Math.Sin(t * Math.Tau * (240 + 70 * Math.Floor(Math.Pow(t, 1.6) * 1.6 % 3))))), -3);
        _grip = Voice(Load("griff_1"), 0);
        _vein = Add(Once("vein", () => Tone(1.1, t => 0.2 * Glint(t, 1319) + 0.2 * Glint(t - 0.09, 1661) + 0.2 * Glint(t - 0.18, 1976) + 0.2 * Glint(t - 0.27, 2637))), -6);
        // Schuhu: ein kurzer und ein langer Ruf, leicht fallend.
        _hoot = Add(Once("hoot", () => Tone(1.5, t => 0.4 * Call(t, 0.22) + 0.45 * Call(t - 0.42, 0.75))), -5);
        // Fällt als Glitzern von oben herab.
        _star = Add(Once("star", () => Tone(3, t => 0.10 * Math.Min(1, t * 3) * Math.Sin(Math.PI * t / 3) * (0.5 + 0.5 * Math.Sin(t * 70)) * Math.Sin(Math.Tau * (2900 * t - 330 * t * t)))), -4);
        // Gemurmel: tiefe Stimme in Silben, ohne Worte.
        _mumble = Voice(Once("mumble", () => Tone(2.6, t => 0.5 * Math.Pow(Math.Abs(Math.Sin(t * Math.PI * 2.3)), 0.7) * Math.Sin(Math.PI * t / 2.6)
            * (Math.Sin(Math.Tau * 88 * t + 1.5 * Math.Sin(t * 7)) + 0.6 * Math.Sin(Math.Tau * 176 * t + 3 * Math.Sin(t * 7)) + 0.35 * Math.Sin(Math.Tau * 440 * t + 7.5 * Math.Sin(t * 7))))), -3, voice);
        // Schlafmittel: fünf Schlucke, jeder tiefer. Feder: ein leises Streichen. Herzstein: ein Klang, der selbst wie ein Herz schlägt.
        _gulp = Add(Once("gulp", () => Tone(1.7, t => 0.5 * Math.Exp(-(t % 0.32) * 16) * (t < 1.6 ? 1 : 0) * Math.Sin(Math.Tau * ((230 - 26 * Math.Floor(t / 0.32)) * (t % 0.32) + 260 * (t % 0.32) * (t % 0.32))))), -3);
        _swish = Add(Once("swish", Swish), -4);
        _heartstone = Add(Once("heartstone", () => Tone(1.8, t => 0.6 * Beat(t, 98) + 0.45 * Beat(t - 0.2, 123) + 0.16 * Glint((t - 0.1) * 0.5, 784) + 0.14 * Glint((t - 0.25) * 0.5, 1175))), -3);
        _hammer = Add(Once("hammer", () => Tone(0.35, t => 0.7 * Beat(t, 116) + 0.12 * Math.Exp(-t * 45) * Math.Sin(Math.Tau * 1830 * t))), -8, MachineBus);
        _roar = Voice(Load(giant is "ilse" or "orm" ? $"{giant}gebruell_1" : "gebruell_1"), 0);
        // Ein tiefer Hornstoß, der sich nach oben zieht und voller wird.
        _horn = Add(Once("horn", () => Tone(3.2, t => 0.2 * Math.Min(1, t * 5) * Math.Min(1, (3.2 - t) * 2.5) * Enumerable.Range(1, 7).Sum(n => Math.Sin(Math.Tau * n * (110 * t - 6 * Math.Exp(-t * 6))) * Math.Pow(0.45 + 0.35 * Math.Min(1, t * 1.4), n - 1)))), 0);
        _inhale.Play();
        _exhale.Play();
        Array.ForEach(_drills, d => d.Play());
        _buzz.Play();
        _rain.Play();
        _hum.Play();
    }

    public override void _ExitTree()
    {
        // Werkstatt und Titel sollen nichts von der letzten Nacht erben.
        AudioServer.SetBusVolumeDb(_machines, 0);
        AudioServer.SetBusVolumeDb(_others, 0);
    }

    /// <summary>Unterbus der Geräusche oder der Musik, einmal angelegt.</summary>
    public static int Bus(string name)
    {
        if (AudioServer.GetBusIndex(name) < 0)
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, name);
            AudioServer.SetBusSend(AudioServer.BusCount - 1, name == MachineBus ? Options.EffectsBus : Options.MusicBus);
        }

        return AudioServer.GetBusIndex(name);
    }

    /// <summary>Unterbus für die Seite, von der ein Geräusch kommt: -1 ist der linke, 1 der rechte Bildrand.</summary>
    private static string SideBus(string bus, float side)
    {
        var step = Mathf.RoundToInt(Mathf.Clamp(side, -1, 1) * 2) + 2;
        var name = $"{bus}{step}";
        if (Sides[step] == 0)
        {
            return bus;
        }

        if (AudioServer.GetBusIndex(name) < 0)
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, name);
            AudioServer.SetBusSend(AudioServer.BusCount - 1, bus);
            AudioServer.AddBusEffect(AudioServer.BusCount - 1, new AudioEffectPanner { Pan = Sides[step] });
        }

        return name;
    }

    /// <summary>Schein des Herzschlags, 1 beim Schlag, danach schnell gegen 0. Danach richten sich die Lampen.</summary>
    public float Pulse => (float)(Math.Min(1, _sinceBeat * 20) * Math.Exp(-_sinceBeat * 6));

    /// <summary>Wie weit es bis zum nächsten Herzschlag ist, 0 bis 1. Danach hebt und senkt sich die Ramme des Taktbohrers.</summary>
    public float BeatShare => (float)Math.Min(1, _sinceBeat / _beatSeconds);

    /// <summary>Töne der Umgebung: Mücke, Regen und sein Summen im Schlaf.</summary>
    public void Around(double delta, bool midge, bool rain, bool humming, float midgeSide = 0)
    {
        if (midge && _buzzing <= 0)
        {
            _buzz.Bus = SideBus(Options.EffectsBus, midgeSide);
        }

        _buzzing = Fade(_buzz, _buzzing, midge, 0.55f, 3, "MUECKE");
        _raining = Fade(_rain, _raining, rain, 0.6f, 0.7f, "REGEN");
        _humming = Fade(_hum, _humming, humming, 1, 1, "SUMMEN");

        float Fade(AudioStreamPlayer player, float now, bool on, float full, float speed, string caption)
        {
            if (on && now <= 0)
            {
                Heard?.Invoke(caption);
            }

            now = Mathf.MoveToward(now, on ? 1 : 0, (float)delta * speed);
            player.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, now * full));
            return now;
        }
    }

    public void Chatter(float side = 0) => Sound(_chatter, "ELSTER", side);

    public void Swat() => _swat.Play();

    public void Thunder() => Sound(_thunder, "DONNER");

    public void Wind() => Sound(_wind, "WIND");

    public void Birds() => _birds.Play();

    private void Sound(AudioStreamPlayer player, string caption, float side = 0)
    {
        Play(player, side);
        // Kündigt der Riese etwas an, machen Maschinen und Musik ihm kurz Platz.
        _yield = player.Bus.ToString().StartsWith(Options.GiantBus) ? 1.3f : _yield;
        Heard?.Invoke(caption);
    }

    /// <summary>Spielt ein Geräusch von seiner Seite, jedes Mal ein wenig höher oder tiefer, damit es sich nicht abnutzt.</summary>
    private void Play(AudioStreamPlayer player, float side = 0)
    {
        if (!_home.TryGetValue(player, out var home))
        {
            _home[player] = home = (player.Bus, player.PitchScale);
        }

        player.Bus = SideBus(home.Bus, side);
        player.PitchScale = home.Pitch * (0.96f + 0.08f * (_turn++ * 0.618f % 1));
        player.Play();
    }

    public void Heartstone() => _heartstone.Play();

    public void Sigh() => Sound(_sigh, "SEUFZER");

    public void Rumble(float side = 0) => Sound(_rumble, "GROLLEN", side);

    public void Coin() => Next(_coin);

    public void Pick() => Next(_pick);

    public void Crash(float side = 0) => Next(_crash, side);

    public void Knuckles() => Sound(_knuckles, "KNOECHEL");

    public void Grip() => _grip.Play();

    public void Vein(float side = 0) => Sound(_vein, "ADER", side);

    public void Hoot(float side = 0) => Sound(_hoot, "EULE", side);

    public void Star(float side = 0) => Sound(_star, "STERN", side);

    public void Mumble() => Sound(_mumble, "MURMELN");

    public void Roar() => Sound(_roar, "GEBRUELL");

    public void Horn() => _horn.Play();

    public void PlayTool(string key) => (key switch { "glocke" => _bell, "schlafmittel" => _gulp, "feder" or "kissen" => _swish, _ => _box }).Play();

    private static AudioStreamWav Swish()
    {
        var air = Noise01(0.9, 0.55, 0.12);
        return Tone(0.9, t => air[Math.Min(air.Length - 1, (int)(t * Rate))] * Math.Pow(Math.Sin(Math.PI * t / 0.45), 2) * Math.Sin(Math.PI * t / 0.9));
    }

    /// <summary>Kleine Schlafmelodie, zehn Sekunden wie die Wirkung der Spieluhr.</summary>
    private static double MusicBox(double t)
    {
        ReadOnlySpan<int> notes = [7, 4, 0, 4, 9, 7, 4, 2, 5, 4, 2, 0, 7, 4, 2, 0];
        const double beat = 0.6;
        double sum = 0;
        for (var i = 0; i < notes.Length; i++)
        {
            var since = t - i * beat;
            if (since is >= 0 and < 2)
            {
                var hertz = 1046.5 * Math.Pow(2, notes[i] / 12.0);
                sum += Math.Exp(-since * 4) * (Math.Sin(since * Math.Tau * hertz) + 0.25 * Math.Sin(since * Math.Tau * hertz * 3));
            }
        }

        return 0.22 * sum;
    }

    public void Update(double delta, float unrest, float airFlow, int drills, int hammers, bool ended)
    {
        var quiet = ended ? 0f : 1f;
        _inhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, airFlow) * 0.42f * quiet));
        _exhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, -airFlow) * 0.68f * quiet));
        // Drei Maschinen klingen verschieden. Zehn sind lauter als eine, aber nicht zehnmal so laut.
        for (var i = 0; i < _drills.Length; i++)
        {
            _drills[i].VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, 0.17f * Mathf.Sqrt((drills + _drills.Length - 1 - i) / _drills.Length) * quiet));
        }

        // Je unruhiger er schläft, desto weiter treten Maschinen und Musik zurück.
        _hush = Mathf.MoveToward(_hush, ended ? 0 : Mathf.Clamp((unrest - 35) / 45, 0, 1), (float)delta * 0.5f);
        _yield = Mathf.Max(0, _yield - (float)delta);
        var room = Mathf.Min(1, _yield * 2.5f);
        _room = Mathf.MoveToward(_room, ended ? 0 : room, (float)delta * 8);
        AudioServer.SetBusVolumeDb(_machines, -6 * _hush - 5 * _room);
        AudioServer.SetBusVolumeDb(_others, -5 * _hush - 3 * _room);

        _untilBeat -= delta;
        _sinceBeat += delta;
        if (_untilBeat <= 0 && !ended)
        {
            // 40 bis 140 Schläge pro Minute (Konzept Abschnitt 5).
            _untilBeat = _beatSeconds = 60.0 / (40 + unrest);
            // Lauter und heller mit jeder Phase: Tempo allein unterscheidet zwei benachbarte Phasen zu wenig.
            var phase = unrest >= Session.Threshold("schwelle") ? 3 : unrest >= Session.Threshold("traum") ? 2 : unrest >= Session.Threshold("unruhig") ? 1 : 0;
            _heart.VolumeDb = Mathf.Lerp(-8, 2, unrest / 100);
            _heart.PitchScale = 1 + 0.13f * phase;
            if (phase != _phase)
            {
                Heard?.Invoke($"HERZ_{phase}");
                _phase = phase;
            }

            _heart.Play();
            _sinceBeat = 0;
            if (hammers > 0)
            {
                _hammer.VolumeDb = -10 + 1.5f * Math.Min(4, hammers);
                _hammer.Play();
            }

        }

        _untilCreak -= delta;
        if (unrest >= Session.Threshold("schwelle") && _untilCreak <= 0 && !ended)
        {
            _untilCreak = 1.1;
            Next(_creak);
            Heard?.Invoke("KNARREN");
        }
    }

    /// <summary>Fassungen wechseln sich ab, damit sich ein häufiges Geräusch nicht abnutzt.</summary>
    private void Next(AudioStreamPlayer[] takes, float side = 0) => Play(takes[_turn % takes.Length], side);

    private static AudioStreamOggVorbis Load(string file, bool loop = false)
    {
        var stream = GD.Load<AudioStreamOggVorbis>($"res://assets/geraeusche/{file}.ogg");
        stream.Loop = loop;
        return stream;
    }

    /// <summary>Berechnet einen Ton beim ersten Mal und merkt ihn sich. Jede weitere Nacht lädt dadurch schneller.</summary>
    private static AudioStreamWav Once(string name, Func<AudioStreamWav> make)
    {
        if (!Made.TryGetValue(name, out var stream))
        {
            Made[name] = stream = make();
        }

        return stream;
    }

    /// <summary>Ton des Riesen, mit eigenem Regler in den Einstellungen.</summary>
    private AudioStreamPlayer Voice(AudioStream stream, float db, float pitch = 1)
    {
        var player = Add(stream, db, Options.GiantBus);
        player.PitchScale = pitch;
        return player;
    }

    private AudioStreamPlayer Add(AudioStream stream, float db, string? bus = null)
    {
        var player = new AudioStreamPlayer { Stream = stream, VolumeDb = db, Bus = bus ?? Options.EffectsBus };
        AddChild(player);
        return player;
    }

    private static double Call(double t, double seconds) => t < 0 || t > seconds ? 0
        : Math.Pow(Math.Sin(Math.PI * t / seconds), 0.6) * (Math.Sin(Math.Tau * (392 * t - 30 * t * t)) + 0.18 * Math.Sin(Math.Tau * 2 * (392 * t - 30 * t * t)));

    private static double Glint(double t, double hertz) => t < 0 ? 0 : Math.Exp(-t * 7) * Math.Sin(t * Math.Tau * hertz);

    /// <summary>Herzschlag: tiefer Grundton, dazu Obertöne, die kleine Lautsprecher wiedergeben.</summary>
    private static double Knock(double t, double hertz) => t < 0 ? 0
        : Math.Min(1, t * 260) * (Math.Exp(-t * 18) * (0.55 * Math.Sin(t * Math.Tau * hertz) + 0.34 * Math.Sin(t * Math.Tau * hertz * 2.02))
            + Math.Exp(-t * 30) * (0.34 * Math.Sin(t * Math.Tau * hertz * 3.98) + 0.22 * Math.Sin(t * Math.Tau * hertz * 5.9)));

    private static double Beat(double t, double hertz) => t < 0 ? 0
        : Math.Min(1, t * 200) * Math.Exp(-t * 20) * (0.75 * Math.Sin(t * Math.Tau * hertz) + 0.3 * Math.Sin(t * Math.Tau * hertz * 2.5));

    private static AudioStreamWav Tone(double seconds, Func<double, double> wave, bool loop = false)
    {
        var samples = new double[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = wave((double)i / Rate);
        }

        return Pack(samples, loop);
    }

    private static AudioStreamWav Noise(double seconds, double high, double low, bool loop)
    {
        // Enden überblenden, damit die Schleife nicht knackt.
        var raw = Noise01(seconds + 0.25, high, low);
        var length = (int)(seconds * Rate);
        var fade = raw.Length - length;
        for (var i = 0; i < fade; i++)
        {
            var w = (double)i / fade;
            raw[i] = raw[i] * Math.Sqrt(w) + raw[length + i] * Math.Sqrt(1 - w);
        }

        return Pack(raw[..length], loop);
    }

    /// <summary>Rauschen zwischen zwei Filtergrenzen (Anteile der Abtastrate), auf gleiche Lautheit gebracht.</summary>
    private static double[] Noise01(double seconds, double high, double low)
    {
        var samples = new double[(int)(seconds * Rate)];
        double a = 0, b = 0, sum = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            a += (StableHash.Unit(7, i, "noise") * 2 - 1 - a) * high;
            b += (a - b) * low;
            samples[i] = a - b;
            sum += samples[i] * samples[i];
        }

        var gain = 0.22 / Math.Sqrt(sum / samples.Length);
        return Array.ConvertAll(samples, s => s * gain);
    }

    private static AudioStreamWav Pack(double[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(Math.Clamp(samples[i], -1, 1) * short.MaxValue));
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Rate,
            Data = bytes,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopEnd = samples.Length,
        };
    }
}
