using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// How far the shared camera leans from the party toward a memory they are watching. It is taken once, where they stand as the
    /// memory begins, and kept: a lean that followed them would push the picture against their steps. Whoever walks away from
    /// the memory has their own view back for good.
    /// </summary>
    public sealed class MemoryLook
    {
        readonly float _share;
        readonly float _furthest;
        readonly float _leave;
        bool _begun;

        /// <param name="share">Part of the way from the party to the memory.</param>
        /// <param name="furthest">Never further than this (m), so that both players stay in the picture.</param>
        /// <param name="leave">A party further away than this isn't watching (m).</param>
        public MemoryLook(float share, float furthest, float leave)
        {
            _share = share;
            _furthest = furthest;
            _leave = leave;
        }

        public bool Watching { get; private set; }

        /// <summary>From the party to the middle of the picture, level; zero while nobody watches.</summary>
        public Vector3 Lean { get; private set; }

        public void Tick(bool shown, Vector3 party, Vector3 memory)
        {
            Vector3 way = memory - party;
            way.y = 0f;
            bool near = way.magnitude <= _leave;
            if (shown && !_begun)
            {
                Watching = near;
                Lean = near ? Vector3.ClampMagnitude(way * _share, _furthest) : Vector3.zero;
            }
            else if (!shown || !near)
            {
                Watching = false;
                Lean = Vector3.zero;
            }

            _begun = shown;
        }
    }
}
