using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// A warm light that breathes on a thing that wants to be struck or held, with sparks rising out of it. It says "here"
    /// without a word, and it is gone while there is nothing to do. Yellow says strike, everywhere (N377); what is held shines pale,
    /// like the lights for hands (<see cref="HandLight"/>).
    /// </summary>
    public sealed class CallLight
    {
        const float SparkEvery = 0.12f;
        static readonly Color Spark = new Color(1f, 0.86f, 0.42f), SparkShade = new Color(1f, 0.62f, 0.2f);
        static readonly Color Pale = new Color(1f, 0.95f, 0.76f), PaleShade = new Color(0.8f, 0.85f, 0.88f);

        readonly Transform _ball;
        readonly DustCloud _sparks;
        readonly float _size;
        float _shown;
        float _beat;
        float _sinceSpark;

        /// <param name="size">How wide it is at its brightest (m).</param>
        /// <param name="glow">Null for a thing that is held, not struck.</param>
        public CallLight(Transform parent, Material glow, Material sparks, float size)
        {
            _size = size;
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Call Light";
            Object.Destroy(ball.GetComponent<Collider>());
            var renderer = ball.GetComponent<Renderer>();
            bool held = glow == null;
            renderer.sharedMaterial = held ? HandLight.Glow : glow;
            if (held)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Pale);
                block.SetFloat("_Alpha", 0.8f);
                renderer.SetPropertyBlock(block);
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _ball = ball.transform;
            _ball.SetParent(parent, false);
            ball.SetActive(false);
            _sparks = new DustCloud(parent, sparks, held ? Pale : Spark, held ? PaleShade : SparkShade, 60);
        }

        public bool IsOn { get; private set; }

        /// <param name="on">There is something to do here now.</param>
        /// <param name="urgent">Somebody is waiting for it: it beats faster.</param>
        public void Tick(float deltaTime, bool on, Vector3 at, bool urgent = false)
        {
            IsOn = on;
            _shown = Mathf.MoveTowards(_shown, on ? 1f : 0f, deltaTime * 3f);
            _ball.gameObject.SetActive(_shown > 0f);
            if (_shown <= 0f)
            {
                return;
            }

            _beat += deltaTime * (urgent ? 11f : 4.5f);
            _ball.position = at;
            Vector3 around = _ball.parent.lossyScale;
            _ball.localScale = Vector3.one * (_size * _shown * (0.72f + 0.28f * Mathf.Sin(_beat)) / Mathf.Max(0.01f, around.x));
            _sinceSpark += deltaTime * (urgent ? 2f : 1f);
            if (_sinceSpark >= SparkEvery)
            {
                _sinceSpark = 0f;
                Vector2 aside = Random.insideUnitCircle * _size;
                _sparks.Throw(at, at + new Vector3(aside.x, Random.Range(0.6f, 1.3f) * (0.5f + _size), aside.y), 0.13f, 0.8f);
            }
        }
    }
}
