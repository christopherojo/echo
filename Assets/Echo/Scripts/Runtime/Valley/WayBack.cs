using Echo.Audio;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// A thing that was left lying (<see cref="Stray"/>) goes back to where it started: it turns to motes of light that drift there,
    /// and it grows out of them again.
    /// </summary>
    public sealed class WayBack
    {
        /// <summary>So long until all of its light is there, and it has grown again (s).</summary>
        const float Flight = 1.5f, GrowsAt = 0.8f, GrowTime = 0.45f;

        /// <summary>Its small light shines this much further when it arrives, and fades to its own in so long (s).</summary>
        const float Flare = 1.8f, FlareTime = 2f;

        static readonly Color Pale = new Color(0.95f, 0.88f, 1f), Gold = new Color(1f, 0.82f, 0.45f);

        readonly Stray _stray;
        readonly LightStream _light;
        readonly Transform _model;
        readonly Vector3 _size;
        readonly SmallLight _glint;
        readonly float _reach;
        float _since = float.MaxValue;

        public WayBack(ValleyConfig config, Transform owner, Transform model, GameObject glint, Material mote)
        {
            _stray = new Stray(config.ReturnAfter, config.ReturnNear);
            _light = mote != null ? new LightStream(owner, mote, 40) : null;
            _model = model;
            _size = model.localScale;
            _glint = glint != null ? glint.GetComponent<SmallLight>() : null;
            _reach = _glint != null ? _glint.Reach : 0f;
        }

        /// <summary>It isn't all there yet: nobody takes it up.</summary>
        public bool IsUnderWay => _since < GrowsAt + GrowTime;

        /// <summary>Somebody has it, or it is in its place.</summary>
        public void Rest() => _stray.Rest();

        /// <inheritdoc cref="Stray.Tick"/>
        public bool IsDue(float dt, Vector3 at, Vector3 start, float nearest, bool lost) => !IsUnderWay && _stray.Tick(dt, at, start, nearest, lost);

        /// <summary>From here to there; the thing itself is already put there by whoever says this.</summary>
        public void Go(Vector3 from, Vector3 to)
        {
            _since = 0f;
            _model.localScale = Vector3.zero;
            _light?.Flow(from + Vector3.up * 0.3f, 0.5f, to + Vector3.up * 0.3f, 0.35f, Flight, 30, Pale, Gold);
            SoundPlayer.PlayCue(lib => lib.Gleam, volume: 0.6f, worldPos: from);
        }

        public void Tick(float dt)
        {
            _light?.Tick(dt);
            if (_since >= GrowsAt + FlareTime)
            {
                return;
            }

            float before = _since;
            _since += dt;
            if (before < GrowsAt && _since >= GrowsAt)
            {
                SoundPlayer.PlayCue(lib => lib.Gleam, volume: 0.6f, worldPos: _model.position);
            }

            float grown = Mathf.Clamp01((_since - GrowsAt) / GrowTime);
            _model.localScale = _size * (1f - (1f - grown) * (1f - grown));
            if (_glint != null)
            {
                _glint.SetReach(_reach * (_since < GrowsAt ? 1f : 1f + Flare * Mathf.Clamp01(1f - (_since - GrowsAt) / FlareTime)));
            }
        }
    }
}
