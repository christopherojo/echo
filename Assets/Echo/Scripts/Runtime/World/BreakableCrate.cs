using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Reward popped when a breakable decorative crate rolls a 1-in-15 loot hit.</summary>
    public enum CrateLootKind
    {
        None = 0,
        HealthOrb = 1,
        MemoryExp = 2,
        EchoCharge = 3,
    }

    /// <summary>
    /// Pure-C# 1-in-15 (~6.7%) fair loot roller for <see cref="BreakableCrate"/>.
    /// Uses a 15-slot bag / cadence or explicit probability roll so players reliably see roughly 1 reward per 15 broken props
    /// without frustrating endless dry streaks, cycling evenly across Health Orb, +15 EXP, and +1 Echo Charge.
    /// </summary>
    public static class BreakableCrateLoot
    {
        public const int DropInterval = 15;
        public const float DropChance = 1f / DropInterval;
        public const int ExpBurstAmount = 15;

        static int _breaksSinceLastDrop;
        static int _rewardCycle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _breaksSinceLastDrop = 0;
            _rewardCycle = 0;
        }

        /// <summary>Resets global break cadence (for deterministic unit tests).</summary>
        public static void Reset()
        {
            _breaksSinceLastDrop = 0;
            _rewardCycle = 0;
        }

        /// <summary>
        /// Pure deterministic roll given <paramref name="roll01"/> in [0, 1) and <paramref name="rewardIndex"/>.
        /// Triggers when <paramref name="roll01"/> &lt; 1/15 (~6.67%).
        /// </summary>
        public static CrateLootKind RollPure(float roll01, int rewardIndex)
        {
            if (roll01 < 0f || roll01 >= DropChance)
            {
                return CrateLootKind.None;
            }

            int slot = ((rewardIndex % 3) + 3) % 3;
            return slot switch
            {
                0 => CrateLootKind.HealthOrb,
                1 => CrateLootKind.MemoryExp,
                _ => CrateLootKind.EchoCharge,
            };
        }

        /// <summary>
        /// Fair session roll: each break rolls 1 in <paramref name="interval"/>, and after so many without a drop the last one gives.
        /// </summary>
        public static CrateLootKind RollNext(float roll01, int interval = DropInterval)
        {
            _breaksSinceLastDrop++;
            bool hit = roll01 >= 0f && roll01 < 1f / interval || _breaksSinceLastDrop >= interval;
            if (!hit)
            {
                return CrateLootKind.None;
            }

            _breaksSinceLastDrop = 0;
            int slot = _rewardCycle++ % 3;
            return slot switch
            {
                0 => CrateLootKind.HealthOrb,
                1 => CrateLootKind.MemoryExp,
                _ => CrateLootKind.EchoCharge,
            };
        }
    }

    /// <summary>
    /// Attached at runtime to decorative static crates, boxes, barrels, baskets, casks, pots, jars, and urns by
    /// <see cref="BreakableCrateInstaller"/>. Shatters cleanly on any player or echo strike with wooden shards,
    /// crack SFX, disabled mesh/collider, and a fair 1-in-15 loot roll (Health Orb, +15 EXP, or +1 Echo Charge).
    /// </summary>
    public sealed class BreakableCrate : MonoBehaviour, IHittable
    {
        static readonly Color WoodLight = new Color(0.68f, 0.46f, 0.25f);
        static readonly Color WoodDark = new Color(0.38f, 0.23f, 0.12f);
        static readonly Color ExpColor = new Color(0.84f, 0.64f, 1.0f);
        static readonly Color EchoColor = new Color(0.42f, 0.92f, 1.0f);

        Renderer[] _renderers;
        Collider[] _colliders;
        Bounds _body;
        bool _broken;
        readonly List<Renderer> _hidden = new List<Renderer>();
        readonly List<Collider> _opened = new List<Collider>();

        /// <summary>The room it takes up, or took up before it broke.</summary>
        public Bounds Body
        {
            get
            {
                EnsureCached();
                return _body;
            }
        }

        public bool IsBroken => _broken;
        public bool IsFoe => false;

        /// <summary>Last loot rolled when broken (for tests).</summary>
        public CrateLootKind LastLoot { get; private set; }

        void Awake()
        {
            EnsureCached();
        }

        void EnsureCached()
        {
            if (_renderers == null)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
                _body = new Bounds(transform.position + Vector3.up * 0.45f, Vector3.one * 0.9f);
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (i == 0)
                    {
                        _body = _renderers[i].bounds;
                    }
                    else
                    {
                        _body.Encapsulate(_renderers[i].bounds);
                    }
                }
            }

            if (_colliders == null)
            {
                _colliders = GetComponentsInChildren<Collider>(true);
            }
        }

        /// <summary>Gives it a body that stops people, unless it has one already.</summary>
        internal void MakeSolid()
        {
            EnsureCached();
            foreach (Collider collider in _colliders)
            {
                if (collider != null && collider.enabled && !collider.isTrigger)
                {
                    return;
                }
            }

            AddBoxes(transform, _body, trigger: false);
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        /// <summary>A box round each of its meshes, turned as the mesh is; round the whole of it if it has none.</summary>
        internal static void AddBoxes(Transform target, Bounds whole, bool trigger)
        {
            bool any = false;
            foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>())
            {
                // A statically batched piece has the mesh of the whole batch, so only its place in the world says how large it is.
                if (renderer.isPartOfStaticBatch || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                {
                    Upright(renderer.bounds);
                }
                else
                {
                    var box = renderer.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = trigger;
                    box.center = filter.sharedMesh.bounds.center;
                    box.size = filter.sharedMesh.bounds.size;
                }

                any = true;
            }

            if (!any)
            {
                Upright(whole);
            }

            void Upright(Bounds bounds)
            {
                var body = new GameObject("Body");
                body.transform.position = bounds.center;
                body.transform.SetParent(target, true);
                var box = body.AddComponent<BoxCollider>();
                box.isTrigger = trigger;
                box.size = bounds.size;
            }
        }

        /// <summary>Shatters this decorative prop on any player or echo attack.</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            if (_broken)
            {
                return false;
            }

            EnsureCached();
            _broken = true;
            Vector3 center = ComputeCenter();
            Vector3 spray = hit.Direction.sqrMagnitude > 1e-4f
                ? (hit.Direction.normalized + Vector3.up * 0.75f).normalized
                : Vector3.up;

            // Disable meshes and colliders cleanly so players can walk through shattered debris.
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null && _renderers[i].enabled)
                    {
                        _renderers[i].enabled = false;
                        _hidden.Add(_renderers[i]);
                    }
                }
            }

            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null && _colliders[i].enabled)
                    {
                        _colliders[i].enabled = false;
                        _opened.Add(_colliders[i]);
                    }
                }
            }

            if (Application.isPlaying)
            {
                Material debris = ShardBurst.DefaultMaterial;
                if (debris != null)
                {
                    ShardBurst.Spawn(debris, center, spray, WoodLight, WoodDark, 14, 5.2f, 0.16f, settle: true);
                }

                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.72f, pitchJitter: 0.08f, cooldown: 0.04f, worldPos: center);
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.45f, pitchJitter: 0.12f, cooldown: 0.05f, worldPos: center);
                CameraShake.Add(0.08f);
            }

            CrateLootKind loot = BreakableCrateLoot.RollNext(Random.value, Menus.SettingsService.Current.CrateInterval);
            LastLoot = loot;
            if (Application.isPlaying && loot != CrateLootKind.None)
            {
                GrantLoot(loot, center, hit.AttackerIndex);
            }

            // What stood on it comes down with it.
            foreach (BreakableCrate above in BreakableCrateSolids.LeftInTheAir(this))
            {
                above.ReceiveHit(hit);
            }

            return false;
        }

        /// <summary>Whole again, as it was before it broke.</summary>
        public void Mend()
        {
            _hidden.ForEach(renderer => renderer.enabled = true);
            _opened.ForEach(collider => collider.enabled = true);
            _hidden.Clear();
            _opened.Clear();
            _broken = false;
        }

        /// <summary>Those that broke in there stand again: a boss fight that begins anew begins with them.</summary>
        public static void MendAll(System.Func<Vector3, bool> inside)
        {
            foreach (BreakableCrate crate in FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None))
            {
                if (crate._broken && inside(crate.Body.center))
                {
                    crate.Mend();
                }
            }
        }

        Vector3 ComputeCenter()
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        return _renderers[i].bounds.center;
                    }
                }
            }

            return transform.position + Vector3.up * 0.45f;
        }

        static void GrantLoot(CrateLootKind loot, Vector3 center, int attackerIndex)
        {
            PlayerJoinManager join = FindAnyObjectByType<PlayerJoinManager>();
            IReadOnlyList<PlayerController> players = join != null ? join.Players : null;

            switch (loot)
            {
                case CrateLootKind.HealthOrb:
                    if (players != null && players.Count > 0)
                    {
                        EchoFlaskConfig config = EchoFlaskLink.Load();
                        HealthOrb.SpawnSingle(center, config != null ? config.HealthOrbHeal : 14f, players);
                    }
                    break;

                case CrateLootKind.MemoryExp:
                    if (players != null && players.Count > 0)
                    {
                        MemoryOrb.SpawnAmount(center, BreakableCrateLoot.ExpBurstAmount, players, orbCount: 3);
                    }
                    break;

                case CrateLootKind.EchoCharge:
                    if (TryGrantEchoCharge(players, attackerIndex, center))
                    {
                        SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.65f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: center);
                        FloatingText.Spawn(center + Vector3.up * 1.15f, "+1", EchoColor);
                    }
                    else if (players != null && players.Count > 0)
                    {
                        // If all echo charges are already full, fall back to +15 EXP so the roll never feels wasted.
                        MemoryOrb.SpawnAmount(center, BreakableCrateLoot.ExpBurstAmount, players, orbCount: 3);
                    }
                    break;
            }
        }

        static bool TryGrantEchoCharge(IReadOnlyList<PlayerController> players, int attackerIndex, Vector3 center)
        {
            if (players == null || players.Count == 0)
            {
                return false;
            }

            if (attackerIndex >= 0 && attackerIndex < players.Count)
            {
                PlayerController attacker = players[attackerIndex];
                if (attacker != null && !attacker.IsDead && attacker.TryGetComponent(out EchoCaster caster) && caster.Charges != null
                    && caster.Charges.AddCharge(1))
                {
                    return true;
                }
            }

            PlayerController nearest = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p == null || p.IsDead)
                {
                    continue;
                }

                float d = (p.transform.position - center).sqrMagnitude;
                if (d < bestSq)
                {
                    bestSq = d;
                    nearest = p;
                }
            }

            return nearest != null && nearest.TryGetComponent(out EchoCaster nearCaster) && nearCaster.Charges != null
                && nearCaster.Charges.AddCharge(1);
        }
    }
}
