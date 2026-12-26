using System;
using UnityEngine;

namespace Echo.World
{
    public enum LiftPhase
    {
        AtBottom,
        Rising,
        AtTop,
        Sinking,
    }

    /// <summary>
    /// When a lift moves. It leaves once everybody living has stood on it for a moment, and after arriving it waits until
    /// they have all stepped off. Whoever already waits at the end it is going to isn't left behind, so a party split
    /// between the two ends can meet again. Once somebody has ridden it up from the bottom it also comes when called from
    /// the other end; until then nobody at the top can call it. Engine-free for tests.
    /// </summary>
    public sealed class LiftRide
    {
        readonly float _height;
        readonly float _speed;
        readonly float _hold;
        float _held;
        bool _mustEmpty;
        bool _called;

        /// <param name="height">From the bottom to the top (m).</param>
        /// <param name="speed">Metres per second.</param>
        /// <param name="hold">How long everyone must be aboard, or somebody must wait at the other end (s).</param>
        public LiftRide(float height, float speed, float hold)
        {
            _height = height > 0f ? height : throw new ArgumentOutOfRangeException(nameof(height));
            _speed = speed > 0f ? speed : throw new ArgumentOutOfRangeException(nameof(speed));
            _hold = hold;
        }

        public LiftPhase Phase { get; private set; } = LiftPhase.AtBottom;

        /// <summary>Above the bottom (m).</summary>
        public float Height { get; private set; }

        public bool IsMoving => Phase == LiftPhase.Rising || Phase == LiftPhase.Sinking;

        /// <summary>Somebody has ridden it up from the bottom: from now on it can be called.</summary>
        public bool Opened { get; private set; }

        /// <summary>It has been ridden before, and rests at this end.</summary>
        public void Restore(bool atTop)
        {
            Opened = true;
            Phase = atTop ? LiftPhase.AtTop : LiftPhase.AtBottom;
            Height = atTop ? _height : 0f;
        }

        /// <summary>Advances the lift. Returns how far it went this tick (m, up is positive).</summary>
        /// <param name="aboard">Living players standing on it.</param>
        /// <param name="living">Living players, aboard or not.</param>
        /// <param name="waitingAtTop">Living players waiting at the top.</param>
        /// <param name="waitingAtBottom">Living players waiting at the bottom.</param>
        public float Tick(int aboard, int living, int waitingAtTop, int waitingAtBottom, float deltaTime)
        {
            if (IsMoving)
            {
                return Travel(aboard, deltaTime);
            }

            _mustEmpty &= aboard > 0;
            bool low = Phase == LiftPhase.AtBottom;
            int there = low ? waitingAtTop : waitingAtBottom;
            int here = low ? waitingAtBottom : waitingAtTop;
            bool everyone = aboard > 0 && aboard + there >= living && !_mustEmpty;

            // Having come for somebody, it stays for them rather than going straight back to the next caller.
            bool called = Opened && aboard == 0 && there > 0 && !(_called && here > 0);
            _held = everyone || called ? _held + deltaTime : 0f;
            if (_held == 0f || _held < _hold)
            {
                return 0f;
            }

            _held = 0f;
            _called = called;
            Phase = low ? LiftPhase.Rising : LiftPhase.Sinking;
            return Travel(aboard, deltaTime);
        }

        float Travel(int aboard, float deltaTime)
        {
            bool up = Phase == LiftPhase.Rising;
            float end = up ? _height : 0f;
            float before = Height;
            Height = Mathf.MoveTowards(Height, end, _speed * deltaTime);
            if (Height == end)
            {
                Phase = up ? LiftPhase.AtTop : LiftPhase.AtBottom;
                Opened |= up;
                _mustEmpty = aboard > 0;
            }

            return Height - before;
        }
    }
}
