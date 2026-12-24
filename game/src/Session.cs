using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Godot;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;
using FileAccess = Godot.FileAccess;

namespace SleepingGiant;

/// <summary>Spieldaten und Profil, gemeinsam für Lauf und Werkstatt. In Prüfläufen wird nichts gespeichert.</summary>
public static class Session
{
    private const string SavePath = "user://profil.json";
    private const string OldPath = "user://profil-alt.json";

    public static TestRun? Test { get; } = TestRun.FromCommandLine();

    public static GameData Data { get; } = GameData.Load(ReadData, "brom");

    /// <summary>Prüfsumme der Spieldaten. Ein Protokoll lässt sich nur mit denselben Daten nachspielen.</summary>
    public static string DataHash { get; } = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(GameData.Files("brom").Select(ReadData)).Replace("\r", ""))))[..12];

    /// <summary>Ab dieser Unruhe beginnt die Schlafphase. Danach richten sich alle Zeichen, die man sieht und hört.</summary>
    public static float Threshold(string phase) => (float)Data.Giant.Phases.First(p => p.Key == phase).From;

    public static Workshop Workshop { get; } = new(Data);

    public static Profile Profile { get; private set; } = Test?.Profile(Data, Workshop) ?? LoadProfile();

    public static void Update(Profile profile)
    {
        Profile = profile;
        if (Test is not null)
        {
            return;
        }

        // Erst daneben schreiben, dann ersetzen: Ein Absturz mittendrin kostet so nie den alten Stand.
        using (var file = FileAccess.Open(SavePath + ".neu", FileAccess.ModeFlags.Write))
        {
            if (file is null || !file.StoreString(profile.Save()))
            {
                GD.PushError($"Spielstand nicht gespeichert: {FileAccess.GetOpenError()}");
                return;
            }
        }

        var error = DirAccess.RenameAbsolute(SavePath + ".neu", SavePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Spielstand nicht gespeichert: {error}");
        }
    }

    /// <summary>Beginnt von vorn. Der bisherige Stand bleibt als profil-alt.json liegen.</summary>
    public static void StartOver()
    {
        if (Test is null && FileAccess.FileExists(SavePath))
        {
            var error = DirAccess.CopyAbsolute(SavePath, OldPath);
            if (error != Error.Ok)
            {
                GD.PushError($"Alter Spielstand nicht aufgehoben: {error}");
            }
        }

        Update(Test?.Profile(Data, Workshop) ?? Workshop.NewProfile());
    }

    private static Profile LoadProfile()
    {
        if (!FileAccess.FileExists(SavePath))
        {
            return Workshop.NewProfile();
        }

        try
        {
            return Profile.Load(FileAccess.GetFileAsString(SavePath));
        }
        catch (InvalidDataException e)
        {
            // Den unlesbaren Stand aufheben statt überschreiben.
            var backup = $"user://profil-defekt-{(long)Time.GetUnixTimeFromSystem()}.json";
            DirAccess.RenameAbsolute(SavePath, backup);
            GD.PushError($"{e.Message} Aufgehoben als {backup}, es beginnt ein neues Spiel.");
            return Workshop.NewProfile();
        }
    }

    private static string ReadData(string file)
    {
        var path = $"res://data/{file}";
        return FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : throw new InvalidOperationException($"{path} fehlt.");
    }
}
