using System;

namespace Echo.Greenwood
{
    /// <summary>
    /// Engine-independent rules of the log pond: rafts drift down in lanes, every other lane half a gap behind. While somebody holds
    /// a lever, and a little after, the drift dies down: always at a place where the closed boom has rafts on both sides of it and
    /// none under it.
    /// </summary>
    public sealed class LogDrift
    {
        readonly float _speed, _change, _length, _gap, _rest;
        float _left;

        /// <param name="perLane">Rafts in each lane.</param>
        /// <param name="gap">From one raft of a lane to the next (m).</param>
        /// <param name="rest">How far down its lane a raft may come to lie, give or take any number of half gaps (m).</param>
        public LogDrift(int perLane, float gap, float rest, float speed, float change)
        {
            _gap = gap;
            _length = perLane * gap;
            _rest = rest;
            _speed = Math.Max(0.01f, speed);
            _change = Math.Max(0.01f, change);
            Speed = _speed;
        }

        /// <summary>Total loop distance of a lane (m).</summary>
        public float Length => _length;

        /// <summary>How far everything has come since the beginning (m).</summary>
        public float Travel { get; private set; }

        /// <summary>m/s, now.</summary>
        public float Speed { get; private set; }

        /// <summary>The boom is wanted shut.</summary>
        public bool IsHeld => _left > 0f;

        /// <summary>Nothing moves.</summary>
        public bool IsStill { get; private set; }

        /// <summary>How far a raft still drifts until it lies (m), while the boom is wanted shut.</summary>
        public float Left
        {
            get
            {
                float half = _gap / 2f, past = (Travel - _rest) % half;
                past = past < 0f ? past + half : past;
                return past < 1e-3f ? 0f : half - past;
            }
        }

        /// <summary>How far down its lane a raft is (m).</summary>
        public float Along(int lane, int raft) => (Travel + raft * _gap + (lane % 2 == 0 ? 0f : _gap / 2f)) % _length;

        /// <param name="held">Somebody is at a lever.</param>
        /// <param name="hold">How long the boom stays shut without anybody (s).</param>
        public void Tick(float deltaTime, bool held, float hold)
        {
            _left = held ? Math.Max(hold, deltaTime) : Math.Max(0f, _left - deltaTime);
            if (!IsHeld)
            {
                IsStill = false;
                Speed = Math.Min(_speed, Speed + _change * deltaTime);
                Travel += Speed * deltaTime;
                return;
            }

            if (IsStill)
            {
                return;
            }

            // As fast as still lets it stop there, but it never quite stands before.
            float left = Left;
            Speed = Math.Min(Speed + _change * deltaTime, Math.Min(_speed, Math.Max(0.25f, (float)Math.Sqrt(2f * _change * left))));
            float step = Speed * deltaTime;
            if (step >= left)
            {
                Travel += left;
                Speed = 0f;
                IsStill = true;
                return;
            }

            Travel += step;
        }
    }
}
