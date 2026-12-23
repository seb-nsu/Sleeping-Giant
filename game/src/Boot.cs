using Godot;

namespace SleepingGiant;

/// <summary>Startet das erste Spiel direkt im Lauf, danach in der Werkstatt.</summary>
public partial class Boot : Node
{
    public const string RunScene = "res://scenes/Run.tscn";
    public const string WorkshopScene = "res://scenes/Workshop.tscn";

    public override void _Ready()
    {
        Options.Setup();
        GetTree().CallDeferred(
            SceneTree.MethodName.ChangeSceneToFile,
            Session.Test?.StartsInWorkshop ?? Session.Profile.Runs > 0 ? WorkshopScene : RunScene);
    }
}
