using Godot;

namespace SleepingGiant;

/// <summary>Startet im Titelmenü, Prüfläufe direkt im Lauf oder in der Werkstatt.</summary>
public partial class Boot : Node
{
    public const string TitleScene = "res://scenes/Title.tscn";
    public const string RunScene = "res://scenes/Run.tscn";
    public const string FinaleScene = "res://scenes/Finale.tscn";
    public const string WorkshopScene = "res://scenes/Workshop.tscn";

    public const string CreditsScene = "res://scenes/Abspann.tscn";

    public const string ChallengeScene = "res://scenes/Herausforderungen.tscn";

    public override void _Ready()
    {
        Options.Setup();
        if (Atmosphere.Keys() is { } keys)
        {
            GetTree().Root.CallDeferred(Node.MethodName.AddChild, keys);
        }

        Testing.GameTests.Start(this);
        GetTree().CallDeferred(
            SceneTree.MethodName.ChangeSceneToFile,
            Session.Test is null or { StartsInTitle: true } ? TitleScene : Session.Test.StartsInChallenges ? ChallengeScene : Session.Test.StartsInFinale ? FinaleScene : Session.Test.StartsInCredits ? CreditsScene : Session.Test.StartsInWorkshop ? WorkshopScene : RunScene);
    }
}
