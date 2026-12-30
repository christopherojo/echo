using System;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>What a visit asks of its boss, whichever it is: every one of them has its own class, and its own word for having lost.</summary>
    sealed class GuestFight
    {
        static readonly Action Nothing = () => { };

        GuestFight(Action begin, Action reset, Func<bool> isBeaten, params Transform[] bodies)
        {
            Begin = begin;
            Reset = reset;
            IsBeaten = isBeaten;
            Bodies = bodies;
        }

        /// <summary>It is seen from now on, and waits.</summary>
        public Action Arrive { get; private set; } = Nothing;
        public Action Begin { get; }

        /// <summary>Lets go of everybody and takes back what it threw.</summary>
        public Action Reset { get; }

        /// <summary>Once a frame while it fights.</summary>
        public Action GoOn { get; private set; } = Nothing;
        public Func<bool> IsBeaten { get; }

        /// <summary>Beaten, and nothing of it is left to be seen.</summary>
        public Func<bool> IsGone { get; private set; } = () => false;
        public Transform[] Bodies { get; }

        /// <summary>The boss in this copy of a rig; null if there is none that can be a guest.</summary>
        public static GuestFight Of(GameObject rig, PlayerJoinManager party)
        {
            foreach (MonoBehaviour part in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                switch (part)
                {
                    case MillHare hare:
                        return new GuestFight(hare.Begin, hare.ResetFight, () => hare.IsDefeated, hare.transform) { IsGone = () => hare.HasBurst };
                    case GuestBulwark bulwark:
                        return new GuestFight(bulwark.Begin, bulwark.SendAway, () => bulwark.IsBeaten, bulwark.Body) { Arrive = bulwark.Arrive, IsGone = () => bulwark.IsBeaten };
                    case CustomsMachine machine:
                        return new GuestFight(machine.Begin, machine.ResetFight, () => machine.IsDown, machine.transform);
                    case GuardLord lord:
                        return new GuestFight(lord.Begin, lord.ResetFight, () => lord.IsDisarmed, lord.transform);
                    case BelfryStag stag:
                        return new GuestFight(stag.Begin, stag.ResetFight, () => stag.IsBeaten, stag.transform);
                    case DrumCaptain captain:
                        return new GuestFight(captain.Begin, captain.ResetFight, () => captain.IsBeaten, captain.transform) { IsGone = () => captain.IsGone };
                    case ClockhornRam ram:
                        return new GuestFight(ram.Begin, ram.ResetFight, () => ram.IsFolded, ram.transform);
                    case KilnPangolin pangolin:
                        return new GuestFight(pangolin.Begin, pangolin.ResetFight, () => pangolin.IsFolded, pangolin.transform);
                    case ValleyHounds hounds:
                        // As after a wipe: they lie there and get up, instead of leaping in over their arches.
                        return new GuestFight(() => hounds.Begin(again: true), hounds.ResetFight, () => hounds.Brain.IsWon, hounds[0].transform, hounds[1].transform);
                    case DoubleFight twin:
                        return new GuestFight(twin.Begin, Nothing, () => twin.Stage == DoubleStage.Ending || twin.Stage == DoubleStage.Over, twin.Body.transform)
                        {
                            // Everybody was down, and somebody has got up again: it doesn't wait for them to walk in.
                            GoOn = () =>
                            {
                                if (twin.Stage == DoubleStage.Waiting && PartyFight.Anyone(party.Players, _ => true))
                                {
                                    twin.Begin();
                                }
                            },
                        };
                }
            }

            return null;
        }
    }
}
