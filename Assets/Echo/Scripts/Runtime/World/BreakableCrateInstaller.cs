using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Lightweight self-attaching runtime installer (invoked from <see cref="Echo.UI.SceneFadeIn"/>) that scans
    /// static decorative prop objects named Crate, Box, Barrel, Basket, Cask, Pot, Urn, Jar, or Keg and attaches
    /// <see cref="BreakableCrate"/> while strictly skipping gameplay mechanisms, moving platforms, actors, bosses,
    /// triggers, and rigidbodies. Zero scene file edits required.
    /// </summary>
    public sealed class BreakableCrateInstaller : MonoBehaviour
    {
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

        static readonly HashSet<string> ExcludedTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Lift", "Hoist", "Wagon", "Bridge", "Lever", "Ropeway", "Raft", "Boat", "Wheel",
            "Gate", "Door", "Switch", "Valve", "Winch", "Checkpoint", "Beacon", "Bell", "Spring",
            "Trigger", "Zone", "Boundary", "Wall", "Floor", "Ground", "Terrain", "House", "Roof",
            "Player", "Enemy", "Boss", "Hare", "Crab", "Stag", "Ram", "Heron", "Hound", "Pangolin",
            "Machine", "Customs", "Lantern", "UI", "Canvas", "Camera", "Light", "Collider", "Hitbox",
        };

        public int InstalledCount { get; private set; }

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
                    if (ExcludedTokens.Contains(token))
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
            InstalledCount = InstallInScene(gameObject.scene);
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
                    installed += ScanHierarchy(roots[i].transform);
                }
            }

            return installed;
        }

        static int ScanHierarchy(Transform current)
        {
            if (current == null || !current.gameObject.activeInHierarchy)
            {
                return 0;
            }

            // Skip whole subtrees that belong to gameplay mechanisms, actors, bosses, or rigidbodies.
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
            if (target.GetComponent<Rigidbody>() != null)
            {
                return true;
            }

            if (HasExcludedToken(target.name))
            {
                return true;
            }

            // Skip any object carrying Echo gameplay MonoBehaviours (lifts, ropeways, enemies, bosses, puzzles, checkpoints, etc.).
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

        static bool HasExcludedToken(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                return false;
            }

            int len = objectName.Length;
            int start = -1;
            for (int i = 0; i <= len; i++)
            {
                bool isLetter = i < len && char.IsLetter(objectName[i]);
                bool camelSplit = isLetter && start >= 0 && char.IsUpper(objectName[i]) && char.IsLower(objectName[i - 1]);
                if ((!isLetter || camelSplit) && start >= 0)
                {
                    string token = objectName.Substring(start, i - start);
                    if (ExcludedTokens.Contains(token))
                    {
                        return true;
                    }

                    start = camelSplit ? i : -1;
                }
                else if (isLetter && start < 0)
                {
                    start = i;
                }
            }

            return false;
        }

        static bool TryInstallOn(Transform target)
        {
            // Never attach if any collider on this object is a gameplay trigger or if any child has a Rigidbody/Echo script.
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

            // Ensure sword swings (Physics.OverlapBoxNonAlloc with QueryTriggerInteraction.Collide) can hit props
            // that originally had only decorative meshes and no collider.
            if (colliders.Length == 0)
            {
                BoxCollider hitBox = target.gameObject.AddComponent<BoxCollider>();
                hitBox.isTrigger = true;
                hitBox.center = target.InverseTransformPoint(worldBounds.center);
                Vector3 lossy = target.lossyScale;
                hitBox.size = new Vector3(
                    worldBounds.size.x / Mathf.Max(0.01f, Mathf.Abs(lossy.x)),
                    worldBounds.size.y / Mathf.Max(0.01f, Mathf.Abs(lossy.y)),
                    worldBounds.size.z / Mathf.Max(0.01f, Mathf.Abs(lossy.z)));
            }

            target.gameObject.AddComponent<BreakableCrate>();
            return true;
        }
    }
}
