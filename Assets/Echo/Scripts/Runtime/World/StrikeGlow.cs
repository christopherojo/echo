using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Yellow light on a lever or a crank: strike this, and something moves. In the whole game it means nothing else. The arm itself
    /// glows and breathes slowly, a ball of light with a wide halo sits on its end so that it is seen from far off and through snow,
    /// and sparks rise out of it. Struck, it goes out at once, and where another one is next its light runs over there.
    /// </summary>
    public sealed class StrikeGlow
    {
        const float SlowBeat = 3.6f, FastBeat = 10f, ComeTime = 0.24f, GoTime = 0.06f, FlareTime = 0.55f, SparkEvery = 0.11f;
        const float CoreSize = 0.5f, HaloSize = 1.7f, HaloAlpha = 0.34f, RunnerSize = 0.42f;

        static readonly int FlashId = Shader.PropertyToID("_FlashColor"), ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Yellow = new Color(1f, 0.79f, 0.2f), Bright = new Color(1f, 0.93f, 0.6f), Shade = new Color(1f, 0.6f, 0.14f);

        readonly Renderer[] _arm;
        readonly Material _chips;
        readonly Renderer _core, _halo, _runner;
        readonly DustCloud _sparks;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        float _shown, _beat, _flare, _sinceSpark;
        float _running = -1f;
        Vector3 _from, _to;

        /// <param name="arm">What glows itself.</param>
        /// <param name="chips">A toon material that shows vertex colours, for the sparks. Null: none.</param>
        public StrikeGlow(Transform owner, Renderer[] arm, Material chips)
        {
            _arm = arm;
            _chips = chips;
            _core = Ball(owner, "Strike Glow");
            _halo = Ball(owner, "Strike Halo");
            _runner = Ball(owner, "Strike Runner");
            _sparks = chips != null ? new DustCloud(owner, chips, Bright, Shade, 80) : null;
        }

        /// <summary>How bright it is seen to be (0 to 1).</summary>
        public float Shown => _shown;

        /// <summary>Its light is on its way to the next one.</summary>
        public bool IsRunning => _running >= 0f;

        /// <summary>Somebody struck the wrong one: this is the right one.</summary>
        public void Flare() => _flare = 1f;

        /// <summary>Struck: it bursts and goes out.</summary>
        /// <param name="next">Where the next one is, if there is one: a spark runs over to it.</param>
        public void Burst(Vector3 at, Vector3? next)
        {
            _flare = 0f;
            ShardBurst.Spawn(_chips, at, Vector3.up, Bright, Shade, 16, 6f, 0.17f);
            // One that is still on its way from the blow before has nowhere to go any more.
            _running = next.HasValue ? 0f : -1f;
            _runner.enabled = false;
            _from = at;
            _to = next ?? at;
        }

        /// <param name="on">This one is to be struck now.</param>
        /// <param name="runTime">So long does the spark take to the next one (s).</param>
        /// <param name="hurry">What it has done is about to be undone: it beats faster.</param>
        public void Tick(float dt, bool on, Vector3 at, float runTime, bool hurry)
        {
            Run(dt, runTime);
            bool was = _shown > 0f;
            _shown = Mathf.MoveTowards(_shown, on ? 1f : 0f, dt / (on ? ComeTime : GoTime));
            _flare = Mathf.MoveTowards(_flare, 0f, dt / FlareTime);
            _core.enabled = _halo.enabled = _shown > 0f;
            if (_shown <= 0f)
            {
                _beat = 0f; // the next time it comes at its brightest
                if (was)
                {
                    Light(0f);
                }

                return;
            }

            _beat += dt * (hurry ? FastBeat : SlowBeat);
            float breath = 0.5f + 0.5f * Mathf.Cos(_beat);
            Light(_shown * Mathf.Lerp(Mathf.Lerp(0.34f, 0.78f, breath), 1f, _flare));
            Draw(_core, at, CoreSize * _shown * (Mathf.Lerp(0.74f, 1f, breath) + 0.7f * _flare), Color.Lerp(Yellow, Bright, 0.35f * breath + 0.5f * _flare), 1f);
            Draw(_halo, at, HaloSize * _shown * (Mathf.Lerp(0.72f, 1f, breath) + 0.9f * _flare), Yellow, HaloAlpha * Mathf.Lerp(0.55f, 1f, Mathf.Max(breath, _flare)));

            _sinceSpark += dt * (hurry ? 2f : 1f);
            if (_sparks != null && _sinceSpark >= SparkEvery)
            {
                _sinceSpark = 0f;
                Vector2 aside = Random.insideUnitCircle * 0.6f;
                _sparks.Throw(at, at + new Vector3(aside.x, Random.Range(0.6f, 1.5f), aside.y), 0.14f, 0.85f);
            }
        }

        /// <summary>The spark goes over to the next one in a low arc and leaves a trail.</summary>
        void Run(float dt, float time)
        {
            if (_running < 0f)
            {
                return;
            }

            _running += dt / Mathf.Max(0.01f, time);
            _runner.enabled = _running < 1f;
            if (_running >= 1f)
            {
                _running = -1f;
                return;
            }

            Vector3 at = Vector3.Lerp(_from, _to, _running) + Vector3.up * (Mathf.Sin(_running * Mathf.PI) * (0.5f + 0.08f * (_to - _from).magnitude));
            Draw(_runner, at, RunnerSize, Bright, 1f);
            _sparks?.Throw(at, at + Random.insideUnitSphere * 0.35f, 0.2f, 0.5f);
        }

        /// <summary>The arm itself, as hot as this (0 to 1).</summary>
        void Light(float strength)
        {
            var color = new Color(Yellow.r, Yellow.g, Yellow.b, strength);
            foreach (Renderer part in _arm)
            {
                if (part != null)
                {
                    part.GetPropertyBlock(_block);
                    _block.SetColor(FlashId, color);
                    part.SetPropertyBlock(_block);
                }
            }
        }

        void Draw(Renderer ball, Vector3 at, float size, Color color, float alpha)
        {
            Transform placed = ball.transform;
            placed.position = at;
            placed.localScale = Vector3.one * (size / Mathf.Max(0.01f, placed.parent.lossyScale.x));
            _block.Clear();
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            ball.SetPropertyBlock(_block);
        }

        static Renderer Ball(Transform parent, string name)
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = name;
            Object.Destroy(ball.GetComponent<Collider>());
            var looks = ball.GetComponent<Renderer>();
            looks.sharedMaterial = HandLight.Glow;
            looks.shadowCastingMode = ShadowCastingMode.Off;
            looks.receiveShadows = false;
            looks.enabled = false;
            ball.transform.SetParent(parent, false);
            return looks;
        }
    }
}
