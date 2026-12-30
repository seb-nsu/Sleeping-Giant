using System;
using System.Collections.Generic;
using Godot;

namespace SleepingGiant;

/// <summary>
/// Musik in Schichten: Alle Schleifen laufen leise mit, zu hören ist die zur Stunde der Nacht. Wie unruhig Brom schläft,
/// verrät sie mit Absicht nicht, dafür sind Herz, Atem und Augen da. Erst wenn er aufwacht, setzt „schwelle“ ein. Lebt über Szenenwechsel hinweg.
/// </summary>
public partial class Music : Node
{
    private const float FadeSeconds = 4, NightFadeSeconds = 12;
    private readonly Dictionary<string, (AudioStreamPlayer Player, float Share)> _layers = [];
    private string? _current;
    private float _seconds = FadeSeconds;

    private static Music? s_instance;

    /// <param name="night">Vergangener Teil der Nacht, 0 bis 1.</param>
    public static string LayerAt(double night) => night < 0.35 ? "tief" : night < 0.7 ? "unruhig" : "traum";

    /// <summary>Blendet zu einer Schicht über, null blendet alles aus.</summary>
    public static void Play(Node anyNode, string? layer)
    {
        if (s_instance is null)
        {
            s_instance = new Music { Name = "Musik", ProcessMode = ProcessModeEnum.Always };
            anyNode.GetTree().Root.CallDeferred(Node.MethodName.AddChild, s_instance);
        }

        if (s_instance._current == layer)
        {
            return;
        }

        // Wach wird er plötzlich, die Stunden der Nacht wechseln unmerklich.
        var hours = new[] { "tief", "unruhig", "traum" };
        s_instance._seconds = layer == "schwelle" ? 1.5f : Array.IndexOf(hours, layer) >= 0 && Array.IndexOf(hours, s_instance._current) >= 0 ? NightFadeSeconds : FadeSeconds;
        s_instance._current = layer;
    }

    /// <summary>Beendet das Spiel. Der Ton hält kurz vorher an, sonst meldet Godot beim Beenden belegte Ressourcen als Fehler.</summary>
    public static void Quit(Node anyNode, int exitCode = 0)
    {
        var tree = anyNode.GetTree();
        tree.Paused = true;
        foreach (var player in tree.Root.FindChildren("*", nameof(AudioStreamPlayer), true, false))
        {
            ((AudioStreamPlayer)player).Stop();
        }

        tree.CreateTimer(0.4).Timeout += () => tree.Quit(exitCode);
    }

    public override void _Ready()
    {
        SynthAudio.Bus(SynthAudio.OtherBus);
        foreach (var key in new[] { "tief", "unruhig", "traum", "schwelle", "werkstatt" })
        {
            var stream = GD.Load<AudioStreamOggVorbis>($"res://assets/musik/{key}.ogg");
            stream.Loop = true;
            var player = new AudioStreamPlayer { Stream = stream, VolumeLinear = 0, Bus = key is "schwelle" or "werkstatt" ? Options.MusicBus : SynthAudio.OtherBus };
            AddChild(player);
            player.Play();
            _layers[key] = (player, 0);
        }
    }

    public override void _ExitTree() => s_instance = null;

    public override void _Process(double delta)
    {
        foreach (var (key, (player, share)) in _layers)
        {
            var next = Mathf.MoveToward(share, key == _current ? 1 : 0, (float)delta / _seconds);
            // Gleiche Leistung beim Überblenden, sonst entsteht in der Mitte ein Loch.
            player.VolumeLinear = Mathf.Sin(next * Mathf.Pi / 2);
            _layers[key] = (player, next);
        }
    }
}
