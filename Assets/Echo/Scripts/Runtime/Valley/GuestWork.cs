using UnityEngine;

namespace Echo.Valley
{
    /// <summary>Somebody has to stand where the guest stood until the baker has given the bread away. Share runs from 0 to 1.</summary>
    public sealed class GuestWork
    {
        readonly ValleyConfig _config;
        float _left;

        public GuestWork(ValleyConfig config) => _config = config;

        public float Share { get; private set; }
        public bool Done { get; private set; }

        /// <summary>Somebody stands there now, or did a moment ago.</summary>
        public bool Waits => Share > 0f && !Done;

        /// <summary>The bread was given away long ago.</summary>
        public void Finish()
        {
            Share = 1f;
            Done = true;
        }

        public void Tick(float dt, bool somebody, bool alone) => Tick(dt, somebody, alone ? _config.GuestTimeAlone : _config.GuestTime);

        /// <param name="time">So long somebody has to stand there (s).</param>
        public void Tick(float dt, bool somebody, float time)
        {
            if (Done)
            {
                return;
            }

            float pace = 1f / Mathf.Max(0.01f, time);
            _left = somebody ? 0f : _left + dt;
            if (somebody)
            {
                Share = Mathf.Min(1f, Share + pace * dt);
                Done = Share >= 1f;
            }
            else if (_left > _config.GuestGrace)
            {
                Share = Mathf.Max(0f, Share - pace * _config.GuestLoss * dt);
            }
        }
    }
}
