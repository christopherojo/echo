using System;
using UnityEngine;

namespace Echo.Enemies
{
    public enum SnareState
    {
        /// <summary>One of the paving stones, as far as anybody can see. Nothing hurts it.</summary>
        Closed,
        Tremble,
        Snap,

        /// <summary>It has somebody by the leg.</summary>
        Hold,

        /// <summary>Unfolded, its light bare.</summary>
        Open,
        Close,

        /// <summary>It sinks into the earth.</summary>
        Dig,

        /// <summary>On its way below the ground, which heaves over it. Only a plunging smash reaches it there.</summary>
        Under,

        /// <summary>It comes up again as one of the stones.</summary>
        Rise,
        Dead,
    }

    /// <summary>
    /// Engine-independent Snarebloom: it feels who is about to run over it, trembles, snaps, and holds whoever is in it until they are cut
    /// free, tear loose as its light flares, or it lets go by itself. A plunging smash bursts it open whatever it does. Afterwards, and when
    /// nobody has come by for a while, it digs itself in and comes up elsewhere. Whoever runs it asks for <see cref="SnapsThisTick"/> and
    /// <see cref="DigsThisTick"/> and answers with <see cref="Catch"/> and <see cref="GoUnder"/>.
    /// </summary>
    public sealed class SnarebloomBrain
    {
        /// <summary>The share of the snap after which the petals meet, and after which one that caught nothing gives up.</summary>
        const float Meets = 0.417f, GivesUp = 0.72f;

        /// <summary>The share of lying down again during which its light is still bare.</summary>
        const float StillBare = 0.4f;

        /// <summary>It only springs at whoever will be this near its middle, as a share of what it can reach: at the rim they are let go by.</summary>
        const float Surely = 0.6f;

        /// <summary>Below the ground at least so long (s), even if it finds no other place.</summary>
        const float LeastUnder = 0.35f;

        readonly SnarebloomConfig _config;
        float _held;
        float _drain;
        float _rest;
        int _cuts;
        int _lostFlare;
        float _under;
        bool _snapped;

        public SnarebloomBrain(SnarebloomConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Patience = config.Patience;
        }

        public SnareState State { get; private set; } = SnareState.Closed;

        /// <summary>Seconds in this state.</summary>
        public float Time { get; private set; }

        /// <summary>It has somebody. That begins in the middle of the snap.</summary>
        public bool IsHolding { get; private set; }

        /// <summary>How long this opening lasts (s).</summary>
        public float OpenFor { get; private set; }

        /// <summary>True on the tick the petals meet.</summary>
        public bool SnapsThisTick { get; private set; }

        /// <summary>True on the tick it begins to dig: now a place to go to can be found for it.</summary>
        public bool DigsThisTick { get; private set; }

        /// <summary>How long it lies waiting before it tries another place (s).</summary>
        public float Patience { get; set; }

        /// <summary>It trembles this long before it snaps (s), and from the first tremble to the bite it takes this long.</summary>
        public float Trembles => Together ? _config.TrembleTime : _config.TrembleTimeAlone;
        public float ToBite => Trembles + _config.SnapTime * Meets;

        /// <summary>Until its petals meet (s), for the sign to parry; 0 while it isn't about to snap.</summary>
        public float ToSnap => State == SnareState.Tremble ? ToBite - Time : State == SnareState.Snap && !_snapped ? Mathf.Max(0f, _config.SnapTime * Meets - Time) : 0f;

        /// <summary>How far it has come below the ground (0 to 1).</summary>
        public float Way => State == SnareState.Under ? Mathf.Clamp01(Time / _under) : 0f;

        /// <summary>Only a stone or less than that can be seen of it, and blows go over it.</summary>
        public bool IsBuried => State == SnareState.Dig || State == SnareState.Under || State == SnareState.Rise;

        /// <summary>How often it has bitten into its prisoner this tick.</summary>
        public int BitesThisTick { get; private set; }

        /// <summary>A partner is on their feet: its prisoner alone has less time to tear loose.</summary>
        public bool Together { get; set; }

        /// <summary>Its light is bare.</summary>
        public bool CanBeHurt => State == SnareState.Hold || State == SnareState.Open || State == SnareState.Snap && _snapped
            || State == SnareState.Close && Time < _config.CloseTime * StillBare;

        float Window => _config.FlareTime * (Together ? _config.FlareShareTogether : 1f);

        /// <summary>Now is the moment to tear loose.</summary>
        public bool Flares => IsHolding && _held >= _config.FlareEvery && SinceFlare < Window;

        /// <summary>Seconds since its light last began to flare, or would have; and until it does so again.</summary>
        float SinceFlare => _held - Cycle * _config.FlareEvery;
        public float ToFlare => IsHolding ? _config.FlareEvery - SinceFlare : float.PositiveInfinity;

        /// <summary>How far through the flare it is, 0 to 1.</summary>
        public float FlareProgress => Flares ? SinceFlare / Mathf.Max(0.01f, Window) : 0f;

        /// <summary>The coming flare (or this one) is no use: its prisoner has struggled at the wrong time.</summary>
        public bool FlareLost => IsHolding && _lostFlare >= (Flares ? Cycle : Cycle + 1);

        int Cycle => Mathf.FloorToInt(_held / _config.FlareEvery);

        /// <summary>Whether it springs at somebody: they stand on it, or will be over it when its petals meet. Never at whoever has only just landed.</summary>
        /// <param name="off">Where they are, from its middle (x, z).</param>
        /// <param name="onTheGround">For how long they have had their feet on the ground (s); 0 in the air.</param>
        public bool Feels(Vector2 off, Vector2 velocity, float onTheGround)
        {
            float far = off.magnitude;
            if (onTheGround < _config.LandingGrace || far > _config.SenseRadius)
            {
                return false;
            }

            return far <= _config.WakeRadius || (off + velocity * ToBite).magnitude <= _config.GrabRadius * Surely;
        }

        /// <summary>
        /// How good a place is to come up at (more is better), or below 0 if it would be unfair: too near somebody, or where they will be
        /// before it has settled. Best is a little ahead of where somebody is going.
        /// </summary>
        /// <param name="off">Where they are, from that place (x, z).</param>
        public static float Worth(SnarebloomConfig config, Vector2 off, Vector2 velocity)
        {
            float soon = (off + velocity * config.RiseTime).magnitude;
            return Mathf.Min(off.magnitude, soon) < config.ClearOf ? -1f : 1f / (1f + (off + velocity * Ahead).magnitude);
        }

        /// <summary>It would like to lie where somebody is in so many seconds.</summary>
        const float Ahead = 1.4f;

        /// <param name="nearby">Somebody stands on it or is about to (<see cref="Feels"/>).</param>
        /// <param name="maySnap">No other one has hold of anybody.</param>
        /// <param name="wanders">The party is about: it is worth its while to look for a better place.</param>
        /// <param name="clear">Nobody stands where it wants to come up.</param>
        public void Tick(float deltaTime, bool nearby, bool maySnap, bool wanders = false, bool clear = true)
        {
            SnapsThisTick = DigsThisTick = false;
            BitesThisTick = 0;
            Time += deltaTime;
            if (IsHolding && !Hold(deltaTime))
            {
                return;
            }

            switch (State)
            {
                case SnareState.Closed:
                    _rest -= deltaTime;
                    if (nearby && maySnap && _rest <= 0f)
                    {
                        Enter(SnareState.Tremble);
                    }
                    else if (wanders && maySnap && Time >= Patience)
                    {
                        Dig();
                    }

                    return;

                case SnareState.Tremble:
                    if (!maySnap)
                    {
                        Enter(SnareState.Closed);
                    }
                    else if (Time >= Trembles)
                    {
                        _snapped = false;
                        Enter(SnareState.Snap);
                    }

                    return;

                case SnareState.Snap:
                    if (!_snapped && Time >= _config.SnapTime * Meets)
                    {
                        _snapped = true;
                        SnapsThisTick = true;
                    }
                    else if (IsHolding && Time >= _config.SnapTime)
                    {
                        Enter(SnareState.Hold);
                    }
                    else if (_snapped && !IsHolding && Time >= _config.SnapTime * GivesUp)
                    {
                        Open(_config.TiredTime);
                    }

                    return;

                case SnareState.Open:
                    if (Time >= OpenFor)
                    {
                        Enter(SnareState.Close);
                    }

                    return;

                case SnareState.Close:
                    if (Time >= _config.CloseTime)
                    {
                        Dig();
                    }

                    return;

                case SnareState.Dig:
                    if (Time >= _config.DigTime)
                    {
                        Enter(SnareState.Under);
                    }

                    return;

                case SnareState.Under:
                    if (Time >= _under && clear)
                    {
                        Enter(SnareState.Rise);
                    }

                    return;

                case SnareState.Rise:
                    if (Time >= _config.RiseTime)
                    {
                        _rest = _config.RestTime;
                        Enter(SnareState.Closed);
                    }

                    return;
            }
        }

        /// <returns>False once it has let go.</returns>
        bool Hold(float deltaTime)
        {
            _held += deltaTime;
            for (_drain += deltaTime; _drain >= _config.DrainInterval; _drain -= _config.DrainInterval)
            {
                BitesThisTick++;
            }

            if (_held < _config.HoldTime)
            {
                return true;
            }

            LetGo();
            return false;
        }

        /// <summary>Somebody was in it when the petals met.</summary>
        public void Catch()
        {
            if (State == SnareState.Snap)
            {
                IsHolding = true;
                _held = _drain = 0f;
                _cuts = _lostFlare = 0;
            }
        }

        /// <summary>A blow from outside. Enough of them cut its prisoner free.</summary>
        /// <returns>True if this one did.</returns>
        public bool Cut(bool heavy)
        {
            if (!IsHolding)
            {
                return false;
            }

            _cuts += heavy ? _config.BlowsToFree : 1;
            if (_cuts < _config.BlowsToFree)
            {
                return false;
            }

            LetGo();
            return true;
        }

        /// <summary>Its prisoner pulls. In the flare that tears them loose, otherwise the next flare is lost to them.</summary>
        /// <returns>True if they are loose.</returns>
        public bool Struggle()
        {
            if (!IsHolding)
            {
                return false;
            }

            if (!Flares)
            {
                _lostFlare = Cycle + 1;
                return false;
            }

            if (FlareLost)
            {
                return false;
            }

            LetGo();
            return true;
        }

        /// <summary>It has found a place to come up at: so long it will be on its way (s).</summary>
        public void GoUnder(float time) => _under = Mathf.Max(LeastUnder, time);

        /// <summary>A plunging smash came down on it. Shut, buried or about to snap, it bursts open.</summary>
        /// <returns>True if it did.</returns>
        public bool Burst()
        {
            if (IsHolding || CanBeHurt || State == SnareState.Dead)
            {
                return false;
            }

            Open(_config.BurstOpenTime);
            return true;
        }

        /// <summary>It has nobody any more, for whatever reason, and lies open.</summary>
        public void LetGo()
        {
            if (IsHolding)
            {
                Open(_config.FreedOpenTime);
            }
        }

        public void Kill()
        {
            IsHolding = false;
            Enter(SnareState.Dead);
        }

        void Dig()
        {
            _under = LeastUnder;
            DigsThisTick = true;
            Enter(SnareState.Dig);
        }

        void Open(float time)
        {
            IsHolding = false;
            OpenFor = time;
            Enter(SnareState.Open);
        }

        void Enter(SnareState state)
        {
            State = state;
            Time = 0f;
        }
    }
}
