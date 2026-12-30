using Godot;

namespace SleepingGiant;

/// <summary>Ein Gast der Nacht: fliegt an, sitzt auf dem Riesen und fliegt wieder weg. Eule, Elster und Mücke bringen nur ihr Aussehen mit.</summary>
public partial class Visitor : Node3D
{
    private const float LeaveSeconds = 1.6f;

    private Vector3 _perch;
    private float _left = LeaveSeconds;

    public Visitor() => Visible = false;

    /// <summary>Er ist in der Luft und schlägt mit den Flügeln.</summary>
    public bool Flies { get; private set; }

    /// <summary>Wo man ihn anklicken kann, null, solange er nicht da oder schon auf dem Rückweg ist.</summary>
    public Vector3? Seat => Visible && _left >= LeaveSeconds ? GlobalPosition + Vector3.Up * 0.2f : null;

    /// <param name="perch">Sitzplatz, null wenn er nicht mehr da sein soll.</param>
    /// <param name="way">Wie weit es bis zur Landung noch ist, 1 bis 0.</param>
    public void Move(Vector3? perch, float way, float delta)
    {
        Flies = false;
        if (perch is { } seat)
        {
            _perch = seat;
            Visible = true;
            way = Mathf.Clamp(way, 0, 1);
            Position = seat + new Vector3(-2.6f * way, 2.4f * way * way, -0.5f * way);
            Flies = way > 0.02f;
            _left = LeaveSeconds;
        }
        else if (Visible)
        {
            // Weggeflogen: nach rechts oben aus dem Bild.
            _left = _left >= LeaveSeconds ? 0 : _left + delta;
            way = _left / LeaveSeconds;
            Position = _perch + new Vector3(5 * way * way, 4 * way, -0.5f * way);
            Flies = true;
            Visible = _left < LeaveSeconds;
        }
    }

    public static void Box(Node3D parent, string name, Color color, Vector3 size, Vector3 at) =>
        parent.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = Look.Material(name, color), Position = at });
}
