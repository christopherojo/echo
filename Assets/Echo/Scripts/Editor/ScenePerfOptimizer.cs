using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Echo.Awakening;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Reusable scene performance optimization and measurement utility callable from any campaign scene builder.
    /// Disables shadow casting on distant backdrop geometry (preserving <see cref="ShadowCastingMode.ShadowsOnly"/>
    /// canopy dapples), deduplicates structurally identical material instances without touching
    /// <see cref="MaterialPropertyBlock"/> overrides, enables GPU instancing flags on shared materials, and marks
    /// non-dynamic scenery renderers with <see cref="StaticEditorFlags.BatchingStatic"/>.
    /// </summary>
    public static class ScenePerfOptimizer
    {
        const int ShotWidth = 1280;
        const int ShotHeight = 720;
        const float GameplayFov = 40f;
        const int MaxShaderLamps = 24;
        static readonly Vector3 GameplayOffset = new Vector3(0f, 11f, -18f);

        static readonly int MistColorId = Shader.PropertyToID("_EchoMistColor");
        static readonly int MistId = Shader.PropertyToID("_EchoMist");
        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int LampCountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps");
        static readonly int LampLightId = Shader.PropertyToID("_EchoLampLight");
        static readonly int MirrorOnId = Shader.PropertyToID("_EchoMirrorOn");
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");

        static readonly string[] InspectedPasses =
        {
            "UniversalForward",
            "SRPDefaultUnlit",
            "ShadowCaster",
            "DepthOnly",
        };

        /// <summary>Snapshot of rendering, shadow, batching, and material metrics for an open scene.</summary>
        public sealed class ScenePerfStats
        {
            public string SceneName;
            public int EnabledRenderers;
            public int MeshRenderers;
            public int SkinnedRenderers;
            public long TotalTriangles;
            public int ShadowCasters;
            public long ShadowPassTriangles;
            public int UniqueMaterials;
            public string[] MaterialNames = System.Array.Empty<string>();
            public int InstancedMaterials;
            public int StaticBatchedRenderers;
            public readonly Dictionary<string, int> RootRenderers = new Dictionary<string, int>();
            public readonly Dictionary<string, int> RootShadowCasters = new Dictionary<string, int>();
            public readonly Dictionary<string, long> RootShadowTris = new Dictionary<string, long>();
            public readonly List<string> DuplicateGroups = new List<string>();
        }

        /// <summary>
        /// Disables shadow casting on enabled or inactive renderers under <paramref name="root"/> whose GameObject
        /// name or ancestor name (up to and including <paramref name="root"/>) contains any substring in
        /// <paramref name="backdropSubstrings"/> (case-insensitive). Never disables
        /// <see cref="ShadowCastingMode.ShadowsOnly"/> renderers (such as canopy dapple blockers).
        /// Returns the number of renderers switched to <see cref="ShadowCastingMode.Off"/>.
        /// </summary>
        public static int DisableBackdropShadows(Transform root, string[] backdropSubstrings)
        {
            if (root == null || backdropSubstrings == null || backdropSubstrings.Length == 0)
            {
                return 0;
            }

            string[] needles = backdropSubstrings
                .Where(s => !string.IsNullOrEmpty(s))
                .Select(s => s.ToLowerInvariant())
                .ToArray();
            if (needles.Length == 0)
            {
                return 0;
            }

            int changed = 0;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null
                    || renderer.shadowCastingMode == ShadowCastingMode.Off
                    || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    continue;
                }

                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
                {
                    continue;
                }

                if (MatchesAncestorSubstring(renderer.transform, root, needles))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    changed++;
                }
            }

            return changed;
        }

        /// <summary>
        /// Convenience overload that runs <see cref="DisableBackdropShadows(Transform, string[])"/> across all root
        /// GameObjects in <paramref name="scene"/>.
        /// </summary>
        public static int DisableBackdropShadows(Scene scene, string[] backdropSubstrings)
        {
            if (!scene.IsValid() || backdropSubstrings == null || backdropSubstrings.Length == 0)
            {
                return 0;
            }

            int changed = 0;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                changed += DisableBackdropShadows(go.transform, backdropSubstrings);
            }

            return changed;
        }

        /// <summary>
        /// Scans renderers under <paramref name="root"/> and replaces structurally identical material instances with a
        /// single deterministic canonical material instance (preferring persisted assets with the lexicographically
        /// smallest asset path). Preserves every <see cref="MaterialPropertyBlock"/>, distinct shader keyword, pass
        /// toggle, render queue, and shader property value. Returns the number of material slot reassignments made.
        /// </summary>
        public static int DeduplicateIdenticalMaterials(Transform root)
        {
            if (root == null)
            {
                return 0;
            }

            return DeduplicateIdenticalMaterials(new[] { root });
        }

        /// <summary>
        /// Deduplicates structurally identical materials across multiple root transforms simultaneously so identical
        /// palette materials shared across separate scene hierarchies converge to one canonical material instance.
        /// </summary>
        public static int DeduplicateIdenticalMaterials(IEnumerable<Transform> roots)
        {
            if (roots == null)
            {
                return 0;
            }

            var renderers = new List<Renderer>();
            foreach (Transform root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                renderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
            }

            var canonicalByKey = new Dictionary<string, Material>(StringComparer.Ordinal);
            var keyByMaterial = new Dictionary<Material, string>();
            var uniqueMaterials = new HashSet<Material>();

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    if (mat == null || mat.shader == null)
                    {
                        continue;
                    }

                    uniqueMaterials.Add(mat);
                }
            }

            // Pick canonical material deterministically: persisted asset first, then smallest path/name.
            List<Material> ordered = uniqueMaterials
                .OrderBy(m => string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m)) ? 1 : 0)
                .ThenBy(m => AssetDatabase.GetAssetPath(m), StringComparer.Ordinal)
                .ThenBy(m => m.name, StringComparer.Ordinal)
                .ThenBy(m => m.GetInstanceID())
                .ToList();

            foreach (Material mat in ordered)
            {
                string key = ComputeMaterialSignature(mat);
                keyByMaterial[mat] = key;
                if (!canonicalByKey.ContainsKey(key))
                {
                    canonicalByKey[key] = mat;
                }
            }

            int replaced = 0;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                Material[] mats = renderer.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    if (mat == null || !keyByMaterial.TryGetValue(mat, out string key))
                    {
                        continue;
                    }

                    Material canonical = canonicalByKey[key];
                    if (!ReferenceEquals(mat, canonical))
                    {
                        mats[i] = canonical;
                        dirty = true;
                        replaced++;
                    }
                }

                if (dirty)
                {
                    renderer.sharedMaterials = mats;
                    EditorUtility.SetDirty(renderer);
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                    {
                        // Or the scene is saved without it.
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                }
            }

            return replaced;
        }

        /// <summary>
        /// Marks static scenery <see cref="MeshRenderer"/> GameObjects under <paramref name="root"/> with
        /// <see cref="StaticEditorFlags.BatchingStatic"/> while skipping any object inside
        /// <paramref name="dynamicRoots"/> or driven by animated, physics, moving, fading, actor, boss, or exit
        /// components. Never alters colliders, transforms, or <see cref="SkinnedMeshRenderer"/> objects.
        /// Returns the number of GameObjects newly flagged with <see cref="StaticEditorFlags.BatchingStatic"/>.
        /// </summary>
        public static int MarkStaticBatchingSafe(Transform root, HashSet<Transform> dynamicRoots)
        {
            if (root == null)
            {
                return 0;
            }

            var safeDynamic = dynamicRoots ?? new HashSet<Transform>();
            int marked = 0;

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                Transform tr = renderer.transform;
                if (IsInsideAny(tr, safeDynamic) || HasDynamicAncestor(tr))
                {
                    continue;
                }

                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                GameObject go = renderer.gameObject;
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                {
                    continue;
                }

                GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.BatchingStatic);
                marked++;
            }

            return marked;
        }

        /// <summary>
        /// Clears <see cref="StaticEditorFlags.BatchingStatic"/> on every renderer under <paramref name="dynamicRoots"/>
        /// while leaving all other static flags untouched. Prevents meshes toggled by <see cref="CavePassage"/>,
        /// <see cref="InteriorReveal"/>, or moving mechanisms from being baked into combined static batches.
        /// </summary>
        public static int ClearBatchingStatic(HashSet<Transform> dynamicRoots)
        {
            if (dynamicRoots == null || dynamicRoots.Count == 0)
            {
                return 0;
            }

            var seen = new HashSet<GameObject>();
            int cleared = 0;
            foreach (Transform root in dynamicRoots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer == null || !seen.Add(renderer.gameObject))
                    {
                        continue;
                    }

                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                    if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                    {
                        GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                        cleared++;
                    }
                }
            }

            return cleared;
        }

        /// <summary>
        /// Collects dynamic/moving/fading transforms across <paramref name="scene"/> that must never be static-batched:
        /// all <see cref="CameraOccluderFade"/> targets, <see cref="Dusk"/> lit papers, <see cref="InteriorReveal"/>
        /// hidden shells, <see cref="Lagoon"/> afloat surfaces/floats, actors, bosses, gates, exits, vignettes, and
        /// animated or rigidbody hierarchies.
        /// </summary>
        public static HashSet<Transform> CollectDynamicRoots(Scene scene)
        {
            var dynamicRoots = new HashSet<Transform>();
            if (!scene.IsValid())
            {
                return dynamicRoots;
            }

            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (CameraOccluderFade fade in rootGo.GetComponentsInChildren<CameraOccluderFade>(true))
                {
                    var so = new SerializedObject(fade);
                    SerializedProperty prop = so.FindProperty("_sceneryRoots");
                    if (prop == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        AddTransform(dynamicRoots, prop.GetArrayElementAtIndex(i).objectReferenceValue);
                    }
                }

                foreach (Dusk dusk in rootGo.GetComponentsInChildren<Dusk>(true))
                {
                    var so = new SerializedObject(dusk);
                    SerializedProperty papers = so.FindProperty("_papers");
                    if (papers == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < papers.arraySize; i++)
                    {
                        AddTransform(dynamicRoots, papers.GetArrayElementAtIndex(i).objectReferenceValue);
                    }
                }

                foreach (InteriorReveal reveal in rootGo.GetComponentsInChildren<InteriorReveal>(true))
                {
                    var so = new SerializedObject(reveal);
                    SerializedProperty hidden = so.FindProperty("_hideWhileInside");
                    if (hidden == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < hidden.arraySize; i++)
                    {
                        AddTransform(dynamicRoots, hidden.GetArrayElementAtIndex(i).objectReferenceValue);
                    }
                }

                foreach (Lagoon lagoon in rootGo.GetComponentsInChildren<Lagoon>(true))
                {
                    var so = new SerializedObject(lagoon);
                    foreach (string field in new[] { "_afloat", "_floats", "_wheels" })
                    {
                        SerializedProperty arr = so.FindProperty(field);
                        if (arr == null)
                        {
                            continue;
                        }

                        for (int i = 0; i < arr.arraySize; i++)
                        {
                            AddTransform(dynamicRoots, arr.GetArrayElementAtIndex(i).objectReferenceValue);
                        }
                    }
                }

                AddSerializedTargets<SlagField>(rootGo, dynamicRoots, "_wheels", "_crusts");
                AddSerializedTargets<CastingYard>(rootGo, dynamicRoots, "_arm", "_ladle", "_metal", "_stream", "_moulds");
                AddSerializedTargets<CastGear>(rootGo, dynamicRoots, "_model", "_bars");
                AddSerializedTargets<PressWalk>(rootGo, dynamicRoots, "_presses");
                AddSerializedTargets<Hoist>(rootGo, dynamicRoots, "_sled", "_gateBelow", "_gateAbove", "_railsBelow", "_railsAbove");
                AddSerializedTargets<HandWheel>(rootGo, dynamicRoots, "_wheel");
                AddSerializedTargets<MillHareArena>(rootGo, dynamicRoots, "_southGate", "_northGate", "_shard", "_wheelGhost", "_wheel");
                AddSerializedTargets<SealedGate>(rootGo, dynamicRoots, "_lights", "_gate");
                AddSerializedTargets<ValveSeal>(rootGo, dynamicRoots, "_valves", "_sails");
                AddSerializedTargets<WinchLever>(rootGo, dynamicRoots, "_arm");
                AddSerializedTargets<Ropeway>(rootGo, dynamicRoots, "_baskets");
                AddSerializedTargets<LostParcels>(rootGo, dynamicRoots, "_parcels");
                AddSerializedTargets<WeakBridge>(rootGo, dynamicRoots, "_boards");
                AddSerializedTargets<Winch>(rootGo, dynamicRoots, "_wheel", "_levers", "_gates");
                AddSerializedTargets<CavePassage>(rootGo, dynamicRoots, "_outdoors", "_indoors");
                AddSerializedTargets<GaleWagon>(rootGo, dynamicRoots, "_wagon", "_block");
                AddSerializedTargets<RamStones>(rootGo, dynamicRoots, "_walls", "_rubble", "_lump");
                AddSerializedTargets<TideLock>(rootGo, dynamicRoots, "_dials", "_lines", "_gate");
                AddSerializedTargets<BossGround>(rootGo, dynamicRoots, "_wayBack", "_wayOn");

                foreach (Transform tr in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (IsDynamicHost(tr))
                    {
                        dynamicRoots.Add(tr);
                    }
                }
            }

            return dynamicRoots;
        }

        /// <summary>
        /// Sets <see cref="Material.enableInstancing"/> to <c>true</c> on persisted shared materials used under
        /// <paramref name="roots"/> (or filtered by optional <paramref name="assetFolderPrefixes"/> and
        /// <paramref name="nameSubstrings"/>). Returns the number of materials newly enabled for GPU instancing.
        /// </summary>
        public static int EnableGpuInstancing(IEnumerable<Transform> roots, string[] assetFolderPrefixes = null, string[] nameSubstrings = null)
        {
            if (roots == null)
            {
                return 0;
            }

            string[] needles = nameSubstrings == null
                ? Array.Empty<string>()
                : nameSubstrings.Where(s => !string.IsNullOrEmpty(s)).Select(s => s.ToLowerInvariant()).ToArray();

            var seen = new HashSet<Material>();
            int enabled = 0;
            foreach (Transform root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    foreach (Material mat in renderer.sharedMaterials)
                    {
                        if (mat == null || mat.enableInstancing || !seen.Add(mat))
                        {
                            continue;
                        }

                        string path = AssetDatabase.GetAssetPath(mat);
                        if (string.IsNullOrEmpty(path))
                        {
                            continue;
                        }

                        if (assetFolderPrefixes != null && assetFolderPrefixes.Length > 0
                            && !assetFolderPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal)))
                        {
                            continue;
                        }

                        if (needles.Length > 0)
                        {
                            string lowerName = mat.name.ToLowerInvariant();
                            if (!needles.Any(n => lowerName.Contains(n)))
                            {
                                continue;
                            }
                        }

                        mat.enableInstancing = true;
                        EditorUtility.SetDirty(mat);
                        enabled++;
                    }
                }
            }

            return enabled;
        }

        /// <summary>Computes a structural equality signature for <paramref name="mat"/>.</summary>
        public static string ComputeMaterialSignature(Material mat)
        {
            var sb = new StringBuilder(256);
            Shader shader = mat.shader;
            sb.Append(shader != null ? shader.name : "<null>");
            sb.Append("|q=").Append(mat.renderQueue);
            sb.Append("|inst=").Append(mat.enableInstancing ? '1' : '0');
            sb.Append("|gi=").Append((int)mat.globalIlluminationFlags);
            sb.Append("|ds=").Append(mat.doubleSidedGI ? '1' : '0');

            string[] keywords = mat.shaderKeywords;
            if (keywords != null && keywords.Length > 0)
            {
                Array.Sort(keywords, StringComparer.Ordinal);
                sb.Append("|kw=").Append(string.Join(",", keywords));
            }

            for (int p = 0; p < InspectedPasses.Length; p++)
            {
                string pass = InspectedPasses[p];
                sb.Append('|').Append(pass).Append('=').Append(mat.GetShaderPassEnabled(pass) ? '1' : '0');
            }

            if (shader != null)
            {
                int count = shader.GetPropertyCount();
                for (int i = 0; i < count; i++)
                {
                    string propName = shader.GetPropertyName(i);
                    int propId = Shader.PropertyToID(propName);
                    ShaderPropertyType type = shader.GetPropertyType(i);
                    sb.Append('|').Append(propName).Append(':').Append((int)type).Append('=');
                    switch (type)
                    {
                        case ShaderPropertyType.Color:
                            Color c = mat.GetColor(propId);
                            sb.AppendFormat(CultureInfo.InvariantCulture, "{0:F5},{1:F5},{2:F5},{3:F5}", c.r, c.g, c.b, c.a);
                            break;
                        case ShaderPropertyType.Vector:
                            Vector4 v = mat.GetVector(propId);
                            sb.AppendFormat(CultureInfo.InvariantCulture, "{0:F5},{1:F5},{2:F5},{3:F5}", v.x, v.y, v.z, v.w);
                            break;
                        case ShaderPropertyType.Float:
                        case ShaderPropertyType.Range:
                            sb.AppendFormat(CultureInfo.InvariantCulture, "{0:F5}", mat.GetFloat(propId));
                            break;
                        case ShaderPropertyType.Int:
                            sb.Append(mat.GetInteger(propId));
                            break;
                        case ShaderPropertyType.Texture:
                            Texture tex = mat.GetTexture(propId);
                            Vector2 off = mat.GetTextureOffset(propId);
                            Vector2 scale = mat.GetTextureScale(propId);
                            sb.Append(tex != null ? tex.GetInstanceID() : 0);
                            sb.AppendFormat(CultureInfo.InvariantCulture, "@{0:F4},{1:F4}*{2:F4},{3:F4}", off.x, off.y, scale.x, scale.y);
                            break;
                    }
                }
            }

            return sb.ToString();
        }

        /// <summary>Measures renderers, triangles, shadow casters, shadow-pass triangles, materials, instancing, and static batching flags for <paramref name="scene"/>.</summary>
        public static ScenePerfStats MeasureScene(Scene scene)
        {
            var stats = new ScenePerfStats { SceneName = scene.name };
            var uniqueMats = new HashSet<Material>();
            var matsBySig = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                string rootName = rootGo.name;
                foreach (Renderer renderer in rootGo.GetComponentsInChildren<Renderer>(false))
                {
                    if (renderer == null || !renderer.enabled)
                    {
                        continue;
                    }

                    Mesh mesh = null;
                    if (renderer is MeshRenderer)
                    {
                        stats.MeshRenderers++;
                        MeshFilter filter = renderer.GetComponent<MeshFilter>();
                        mesh = filter != null ? filter.sharedMesh : null;
                        if ((GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                        {
                            stats.StaticBatchedRenderers++;
                        }
                    }
                    else if (renderer is SkinnedMeshRenderer smr)
                    {
                        stats.SkinnedRenderers++;
                        mesh = smr.sharedMesh;
                    }
                    else
                    {
                        continue;
                    }

                    stats.EnabledRenderers++;
                    long tris = CountTriangles(mesh);
                    stats.TotalTriangles += tris;
                    stats.RootRenderers[rootName] = (stats.RootRenderers.TryGetValue(rootName, out int rCount) ? rCount : 0) + 1;

                    if (renderer.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        stats.ShadowCasters++;
                        stats.ShadowPassTriangles += tris;
                        stats.RootShadowCasters[rootName] = (stats.RootShadowCasters.TryGetValue(rootName, out int sCount) ? sCount : 0) + 1;
                        stats.RootShadowTris[rootName] = (stats.RootShadowTris.TryGetValue(rootName, out long sTris) ? sTris : 0) + tris;
                    }

                    foreach (Material mat in renderer.sharedMaterials)
                    {
                        if (mat != null)
                        {
                            uniqueMats.Add(mat);
                        }
                    }
                }
            }

            stats.UniqueMaterials = uniqueMats.Count;
            stats.MaterialNames = uniqueMats.Select(mat => mat.name).OrderBy(name => name).ToArray();
            foreach (Material mat in uniqueMats)
            {
                if (mat.enableInstancing)
                {
                    stats.InstancedMaterials++;
                }

                string sig = ComputeMaterialSignature(mat);
                if (!matsBySig.TryGetValue(sig, out List<string> list))
                {
                    list = new List<string>();
                    matsBySig[sig] = list;
                }

                string path = AssetDatabase.GetAssetPath(mat);
                list.Add(string.IsNullOrEmpty(path) ? mat.name : path);
            }

            foreach (List<string> group in matsBySig.Values)
            {
                if (group.Count > 1)
                {
                    stats.DuplicateGroups.Add(string.Join(" == ", group));
                }
            }

            return stats;
        }

        /// <summary>
        /// Batchmode audit entry point: logs detailed before/after metrics for Greenwood, WarFront, and Fenlight
        /// without modifying any scene or material asset.
        /// </summary>
        public static void AuditTargets()
        {
            string[] scenes =
            {
                GreenwoodSceneBuilder.ScenePath,
                WarFrontSceneBuilder.ScenePath,
                FenlightSceneBuilder.ScenePath,
            };

            foreach (string path in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ScenePerfStats stats = MeasureScene(scene);
                Debug.Log(FormatStats(stats));
            }
        }

        /// <summary>
        /// Batchmode audit entry point for Wave 6 targets (Awakening and Ashforge) with detailed per-root and
        /// per-prefix shadow-caster/triangle breakdown. Does not modify any scene or material asset.
        /// </summary>
        public static void AuditWave6Targets()
        {
            string[] scenes =
            {
                AwakeningSceneBuilder.ScenePath,
                AshforgeSceneBuilder.ScenePath,
            };

            foreach (string path in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ScenePerfStats stats = MeasureScene(scene);
                Debug.Log(FormatStats(stats));
                Debug.Log(FormatDetailedBreakdown(scene));
            }
        }

        /// <summary>
        /// Batchmode audit entry point for Wave 7 targets (SaltPans, Highmarch, BuriedPass, and TideLock) with detailed
        /// per-root, per-prefix, and material breakdown. Does not modify any scene or material asset.
        /// </summary>
        public static void AuditWave7Targets()
        {
            string[] scenes =
            {
                SaltPansSceneBuilder.ScenePath,
                HighmarchSceneBuilder.ScenePath,
                BuriedPassSceneBuilder.ScenePath,
                TideLockSceneBuilder.ScenePath,
            };

            foreach (string path in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ScenePerfStats stats = MeasureScene(scene);
                Debug.Log(FormatStats(stats));
                Debug.Log(FormatDetailedBreakdown(scene));
            }
        }

        /// <summary>Rebuilds SaltPans, Highmarch, BuriedPass, and TideLock in one batchmode launch with Wave 7 optimizations.</summary>
        public static void RebuildWave7Targets()
        {
            SaltPansSceneBuilder.Build();
            HighmarchSceneBuilder.Build();
            BuriedPassSceneBuilder.Build();
            TideLockSceneBuilder.Build();
        }

        /// <summary>
        /// Captures real URP gameplay-camera verification PNGs for SaltPans, Highmarch, BuriedPass, and TideLock into
        /// <c>docs/playtests/w7-perf/</c>.
        /// Run in batchmode WITHOUT <c>-nographics</c>:
        /// <c>-executeMethod Echo.Editor.ScenePerfOptimizer.CaptureWave7VerificationShots</c>.
        /// </summary>
        public static void CaptureWave7VerificationShots()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w7-perf");
            Directory.CreateDirectory(outDir);

            (string FileName, string ScenePath, Vector3? OverrideTarget)[] targets =
            {
                ("03_saltpans_after.png", SaltPansSceneBuilder.ScenePath, SaltPansSceneBuilder.SpawnPosition),
                ("04_highmarch_after.png", HighmarchSceneBuilder.ScenePath, HighmarchSceneBuilder.SpawnPosition),
                ("05_buriedpass_after.png", BuriedPassSceneBuilder.ScenePath, BuriedPassSceneBuilder.SpawnPosition),
                ("09_tidelock_after.png", TideLockSceneBuilder.ScenePath, new Vector3(12f, 0f, 347.5f)),
            };

            try
            {
                foreach ((string fileName, string scenePath, Vector3? overrideTarget) in targets)
                {
                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    ResetShaderGlobals();

                    foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        canvas.enabled = false;
                    }

                    foreach (GorgeMist mist in Object.FindObjectsByType<GorgeMist>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        mist.enabled = false;
                        mist.enabled = true;
                    }

                    Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
                    if (cam == null)
                    {
                        throw new InvalidOperationException($"No camera found in {scenePath}");
                    }

                    foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
                    {
                        if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                        {
                            mb.enabled = false;
                        }
                    }

                    cam.fieldOfView = GameplayFov;
                    cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1400f);

                    Vector3 target = overrideTarget ?? FindSpawn(cam);
                    CameraHaze haze = cam.GetComponent<CameraHaze>();
                    Dusk dusk = Object.FindAnyObjectByType<Dusk>();
                    LocalLampRig lampRig = Object.FindAnyObjectByType<LocalLampRig>();

                    float origFogStart = RenderSettings.fogStartDistance;
                    float origFogEnd = RenderSettings.fogEndDistance;
                    var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
                    RenderTexture prevActive = RenderTexture.active;
                    RenderTexture prevTarget = cam.targetTexture;
                    try
                    {
                        cam.targetTexture = rt;
                        RenderTexture.active = rt;

                        AimCamera(cam, target);
                        ApplyShotAtmosphere(cam, target, haze, dusk, lampRig, origFogStart, origFogEnd);
                        cam.Render();
                        cam.Render();
                        SaveShot(cam, tex, Path.Combine(outDir, fileName));
                    }
                    finally
                    {
                        RenderSettings.fogStartDistance = origFogStart;
                        RenderSettings.fogEndDistance = origFogEnd;
                        cam.targetTexture = prevTarget;
                        RenderTexture.active = prevActive;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(tex);
                    }

                    Debug.Log($"[EchoPerf] Captured {scene.name} -> {fileName} target={target}");
                }
            }
            finally
            {
                ResetShaderGlobals();
            }
        }

        /// <summary>
        /// Captures real URP gameplay-camera spawn and landmark PNGs for Awakening and Ashforge into
        /// <c>docs/playtests/w6-perf/</c>, matching <see cref="CampaignVisualAudit"/> framing so shots can be
        /// compared directly against <c>docs/playtests/p0-fixes/</c>.
        /// Run in batchmode WITHOUT <c>-nographics</c>:
        /// <c>-executeMethod Echo.Editor.ScenePerfOptimizer.CaptureWave6VerificationShots</c>.
        /// </summary>
        public static void CaptureWave6VerificationShots()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w6-perf");
            Directory.CreateDirectory(outDir);

            (string Index, string Slug, string ScenePath)[] targets =
            {
                ("01", "awakening", AwakeningSceneBuilder.ScenePath),
                ("06", "ashforge", AshforgeSceneBuilder.ScenePath),
            };

            try
            {
                foreach ((string index, string slug, string scenePath) in targets)
                {
                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    ResetShaderGlobals();

                    foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        canvas.enabled = false;
                    }

                    foreach (GorgeMist mist in Object.FindObjectsByType<GorgeMist>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        mist.enabled = false;
                        mist.enabled = true;
                    }

                    Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
                    if (cam == null)
                    {
                        throw new InvalidOperationException($"No camera found in {scenePath}");
                    }

                    foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
                    {
                        if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                        {
                            mb.enabled = false;
                        }
                    }

                    cam.fieldOfView = GameplayFov;
                    cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1200f);

                    Vector3 spawn = FindSpawn(cam);
                    Vector3 landmark = FindLandmark(spawn);
                    CameraHaze haze = cam.GetComponent<CameraHaze>();
                    Dusk dusk = Object.FindAnyObjectByType<Dusk>();
                    LocalLampRig lampRig = Object.FindAnyObjectByType<LocalLampRig>();

                    float origFogStart = RenderSettings.fogStartDistance;
                    float origFogEnd = RenderSettings.fogEndDistance;
                    var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
                    RenderTexture prevActive = RenderTexture.active;
                    RenderTexture prevTarget = cam.targetTexture;
                    try
                    {
                        cam.targetTexture = rt;
                        RenderTexture.active = rt;

                        // Warmup renders so batchmode URP initializes the render target cleanly.
                        AimCamera(cam, spawn);
                        ApplyShotAtmosphere(cam, spawn, haze, dusk, lampRig, origFogStart, origFogEnd);
                        cam.Render();
                        cam.Render();

                        AimCamera(cam, spawn);
                        ApplyShotAtmosphere(cam, spawn, haze, dusk, lampRig, origFogStart, origFogEnd);
                        SaveShot(cam, tex, Path.Combine(outDir, $"{index}_{slug}_spawn.png"));

                        AimCamera(cam, landmark);
                        ApplyShotAtmosphere(cam, landmark, haze, dusk, lampRig, origFogStart, origFogEnd);
                        SaveShot(cam, tex, Path.Combine(outDir, $"{index}_{slug}_landmark.png"));
                    }
                    finally
                    {
                        RenderSettings.fogStartDistance = origFogStart;
                        RenderSettings.fogEndDistance = origFogEnd;
                        cam.targetTexture = prevTarget;
                        RenderTexture.active = prevActive;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(tex);
                    }

                    Debug.Log($"[EchoPerf] Captured {scene.name} spawn={spawn} landmark={landmark}");
                }
            }
            finally
            {
                ResetShaderGlobals();
            }
        }

        static void AimCamera(Camera cam, Vector3 target)
        {
            Vector3 pos = target + GameplayOffset;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
        }

        static void SaveShot(Camera cam, Texture2D tex, string filePath)
        {
            cam.Render();
            tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            Debug.Log($"[EchoPerf] Saved verification shot {filePath}");
        }

        static Vector3 FindLandmark(Vector3 spawn)
        {
            BossGround boss = Object.FindAnyObjectByType<BossGround>();
            if (boss != null)
            {
                var so = new SerializedObject(boss);
                foreach (string field in new[] { "_pangolin", "_ray", "_ram", "_heron", "_stag", "_view", "_entryView" })
                {
                    SerializedProperty prop = so.FindProperty(field);
                    if (prop == null || prop.propertyType != SerializedPropertyType.ObjectReference || prop.objectReferenceValue == null)
                    {
                        continue;
                    }

                    Vector3 p = prop.objectReferenceValue is Transform t ? t.position
                        : prop.objectReferenceValue is Component c ? c.transform.position
                        : prop.objectReferenceValue is GameObject g ? g.transform.position : spawn;
                    if (Vector3.Distance(p, spawn) > 5f)
                    {
                        return p;
                    }
                }
            }

            MillHareArena hare = Object.FindAnyObjectByType<MillHareArena>();
            if (hare != null)
            {
                var so = new SerializedObject(hare);
                SerializedProperty centre = so.FindProperty("_centre");
                if (centre != null && Vector3.Distance(centre.vector3Value, spawn) > 5f)
                {
                    return centre.vector3Value;
                }
            }

            return spawn + new Vector3(0f, 0f, 40f);
        }

        static string FormatDetailedBreakdown(Scene scene)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[EchoPerfDetail] {scene.name} breakdown:");

            var byBranch = new Dictionary<string, (int Renderers, int Casters, long Tris, long ShadowTris)>();
            var byPrefix = new Dictionary<string, (int Renderers, int Casters, long Tris, long ShadowTris)>();
            var allMats = new HashSet<Material>();

            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Renderer r in rootGo.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled)
                    {
                        continue;
                    }

                    Mesh mesh = r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh
                        : r is SkinnedMeshRenderer smr ? smr.sharedMesh : null;
                    if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                    {
                        continue;
                    }

                    long tris = CountTriangles(mesh);
                    bool casts = r.shadowCastingMode != ShadowCastingMode.Off;
                    string branch = r.transform == rootGo.transform ? rootGo.name
                        : $"{rootGo.name}/{FirstChildUnder(r.transform, rootGo.transform)}";
                    AddBucket(byBranch, branch, casts, tris);

                    string prefix = ExtractPrefix(r.name);
                    AddBucket(byPrefix, $"{rootGo.name}:{prefix}", casts, tris);

                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m != null)
                        {
                            allMats.Add(m);
                        }
                    }
                }
            }

            sb.AppendLine("  Top Branches (by shadow casters / tris):");
            foreach (var kv in byBranch.OrderByDescending(k => k.Value.ShadowTris).ThenByDescending(k => k.Value.Casters).Take(30))
            {
                sb.AppendLine($"    {kv.Key}: rend={kv.Value.Renderers} cast={kv.Value.Casters} tris={kv.Value.Tris:N0} shTris={kv.Value.ShadowTris:N0}");
            }

            sb.AppendLine("  Top Prefixes (by shadow casters):");
            foreach (var kv in byPrefix.OrderByDescending(k => k.Value.Casters).Take(40))
            {
                sb.AppendLine($"    {kv.Key}: rend={kv.Value.Renderers} cast={kv.Value.Casters} tris={kv.Value.Tris:N0} shTris={kv.Value.ShadowTris:N0}");
            }

            sb.AppendLine($"  All Unique Materials ({allMats.Count}):");
            foreach (Material m in allMats.OrderBy(m => AssetDatabase.GetAssetPath(m)).ThenBy(m => m.name))
            {
                string path = AssetDatabase.GetAssetPath(m);
                sb.AppendLine($"    - {(string.IsNullOrEmpty(path) ? "<scene>" + m.name : path)} (shader={m.shader?.name}, inst={m.enableInstancing}, q={m.renderQueue})");
            }

            return sb.ToString();
        }

        static void AddBucket(Dictionary<string, (int Renderers, int Casters, long Tris, long ShadowTris)> dict, string key, bool casts, long tris)
        {
            dict.TryGetValue(key, out var cur);
            dict[key] = (cur.Renderers + 1, cur.Casters + (casts ? 1 : 0), cur.Tris + tris, cur.ShadowTris + (casts ? tris : 0));
        }

        static string FirstChildUnder(Transform tr, Transform root)
        {
            Transform cur = tr;
            while (cur.parent != null && cur.parent != root)
            {
                cur = cur.parent;
            }

            return cur.name;
        }

        static string ExtractPrefix(string name)
        {
            int under = name.IndexOf('_');
            if (under > 0 && under < name.Length - 1)
            {
                int i = under + 1;
                while (i < name.Length && char.IsLetter(name[i]))
                {
                    i++;
                }

                if (i > under + 1)
                {
                    return name.Substring(0, i);
                }
            }

            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }

        static void AddSerializedTargets<T>(GameObject rootGo, HashSet<Transform> dynamicRoots, params string[] fieldNames) where T : Component
        {
            foreach (T comp in rootGo.GetComponentsInChildren<T>(true))
            {
                var so = new SerializedObject(comp);
                foreach (string field in fieldNames)
                {
                    SerializedProperty prop = so.FindProperty(field);
                    if (prop == null)
                    {
                        continue;
                    }

                    if (prop.isArray)
                    {
                        for (int i = 0; i < prop.arraySize; i++)
                        {
                            AddTransform(dynamicRoots, prop.GetArrayElementAtIndex(i).objectReferenceValue);
                        }
                    }
                    else
                    {
                        AddTransform(dynamicRoots, prop.objectReferenceValue);
                    }
                }
            }
        }

        /// <summary>
        /// Captures one real URP gameplay-camera PNG per rebuilt stage into <c>docs/playtests/perf-pass/</c>.
        /// Run in batchmode WITHOUT <c>-nographics</c>:
        /// <c>-executeMethod Echo.Editor.ScenePerfOptimizer.CaptureVerificationShots</c>.
        /// </summary>
        public static void CaptureVerificationShots()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "perf-pass");
            Directory.CreateDirectory(outDir);

            (string Slug, string ScenePath)[] targets =
            {
                ("greenwood", GreenwoodSceneBuilder.ScenePath),
                ("warfront", WarFrontSceneBuilder.ScenePath),
                ("fenlight", FenlightSceneBuilder.ScenePath),
            };

            try
            {
                foreach ((string slug, string scenePath) in targets)
                {
                    EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    ResetShaderGlobals();

                    foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        canvas.enabled = false;
                    }

                    foreach (GorgeMist mist in Object.FindObjectsByType<GorgeMist>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    {
                        mist.enabled = false;
                        mist.enabled = true;
                    }

                    Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
                    if (cam == null)
                    {
                        throw new InvalidOperationException($"No camera found in {scenePath}");
                    }

                    foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
                    {
                        if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                        {
                            mb.enabled = false;
                        }
                    }

                    cam.fieldOfView = GameplayFov;
                    cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1200f);

                    Vector3 target = FindSpawn(cam);
                    CameraHaze haze = cam.GetComponent<CameraHaze>();
                    Dusk dusk = Object.FindAnyObjectByType<Dusk>();
                    LocalLampRig lampRig = Object.FindAnyObjectByType<LocalLampRig>();

                    float origFogStart = RenderSettings.fogStartDistance;
                    float origFogEnd = RenderSettings.fogEndDistance;
                    var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
                    RenderTexture prevActive = RenderTexture.active;
                    RenderTexture prevTarget = cam.targetTexture;
                    try
                    {
                        cam.targetTexture = rt;
                        RenderTexture.active = rt;
                        Vector3 pos = target + GameplayOffset;
                        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
                        ApplyShotAtmosphere(cam, target, haze, dusk, lampRig, origFogStart, origFogEnd);
                        cam.Render();
                        cam.Render();
                        cam.Render();
                        tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
                        tex.Apply();
                        string filePath = Path.Combine(outDir, $"{slug}_after.png");
                        File.WriteAllBytes(filePath, tex.EncodeToPNG());
                        Debug.Log($"[EchoPerf] Saved verification shot {filePath}");
                    }
                    finally
                    {
                        RenderSettings.fogStartDistance = origFogStart;
                        RenderSettings.fogEndDistance = origFogEnd;
                        cam.targetTexture = prevTarget;
                        RenderTexture.active = prevActive;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(tex);
                    }
                }
            }
            finally
            {
                ResetShaderGlobals();
            }
        }

        public static string FormatStats(ScenePerfStats stats)
        {
            var sb = new StringBuilder();
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "[EchoPerf] {0}: renderers={1} (mesh={2}, skin={3}) tris={4:N0} shadows={5} shadowTris={6:N0} mats={7} instancedMats={8} staticBatched={9}",
                stats.SceneName, stats.EnabledRenderers, stats.MeshRenderers, stats.SkinnedRenderers,
                stats.TotalTriangles, stats.ShadowCasters, stats.ShadowPassTriangles,
                stats.UniqueMaterials, stats.InstancedMaterials, stats.StaticBatchedRenderers);
            sb.AppendLine();
            sb.Append("  TopShadowTris: ");
            sb.AppendLine(string.Join(", ", stats.RootShadowTris.OrderByDescending(kv => kv.Value).Take(8)
                .Select(kv => $"{kv.Key}={kv.Value:N0} ({stats.RootShadowCasters[kv.Key]} casters)")));
            if (stats.DuplicateGroups.Count > 0)
            {
                sb.AppendLine($"  DuplicateMatGroups ({stats.DuplicateGroups.Count}):");
                foreach (string group in stats.DuplicateGroups)
                {
                    sb.AppendLine($"    - {group}");
                }
            }
            else
            {
                sb.AppendLine("  DuplicateMatGroups (0)");
            }

            return sb.ToString();
        }

        static bool MatchesAncestorSubstring(Transform start, Transform stopInclusive, string[] lowerNeedles)
        {
            Transform current = start;
            while (current != null)
            {
                string lower = current.name.ToLowerInvariant();
                for (int i = 0; i < lowerNeedles.Length; i++)
                {
                    if (lower.Contains(lowerNeedles[i]))
                    {
                        return true;
                    }
                }

                if (current == stopInclusive)
                {
                    break;
                }

                current = current.parent;
            }

            return false;
        }

        static bool IsInsideAny(Transform tr, HashSet<Transform> roots)
        {
            Transform current = tr;
            while (current != null)
            {
                if (roots.Contains(current))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        static bool HasDynamicAncestor(Transform tr)
        {
            Transform current = tr;
            while (current != null)
            {
                if (IsDynamicHost(current))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        static bool IsDynamicHost(Transform tr)
        {
            if (tr.GetComponent<Animator>() != null
                || tr.GetComponent<Rigidbody>() != null
                || tr.GetComponent<CharacterController>() != null
                || tr.GetComponent<StageExit>() != null
                || tr.GetComponent<LiftGate>() != null
                || tr.GetComponent<EchoVignette>() != null
                || tr.GetComponent<GuardPost>() != null
                || tr.GetComponent<PlayerController>() != null
                || tr.GetComponent<Waterwheel>() != null
                || tr.GetComponent<TimberGate>() != null
                || tr.GetComponent<RingedTree>() != null
                || tr.GetComponent<LiftSnag>() != null
                || tr.GetComponent<LogPond>() != null
                || tr.GetComponent<StumpLog>() != null
                || tr.GetComponent<PartyLift>() != null
                || tr.GetComponent<Lagoon>() != null
                || tr.GetComponent<DryReeds>() != null
                || tr.GetComponent<FireSpot>() != null
                || tr.GetComponent<Flame>() != null
                || tr.GetComponent<SpareLantern>() != null
                || tr.GetComponent<DryTide>() != null
                || tr.GetComponent<WarFront>() != null
                || tr.GetComponent<Bystander>() != null
                || tr.GetComponent<SentryCue>() != null
                || tr.GetComponent<BossGround>() != null
                || tr.GetComponent<Timber>() != null
                || tr.GetComponent<StrikeBell>() != null
                || tr.GetComponent<Woodcutter>() != null
                || tr.GetComponent<TangleDrift>() != null
                || tr.GetComponent<MistGate>() != null
                || tr.GetComponent<LoopingActor>() != null
                || tr.GetComponent<AwakeningGuide>() != null
                || tr.GetComponent<GoldenHare>() != null
                || tr.GetComponent<HandWheel>() != null
                || tr.GetComponent<SlagField>() != null
                || tr.GetComponent<PressWalk>() != null
                || tr.GetComponent<CastingYard>() != null
                || tr.GetComponent<CastGear>() != null
                || tr.GetComponent<Hoist>() != null
                || tr.GetComponent<CableCar>() != null
                || tr.GetComponent<MirrorView>() != null
                || tr.GetComponent<PansTide>() != null
                || tr.GetComponent<Ropeway>() != null
                || tr.GetComponent<SealedGate>() != null
                || tr.GetComponent<ValveSeal>() != null
                || tr.GetComponent<BellSeal>() != null
                || tr.GetComponent<LeverSeal>() != null
                || tr.GetComponent<WinchLever>() != null
                || tr.GetComponent<Winch>() != null
                || tr.GetComponent<WeakBridge>() != null
                || tr.GetComponent<CavePassage>() != null
                || tr.GetComponent<GaleWagon>() != null
                || tr.GetComponent<TideLock>() != null
                || tr.GetComponent<Echo.Echoes.EchoSpring>() != null
                || tr.GetComponent<LostParcels>() != null
                || tr.GetComponent<RamStones>() != null)
            {
                return true;
            }

            foreach (MonoBehaviour mb in tr.GetComponents<MonoBehaviour>())
            {
                if (mb == null)
                {
                    continue;
                }

                string typeName = mb.GetType().Name;
                if (typeName.Contains("MovingPlatform")
                    || typeName.Contains("Enemy")
                    || typeName.Contains("Boss")
                    || typeName.Contains("GuardLord")
                    || typeName.Contains("CustomsMachine")
                    || typeName.Contains("BelfryStag")
                    || typeName.Contains("LanternHeron")
                    || typeName.Contains("KilnPangolin")
                    || typeName.Contains("MillHare")
                    || typeName.Contains("MirrorRay")
                    || typeName.Contains("RayRelay")
                    || typeName.Contains("ClockhornRam")
                    || typeName.Contains("Breaker"))
                {
                    return true;
                }
            }

            return false;
        }

        static void AddTransform(HashSet<Transform> set, Object obj)
        {
            if (obj is Transform t)
            {
                set.Add(t);
            }
            else if (obj is Component c)
            {
                set.Add(c.transform);
            }
            else if (obj is GameObject g)
            {
                set.Add(g.transform);
            }
        }

        static long CountTriangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            long tris = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) == MeshTopology.Triangles)
                {
                    tris += mesh.GetIndexCount(s) / 3;
                }
            }

            return tris;
        }

        static Vector3 FindSpawn(Camera cam)
        {
            PlayerJoinManager pjm = Object.FindAnyObjectByType<PlayerJoinManager>();
            if (pjm != null)
            {
                var so = new SerializedObject(pjm);
                var spawn = so.FindProperty("_spawnPoint")?.objectReferenceValue as Transform;
                if (spawn != null)
                {
                    return spawn.position;
                }
            }

            return cam.transform.position + cam.transform.forward * 21f;
        }

        static void ApplyShotAtmosphere(Camera cam, Vector3 target, CameraHaze haze, Dusk dusk, LocalLampRig lampRig,
            float origFogStart, float origFogEnd)
        {
            if (haze != null)
            {
                var so = new SerializedObject(haze);
                float start = so.FindProperty("_start")?.floatValue ?? 3f;
                float depth = so.FindProperty("_depth")?.floatValue ?? 46f;
                float groundLevel = so.FindProperty("_ground")?.floatValue ?? 0f;
                float down = -cam.transform.forward.y;
                if (down > 0.1f && cam.transform.position.y > groundLevel)
                {
                    float ground = (cam.transform.position.y - groundLevel) / down;
                    RenderSettings.fogStartDistance = ground + start;
                    RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + depth;
                }
                else
                {
                    RenderSettings.fogStartDistance = origFogStart;
                    RenderSettings.fogEndDistance = origFogEnd;
                }
            }

            if (dusk != null)
            {
                ApplyDuskGlobals(target, dusk);
            }
            else if (lampRig != null)
            {
                ApplyLocalLampGlobals(cam.transform.position + cam.transform.forward * 18f);
            }
            else
            {
                Shader.SetGlobalVector(GloomId, Vector4.zero);
                Shader.SetGlobalFloat(LampCountId, 0f);
            }
        }

        static void ApplyDuskGlobals(Vector3 target, Dusk dusk)
        {
            var so = new SerializedObject(dusk);
            Color gloomColor = so.FindProperty("_gloom")?.colorValue ?? new Color(0.54f, 0.6f, 0.86f);
            float share = so.FindProperty("_share")?.floatValue ?? 0.9f;
            Color lampColor = so.FindProperty("_lamp")?.colorValue ?? new Color(1.75f, 0.92f, 0.34f);
            Color fireColor = so.FindProperty("_fire")?.colorValue ?? new Color(2.3f, 1.15f, 0.42f);
            Color litColor = so.FindProperty("_lit")?.colorValue ?? new Color(1.35f, 0.94f, 0.62f);
            Color darkColor = so.FindProperty("_dark")?.colorValue ?? new Color(0.2f, 0.22f, 0.4f);

            SerializedProperty burningProp = so.FindProperty("_burning");
            bool[] burning = new bool[burningProp != null ? burningProp.arraySize : 0];
            for (int i = 0; i < burning.Length; i++)
            {
                burning[i] = burningProp.GetArrayElementAtIndex(i).boolValue;
            }

            SerializedProperty papersProp = so.FindProperty("_papers");
            SerializedProperty paperQuartersProp = so.FindProperty("_paperQuarters");
            if (papersProp != null && paperQuartersProp != null)
            {
                var block = new MaterialPropertyBlock();
                int count = Mathf.Min(papersProp.arraySize, paperQuartersProp.arraySize);
                for (int i = 0; i < count; i++)
                {
                    var r = papersProp.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                    int q = paperQuartersProp.GetArrayElementAtIndex(i).intValue;
                    if (r == null)
                    {
                        continue;
                    }

                    bool isLit = q >= 0 && q < burning.Length && burning[q];
                    block.SetColor(AlbedoId, isLit ? litColor : darkColor);
                    r.SetPropertyBlock(block);
                }
            }

            var near = new List<(float Far, Vector4 Place, Color Light)>();
            void Add(Vector3 at, float reach, Color color)
            {
                if (reach <= 0.01f)
                {
                    return;
                }

                var off = new Vector2(at.x - target.x, at.z - target.z);
                near.Add((off.magnitude, new Vector4(at.x, at.y, at.z, reach), color));
            }

            foreach (FireSpot spot in Object.FindObjectsByType<FireSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var fso = new SerializedObject(spot);
                bool burnsFirst = fso.FindProperty("_burnsFirst")?.boolValue ?? false;
                float reach = fso.FindProperty("_reach")?.floatValue ?? 9f;
                var fireTr = fso.FindProperty("_fire")?.objectReferenceValue as Transform;
                if (burnsFirst && fireTr != null)
                {
                    Add(fireTr.position + Vector3.up * 0.45f, reach, fireColor);
                }
            }

            foreach (SmallLight small in Object.FindObjectsByType<SmallLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Add(small.transform.position, small.Reach, small.Color * small.Glow);
            }

            SerializedProperty lampsProp = so.FindProperty("_lamps");
            SerializedProperty quartersProp = so.FindProperty("_quarters");
            if (lampsProp != null && quartersProp != null)
            {
                int count = Mathf.Min(lampsProp.arraySize, quartersProp.arraySize);
                for (int i = 0; i < count; i++)
                {
                    int q = quartersProp.GetArrayElementAtIndex(i).intValue;
                    if (q >= 0 && q < burning.Length && burning[q])
                    {
                        Vector4 v = lampsProp.GetArrayElementAtIndex(i).vector4Value;
                        Add(new Vector3(v.x, v.y, v.z), v.w, lampColor);
                    }
                }
            }

            PushLamps(near, gloomColor.linear, share);
        }

        static void ApplyLocalLampGlobals(Vector3 focus)
        {
            var near = new List<(float Far, Vector4 Place, Color Light)>();
            foreach (SmallLight small in Object.FindObjectsByType<SmallLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (small.Glow <= 0.01f || small.Reach <= 0.01f)
                {
                    continue;
                }

                Vector3 p = small.transform.position;
                near.Add(((p - focus).sqrMagnitude, new Vector4(p.x, p.y, p.z, small.Reach), small.Color * small.Glow));
            }

            PushLamps(near, Color.black, 0f);
        }

        static void PushLamps(List<(float Far, Vector4 Place, Color Light)> near, Color gloomLinear, float share)
        {
            near.Sort((a, b) => a.Far.CompareTo(b.Far));
            var places = new Vector4[MaxShaderLamps];
            var lights = new Vector4[MaxShaderLamps];
            int count = Mathf.Min(MaxShaderLamps, near.Count);
            float edge = near.Count > MaxShaderLamps ? near[MaxShaderLamps].Far : float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                places[i] = near[i].Place;
                float fade = share > 0f ? Mathf.Clamp01((edge - near[i].Far) / 4f) : 1f;
                lights[i] = near[i].Light * fade;
            }

            Shader.SetGlobalVector(GloomId, share > 0f ? new Vector4(gloomLinear.r, gloomLinear.g, gloomLinear.b, share) : Vector4.zero);
            Shader.SetGlobalFloat(LampCountId, count);
            Shader.SetGlobalVectorArray(LampsId, places);
            Shader.SetGlobalVectorArray(LampLightId, lights);
        }

        static void ResetShaderGlobals()
        {
            Shader.SetGlobalVector(MistId, Vector4.zero);
            Shader.SetGlobalColor(MistColorId, Color.black);
            Shader.SetGlobalVector(GloomId, Vector4.zero);
            Shader.SetGlobalFloat(LampCountId, 0f);
            Shader.SetGlobalFloat(MirrorOnId, 0f);
        }
    }
}
