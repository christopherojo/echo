using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// Whether one player has fallen: further down in one go than anybody drops on purpose, or into the water. A moment later it says
    /// that they are to be put back.
    /// </summary>
    public sealed class FallWatch
    {
        readonly float _fallsFrom;
        readonly float _backAfter;
        float _ground;
        bool _stood;
        float _left;

        /// <param name="fallsFrom">Below where they last stood (m).</param>
        /// <param name="backAfter">From the fall until they are put back (s).</param>
        public FallWatch(float fallsFrom, float backAfter)
        {
            _fallsFrom = fallsFrom;
            _backAfter = Mathf.Max(0f, backAfter);
        }

        /// <summary>They have fallen and are about to be put back.</summary>
        public bool IsFalling { get; private set; }

        /// <param name="height">Of their feet (m).</param>
        /// <param name="drops">A long drop counts here, not only the water.</param>
        /// <returns>True when they are to be put back now.</returns>
        public bool Tick(float deltaTime, float height, bool grounded, bool inWater, bool drops)
        {
            if (IsFalling)
            {
                _left -= deltaTime;
                if (_left > 0f)
                {
                    return false;
                }

                Forget();
                return true;
            }

            if (inWater || (drops && _stood && height < _ground - _fallsFrom))
            {
                IsFalling = true;
                _left = _backAfter;
                return false;
            }

            if (grounded)
            {
                _ground = height;
                _stood = true;
            }

            return false;
        }

        /// <summary>They were put somewhere: what they stood on before no longer matters.</summary>
        public void Forget()
        {
            IsFalling = false;
            _stood = false;
        }
    }
}
