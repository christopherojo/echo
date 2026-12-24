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
    /// Universal glowing floating Crown Shard pickup dropped by any defeated campaign boss.
    /// Renders a sculpted golden-violet faceted floating crown fragment rotating inside a warm light column
    /// with orbiting motes and a ground halo ring. Walking over it with any living player plays the shard chime,
    /// triggers <see cref="CrownProgressOverlay"/>, and invokes <c>onCollected</c>.
    /// </summary>
    public sealed class CrownPiecePickup : MonoBehaviour
    {
        static readonly Color GoldOuterColor = new Color(0.98f, 0.80f, 0.34f, 1f);
        static readonly Color GoldEmissionColor = new Color(0.85f, 0.62f, 0.16f, 1f);
        static readonly Color VioletCoreColor = new Color(0.74f, 0.44f, 1.00f, 1f);
        static readonly Color VioletEmissionColor = new Color(0.62f, 0.28f, 0.96f, 1f);
        static readonly Color LightBeamColor = new Color(1.00f, 0.86f, 0.48f, 0.22f);
        static readonly Color HaloRingColor = new Color(0.96f, 0.78f, 0.38f, 0.55f);

        static readonly List<CrownPiecePickup> ActiveList = new List<CrownPiecePickup>();

        /// <summary>Raised whenever a <see cref="CrownPiecePickup"/> is spawned.</summary>
        public static event Action<CrownPiecePickup> Spawned;

        /// <summary>Raised whenever a <see cref="CrownPiecePickup"/> is collected (passes 1-based shard index and guardian name).</summary>
        public static event Action<int, string> Collected;

        /// <summary>All currently active uncollected Crown Piece pickups in the scene.</summary>
        public static IReadOnlyList<CrownPiecePickup> ActivePickups => ActiveList;

        readonly List<Material> _ownedMaterials = new List<Material>();
        readonly List<Transform> _motes = new List<Transform>();

        PlayerJoinManager _joinManager;
        Transform _shardPivot;
        Transform _haloRing;
        Light _pointLight;

        int _stageIndex = 1;
        string _bossName;
        string _memoryFlash;
        float _pickupRadius = 1.85f;
        float _hoverBaseY;
        float _age;
        bool _collected;
        Action _onCollected;

        public int StageIndex => _stageIndex;
        public string BossName => _bossName;
        public float PickupRadius => _pickupRadius;
        public bool IsCollected => _collected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ActiveList.Clear();
            Spawned = null;
            Collected = null;
        }

        /// <summary>
        /// Spawns a floating golden-violet Crown Shard at <paramref name="position"/> for <paramref name="stageIndex"/>
        /// (1..8). When any living player touches it, triggers <see cref="CrownProgressOverlay"/> and <paramref name="onCollected"/>.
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
            pickup._onCollected = onCollected;
            pickup._joinManager = joinManager != null ? joinManager : FindAnyObjectByType<PlayerJoinManager>();
            pickup._hoverBaseY = 1.12f;

            pickup.BuildVisuals();
            ActiveList.Add(pickup);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: position);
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
                    if (Application.isPlaying)
                    {
                        Destroy(_ownedMaterials[i]);
                    }
                    else
                    {
                        DestroyImmediate(_ownedMaterials[i]);
                    }
                }
            }

            _ownedMaterials.Clear();
        }

        void Update()
        {
            if (_collected || GamePause.IsPaused)
            {
                return;
            }

            _age += Time.deltaTime;
            AnimateVisuals();

            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            }

            if (TryFindCollector() != null)
            {
                Collect();
            }
        }

        /// <summary>Immediately collects this Crown Piece (called on player proximity or directly in tests).</summary>
        public bool Collect()
        {
            if (_collected)
            {
                return false;
            }

            _collected = true;
            ActiveList.Remove(this);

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
            if (_shardPivot != null)
            {
                float bob = Mathf.Sin(_age * 2.6f) * 0.14f;
                _shardPivot.localPosition = new Vector3(0f, _hoverBaseY + bob, 0f);
                _shardPivot.localRotation = Quaternion.Euler(0f, _age * 68f, Mathf.Sin(_age * 1.9f) * 7f);
            }

            if (_haloRing != null)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(_age * 3.2f);
                _haloRing.localScale = new Vector3(1.55f * pulse, 0.03f, 1.55f * pulse);
                _haloRing.localRotation = Quaternion.Euler(0f, -_age * 34f, 0f);
            }

            for (int i = 0; i < _motes.Count; i++)
            {
                if (_motes[i] == null)
                {
                    continue;
                }

                float angle = _age * 1.65f + i * (Mathf.PI * 2f / Mathf.Max(1, _motes.Count));
                float radius = 0.62f + 0.08f * Mathf.Sin(_age * 2.3f + i);
                float y = _hoverBaseY + Mathf.Sin(_age * 2.8f + i * 1.4f) * 0.34f;
                _motes[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                _motes[i].localRotation = Quaternion.Euler(_age * 90f, _age * 120f, 0f);
            }

            if (_pointLight != null)
            {
                _pointLight.intensity = 3.2f + 0.7f * Mathf.Sin(_age * 3.8f);
            }
        }

        void BuildVisuals()
        {
            Material goldMat = CreateLitMaterial("CrownShardGold", GoldOuterColor, GoldEmissionColor, metallic: 0.85f, smoothness: 0.78f);
            Material violetMat = CreateLitMaterial("CrownShardViolet", VioletCoreColor, VioletEmissionColor, metallic: 0.35f, smoothness: 0.85f);
            Material beamMat = CreateTransparentMaterial("CrownLightColumn", LightBeamColor);
            Material haloMat = CreateTransparentMaterial("CrownGroundHalo", HaloRingColor);

            // Pivot for rotating faceted crown shard cluster.
            var pivotGo = new GameObject("Crown Shard Pivot");
            pivotGo.transform.SetParent(transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, _hoverBaseY, 0f);
            _shardPivot = pivotGo.transform;

            // Central golden crown spire facet.
            CreatePrimitivePart("Center Spire", PrimitiveType.Cube, _shardPivot,
                Vector3.zero, Quaternion.Euler(14f, 45f, 14f), new Vector3(0.24f, 0.62f, 0.24f), goldMat);

            // Flanking golden crown prongs (gives unmistakable crown fragment silhouette).
            CreatePrimitivePart("Left Prong", PrimitiveType.Cube, _shardPivot,
                new Vector3(-0.22f, -0.04f, 0f), Quaternion.Euler(0f, 35f, 22f), new Vector3(0.14f, 0.40f, 0.14f), goldMat);
            CreatePrimitivePart("Right Prong", PrimitiveType.Cube, _shardPivot,
                new Vector3(0.22f, -0.04f, 0f), Quaternion.Euler(0f, -35f, -22f), new Vector3(0.14f, 0.40f, 0.14f), goldMat);

            // Luminous violet echo core diamond nestled in the crown fragment.
            CreatePrimitivePart("Violet Echo Core", PrimitiveType.Cube, _shardPivot,
                new Vector3(0f, 0.04f, 0f), Quaternion.Euler(45f, 45f, 0f), new Vector3(0.22f, 0.22f, 0.22f), violetMat);

            // Warm vertical light column rising above the pickup.
            CreatePrimitivePart("Light Column", PrimitiveType.Cylinder, transform,
                new Vector3(0f, 3.2f, 0f), Quaternion.identity, new Vector3(0.68f, 3.2f, 0.68f), beamMat);

            // Ground halo ring.
            GameObject halo = CreatePrimitivePart("Ground Halo", PrimitiveType.Cylinder, transform,
                new Vector3(0f, 0.04f, 0f), Quaternion.identity, new Vector3(1.55f, 0.03f, 1.55f), haloMat);
            _haloRing = halo.transform;

            // Orbiting golden-violet motes.
            _motes.Clear();
            for (int i = 0; i < 4; i++)
            {
                Material moteMat = i % 2 == 0 ? goldMat : violetMat;
                GameObject mote = CreatePrimitivePart($"Orbit Mote {i + 1}", PrimitiveType.Cube, transform,
                    new Vector3(0.6f, _hoverBaseY, 0f), Quaternion.Euler(45f, 45f, 45f), new Vector3(0.09f, 0.09f, 0.09f), moteMat);
                _motes.Add(mote.transform);
            }

            // Warm golden-violet point light.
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
                if (Application.isPlaying)
                {
                    Destroy(col);
                }
                else
                {
                    DestroyImmediate(col);
                }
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
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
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
