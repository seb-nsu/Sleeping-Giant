using Godot;

namespace SleepingGiant;

/// <summary>Der Weg der Nacht: Der Mond zieht zum Sonnenaufgang, daneben steht, wie lange es noch dauert.</summary>
public partial class NightTrack : Control
{
    public const float Length = 590;
    private const float Sky = 400;

    private readonly TextureRect _moon = Style.Icon("mond", 26);
    private readonly Label _text = Style.Title("", 22, Style.Paper);

    public override void _Ready()
    {
        (MouseFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, new Vector2(Length, 34));
        var frame = new Panel { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(4, 2), Size = new Vector2(Sky + 12, 30) };
        frame.AddThemeStyleboxOverride("panel", Style.Frame("rinne", 6, 6));
        AddChild(frame);
        AddChild(new TextureRect { Texture = Style.Picture("nacht"), Position = new Vector2(10, 8), MouseFilter = MouseFilterEnum.Ignore });
        var sun = Style.Icon("sonne", 36);
        AddChild(sun);
        sun.Position = new Vector2(Sky - 14, -4);
        AddChild(_moon);
        AddChild(_text);
        (_text.Position, _text.Size, _text.HorizontalAlignment) = (new Vector2(Sky + 30, 2), new Vector2(Length - Sky - 30, 30), HorizontalAlignment.Left);
    }

    /// <param name="passed">Anteil der Nacht, der vorbei ist.</param>
    public void Set(float passed, string text)
    {
        _moon.Position = new Vector2(4 + passed * (Sky - 30), 4);
        _text.Text = text;
    }
}
