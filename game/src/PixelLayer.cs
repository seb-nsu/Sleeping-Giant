using Godot;

namespace SleepingGiant;

/// <summary>
/// Ebene mit groben Bildpunkten. Solange sie zu sehen ist, rechnet Godot die 3D-Szene gleich in dieser groben Auflösung: Der Shader
/// canvas_fx_ps1 nimmt aus jedem Block ohnehin nur einen Bildpunkt. Oberfläche und Schrift bleiben in voller Auflösung.
/// </summary>
public partial class PixelLayer : CanvasLayer
{
    // Wie target_height im Shader.
    private const float TargetHeight = 480;

    public override void _EnterTree()
    {
        GetTree().Root.SizeChanged += Fit;
        VisibilityChanged += Fit;
        Fit();
    }

    public override void _ExitTree()
    {
        GetTree().Root.SizeChanged -= Fit;
        VisibilityChanged -= Fit;
        GetTree().Root.Scaling3DScale = 1;
    }

    /// <summary>Stellt die Auflösung der 3D-Szene passend zu Fenster und Sichtbarkeit ein.</summary>
    public void Fit()
    {
        var root = GetTree().Root;
        root.Scaling3DMode = Viewport.Scaling3DModeEnum.Nearest;
        root.Scaling3DScale = Visible ? 1f / BlockSize(root.Size.Y) : 1;
    }

    /// <summary>Kantenlänge eines groben Bildpunkts. Muss zur Rechnung im Shader passen, auch beim Runden.</summary>
    public static int BlockSize(int height) => Mathf.Max(1, (int)System.MathF.Round(height / TargetHeight, System.MidpointRounding.ToEven));
}
