using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// How long somebody is dazed by a bell, and how long no other bell can do it to them again. Engine-free for tests.
    /// </summary>
    public sealed class Daze
    {
        float _left;
        float _rest;

        public bool IsOn => _left > 0f;

        /// <summary>Neither dazed nor just over it.</summary>
        public bool MayBegin => _left <= 0f && _rest <= 0f;

        /// <param name="time">How long it lasts (s).</param>
        /// <param name="rest">How long they are safe from the next one after that (s).</param>
        /// <returns>False if they are still safe: nothing happens.</returns>
        public bool Begin(float time, float rest)
        {
            if (!MayBegin)
            {
                return false;
            }

            _left = time;
            _rest = rest;
            return true;
        }

        /// <summary>Something ended it early. They are safe from the next one all the same.</summary>
        public void End() => _left = 0f;

        public void Tick(float deltaTime)
        {
            if (_left > 0f)
            {
                _left = Mathf.Max(0f, _left - deltaTime);
                return;
            }

            _rest = Mathf.Max(0f, _rest - deltaTime);
        }
    }
}
