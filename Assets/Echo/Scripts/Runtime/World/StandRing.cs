using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// The one look of everything that is taken or turned by standing still beside it. While nobody is there a faint ring of light
    /// breathes round its foot; once somebody stands there a bright one closes round it from both sides, tighter and tighter, and
    /// opens again if they step away. When it has closed it bursts outward.
    /// </summary>
    public sealed class StandRing
    {
        const int Steps = 40;
        const float BurstTime = 0.4f;

        /// <summary>It lies this high over the ground (m), so that no board or stone cuts it.</summary>
        const float Clear = 0.07f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Gold = new Color(1f, 0.74f, 0.26f), White = new Color(1f, 0.95f, 0.76f);

        readonly LineRenderer _faint, _bright;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly float _radius;
        float _shown;
        float _share;
        float _burst = BurstTime;
        Vector3 _burstAt;

        /// <param name="glow">An Echo/Glow material that lets the ground through.</param>
        /// <param name="radius">Of the faint ring (m).</param>
        public StandRing(Transform parent, Material glow, float radius)
        {
            _radius = radius;
            _faint = Line(parent, glow, "Stand Ring");
            _bright = Line(parent, glow, "Stand Ring Light");
        }

        /// <summary>How much of the bright ring there is, 0 to 1.</summary>
        public float Share => _share;

        /// <param name="calls">There is something to be had here: the faint ring shows.</param>
        /// <param name="ground">What it closes round, on the ground.</param>
        /// <param name="share">How long somebody has stood there, 0 to 1.</param>
        public void Tick(float deltaTime, bool calls, Vector3 ground, float share)
        {
            _shown = Mathf.MoveTowards(_shown, calls ? 1f : 0f, deltaTime * 3f);
            _share = Mathf.Clamp01(share);
            Vector3 middle = ground + Vector3.up * Clear;
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f);
            Draw(_faint, middle, _radius * (1f + 0.05f * breath), 1f, 0.045f, Gold, _shown * Mathf.Lerp(0.3f, 0.6f, breath));

            if (_burst < BurstTime)
            {
                _burst += deltaTime;
                float u = Mathf.Clamp01(_burst / BurstTime), out_ = 1f - (1f - u) * (1f - u);
                Draw(_bright, _burstAt, _radius * Mathf.Lerp(0.6f, 2.1f, out_), 1f, Mathf.Lerp(0.16f, 0.02f, u), White, 1f - u);
                return;
            }

            Draw(_bright, middle, _radius * Mathf.Lerp(0.96f, 0.6f, _share), _share, Mathf.Lerp(0.09f, 0.15f, _share), Color.Lerp(Gold, White, _share * 0.7f), _share > 0.01f ? 1f : 0f);
        }

        /// <summary>It has closed: they have it.</summary>
        public void Burst(Vector3 ground)
        {
            _burst = 0f;
            _burstAt = ground + Vector3.up * Clear;
        }

        /// <summary>Both ends start behind it and meet in front, where the camera sees them close.</summary>
        void Draw(LineRenderer line, Vector3 middle, float radius, float share, float width, Color color, float alpha)
        {
            line.enabled = alpha > 0.01f;
            if (!line.enabled)
            {
                return;
            }

            for (int i = 0; i < Steps; i++)
            {
                float angle = Mathf.PI * share * (2f * i / (Steps - 1) - 1f);
                line.SetPosition(i, middle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius);
            }

            line.widthMultiplier = width;
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            line.SetPropertyBlock(_block);
        }

        static LineRenderer Line(Transform parent, Material glow, string name)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            thing.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = thing.AddComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.positionCount = Steps;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
