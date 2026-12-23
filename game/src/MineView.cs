using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SleepingGiant.Core.Run;
using SleepingGiant.Core.Transport;

namespace SleepingGiant;

/// <summary>Maschinen, Wagen, Goldhaufen und Lager. Liest nur den Zustand und rechnet keine Regeln.</summary>
public partial class MineView : Node3D
{
    /// <summary>Verkleinert alles außer Brom. Je kleiner, desto riesiger wirkt er.</summary>
    private const float Small = 0.42f;

    private static readonly Vector3 Storage = new(-2.9f, 0, 3.9f);

    // Plätze je Zone: x und z auf dem Körper. Die Höhe kommt aus dem Modell.
    private static readonly Dictionary<string, (Vector2 Pile, Vector2[] Slots)> Layout = new()
    {
        ["brustkorb"] = (new(1.0f, 1.45f),
        [
            new(0.4f, 0.9f), new(1.1f, 0.8f), new(1.8f, 0.9f), new(-0.3f, 0.9f), new(0.75f, 0.3f), new(1.45f, 0.3f), new(0.05f, 0.4f),
            new(2.1f, 0.4f), new(-0.6f, 0.4f), new(1.1f, -0.2f), new(0.4f, -0.2f), new(1.8f, -0.2f),
        ]),
        ["schulter"] = (new(3.35f, 1.65f),
        [
            new(3.1f, 1.2f), new(3.6f, 1.2f), new(3.35f, 0.8f), new(3.9f, 0.9f), new(2.85f, 0.9f), new(3.7f, 0.5f),
        ]),
    };

    private readonly Dictionary<string, (Vector3 Pile, Vector3[] Slots)> _places = [];
    private readonly Dictionary<string, Node3D> _piles = [];
    private readonly Dictionary<int, Node3D> _machines = [];
    private readonly Dictionary<int, Node3D> _carts = [];
    private GiantView _giant = null!;
    private float _time;

    public void Setup(GiantView giant, RunState state)
    {
        _giant = giant;
        var storage = Load("lager");
        storage.Position = Storage;
        foreach (var zone in state.Unsecured.Keys)
        {
            Vector3 Stand(Vector2 p) => new(p.X, giant.HeightAt(zone, p.X, p.Y) - 0.01f, p.Y);
            _places[zone] = (Stand(Layout[zone].Pile), Layout[zone].Slots.Select(Stand).ToArray());
            _piles[zone] = Load("haufen");
        }

        foreach (var cart in state.Carts)
        {
            _carts[cart.Id] = Load("wagen");
        }
    }

    public Vector3 ZoneCenter(string zone) => _giant.Follow(zone, _places[zone].Slots[zone == "schulter" ? 2 : 1]);

    public Vector3 MachinePosition(int id) => _machines[id].GlobalPosition + Vector3.Up * 0.35f * Small;

    public Vector3 CartPosition(int id) => _carts[id].GlobalPosition + Vector3.Up * 0.25f * Small;

    public void Show(RunState state, float tickFraction, float delta)
    {
        _time += delta;
        var used = new Dictionary<string, int>();
        foreach (var machine in state.Machines)
        {
            if (!_machines.TryGetValue(machine.Id, out var node))
            {
                node = _machines[machine.Id] = Load(machine.Key);
            }

            var slots = _places[machine.ZoneKey].Slots;
            var index = used[machine.ZoneKey] = used.GetValueOrDefault(machine.ZoneKey, -1) + 1;
            node.Position = _giant.Follow(machine.ZoneKey, slots[index % slots.Length]);
            var working = machine.On && state.Evacuation is null;
            if (machine.Key == "bohrer")
            {
                var bit = (Node3D)node.FindChild("Spitze", true, false);
                if (working)
                {
                    bit.RotateY(delta * 14);
                    node.Position += Vector3.Up * Mathf.Sin(_time * 40) * 0.006f;
                }

                // Ausgeschaltete Bohrer ziehen die Spitze ein und kippen, damit man den Zustand von weitem sieht.
                node.Rotation = new Vector3(0, 0, machine.On ? 0 : 0.35f);
            }
            else if (working)
            {
                var pick = (Node3D)node.FindChild("Pickel", true, false);
                pick.Rotation = new Vector3(0, 0, -0.55f + 0.75f * Mathf.Sin(_time * 6 + machine.Id));
            }
        }

        foreach (var (zone, pile) in _piles)
        {
            // Größe zeigt die Menge, eine Zahl gibt es mit Absicht nicht. Rauminhalt wächst mit dem Gold.
            var size = Mathf.Pow((float)state.Unsecured[zone] / 25, 1 / 3f);
            pile.Visible = size > 0.15f;
            pile.Scale = Vector3.One * Small * Mathf.Clamp(size, 0.15f, 3.2f);
            pile.Position = _giant.Follow(zone, _places[zone].Pile);
        }

        foreach (var cart in state.Carts)
        {
            var node = _carts[cart.Id];
            var parked = Storage + new Vector3(0.62f + 0.34f * ((cart.Id - 1) % 6), 0, 0.15f + 0.3f * ((cart.Id - 1) / 6));
            node.Position = Travel(cart, state.Tick - 1 + tickFraction, parked);
            ((Node3D)node.FindChild("Ladung", true, false)).Visible = cart.Load > 0;
        }
    }

    private Vector3 Travel(Cart cart, float now, Vector3 parked)
    {
        if (!cart.IsDriving)
        {
            return parked;
        }

        var top = _giant.Follow(cart.RouteZone!, _places[cart.RouteZone!].Pile) + new Vector3(0, 0, 0.18f);
        Vector3[] path = [parked, new(top.X - 0.4f, 0, 3.4f), new(top.X, 0.4f, 2.9f), top];
        var way = Mathf.Clamp((now - cart.StartTick) / (cart.DueTick - cart.StartTick), 0, 1);
        if (cart.Phase == CartPhase.Returning)
        {
            way = 1 - way;
        }

        var lengths = Enumerable.Range(0, path.Length - 1).Select(i => path[i].DistanceTo(path[i + 1])).ToArray();
        var left = way * lengths.Sum();
        for (var i = 0; i < lengths.Length; i++)
        {
            if (left <= lengths[i])
            {
                return path[i].Lerp(path[i + 1], left / lengths[i]);
            }

            left -= lengths[i];
        }

        return top;
    }

    private Node3D Load(string model)
    {
        var node = GD.Load<PackedScene>($"res://assets/modelle/{model}.glb").Instantiate<Node3D>();
        node.Scale = Vector3.One * Small;
        AddChild(node);
        return node;
    }
}
