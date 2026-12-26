using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Lightweight self-attaching runtime installer (invoked from <see cref="Echo.UI.SceneFadeIn"/>) that:
    /// 0) Makes every <see cref="LooseGood"/> breakable, those that were cut out of the sculpted lands.
    /// 1) Scans static decorative prop objects named Crate, Box, Barrel, Basket, Cask, Pot, Urn, Jar, or Keg
    ///    (without skipping structural scenery folders like Ground/House/Wall/Bridge) and attaches <see cref="BreakableCrate"/>.
    /// 2) Invokes <see cref="StageBreakableCratePlacer"/> on gameplay stages that have fewer than 12 breakable props
    ///    (e.g. stages whose props were merged inside FBXs) so every campaign stage has 15–24 real grounded breakables.
    /// </summary>
    public sealed class BreakableCrateInstaller : MonoBehaviour
    {
        public const int MinStageBreakables = 12;
        public const int TargetStageBreakables = 18;

        const float MinPropSize = 0.22f;
        const float MaxPropSize = 5.5f;

        static readonly HashSet<string> BreakableTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Crate", "Crates",
            "Box", "Boxes",
            "Barrel", "Barrels",
            "Basket", "Baskets",
            "Cask", "Casks",
            "Pot", "Pots",
            "Urn", "Urns",
            "Jar", "Jars",
            "Keg", "Kegs",
            "Cargo",
        };

        static readonly HashSet<string> ExcludedCandidateTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Lift", "Hoist", "Wagon", "Bridge", "Lever", "Ropeway", "Raft", "Boat", "Wheel",
            "Gate", "Door", "Switch", "Valve", "Winch", "Checkpoint", "Beacon", "Bell", "Spring",
            "Trigger", "Zone", "Boundary", "Wall", "Floor", "Ground", "Terrain", "House", "Roof",
            "Player", "Enemy", "Boss", "Hare", "Crab", "Stag", "Ram", "Heron", "Hound", "Pangolin",
            "Machine", "Customs", "Lantern", "UI", "Canvas", "Camera", "Light", "Collider", "Hitbox",
        };

        public int InstalledCount { get; private set; }
        public int ScannedCount { get; private set; }
        public int PlacedCount { get; private set; }

        /// <summary>Unseen boxes that stood in for crates and went.</summary>
        public int SettledCount { get; private set; }

        /// <summary>Attaches a <see cref="BreakableCrateInstaller"/> to <paramref name="host"/> and installs crates once.</summary>
        public static BreakableCrateInstaller Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out BreakableCrateInstaller installer))
            {
                installer = host.AddComponent<BreakableCrateInstaller>();
            }

            return installer;
        }

        /// <summary>
        /// Pure name matcher using word &amp; CamelCase token splitting so <c>SM_Barrels</c> and <c>OC_HarvestBasket</c>
        /// match cleanly while <c>FL_Turn</c>, <c>Furnace</c>, <c>Spotlight</c>, and <c>Lift Box</c> are rejected.
        /// </summary>
        public static bool IsBreakablePropName(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                return false;
            }

            bool matched = false;
            int len = objectName.Length;
            int start = -1;
            for (int i = 0; i <= len; i++)
            {
                bool isLetter = i < len && char.IsLetter(objectName[i]);
                bool camelSplit = isLetter && start >= 0 && char.IsUpper(objectName[i]) && char.IsLower(objectName[i - 1]);

                if ((!isLetter || camelSplit) && start >= 0)
                {
                    string token = objectName.Substring(start, i - start);
                    if (ExcludedCandidateTokens.Contains(token))
                    {
                        return false;
                    }

                    if (BreakableTokens.Contains(token))
                    {
                        matched = true;
                    }

                    start = camelSplit ? i : -1;
                }
                else if (isLetter && start < 0)
                {
                    start = i;
                }
            }

            return matched;
        }

        void Awake()
        {
            InstallAll(gameObject.scene);
        }

        /// <summary>Scans decorative props AND tops up gameplay scenes with crafted breakable crates/barrels.</summary>
        public void InstallAll(Scene scene)
        {
            ScannedCount = InstallInScene(scene);
            PlacedCount = StageBreakableCratePlacer.PopulateIfNeeded(scene, ScannedCount, MinStageBreakables, TargetStageBreakables);
            InstalledCount = ScannedCount + PlacedCount;
            SettledCount = BreakableCrateSolids.Settle(AllInScene(scene));
        }

        static List<BreakableCrate> AllInScene(Scene scene)
        {
            var all = new List<BreakableCrate>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                all.AddRange(root.GetComponentsInChildren<BreakableCrate>());
            }

            return all;
        }

        /// <summary>Scans <paramref name="scene"/> and attaches <see cref="BreakableCrate"/> to eligible decorative props.</summary>
        public static int InstallInScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                return 0;
            }

            int installed = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null)
                {
                    installed += InstallLoose(roots[i]);
                    installed += ScanHierarchy(roots[i].transform);
                }
            }

            return installed;
        }

        /// <summary>Those are known to be crates, so neither their name nor what they hang on matters, and they stop people from the start.</summary>
        static int InstallLoose(GameObject root)
        {
            int installed = 0;
            foreach (LooseGood good in root.GetComponentsInChildren<LooseGood>())
            {
                if (good.GetComponent<BreakableCrate>() != null)
                {
                    continue;
                }

                if (good.GetComponent<Collider>() == null)
                {
                    var box = good.gameObject.AddComponent<BoxCollider>();
                    box.center = good.Box.center;
                    box.size = good.Box.size;
                }

                good.gameObject.AddComponent<BreakableCrate>();
                installed++;
            }

            return installed;
        }

        static int ScanHierarchy(Transform current)
        {
            if (current == null || !current.gameObject.activeInHierarchy)
            {
                return 0;
            }

            // Skip subtrees owned by rigidbodies, actors, bosses, or gameplay puzzle mechanisms,
            // while still descending through structural scenery folders (Ground, House, Wall, Bridge, Land, Town).
            if (IsGameplaySubtree(current))
            {
                return 0;
            }

            if (current.GetComponent<BreakableCrate>() != null)
            {
                return 0;
            }

            if (IsBreakablePropName(current.name) && !HasNamedBreakableChildren(current))
            {
                if (TryInstallOn(current))
                {
                    return 1;
                }
            }

            int count = 0;
            int childCount = current.childCount;
            for (int i = 0; i < childCount; i++)
            {
                count += ScanHierarchy(current.GetChild(i));
            }

            return count;
        }

        static bool HasNamedBreakableChildren(Transform parent)
        {
            int childCount = parent.childCount;
            for (int i = 0; i < childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child != null && child.gameObject.activeInHierarchy && IsBreakablePropName(child.name))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsGameplaySubtree(Transform target)
        {
            if (target.GetComponent<Rigidbody>() != null || target.GetComponent<CharacterController>() != null)
            {
                return true;
            }

            // Skip objects carrying Echo gameplay MonoBehaviours (lifts, ropeways, enemies, bosses, puzzles, checkpoints, etc.).
            MonoBehaviour[] scripts = target.GetComponents<MonoBehaviour>();
            for (int i = 0; i < scripts.Length; i++)
            {
                MonoBehaviour mb = scripts[i];
                if (mb == null || mb is BreakableCrate || mb is BreakableCrateInstaller)
                {
                    continue;
                }

                string ns = mb.GetType().Namespace ?? string.Empty;
                if (ns.StartsWith("Echo.", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static bool TryInstallOn(Transform target)
        {
            if (target.GetComponentInChildren<Rigidbody>(true) != null)
            {
                return false;
            }

            MonoBehaviour[] childScripts = target.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < childScripts.Length; i++)
            {
                MonoBehaviour mb = childScripts[i];
                if (mb == null || mb is BreakableCrate)
                {
                    continue;
                }

                string ns = mb.GetType().Namespace ?? string.Empty;
                if (ns.StartsWith("Echo.", StringComparison.Ordinal))
                {
                    return false;
                }
            }

            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && colliders[i].isTrigger)
                {
                    return false;
                }
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return false;
            }

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    worldBounds.Encapsulate(renderers[i].bounds);
                }
            }

            float maxExtent = Mathf.Max(worldBounds.size.x, Mathf.Max(worldBounds.size.y, worldBounds.size.z));
            if (maxExtent < MinPropSize || maxExtent > MaxPropSize)
            {
                return false;
            }

            if (colliders.Length == 0)
            {
                BreakableCrate.AddBoxes(target, worldBounds, trigger: true);
            }

            target.gameObject.AddComponent<BreakableCrate>();
            return true;
        }
    }
}
