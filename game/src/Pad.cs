using System;
using Godot;

namespace SleepingGiant;

/// <summary>Merkt sich, ob zuletzt ein Gamepad benutzt wurde. Danach richten sich Beschriftung und Zeiger.</summary>
public static class Pad
{
    private const float DeadZone = 0.2f;

    private static int _device;

    private static int _trigger;

    public static bool Active { get; private set; }

    public static void Observe(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventJoypadButton:
            case InputEventJoypadMotion motion when Math.Abs(motion.AxisValue) > 0.4f:
                (Active, _device) = (true, @event.Device);
                break;
            case InputEventMouseButton or InputEventKey:
            case InputEventMouseMotion moved when moved.Relative.Length() > 1:
                Active = false;
                break;
        }

        Input.MouseMode = Active ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
    }

    /// <summary>Linker Stick mit runder Totzone. Kleine Ausschläge bleiben fein, damit man genau zielen kann.</summary>
    public static Vector2 Stick() => Read(JoyAxis.LeftX, JoyAxis.LeftY);

    /// <summary>Rechter Stick: seitwärts fahren, hoch und runter zoomen.</summary>
    public static Vector2 View() => Read(JoyAxis.RightX, JoyAxis.RightY);

    private static Vector2 Read(JoyAxis x, JoyAxis y)
    {
        if (!Active)
        {
            return Vector2.Zero;
        }

        var raw = new Vector2(Input.GetJoyAxis(_device, x), Input.GetJoyAxis(_device, y));
        var force = Mathf.Clamp((raw.Length() - DeadZone) / (1 - DeadZone), 0, 1);
        return raw.Normalized() * force * force;
    }

    /// <summary>Ein Trigger wurde eben durchgedrückt: 1 rechts, -1 links, sonst 0. Danach muss er erst wieder los.</summary>
    public static int Triggered(InputEventJoypadMotion motion)
    {
        var side = motion.Axis switch { JoyAxis.TriggerRight => 1, JoyAxis.TriggerLeft => -1, _ => 0 };
        if (side != 0 && motion.AxisValue > 0.6f && _trigger != side)
        {
            return _trigger = side;
        }

        if (side == _trigger && motion.AxisValue < 0.3f)
        {
            _trigger = 0;
        }

        return 0;
    }

    /// <summary>Der Knopf dieser Aktion ist gedrückt.</summary>
    public static bool Holds(string action) => Keys.PadOf(action) is { } button && Holds(button);

    public static bool Holds(JoyButton button) => Active && Input.IsJoyButtonPressed(_device, button);
}
