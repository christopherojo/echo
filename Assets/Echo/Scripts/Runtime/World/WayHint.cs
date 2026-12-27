using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// When somebody who is waited for needs to be shown the way: not while they walk it, and again only when they have stood or
    /// gone elsewhere for a while (N294). It comes and goes softly. Engine-free apart from the vectors.
    /// </summary>
    public sealed class WayHint
    {
        /// <summary>One step isn't a way: so long they walk the right way before it goes (s).</summary>
        const float Sure = 0.4f;

        readonly float _fade;
        readonly float _again;
        readonly float _pace;
        Vector3 _last;
        bool _knows;
        bool _wanted;
        float _right;
        float _lost;

        /// <param name="fade">From nothing to all there, or back (s).</param>
        /// <param name="again">Off the way for so long, and it comes back (s).</param>
        /// <param name="pace">Whoever comes nearer this fast walks the right way (m/s).</param>
        public WayHint(float fade, float again, float pace)
        {
            _fade = Mathf.Max(0.01f, fade);
            _again = again;
            _pace = pace;
        }

        /// <summary>0 nothing, 1 all there.</summary>
        public float Shown { get; private set; }

        /// <summary>They are waited for.</summary>
        /// <param name="toward">The way before them.</param>
        public void Lead(float dt, Vector3 at, Vector3 toward)
        {
            if (dt <= 0f)
            {
                return;
            }

            if (!_knows)
            {
                // Whoever doesn't walk that way already is shown it at once: the party has waited long enough.
                _knows = true;
                _last = at;
                _lost = _again;
                return;
            }

            Vector3 walked = at - _last;
            _last = at;
            walked.y = toward.y = 0f;
            if (Vector3.Dot(walked, toward.normalized) / dt >= _pace)
            {
                _right += dt;
                _lost = 0f;
                _wanted &= _right < Sure;
            }
            else
            {
                _right = 0f;
                _lost += dt;
                _wanted |= _lost >= _again;
            }

            Fade(dt, _wanted);
        }

        /// <summary>Nobody waits any more.</summary>
        public void Rest(float dt)
        {
            _knows = _wanted = false;
            _right = 0f;
            Fade(dt, false);
        }

        void Fade(float dt, bool wanted) => Shown = Mathf.MoveTowards(Shown, wanted ? 1f : 0f, dt / _fade);
    }
}
