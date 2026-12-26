using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// How long the camera looks away from the players, and how far it has gone over. It comes back early when they show that they
    /// want to go on; a look they haven't seen before stands for a while first. Something seen before is over quickly.
    /// </summary>
    public sealed class CameraLook
    {
        /// <summary>A new look can't be ended before this (s).</summary>
        public const float NewHolds = 2f;

        /// <summary>One already seen takes this long at most (s), and can be ended as soon as it is there.</summary>
        public const float SeenLasts = 1.2f, SeenHolds = 0.3f;

        /// <summary>Somebody who has pushed the stick this long means it (s).</summary>
        public const float Means = 0.25f;

        // It goes over and comes back in these shares of the time, but is never slower than this at coming back (s).
        const float Over = 0.22f, Back = 0.28f, SlowestBack = 0.45f;

        readonly float _lasts, _holds, _goes, _comes;
        float _time;
        float _moved;

        public CameraLook(float lasts, bool seen)
        {
            _lasts = seen ? Mathf.Min(lasts, SeenLasts) : lasts;
            _holds = Mathf.Min(seen ? SeenHolds : NewHolds, _lasts);
            _goes = _lasts * Over;
            _comes = Mathf.Min(_lasts * Back, SlowestBack);
        }

        public bool IsOver => _time >= _lasts;

        /// <summary>0: with the players. 1: all the way over.</summary>
        public float Share => Mathf.SmoothStep(0f, 1f, Mathf.Min(_time / _goes, (_lasts - _time) / _comes));

        /// <param name="moves">A player clearly walks.</param>
        /// <param name="acts">A player strikes or dodges.</param>
        public void Tick(float dt, bool moves, bool acts)
        {
            _time += dt;
            if (_time < _holds)
            {
                return;
            }

            _moved = moves ? _moved + dt : 0f;
            if (acts || _moved >= Means)
            {
                _time = Mathf.Max(_time, _lasts - _comes);
            }
        }
    }
}
