using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// How two heavy leaves are hauled open, engine-free: the chains come taut, the leaves break loose by a hand's width, and
    /// then they move heave by heave, with a stop to take the strain between two heaves.
    /// </summary>
    public sealed class GatePull
    {
        /// <summary>The first heave only breaks them loose: this share of the way.</summary>
        const float Crack = 0.08f;

        readonly float _slack, _heave, _moving;
        readonly int _heaves;

        /// <param name="slack">Until the chains are taut (s).</param>
        /// <param name="heaves">How many pulls it takes.</param>
        /// <param name="heave">One pull and the stop after it (s).</param>
        /// <param name="moving">The share of that in which the leaves move.</param>
        public GatePull(float slack, int heaves, float heave, float moving)
        {
            _slack = Mathf.Max(0f, slack);
            _heaves = Mathf.Max(2, heaves);
            _heave = Mathf.Max(0.05f, heave);
            _moving = Mathf.Clamp(moving, 0.1f, 1f);
        }

        /// <summary>From the first tug to the thud at the end (s).</summary>
        public float Time => _slack + _heave * (_heaves - 1 + _moving);

        /// <summary>The pull under way; -1 while the chains come taut.</summary>
        public int Heave(float t) => t < _slack ? -1 : Mathf.Min(_heaves - 1, Mathf.FloorToInt((t - _slack) / _heave));

        /// <summary>The leaves are moving just now.</summary>
        public bool Moves(float t) => t >= _slack && t < Time && Mathf.Repeat(t - _slack, _heave) < _heave * _moving;

        /// <summary>How far open: 0 to 1.</summary>
        public float Share(float t)
        {
            int heave = Heave(t);
            if (heave < 0)
            {
                return 0f;
            }

            float u = Mathf.SmoothStep(0f, 1f, (t - _slack - heave * _heave) / (_heave * _moving));
            return heave == 0 ? Crack * u : Mathf.Lerp(Crack, 1f, (heave - 1 + u) / (_heaves - 1));
        }
    }
}
