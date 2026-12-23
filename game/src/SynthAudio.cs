using System;
using Godot;
using GiantCore.Random;

namespace SleepingGiant;

/// <summary>
/// Alle Töne der Graubox, beim Start berechnet. Herz und Atem tragen die Unruhe, deshalb liegen sie nie unter
/// anderen Geräuschen. Ersatz durch aufgenommene oder erzeugte Töne kommt mit der Demo.
/// </summary>
public partial class SynthAudio : Node
{
    private const int Rate = 22050;
    private AudioStreamPlayer _heart = null!, _inhale = null!, _exhale = null!, _drill = null!, _creak = null!;
    private AudioStreamPlayer _sigh = null!, _rumble = null!, _coin = null!, _pick = null!, _crash = null!, _bell = null!, _box = null!;
    private AudioStreamPlayer _knuckles = null!, _grip = null!, _vein = null!, _roar = null!;
    private double _untilBeat;
    private double _untilCreak;

    public override void _Ready()
    {
        // Reserve, damit Herz, Atem und Grollen zusammen nicht übersteuern.
        AudioServer.SetBusVolumeDb(0, -7);
        // Obertöne im Herzschlag, damit er auch auf kleinen Lautsprechern zu hören ist.
        _heart = Add(Tone(0.45, t => Beat(t, 62) + 0.75 * Beat(t - 0.17, 78)), 0);
        _inhale = Add(Noise(2, 0.20, 0.045, loop: true), -80);
        _exhale = Add(Noise(2, 0.075, 0.012, loop: true), -80);
        _drill = Add(Tone(0.5, t => 0.25 * Math.Sign(Math.Sin(t * Math.Tau * 44)) * (0.6 + 0.4 * Math.Sin(t * Math.Tau * 22)), loop: true), -80);
        _sigh = Add(Shape(Noise01(1.5, 0.10, 0.015), t => Math.Sin(Math.PI * Math.Min(1, t / 1.5)) * 1.1,
            t => 0.22 * Math.Sin(Math.Tau * (190 * t - 32 * t * t))), 0);
        _rumble = Add(Shape(Noise01(3, 0.02, 0.002), t => Math.Min(1, t / 2.6) * 1.2, _ => 0), 0);
        _creak = Add(Tone(0.55, t => 0.5 * Math.Pow(Math.Abs(Math.Sin(t * Math.PI * (34 + 60 * t))), 14)
            * Math.Sin(t * Math.Tau * 410) * Math.Sin(Math.PI * t / 0.55)), -4);
        _coin = Add(Tone(0.4, t => 0.3 * Math.Exp(-t * 11) * (Math.Sin(t * Math.Tau * 1660) + 0.6 * Math.Sin(t * Math.Tau * 2490))), -10);
        _pick = Add(Shape(Noise01(0.09, 0.6, 0.2), t => Math.Exp(-t * 60), t => 0.3 * Math.Exp(-t * 45) * Math.Sin(t * Math.Tau * 900)), -14);
        _crash = Add(Shape(Noise01(1.1, 0.12, 0.004), t => 1.6 * Math.Exp(-t * 4), t => 0.6 * Math.Exp(-t * 7) * Math.Sin(t * Math.Tau * 45)), 0);
        _bell = Add(Tone(2.5, t => 0.3 * Math.Exp(-t * 1.8) * (Math.Sin(t * Math.Tau * 520) + 0.6 * Math.Sin(t * Math.Tau * 1248)
            + 0.35 * Math.Exp(-t * 3) * Math.Sin(t * Math.Tau * 2080))), 0);
        _box = Add(Tone(10, MusicBox), -2);
        // Knöchel knacken immer schneller, dann greift die Hand zu.
        _knuckles = Add(Tone(4, t => 0.5 * Math.Exp(-(Math.Pow(t, 1.6) * 1.6 % 1) * 26) * Math.Sin(t * Math.Tau * (240 + 70 * Math.Floor(Math.Pow(t, 1.6) * 1.6 % 3)))), -3);
        _grip = Add(Shape(Noise01(0.5, 0.2, 0.01), t => 1.2 * Math.Exp(-t * 11), t => 0.7 * Math.Exp(-t * 9) * Math.Sin(t * Math.Tau * 70)), -3);
        _vein = Add(Tone(1.1, t => 0.2 * Glint(t, 1319) + 0.2 * Glint(t - 0.09, 1661) + 0.2 * Glint(t - 0.18, 1976) + 0.2 * Glint(t - 0.27, 2637)), -6);
        _roar = Add(Shape(Noise01(3.2, 0.25, 0.01), t => 0.9 * Math.Sin(Math.PI * Math.Min(1, t / 3.2)) * (0.7 + 0.3 * Math.Sin(t * Math.Tau * 23)),
            t => 0.5 * Math.Sin(Math.PI * Math.Min(1, t / 3.2)) * Math.Tanh(3 * Math.Sin(Math.Tau * (78 * t - 7 * t * t)))), 0);
        _inhale.Play();
        _exhale.Play();
        _drill.Play();
    }

    public void Sigh() => _sigh.Play();

    public void Rumble() => _rumble.Play();

    public void Coin() => _coin.Play();

    public void Pick() => _pick.Play();

    public void Crash() => _crash.Play();

    public void Knuckles() => _knuckles.Play();

    public void Grip() => _grip.Play();

    public void Vein() => _vein.Play();

    public void Roar() => _roar.Play();

    public void PlayTool(string key) => (key == "glocke" ? _bell : _box).Play();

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

    public void Update(double delta, float unrest, float airFlow, int drills, bool ended)
    {
        var quiet = ended ? 0f : 1f;
        _inhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, airFlow) * 0.55f * quiet));
        _exhale.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Max(0, -airFlow) * 0.9f * quiet));
        _drill.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, 0.05f * drills * quiet));

        _untilBeat -= delta;
        if (_untilBeat <= 0 && !ended)
        {
            // 40 bis 140 Schläge pro Minute (Konzept Abschnitt 5).
            _untilBeat = 60.0 / (40 + unrest);
            _heart.VolumeDb = Mathf.Lerp(-7, 2, unrest / 100);
            _heart.Play();
        }

        _untilCreak -= delta;
        if (unrest >= 85 && _untilCreak <= 0 && !ended)
        {
            _untilCreak = 1.1;
            _creak.Play();
        }
    }

    private AudioStreamPlayer Add(AudioStreamWav stream, float db)
    {
        var player = new AudioStreamPlayer { Stream = stream, VolumeDb = db };
        AddChild(player);
        return player;
    }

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

    private static AudioStreamWav Shape(double[] noise, Func<double, double> envelope, Func<double, double> tone)
    {
        for (var i = 0; i < noise.Length; i++)
        {
            noise[i] = noise[i] * envelope((double)i / Rate) + tone((double)i / Rate);
        }

        return Pack(noise, false);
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
