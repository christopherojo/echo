using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Automated campaign-wide collision auditor covering all 9 gameplay scenes:
    /// Awakening, WarFront, SaltPans, Highmarch, BuriedPass, Ashforge, Fenlight, Greenwood, and TideLock.
    /// Reports findings to <c>docs/playtests/w8-collisions/COLLISION_AUDIT.md</c> without modifying scenes.
    /// Run via <c>-executeMethod Echo.Editor.CollisionAudit.Run</c>.
    /// </summary>
    public static class CollisionAudit
    {
        public const string ReportRelativePath = "docs/playtests/w8-collisions/COLLISION_AUDIT.md";

        public static readonly (string Name, string Path)[] GameplayScenes =
        {
            ("Awakening", AwakeningSceneBuilder.ScenePath),
            ("WarFront", WarFrontSceneBuilder.ScenePath),
            ("SaltPans", SaltPansSceneBuilder.ScenePath),
            ("Highmarch", HighmarchSceneBuilder.ScenePath),
            ("BuriedPass", BuriedPassSceneBuilder.ScenePath),
            ("Ashforge", AshforgeSceneBuilder.ScenePath),
            ("Fenlight", FenlightSceneBuilder.ScenePath),
            ("Greenwood", GreenwoodSceneBuilder.ScenePath),
            ("TideLock", TideLockSceneBuilder.ScenePath),
        };

        /// <summary>Keywords for solid props/obstacles that should block players inside playable areas.</summary>
        public static readonly string[] SolidObstacleKeywords =
        {
            "Crate", "Barrel", "Cart", "Pillar", "Wall", "Rock", "Boulder", "Stall", "House", "Tower",
            "Tree", "Trunk", "Pier", "Gate", "Post", "Bench", "Anvil", "Kiln", "Furnace", "Bridge", "Stair",
        };

        /// <summary>Intentional invisible boundary/helper collider name tokens that must never be disabled.</summary>
        public static readonly string[] IntentionalInvisibleColliderTokens =
        {
            "Rail", "Boundary", "Stop", "Trigger", "Kill", "Wall", "Blocker", "Collision", "_Edge", "_Deck",
        };

        /// <summary>Tokens marking non-obstacle decorative/backdrop/overhead items that should not be flagged as missing solid prop colliders.</summary>
        public static readonly string[] NonPlayableObstacleExclusions =
        {
            "Far", "Sky", "Cloud", "Plants", "Leaves", "Bloom", "Petal", "Grass", "Meadow", "Flower", "Daisy", "Rose",
            "Light", "Glow", "Day", "Lamp", "Fire", "Ember", "Spark", "Steam", "Fog", "Mist", "Dust", "Snow", "Breeze",
            "Water", "Sea", "Pool", "Foam", "Splash", "Falls", "River", "Canal", "Drain", "Sluice", "Aqueduct", "Undercroft",
            "ValleyHouse", "Backdrop", "Canopy", "Dapple", "Rope", "Cable", "Wire", "Banner", "Cloth", "Flag", "Ribbon",
            "Curtain", "Decal", "Overlay", "Patch", "Shadow", "Mark", "Arrow", "Ring", "Guide", "Vignette", "Memory",
            "Sculpted", "Land", "Cliff", "Terrain", "Street", "Road", "Floor", "Ground", "Paving", "Flagstone", "Rim",
            "Path", "Stair", "Step", "Sill", "Curb", "Deck", "QuayWall", "Quay Wall", "QuayFoot", "GateGlow", "GateLight", "GateCloth",
            "KeepFoundation", "BannerCrests", "BannerCleanCloth",
        };

        /// <summary>Tokens identifying intentional non-visual blockout colliders excluded from oversized/misaligned checks.</summary>
        public static readonly string[] IntentionalInvisibleWallExclusions =
        {
            "Rail", "Boundary", "Stop", "Trigger", "Kill",
        };

        /// <summary>Snapshot of all collision defects found in a single scene.</summary>
        public sealed class SceneReport
        {
            public string SceneName;
            public string ScenePath;
            public Vector3 SpawnPosition;
            public bool SpawnFound;
            public bool SpawnClear;
            public string SpawnBlockerDetails = "";
            public readonly List<string> OrphanHiddenColliders = new List<string>();
            public readonly List<string> IntentionalHiddenRails = new List<string>();
            public readonly List<string> MissingObstacleCollidersPlayable = new List<string>();
            public readonly List<string> MissingObstacleCollidersBackdrop = new List<string>();
            public readonly List<string> OversizedCollidersHorizontal = new List<string>();
            public readonly List<string> OversizedCollidersVerticalOnly = new List<string>();
            public readonly List<string> MisalignedUnderCoverage = new List<string>();
            public readonly List<string> MeshlessSolidColliders = new List<string>();
            public readonly List<string> DegenerateColliders = new List<string>();
        }

        [MenuItem("Echo/Audit Campaign Collisions")]
        public static void Run()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputPath = Path.Combine(projectRoot, ReportRelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            var reports = new List<SceneReport>();
            foreach ((string name, string path) in GameplayScenes)
            {
                if (!File.Exists(Path.Combine(projectRoot, path.Replace('/', Path.DirectorySeparatorChar))))
                {
                    Debug.LogWarning($"[CollisionAudit] Scene missing: {path}");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Physics.SyncTransforms();
                SceneReport report = AuditScene(scene, name, path);
                reports.Add(report);
                Debug.Log(
                    $"[CollisionAudit] {name}: orphanHidden={report.OrphanHiddenColliders.Count}, " +
                    $"rails={report.IntentionalHiddenRails.Count}, " +
                    $"missingPlayable={report.MissingObstacleCollidersPlayable.Count}, " +
                    $"missingBackdrop={report.MissingObstacleCollidersBackdrop.Count}, " +
                    $"oversizedH={report.OversizedCollidersHorizontal.Count}, " +
                    $"oversizedV={report.OversizedCollidersVerticalOnly.Count}, " +
                    $"misalignedUnder={report.MisalignedUnderCoverage.Count}, " +
                    $"degenerate={report.DegenerateColliders.Count}, " +
                    $"spawnClear={report.SpawnClear}");
            }

            string markdown = BuildMarkdownReport(reports);
            File.WriteAllText(outputPath, markdown, new UTF8Encoding(false));
            Debug.Log($"[CollisionAudit] Wrote report to {outputPath}");
        }

        /// <summary>Audits an already-open scene and returns structured findings.</summary>
        public static SceneReport AuditScene(Scene scene, string sceneName, string scenePath)
        {
            Physics.SyncTransforms();
            var report = new SceneReport
            {
                SceneName = sceneName,
                ScenePath = scenePath,
            };

            GameObject[] roots = scene.GetRootGameObjects();
            HashSet<Collider> allSceneColliders = new HashSet<Collider>();
            var walkableBoundsList = new List<Bounds>();

            foreach (GameObject root in roots)
            {
                foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null)
                    {
                        allSceneColliders.Add(col);
                        if (col.enabled && col.gameObject.activeInHierarchy && !col.isTrigger && LooksLikeWalkableGround(col))
                        {
                            walkableBoundsList.Add(col.bounds);
                        }
                    }
                }
            }

            Bounds? overallPlayableBounds = null;
            foreach (Bounds b in walkableBoundsList)
            {
                if (overallPlayableBounds.HasValue)
                {
                    Bounds merged = overallPlayableBounds.Value;
                    merged.Encapsulate(b);
                    overallPlayableBounds = merged;
                }
                else
                {
                    overallPlayableBounds = b;
                }
            }

            // 1. Check all colliders: degenerate, orphan hidden ground/prop, oversized/misaligned, meshless solid.
            foreach (Collider col in allSceneColliders)
            {
                if (col == null)
                {
                    continue;
                }

                string path = GetHierarchyPath(col.transform);

                // (d) Degenerate / null-mesh colliders (check enabled & disabled active hierarchy colliders)
                if (TryDescribeDegenerate(col, out string degReason))
                {
                    report.DegenerateColliders.Add($"{path} ({col.GetType().Name}, active={col.gameObject.activeInHierarchy}, enabled={col.enabled}): {degReason}");
                }

                if (!col.enabled || !col.gameObject.activeInHierarchy || col.isTrigger)
                {
                    continue;
                }

                // (a) Hidden/legacy orphan colliders (MeshRenderer disabled, Collider enabled)
                MeshRenderer mr = col.GetComponent<MeshRenderer>();
                if (mr != null && !mr.enabled)
                {
                    if (IsIntentionalInvisibleCollider(col.transform))
                    {
                        report.IntentionalHiddenRails.Add($"{path} ({col.GetType().Name}, bounds={FormatBounds(col.bounds)})");
                    }
                    else
                    {
                        report.OrphanHiddenColliders.Add($"{path} ({col.GetType().Name}, size={FormatVec(col.bounds.size)}, center={FormatVec(col.bounds.center)})");
                    }
                }

                // (c) Severely oversized / misaligned colliders (> 1.0 m outside visual mesh)
                if ((col is BoxCollider || col is MeshCollider) && !ContainsAnyToken(col.name, IntentionalInvisibleWallExclusions) && !IsInsideNamedAncestor(col.transform, IntentionalInvisibleWallExclusions))
                {
                    if (TryGetVisualBoundsForCollider(col, out Bounds visualBounds))
                    {
                        Bounds colBounds = col.bounds;
                        float dxNeg = Mathf.Max(0f, visualBounds.min.x - colBounds.min.x);
                        float dxPos = Mathf.Max(0f, colBounds.max.x - visualBounds.max.x);
                        float dzNeg = Mathf.Max(0f, visualBounds.min.z - colBounds.min.z);
                        float dzPos = Mathf.Max(0f, colBounds.max.z - visualBounds.max.z);
                        float dyPos = Mathf.Max(0f, colBounds.max.y - visualBounds.max.y);
                        float underX = Mathf.Max(Mathf.Max(0f, colBounds.min.x - visualBounds.min.x), Mathf.Max(0f, visualBounds.max.x - colBounds.max.x));
                        float underZ = Mathf.Max(Mathf.Max(0f, colBounds.min.z - visualBounds.min.z), Mathf.Max(0f, visualBounds.max.z - colBounds.max.z));
                        float maxUnderH = Mathf.Max(underX, underZ);
                        float maxH = Mathf.Max(Mathf.Max(dxNeg, dxPos), Mathf.Max(dzNeg, dzPos));

                        if (maxH > 1.0f)
                        {
                            report.OversizedCollidersHorizontal.Add(
                                $"{path} ({col.GetType().Name}): horizProtrusion={maxH:F2}m (x-={dxNeg:F2}, x+={dxPos:F2}, z-={dzNeg:F2}, z+={dzPos:F2}, y+={dyPos:F2}) col={FormatBounds(colBounds)} vis={FormatBounds(visualBounds)}");
                        }
                        else if (dyPos > 1.0f)
                        {
                            report.OversizedCollidersVerticalOnly.Add(
                                $"{path} ({col.GetType().Name}): topProtrusion={dyPos:F2}m col={FormatBounds(colBounds)} vis={FormatBounds(visualBounds)}");
                        }

                        if (maxUnderH > 0.65f)
                        {
                            report.MisalignedUnderCoverage.Add(
                                $"{path} ({col.GetType().Name}): underXZ={maxUnderH:F2}m (x={underX:F2}, z={underZ:F2}) col={FormatBounds(colBounds)} vis={FormatBounds(visualBounds)}");
                        }
                    }
                    else if (!IsStandardBlockoutHelper(col.transform))
                    {
                        // Invisible solid collider with no local mesh and not named rail/floor/solid/etc.
                        report.MeshlessSolidColliders.Add($"{path} ({col.GetType().Name}, bounds={FormatBounds(col.bounds)})");
                    }
                }
            }

            // 2. (b) Visible solid obstacles missing colliders
            foreach (GameObject root in roots)
            {
                foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    if (mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    {
                        continue;
                    }

                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null)
                    {
                        continue;
                    }

                    Bounds b = mr.bounds;
                    if (b.size.y <= 0.6f)
                    {
                        continue;
                    }

                    string matchedKeyword = FindObstacleKeyword(mr.transform);
                    if (matchedKeyword == null)
                    {
                        continue;
                    }

                    if (ShouldSkipNonPlayableObstacle(mr.transform))
                    {
                        continue;
                    }

                    if (HasEffectiveCollider(mr.gameObject, b))
                    {
                        continue;
                    }

                    bool nearPlayable = IsNearPlayableArea(b, overallPlayableBounds, out float distToGround);
                    string line = $"{GetHierarchyPath(mr.transform)} [kw={matchedKeyword}] h={b.size.y:F2}m size={FormatVec(b.size)} center={FormatVec(b.center)} groundDist={distToGround:F1}m";
                    if (nearPlayable)
                    {
                        report.MissingObstacleCollidersPlayable.Add(line);
                    }
                    else
                    {
                        report.MissingObstacleCollidersBackdrop.Add(line);
                    }
                }
            }

            // 3. Check spawn point capsule clearance
            CheckSpawnClearance(roots, report);

            return report;
        }

        public static bool IsIntentionalInvisibleCollider(Transform tr)
        {
            for (Transform cur = tr; cur != null; cur = cur.parent)
            {
                if (ContainsAnyToken(cur.name, IntentionalInvisibleColliderTokens))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TryDescribeDegenerate(Collider col, out string reason)
        {
            Vector3 s = col.transform.lossyScale;
            if (!IsFinite(s) || Mathf.Abs(s.x) < 1e-4f || Mathf.Abs(s.y) < 1e-4f || Mathf.Abs(s.z) < 1e-4f)
            {
                reason = $"Invalid lossyScale {FormatVec(s)}";
                return true;
            }

            if (col is MeshCollider mc)
            {
                if (mc.sharedMesh == null)
                {
                    reason = "sharedMesh is null";
                    return true;
                }

                if (mc.sharedMesh.vertexCount == 0)
                {
                    reason = $"sharedMesh '{mc.sharedMesh.name}' has 0 vertices";
                    return true;
                }

                Vector3 ms = mc.sharedMesh.bounds.size;
                if (!IsFinite(ms) || ms.sqrMagnitude < 1e-8f)
                {
                    reason = $"sharedMesh '{mc.sharedMesh.name}' has zero bounds {FormatVec(ms)}";
                    return true;
                }
            }
            else if (col is BoxCollider bc)
            {
                if (!IsFinite(bc.center) || !IsFinite(bc.size))
                {
                    reason = $"NaN/Infinity center={FormatVec(bc.center)} size={FormatVec(bc.size)}";
                    return true;
                }

                if (bc.size.x <= 1e-4f || bc.size.y <= 1e-4f || bc.size.z <= 1e-4f)
                {
                    reason = $"Zero/negative size {FormatVec(bc.size)}";
                    return true;
                }
            }
            else if (col is CapsuleCollider cc)
            {
                if (!IsFinite(cc.center) || !IsFinite(cc.radius) || !IsFinite(cc.height) || cc.radius <= 1e-4f || cc.height <= 0f)
                {
                    reason = $"Invalid capsule center={FormatVec(cc.center)} r={cc.radius} h={cc.height}";
                    return true;
                }
            }
            else if (col is SphereCollider sc)
            {
                if (!IsFinite(sc.center) || !IsFinite(sc.radius) || sc.radius <= 1e-4f)
                {
                    reason = $"Invalid sphere center={FormatVec(sc.center)} r={sc.radius}";
                    return true;
                }
            }

            reason = null;
            return false;
        }

        static bool TryGetVisualBoundsForCollider(Collider col, out Bounds visualBounds)
        {
            visualBounds = default;
            bool found = false;

            MeshRenderer selfMr = col.GetComponent<MeshRenderer>();
            if (selfMr != null && selfMr.enabled)
            {
                visualBounds = selfMr.bounds;
                found = true;
            }
            else if (col.GetComponentsInChildren<Collider>(true).Length == 1)
            {
                // Wrapper object holding a single collider and visual child meshes (e.g., SM_Cart, Low Wall, Wagon, etc.)
                foreach (MeshRenderer mr in col.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled || mr.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    {
                        continue;
                    }

                    if (!found)
                    {
                        visualBounds = mr.bounds;
                        found = true;
                    }
                    else
                    {
                        visualBounds.Encapsulate(mr.bounds);
                    }
                }
            }

            return found;
        }

        static bool IsStandardBlockoutHelper(Transform tr)
        {
            string n = tr.name;
            if (n.Contains("Floor") || n.Contains("Steps") || n.Contains("Landing") || n.Contains("Sill") ||
                n.Contains("Gate") || n.Contains("Block") || n.Contains("Solid") || n.Contains("Spring") ||
                n.Contains("Bell Stand") || n.Contains("Beacon") || n.Contains("Arcade") || n.Contains("Cargo") ||
                n.Contains("Jars") || n.Contains("Stump") || n.Contains("Way Back") || n.Contains("Way On") ||
                n.Contains("Deck") || n.Contains("Side") || n.Contains("Lift") || n.Contains("Weak Board") ||
                n.Contains("Stall") || n.Contains("Flower Box") || n.Contains("Hurdle") || n.Contains("Trunk") ||
                n.Contains("Plinth") || n.Contains("Barrier") || n.Contains("Wall") || n.Contains("Rubble") ||
                n.Contains("Lever") || n.Contains("Channel") || n.Contains("Shelf") || n.Contains("Seam") ||
                n.Contains("Edge") || n.Contains("Court") || n.Contains("Post"))
            {
                return true;
            }

            for (Transform cur = tr.parent; cur != null; cur = cur.parent)
            {
                if (cur.name.Contains("Collision") || cur.name.Contains("Blockout"))
                {
                    return true;
                }
            }

            return false;
        }

        static bool LooksLikeWalkableGround(Collider col)
        {
            string n = col.name;
            if (n.Contains("Floor") || n.Contains("Land") || n.Contains("Landing") || n.Contains("Steps") ||
                n.Contains("Deck") || n.Contains("Sill") || n.Contains("Platform"))
            {
                return true;
            }

            Bounds b = col.bounds;
            return b.size.x >= 3f && b.size.z >= 3f && b.size.y <= 1.2f;
        }

        static string FindObstacleKeyword(Transform tr)
        {
            string hit = MatchKeyword(tr.name);
            if (hit != null)
            {
                return hit;
            }

            // Also inspect parent when child mesh is generic (e.g., "Cylinder", "Cube", "Mesh", "default", "SM_Cart_0")
            Transform parent = tr.parent;
            if (parent != null && parent.parent != null)
            {
                string pn = parent.name;
                if (tr.name.StartsWith(pn, StringComparison.OrdinalIgnoreCase) ||
                    tr.name.Equals("default", StringComparison.OrdinalIgnoreCase) ||
                    tr.name.Equals("Mesh", StringComparison.OrdinalIgnoreCase) ||
                    tr.name.Length <= 8)
                {
                    return MatchKeyword(pn);
                }
            }

            return null;
        }

        static string MatchKeyword(string text)
        {
            for (int i = 0; i < SolidObstacleKeywords.Length; i++)
            {
                if (text.IndexOf(SolidObstacleKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return SolidObstacleKeywords[i];
                }
            }

            return null;
        }

        static bool ShouldSkipNonPlayableObstacle(Transform tr)
        {
            // Keep explicit prop names even if their module container ends in "Land" or "Pieces".
            string self = tr.name;
            if (self.Contains("Plants") || self.Contains("Leaf") || self.Contains("Leaves") || self.Contains("Bloom") ||
                self.Contains("Petal") || self.Contains("Flower") || self.Contains("Grass") || self.Contains("Cloth") ||
                self.Contains("Light") || self.Contains("Glow") || self.Contains("Far") || self.Contains("Sky") ||
                self.Contains("Cloud") || self.Contains("Water") || self.Contains("Sea") || self.Contains("Foam") ||
                self.Contains("Canopy") || self.Contains("Dapple") || self.Contains("Banner") || self.Contains("Crest") ||
                self.Contains("Undercroft") || self.Contains("Aqueduct") || self.Contains("ValleyHouse") ||
                self.Contains("Town") || self.Contains("KeepFoundation") || self.Contains("GateLight") ||
                self.Contains("GateCloth") || self.Contains("GateGlow") || self.Contains("Quay Wall") || self.Contains("Quay Foot"))
            {
                return true;
            }

            // Skip entire distant/backdrop hierarchies.
            for (Transform cur = tr; cur != null; cur = cur.parent)
            {
                if (cur.name.Contains("Far Cedars") || cur.name.Contains("Backdrop") || cur.name.Contains("Atmosphere") ||
                    cur.name.Contains("Sculpted Cove") || cur.name.Contains("Sculpted Land"))
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasEffectiveCollider(GameObject go, Bounds visualBounds)
        {
            // Those get their box as the stage begins (BreakableCrateInstaller).
            if (go.GetComponent<Echo.World.LooseGood>() != null)
            {
                return true;
            }

            // Direct or ancestor active non-trigger collider representing this object.
            for (Transform cur = go.transform; cur != null; cur = cur.parent)
            {
                Collider c = cur.GetComponent<Collider>();
                if (c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
                {
                    // Guard against giant root land containers masquerading as prop collider.
                    if (cur.GetComponentsInChildren<MeshRenderer>(false).Length <= 8 || cur == go.transform)
                    {
                        return true;
                    }
                }
            }

            // Check any child non-trigger collider on this object.
            foreach (Collider c in go.GetComponentsInChildren<Collider>(false))
            {
                if (c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            // Probe body-height band above ground so floor slabs touching min.y don't mask missing obstacle colliders.
            float probeBottom = visualBounds.min.y + 0.35f;
            float probeTop = Mathf.Min(visualBounds.max.y - 0.08f, visualBounds.min.y + 2.0f);
            if (probeTop <= probeBottom)
            {
                probeBottom = visualBounds.min.y + visualBounds.size.y * 0.35f;
                probeTop = visualBounds.max.y - 0.05f;
            }

            Vector3 center = new Vector3(visualBounds.center.x, (probeBottom + probeTop) * 0.5f, visualBounds.center.z);
            Vector3 halfExtents = new Vector3(
                Mathf.Max(0.08f, visualBounds.extents.x * 0.72f),
                Mathf.Max(0.08f, (probeTop - probeBottom) * 0.5f),
                Mathf.Max(0.08f, visualBounds.extents.z * 0.72f));

            Collider[] hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hit = hits[i];
                if (hit == null || hit.isTrigger)
                {
                    continue;
                }

                // Ignore pure floor slabs below probe band
                if (hit.bounds.max.y <= visualBounds.min.y + 0.25f)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        static bool IsNearPlayableArea(Bounds b, Bounds? playableBounds, out float distToGround)
        {
            distToGround = float.PositiveInfinity;

            // Cast down from above the object's base to see if playable ground exists underneath/near it.
            Vector3[] samples =
            {
                new Vector3(b.center.x, b.min.y + 2.5f, b.center.z),
                new Vector3(b.min.x - 0.8f, b.min.y + 2.5f, b.center.z),
                new Vector3(b.max.x + 0.8f, b.min.y + 2.5f, b.center.z),
                new Vector3(b.center.x, b.min.y + 2.5f, b.min.z - 0.8f),
                new Vector3(b.center.x, b.min.y + 2.5f, b.max.z + 0.8f),
            };

            bool hasGroundUnder = false;
            for (int i = 0; i < samples.Length; i++)
            {
                if (Physics.Raycast(samples[i], Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    float dy = Mathf.Abs(hit.point.y - b.min.y);
                    distToGround = Mathf.Min(distToGround, dy);
                    if (dy < 1.2f && hit.normal.y > 0.55f)
                    {
                        hasGroundUnder = true;
                    }
                }
            }

            if (hasGroundUnder)
            {
                return true;
            }

            if (!playableBounds.HasValue || distToGround > 3.5f)
            {
                return false;
            }

            Bounds expanded = playableBounds.Value;
            expanded.Expand(new Vector3(4f, 6f, 4f));
            return expanded.Intersects(b);
        }

        static void CheckSpawnClearance(GameObject[] roots, SceneReport report)
        {
            PlayerJoinManager joinManager = null;
            foreach (GameObject root in roots)
            {
                joinManager = root.GetComponentInChildren<PlayerJoinManager>(true);
                if (joinManager != null)
                {
                    break;
                }
            }

            if (joinManager == null)
            {
                report.SpawnFound = false;
                report.SpawnClear = true;
                report.SpawnBlockerDetails = "No PlayerJoinManager found";
                return;
            }

            var so = new SerializedObject(joinManager);
            SerializedProperty spawnProp = so.FindProperty("_spawnPoint");
            Transform spawnTr = spawnProp != null ? spawnProp.objectReferenceValue as Transform : null;
            Vector3 spawn = spawnTr != null ? spawnTr.position : joinManager.transform.position;

            float radius = 0.35f;
            float height = 1.7f;
            SerializedProperty prefabProp = so.FindProperty("_playerPrefab");
            GameObject playerPrefab = prefabProp != null ? prefabProp.objectReferenceValue as GameObject : null;
            if (playerPrefab != null && playerPrefab.TryGetComponent(out CharacterController cc))
            {
                radius = cc.radius;
                height = cc.height;
            }

            // Use a slight 0.08m lift above foot Y so floor skin contact doesn't count as an obstacle overlap.
            float lift = 0.12f;
            Vector3 p0 = spawn + Vector3.up * (radius + lift);
            Vector3 p1 = spawn + Vector3.up * Mathf.Max(radius + lift, height - radius);
            report.SpawnFound = true;
            report.SpawnPosition = spawn;

            Collider[] blockers = Physics.OverlapCapsule(p0, p1, radius, ~0, QueryTriggerInteraction.Ignore);
            var realBlockers = new List<string>();
            for (int i = 0; i < blockers.Length; i++)
            {
                Collider blocker = blockers[i];
                if (blocker == null || blocker.GetComponentInParent<Echo.Player.PlayerController>() != null)
                {
                    continue;
                }

                // Skip thin ground underneath feet
                if (blocker.bounds.max.y <= spawn.y + 0.12f)
                {
                    continue;
                }

                realBlockers.Add($"{GetHierarchyPath(blocker.transform)} ({blocker.GetType().Name})");
            }

            report.SpawnClear = realBlockers.Count == 0;
            report.SpawnBlockerDetails = string.Join("; ", realBlockers);
        }

        static string BuildMarkdownReport(List<SceneReport> reports)
        {
            var sb = new StringBuilder(16384);
            sb.AppendLine("# Wave 8 Track 5 — Campaign Collision Audit Report");
            sb.AppendLine();
            sb.AppendLine("Generated automatically by `Echo.Editor.CollisionAudit.Run` across all 9 gameplay scenes.");
            sb.AppendLine();
            sb.AppendLine("## Summary");
            sb.AppendLine();
            sb.AppendLine("| Scene | Orphan Hidden | Intentional Rails/Edges/Decks | Missing Props (Playable) | Missing Props (Backdrop) | Oversized Horiz (>1m) | Oversized Vert (>1m) | Under-Coverage (>0.65m) | Degenerate | Spawn Clear |");
            sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: |");
            foreach (SceneReport r in reports)
            {
                sb.AppendFormat(
                    "| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} | {9} |\n",
                    r.SceneName,
                    r.OrphanHiddenColliders.Count,
                    r.IntentionalHiddenRails.Count,
                    r.MissingObstacleCollidersPlayable.Count,
                    r.MissingObstacleCollidersBackdrop.Count,
                    r.OversizedCollidersHorizontal.Count,
                    r.OversizedCollidersVerticalOnly.Count,
                    r.MisalignedUnderCoverage.Count,
                    r.DegenerateColliders.Count,
                    r.SpawnClear ? "PASS" : "FAIL");
            }

            sb.AppendLine();
            foreach (SceneReport r in reports)
            {
                sb.AppendLine($"## {r.SceneName} (`{r.ScenePath}`)");
                sb.AppendLine();
                sb.AppendLine($"- **Spawn:** `{FormatVec(r.SpawnPosition)}` — {(r.SpawnClear ? "CLEAR" : $"BLOCKED by {r.SpawnBlockerDetails}")}");
                AppendSection(sb, "Orphan Hidden Colliders (BUG)", r.OrphanHiddenColliders);
                AppendSection(sb, "Intentional Hidden Rails / Edges / Decks (Preserved)", r.IntentionalHiddenRails);
                AppendSection(sb, "Missing Solid Obstacle Colliders — Playable / Bordering (BUG)", r.MissingObstacleCollidersPlayable);
                AppendSection(sb, "Missing Solid Obstacle Colliders — Distant / Off-Ground", r.MissingObstacleCollidersBackdrop);
                AppendSection(sb, "Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG)", r.OversizedCollidersHorizontal);
                AppendSection(sb, "Oversized Colliders — Vertical Top Only > 1.0 m (Review)", r.OversizedCollidersVerticalOnly);
                AppendSection(sb, "Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review)", r.MisalignedUnderCoverage);
                AppendSection(sb, "Meshless Non-Standard Solid Colliders (Info)", r.MeshlessSolidColliders);
                AppendSection(sb, "Degenerate / Null-Mesh Colliders (BUG)", r.DegenerateColliders);
                sb.AppendLine();
            }

            return sb.ToString();
        }

        static void AppendSection(StringBuilder sb, string title, List<string> items)
        {
            sb.AppendLine($"- **{title}:** {items.Count}");
            int limit = Mathf.Min(items.Count, 120);
            for (int i = 0; i < limit; i++)
            {
                sb.AppendLine($"  - `{items[i]}`");
            }

            if (items.Count > limit)
            {
                sb.AppendLine($"  - ... ({items.Count - limit} more truncated)");
            }
        }

        static bool ContainsAnyToken(string text, string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                if (text.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsInsideNamedAncestor(Transform tr, string[] tokens)
        {
            for (Transform cur = tr.parent; cur != null; cur = cur.parent)
            {
                if (ContainsAnyToken(cur.name, tokens))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        static bool IsFinite(Vector3 v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);

        public static string GetHierarchyPath(Transform tr)
        {
            var stack = new Stack<string>();
            for (Transform cur = tr; cur != null; cur = cur.parent)
            {
                stack.Push(cur.name);
            }

            return string.Join("/", stack);
        }

        static string FormatVec(Vector3 v) => $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
        static string FormatBounds(Bounds b) => $"c={FormatVec(b.center)} s={FormatVec(b.size)}";
    }
}
