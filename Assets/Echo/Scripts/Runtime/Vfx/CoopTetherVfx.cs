using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Vfx
{
    /// <summary>
    /// Draws a delicate, translucent curved golden-teal shimmer tether between two living co-op players once they
    /// pass 78% of the maximum separation limit, giving both players a diegetic feel for the shared-camera boundary
    /// with zero UI text popups. Auto-attached from <see cref="PlayerJoinManager"/>.
    /// </summary>
    public sealed class CoopTetherVfx : MonoBehaviour
    {
        public const float StartFraction = 0.78f;
        public const float MaxAlpha = 0.48f;
        const int Segments = 24;
        const float AnchorHeight = 0.95f;

        static readonly Color WarmGold = new Color(1f, 0.80f, 0.34f, 1f);
        static readonly Color ShimmerMid = new Color(0.86f, 0.98f, 0.82f, 1f);
        static readonly Color SoftTeal = new Color(0.26f, 0.88f, 0.94f, 1f);

        PlayerJoinManager _joinManager;
        LineRenderer _line;
        Material _material;
        readonly Gradient _gradient = new Gradient();
        readonly GradientColorKey[] _colorKeys = new GradientColorKey[3];
        readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[4];

        /// <summary>Attaches <see cref="CoopTetherVfx"/> to the session host if not already present.</summary>
        public static CoopTetherVfx Attach(PlayerJoinManager joinManager)
        {
            if (joinManager == null)
            {
                return null;
            }

            if (!joinManager.TryGetComponent(out CoopTetherVfx tether))
            {
                tether = joinManager.gameObject.AddComponent<CoopTetherVfx>();
            }

            tether._joinManager = joinManager;
            return tether;
        }

        /// <summary>
        /// Computes tether alpha in [0..MaxAlpha]: 0 below 78% of <paramref name="maxDistance"/> or when fewer than two
        /// living players are present, rising monotonically to <see cref="MaxAlpha"/> (&lt;= 0.5) at 100% separation.
        /// </summary>
        public static float ComputeAlpha(float distance, float maxDistance, bool hasTwoLivingPlayers = true)
        {
            if (!hasTwoLivingPlayers || maxDistance <= 0.001f || float.IsNaN(distance) || float.IsNaN(maxDistance))
            {
                return 0f;
            }

            float ratio = distance / maxDistance;
            if (ratio <= StartFraction)
            {
                return 0f;
            }

            float t = Mathf.Clamp01((ratio - StartFraction) / (1f - StartFraction));
            return Mathf.SmoothStep(0f, MaxAlpha, t);
        }

        /// <summary>Resolves the active maximum separation limit from <see cref="PartyConfig"/>; 0 when free/disabled.</summary>
        public static float ResolveMaxDistance(PartyConfig config)
        {
            if (config == null || config.SeparationLimit == SeparationLimit.Free)
            {
                return 0f;
            }

            return config.SeparationLimit == SeparationLimit.Soft
                ? Mathf.Max(config.SoftSeparationStart, config.SoftSeparationStop)
                : config.SoftSeparationStart;
        }

        void Awake()
        {
            if (_joinManager == null)
            {
                _joinManager = GetComponent<PlayerJoinManager>();
            }

            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color");
            _material = new Material(shader) { name = "CoopTetherLine", color = Color.white, hideFlags = HideFlags.DontSave };

            var obj = new GameObject("Coop Tether VFX");
            obj.transform.SetParent(transform, false);
            _line = obj.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.loop = false;
            _line.positionCount = Segments + 1;
            _line.sharedMaterial = _material;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.alignment = LineAlignment.View;
            _line.numCapVertices = 2;
            _line.enabled = false;

            _colorKeys[0] = new GradientColorKey(WarmGold, 0f);
            _colorKeys[1] = new GradientColorKey(ShimmerMid, 0.5f);
            _colorKeys[2] = new GradientColorKey(SoftTeal, 1f);
        }

        void LateUpdate()
        {
            if (_line == null || _joinManager == null)
            {
                return;
            }

            float maxDistance = ResolveMaxDistance(_joinManager.PartyConfig);
            if (!TryGetFarthestLivingPair(_joinManager.Players, out Vector3 a, out Vector3 b, out float distance))
            {
                _line.enabled = false;
                return;
            }

            float alpha = ComputeAlpha(distance, maxDistance, hasTwoLivingPlayers: true);
            if (alpha <= 0.001f)
            {
                _line.enabled = false;
                return;
            }

            float tension = Mathf.Clamp01((distance / maxDistance - StartFraction) / (1f - StartFraction));
            float shimmer = 0.86f + 0.14f * Mathf.Sin(Time.time * Mathf.Lerp(3.5f, 8f, tension));
            float displayAlpha = Mathf.Clamp(alpha * shimmer, 0f, MaxAlpha);
            float width = Mathf.Lerp(0.045f, 0.095f, tension);

            _line.enabled = true;
            _line.startWidth = width;
            _line.endWidth = width;

            _alphaKeys[0] = new GradientAlphaKey(0f, 0f);
            _alphaKeys[1] = new GradientAlphaKey(displayAlpha * 0.82f, 0.22f);
            _alphaKeys[2] = new GradientAlphaKey(displayAlpha, 0.5f);
            _alphaKeys[3] = new GradientAlphaKey(0f, 1f);
            _gradient.SetKeys(_colorKeys, _alphaKeys);
            _line.colorGradient = _gradient;

            Vector3 start = a + Vector3.up * AnchorHeight;
            Vector3 end = b + Vector3.up * AnchorHeight;
            Vector3 flat = end - start;
            flat.y = 0f;
            Vector3 side = flat.sqrMagnitude > 1e-4f
                ? Vector3.Cross(flat.normalized, Vector3.up).normalized
                : Vector3.right;
            float archHeight = Mathf.Lerp(0.55f, 0.14f, tension);
            float waveAmplitude = Mathf.Lerp(0.10f, 0.04f, tension);
            float time = Time.time;

            for (int i = 0; i <= Segments; i++)
            {
                float t = i / (float)Segments;
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 pos = Vector3.Lerp(start, end, t);
                pos.y += envelope * archHeight;
                pos += side * (Mathf.Sin(t * Mathf.PI * 3f - time * 5.2f) * waveAmplitude * envelope);
                _line.SetPosition(i, pos);
            }
        }

        static bool TryGetFarthestLivingPair(IReadOnlyList<PlayerController> players,
            out Vector3 first, out Vector3 second, out float maxHorizontalDistance)
        {
            first = default;
            second = default;
            maxHorizontalDistance = 0f;
            if (players == null || players.Count < 2)
            {
                return false;
            }

            bool found = false;
            float bestSq = -1f;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController pA = players[i];
                if (pA == null || pA.IsDead)
                {
                    continue;
                }

                Vector3 posA = pA.transform.position;
                for (int j = i + 1; j < players.Count; j++)
                {
                    PlayerController pB = players[j];
                    if (pB == null || pB.IsDead)
                    {
                        continue;
                    }

                    Vector3 posB = pB.transform.position;
                    float dx = posB.x - posA.x;
                    float dz = posB.z - posA.z;
                    float sq = dx * dx + dz * dz;
                    if (sq > bestSq)
                    {
                        bestSq = sq;
                        first = posA;
                        second = posB;
                        found = true;
                    }
                }
            }

            if (found)
            {
                maxHorizontalDistance = Mathf.Sqrt(bestSq);
            }

            return found;
        }

        void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
