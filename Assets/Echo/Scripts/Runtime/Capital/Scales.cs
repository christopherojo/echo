using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Two squares of the town on one root, like the pans of a pair of scales: the lighter one rises. Behind each hangs a knot that
    /// is only within reach from a risen pan. Whoever wants to leave a pan is let off it: then they come level, whatever stands on them.
    /// </summary>
    public sealed class Scales
    {
        public const int Pans = 2;

        readonly CapitalConfig _config;
        readonly int[] _strands = new int[Pans];
        float _first;
        float _pushed;
        float _levels;

        public Scales(CapitalConfig config)
        {
            _config = config;
            _strands[0] = _strands[1] = config.Strands;
        }

        /// <summary>Both knots are cut: the root lets go, and the pans settle level.</summary>
        public bool IsFree => _strands[0] == 0 && _strands[1] == 0;

        /// <summary>Metres above the level they have in balance.</summary>
        public float Rise(int pan) => pan == 0 ? _first : -_first;

        /// <summary>They come level because somebody wants to leave.</summary>
        public bool LetsOff => _levels > 0f;

        public int Strands(int pan) => _strands[pan];

        public bool Reaches(int pan, bool alone) => Rise(pan) >= (alone ? _config.KnotRiseAlone : _config.KnotRise);

        /// <summary>Both knots were cut long ago, and the pans hang level.</summary>
        public void Finish()
        {
            _strands[0] = _strands[1] = 0;
            _first = 0f;
        }

        /// <param name="leaves">Somebody stands before a way off and pushes toward it.</param>
        public void Tick(float dt, float first, float second, bool leaves = false)
        {
            _pushed = leaves ? _pushed + dt : 0f;
            _levels = leaves && _pushed >= _config.LeaveAfter ? _config.LeaveStays : Mathf.Max(0f, _levels - dt);
            bool settles = IsFree || LetsOff;
            float wanted = settles ? 0f : Mathf.Clamp((second - first) * _config.RisePerWeight, -_config.MostRise, _config.MostRise);
            _first = Mathf.MoveTowards(_first, wanted, (settles ? _config.LeaveSpeed : _config.PanSpeed) * dt);
        }

        /// <summary>A blow at the knot behind that pan.</summary>
        /// <returns>Whether a strand has snapped.</returns>
        public bool Cut(int pan, bool alone)
        {
            if (_strands[pan] == 0 || !Reaches(pan, alone))
            {
                return false;
            }

            _strands[pan]--;
            return true;
        }
    }
}
