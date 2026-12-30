using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// One small light for one pair of hands. Pale, small and breathing: somebody is still missing. Large and steady in the colour of
    /// a cloak: that one is there. As many of them as hands are needed, so that one counts them at a glance and nothing is written.
    /// </summary>
    public sealed class HandLight
    {
        const float FillSpeed = 5f, ShowSpeed = 4f;

        /// <summary>Of the missing one, against the one that is there.</summary>
        const float Small = 0.62f, HaloSize = 2.1f, HaloAlpha = 0.3f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Missing = new Color(1f, 0.95f, 0.76f);

        static Material _glow;

        readonly Transform _core, _halo;
        readonly Renderer _coreLooks, _haloLooks;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly float _size;
        float _shown;
        float _filled;
        Color _color = Missing;

        /// <param name="size">How wide it is once somebody is there (m).</param>
        public HandLight(Transform parent, float size)
        {
            _size = size;
            (_core, _coreLooks) = Ball(parent, "Hand Light");
            (_halo, _haloLooks) = Ball(parent, "Hand Light Halo");
        }

        /// <summary>See-through light for whatever shows hands; made once, when the first is wanted.</summary>
        public static Material Glow
        {
            get
            {
                if (_glow == null)
                {
                    _glow = new Material(Shader.Find("Echo/Glow")) { name = "Hand Light", hideFlags = HideFlags.DontSave };
                    _glow.SetFloat("_Strength", 1.6f);
                    StarFlash.SeeThrough(_glow);
                }

                return _glow;
            }
        }

        public bool IsFilled { get; private set; }

        /// <param name="shows">There is something to be done here.</param>
        /// <param name="cloak">The colour of whoever is there, or null while somebody is missing.</param>
        /// <param name="awaited">Where not just anybody is missing but one of them, the colour of theirs.</param>
        public void Tick(float dt, bool shows, Vector3 at, Color? cloak, Color? awaited = null)
        {
            _shown = Mathf.MoveTowards(_shown, shows ? 1f : 0f, dt * ShowSpeed);
            IsFilled = shows && cloak.HasValue;
            _filled = Mathf.MoveTowards(_filled, IsFilled ? 1f : 0f, dt * FillSpeed);
            Color missing = awaited ?? Missing;
            _color = cloak ?? (_filled > 0f ? _color : missing);
            bool on = _shown > 0f;
            _coreLooks.enabled = _haloLooks.enabled = on;
            if (!on)
            {
                return;
            }

            // It swells for a moment as somebody comes to it.
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f), swell = Mathf.Sin(_filled * Mathf.PI) * 0.35f;
            float size = _size * _shown * (Mathf.Lerp(Small * Mathf.Lerp(0.75f, 1f, breath), 1f, _filled) + swell);
            Color color = Color.Lerp(missing, _color, _filled);
            Draw(_core, _coreLooks, at, size, color, _shown * Mathf.Lerp(Mathf.Lerp(0.35f, 0.7f, breath), 1f, _filled));
            Draw(_halo, _haloLooks, at, size * HaloSize, color, _shown * HaloAlpha * Mathf.Lerp(0.35f, 1f, _filled));
        }

        /// <summary>So many beside each other as the camera sees them, their middle here. The camera always looks north.</summary>
        public static Vector3 InRow(Vector3 middle, int index, int count, float apart) => middle + Vector3.right * ((index - (count - 1) * 0.5f) * apart);

        void Draw(Transform ball, Renderer looks, Vector3 at, float size, Color color, float alpha)
        {
            ball.position = at;
            ball.localScale = Vector3.one * (size / Mathf.Max(0.01f, ball.parent.lossyScale.x));
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            looks.SetPropertyBlock(_block);
        }

        static (Transform, Renderer) Ball(Transform parent, string name)
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = name;
            Object.Destroy(ball.GetComponent<Collider>());
            var looks = ball.GetComponent<Renderer>();
            looks.sharedMaterial = Glow;
            looks.shadowCastingMode = ShadowCastingMode.Off;
            looks.receiveShadows = false;
            looks.enabled = false;
            ball.transform.SetParent(parent, false);
            return (ball.transform, looks);
        }
    }
}
