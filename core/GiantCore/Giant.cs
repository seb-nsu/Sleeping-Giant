using GiantCore.Motion;
using GiantCore.Sleep;
using GiantCore.Wake;

namespace GiantCore;

/// <summary>
/// Was in einem Schritt auf den Riesen einwirkt. <see cref="Noise"/> ist der gesamte Lärm pro Sekunde,
/// <see cref="RestOffset"/> verschiebt den Ruhewert (unruhigerer oder ruhigerer Schlaf), <see cref="Push"/> die Unruhe
/// selbst um diesen Betrag in diesem Schritt (Glocke, Spieluhr).
/// </summary>
public sealed record GiantInput(double Noise, double RestOffset = 0, double Push = 0);

public sealed record GiantStep(SleepState State, IReadOnlyList<GiantEvent> Events);

/// <summary>Verhalten des Riesen als reine Funktion: gleiche Eingaben, gleiches Ergebnis, nichts wird verändert.</summary>
public static class Giant
{
    /// <summary>Rechnet einen Schritt von 0,1 s. <paramref name="tick"/> zählt ab 0 lückenlos hoch.</summary>
    public static GiantStep Advance(SleepState state, GiantDefinition def, GiantInput input, ulong seed, long tick)
    {
        if (!double.IsFinite(input.Noise) || input.Noise < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(input), input.Noise, "Lärm muss eine Zahl ab 0 sein.");
        }

        var step = state.Wake is { } wake ? AdvanceWake(state, wake, tick) : AdvanceSleep(state, def, input, seed, tick);
        return step with { State = step.State with { Breath = def.Breath.Next(state, def, seed, tick) } };
    }

    private static GiantStep AdvanceWake(SleepState state, WakeSequence wake, long tick)
    {
        if (wake.IsStanding || tick < wake.StandUpTick)
        {
            return new GiantStep(state, []);
        }

        return new GiantStep(state with { Wake = wake with { IsStanding = true } }, [new StoodUp(tick)]);
    }

    private static GiantStep AdvanceSleep(SleepState state, GiantDefinition def, GiantInput input, ulong seed, long tick)
    {
        var events = new List<GiantEvent>();
        var omens = state.Omens.Where(o => o.DueTick > tick).ToList();
        var dreamReady = state.DreamReadyTick;
        var hand = state.Hand;
        var turn = state.Turn;
        var hum = state.Hum;
        if (hand.ClosedZone is { } closed && tick >= hand.OpenTick)
        {
            OpenHand(closed);
        }

        // Zug zur Ruhe linear über die Schrittweite: Bei gleichbleibendem Lärm pendelt sich die Unruhe
        // bei Ruhewert + Lärm / Pull ein.
        var unrest = state.Unrest
            + (input.Noise + def.Pull * (def.Cycle.RestAt(tick) + input.RestOffset - state.Unrest)) * SimTime.StepSeconds
            + input.Push;

        foreach (var due in state.Omens.Where(o => o.DueTick <= tick))
        {
            if (due.Kind == OmenKind.Dream)
            {
                var amount = def.Dream.Amount(seed, tick);
                unrest += amount;
                dreamReady = tick + SimTime.ToTicks(def.Dream.RestSeconds);
                events.Add(new DreamPulse(tick, amount));
            }
            else if (due.Kind == OmenKind.HandClose)
            {
                hand = hand with { ClosedZone = due.ZoneKey, OpenTick = tick + SimTime.ToTicks(def.HandClose!.ClosedSeconds) };
                events.Add(new HandClosed(tick, due.ZoneKey!, hand.OpenTick));
            }
            else if (due.Kind == OmenKind.TurnOver)
            {
                var soft = turn.Forced;
                turn = turn with { Turned = !turn.Turned, Forced = false };
                // Was sich auf der anderen Seite angekündigt hat, fällt aus.
                omens.RemoveAll(o => o.ZoneKey is { } key && def.Zones.Any(z => z.Key == key && z.IsHidden(turn.Turned)));
                events.Add(new TurnedOver(tick, turn.Turned, soft));
            }
            else if (!def.Zones.Any(z => z.Key == due.ZoneKey && z.IsHidden(turn.Turned)))
            {
                events.Add(new Twitch(tick, due.ZoneKey!));
            }
        }

        unrest = Math.Clamp(unrest, 0, def.Wake.At);

        var phase = Phase.At(def.Phases, unrest).Key;
        if (phase != state.PhaseKey)
        {
            events.Add(new PhaseChanged(tick, state.PhaseKey, phase));
        }

        var spent = def.TwitchAt
            .Where(x => unrest >= x || (state.SpentTwitches.Contains(x) && unrest >= x - def.Twitch.RearmBelow))
            .ToArray();

        if (unrest >= def.Wake.At)
        {
            var standUp = tick + SimTime.ToTicks(def.Wake.StandUpSeconds);
            events.Add(new WakeStarted(tick, standUp));
            if (hand.ClosedZone is { } held)
            {
                OpenHand(held);
            }

            StopHumming(true);
            return new GiantStep(
                new SleepState(unrest, phase, [], dreamReady, spent, new WakeSequence(standUp, false), hand, state.Breath, turn, hum), events);
        }

        foreach (var threshold in spent.Except(state.SpentTwitches))
        {
            Announce(new Omen(OmenKind.Twitch, tick + SimTime.ToTicks(def.Twitch.OmenSeconds),
                TwitchRule.PickZone(def, seed, tick, threshold, turn.Turned)));
        }

        if (def.HandClose is { } rule)
        {
            if (!hand.Spent && unrest >= rule.From)
            {
                Announce(new Omen(OmenKind.HandClose, tick + SimTime.ToTicks(rule.OmenSeconds), rule.ZoneKey));
            }

            hand = hand with { Spent = unrest >= rule.From || (hand.Spent && unrest >= rule.From - rule.RearmBelow) };
        }

        if (def.TurnOver is { } roll)
        {
            var from = def.Phases.First(p => p.Key == roll.PhaseKey).From;
            // Wer lange laut genug ist, hält ihn in derselben Phase. Auch dort bleibt er nicht ewig liegen.
            var again = roll.AgainSeconds > 0 && turn.Spent && tick >= turn.AgainTick;
            var enters = unrest >= from && (!turn.Spent || again);
            if (unrest >= from && omens.All(o => o.Kind != OmenKind.TurnOver) && (turn.Forced || (enters && roll.Starts(seed, tick))))
            {
                Announce(new Omen(OmenKind.TurnOver, tick + SimTime.ToTicks(roll.OmenSeconds), null));
            }

            turn = turn with
            {
                Spent = unrest >= from || (turn.Spent && unrest >= from - roll.RearmBelow),
                AgainTick = enters ? tick + SimTime.ToTicks(roll.AgainSeconds) : turn.AgainTick,
            };
        }

        if (tick >= dreamReady && omens.All(o => o.Kind != OmenKind.Dream) && def.Dream.Starts(seed, tick))
        {
            Announce(new Omen(OmenKind.Dream, tick + SimTime.ToTicks(def.Dream.OmenSeconds), null));
        }

        if (def.Hum is { } song)
        {
            if (hum.IsHumming && (tick >= hum.EndTick || unrest >= song.Below))
            {
                StopHumming(unrest >= song.Below);
            }
            else if (!hum.IsHumming && tick >= hum.ReadyTick && unrest < song.Below && song.Starts(seed, tick))
            {
                hum = new HumState(tick + SimTime.ToTicks(song.Seconds), 0);
                events.Add(new HumStarted(tick, hum.EndTick));
            }
        }

        return new GiantStep(new SleepState(unrest, phase, omens, dreamReady, spent, null, hand, state.Breath, turn, hum), events);

        void StopHumming(bool disturbed)
        {
            if (hum.IsHumming)
            {
                hum = new HumState(0, tick + SimTime.ToTicks(def.Hum!.RestSeconds));
                events.Add(new HumEnded(tick, disturbed));
            }
        }


        void OpenHand(string zone)
        {
            hand = hand with { ClosedZone = null };
            events.Add(new HandOpened(tick, zone));
        }

        void Announce(Omen omen)
        {
            omens.Add(omen);
            events.Add(new OmenStarted(tick, omen));
        }
    }
}
