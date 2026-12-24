using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Reusable campaign collision sanitizer callable from any scene builder (or manually via menu) before saving.
    /// <list type="bullet">
    /// <item>Disables leftover active non-trigger colliders on disabled legacy ground/prop renderers while NEVER
    /// disabling intentional invisible boundary rails, edges, decks, walls, blockers, triggers, or kill zones.</item>
    /// <item>Disables degenerate/invalid colliders (null-mesh <see cref="MeshCollider"/>s, zero-size or NaN boxes/capsules/spheres).</item>
    /// <item>Adds tight, accurately fitted colliders to known solid playable props missing collision (e.g. <c>SM_Houses</c>,
    /// <c>SM_Winch</c>, <c>TL_Drum</c>, <c>TL_Curb</c>, <c>TL_Balcony</c>, static <c>TL_LiftGate</c>, plus optional
    /// <see cref="CollisionAudit.SolidObstacleKeywords"/> hero props when explicitly enabled).</item>
    /// </list>
    /// Preserves all rendering, material, shader, shadow, and static-batching flags untouched so
    /// <see cref="ScenePerfOptimizer"/> budgets remain unaffected.
    /// </summary>
    public static class SceneCollisionSanitizer
    {
        /// <summary>Exact module prefixes that receive a tight local <see cref="BoxCollider"/> when missing collision.</summary>
        static readonly string[] BoxPropPrefixes =
        {
            "SM_Winch",
            "TL_Drum",
            "TL_Curb",
            "TL_Balcony",
            "TL_LiftGate",
        };

        /// <summary>Exact module prefixes with concave geometry/facades that receive a <see cref="MeshCollider"/> when missing collision.</summary>
        static readonly string[] MeshPropPrefixes =
        {
            "SM_Houses",
        };

        /// <summary>Summary counts returned by <see cref="Sanitize(Scene)"/>.</summary>
        public sealed class SanitizeStats
        {
            public int OrphanHiddenDisabled;
            public int DegenerateDisabled;
            public int PropsFitted;

            public override string ToString() =>
                $"orphanHiddenDisabled={OrphanHiddenDisabled}, degenerateDisabled={DegenerateDisabled}, propsFitted={PropsFitted}";
        }

        [MenuItem("Echo/Sanitize Open Scene Collisions")]
        public static void SanitizeActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            SanitizeStats stats = Sanitize(scene);
            Debug.Log($"[CollisionSanitizer] {scene.name}: {stats}");
        }

        /// <summary>Rebuilds the 5 Wave 8 Track 5 owned scenes and refreshes the campaign-wide collision audit report.</summary>
        public static void RebuildOwnedScenesAndAudit()
        {
            if (System.IO.File.Exists("Art/Blender/Saltcoast/Upper/modules.json"))
            {
                WarFrontSceneBuilder.Build();
            }
            else
            {
                Scene wf = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(WarFrontSceneBuilder.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                Sanitize(wf);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(wf, WarFrontSceneBuilder.ScenePath);
                Debug.Log($"[CollisionSanitizer] Sanitized and saved {WarFrontSceneBuilder.ScenePath} in-place (Art/Blender/Saltcoast/Upper/modules.json not present in worktree).");
            }

            HighmarchSceneBuilder.Build();
            BuriedPassSceneBuilder.Build();
            AshforgeSceneBuilder.Build();
            TideLockSceneBuilder.Build();
            CollisionAudit.Run();
        }

        /// <summary>
        /// Sanitizes collision integrity across all root GameObjects in <paramref name="scene"/>.
        /// Never modifies intentional invisible boundary rails (<c>*Rail*</c>, <c>Boundary</c>, <c>Stop</c>,
        /// <c>Wall</c>, <c>Blocker</c>, <c>Collision</c>, <c>*_Edge</c>, <c>*_Deck</c>, <c>Trigger</c>, <c>Kill</c>).
        /// </summary>
        public static SanitizeStats Sanitize(Scene scene)
        {
            var stats = new SanitizeStats();
            if (!scene.IsValid())
            {
                return stats;
            }

            Physics.SyncTransforms();
            GameObject[] roots = scene.GetRootGameObjects();

            // 1. Disable degenerate colliders and leftover active colliders on hidden legacy meshes.
            foreach (GameObject root in roots)
            {
                foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
                {
                    if (col == null)
                    {
                        continue;
                    }

                    if (col.enabled && CollisionAudit.TryDescribeDegenerate(col, out string degReason))
                    {
                        col.enabled = false;
                        EditorUtility.SetDirty(col);
                        stats.DegenerateDisabled++;
                        Debug.Log($"[CollisionSanitizer] Disabled degenerate collider {CollisionAudit.GetHierarchyPath(col.transform)}: {degReason}");
                        continue;
                    }

                    if (!col.enabled || !col.gameObject.activeInHierarchy || col.isTrigger)
                    {
                        continue;
                    }

                    MeshRenderer mr = col.GetComponent<MeshRenderer>();
                    if (mr != null && !mr.enabled && !CollisionAudit.IsIntentionalInvisibleCollider(col.transform))
                    {
                        col.enabled = false;
                        EditorUtility.SetDirty(col);
                        stats.OrphanHiddenDisabled++;
                        Debug.Log($"[CollisionSanitizer] Disabled orphan hidden collider {CollisionAudit.GetHierarchyPath(col.transform)}");
                    }
                }
            }

            Physics.SyncTransforms();

            // 2. Add tight colliders to solid playable props missing collision.
            foreach (GameObject root in roots)
            {
                if (IsExcludedHierarchy(root.name))
                {
                    continue;
                }

                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (mf == null || mf.sharedMesh == null || !mf.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled || mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    {
                        continue;
                    }

                    if (mf.GetComponent<Collider>() != null || HasOwnWrapperCollider(mf.transform))
                    {
                        continue;
                    }

                    if (MatchesAnyPrefix(mf.name, MeshPropPrefixes))
                    {
                        MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        EditorUtility.SetDirty(mf.gameObject);
                        stats.PropsFitted++;
                        continue;
                    }

                    if (MatchesAnyPrefix(mf.name, BoxPropPrefixes))
                    {
                        // Never attach static colliders to moving LiftGate / TideLock animated gate leaves.
                        if (mf.name.StartsWith("TL_LiftGate", StringComparison.Ordinal) && IsDynamicGateLeaf(mf.transform))
                        {
                            continue;
                        }

                        Bounds local = mf.sharedMesh.bounds;
                        if (local.size.x <= 0.001f || local.size.y <= 0.001f || local.size.z <= 0.001f)
                        {
                            continue;
                        }

                        BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>();
                        bc.center = local.center;
                        bc.size = local.size;
                        EditorUtility.SetDirty(mf.gameObject);
                        stats.PropsFitted++;
                    }
                }
            }

            Physics.SyncTransforms();
            Debug.Log($"[CollisionSanitizer] {scene.name}: {stats}");
            return stats;
        }

        static bool IsExcludedHierarchy(string rootName) =>
            rootName.Contains("Sculpted") || rootName.Contains("Atmosphere") || rootName.Contains("Far Cedars");

        static bool MatchesAnyPrefix(string name, string[] prefixes)
        {
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (name.StartsWith(prefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasOwnWrapperCollider(Transform tr)
        {
            Transform parent = tr.parent;
            if (parent == null || parent.parent == null)
            {
                return false;
            }

            Collider c = parent.GetComponent<Collider>();
            return c != null && c.enabled && !c.isTrigger && parent.GetComponentsInChildren<MeshRenderer>(false).Length <= 4;
        }

        static bool IsDynamicGateLeaf(Transform tr)
        {
            for (Transform cur = tr.parent; cur != null; cur = cur.parent)
            {
                if (cur.name.Contains("Pieces") || cur.name.Contains("Yard Gate") || cur.GetComponent<Echo.World.LiftGate>() != null || cur.GetComponent<Echo.World.TideLock>() != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
