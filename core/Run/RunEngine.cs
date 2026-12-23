using GiantCore;
using GiantCore.Motion;
using GiantCore.Noise;
using GiantCore.Sleep;
using SleepingGiant.Core.Mining;
using SleepingGiant.Core.Tools;
using SleepingGiant.Core.Transport;

namespace SleepingGiant.Core.Run;

/// <summary>Rechnet einen Lauf in Schritten von 0,1 s. Reine Funktionen, der übergebene Zustand bleibt unverändert.</summary>
public sealed class RunEngine(GameData data, Loadout loadout)
{
    public GameData Data => data;

    public Loadout Loadout => loadout;

    public RunState Start(ulong seed, bool isFirstRun) => new(
        seed,
        isFirstRun,
        0,
        SleepState.Initial(data.Giant),
        [],
        Enumerable.Range(1, loadout.Carts)
            .Select(id => new Cart(id, null, CartPhase.Parked, null, 0, 0, 0, false)).ToArray(),
        new Dictionary<string, int>(),
        [],
        data.Giant.Zones.ToDictionary(z => z.Key, _ => 0.0),
        0,
        0,
        null,
        null);

    /// <summary>Wie viele Maschinen dieser Art noch gesetzt werden können.</summary>
    public int Remaining(RunState state, string machineKey) =>
        loadout.Machines.GetValueOrDefault(machineKey) - state.Machines.Count(m => m.Key == machineKey);

    /// <summary>Wie oft ein Werkzeug in diesem Lauf noch benutzt werden kann.</summary>
    public int UsesLeft(RunState state, string toolKey) => loadout.Tools.Contains(toolKey)
        ? data.Tools[toolKey].PerRun - state.ToolsUsed.GetValueOrDefault(toolKey) : 0;

    public RunStep Step(RunState state, IReadOnlyList<Command> commands)
    {
        if (state.Result is not null)
        {
            return new RunStep(state, []);
        }

        var work = new Work(this, state);
        foreach (var command in commands)
        {
            work.Apply(command);
        }

        work.Mine();
        work.DriveCarts();
        work.AdvanceGiant();
        work.CheckEnd();
        return work.Finish();
    }

    /// <summary>Veränderliche Kopie für genau einen Schritt.</summary>
    private sealed class Work(RunEngine engine, RunState state)
    {
        private readonly GameData _data = engine.Data;
        private readonly long _tick = state.Tick;
        private readonly List<RunEvent> _events = [];
        private readonly List<Machine> _machines = [.. state.Machines];
        private readonly Cart[] _carts = [.. state.Carts];
        private readonly Dictionary<string, int> _toolsUsed = new(state.ToolsUsed);
        private readonly List<ToolEffect> _effects = [.. state.Effects];
        private readonly Dictionary<string, double> _unsecured = new(state.Unsecured);
        private readonly List<NoiseSource> _noise = [];
        private SleepState _giant = state.Giant;
        private double _secured = state.Secured;
        private double _dropped = state.Dropped;
        private Evacuation? _evacuation = state.Evacuation;
        private RunResult? _result;
        private string? _digZone;

        public void Apply(Command command)
        {
            var ok = command switch
            {
                PlaceMachine c => Place(c),
                SetDrill c => Switch(c),
                Dig c => StartDigging(c),
                SendCart c => Send(c),
                UseTool c => Use(c),
                Retreat => TryRetreat(),
                _ => false,
            };
            if (!ok)
            {
                _events.Add(new CommandRejected(_tick, command));
            }
        }

        private bool Place(PlaceMachine c)
        {
            if (_evacuation is not null || !_unsecured.ContainsKey(c.ZoneKey)
                || engine.Remaining(state with { Machines = _machines }, c.MachineKey) <= 0)
            {
                return false;
            }

            var machine = new Machine(_machines.Count + 1, c.MachineKey, c.ZoneKey, true);
            _machines.Add(machine);
            _events.Add(new MachinePlaced(_tick, machine));
            return true;
        }

        private bool Switch(SetDrill c)
        {
            var index = _machines.FindIndex(m => m.Id == c.MachineId);
            if (index < 0 || !_data.Machines[_machines[index].Key].Switchable)
            {
                return false;
            }

            _machines[index] = _machines[index] with { On = c.On };
            return true;
        }

        private bool StartDigging(Dig c)
        {
            if (_evacuation is not null || !_unsecured.ContainsKey(c.ZoneKey))
            {
                return false;
            }

            _digZone = c.ZoneKey;
            return true;
        }

        private bool Send(SendCart c)
        {
            var index = Array.FindIndex(_carts, x => x.Id == c.CartId);
            if (index < 0 || !_unsecured.ContainsKey(c.ZoneKey))
            {
                return false;
            }

            var cart = _carts[index] with { ZoneKey = c.ZoneKey, Sent = true };
            // Wer schon zurückfährt, bringt erst seine Ladung ins Lager.
            if (cart.Phase != CartPhase.Returning && _evacuation is not null)
            {
                cart = cart with
                {
                    Phase = CartPhase.Reacting,
                    RouteZone = null,
                    StartTick = _tick,
                    DueTick = _tick + SimTime.ToTicks(_data.Balance.RecallSeconds),
                };
            }

            _carts[index] = cart;
            return true;
        }

        private bool Use(UseTool c)
        {
            if (_evacuation is not null || engine.UsesLeft(state with { ToolsUsed = _toolsUsed }, c.ToolKey) <= 0)
            {
                return false;
            }

            var tool = _data.Tools[c.ToolKey];
            var ticks = tool.Seconds > 0 ? SimTime.ToTicks(tool.Seconds) : 1;
            _toolsUsed[c.ToolKey] = _toolsUsed.GetValueOrDefault(c.ToolKey) + 1;
            _effects.Add(new ToolEffect(c.ToolKey, tool.Unrest / ticks, ticks));
            _events.Add(new ToolUsed(_tick, c.ToolKey));
            return true;
        }

        private bool TryRetreat()
        {
            if (_evacuation is not null)
            {
                return false;
            }

            StartEvacuation(EndReason.Retreat, _tick + SimTime.ToTicks(_data.Giant.Wake.StandUpSeconds));
            return true;
        }

        public void Mine()
        {
            if (_evacuation is not null)
            {
                return;
            }

            var factor = _data.PhaseYield[_giant.PhaseKey] * SimTime.StepSeconds;
            foreach (var machine in _machines.Where(m => m.On))
            {
                var def = _data.Machines[machine.Key];
                Work(machine.ZoneKey, def.Yield, def.Noise);
            }

            if (_digZone is not null)
            {
                Work(_digZone, _data.Balance.HandYield, _data.Machines["hacke"].Noise);
            }

            void Work(string zone, double yield, double noise)
            {
                _unsecured[zone] += yield * factor;
                _noise.Add(new NoiseSource(zone, noise));
            }
        }

        public void DriveCarts()
        {
            for (var i = 0; i < _carts.Length; i++)
            {
                _carts[i] = Drive(_carts[i]);
                if (_carts[i] is { IsDriving: true, RouteZone: { } zone })
                {
                    _noise.Add(new NoiseSource(zone, _data.Cart.Noise));
                }
            }
        }

        private Cart Drive(Cart cart)
        {
            if (cart.Phase == CartPhase.Outbound && _tick >= cart.DueTick)
            {
                var zone = cart.RouteZone!;
                var load = Math.Min(_data.Cart.Capacity, _unsecured[zone]);
                _unsecured[zone] -= load;
                _events.Add(new CartLoaded(_tick, cart.Id, load));
                return Leg(cart with { Load = load }, CartPhase.Returning, zone);
            }

            if (cart.Phase == CartPhase.Returning && _tick >= cart.DueTick)
            {
                if (cart.Load > 0)
                {
                    _secured += cart.Load;
                    _events.Add(new GoldSecured(_tick, cart.Id, cart.Load));
                }

                cart = cart with { Phase = CartPhase.Parked, RouteZone = null, Load = 0 };
            }

            var ready = cart.Phase == CartPhase.Parked || (cart.Phase == CartPhase.Reacting && _tick >= cart.DueTick);
            if (!ready || cart.ZoneKey is not { } target)
            {
                return cart;
            }

            // Von selbst fährt ein Wagen nur für eine volle Ladung, in der Evakuierung für jede.
            var worthIt = _unsecured[target] >= _data.Cart.Capacity || (_evacuation is not null && _unsecured[target] > 0);
            return cart.Sent || worthIt
                ? Leg(cart with { Sent = false }, CartPhase.Outbound, target)
                : cart with { Phase = CartPhase.Parked };
        }

        private Cart Leg(Cart cart, CartPhase phase, string zone) => cart with
        {
            Phase = phase,
            RouteZone = zone,
            StartTick = _tick,
            DueTick = _tick + SimTime.ToTicks(_data.CartSeconds[zone] / 2),
        };

        public void AdvanceGiant()
        {
            var offset = state.IsFirstRun ? _data.Balance.FirstRun.RestOffsetAt(_tick) : 0;
            var input = new GiantInput(ZoneAmplifier.Total(_data.Giant, _noise), offset, _effects.Sum(e => e.PerTick));
            var running = _effects.Where(e => e.TicksLeft > 1).Select(e => e with { TicksLeft = e.TicksLeft - 1 }).ToArray();
            _effects.Clear();
            _effects.AddRange(running);
            var step = GiantCore.Giant.Advance(_giant, _data.Giant, input, state.Seed, _tick);
            _giant = step.State;
            foreach (var e in step.Events)
            {
                _events.Add(new GiantDid(_tick, e));
                if (e is Twitch twitch && _unsecured[twitch.ZoneKey] > 0)
                {
                    var amount = _unsecured[twitch.ZoneKey] * _data.Balance.TwitchLoss;
                    _unsecured[twitch.ZoneKey] -= amount;
                    _dropped += amount;
                    _events.Add(new GoldDropped(_tick, twitch.ZoneKey, amount));
                }
                else if (e is WakeStarted wake && _evacuation is null)
                {
                    StartEvacuation(EndReason.Woke, wake.StandUpTick);
                }
            }
        }

        public void CheckEnd()
        {
            var seconds = SimTime.ToSeconds(_tick);
            if (_evacuation is null && seconds >= _data.Balance.RunSeconds)
            {
                StartEvacuation(EndReason.Morning, _tick + SimTime.ToTicks(_data.Giant.Wake.StandUpSeconds));
            }
            else if (_evacuation is { } evacuation && _tick >= evacuation.EndTick)
            {
                var left = _unsecured.Values.Sum() + _carts.Sum(c => c.Load);
                _result = new RunResult(evacuation.Reason, seconds, _secured, _dropped + left);
                _events.Add(new RunEnded(_tick, _result));
            }
        }

        private void StartEvacuation(EndReason reason, long endTick)
        {
            _evacuation = new Evacuation(reason, endTick);
            _events.Add(new EvacuationStarted(_tick, reason, endTick));
        }

        public RunStep Finish() => new(
            state with
            {
                Tick = _tick + 1,
                Giant = _giant,
                Machines = _machines,
                Carts = _carts,
                ToolsUsed = _toolsUsed,
                Effects = _effects,
                Unsecured = _unsecured,
                Secured = _secured,
                Dropped = _dropped,
                Evacuation = _evacuation,
                Result = _result,
            },
            _events);
    }
}
