using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A stepping stone. One kind goes down a little after somebody stepped on it; the other lies under the water until it is
    /// called, and goes down again when its time is over. Both tremble before they sink.
    /// </summary>
    public sealed class StoneState
    {
        /// <summary>It trembles this long before it goes, or as long as it holds if that is shorter (s).</summary>
        const float Trembles = 0.9f;

        readonly bool _isCalled;
        readonly float _holds;
        readonly float _sinks;
        readonly float _under;
        readonly float _rises;
        float _left;
        bool _leaves;
        float _below;

        /// <param name="isCalled">It lies under the water and comes up only when it is called.</param>
        /// <param name="holds">So long under somebody, or after the call (s).</param>
        /// <param name="under">So long does one that is not called stay down (s).</param>
        public StoneState(bool isCalled, float holds, float sinks, float under, float rises)
        {
            _isCalled = isCalled;
            _holds = Mathf.Max(0f, holds);
            _sinks = Mathf.Max(0.05f, sinks);
            _under = Mathf.Max(0f, under);
            _rises = Mathf.Max(0.05f, rises);
            Down = isCalled ? 1f : 0f;
        }

        /// <summary>0 up, 1 under the water.</summary>
        public float Down { get; private set; }

        public bool IsUp => Down <= 0f;

        /// <summary>How hard it trembles, 0 to 1: about to go.</summary>
        public float Tremble { get; private set; }

        /// <summary>What is left before it goes (s); 0 if it isn't about to.</summary>
        public float Left => _leaves ? 0f : _left;

        /// <summary>It comes up, or stays up for another while.</summary>
        public void Call()
        {
            if (_isCalled)
            {
                _left = _holds;
                _leaves = false;
            }
        }

        public void Tick(float deltaTime, bool stoodOn)
        {
            if (_isCalled)
            {
                TickCalled(deltaTime);
            }
            else
            {
                TickTrodden(deltaTime, stoodOn);
            }

            Tremble = !_leaves && _left > 0f && IsUp ? Mathf.Clamp01(1f - _left / Mathf.Max(0.01f, Mathf.Min(Trembles, _holds))) : 0f;
        }

        void TickCalled(float deltaTime)
        {
            _left = Mathf.Max(0f, _left - deltaTime);
            _leaves = _left <= 0f;
            Move(deltaTime, _left > 0f);
        }

        void TickTrodden(float deltaTime, bool stoodOn)
        {
            if (_leaves)
            {
                bool wasUnder = Down >= 1f;
                if (wasUnder)
                {
                    _below += deltaTime;
                }

                if (_below < _under || !wasUnder)
                {
                    Move(deltaTime, up: false);
                    return;
                }

                _leaves = false;
                _left = 0f;
            }

            if (Down > 0f)
            {
                Move(deltaTime, up: true);
                return;
            }

            // Once somebody has set foot on it, it goes, whether they stay or not.
            if (_left <= 0f && stoodOn)
            {
                _left = Mathf.Max(0.01f, _holds);
                return;
            }

            if (_left > 0f)
            {
                _left -= deltaTime;
                if (_left <= 0f)
                {
                    _left = 0f;
                    _leaves = true;
                    _below = 0f;
                }
            }
        }

        void Move(float deltaTime, bool up) => Down = Mathf.MoveTowards(Down, up ? 0f : 1f, deltaTime / (up ? _rises : _sinks));
    }
}
