using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using SleepingGiant.Core;
using SleepingGiant.Core.Meta;
using FileAccess = Godot.FileAccess;

namespace SleepingGiant;

/// <summary>Spieldaten und Profil, gemeinsam für Lauf und Werkstatt. In Prüfläufen wird nichts gespeichert.</summary>
public static class Session
{
    private const string DemoPath = "user://profil.json", BoardFile = "user://bestenliste.json";

    /// <summary>Fertiges Spiel statt Demo. Der Export der Demo lässt voll.json weg, --demo tut im Editor so, als fehlte sie.</summary>
    public static bool Full { get; } = FileAccess.FileExists($"res://data/{GameData.FullData}") && !OS.GetCmdlineUserArgs().Contains("--demo");

    /// <summary>
    /// Nur zum Ausprobieren, gestartet über tools/testspiel.cmd (--testspiel): alle Riesen, das Horn und die Herausforderungen sind offen.
    /// Eigene Dateien, der echte Spielstand und seine Bestenliste werden weder gelesen noch geschrieben.
    /// </summary>
    public static bool Playground { get; } = Full && OS.GetCmdlineUserArgs().Contains("--testspiel");

    private static readonly string BoardPath = Playground ? "user://testspiel-bestenliste.json" : BoardFile;
    private static readonly string SavePath = Playground ? "user://testspiel.json" : Full ? "user://profil-voll.json" : DemoPath;
    private static readonly string OldPath = Playground ? "user://testspiel-alt.json" : Full ? "user://profil-voll-alt.json" : "user://profil-alt.json";

    public static TestRun? Test { get; } = TestRun.FromCommandLine();

    /// <summary>Spieldaten je Riese.</summary>
    public static IReadOnlyDictionary<string, GameData> All { get; } = GameData.LoadAll(ReadData, Full);

    /// <summary>Spieldaten von Brom. Preise und Angebote gelten für alle Riesen.</summary>
    public static GameData Data { get; } = All[GameData.FirstGiant];

    /// <summary>Auf diesem Riesen spielt die nächste Nacht.</summary>
    public static string Giant => Workshop.Tonight(Profile).Giant.Key;

    /// <summary>Textschlüssel für den Riesen dieser Nacht. Ilse ist eine Sie, dafür haben manche Texte eine eigene Fassung mit _ILSE am Ende.</summary>
    public static string Words(string key) =>
        Giant != GameData.FirstGiant && $"{key}_{Giant.ToUpperInvariant()}" is var own && TranslationServer.Translate(own).ToString() != own ? own : key;

    /// <inheritdoc cref="GameData.Hash"/>
    public static string DataHash { get; } = GameData.Hash(ReadData, Full);

    /// <summary>Ab dieser Unruhe beginnt die Schlafphase. Danach richten sich alle Zeichen, die man sieht und hört.</summary>
    public static float Threshold(string phase) => (float)Workshop.Tonight(Profile).Giant.Phases.First(p => p.Key == phase).From;

    public static Workshop Workshop { get; } = new(Data, All);

    private static Profile _own = Playground && Test is not null ? NewGame() : Test?.Profile(Data, Workshop) ?? LoadProfile();

    // Während einer Herausforderung spielt man mit geliehener Ausrüstung, der eigene Stand bleibt unberührt.
    private static Profile? _lent;

    private static readonly Dictionary<string, Layout> Layouts = [];

    public static Profile Profile => _lent ?? _own;

    /// <summary>Die Herausforderung, die gerade läuft.</summary>
    public static Challenge? Challenge { get; private set; }

    public static Leaderboard Board { get; private set; } = Test is null ? LoadBoard() : Leaderboard.Empty;

    /// <summary>Nacht des Tages, für alle am selben Tag dieselbe. Prüfläufe nehmen immer denselben Tag.</summary>
    public static Challenge Daily => DailyKit.For(All, Test is null ? Time.GetDateStringFromSystem() : "2026-12-24");

    /// <summary>Alle Erfolge dieser Fassung, die schon geschafft sind.</summary>
    public static IReadOnlyList<string> Earned() => [.. Achievement.All.Where(a => (Full || !a.Full) && a.Earned(_own, Board)).Select(a => a.Key)];

    /// <summary>Der eigene Stand, auch während einer Herausforderung.</summary>
    public static Profile Own => _own;

    /// <summary>Herausforderungen gibt es nach dem Abspann. Wer schon Einträge hat, behält sie auch in einem neuen Spiel.</summary>
    public static bool ChallengesOpen => Data.Balance.Challenges.Count > 0 && (_own.Won || Board.Scores.Count > 0);

    public static void Update(Profile profile)
    {
        if (_lent is not null)
        {
            _lent = profile;
            return;
        }

        _own = profile;
        if (Test is null)
        {
            Store(SavePath, profile.Save(), "Spielstand");
        }
    }

    /// <summary>Leiht die Ausrüstung der Herausforderung aus. Die Aufstellung des letzten Versuchs lässt sich wiederholen.</summary>
    public static void Begin(Challenge challenge) =>
        (Challenge, _lent) = (challenge, challenge.Profile(Data) with { Hints = [.. _own.Hints, "erwacht"], LastNight = Layouts.GetValueOrDefault(challenge.Key) });

    public static void EndChallenge() => (Challenge, _lent) = (null, null);

    /// <summary>Trägt die Nacht in die Bestenliste ein.</summary>
    /// <returns>Platz ab 1, null wenn sie nicht zählt oder nicht gereicht hat.</returns>
    public static int? Enter(Core.Run.RunResult result, Layout? layout)
    {
        var challenge = Challenge ?? throw new InvalidOperationException("Es läuft keine Herausforderung.");
        if (layout is not null)
        {
            Layouts[challenge.Key] = layout;
        }

        if (challenge.Score(result) is not { } score)
        {
            return null;
        }

        (Board, var place) = Board.Enter(challenge, new Score(score, Time.GetDateStringFromSystem()));
        if (place is not null && Test is null)
        {
            Store(BoardPath, Board.Save(), "Bestenliste");
        }

        return place;
    }

    /// <summary>Erst daneben schreiben, dann ersetzen: Ein Absturz mittendrin kostet so nie den alten Stand.</summary>
    private static void Store(string path, string text, string what)
    {
        using (var file = FileAccess.Open(path + ".neu", FileAccess.ModeFlags.Write))
        {
            if (file is null || !file.StoreString(text))
            {
                GD.PushError($"{what} nicht gespeichert: {FileAccess.GetOpenError()}");
                return;
            }
        }

        var error = DirAccess.RenameAbsolute(path + ".neu", path);
        if (error != Error.Ok)
        {
            GD.PushError($"{what} nicht gespeichert: {error}");
        }
    }

    private static Leaderboard LoadBoard()
    {
        if (!Full || !FileAccess.FileExists(BoardPath))
        {
            return Leaderboard.Empty;
        }

        try
        {
            return Leaderboard.Load(FileAccess.GetFileAsString(BoardPath));
        }
        catch (InvalidDataException e)
        {
            var backup = $"user://bestenliste-defekt-{(long)Time.GetUnixTimeFromSystem()}.json";
            DirAccess.RenameAbsolute(BoardPath, backup);
            GD.PushError($"{e.Message} Aufgehoben als {backup}, die Liste beginnt leer.");
            return Leaderboard.Empty;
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

        Update(Playground ? NewGame() : Test?.Profile(Data, Workshop) ?? NewGame());
    }

    /// <summary>Neuer Spielstand. Im Testspiel ist genug da, um jede Nacht und das Finale sofort zu spielen; der Rest lässt sich kaufen.</summary>
    private static Profile NewGame() => !Playground ? Workshop.NewProfile() : Workshop.NewProfile() with
    {
        Gold = 1_000_000, Hearts = 50, Runs = 5, Carts = 8, Horn = true, Won = true,
        Machines = new Dictionary<string, int> { ["hacke"] = 4, ["bohrer"] = 4, ["daempfer"] = 2, ["seilbahn"] = 1 },
        Tools = [.. Data.Tools.Keys], Upgrades = ["handschuhe", "grosse_wagen"], Zones = [.. Data.Balance.ZoneOffers.Select(z => z.Key)], Giants = [.. Data.Balance.Giants.Select(g => g.Key)],
    };

    private static Profile LoadProfile()
    {
        if (!FileAccess.FileExists(SavePath))
        {
            return Full && !Playground ? FromDemo() : NewGame();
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
            return NewGame();
        }
    }

    /// <summary>Wer die Demo gespielt hat, macht im fertigen Spiel dort weiter. Das Seil muss er neu kaufen, es ist hier teurer.</summary>
    private static Profile FromDemo()
    {
        try
        {
            return FileAccess.FileExists(DemoPath) ? Profile.Load(FileAccess.GetFileAsString(DemoPath)) with { Climbed = false } : Workshop.NewProfile();
        }
        catch (InvalidDataException)
        {
            return Workshop.NewProfile(); // Um den kaputten Stand kümmert sich die Demo.
        }
    }

    private static string ReadData(string file)
    {
        var path = $"res://data/{file}";
        return FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : throw new InvalidOperationException($"{path} fehlt.");
    }
}
