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
        Dead,
    }

    /// <summary>
    /// Engine-independent Snarebloom: it trembles when somebody is on it, snaps, and holds whoever is in it until they are cut free,
    /// tear loose as its light flares, or it lets go by itself. Whoever runs it asks for <see cref="SnapsThisTick"/> and answers with <see cref="Catch"/>.
    /// </summary>
    public sealed class SnarebloomBrain
    {
        /// <summary>The share of the snap after which the petals meet, and after which one that caught nothing gives up.</summary>
        const float Meets = 0.417f, GivesUp = 0.72f;

        /// <summary>The share of lying down again during which its light is still bare.</summary>
        const float StillBare = 0.4f;

        readonly SnarebloomConfig _config;
        float _held;
        float _drain;
        float _rest;
        int _cuts;
        int _lostFlare;
        bool _snapped;

        public SnarebloomBrain(SnarebloomConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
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

        /// <param name="nearby">Somebody stands on it or close by.</param>
        /// <param name="maySnap">No other one has hold of anybody.</param>
        public void Tick(float deltaTime, bool nearby, bool maySnap)
        {
            SnapsThisTick = false;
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

                    return;

                case SnareState.Tremble:
                    if (!maySnap)
                    {
                        Enter(SnareState.Closed);
                    }
                    else if (Time >= _config.TrembleTime)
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
