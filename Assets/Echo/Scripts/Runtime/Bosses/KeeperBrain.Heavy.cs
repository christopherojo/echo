using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What no blade holds: his foot, his leap, both hands, the lantern when all his weight is behind it, and everything he sweeps or drags over
    /// the floor. For those they see the other sign, on whatever comes: get out of its way.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        /// <summary>Whoever is so much further off than a blow reaches is warned as well (m).</summary>
        const float WarnsBeyond = 0.6f;

        /// <summary>He was seen to hit them, but they rolled through it: it counts as a miss.</summary>
        public void Evaded(KeeperBlow blow, int player)
        {
            if (blow == KeeperBlow.Pounce && Act == KeeperAct.Pounce)
            {
                _caught.Remove(CaughtAs(player, 0));
            }

            for (int i = 0; i < _hooks.Length && (blow == KeeperBlow.Hook || blow == KeeperBlow.Fetch); i++)
            {
                // It has gone past them, or a blade has met it: nobody hangs on it.
                _hooks[i].Caught &= _hooks[i].Id != player;
            }
        }

        /// <summary>Seconds until such a blow comes down on somebody there, or -1. Never at the same time as <see cref="OwnBlow"/>.</summary>
        public float TimeToHeavy(int id, Vector2 place)
        {
            float left = Held(NextHeavy(id, place));
            return left > 0f ? left / Pace : -1f;
        }

        float NextHeavy(int id, Vector2 place)
        {
            if (Stage != KeeperStage.Fight)
            {
                return -1f;
            }

            Vector2 off = place - Position;
            float far = off.magnitude;
            switch (Act)
            {
                case KeeperAct.Stomp:
                    // The ring runs out to all of them.
                    return Time < StompAt ? StompAt - Time : StompsTwice ? StompAt + KeeperMoves.StompAgain - Time : -1f;
                case KeeperAct.Pounce:
                    return TimeToPounce(place);
                case KeeperAct.Leap:
                    // Nobody knows it before it falls.
                    int now = LeapNow;
                    return Time >= LeapDives(now) ? LeapLands(now) - Time : -1f;
                case KeeperAct.Away:
                    float since = SinceStrikeIn;
                    return since >= 0f ? KeeperMoves.StrikeInAt - since : -1f;
                case KeeperAct.Stamp:
                    return KeeperMoves.StampAt - Time;
                case KeeperAct.Cast:
                    return TimeToHaul(id, place);
                case KeeperAct.Rake:
                    return TimeToRake(id, place);
                case KeeperAct.Grasp:
                    return far <= _config.Hands.Reach * Size + WarnsBeyond ? KeeperMoves.HandsClose - Time : -1f;
                case KeeperAct.Ward:
                    return far <= _config.Ward.Reach + WarnsBeyond ? KeeperMoves.WardAt - Time : -1f;
                case KeeperAct.Drop:
                    return WillReach(place, _config.Drop.Reach, 30f, 0f, 0f, 60f) ? KeeperMoves.DropFrom - Time : -1f;
                case KeeperAct.Palm:
                    return TimeToSweep(id, off, _config.Palm.Reach, _config.PalmHalf, KeeperMoves.PalmFrom, PalmEnds);
                case KeeperAct.Spin:
                    return TimeToSweep(id, off, _config.Spin.Reach * Size, 0.2f, KeeperMoves.SpinFrom, SpinEnds);
                default:
                    return -1f;
            }
        }

        /// <summary>When the lantern comes past somebody there on its way home, or -1 (s).</summary>
        float TimeToHaul(int id, Vector2 place)
        {
            const float step = 1f / 60f;
            Vector2 to = Position + Forward * 1.1f;
            for (float t = Mathf.Max(Time, KeeperMoves.CastHauls); Time >= KeeperMoves.CastLands && t < KeeperMoves.CastHome && !_caught.Contains(CaughtAs(id, 1)); t += step)
            {
                if ((Vector2.Lerp(_aim, to, KeeperMoves.CastComes(t)) - place).magnitude <= _config.Haul.Reach + BodyReach)
                {
                    return Mathf.Max(0.001f, t - Time);
                }
            }

            return -1f;
        }

        /// <summary>When the hand, or his weapon on its way round him, comes past somebody there next.</summary>
        float TimeToSweep(int id, Vector2 off, float reach, float half, float from, float ends)
        {
            float along = off.magnitude;
            if (along > reach + BodyReach || along < 0.01f)
            {
                return -1f;
            }

            const float step = 1f / 60f;
            float bearing = HeadingOf(off) - Heading, wide = Mathf.Min(70f, Mathf.Atan2(half + BodyReach, along) * Mathf.Rad2Deg);
            for (float t = Mathf.Max(Time, from); t < Mathf.Min(Time + ParrySigns, ends); t += step)
            {
                float was = SweepOff(t), so = SweepOff(t + step);
                if (was != so && Mathf.Abs(Mathf.DeltaAngle(bearing, (was + so) * 0.5f)) <= Mathf.Abs(so - was) * 0.5f + wide && !_caught.Contains(CaughtAs(id, SweepRound(t))))
                {
                    return Mathf.Max(0.001f, t - Time);
                }
            }

            return -1f;
        }

        /// <summary>No sign is shown earlier than this (s of his time, which may run faster).</summary>
        const float ParrySigns = 0.9f;

        float SweepOff(float time) => Act == KeeperAct.Palm ? PalmOff(time) : SpinOff(time);

        int SweepRound(float time) => Act == KeeperAct.Palm ? IsLast && time >= KeeperMoves.PalmFrom + KeeperMoves.PalmTakes + KeeperMoves.PalmWaits ? 1 : 0
            : Mathf.Clamp(Mathf.FloorToInt((time - KeeperMoves.SpinFrom) / KeeperMoves.SpinRound), 0, Mathf.CeilToInt(_spinTurns) - 1);
    }
}
