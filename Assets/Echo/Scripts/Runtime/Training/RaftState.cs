using UnityEngine;

namespace Echo.Training
{
    public enum RaftPhase
    {
        /// <summary>At the near end.</summary>
        Here,
        Leaving,
        Going,
        There,
        Returning,
    }

    /// <summary>
    /// A raft over the ravine: one that is called crosses, rests over there and comes back by itself; one that isn't goes to and fro
    /// for ever.
    /// </summary>
    public sealed class RaftState
    {
        readonly bool _isCalled;
        readonly float _waits;
        readonly float _crosses;
        readonly float _rests;
        float _time;

        /// <param name="isCalled">It goes only when it is called.</param>
        /// <param name="waits">After the call, or at the near end (s).</param>
        /// <param name="rests">At the far end (s).</param>
        public RaftState(bool isCalled, float waits, float crosses, float rests)
        {
            _isCalled = isCalled;
            _waits = Mathf.Max(0f, waits);
            _crosses = Mathf.Max(0.05f, crosses);
            _rests = Mathf.Max(0f, rests);
            Phase = isCalled ? RaftPhase.Here : RaftPhase.Leaving;
        }

        public RaftPhase Phase { get; private set; }

        /// <summary>0 at the near end, 1 at the far one; it starts and stops softly.</summary>
        public float Share
        {
            get
            {
                float t = Mathf.Clamp01(_time / _crosses);
                float eased = t * t * (3f - 2f * t);
                return Phase == RaftPhase.Going ? eased : Phase == RaftPhase.Returning ? 1f - eased : Phase == RaftPhase.There ? 1f : 0f;
            }
        }

        /// <summary>True if it goes because of this.</summary>
        public bool Call()
        {
            if (!_isCalled || Phase != RaftPhase.Here)
            {
                return false;
            }

            Next(RaftPhase.Leaving);
            return true;
        }

        /// <returns>True on the step on which it sets off or arrives.</returns>
        public bool Tick(float deltaTime)
        {
            if (Phase == RaftPhase.Here)
            {
                return false;
            }

            _time += deltaTime;
            float whole = Phase == RaftPhase.Leaving ? _waits : Phase == RaftPhase.There ? _rests : _crosses;
            if (_time < whole)
            {
                return false;
            }

            Next(Phase == RaftPhase.Leaving ? RaftPhase.Going : Phase == RaftPhase.Going ? RaftPhase.There
                : Phase == RaftPhase.There ? RaftPhase.Returning : _isCalled ? RaftPhase.Here : RaftPhase.Leaving);
            return true;
        }

        void Next(RaftPhase phase)
        {
            Phase = phase;
            _time = 0f;
        }
    }
}
