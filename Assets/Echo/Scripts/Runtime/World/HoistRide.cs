using System;

namespace Echo.World
{
    public enum HoistPhase
    {
        /// <summary>Its drive lacks a gear.</summary>
        Idle,
        Below,
        Climbing,
        Above,

        /// <summary>Nobody is on it: it goes back down.</summary>
        Sinking,
    }

    /// <summary>The cargo hoist up to the kiln court, engine-free. It goes once everybody is on it, and drags while enemies stand on it.</summary>
    public sealed class HoistRide
    {
        /// <summary>Empty for this long on its way up, it goes back (s), this many times as fast.</summary>
        const float EmptyPatience = 2.5f, SinkShare = 3f;

        readonly float _length;
        readonly float _speed;
        readonly float _hold;
        float _wait;

        public HoistRide(float length, float speed, float hold)
        {
            _length = length;
            _speed = speed;
            _hold = hold;
        }

        public HoistPhase Phase { get; private set; } = HoistPhase.Idle;

        /// <summary>How far up the track it is (m), and as a share of it.</summary>
        public float Distance { get; private set; }
        public float Share => Distance / _length;

        /// <summary>What is left of its speed while enemies stand on it.</summary>
        public float CrowdedShare { get; set; } = 0.3f;

        /// <summary>The gear is in: it can go.</summary>
        public void Start()
        {
            if (Phase == HoistPhase.Idle)
            {
                Enter(HoistPhase.Below);
            }
        }

        /// <summary>It was ridden up long ago.</summary>
        public void StandAbove()
        {
            Distance = _length;
            Enter(HoistPhase.Above);
        }

        /// <param name="wantedBelow">Somebody stands at its foot.</param>
        /// <returns>How far it moved (m); below 0 down.</returns>
        public float Tick(int aboard, int living, int enemies, bool wantedBelow, float deltaTime)
        {
            float before = Distance;
            switch (Phase)
            {
                case HoistPhase.Below:
                    _wait = living > 0 && aboard == living ? _wait + deltaTime : 0f;
                    if (_wait > 0f && _wait >= _hold)
                    {
                        Enter(HoistPhase.Climbing);
                    }

                    break;

                case HoistPhase.Climbing:
                    _wait = aboard == 0 ? _wait + deltaTime : 0f;
                    if (_wait >= EmptyPatience)
                    {
                        Enter(HoistPhase.Sinking);
                        break;
                    }

                    Distance = Math.Min(_length, Distance + _speed * (enemies > 0 ? CrowdedShare : 1f) * deltaTime);
                    if (Distance >= _length)
                    {
                        Enter(HoistPhase.Above);
                    }

                    break;

                case HoistPhase.Above:
                    if (aboard == 0 && wantedBelow)
                    {
                        Enter(HoistPhase.Sinking);
                    }

                    break;

                case HoistPhase.Sinking:
                    Distance = Math.Max(0f, Distance - _speed * SinkShare * deltaTime);
                    if (Distance <= 0f)
                    {
                        Enter(HoistPhase.Below);
                    }

                    break;
            }

            return Distance - before;
        }

        void Enter(HoistPhase phase)
        {
            Phase = phase;
            _wait = 0f;
        }
    }
}
