using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>
/// Töne im Lauf. Herz, Atem, Knöchel und die Rufe der Nacht werden beim Start berechnet, denn sie brauchen genaue
/// Zeiten. Die übrigen Geräusche sind Dateien aus tools/ton/geraeusche.py. Die Musik liegt in <see cref="Music"/>.
/// </summary>
public partial class SynthAudio : Node
{
    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioStreamWav> Made = [];
    private AudioStreamPlayer _heart = null!, _inhale = null!, _exhale = null!, _drill = null!;
    private AudioStreamPlayer _sigh = null!, _rumble = null!, _bell = null!, _box = null!;
    private AudioStreamPlayer _knuckles = null!, _grip = null!, _vein = null!, _roar = null!, _horn = null!;
    private AudioStreamPlayer _hoot = null!, _star = null!, _mumble = null!;
    private AudioStreamPlayer _gulp = null!, _swish = null!, _heartstone = null!, _hammer = null!;
    private AudioStreamPlayer[] _coin = [], _pick = [], _crash = [], _creak = [];
    private int _turn;
    private double _untilBeat;
    private double _sinceBeat = 9;
    private double _beatSeconds = 1;
    private double _untilCreak;

    public override void _Ready()
    {
        // Obertöne im Herzschlag, damit er auch auf kleinen Lautsprechern zu hören ist.
        _heart = Add(Once("heart", () => Tone(0.45, t => Beat(t, 62) + 0.75 * Beat(t - 0.17, 78))), 0);
        _inhale = Add(Once("inhale", () => Noise(2, 0.20, 0.045, loop: true)), -80);
        _exhale = Add(Once("exhale", () => Noise(2, 0.075, 0.012, loop: true)), -80);
        _drill = Add(Load("bohrer_1", loop: true), -80);
        _sigh = Add(Load("seufzer_1"), 0);
        _rumble = Add(Load("grollen_1"), 0);
        _creak = [.. new[] { "knarren_1", "knarren_2", "knarren_3" }.Select(f => Add(Load(f), 0))];
        _coin = [.. new[] { "muenze_1", "muenze_2", "muenze_3" }.Select(f => Add(Load(f), -10))];
        _pick = [.. new[] { "hacke_1", "hacke_2", "hacke_3" }.Select(f => Add(Load(f), -14))];
        _crash = [.. new[] { "einschlag_1", "einschlag_2" }.Select(f => Add(Load(f), 0))];
        _bell = Add(Once("bell", () => Tone(2.5, t => 0.3 * Math.Exp(-t * 1.8) * (Math.Sin(t * Math.Tau * 520) + 0.6 * Math.Sin(t * Math.Tau * 1248)
            + 0.35 * Math.Exp(-t * 3) * Math.Sin(t * Math.Tau * 2080)))), 0);
        _box = Add(Once("box", () => Tone(10, MusicBox)), -2);
        // Knöchel knacken immer schneller, dann greift die Hand zu.
        _knuckles = Add(Once("knuckles", () => Tone(4, t => 0.5 * Math.Exp(-(Math.Pow(t, 1.6) * 1.6 % 1) * 26) * Math.Sin(t * Math.Tau * (240 + 70 * Math.Floor(Math.Pow(t, 1.6) * 1.6 % 3))))), -3);
        _grip = Add(Load("griff_1"), 0);
        _vein = Add(Once("vein", () => Tone(1.1, t => 0.2 * Glint(t, 1319) + 0.2 * Glint(t - 0.09, 1661) + 0.2 * Glint(t - 0.18, 1976) + 0.2 * Glint(t - 0.27, 2637))), -6);
        // Schuhu: ein kurzer und ein langer Ruf, leicht fallend.
        _hoot = Add(Once("hoot", () => Tone(1.5, t => 0.4 * Call(t, 0.22) + 0.45 * Call(t - 0.42, 0.75))), -5);
        // Fällt als Glitzern von oben herab.
        _star = Add(Once("star", () => Tone(3, t => 0.10 * Math.Min(1, t * 3) * Math.Sin(Math.PI * t / 3) * (0.5 + 0.5 * Math.Sin(t * 70)) * Math.Sin(Math.Tau * (2900 * t - 330 * t * t)))), -4);
        // Gemurmel: tiefe Stimme in Silben, ohne Worte.
        _mumble = Add(Once("mumble", () => Tone(2.6, t => 0.5 * Math.Pow(Math.Abs(Math.Sin(t * Math.PI * 2.3)), 0.7) * Math.Sin(Math.PI * t / 2.6)
            * (Math.Sin(Math.Tau * 88 * t + 1.5 * Math.Sin(t * 7)) + 0.6 * Math.Sin(Math.Tau * 176 * t + 3 * Math.Sin(t * 7)) + 0.35 * Math.Sin(Math.Tau * 440 * t + 7.5 * Math.Sin(t * 7))))), -5);
        // Schlafmittel: fünf Schlucke, jeder tiefer. Feder: ein leises Streichen. Herzstein: ein Klang, der selbst wie ein Herz schlägt.
        _gulp = Add(Once("gulp", () => Tone(1.7, t => 0.5 * Math.Exp(-(t % 0.32) * 16) * (t < 1.6 ? 1 : 0) * Math.Sin(Math.Tau * ((230 - 26 * Math.Floor(t / 0.32)) * (t % 0.32) + 260 * (t % 0.32) * (t % 0.32))))), -3);
        _swish = Add(Once("swish", Swish), -4);
        _heartstone = Add(Once("heartstone", () => Tone(1.8, t => 0.6 * Beat(t, 98) + 0.45 * Beat(t - 0.2, 123) + 0.16 * Glint((t - 0.1) * 0.5, 784) + 0.14 * Glint((t - 0.25) * 0.5, 1175))), -3);
        _hammer = Add(Once("hammer", () => Tone(0.35, t => 0.7 * Beat(t, 116) + 0.12 * Math.Exp(-t * 45) * Math.Sin(Math.Tau * 1830 * t))), -8);
        _roar = Add(Load("gebruell_1"), 0);
        // Ein tiefer Hornstoß, der sich nach oben zieht und voller wird.
        _horn = Add(Once("horn", () => Tone(3.2, t => 0.2 * Math.Min(1, t * 5) * Math.Min(1, (3.2 - t) * 2.5) * Enumerable.Range(1, 7).Sum(n => Math.Sin(Math.Tau * n * (110 * t - 6 * Math.Exp(-t * 6))) * Math.Pow(0.45 + 0.35 * Math.Min(1, t * 1.4), n - 1)))), 0);
        _inhale.Play();
        _exhale.Play();
        _drill.Play();
    }

    /// <summary>Schein des Herzschlags, 1 beim Schlag, danach schnell gegen 0. Danach richten sich die Lampen.</summary>
    public float Pulse => (float)(Math.Min(1, _sinceBeat * 20) * Math.Exp(-_sinceBeat * 6));

    /// <summary>Wie weit es bis zum nächsten Herzschlag ist, 0 bis 1. Danach hebt und senkt sich die Ramme des Taktbohrers.</summary>
    public float BeatShare => (float)Math.Min(1, _sinceBeat / _beatSeconds);

    public void Heartstone() => _heartstone.Play();

    public void Sigh() => _sigh.Play();

    public void Rumble() => _rumble.Play();

    public void Coin() => Next(_coin);

    public void Pick() => Next(_pick);

    public void Crash() => Next(_crash);

    public void Knuckles() => _knuckles.Play();

    public void Grip() => _grip.Play();

    public void Vein() => _vein.Play();

    public void Hoot() => _hoot.Play();

    public void Star() => _star.Play();

    public void Mumble() => _mumble.Play();

    public void Roar() => _roar.Play();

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
        _inhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, airFlow) * 0.55f * quiet));
        _exhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, -airFlow) * 0.9f * quiet));
        _drill.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, 0.05f * drills * quiet));

        _untilBeat -= delta;
        _sinceBeat += delta;
        if (_untilBeat <= 0 && !ended)
        {
            // 40 bis 140 Schläge pro Minute (Konzept Abschnitt 5).
            _untilBeat = _beatSeconds = 60.0 / (40 + unrest);
            _heart.VolumeDb = Mathf.Lerp(-7, 2, unrest / 100);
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
        }
    }

    /// <summary>Fassungen wechseln sich ab, damit sich ein häufiges Geräusch nicht abnutzt.</summary>
    private void Next(AudioStreamPlayer[] takes) => takes[_turn++ % takes.Length].Play();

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

    private AudioStreamPlayer Add(AudioStream stream, float db)
    {
        var player = new AudioStreamPlayer { Stream = stream, VolumeDb = db, Bus = Options.EffectsBus };
        AddChild(player);
        return player;
    }

    private static double Call(double t, double seconds) => t < 0 || t > seconds ? 0
        : Math.Pow(Math.Sin(Math.PI * t / seconds), 0.6) * (Math.Sin(Math.Tau * (392 * t - 30 * t * t)) + 0.18 * Math.Sin(Math.Tau * 2 * (392 * t - 30 * t * t)));

    private static double Glint(double t, double hertz) => t < 0 ? 0 : Math.Exp(-t * 7) * Math.Sin(t * Math.Tau * hertz);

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
