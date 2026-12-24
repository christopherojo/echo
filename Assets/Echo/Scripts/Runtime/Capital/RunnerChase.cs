using System.Collections.Generic;
using UnityEngine;

namespace Echo.Capital
{
    public enum RunnerState
    {
        Runs,
        AtBay,
        Strikes,
        Open,
        Reels,
        Leaps,
        Held,
    }

    /// <summary>
    /// The runner on the ring of the round bridge. It flees from whoever is nearest and is faster than they are, so it is caught only
    /// between two. Everything is measured in degrees round the ring's middle; <see cref="Way"/> is +1 or -1.
    /// </summary>
    public sealed class RunnerChase
    {
        /// <summary>Somebody on the ring who is after it.</summary>
        public readonly struct Hunter
        {
            public Hunter(float angle, float still)
            {
                Angle = angle;
                Still = still;
            }

            public float Angle { get; }

            /// <summary>Hasn't moved for so long (s).</summary>
            public float Still { get; }
        }

        readonly CapitalConfig _config;
        readonly float _radius;
        float _left;
        float _from;
        float _to;
        float _breath;
        bool _crossed;

        public RunnerChase(CapitalConfig config, float radius, float angle)
        {
            _config = config;
            _radius = radius;
            Angle = angle;
            Coils = config.Coils;
            _breath = config.BreathEvery;
        }

        public RunnerState State { get; private set; }

        public float Angle { get; private set; }

        public int Way { get; private set; } = 1;

        /// <summary>Coils of the root still round the bollard.</summary>
        public int Coils { get; private set; }

        /// <summary>This leap goes straight over the middle and not along the ring.</summary>
        public bool Crosses { get; private set; }

        /// <summary>0 to 1 through the state it is in.</summary>
        public float Share { get; private set; }

        /// <summary>It stands and gets its breath back.</summary>
        public bool Breathes => State == RunnerState.Runs && _breath < 0f;

        /// <summary>A blow does something to it now.</summary>
        public bool CanBeCaught => State == RunnerState.AtBay || State == RunnerState.Strikes || State == RunnerState.Open;

        /// <summary>Metres along the ring from the runner to a place, positive the way the angles grow.</summary>
        public float Along(float angle) => Mathf.DeltaAngle(Angle, angle) * Mathf.Deg2Rad * _radius;

        public void Tick(float dt, IReadOnlyList<Hunter> hunters, bool alone, bool bell)
        {
            if (State == RunnerState.Held)
            {
                return;
            }

            if (State == RunnerState.Runs)
            {
                Run(dt, hunters, alone, bell);
                return;
            }

            float whole = Whole(State);
            _left -= dt;
            Share = whole <= 0f ? 1f : Mathf.Clamp01(1f - _left / whole);
            if (State == RunnerState.Leaps)
            {
                Angle = Mathf.Repeat(Mathf.Lerp(_from, _to, Share), 360f);
            }

            if (_left > 0f)
            {
                return;
            }

            switch (State)
            {
                case RunnerState.AtBay:
                    Enter(RunnerState.Strikes);
                    break;
                case RunnerState.Strikes:
                    Enter(RunnerState.Open);
                    break;
                case RunnerState.Open:
                case RunnerState.Reels:
                    Leap(hunters, false);
                    break;
                default:
                    Enter(RunnerState.Runs);
                    break;
            }
        }

        /// <summary>A blow or a parry reached it.</summary>
        /// <returns>Whether that took a coil off the bollard.</returns>
        public bool Catch()
        {
            if (!CanBeCaught)
            {
                return false;
            }

            Coils--;
            _crossed = false;
            Enter(Coils == 0 ? RunnerState.Held : RunnerState.Reels);
            return true;
        }

        void Run(float dt, IReadOnlyList<Hunter> hunters, bool alone, bool bell)
        {
            float before = float.MaxValue, behind = float.MaxValue, still = 0f;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle) * Way;
                if (along >= 0f && along < before)
                {
                    before = along;
                    still = hunter.Still;
                }
                else if (along < 0f)
                {
                    behind = Mathf.Min(behind, -along);
                }
            }

            _breath -= alone ? dt : 0f;
            if (Breathes)
            {
                Share = Mathf.Clamp01(-_breath / Mathf.Max(0.01f, _config.BreathTime));
                if (Mathf.Min(before, behind) < _config.BayReach * 0.6f)
                {
                    _breath = _config.BreathEvery;
                    Enter(RunnerState.AtBay);
                }
                else if (_breath < -_config.BreathTime)
                {
                    _breath = _config.BreathEvery;
                }

                return;
            }

            int caught = _config.Coils - Coils;
            if (before < _config.BayReach && behind < _config.BayReach)
            {
                if (caught > 0 && still > _config.TooStill)
                {
                    Leap(hunters, false);
                }
                else if (caught > 1 && !_crossed)
                {
                    _crossed = true;
                    Leap(hunters, true);
                }
                else
                {
                    Enter(RunnerState.AtBay);
                }

                return;
            }

            if (before < _config.ShyOf && before < behind)
            {
                Way = -Way;
                (before, behind) = (behind, before);
            }

            float nearest = Mathf.Min(before, behind);
            float speed = nearest > _config.AtEase ? _config.EasySpeed : bell ? _config.RunnerSpeedInBell : _config.RunnerSpeed;
            Angle = Mathf.Repeat(Angle + Way * speed * dt / _radius * Mathf.Rad2Deg, 360f);
            Share = 0f;
        }

        /// <summary>Over the nearest one, or over the middle; and on from there, away from them.</summary>
        void Leap(IReadOnlyList<Hunter> hunters, bool across)
        {
            float nearest = float.MaxValue;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle);
                if (Mathf.Abs(along) < nearest)
                {
                    nearest = Mathf.Abs(along);
                    Way = along >= 0f ? 1 : -1;
                }
            }

            Crosses = across;
            _from = Angle;
            _to = Angle + Way * (across ? 180f : _config.LeapFar / _radius * Mathf.Rad2Deg);
            Enter(RunnerState.Leaps);
        }

        void Enter(RunnerState state)
        {
            State = state;
            Share = 0f;
            _left = Whole(state);
        }

        float Whole(RunnerState state)
        {
            return state switch
            {
                RunnerState.AtBay => _config.BayTime,
                RunnerState.Strikes => 0.25f,
                RunnerState.Open => _config.OpenTime,
                RunnerState.Reels => _config.ReelTime,
                RunnerState.Leaps => Crosses ? _config.LeapTime * 1.8f : _config.LeapTime,
                _ => 0f,
            };
        }
    }
}
