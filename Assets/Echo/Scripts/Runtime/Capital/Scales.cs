using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Two squares of the town on one root, like the pans of a pair of scales: the lighter one rises. Behind each hangs a knot that
    /// is only within reach from a risen pan.
    /// </summary>
    public sealed class Scales
    {
        public const int Pans = 2;

        readonly CapitalConfig _config;
        readonly int[] _strands = new int[Pans];
        float _first;

        public Scales(CapitalConfig config)
        {
            _config = config;
            _strands[0] = _strands[1] = config.Strands;
        }

        /// <summary>Both knots are cut: the root lets go, and the pans settle level.</summary>
        public bool IsFree => _strands[0] == 0 && _strands[1] == 0;

        /// <summary>Metres above the level they have in balance.</summary>
        public float Rise(int pan) => pan == 0 ? _first : -_first;

        public int Strands(int pan) => _strands[pan];

        public bool Reaches(int pan, bool alone) => Rise(pan) >= (alone ? _config.KnotRiseAlone : _config.KnotRise);

        public void Tick(float dt, float first, float second)
        {
            float wanted = IsFree ? 0f : Mathf.Clamp((second - first) * _config.RisePerWeight, -_config.MostRise, _config.MostRise);
            _first = Mathf.MoveTowards(_first, wanted, _config.PanSpeed * dt);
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
