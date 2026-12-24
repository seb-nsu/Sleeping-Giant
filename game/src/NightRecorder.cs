using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Meta;
using SleepingGiant.Core.Run;

namespace SleepingGiant;

/// <summary>
/// Schreibt je Nacht ein Protokoll nach user://protokoll, nur auf diesen Rechner. Tester schicken es selbst weiter.
/// Geschrieben wird jede Minute, am Ende und beim Verlassen. So bleibt auch nach einem Absturz etwas übrig.
/// </summary>
public sealed class NightRecorder(ulong seed)
{
    private const string Folder = "user://protokoll";
    private const int Keep = 60;

    private readonly Profile _profile = Session.Profile;
    private readonly string? _challenge = Session.Challenge?.Key;
    private readonly List<Command> _commands = [];
    private readonly string _file = $"{Folder}/{Time.GetDatetimeStringFromSystem().Replace(":", "-")}.json";
    private RunState? _state;
    private bool _finished;

    /// <param name="tick">Schritt, in dem die Befehle galten.</param>
    /// <param name="after">Zustand danach.</param>
    public void Record(long tick, IReadOnlyList<Command> commands, RunState after)
    {
        NightLog.Append(_commands, tick, commands);
        _state = after;
        if (after.Result is not null || after.Tick % 600 == 0)
        {
            Write();
        }
    }

    public void Write()
    {
        if (_finished || _state is null || Session.Playground || Session.Test is { WritesLog: false })
        {
            return;
        }

        _finished = _state.Result is not null;
        var log = new NightLog(ProjectSettings.GetSetting("application/config/version").AsString(), Session.DataHash, seed, _profile, _state.Tick, _state.Result, _commands, _challenge);
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        using (var file = FileAccess.Open(_file, FileAccess.ModeFlags.Write))
        {
            if (file is null || !file.StoreString(log.Save()))
            {
                GD.PushError($"Protokoll nicht gespeichert: {FileAccess.GetOpenError()}");
                return;
            }
        }

        // Nur die letzten Nächte aufheben. Die Namen beginnen mit dem Datum.
        foreach (var old in Files().SkipLast(Keep))
        {
            DirAccess.RemoveAbsolute($"{Folder}/{old}");
        }

        if (Session.Test is not null)
        {
            Pack();
        }
    }

    /// <summary>Alle Protokolle in eine Datei. Gibt ihren Pfad auf dem Rechner zurück, null ohne Protokolle.</summary>
    public static string? Pack()
    {
        var files = Files();
        const string target = "user://protokoll.zip";
        using var zip = new ZipPacker();
        if (files.Length == 0 || zip.Open(target) != Error.Ok)
        {
            return null;
        }

        foreach (var name in files)
        {
            zip.StartFile(name);
            zip.WriteFile(FileAccess.GetFileAsBytes($"{Folder}/{name}"));
            zip.CloseFile();
        }

        zip.Close();
        return ProjectSettings.GlobalizePath(target);
    }

    private static string[] Files() => DirAccess.DirExistsAbsolute(Folder)
        ? DirAccess.GetFilesAt(Folder).Where(f => f.EndsWith(".json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray() : [];
}
