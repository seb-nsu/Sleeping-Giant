using GiantCore;
using GiantCore.Motion;
using GiantCore.Noise;
using GiantCore.Random;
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
        0,
        [],
        0,
        Enumerable.Range(1, loadout.Carts)
            .Select(id => new Cart(id, null, CartPhase.Parked, null, 0, 0, 0, 0, false)).ToArray(),
        new Dictionary<string, int>(),
        [],
        data.Giant.Zones.ToDictionary(z => z.Key, _ => 0.0),
        data.Giant.Zones.ToDictionary(z => z.Key, _ => 0.0),
        0,
        0,
        0,
        data.Giant.Zones.ToDictionary(z => z.Key, _ => 0),
        0,
        0,
        data.Giant.Zones.ToDictionary(z => z.Key, _ => 0.0),
        null,
        Hidden(false),
        null,
        null,
        0,
        null,
        null,
        null);

    /// <summary>Ob das Horn ihn jetzt wecken kann.</summary>
    public bool CanBlow(RunState state) => loadout.Horn && data.Balance.Horn?.Giant == data.Giant.Key && state.Evacuation is null;

    private string[] Hidden(bool turned) => [.. data.Giant.Zones.Where(z => z.IsHidden(turned)).Select(z => z.Key)];

    /// <summary>Wie viele Maschinen dieser Art noch gesetzt werden können.</summary>
    public int Remaining(RunState state, string machineKey) =>
        loadout.Machines.GetValueOrDefault(machineKey) - state.Machines.Count(m => m.Key == machineKey);

    /// <summary>Wie oft ein Werkzeug in diesem Lauf noch benutzt werden kann.</summary>
    public int UsesLeft(RunState state, string toolKey) => loadout.Tools.Contains(toolKey) && !(data.Tools[toolKey].Turns && data.Giant.TurnOver is null)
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

        work.AdvanceNight();
        work.Mine();
        work.DriveCarts();
        work.Haul();
        work.Gather();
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
        private readonly List<Vein> _veins = [.. state.Veins.Where(v => v.EndTick > state.Tick)];
        private readonly Cart[] _carts = [.. state.Carts];
        private readonly Dictionary<string, int> _toolsUsed = new(state.ToolsUsed);
        private readonly List<ToolEffect> _effects = [.. state.Effects];
        private readonly Dictionary<string, double> _unsecured = new(state.Unsecured);
        private readonly Dictionary<string, double> _crystals = new(state.Crystals);
        private readonly Dictionary<string, int> _hearts = new(state.Hearts);
        private readonly Dictionary<string, double> _fallen = new(state.Fallen);
        private readonly List<NoiseSource> _noise = [];
        private int _machinesPlaced = state.MachinesPlaced;
        private int _veinsRevealed = state.VeinsRevealed;
        private SleepState _giant = state.Giant;
        private double _secured = state.Secured;
        private double _securedCrystals = state.SecuredCrystals;
        private double _dropped = state.Dropped;
        private double _heartSeconds = state.HeartSeconds;
        private int _securedHearts = state.SecuredHearts;
        private Owl? _owl = state.Owl;
        private FallingStar? _star = state.Star;
        private Magpie? _magpie = state.Magpie;
        private Midge? _midge = state.Midge;
        private Storm? _storm = state.Storm;
        private long _dawnDelay = state.DawnDelay;
        private Evacuation? _evacuation = state.Evacuation;
        private Chamber? _chamber = state.Chamber;
        private RunResult? _result;
        private string? _digZone;

        private bool IsOpen(string zone) => _chamber is not null ? zone == Chamber.Zone : _unsecured.ContainsKey(zone) && !_data.Giant.Zones.Any(z => z.Key == zone && z.IsHidden(_giant.Turn.Turned));

        public void Apply(Command command)
        {
            var ok = command switch
            {
                PlaceMachine c => Place(c),
                TakeMachine c => Take(c),
                SetDrill c => Switch(c),
                Dig c => StartDigging(c),
                SendCart c => Send(c),
                UseTool c => Use(c),
                ShooOwl => TryShoo(),
                ShooMagpie => LeaveMagpie(true),
                ShooMidge => LeaveMidge(false),
                Retreat => TryRetreat(),
                BlowHorn => Blow(),
                _ => false,
            };
            if (!ok)
            {
                _events.Add(new CommandRejected(_tick, command));
            }
        }

        private bool Place(PlaceMachine c)
        {
            if (_evacuation is not null || !IsOpen(c.ZoneKey)
                || engine.Remaining(state with { Machines = _machines }, c.MachineKey) <= 0
                || (_data.Machines[c.MachineKey].OnePerZone && _machines.Any(m => m.ZoneKey == c.ZoneKey && m.Key == c.MachineKey && m.On)))
            {
                return false;
            }

            // Der Keil gehört in die offene Hand.
            if (_data.Machines[c.MachineKey].Wedge && (c.ZoneKey != _data.Giant.HandClose?.ZoneKey || IsClosed(c.ZoneKey)))
            {
                return false;
            }

            var machine = new Machine(++_machinesPlaced, c.MachineKey, c.ZoneKey, true);
            _machines.Add(machine);
            _events.Add(new MachinePlaced(_tick, machine));
            return true;
        }

        private bool Take(TakeMachine c)
        {
            if (_evacuation is not null || _machines.Find(m => m.Id == c.MachineId) is not { } machine || IsClosed(machine.ZoneKey)
                || (_data.Machines[machine.Key].Wedge && !machine.On))
            {
                return false;
            }

            _machines.Remove(machine);
            _events.Add(new MachineTaken(_tick, machine));
            return true;
        }

        private bool IsClosed(string zone) => _giant.Hand.ClosedZone == zone && !_machines.Any(m => m.On && m.ZoneKey == zone && _data.Machines[m.Key].Wedge);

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
            if ((_evacuation is not null && _chamber is not { LeaveTick: null }) || !IsOpen(c.ZoneKey))
            {
                return false;
            }

            _digZone = c.ZoneKey;
            return true;
        }

        private bool Send(SendCart c)
        {
            var index = Array.FindIndex(_carts, x => x.Id == c.CartId);
            if (index < 0 || !IsOpen(c.ZoneKey))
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
            if (tool.TwitchSeconds > 0)
            {
                if (c.ZoneKey is not { } tickled || !IsOpen(tickled))
                {
                    return false;
                }

                Tickle(tickled, tool.TwitchSeconds);
            }

            if (tool.Turns)
            {
                if (_giant.Turn.Forced)
                {
                    return false;
                }

                _giant = _giant with { Turn = _giant.Turn with { Forced = true } };
            }

            _toolsUsed[c.ToolKey] = _toolsUsed.GetValueOrDefault(c.ToolKey) + 1;
            _dawnDelay += tool.DawnDelay > 0 ? SimTime.ToTicks(tool.DawnDelay) : 0;
            if (!tool.Turns)
            {
                TakeEffect(tool); // Das Kissen wirkt erst, wenn er sich darauf dreht.
            }

            if (tool.VeinSeconds > 0 && !tool.Turns)
            {
                // Dort, wo gerade am meisten abgebaut wird, sonst in der ersten Zone.
                Reveal(_unsecured.Keys.Where(IsOpen).MaxBy(z => _machines.Where(m => m.On && m.ZoneKey == z).Sum(m => _data.Machines[m.Key].Yield))!, tool.VeinSeconds, true);
            }

            _events.Add(new ToolUsed(_tick, c.ToolKey));
            return true;
        }

        private void TakeEffect(ToolDefinition tool)
        {
            var ticks = tool.Seconds > 0 ? SimTime.ToTicks(tool.Seconds) : 1;
            _effects.Add(new ToolEffect(tool.Key, tool.Unrest / ticks, ticks, tool.Rest));
        }

        private bool TryShoo()
        {
            if (_owl is null)
            {
                return false;
            }

            _events.Add(new OwlLeft(_tick, _owl.ZoneKey));
            _owl = null;
            return true;
        }

        /// <summary>Eule, Sternschnuppe und Reden im Schlaf. Beim Abzug ist damit Schluss.</summary>
        public void AdvanceNight()
        {
            var rule = _data.Balance.Night;
            if (_evacuation is not null)
            {
                TryShoo();
                LeaveMagpie(true);
                LeaveMidge(false);
                (_star, _storm) = (null, null);
                return;
            }

            AdvanceGuests();

            if (_owl is { } owl && _tick >= owl.NextTick)
            {
                if (owl.HootsLeft == 0)
                {
                    TryShoo();
                }
                else
                {
                    _owl = owl with { NextTick = _tick + SimTime.ToTicks(rule.Owl.HootEverySeconds), HootsLeft = owl.HootsLeft - 1 };
                    _effects.Add(new ToolEffect("eule", rule.Owl.Unrest / SimTime.TicksPerSecond, SimTime.TicksPerSecond));
                    _events.Add(new OwlHooted(_tick, owl.ZoneKey));
                }
            }

            if (_star is { } star && _tick >= star.DueTick)
            {
                _star = null;
                Reveal(IsOpen(star.ZoneKey) ? star.ZoneKey : _data.Giant.OnTop(_giant.Turn.Turned), rule.Star.VeinSeconds, true);
            }

            var zones = _data.Giant.Reachable(_giant.Turn.Turned).ToArray();
            var zone = zones[(int)(StableHash.Unit(state.Seed, _tick, "night.zone") * zones.Length)].Key;
            switch (state.IsFirstRun ? null : rule.StartsAt(state.Seed, _tick))
            {
                case NightEventKind.Owl:
                    _owl = new Owl(zone, _tick + SimTime.ToTicks(rule.Owl.ArriveSeconds), rule.Owl.Hoots);
                    _events.Add(new OwlCame(_tick, zone, _owl.NextTick));
                    break;
                case NightEventKind.Star:
                    _star = new FallingStar(zone, _tick + SimTime.ToTicks(rule.Star.FallSeconds));
                    _events.Add(new StarFell(_tick, zone, _star.DueTick));
                    break;
                case NightEventKind.Talk:
                    _events.Add(new SleepTalk(_tick, RestAt(_tick + SimTime.ToTicks(rule.TalkAheadSeconds)) > RestAt(_tick)));
                    break;
                case NightEventKind.Magpie when rule.Magpie is { } r:
                    var lands = _tick + SimTime.ToTicks(r.ArriveSeconds);
                    _magpie = new Magpie(zone, lands, lands + SimTime.ToTicks(StableHash.Range(state.Seed, _tick, "magpie.stay", r.LeastSeconds, r.MostSeconds)), 0);
                    _events.Add(new MagpieCame(_tick, zone));
                    break;
                case NightEventKind.Midge when rule.Midge is { } r:
                    _midge = new Midge(zone, _tick + SimTime.ToTicks(r.ArriveSeconds), _tick + SimTime.ToTicks(r.ArriveSeconds + r.BiteSeconds));
                    _events.Add(new MidgeCame(_tick, zone));
                    break;
                case NightEventKind.Storm when rule.Storm is { } r:
                    _storm = new Storm(_tick + SimTime.ToTicks(r.WarnSeconds), _tick + SimTime.ToTicks(r.WarnSeconds + r.RainSeconds));
                    _events.Add(new StormCame(_tick, _storm.ThunderTick));
                    break;
            }
        }

        /// <summary>Elster, Mücke und Gewitter, die schon da sind.</summary>
        private void AdvanceGuests()
        {
            if (_magpie is { } bird && _tick >= bird.LeavesTick)
            {
                LeaveMagpie(false);
            }

            if (_midge is { } midge && _tick >= midge.BitesTick)
            {
                LeaveMidge(true);
            }

            if (_storm is { } storm)
            {
                if (_tick == storm.ThunderTick)
                {
                    _effects.Add(new ToolEffect("donner", _data.Balance.Night.Storm!.Unrest / SimTime.TicksPerSecond, SimTime.TicksPerSecond));
                    _events.Add(new Thundered(_tick));
                }
                else if (_tick >= storm.EndTick)
                {
                    _storm = null;
                    _events.Add(new StormPassed(_tick));
                }
            }
        }

        /// <summary>Wer sie verscheucht, bekommt ihre Beute und ein paar Fundstücke dazu. Sonst ist alles weg.</summary>
        private bool LeaveMagpie(bool shooed)
        {
            if (_magpie is not { } bird)
            {
                return false;
            }

            var dropped = shooed ? bird.Loot * _data.Balance.Night.Magpie!.Return : 0;
            var zone = IsOpen(bird.ZoneKey) ? bird.ZoneKey : _data.Giant.OnTop(_giant.Turn.Turned);
            _unsecured[zone] += dropped;
            _dropped += shooed ? 0 : bird.Loot;
            _events.Add(new MagpieLeft(_tick, bird.ZoneKey, dropped, shooed ? 0 : bird.Loot));
            _magpie = null;
            return true;
        }

        private bool LeaveMidge(bool bites)
        {
            if (_midge is not { } midge)
            {
                return false;
            }

            _midge = null;
            _events.Add(new MidgeLeft(_tick, midge.ZoneKey, bites));
            if (bites && IsOpen(midge.ZoneKey))
            {
                Tickle(midge.ZoneKey, _data.Giant.Twitch.OmenSeconds);
            }

            return true;
        }

        /// <summary>Kündigt ein Zucken an, das nicht von der Unruhe kommt.</summary>
        private void Tickle(string zone, double seconds)
        {
            var omen = new Omen(OmenKind.Twitch, _tick + SimTime.ToTicks(seconds), zone);
            _giant = _giant with { Omens = [.. _giant.Omens, omen] };
            _events.Add(new GiantDid(_tick, new OmenStarted(_tick, omen)));
        }

        private void Reveal(string zone, double seconds, bool crystal)
        {
            var vein = new Vein(++_veinsRevealed, zone, _tick + SimTime.ToTicks(seconds), crystal);
            _veins.Add(vein);
            _events.Add(new VeinRevealed(_tick, vein));
        }

        private double RestAt(long tick) => _data.Giant.Cycle.RestAt(tick) + RestOffsetAt(tick);

        private double RestOffsetAt(long tick) => (state.IsFirstRun ? _data.Balance.FirstRun.RestOffsetAt(tick) : 0)
            + _data.Balance.Dawn.RestOffsetAt(tick - _dawnDelay, _data.Balance.RunSeconds);

        private bool TryRetreat()
        {
            if (_chamber is { LeaveTick: null })
            {
                _chamber = _chamber with { LeaveTick = _tick + SimTime.ToTicks(_data.Balance.Horn!.LeaveSeconds) };
                return true;
            }

            if (_evacuation is not null)
            {
                return false;
            }

            StartEvacuation(EndReason.Retreat, _tick + SimTime.ToTicks(_data.Balance.Retreat.Seconds));
            return true;
        }

        /// <summary>Er wacht auf. Alles andere ist damit vorbei, alle Wagen fahren zur Herzkammer. Vom Bauch dreht er sich dafür auf den Rücken.</summary>
        private bool Blow()
        {
            if (!engine.CanBlow(state) || _evacuation is not null)
            {
                return false;
            }

            var rule = _data.Balance.Horn!;
            if (_giant.Turn.Turned)
            {
                _giant = _giant with { Turn = TurnState.Start };
                Roll(false, true);
            }

            _giant = _giant with { Omens = [], Turn = TurnState.Start, Hand = HandState.Open, Hum = HumState.Silent };
            _effects.Clear();
            _veins.Clear();
            _chamber = new Chamber(_tick, 0, null, false, 0);
            (_unsecured[Chamber.Zone], _crystals[Chamber.Zone], _hearts[Chamber.Zone], _fallen[Chamber.Zone]) = (0, 0, 0, 0);
            for (var i = 0; i < _carts.Length; i++)
            {
                _carts[i] = _carts[i] with { ZoneKey = Chamber.Zone, Sent = true };
                // Wer noch leer zu einer anderen Zone unterwegs ist, kehrt um.
                _carts[i] = _carts[i].Phase == CartPhase.Outbound ? _carts[i] with { Phase = CartPhase.Parked, RouteZone = null } : _carts[i];
            }

            _events.Add(new HornBlown(_tick));
            StartEvacuation(EndReason.Horn, _tick + SimTime.ToTicks(rule.Seconds));
            return true;
        }

        /// <summary>Ein Schritt in der Herzkammer: sie öffnet und schließt sich, und wer hackt, löst Gold oder schreckt ihn auf.</summary>
        private void MineChamber()
        {
            if (_chamber is not { } chamber || _data.Balance.Horn is not { } rule)
            {
                return;
            }

            var left = rule.Phase(SimTime.ToSeconds(_tick - chamber.StartTick));
            _chamber = chamber with { Open = left > 0, Left = Math.Abs(left) };
            if (_digZone is null || chamber.LeaveTick is not null)
            {
                return;
            }

            if (left > 0)
            {
                _unsecured[Chamber.Zone] += rule.DigPerSecond * SimTime.StepSeconds;
                return;
            }

            if (rule.ClosedSeconds + left <= rule.GraceSeconds)
            {
                return;
            }

            _evacuation = _evacuation! with { EndTick = _evacuation.EndTick - (long)Math.Round(rule.StartledSeconds) };
            _events.Add(new Startled(_tick));
        }

        public void Mine()
        {
            MineChamber();
            if (_evacuation is not null)
            {
                return;
            }

            var worked = new Dictionary<string, double>();
            // Solange sie summt, löst sich das Gold leichter.
            var factor = _data.PhaseYield[_giant.PhaseKey] * SimTime.StepSeconds * (_giant.Hum.IsHumming ? _data.HumYield : 1);
            var share = _data.PhaseCrystals[_giant.PhaseKey] * _data.Balance.Crystals.DepthAt(_tick);
            // Eingeklemmte Maschinen stehen still und machen keinen Lärm.
            foreach (var machine in _machines.Where(m => m.On && _data.Machines[m.Key].Yield > 0 && !IsClosed(m.ZoneKey)))
            {
                var def = _data.Machines[machine.Key];
                // Über dem Herzen helfen seine Schläge jeder Maschine, die im selben Takt arbeitet.
                Work(machine.ZoneKey, def.YieldAt(_giant.Unrest) * (def.Pulse > 0 && _data.HeartZones.Contains(machine.ZoneKey) ? _data.Balance.HeartbeatYield : 1), def.Noise);
            }

            if (_digZone is not null && !IsClosed(_digZone))
            {
                Work(_digZone, _data.Balance.HandYield, _data.Machines["hacke"].Noise);
            }

            FindHeartstones(worked);

            void Work(string zone, double yield, double noise)
            {
                var amount = yield * factor * (_veins.Any(v => v.ZoneKey == zone && !v.IsCrystal) ? _data.Balance.Vein.Yield : 1);
                var here = Math.Max(_data.ZoneLeastCrystals[zone], Math.Min(1, share * _data.ZoneCrystals[zone]));
                if (_veins.Any(v => v.ZoneKey == zone && v.IsCrystal))
                {
                    here = Math.Max(here, _data.Balance.Crystals.VeinShare);
                }

                if (_magpie is { } bird && _tick >= bird.LandsTick)
                {
                    // Sie nimmt überall etwas mit, Kristalle zu ihrem Wert.
                    var taken = amount * _data.Balance.Night.Magpie!.Share;
                    _magpie = bird with { Loot = bird.Loot + taken * (1 - here + here * _data.Balance.Crystals.Value) };
                    amount -= taken;
                }

                _crystals[zone] += amount * here;
                _unsecured[zone] += amount * (1 - here);
                _noise.Add(new NoiseSource(zone, noise));
                worked[zone] = worked.GetValueOrDefault(zone) + yield;
            }
        }

        /// <summary>
        /// Herzsteine gibt es nur in der letzten Schlafphase, dort wo gerade am meisten abgebaut wird. Es zählt die Zeit am Stück, nicht
        /// die Menge. Wer die Schwelle nur streift, findet keinen. In der ersten Nacht gibt es noch keine.
        /// </summary>
        private void FindHeartstones(Dictionary<string, double> worked)
        {
            if (_data.Balance.Heartstones is not { } rule || state.IsFirstRun || worked.Count == 0 || _giant.PhaseKey != _data.Giant.Phases[^1].Key)
            {
                _heartSeconds = 0;
                return;
            }

            _heartSeconds += SimTime.StepSeconds;
            if (_heartSeconds >= rule.Seconds)
            {
                _heartSeconds -= rule.Seconds;
                var zone = worked.MaxBy(w => w.Value).Key;
                _hearts[zone]++;
                _events.Add(new HeartstoneFound(_tick, zone));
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

        /// <summary>Seilbahnen fahren dauernd, auch in der Evakuierung. Ohne Gold laufen sie leer und machen keinen Lärm.</summary>
        public void Haul()
        {
            foreach (var machine in _machines.Where(m => _chamber is null && _data.Machines[m.Key].Haul > 0 && !IsClosed(m.ZoneKey) && HasLoad(m.ZoneKey)))
            {
                var def = _data.Machines[machine.Key];
                var (value, crystals, hearts) = Load(machine.ZoneKey, def.Haul * SimTime.StepSeconds);
                _secured += value;
                _securedCrystals += crystals;
                _securedHearts += hearts;
                _noise.Add(new NoiseSource(machine.ZoneKey, def.Noise));
            }
        }

        /// <summary>Sammler holen heruntergefallenes Gold unter ihrer Zone, auch in der Evakuierung. Am Boden stört sie die geschlossene Hand nicht.</summary>
        public void Gather()
        {
            foreach (var machine in _machines.Where(m => _chamber is null && _data.Machines[m.Key].Gather > 0 && _fallen[m.ZoneKey] > 0))
            {
                var def = _data.Machines[machine.Key];
                var amount = Math.Min(_fallen[machine.ZoneKey], def.Gather * SimTime.StepSeconds);
                _fallen[machine.ZoneKey] -= amount;
                _secured += amount;
                _noise.Add(new NoiseSource(machine.ZoneKey, def.Noise));
            }
        }

        private double Loose(string zone) => _unsecured[zone] + _crystals[zone];

        private bool HasLoad(string zone) => Loose(zone) > 0 || _hearts[zone] > 0;

        /// <summary>Lädt höchstens so viel auf, Kristalle zuerst und alle Herzsteine. Liefert den Wert in Gold und die Zahl der Kristalle und Herzsteine.</summary>
        private (double Value, double Crystals, int Hearts) Load(string zone, double room)
        {
            var hearts = _hearts[zone];
            _hearts[zone] = 0;
            var crystals = Math.Min(room, _crystals[zone]);
            var gold = Math.Min(room - crystals, _unsecured[zone]);
            _crystals[zone] -= crystals;
            _unsecured[zone] -= gold;
            return (gold + crystals * _data.Balance.Crystals.Value, crystals, hearts);
        }

        private Cart Drive(Cart cart)
        {
            if (cart.Phase == CartPhase.Outbound && _tick >= cart.DueTick)
            {
                var zone = cart.RouteZone!;
                if (IsClosed(zone))
                {
                    return cart; // Wartet vor der geschlossenen Hand.
                }

                var (value, crystals, hearts) = Load(zone, _data.Cart.Capacity * (zone == Chamber.Zone ? _data.Balance.Horn!.Richness : 1));
                _events.Add(new CartLoaded(_tick, cart.Id, value));
                return Leg(cart with { Load = value, Crystals = crystals, Hearts = hearts }, CartPhase.Returning, zone);
            }

            if (cart.Phase == CartPhase.Returning && _tick >= cart.DueTick)
            {
                if (cart.Load > 0 || cart.Hearts > 0)
                {
                    if (cart.RouteZone == Chamber.Zone)
                    {
                        _chamber = _chamber! with { Carried = _chamber.Carried + cart.Load };
                    }
                    else
                    {
                        _secured += cart.Load;
                    }

                    _securedCrystals += cart.Crystals;
                    _securedHearts += cart.Hearts;
                    _events.Add(new GoldSecured(_tick, cart.Id, cart.Load, cart.Crystals, cart.Hearts));
                }

                cart = cart with { Phase = CartPhase.Parked, RouteZone = null, Load = 0, Crystals = 0, Hearts = 0 };
            }

            var ready = cart.Phase == CartPhase.Parked || (cart.Phase == CartPhase.Reacting && _tick >= cart.DueTick);
            if (!ready || cart.ZoneKey is not { } target)
            {
                return cart;
            }

            // Nichts zu holen, solange die Hand zu ist. Wer den Wagen von Hand schickt, lässt ihn davor warten.
            // Von selbst fährt ein Wagen nur für eine volle Ladung, in der Evakuierung für jede.
            var worthIt = !IsClosed(target)
                && (Loose(target) >= _data.Cart.Capacity || (_evacuation is not null && HasLoad(target)));
            return cart.Sent || worthIt
                ? Leg(cart with { Sent = false }, CartPhase.Outbound, target)
                : cart with { Phase = CartPhase.Parked };
        }

        private Cart Leg(Cart cart, CartPhase phase, string zone)
        {
            // Atemtakt: Wer losfährt, während der Riese ausatmet, ist auf diesem Weg schneller.
            // Beim leisen Rückzug packen alle mit an.
            var speed = (_giant.IsExhaling && _data.BreathZones.Contains(zone) ? _data.Balance.ExhaleSpeed : 1) * (_evacuation is { Reason: EndReason.Retreat } ? _data.Balance.Retreat.Haste : 1);
            return cart with
            {
                Phase = phase,
                RouteZone = zone,
                StartTick = _tick,
                DueTick = _tick + SimTime.ToTicks((zone == Chamber.Zone ? _data.Balance.Horn!.CartSeconds : _data.CartSeconds[zone]) / 2 / speed),
            };
        }

        public void AdvanceGiant()
        {
            if (_chamber is not null)
            {
                // Nach dem Horn schläft er nicht mehr. Sein Herz rast immer schneller, bis er steht.
                var share = 1.0 / Math.Max(1, _evacuation!.EndTick - _tick);
                _giant = _giant with { Unrest = Math.Min(99, _giant.Unrest + (99 - _giant.Unrest) * share), Breath = (_giant.Breath + SimTime.StepSeconds / 3) % 1 };
                return;
            }

            var cover = _storm is { } storm && _tick > storm.ThunderTick ? _data.Balance.Night.Storm!.Noise : 1;
            var input = new GiantInput(ZoneAmplifier.Total(_data.Giant, _noise.Select(Damped)) * cover, RestOffsetAt(_tick) + _effects.Sum(e => e.Rest), _effects.Sum(e => e.PerTick));
            var running = _effects.Where(e => e.TicksLeft > 1).Select(e => e with { TicksLeft = e.TicksLeft - 1 }).ToArray();
            _effects.Clear();
            _effects.AddRange(running);
            var step = GiantCore.Giant.Advance(_giant, _data.Giant, input, state.Seed, _tick);
            _giant = step.State;
            foreach (var e in step.Events)
            {
                _events.Add(new GiantDid(_tick, e));
                if (e is Twitch twitch)
                {
                    Shake(twitch.ZoneKey);
                }
                else if (e is TurnedOver turned)
                {
                    Roll(turned.Turned, turned.Soft);
                }
                else if (e is HandClosed grip && !IsClosed(grip.ZoneKey))
                {
                    // Der Keil spreizt die Finger, und dazwischen liegen Kristalle.
                    Reveal(grip.ZoneKey, SimTime.ToSeconds(grip.OpenTick - _tick), true);
                }
                else if (e is HandOpened opened)
                {
                    BreakWedge(opened.ZoneKey);
                }
                else if (e is WakeStarted wake)
                {
                    Disturb(EndReason.Woke, wake.StandUpTick);
                }
            }
        }

        /// <summary>
        /// Er dreht sich um: Maschinen auf der alten Seite rutschen herunter und sind wieder zu haben, loses Gold fällt. Am Boden ändert sich nichts,
        /// Sammler, Wagen und heruntergefallenes Gold gehören danach zur neuen Seite. Dort liegt eine frische Kristallader.
        /// </summary>
        private void Roll(bool turned, bool soft)
        {
            var top = _data.Giant.OnTop(turned);
            var hidden = _unsecured.Keys.Where(z => !IsOpen(z)).ToArray();
            foreach (var zone in hidden)
            {
                if (soft)
                {
                    (_unsecured[top], _unsecured[zone]) = (_unsecured[top] + _unsecured[zone], 0);
                    (_crystals[top], _crystals[zone]) = (_crystals[top] + _crystals[zone], 0);
                }

                Drop(zone, 1);
                (_fallen[top], _fallen[zone]) = (_fallen[top] + _fallen[zone], 0);
                (_hearts[top], _hearts[zone]) = (_hearts[top] + _hearts[zone], 0);
            }

            // Auf dem Kissen landet alles weich und bleibt oben. Was es nur einmal je Zone gibt, hat dort keinen zweiten Platz.
            var slid = _machines.Where(m => hidden.Contains(m.ZoneKey) && _data.Machines[m.Key].Gather == 0
                && (!soft || (_data.Machines[m.Key].OnePerZone && _machines.Any(o => o.Key == m.Key && o.Id < m.Id && hidden.Contains(o.ZoneKey))))).ToArray();
            _machines.RemoveAll(slid.Contains);
            for (var i = 0; i < _machines.Count; i++)
            {
                _machines[i] = hidden.Contains(_machines[i].ZoneKey) ? _machines[i] with { ZoneKey = top } : _machines[i];
            }

            for (var i = 0; i < _carts.Length; i++)
            {
                _carts[i] = _carts[i].ZoneKey is { } to && hidden.Contains(to) ? _carts[i] with { ZoneKey = top } : _carts[i];
            }

            _veins.RemoveAll(v => hidden.Contains(v.ZoneKey));
            if (_owl is { } owl && hidden.Contains(owl.ZoneKey))
            {
                TryShoo();
            }

            var pillow = soft ? _data.Tools.Values.First(t => t.Turns) : null;
            if (pillow is not null)
            {
                TakeEffect(pillow);
            }

            _events.Add(new Rolled(_tick, turned, top, slid));
            if (_evacuation is null)
            {
                // Hat er auf dem Kissen Platz, bleibt die Ader länger offen.
                Reveal(top, Math.Max(_data.Balance.Vein.Seconds, pillow?.VeinSeconds ?? 0), true);
            }
        }

        private void BreakWedge(string zone)
        {
            var index = _machines.FindIndex(m => m.On && m.ZoneKey == zone && _data.Machines[m.Key].Wedge);
            if (index >= 0)
            {
                var held = _machines[index].Held + 1;
                _machines[index] = _machines[index] with { On = held < _data.Machines[_machines[index].Key].Holds, Held = held };
                if (!_machines[index].On)
                {
                    _events.Add(new WedgeBroke(_tick, _machines[index].Id));
                }
            }
        }

        private NoiseSource Damped(NoiseSource source) => source with
        {
            PerSecond = source.PerSecond * _machines.Where(m => m.ZoneKey == source.ZoneKey)
                .Select(m => _data.Machines[m.Key].ZoneNoise).DefaultIfEmpty(1).Min(),
        };

        private void Shake(string zone)
        {
            Drop(zone, _data.Balance.TwitchLoss);
            if (_evacuation is null)
            {
                Reveal(zone, _data.Balance.Vein.Seconds, false);
            }
        }

        /// <summary>Dieser Anteil des losen Golds fällt herunter.</summary>
        private void Drop(string zone, double loss)
        {
            if (Loose(zone) > 0)
            {
                var amount = (_unsecured[zone] + _crystals[zone] * _data.Balance.Crystals.Value) * loss;
                _unsecured[zone] *= 1 - loss;
                _crystals[zone] *= 1 - loss;
                var saved = amount * _data.Balance.Salvage;
                _fallen[zone] += saved;
                _dropped += amount - saved;
                _events.Add(new GoldDropped(_tick, zone, amount));
            }
        }

        public void CheckEnd()
        {
            var seconds = SimTime.ToSeconds(_tick);
            if (_evacuation is null or { Reason: EndReason.Retreat } && seconds >= _data.Balance.RunSeconds)
            {
                Disturb(EndReason.Morning, _tick + SimTime.ToTicks(_data.Giant.Wake.StandUpSeconds));
            }

            if (_chamber is { } chamber)
            {
                Flee(chamber);
                return;
            }

            if (_evacuation is { } evacuation && _tick >= evacuation.EndTick)
            {
                var left = _unsecured.Values.Sum() + _crystals.Values.Sum() * _data.Balance.Crystals.Value + _carts.Sum(c => c.Load) + _fallen.Values.Sum();
                // Nur wer den Riesen bis zuletzt schlafen lässt, bekommt den Bonus.
                var bonus = evacuation.Reason == EndReason.Retreat ? _secured * _data.Balance.Retreat.Bonus : 0;
                _secured += bonus;
                _result = new RunResult(evacuation.Reason, seconds, _secured, _dropped + left, left, _securedCrystals, bonus, _securedHearts);
                _events.Add(new RunEnded(_tick, _result));
            }
        }

        /// <summary>Wer rechtzeitig draußen ist, behält das Gold aus der Herzkammer. Sonst bleibt nur, was vorher schon im Lager war.</summary>
        private void Flee(Chamber chamber)
        {
            var caught = _tick >= _evacuation!.EndTick;
            if (!caught && !(_tick >= chamber.LeaveTick))
            {
                return;
            }

            var carried = caught ? 0 : chamber.Carried;
            var left = _unsecured.Where(z => z.Key != Chamber.Zone).Sum(z => z.Value) + _crystals.Values.Sum() * _data.Balance.Crystals.Value + _fallen.Values.Sum();
            _secured += carried;
            _result = new RunResult(EndReason.Horn, SimTime.ToSeconds(_tick), _secured, _dropped + left, left, _securedCrystals, 0, _securedHearts,
                carried, caught ? null : SimTime.ToSeconds(_tick - chamber.StartTick), carried >= _data.Balance.Horn!.Goal);
            _events.Add(new RunEnded(_tick, _result));
        }

        /// <summary>Der Riese wacht auf oder der Morgen kommt. Ein leiser Rückzug ist dann keiner mehr, länger als geplant dauert er nie.</summary>
        private void Disturb(EndReason reason, long endTick)
        {
            if (_evacuation is null)
            {
                StartEvacuation(reason, endTick);
            }
            else if (_evacuation.Reason == EndReason.Retreat)
            {
                StartEvacuation(reason, Math.Min(_evacuation.EndTick, endTick));
            }
        }

        private void StartEvacuation(EndReason reason, long endTick)
        {
            _evacuation = new Evacuation(reason, _tick, endTick);
            _events.Add(new EvacuationStarted(_tick, reason, endTick));
        }

        public RunStep Finish() => new(
            state with
            {
                Tick = _tick + 1,
                Giant = _giant,
                Machines = _machines,
                MachinesPlaced = _machinesPlaced,
                Veins = _veins,
                VeinsRevealed = _veinsRevealed,
                Carts = _carts,
                ToolsUsed = _toolsUsed,
                Effects = _effects,
                Unsecured = _unsecured,
                Crystals = _crystals,
                Secured = _secured,
                SecuredCrystals = _securedCrystals,
                Dropped = _dropped,
                Hearts = _hearts,
                HeartSeconds = _heartSeconds,
                SecuredHearts = _securedHearts,
                Fallen = _fallen,
                ClosedZone = _giant.Hand.ClosedZone is { } shut && IsClosed(shut) ? shut : null,
                Hidden = _chamber is null ? engine.Hidden(_giant.Turn.Turned) : [.. _unsecured.Keys.Where(z => z != Chamber.Zone)],
                Owl = _owl,
                Star = _star,
                Magpie = _magpie,
                Midge = _midge,
                Storm = _storm,
                DawnDelay = _dawnDelay,
                Evacuation = _evacuation,
                Chamber = _chamber,
                Result = _result,
            },
            _events);
    }
}
