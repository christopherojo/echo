using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Universal glowing floating Crown Shard pickup dropped by any defeated campaign boss (shards 1..9).
    /// Renders a sculpted golden-violet faceted floating crown fragment rotating inside a genuinely translucent
    /// URP light column with a procedural hollow ground halo ring, orbiting motes, reveal/collect spark bursts,
    /// and a 0.45 s post-reveal pickup grace delay so players always witness the drop before claiming it.
    /// </summary>
    public sealed class CrownPiecePickup : MonoBehaviour
    {
        public const float DefaultPickupGraceDelay = 0.45f;

        static readonly Color GoldOuterColor = new Color(0.98f, 0.80f, 0.34f, 1f);
        static readonly Color GoldEmissionColor = new Color(0.85f, 0.62f, 0.16f, 1f);
        static readonly Color VioletCoreColor = new Color(0.74f, 0.44f, 1.00f, 1f);
        static readonly Color VioletEmissionColor = new Color(0.62f, 0.28f, 0.96f, 1f);
        static readonly Color LightBeamColor = new Color(1.00f, 0.86f, 0.48f, 0.18f);
        static readonly Color HaloRingColor = new Color(0.98f, 0.82f, 0.42f, 0.68f);

        static readonly List<CrownPiecePickup> ActiveList = new List<CrownPiecePickup>();

        /// <summary>Raised whenever a <see cref="CrownPiecePickup"/> is spawned.</summary>
        public static event Action<CrownPiecePickup> Spawned;

        /// <summary>Raised whenever a <see cref="CrownPiecePickup"/> is collected (passes 1-based shard index and guardian name).</summary>
        public static event Action<int, string> Collected;

        /// <summary>All currently active uncollected Crown Piece pickups in the scene.</summary>
        public static IReadOnlyList<CrownPiecePickup> ActivePickups => ActiveList;

        readonly List<Material> _ownedMaterials = new List<Material>();
        readonly List<Mesh> _ownedMeshes = new List<Mesh>();
        readonly List<Transform> _motes = new List<Transform>();

        PlayerJoinManager _joinManager;
        Transform _shardPivot;
        Transform _haloRing;
        Light _pointLight;

        int _stageIndex = 1;
        string _bossName;
        string _memoryFlash;
        float _pickupRadius = 1.85f;
        float _pickupGraceDelay = DefaultPickupGraceDelay;
        float _hoverBaseY;
        float _age;
        bool _collected;
        Action _onCollected;

        public int StageIndex => _stageIndex;
        public string BossName => _bossName;
        public float PickupRadius => _pickupRadius;
        public bool IsCollected => _collected;
        public bool CanBePickedUpByProximity => !_collected && _age >= _pickupGraceDelay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ActiveList.Clear();
            Spawned = null;
            Collected = null;
        }

        /// <summary>
        /// Spawns a floating golden-violet Crown Shard at <paramref name="position"/> for <paramref name="stageIndex"/>
        /// (1..9). After the 0.45 s reveal grace, any living player touching it triggers <see cref="CrownProgressOverlay"/>
        /// and <paramref name="onCollected"/>.
        /// </summary>
        public static CrownPiecePickup Spawn(
            Vector3 position,
            int stageIndex,
            Action onCollected = null,
            string bossName = null,
            string memoryFlash = null,
            float pickupRadius = 1.85f,
            PlayerJoinManager joinManager = null)
        {
            int clampedIndex = Mathf.Clamp(stageIndex, 1, CrownProgressOverlay.TotalCrownPieces);
            CrownProgressOverlay.BossShardInfo defaults = CrownProgressOverlay.InfoForShard(clampedIndex);

            var root = new GameObject($"Crown Piece Pickup (Shard {clampedIndex})");
            root.transform.position = position;

            var pickup = root.AddComponent<CrownPiecePickup>();
            pickup._stageIndex = clampedIndex;
            pickup._bossName = string.IsNullOrWhiteSpace(bossName) ? defaults.GuardianName : bossName.Trim();
            pickup._memoryFlash = string.IsNullOrWhiteSpace(memoryFlash) ? defaults.MemoryFlash : memoryFlash.Trim();
            pickup._pickupRadius = Mathf.Max(0.75f, pickupRadius);
            pickup._pickupGraceDelay = DefaultPickupGraceDelay;
            pickup._onCollected = onCollected;
            pickup._joinManager = joinManager != null ? joinManager : FindAnyObjectByType<PlayerJoinManager>();
            pickup._hoverBaseY = 1.12f;

            pickup.BuildVisuals();
            SpawnShardBurst(position + Vector3.up * 1.1f, burstCount: 18, speed: 3.4f);
            ActiveList.Add(pickup);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.65f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: position);
            Spawned?.Invoke(pickup);
            return pickup;
        }

        /// <summary>Spawns a Crown Piece resolving shard number, boss name, and memory flash from <paramref name="sceneName"/>.</summary>
        public static CrownPiecePickup SpawnForScene(
            Vector3 position,
            string sceneName,
            Action onCollected = null,
            PlayerJoinManager joinManager = null)
        {
            string resolvedScene = string.IsNullOrEmpty(sceneName) ? SceneManager.GetActiveScene().name : sceneName;
            CrownProgressOverlay.TryInfoForScene(resolvedScene, out CrownProgressOverlay.BossShardInfo info);
            return Spawn(position, info.ShardNumber, onCollected, info.GuardianName, info.MemoryFlash, 1.85f, joinManager);
        }

        /// <summary>
        /// Boss-defeat helper: snaps <paramref name="bossPosition"/> cleanly onto arena ground and spawns the stage's
        /// glowing Crown Piece ready for players to walk over and claim.
        /// </summary>
        public static CrownPiecePickup SpawnOnBossDefeat(
            Vector3 bossPosition,
            string sceneName = null,
            Action onCollected = null,
            PlayerJoinManager joinManager = null)
        {
            Vector3 grounded = SnapToGround(bossPosition);
            return SpawnForScene(grounded, sceneName, onCollected, joinManager);
        }

        void OnDestroy()
        {
            ActiveList.Remove(this);
            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null)
                {
                    if (Application.isPlaying) Destroy(_ownedMaterials[i]);
                    else DestroyImmediate(_ownedMaterials[i]);
                }
            }

            _ownedMaterials.Clear();

            for (int i = 0; i < _ownedMeshes.Count; i++)
            {
                if (_ownedMeshes[i] != null)
                {
                    if (Application.isPlaying) Destroy(_ownedMeshes[i]);
                    else DestroyImmediate(_ownedMeshes[i]);
                }
            }

            _ownedMeshes.Clear();
        }

        void Update()
        {
            if (_collected || GamePause.IsPaused)
            {
                return;
            }

            _age += Time.deltaTime;
            AnimateVisuals();

            if (_age < _pickupGraceDelay)
            {
                return;
            }

            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            }

            if (TryFindCollector() != null)
            {
                Collect();
            }
        }

        /// <summary>Immediately collects this Crown Piece (called on player proximity after grace or directly in tests).</summary>
        public bool Collect()
        {
            if (_collected)
            {
                return false;
            }

            _collected = true;
            ActiveList.Remove(this);

            SpawnShardBurst(transform.position + Vector3.up * _hoverBaseY, burstCount: 28, speed: 5.2f);
            SoundPlayer.PlayCue(
                lib => lib.Shard,
                volume: 0.95f,
                pitchJitter: 0f,
                cooldown: 0.1f,
                worldPos: transform.position,
                duckAmbience: true);

            CrownProgressOverlay.ShowShardRecovered(_stageIndex, _bossName, _memoryFlash);

            Action callback = _onCollected;
            _onCollected = null;
            callback?.Invoke();
            Collected?.Invoke(_stageIndex, _bossName);

            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }

            return true;
        }

        PlayerController TryFindCollector()
        {
            if (_joinManager == null)
            {
                return null;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude <= _pickupRadius)
                {
                    return player;
                }
            }

            return null;
        }

        void AnimateVisuals()
        {
            float emerge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_age / 0.35f));

            if (_shardPivot != null)
            {
                float bob = Mathf.Sin(_age * 2.6f) * 0.14f;
                _shardPivot.localPosition = new Vector3(0f, Mathf.Lerp(0.35f, _hoverBaseY, emerge) + bob, 0f);
                _shardPivot.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, emerge);
                _shardPivot.localRotation = Quaternion.Euler(0f, _age * 68f, Mathf.Sin(_age * 1.9f) * 7f);
            }

            if (_haloRing != null)
            {
                float pulse = (1f + 0.08f * Mathf.Sin(_age * 3.2f)) * Mathf.Lerp(0.4f, 1f, emerge);
                _haloRing.localScale = new Vector3(pulse, 1f, pulse);
                _haloRing.localRotation = Quaternion.Euler(0f, -_age * 34f, 0f);
            }

            for (int i = 0; i < _motes.Count; i++)
            {
                if (_motes[i] == null)
                {
                    continue;
                }

                float angle = _age * 1.65f + i * (Mathf.PI * 2f / Mathf.Max(1, _motes.Count));
                float radius = (0.62f + 0.08f * Mathf.Sin(_age * 2.3f + i)) * emerge;
                float y = _hoverBaseY + Mathf.Sin(_age * 2.8f + i * 1.4f) * 0.34f;
                _motes[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                _motes[i].localRotation = Quaternion.Euler(_age * 90f, _age * 120f, 0f);
            }

            if (_pointLight != null)
            {
                _pointLight.intensity = (3.2f + 0.7f * Mathf.Sin(_age * 3.8f)) * emerge;
            }
        }

        void BuildVisuals()
        {
            Material goldMat = CreateLitMaterial("CrownShardGold", GoldOuterColor, GoldEmissionColor, metallic: 0.85f, smoothness: 0.78f);
            Material violetMat = CreateLitMaterial("CrownShardViolet", VioletCoreColor, VioletEmissionColor, metallic: 0.35f, smoothness: 0.85f);
            Material beamMat = CreateTransparentMaterial("CrownLightColumn", LightBeamColor);
            Material haloMat = CreateTransparentMaterial("CrownGroundHalo", HaloRingColor);

            var pivotGo = new GameObject("Crown Shard Pivot");
            pivotGo.transform.SetParent(transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, _hoverBaseY, 0f);
            _shardPivot = pivotGo.transform;

            CreatePrimitivePart("Center Spire", PrimitiveType.Cube, _shardPivot,
                Vector3.zero, Quaternion.Euler(14f, 45f, 14f), new Vector3(0.24f, 0.62f, 0.24f), goldMat);
            CreatePrimitivePart("Left Prong", PrimitiveType.Cube, _shardPivot,
                new Vector3(-0.22f, -0.04f, 0f), Quaternion.Euler(0f, 35f, 22f), new Vector3(0.14f, 0.40f, 0.14f), goldMat);
            CreatePrimitivePart("Right Prong", PrimitiveType.Cube, _shardPivot,
                new Vector3(0.22f, -0.04f, 0f), Quaternion.Euler(0f, -35f, -22f), new Vector3(0.14f, 0.40f, 0.14f), goldMat);
            CreatePrimitivePart("Violet Echo Core", PrimitiveType.Cube, _shardPivot,
                new Vector3(0f, 0.04f, 0f), Quaternion.Euler(45f, 45f, 0f), new Vector3(0.22f, 0.22f, 0.22f), violetMat);

            // Genuinely translucent warm vertical light column rising above the pickup.
            CreatePrimitivePart("Light Column", PrimitiveType.Cylinder, transform,
                new Vector3(0f, 3.2f, 0f), Quaternion.identity, new Vector3(0.64f, 3.2f, 0.64f), beamMat);

            // True hollow concentric ground halo ring (not a solid cylinder disk).
            var haloGo = new GameObject("Ground Halo Ring", typeof(MeshFilter), typeof(MeshRenderer));
            haloGo.transform.SetParent(transform, false);
            haloGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            Mesh ringMesh = CreateHollowRingMesh(innerRadius: 0.72f, outerRadius: 0.96f, segments: 32);
            _ownedMeshes.Add(ringMesh);
            haloGo.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            MeshRenderer haloRenderer = haloGo.GetComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = haloMat;
            haloRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            haloRenderer.receiveShadows = false;
            _haloRing = haloGo.transform;

            // Orbiting golden-violet motes.
            _motes.Clear();
            for (int i = 0; i < 4; i++)
            {
                Material moteMat = i % 2 == 0 ? goldMat : violetMat;
                GameObject mote = CreatePrimitivePart($"Orbit Mote {i + 1}", PrimitiveType.Cube, transform,
                    new Vector3(0.6f, _hoverBaseY, 0f), Quaternion.Euler(45f, 45f, 45f), new Vector3(0.09f, 0.09f, 0.09f), moteMat);
                _motes.Add(mote.transform);
            }

            var lightGo = new GameObject("Crown Aura Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, _hoverBaseY + 0.15f, 0f);
            _pointLight = lightGo.AddComponent<Light>();
            _pointLight.type = LightType.Point;
            _pointLight.color = new Color(1f, 0.84f, 0.56f, 1f);
            _pointLight.range = 6.5f;
            _pointLight.intensity = 3.2f;
            _pointLight.shadows = LightShadows.None;
        }

        static Mesh CreateHollowRingMesh(float innerRadius, float outerRadius, int segments)
        {
            var mesh = new Mesh { name = "CrownHollowRing" };
            int vertCount = segments * 2;
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var triangles = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)segments;
                float angle = t * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                int vi = i * 2;
                vertices[vi] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
                vertices[vi + 1] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);
                normals[vi] = Vector3.up;
                normals[vi + 1] = Vector3.up;
                uvs[vi] = new Vector2(t, 0f);
                uvs[vi + 1] = new Vector2(t, 1f);

                int next = ((i + 1) % segments) * 2;
                int ti = i * 6;
                triangles[ti] = vi;
                triangles[ti + 1] = vi + 1;
                triangles[ti + 2] = next + 1;
                triangles[ti + 3] = vi;
                triangles[ti + 4] = next + 1;
                triangles[ti + 5] = next;
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        static void SpawnShardBurst(Vector3 position, int burstCount, float speed)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            var go = new GameObject("ShardBurst");
            go.transform.position = position;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.65f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(GoldOuterColor, VioletCoreColor);
            main.gravityModifier = -0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "ShardBurstMat" };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                psr.material = mat;
            }

            ps.Play();
            Destroy(go, 1.5f);
        }

        GameObject CreatePrimitivePart(string partName, PrimitiveType type, Transform parent,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go;
        }

        Material CreateLitMaterial(string matName, Color baseColor, Color emissionColor, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }

            _ownedMaterials.Add(mat);
            return mat;
        }

        Material CreateTransparentMaterial(string matName, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            _ownedMaterials.Add(mat);
            return mat;
        }

        static Vector3 SnapToGround(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.point;
            }

            return position;
        }
    }
}
