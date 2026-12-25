using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.Valley;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Unified glowing floating Crown Piece dropped by defeated campaign bosses (Clockhorn Ram #4, Kiln Pangolin #5,
    /// Lantern Heron #6, Belfry Stag #7, Valley Hounds #8, Lantern Keeper #9). Supports both scene-serialized
    /// <see cref="Reveal"/> drops and runtime <see cref="Spawn"/> drops, and triggers the painted 9-spire
    /// <see cref="CrownProgressOverlay"/> on collection.
    /// </summary>
    public sealed class BossCrownDrop : MonoBehaviour
    {
        const float PickupRadius = 2.4f;
        const float BobSpeed = 2.6f;
        const float BobHeight = 0.22f;
        const float SpinSpeed = 78f;

        static readonly Color CrownGold = new Color(1f, 0.86f, 0.34f, 1f);
        static readonly Color CrownBright = new Color(1f, 0.96f, 0.72f, 1f);
        static readonly Color CrownViolet = new Color(0.76f, 0.48f, 1f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] string _pieceTitle = "CROWN PIECE RECOVERED";
        [SerializeField] string _pieceSubtitle = "Another fragment of the shattered crown returns.";
        [SerializeField, Min(1)] int _filledShards = 8;
        [SerializeField, Min(1)] int _totalShards = 9;

        IReadOnlyList<PlayerController> _playersOverride;
        string _bossName = "";
        Transform _visualRoot;
        Transform _ring;
        SmallLight _light;
        Material _goldMat;
        Material _auraMat;
        Mesh _haloMesh;
        Vector3 _basePos;

        float _pendingDelay = -1f;
        bool _revealed;
        bool _collected;
        float _revealTime;

        public bool IsRevealed => _revealed;
        public bool IsShown => _revealed && !_collected;
        public bool IsCollected => _collected;
        public string PieceSubtitle => _pieceSubtitle;
        public int TotalShards => _totalShards;

        public event Action Collected;

        /// <summary>Spawns a glowing floating Crown Piece at runtime after a short delay.</summary>
        public static BossCrownDrop Spawn(
            Vector3 worldPos,
            IReadOnlyList<PlayerController> players,
            string bossName,
            int shardNumber,
            float delay = 0.8f,
            Material debrisMaterial = null)
        {
            var host = new GameObject($"Crown Piece ({bossName})");
            host.transform.position = worldPos;
            var drop = host.AddComponent<BossCrownDrop>();
            drop._playersOverride = players;
            drop._bossName = bossName ?? string.Empty;
            drop._pieceTitle = string.IsNullOrEmpty(bossName) ? "CROWN PIECE RECOVERED" : bossName.ToUpperInvariant();
            drop._filledShards = Mathf.Clamp(shardNumber, 1, CrownProgressOverlay.TotalCrownPieces);
            drop._totalShards = CrownProgressOverlay.TotalCrownPieces;
            drop._debrisMaterial = debrisMaterial;
            drop._basePos = worldPos;
            drop._pendingDelay = Mathf.Max(0f, delay);
            if (drop._pendingDelay <= 0f)
            {
                drop.Reveal(worldPos);
            }

            return drop;
        }

        void Awake()
        {
            _basePos = transform.position;
            BuildVisual();
            SetVisualActive(false);
        }

        void OnDestroy()
        {
            DestroySafe(_goldMat);
            DestroySafe(_auraMat);
            DestroySafe(_haloMesh);
        }

        /// <summary>Reveals the floating Crown Piece at <paramref name="worldPosition"/> with a celebratory burst.</summary>
        public void Reveal(Vector3 worldPosition)
        {
            if (_collected)
            {
                return;
            }

            _pendingDelay = -1f;
            _basePos = worldPosition;
            transform.position = _basePos;
            _revealed = true;
            _revealTime = 0f;
            SetVisualActive(true);

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _basePos);
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, _basePos + Vector3.up * 0.9f, Vector3.up, CrownGold, CrownViolet, 24, 5.5f, 0.18f);
            }
        }

        /// <summary>Hides and resets the drop (e.g. on boss fight reset).</summary>
        public void ResetDrop()
        {
            _pendingDelay = -1f;
            _revealed = false;
            _collected = false;
            _revealTime = 0f;
            SetVisualActive(false);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_pendingDelay >= 0f && !_revealed && !_collected)
            {
                _pendingDelay -= Time.deltaTime;
                if (_pendingDelay <= 0f)
                {
                    Reveal(_basePos);
                }

                return;
            }

            if (!_revealed || _collected)
            {
                return;
            }

            _revealTime += Time.deltaTime;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_revealTime / 0.65f));
            float bob = Mathf.Sin(_revealTime * BobSpeed) * BobHeight;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = new Vector3(0f, Mathf.Lerp(0.25f, 1.15f, rise) + bob, 0f);
                _visualRoot.localRotation = Quaternion.Euler(0f, _revealTime * SpinSpeed, 0f);
                float scale = Mathf.Lerp(0.2f, 1f, rise);
                _visualRoot.localScale = Vector3.one * scale;
            }

            if (_ring != null)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(_revealTime * 4.2f);
                _ring.localScale = new Vector3(1.35f * pulse, 1f, 1.35f * pulse);
                _ring.localRotation = Quaternion.Euler(0f, -_revealTime * 42f, 0f);
            }

            if (_revealTime >= 0.45f && AnyLivingPlayerNear())
            {
                Collect();
            }
        }

        bool AnyLivingPlayerNear()
        {
            IReadOnlyList<PlayerController> players = _playersOverride ?? (_joinManager != null ? _joinManager.Players : null);
            if (players == null)
            {
                return false;
            }

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - _basePos;
                if (Mathf.Abs(off.y) < 2.8f && new Vector2(off.x, off.z).magnitude <= PickupRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Collects the crown piece immediately (also callable from tests).</summary>
        public void Collect()
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            _revealed = false;
            _pendingDelay = -1f;
            SetVisualActive(false);

            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.98f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _basePos, duckAmbience: true);
            CameraShake.Add(0.32f);

            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, _basePos + Vector3.up * 1.1f, Vector3.up, CrownGold, CrownViolet, 36, 7.2f, 0.22f);
            }

            string label = !string.IsNullOrEmpty(_bossName) ? _bossName : _pieceTitle;
            CrownProgressOverlay.ShowShardRecovered(Mathf.Clamp(_filledShards, 1, CrownProgressOverlay.TotalCrownPieces), label);
            Collected?.Invoke();
        }

        void BuildVisual()
        {
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (glow != null)
            {
                _goldMat = new Material(glow) { name = "BossCrownGold", hideFlags = HideFlags.DontSave };
                if (_goldMat.HasProperty("_BaseColor"))
                {
                    _goldMat.SetColor("_BaseColor", CrownGold);
                    if (_goldMat.HasProperty("_Strength")) _goldMat.SetFloat("_Strength", 2.2f);
                }
                else
                {
                    _goldMat.color = CrownGold;
                }
            }

            _auraMat = CreateMemoryHaloMaterial("BossCrownAura",
                new Color(0.76f, 0.50f, 0.16f), CrownGold, CrownBright, alpha: 0.34f);
            _haloMesh = CreateHaloRingMesh(innerRadius: 0.72f, outerRadius: 1.0f, segments: 32);

            _visualRoot = new GameObject("Crown Visual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localPosition = new Vector3(0f, 1.15f, 0f);

            // Sculpted golden shard core + 3-prong crown crest.
            CreateFacet("Core Shard", _visualRoot, Vector3.zero, Quaternion.Euler(45f, 0f, 45f), new Vector3(0.38f, 0.62f, 0.38f), _goldMat);
            CreateFacet("Outer Prong L", _visualRoot, new Vector3(-0.26f, 0.18f, 0f), Quaternion.Euler(0f, 0f, 18f), new Vector3(0.14f, 0.44f, 0.14f), _goldMat);
            CreateFacet("Outer Prong R", _visualRoot, new Vector3(0.26f, 0.18f, 0f), Quaternion.Euler(0f, 0f, -18f), new Vector3(0.14f, 0.44f, 0.14f), _goldMat);
            CreateFacet("Center Spire", _visualRoot, new Vector3(0f, 0.28f, 0f), Quaternion.identity, new Vector3(0.16f, 0.56f, 0.16f), _goldMat);

            GameObject ringGo = new GameObject("Crown Halo");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = _haloMesh;
            MeshRenderer ringRenderer = ringGo.AddComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = _auraMat;
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;
            _ring = ringGo.transform;

            GameObject lightGo = new GameObject("Crown Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            _light = lightGo.AddComponent<SmallLight>();
            _light.SetColor(new Color(1.5f, 1.15f, 0.45f));
            _light.SetReach(6.5f);
            _light.Glow = 1f;
        }

        static void CreateFacet(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroySafe(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            if (mat != null)
            {
                r.sharedMaterial = mat;
            }

            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void SetVisualActive(bool active)
        {
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(active);
            if (_ring != null) _ring.gameObject.SetActive(active);
            if (_light != null) _light.enabled = active;
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        static Material CreateMemoryHaloMaterial(string matName, Color deep, Color bright, Color rim, float alpha)
        {
            Shader shader = Shader.Find("Echo/Memory") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader) { name = matName, hideFlags = HideFlags.DontSave };
            if (mat.HasProperty("_Deep"))
            {
                mat.SetColor("_Deep", deep);
                mat.SetColor("_Bright", bright);
                mat.SetColor("_Rim", rim);
                mat.SetFloat("_RimStrength", 1.75f);
                mat.SetFloat("_Alpha", alpha);
                mat.SetFloat("_Fade", 1f);
            }
            else
            {
                mat.color = new Color(bright.r, bright.g, bright.b, alpha);
            }

            return mat;
        }

        static Mesh CreateHaloRingMesh(float innerRadius, float outerRadius, int segments)
        {
            int count = Mathf.Max(12, segments);
            var verts = new Vector3[count * 2];
            var normals = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI * 2f * i / count;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[i * 2 + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);
                normals[i * 2] = Vector3.up;
                normals[i * 2 + 1] = Vector3.up;
                colors[i * 2] = new Color(0.5f, 0.95f, 0.5f, 1f);
                colors[i * 2 + 1] = new Color(0.5f, 0.45f, 0.5f, 1f);

                int next = (i + 1) % count;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = next * 2 + 1;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2;
                tris[t + 5] = next * 2 + 1;
            }

            var mesh = new Mesh { name = "TranslucentHaloRing", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
