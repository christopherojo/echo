using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>
    /// Attaches a two-layer world-space living-air particle rig matched to the current campaign scene via
    /// <see cref="BiomeAtmosphereProfile"/>. Smoothly tracks the active party or camera focus with zero shadows,
    /// zero colliders, modest particle counts (35–65), and clean runtime asset teardown on destroy.
    /// Auto-attached by <c>SceneFadeIn</c> with zero scene rebuilds required.
    /// </summary>
    public sealed class BiomeAtmosphereVfx : MonoBehaviour
    {
        const float FollowLerpSpeed = 8f;
        const float FallbackFocusDistance = 14f;

        readonly List<Material> _materials = new List<Material>(2);
        readonly Dictionary<AtmosphereParticleShape, Texture2D> _textures = new Dictionary<AtmosphereParticleShape, Texture2D>(3);

        GameObject _rigRoot;
        PlayerJoinManager _joinManager;
        bool _lookedUpJoinManager;
        Camera _mainCamera;
        bool _snappedFocus;

        public BiomeAtmosphereProfile Profile { get; private set; }

        /// <summary>Ensures a single <see cref="BiomeAtmosphereVfx"/> lives on <paramref name="host"/>.</summary>
        public static BiomeAtmosphereVfx Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out BiomeAtmosphereVfx vfx))
            {
                vfx = host.AddComponent<BiomeAtmosphereVfx>();
            }

            return vfx;
        }

        void Awake()
        {
            Scene scene = gameObject.scene;
            string sceneName = scene.IsValid() && !string.IsNullOrEmpty(scene.name)
                ? scene.name
                : SceneManager.GetActiveScene().name;
            Profile = BiomeAtmosphereProfile.ForScene(sceneName);
            BuildRig(scene);
        }

        void BuildRig(Scene hostScene)
        {
            _rigRoot = new GameObject($"Biome Atmosphere ({Profile.BiomeKey})");
            if (hostScene.IsValid() && _rigRoot.scene != hostScene)
            {
                SceneManager.MoveGameObjectToScene(_rigRoot, hostScene);
            }

            if (TryGetFocusPosition(out Vector3 initialFocus))
            {
                _rigRoot.transform.position = initialFocus;
                _snappedFocus = true;
            }

            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");

            BuildLayer(Profile.Primary, shader);
            BuildLayer(Profile.Secondary, shader);
        }

        void BuildLayer(in AtmosphereLayerSpec spec, Shader shader)
        {
            var layerGo = new GameObject(spec.Name);
            layerGo.transform.SetParent(_rigRoot.transform, false);
            layerGo.transform.localPosition = spec.SpawnOffset;

            Texture2D texture = GetOrCreateTexture(spec.Shape);
            var material = new Material(shader)
            {
                name = $"Atmo_{Profile.BiomeKey}_{spec.Shape}",
                color = Color.white,
                mainTexture = texture,
                hideFlags = HideFlags.DontSave,
            };
            _materials.Add(material);

            var ps = layerGo.AddComponent<ParticleSystem>();
            // Always Stop+Clear before mutating main.duration to avoid Unity's particle duration assert.
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = 4f;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(spec.LifetimeMin, spec.LifetimeMax);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(spec.SizeMin, spec.SizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(spec.ColorMin, spec.ColorMax);
            main.gravityModifier = spec.GravityModifier;
            main.maxParticles = spec.MaxParticles;
            if (spec.SpinSpeed > 0.01f)
            {
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            }

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = spec.RateOverTime;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = spec.SpawnBoxSize;

            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(spec.VelocityMin.x, spec.VelocityMax.x);
            velocity.y = new ParticleSystem.MinMaxCurve(spec.VelocityMin.y, spec.VelocityMax.y);
            velocity.z = new ParticleSystem.MinMaxCurve(spec.VelocityMin.z, spec.VelocityMax.z);

            if (spec.NoiseStrength > 0.001f)
            {
                ParticleSystem.NoiseModule noise = ps.noise;
                noise.enabled = true;
                noise.strength = spec.NoiseStrength;
                noise.frequency = spec.NoiseFrequency;
                noise.scrollSpeed = 0.25f;
                noise.damping = true;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }

            if (spec.SpinSpeed > 0.01f)
            {
                ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-spec.SpinSpeed, spec.SpinSpeed);
            }

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = BuildLifetimeGradient(spec.AlphaPeak, spec.Twinkle);

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.18f, 1f),
                new Keyframe(0.82f, 0.92f),
                new Keyframe(1f, 0.15f)));

            var renderer = layerGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
        }

        void LateUpdate()
        {
            if (_rigRoot == null || !TryGetFocusPosition(out Vector3 focus))
            {
                return;
            }

            if (!_snappedFocus)
            {
                _rigRoot.transform.position = focus;
                _snappedFocus = true;
                return;
            }

            float blend = 1f - Mathf.Exp(-FollowLerpSpeed * Time.unscaledDeltaTime);
            _rigRoot.transform.position = Vector3.Lerp(_rigRoot.transform.position, focus, blend);
        }

        bool TryGetFocusPosition(out Vector3 focus)
        {
            if (_joinManager == null && !_lookedUpJoinManager)
            {
                _joinManager = FindFirstObjectByType<PlayerJoinManager>();
                _lookedUpJoinManager = true;
            }

            if (_joinManager != null && _joinManager.Players != null)
            {
                IReadOnlyList<PlayerController> players = _joinManager.Players;
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < players.Count; i++)
                {
                    PlayerController player = players[i];
                    if (player == null || player.IsDead)
                    {
                        continue;
                    }

                    sum += player.transform.position;
                    count++;
                }

                if (count > 0)
                {
                    focus = sum / count;
                    return true;
                }
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera != null)
            {
                focus = _mainCamera.transform.position + _mainCamera.transform.forward * FallbackFocusDistance;
                return true;
            }

            focus = Vector3.zero;
            return false;
        }

        static Gradient BuildLifetimeGradient(float alphaPeak, bool twinkle)
        {
            var gradient = new Gradient();
            var colorKeys = new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f),
            };

            if (twinkle)
            {
                gradient.SetKeys(colorKeys, new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(alphaPeak, 0.16f),
                    new GradientAlphaKey(alphaPeak * 0.25f, 0.36f),
                    new GradientAlphaKey(alphaPeak * 0.95f, 0.56f),
                    new GradientAlphaKey(alphaPeak * 0.20f, 0.76f),
                    new GradientAlphaKey(alphaPeak * 0.72f, 0.90f),
                    new GradientAlphaKey(0f, 1f),
                });
            }
            else
            {
                gradient.SetKeys(colorKeys, new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(alphaPeak, 0.18f),
                    new GradientAlphaKey(alphaPeak, 0.80f),
                    new GradientAlphaKey(0f, 1f),
                });
            }

            return gradient;
        }

        Texture2D GetOrCreateTexture(AtmosphereParticleShape shape)
        {
            if (_textures.TryGetValue(shape, out Texture2D existing) && existing != null)
            {
                return existing;
            }

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = $"AtmoShape_{shape}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float alpha;
                    switch (shape)
                    {
                        case AtmosphereParticleShape.Petal:
                        {
                            // Soft tapered blossom petal / cedar needle / straw fleck.
                            float px = nx * (1.55f + 0.35f * ny);
                            float py = ny * 0.95f;
                            float d = Mathf.Sqrt(px * px + py * py);
                            alpha = Mathf.Clamp01(1f - d);
                            alpha = alpha * alpha * 0.95f;
                            break;
                        }
                        case AtmosphereParticleShape.Diamond:
                        {
                            // Crisp 4-point crystal glint for snow and salt dust.
                            float manhattan = Mathf.Abs(nx) + Mathf.Abs(ny);
                            float star = Mathf.Clamp01(1f - manhattan);
                            float core = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) * 1.45f);
                            alpha = Mathf.Max(star * star, core * core * core);
                            break;
                        }
                        default:
                        {
                            float d = Mathf.Sqrt(nx * nx + ny * ny);
                            alpha = Mathf.Clamp01(1f - d);
                            alpha = alpha * alpha;
                            break;
                        }
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            _textures[shape] = tex;
            return tex;
        }

        void OnDestroy()
        {
            if (_rigRoot != null)
            {
                DestroySafe(_rigRoot);
                _rigRoot = null;
            }

            for (int i = 0; i < _materials.Count; i++)
            {
                if (_materials[i] != null)
                {
                    DestroySafe(_materials[i]);
                }
            }

            _materials.Clear();

            foreach (Texture2D texture in _textures.Values)
            {
                if (texture != null)
                {
                    DestroySafe(texture);
                }
            }

            _textures.Clear();
        }

        static void DestroySafe(Object obj)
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
