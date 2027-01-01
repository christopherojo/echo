using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain leaps: she sets her drum down, hops onto it, shows herself to the stands, and jumps over the court, onto somebody or
    /// past them. The drum, kicked off, comes rolling after her. Until she has it before her again all of her is bare, but there is nothing
    /// to trip her over either.
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        /// <summary>The drum stands this far before her when she sets it down (m).</summary>
        public const float DrumBefore = 1.38f;

        /// <summary>From here in the first beat on the drum is off her.</summary>
        public const float SetDownAt = 0.4f;

        /// <summary>She can still bend her jump after somebody this fast, in its first half (m/s).</summary>
        const float LeapBends = 5f;

        readonly HashSet<int> _rolledOver = new HashSet<int>();
        double _sinceLeap, _leapFrom = Never;
        Vector2 _leapStart, _drumFrom;

        bool Leaps => Move == DrumMove.Leap && Phase == DrumPhase.Moving;

        /// <summary>How far through her leap she is (beats): 1 on the drum, 2 off it, 4 on the ground, 6 the drum is there.</summary>
        double Leapt => Clock.Beats - _leapFrom;

        /// <summary>Her drum is off her: swords go through to her, and no skin is there to strike.</summary>
        public bool IsBare => Leaps && Leapt >= SetDownAt && Leapt < 6d;

        /// <summary>She is in the air between the drum and the ground.</summary>
        public bool IsFlying => Leaps && Leapt >= 2d && Leapt < 4d;

        /// <summary>Where she comes down.</summary>
        public Vector2 LeapsTo { get; private set; }

        /// <summary>How high above the ground her feet are (m).</summary>
        public float Height
        {
            get
            {
                if (!Leaps || Leapt < SetDownAt || Leapt >= 4d)
                {
                    return 0f;
                }

                if (Leapt < 1d)
                {
                    // A hop onto it.
                    float hop = (float)((Leapt - SetDownAt) / (1d - SetDownAt));
                    return _config.DrumTop * hop + 1.6f * hop * (1f - hop);
                }

                float u = Mathf.Clamp01((float)(Leapt - 2d) / 2f);
                return Mathf.Lerp(_config.DrumTop, 0f, u) + 4f * _config.LeapHigh * u * (1f - u);
            }
        }

        /// <summary>Where the drum is while she hasn't got it, which way it rolls, and how far it has come on that way (m).</summary>
        public Vector2 DrumPlace => _drumFrom + DrumWay * DrumGone;
        public Vector2 DrumWay => (LeapsTo - _drumFrom).normalized;
        public float DrumGone => DrumRolls * Mathf.Clamp01((float)(Leapt - 3d) / 3f);

        /// <summary>It stops right before her.</summary>
        float DrumRolls => Mathf.Max(0f, Vector2.Distance(LeapsTo, _drumFrom) - DrumBefore);

        void StartLeap(int beat)
        {
            _leapFrom = beat;
            _sinceLeap = 0d;
            _leapStart = Position;
            _drumFrom = _middle + Vector2.ClampMagnitude(Position + Facing * DrumBefore - _middle, _radius - _config.Edge);
            _rolledOver.Clear();
            AimLeap(float.MaxValue);
            _cues.Add(new DrumCue(DrumTake.Mount, beat, beat + 1));
            _cues.Add(new DrumCue(DrumTake.Perch, beat + 1, beat + 2));
            _cues.Add(new DrumCue(DrumTake.Leap, beat + 2, beat + 4));
            _cues.Add(new DrumCue(DrumTake.Catch, beat + 4, beat + 6));
            _end = beat + 7;
        }

        /// <summary>Onto them, or past them when they are too near for a jump; and never off her ground.</summary>
        void AimLeap(float step)
        {
            Vector2 off = TargetAt - _drumFrom, way = off.sqrMagnitude > 0.04f ? off.normalized : Facing;
            Vector2 to = _drumFrom + way * Mathf.Clamp(off.magnitude, _config.LeapLeast, _config.LeapMost);
            to = _middle + Vector2.ClampMagnitude(to - _middle, _radius - _config.Edge - 0.5f);
            if (Vector2.Distance(to, _drumFrom) < _config.LeapLeast * 0.8f)
            {
                // The edge is there: over the middle to the other side.
                to = _drumFrom + (_middle - _drumFrom).normalized * _config.LeapLeast;
            }

            LeapsTo = Vector2.MoveTowards(LeapsTo, to, step);
        }

        void Fly(double now)
        {
            double leapt = now - _leapFrom;
            if (leapt < 1d)
            {
                Position = Vector2.Lerp(_leapStart, _drumFrom, Mathf.SmoothStep(0f, 1f, (float)((leapt - SetDownAt) / (1d - SetDownAt))));
            }
            else
            {
                Position = Vector2.Lerp(_drumFrom, LeapsTo, (float)(leapt - 2d) / 2f);
            }
        }

        /// <summary>She sees where they run until she is half way.</summary>
        void BendLeap(float deltaTime)
        {
            if (Leaps && Leapt < 3d && _target >= 0)
            {
                AimLeap(LeapBends * deltaTime);
            }
        }

        void RollDrum()
        {
            if (!IsBare || Leapt < 3d)
            {
                return;
            }

            foreach (BossTarget target in _targets)
            {
                Vector2 off = Flat(target) - DrumPlace;
                float along = Vector2.Dot(off, DrumWay), aside = Vector2.Dot(off, RightOf(DrumWay));
                if (target.Alive && target.Position.y < _config.DrumTop * 0.6f && Mathf.Abs(along) <= _config.DrumWide.y && Mathf.Abs(aside) <= _config.DrumWide.x && _rolledOver.Add(target.Id))
                {
                    _strikes.Add(new DrumStrike(target.Id, DrumBlow.Drum, (DrumWay + RightOf(DrumWay) * (aside < 0f ? -0.8f : 0.8f)).normalized, DrumPlace));
                }
            }
        }

        /// <summary>How soon the drum rolls over somebody who stays there (s), -1 for not at all.</summary>
        float TimeToDrum(BossTarget player)
        {
            if (!IsBare || Leapt < 2d || DrumRolls < 0.1f || _rolledOver.Contains(player.Id))
            {
                return -1f;
            }

            Vector2 off = Flat(player) - _drumFrom;
            float along = Vector2.Dot(off, DrumWay), aside = Vector2.Dot(off, RightOf(DrumWay)), front = along - _config.DrumWide.y;
            if (Mathf.Abs(aside) > _config.DrumWide.x || front > DrumRolls || along + _config.DrumWide.y < DrumGone)
            {
                return -1f;
            }

            return Mathf.Max(0.01f, Clock.Until(_leapFrom + 3d + 3d * Mathf.Max(0f, front) / DrumRolls));
        }
    }
}
