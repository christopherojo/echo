using System;
using System.Collections.Generic;
using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>
    /// Places subtle volumetric sun / lantern light shafts near <see cref="Checkpoint"/>s, <see cref="EchoVignette"/>s,
    /// and the spawn vista. Keeps alpha strictly capped (&lt;= 0.11), uses soft procedural gradients with zero colliders
    /// and zero shadows, and cleans up all runtime meshes/materials/textures on destroy.
    /// Auto-attached by <c>SceneFadeIn</c> with zero scene rebuilds required.
    /// </summary>
    public sealed class SunShaftRig : MonoBehaviour
    {
        public const float MaxSafeAlpha = 0.11f;
        public const float AuditAlphaCeiling = 0.14f;
        const int MaxAnchors = 8;
        const float MinAnchorSpacing = 4.5f;

        static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

        /// <summary>Pure-C# per-biome light shaft styling.</summary>
        public sealed class SunShaftProfile
        {
            public string BiomeKey { get; }
            public Color Tint { get; }
            public float Alpha { get; }
            public float Width { get; }
            public float Height { get; }
            public float TiltX { get; }
            public float TiltZ { get; }
            public float ShimmerSpeed { get; }
            public float ShimmerAmplitude { get; }
            public int ShaftsPerAnchor { get; }
            public bool OverheadCone { get; }

            public SunShaftProfile(
                string biomeKey,
                Color tint,
                float alpha,
                float width,
                float height,
                float tiltX,
                float tiltZ,
                float shimmerSpeed,
                float shimmerAmplitude,
                int shaftsPerAnchor,
                bool overheadCone = false)
            {
                BiomeKey = biomeKey;
                Tint = tint;
                Alpha = Mathf.Clamp(alpha, 0f, MaxSafeAlpha);
                Width = Mathf.Max(0.5f, width);
                Height = Mathf.Max(2f, height);
                TiltX = tiltX;
                TiltZ = tiltZ;
                ShimmerSpeed = shimmerSpeed;
                ShimmerAmplitude = Mathf.Clamp(shimmerAmplitude, 0f, 0.35f);
                ShaftsPerAnchor = Mathf.Clamp(shaftsPerAnchor, 1, 2);
                OverheadCone = overheadCone;
            }
        }

        sealed class ShaftInstance
        {
            public Transform Pivot;
            public MeshRenderer Renderer;
            public float Phase;
            public float BaseScaleX;
            public float BaseScaleY;
            public float AlphaWeight;
        }

        readonly List<ShaftInstance> _shafts = new List<ShaftInstance>(12);
        GameObject _rigRoot;
        Mesh _quadMesh;
        Texture2D _shaftTexture;
        Material _material;
        MaterialPropertyBlock _propertyBlock;
        Camera _mainCamera;
        bool _built;

        public SunShaftProfile Profile { get; private set; }

        /// <summary>Ensures a single <see cref="SunShaftRig"/> lives on <paramref name="host"/>.</summary>
        public static SunShaftRig Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out SunShaftRig rig))
            {
                rig = host.AddComponent<SunShaftRig>();
            }

            return rig;
        }

        /// <summary>Pure-C# biome sun/light shaft profile for <paramref name="sceneName"/> (case-insensitive).</summary>
        public static SunShaftProfile ProfileForScene(string sceneName)
        {
            string key = string.IsNullOrWhiteSpace(sceneName) ? string.Empty : sceneName.Trim();

            if (EqualsIgnoreCase(key, "Awakening"))
            {
                return new SunShaftProfile("Awakening",
                    new Color(1.00f, 0.90f, 0.66f, 1f), alpha: 0.092f,
                    width: 4.4f, height: 15f, tiltX: 12f, tiltZ: 24f,
                    shimmerSpeed: 0.55f, shimmerAmplitude: 0.20f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "Greenwood"))
            {
                return new SunShaftProfile("Greenwood",
                    new Color(0.95f, 0.93f, 0.56f, 1f), alpha: 0.098f,
                    width: 3.9f, height: 16f, tiltX: 14f, tiltZ: 21f,
                    shimmerSpeed: 0.62f, shimmerAmplitude: 0.22f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "WarFront"))
            {
                return new SunShaftProfile("WarFront",
                    new Color(1.00f, 0.94f, 0.80f, 1f), alpha: 0.082f,
                    width: 4.8f, height: 16f, tiltX: 10f, tiltZ: 27f,
                    shimmerSpeed: 0.48f, shimmerAmplitude: 0.16f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "TideLock"))
            {
                return new SunShaftProfile("TideLock",
                    new Color(0.84f, 0.95f, 1.00f, 1f), alpha: 0.085f,
                    width: 4.6f, height: 15f, tiltX: 11f, tiltZ: -24f,
                    shimmerSpeed: 0.52f, shimmerAmplitude: 0.18f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "SaltPans"))
            {
                return new SunShaftProfile("SaltPans",
                    new Color(0.96f, 0.98f, 1.00f, 1f), alpha: 0.072f,
                    width: 5.0f, height: 16f, tiltX: 8f, tiltZ: 18f,
                    shimmerSpeed: 0.42f, shimmerAmplitude: 0.15f, shaftsPerAnchor: 1);
            }

            if (EqualsIgnoreCase(key, "Highmarch"))
            {
                return new SunShaftProfile("Highmarch",
                    new Color(0.84f, 0.92f, 1.00f, 1f), alpha: 0.076f,
                    width: 4.2f, height: 16f, tiltX: 14f, tiltZ: -25f,
                    shimmerSpeed: 0.46f, shimmerAmplitude: 0.18f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "BuriedPass"))
            {
                return new SunShaftProfile("BuriedPass",
                    new Color(0.76f, 0.86f, 0.98f, 1f), alpha: 0.068f,
                    width: 3.8f, height: 14f, tiltX: 12f, tiltZ: -19f,
                    shimmerSpeed: 0.40f, shimmerAmplitude: 0.14f, shaftsPerAnchor: 1);
            }

            if (EqualsIgnoreCase(key, "Ashforge"))
            {
                return new SunShaftProfile("Ashforge",
                    new Color(1.00f, 0.66f, 0.30f, 1f), alpha: 0.095f,
                    width: 3.6f, height: 13f, tiltX: 15f, tiltZ: 20f,
                    shimmerSpeed: 0.85f, shimmerAmplitude: 0.24f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "Fenlight"))
            {
                return new SunShaftProfile("Fenlight",
                    new Color(0.70f, 0.96f, 0.86f, 1f), alpha: 0.090f,
                    width: 3.4f, height: 12f, tiltX: 6f, tiltZ: 8f,
                    shimmerSpeed: 0.68f, shimmerAmplitude: 0.24f, shaftsPerAnchor: 1,
                    overheadCone: true);
            }

            if (EqualsIgnoreCase(key, "LostValley"))
            {
                return new SunShaftProfile("LostValley",
                    new Color(1.00f, 0.88f, 0.78f, 1f), alpha: 0.088f,
                    width: 4.4f, height: 15f, tiltX: 12f, tiltZ: 22f,
                    shimmerSpeed: 0.52f, shimmerAmplitude: 0.20f, shaftsPerAnchor: 2);
            }

            if (EqualsIgnoreCase(key, "OldCapital"))
            {
                return new SunShaftProfile("OldCapital",
                    new Color(0.86f, 0.76f, 1.00f, 1f), alpha: 0.086f,
                    width: 4.0f, height: 15f, tiltX: 8f, tiltZ: 12f,
                    shimmerSpeed: 0.58f, shimmerAmplitude: 0.22f, shaftsPerAnchor: 2,
                    overheadCone: true);
            }

            return new SunShaftProfile("Neutral",
                new Color(1.00f, 0.95f, 0.86f, 1f), alpha: 0.060f,
                width: 4.0f, height: 14f, tiltX: 10f, tiltZ: 20f,
                shimmerSpeed: 0.45f, shimmerAmplitude: 0.15f, shaftsPerAnchor: 1);
        }

        /// <summary>Computes softly breathing shaft alpha, strictly clamped within [0, MaxSafeAlpha].</summary>
        public static float ComputeBreathingAlpha(SunShaftProfile profile, float time, float phase, float weight = 1f)
        {
            if (profile == null)
            {
                return 0f;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(time * profile.ShimmerSpeed + phase);
            float factor = Mathf.Lerp(1f - profile.ShimmerAmplitude, 1f, wave);
            return Mathf.Clamp(profile.Alpha * weight * factor, 0f, MaxSafeAlpha);
        }

        void Awake()
        {
            Scene scene = gameObject.scene;
            string sceneName = scene.IsValid() && !string.IsNullOrEmpty(scene.name)
                ? scene.name
                : SceneManager.GetActiveScene().name;
            Profile = ProfileForScene(sceneName);
            _propertyBlock = new MaterialPropertyBlock();
        }

        void Start()
        {
            if (!_built)
            {
                BuildShafts();
            }
        }

        void BuildShafts()
        {
            _built = true;
            List<Vector3> anchors = GatherAnchors();
            if (anchors.Count == 0)
            {
                return;
            }

            Scene hostScene = gameObject.scene;
            _rigRoot = new GameObject($"Sun Shaft Rig ({Profile.BiomeKey})");
            if (hostScene.IsValid() && _rigRoot.scene != hostScene)
            {
                SceneManager.MoveGameObjectToScene(_rigRoot, hostScene);
            }

            _quadMesh = CreateShaftQuadMesh(Profile.OverheadCone);
            _shaftTexture = CreateShaftGradientTexture(Profile.OverheadCone);
            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");
            _material = new Material(shader)
            {
                name = $"SunShaft_{Profile.BiomeKey}",
                color = Color.white,
                mainTexture = _shaftTexture,
                hideFlags = HideFlags.DontSave,
            };

            for (int i = 0; i < anchors.Count; i++)
            {
                Vector3 anchor = anchors[i];
                for (int layer = 0; layer < Profile.ShaftsPerAnchor; layer++)
                {
                    float offsetX = layer == 0 ? 0f : 1.55f * (i % 2 == 0 ? 1f : -1f);
                    float offsetZ = layer == 0 ? 0f : 0.7f;
                    var shaftGo = new GameObject($"Shaft {i + 1}_{layer + 1}");
                    shaftGo.transform.SetParent(_rigRoot.transform, false);
                    shaftGo.transform.position = new Vector3(anchor.x + offsetX, anchor.y - 0.15f, anchor.z + offsetZ);

                    var filter = shaftGo.AddComponent<MeshFilter>();
                    filter.sharedMesh = _quadMesh;
                    var renderer = shaftGo.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = _material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                    float scaleX = Profile.Width * (layer == 0 ? 1f : 0.68f);
                    float scaleY = Profile.Height * (layer == 0 ? 1f : 0.90f);
                    shaftGo.transform.localScale = new Vector3(scaleX, scaleY, 1f);

                    _shafts.Add(new ShaftInstance
                    {
                        Pivot = shaftGo.transform,
                        Renderer = renderer,
                        Phase = i * 1.37f + layer * 2.11f,
                        BaseScaleX = scaleX,
                        BaseScaleY = scaleY,
                        AlphaWeight = layer == 0 ? 1f : 0.68f,
                    });
                }
            }

            UpdateShafts(0f);
        }

        List<Vector3> GatherAnchors()
        {
            var anchors = new List<Vector3>(MaxAnchors);

            EchoVignette[] vignettes = FindObjectsByType<EchoVignette>(FindObjectsSortMode.None);
            for (int i = 0; i < vignettes.Length && anchors.Count < 4; i++)
            {
                if (vignettes[i] != null)
                {
                    TryAddAnchor(anchors, vignettes[i].transform.position);
                }
            }

            Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
            for (int i = 0; i < checkpoints.Length && anchors.Count < MaxAnchors - 1; i++)
            {
                if (checkpoints[i] != null)
                {
                    TryAddAnchor(anchors, checkpoints[i].transform.position);
                }
            }

            PlayerJoinManager joinManager = FindFirstObjectByType<PlayerJoinManager>();
            if (joinManager != null && anchors.Count < MaxAnchors)
            {
                Vector3 spawnAnchor = joinManager.Players != null && joinManager.Players.Count > 0 && joinManager.Players[0] != null
                    ? joinManager.Players[0].transform.position + new Vector3(2.2f, 0f, 3.2f)
                    : joinManager.transform.position + new Vector3(0f, 0f, 3.0f);
                TryAddAnchor(anchors, spawnAnchor);
            }
            else if (anchors.Count == 0 && Camera.main != null)
            {
                Camera cam = Camera.main;
                TryAddAnchor(anchors, cam.transform.position + cam.transform.forward * 14f);
            }

            return anchors;
        }

        static void TryAddAnchor(List<Vector3> anchors, Vector3 candidate)
        {
            float minSq = MinAnchorSpacing * MinAnchorSpacing;
            for (int i = 0; i < anchors.Count; i++)
            {
                Vector3 diff = anchors[i] - candidate;
                diff.y = 0f;
                if (diff.sqrMagnitude < minSq)
                {
                    return;
                }
            }

            anchors.Add(candidate);
        }

        void LateUpdate()
        {
            if (_shafts.Count > 0)
            {
                UpdateShafts(Time.time);
            }
        }

        void UpdateShafts(float time)
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            float yaw = 0f;
            if (_mainCamera != null)
            {
                Vector3 flatForward = _mainCamera.transform.forward;
                flatForward.y = 0f;
                if (flatForward.sqrMagnitude > 1e-4f)
                {
                    yaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
                }
            }

            Quaternion baseRotation = Quaternion.Euler(Profile.TiltX, yaw, Profile.TiltZ);
            Color tint = Profile.Tint;

            for (int i = 0; i < _shafts.Count; i++)
            {
                ShaftInstance shaft = _shafts[i];
                if (shaft.Pivot == null || shaft.Renderer == null)
                {
                    continue;
                }

                shaft.Pivot.rotation = baseRotation;
                float sway = 1f + 0.03f * Mathf.Sin(time * (Profile.ShimmerSpeed * 0.7f) + shaft.Phase);
                shaft.Pivot.localScale = new Vector3(shaft.BaseScaleX * sway, shaft.BaseScaleY, 1f);

                float alpha = ComputeBreathingAlpha(Profile, time, shaft.Phase, shaft.AlphaWeight);
                _propertyBlock.SetColor(ColorPropertyId, new Color(tint.r, tint.g, tint.b, alpha));
                shaft.Renderer.SetPropertyBlock(_propertyBlock);
            }
        }

        static Mesh CreateShaftQuadMesh(bool overheadCone)
        {
            float topHalfWidth = overheadCone ? 0.14f : 0.34f;
            float bottomHalfWidth = overheadCone ? 0.62f : 0.56f;
            var mesh = new Mesh
            {
                name = overheadCone ? "SunShaftConeQuad" : "SunShaftBeamQuad",
                vertices = new[]
                {
                    new Vector3(-bottomHalfWidth, 0f, 0f),
                    new Vector3(bottomHalfWidth, 0f, 0f),
                    new Vector3(topHalfWidth, 1f, 0f),
                    new Vector3(-topHalfWidth, 1f, 0f),
                },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f),
                },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
                hideFlags = HideFlags.DontSave,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Texture2D CreateShaftGradientTexture(bool overheadCone)
        {
            const int width = 64;
            const int height = 128;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = overheadCone ? "SunShaftConeTex" : "SunShaftBeamTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                // Soft vertical fade at both ground contact and sky source.
                float bottomFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.24f));
                float topFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) / 0.42f));
                float vertical = bottomFade * topFade;
                if (overheadCone)
                {
                    vertical *= Mathf.Lerp(0.65f, 1.0f, v);
                }

                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    float bell = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2.15f);
                    float rayRibs = 0.80f + 0.20f * Mathf.Sin(u * Mathf.PI * 5f + 0.6f);
                    float alpha = Mathf.Clamp01(bell * vertical * rayRibs);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        void OnDestroy()
        {
            if (_rigRoot != null)
            {
                DestroySafe(_rigRoot);
                _rigRoot = null;
            }

            if (_quadMesh != null)
            {
                DestroySafe(_quadMesh);
                _quadMesh = null;
            }

            if (_shaftTexture != null)
            {
                DestroySafe(_shaftTexture);
                _shaftTexture = null;
            }

            if (_material != null)
            {
                DestroySafe(_material);
                _material = null;
            }

            _shafts.Clear();
        }

        static bool EqualsIgnoreCase(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
