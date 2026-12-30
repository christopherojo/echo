using System;
using Echo.Combat;

namespace Echo.Tutorial
{
    public enum DoorAnswer
    {
        /// <summary>It is open already.</summary>
        Nothing,

        /// <summary>Another blow than the one it wants: it swings a little, and stays shut.</summary>
        Wrong,
        Opens,
    }

    /// <summary>
    /// A thing in the way that opens to one of the guard's moves and to no other, however hard. It can be tried again at once, as
    /// often as one likes, and once open it stays open.
    /// </summary>
    public sealed class MoveDoorState
    {
        readonly float _clearAfter;
        readonly float _nudgeTime;
        readonly float _swings;
        float _sinceNudge = float.PositiveInfinity;

        /// <param name="clearAfter">How long after the blow one can walk through (s).</param>
        /// <param name="nudgeTime">How long it swings under a wrong blow (s).</param>
        /// <param name="swings">How often it swings there and back in that time.</param>
        public MoveDoorState(GuardMove needs, float clearAfter, float nudgeTime, float swings)
        {
            Needs = needs;
            _clearAfter = Math.Max(0f, clearAfter);
            _nudgeTime = Math.Max(0.05f, nudgeTime);
            _swings = swings;
        }

        public GuardMove Needs { get; }
        public bool IsOpen { get; private set; }
        public bool WayClear => IsOpen && SinceOpened >= _clearAfter;

        /// <summary>Seconds since the right blow.</summary>
        public float SinceOpened { get; private set; }

        /// <summary>How far a wrong blow has it swung just now, from -1 to 1; it dies away.</summary>
        public float Nudge
        {
            get
            {
                float t = _sinceNudge / _nudgeTime;
                return t >= 1f ? 0f : (float)Math.Sin(t * _swings * 2.0 * Math.PI) * (1f - t) * (1f - t);
            }
        }

        public DoorAnswer Strike(in HitInfo hit)
        {
            if (IsOpen)
            {
                return DoorAnswer.Nothing;
            }

            if (!MoveLedger.TryName(hit, out GuardMove move) || move != Needs)
            {
                _sinceNudge = 0f;
                return DoorAnswer.Wrong;
            }

            Open();
            return DoorAnswer.Opens;
        }

        /// <summary>It opens now, whatever struck it.</summary>
        public void Open()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                SinceOpened = 0f;
            }
        }

        /// <summary>Open, and long since.</summary>
        public void Finish()
        {
            IsOpen = true;
            SinceOpened = 3600f;
        }

        public void Tick(float deltaTime)
        {
            _sinceNudge += deltaTime;
            if (IsOpen)
            {
                SinceOpened += deltaTime;
            }
        }

        /// <summary>How much of its way a piece has gone, 0 to 1: gathering speed like something let go, or off and to rest.</summary>
        public static float Part(float since, float after, float time, bool falls)
        {
            float t = Math.Max(0f, Math.Min(1f, (since - after) / Math.Max(0.01f, time)));
            return falls ? t * t : t * t * (3f - 2f * t);
        }
    }
}
