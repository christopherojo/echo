using System.Collections.Generic;
using System.Linq;
using Echo.Editor;
using Echo.Level;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Unit tests for <see cref="ScenePerfOptimizer"/> and automated shadow-caster, material-deduplication, and
    /// GPU-instancing budget guards across all 9 optimized campaign scenes (Greenwood, WarFront, Fenlight,
    /// Awakening, Ashforge, SaltPans, Highmarch, BuriedPass, TideLock).
    /// </summary>
    public class PerformanceBudgetTests
    {
        readonly List<Object> _cleanup = new List<Object>();
        Scene _tempScene;

        [SetUp]
        public void SetUp()
        {
            _cleanup.Clear();
            _tempScene = default;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                {
                    Object.DestroyImmediate(_cleanup[i]);
                }
            }

            _cleanup.Clear();
            if (_tempScene.IsValid() && _tempScene.isLoaded && SceneManager.sceneCount > 1)
            {
                EditorSceneManager.CloseScene(_tempScene, true);
            }
        }

        GameObject TrackGo(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            else
            {
                _cleanup.Add(go);
            }

            return go;
        }

        Material TrackMat(Color albedo, bool outlinePass = false)
        {
            Shader shader = Shader.Find("Echo/Toon");
            Assert.That(shader, Is.Not.Null, "Echo/Toon shader is required for performance budget tests.");
            var mat = new Material(shader);
            mat.SetColor("_Albedo", albedo);
            mat.SetShaderPassEnabled("SRPDefaultUnlit", outlinePass);
            _cleanup.Add(mat);
            return mat;
        }

        static MeshRenderer AddQuad(GameObject go, ShadowCastingMode shadowMode = ShadowCastingMode.On, Material mat = null)
        {
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.one },
                triangles = new[] { 0, 2, 1, 2, 3, 1 },
            };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = shadowMode;
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
            }

            return renderer;
        }

        [Test]
        public void DisableBackdropShadows_TurnsOffMatchingAncestors_AndPreservesShadowsOnly()
        {
            GameObject root = TrackGo("Root");
            GameObject farCedars = TrackGo("Far Cedars", root.transform);
            MeshRenderer farTrunk = AddQuad(TrackGo("GD_Trunk", farCedars.transform), ShadowCastingMode.On);
            var col = farTrunk.gameObject.AddComponent<BoxCollider>();
            MeshRenderer dapple = AddQuad(TrackGo("GD_Dapple", root.transform), ShadowCastingMode.ShadowsOnly);
            MeshRenderer nearTree = AddQuad(TrackGo("Cedars_Near", root.transform), ShadowCastingMode.On);

            int changed = ScenePerfOptimizer.DisableBackdropShadows(root.transform, new[] { "Far Cedars", "Dapple" });

            Assert.That(changed, Is.EqualTo(1));
            Assert.That(farTrunk.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(dapple.shadowCastingMode, Is.EqualTo(ShadowCastingMode.ShadowsOnly), "Canopy dapples must stay ShadowsOnly.");
            Assert.That(nearTree.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On));
            Assert.That(col.enabled, Is.True, "Colliders must never be modified.");
        }

        [Test]
        public void DeduplicateIdenticalMaterials_MergesDuplicates_PreservesDistinctAndPropertyBlocks()
        {
            GameObject root = TrackGo("Root");
            Material matA1 = TrackMat(new Color(0.5f, 0.7f, 0.3f), outlinePass: true);
            matA1.name = "A_Canonical";
            Material matA2 = TrackMat(new Color(0.5f, 0.7f, 0.3f), outlinePass: true);
            matA2.name = "B_Duplicate";
            Material matDistinctColor = TrackMat(new Color(0.8f, 0.2f, 0.2f), outlinePass: true);
            Material matDistinctPass = TrackMat(new Color(0.5f, 0.7f, 0.3f), outlinePass: false);

            MeshRenderer r1 = AddQuad(TrackGo("R1", root.transform), ShadowCastingMode.On, matA1);
            MeshRenderer r2 = AddQuad(TrackGo("R2", root.transform), ShadowCastingMode.On, matA2);
            MeshRenderer r3 = AddQuad(TrackGo("R3", root.transform), ShadowCastingMode.On, matDistinctColor);
            MeshRenderer r4 = AddQuad(TrackGo("R4", root.transform), ShadowCastingMode.On, matDistinctPass);

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_FlashColor", Color.cyan);
            r2.SetPropertyBlock(mpb);

            int replaced = ScenePerfOptimizer.DeduplicateIdenticalMaterials(root.transform);

            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(r1.sharedMaterial, Is.SameAs(r2.sharedMaterial));
            Assert.That(r3.sharedMaterial, Is.SameAs(matDistinctColor));
            Assert.That(r4.sharedMaterial, Is.SameAs(matDistinctPass));

            var readBack = new MaterialPropertyBlock();
            r2.GetPropertyBlock(readBack);
            Assert.That(readBack.GetColor("_FlashColor"), Is.EqualTo(Color.cyan), "Per-renderer MaterialPropertyBlock must remain intact.");
        }

        [Test]
        public void MarkStaticBatchingSafe_FlagsStaticScenery_AndSkipsDynamicRootsAndComponents()
        {
            GameObject root = TrackGo("Root");
            MeshRenderer staticStone = AddQuad(TrackGo("Stone", root.transform));
            GameObject occluderRoot = TrackGo("OccluderRoot", root.transform);
            MeshRenderer fadingRoof = AddQuad(TrackGo("Roof", occluderRoot.transform));
            GameObject exitHost = TrackGo("ExitHost", root.transform);
            exitHost.AddComponent<StageExit>();
            MeshRenderer exitMesh = AddQuad(TrackGo("ExitVisual", exitHost.transform));
            GameObject rbHost = TrackGo("MovingHost", root.transform);
            rbHost.AddComponent<Rigidbody>().isKinematic = true;
            MeshRenderer movingMesh = AddQuad(TrackGo("MovingVisual", rbHost.transform));

            int marked = ScenePerfOptimizer.MarkStaticBatchingSafe(root.transform, new HashSet<Transform> { occluderRoot.transform });

            Assert.That(marked, Is.EqualTo(1));
            Assert.That((GameObjectUtility.GetStaticEditorFlags(staticStone.gameObject) & StaticEditorFlags.BatchingStatic) != 0, Is.True);
            Assert.That((GameObjectUtility.GetStaticEditorFlags(fadingRoof.gameObject) & StaticEditorFlags.BatchingStatic) != 0, Is.False);
            Assert.That((GameObjectUtility.GetStaticEditorFlags(exitMesh.gameObject) & StaticEditorFlags.BatchingStatic) != 0, Is.False);
            Assert.That((GameObjectUtility.GetStaticEditorFlags(movingMesh.gameObject) & StaticEditorFlags.BatchingStatic) != 0, Is.False);
        }

        [Test]
        public void Greenwood_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(GreenwoodSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Greenwood should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(207), $"Greenwood shadow casters, the friend and what he works at among them, exceeded budget (198, 26 of them crates and barrels that were part of the land): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(2_000_000), $"Greenwood shadow-pass tris exceeded budget (was 2,791,647): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(49), $"Greenwood unique materials, the friend among them, exceeded budget (41, and the woodcutter's sign: wood, log, iron, brass): {stats.UniqueMaterials}: {string.Join(", ", stats.MaterialNames)}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(15), $"Greenwood GPU-instanced materials below budget: {stats.InstancedMaterials}");

            GameObject farCedars = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Far Cedars");
            Assert.That(farCedars, Is.Not.Null);
            int farCasters = farCedars.GetComponentsInChildren<Renderer>(false).Count(r => r.enabled && r.shadowCastingMode != ShadowCastingMode.Off);
            Assert.That(farCasters, Is.EqualTo(0), "All Far Cedars renderers must have shadow casting disabled.");

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Land");
            Assert.That(land, Is.Not.Null);
            foreach (string dappleName in new[] { "GD_Dapple", "GU_Dapple" })
            {
                Transform dapple = land.transform.Find(dappleName);
                Assert.That(dapple, Is.Not.Null, $"Expected canopy dapple blocker {dappleName}.");
                foreach (Renderer r in dapple.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.ShadowsOnly), $"{dappleName} must remain ShadowsOnly.");
                }
            }
        }

        [Test]
        public void WarFront_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(WarFrontSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "WarFront should have zero identical duplicate materials.");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(48), $"WarFront unique materials exceeded budget (was 70 before opt): {stats.UniqueMaterials}");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(182), $"WarFront shadow casters, the friend and what he works at among them, exceeded budget: {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(600_000), $"WarFront shadow-pass tris exceeded budget (was 811,493): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(25), $"WarFront GPU-instanced materials below budget: {stats.InstancedMaterials}");
        }

        [Test]
        public void Fenlight_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(FenlightSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Fenlight should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(121), $"Fenlight shadow casters, the friend and what he works at among them, exceeded budget (106, 16 of them crates and baskets that were part of the land): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(1_000_000), $"Fenlight shadow-pass tris, the friend among them, exceeded budget (was 1,006,383): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(21), $"Fenlight unique materials, the friend and the ring of light among them, exceeded budget (was 15): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(10), $"Fenlight GPU-instanced materials below budget: {stats.InstancedMaterials}");
        }

        [Test]
        public void Awakening_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Awakening should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(320), $"Awakening shadow casters exceeded budget (was 464 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(1_120_000), $"Awakening shadow-pass tris exceeded budget (was 1,310,830 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(60), $"Awakening unique materials exceeded budget (58, the dream figures' one and the lessons' light): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(6), $"Awakening GPU-instanced materials below budget (the land has eight): {stats.InstancedMaterials}");
            Assert.That(stats.StaticBatchedRenderers, Is.GreaterThanOrEqualTo(25), $"Awakening static-batched renderers below budget (was 8 before opt): {stats.StaticBatchedRenderers}");

            string[] excludedPrefixes = { "MC_Plants", "WK_Land", "WK_Cliff", "WK_Far", "WK_Sky", "WK_Cloud", "WK_Glow", "WK_Water", "WK_Falls", "WK_Verge", "WK_Hedge" };
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || !(r is MeshRenderer))
                    {
                        continue;
                    }

                    foreach (string prefix in excludedPrefixes)
                    {
                        if (r.name.StartsWith(prefix))
                        {
                            Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), $"Excluded backdrop/ground renderer {r.name} must not cast shadows.");
                        }
                    }
                }
            }

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == AwakeningSceneBuilder.LandName);
            Assert.That(land, Is.Not.Null);
            foreach (string module in new[] { "WK_Stone", "WK_Plants" })
            {
                Assert.That(land.GetComponentsInChildren<Renderer>(false).Any(r => r.name.StartsWith(module) && r.shadowCastingMode != ShadowCastingMode.Off), Is.True,
                    $"The walls and the trees along the way throw shadows ({module}).");
            }
        }

        [Test]
        public void Ashforge_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(AshforgeSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Ashforge should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(90), $"Ashforge shadow casters, the friend and what he works at among them, exceeded budget (80, 21 of them crates and barrels that were part of the land): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(940_000), $"Ashforge shadow-pass tris exceeded budget (was 1,183,575 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(17), $"Ashforge unique materials, the friend among them, exceeded budget (was 13 before opt): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(10), $"Ashforge GPU-instanced materials below budget (was 1 before opt): {stats.InstancedMaterials}");

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Ashforge Land");
            Assert.That(land, Is.Not.Null);
            string[] excludedPrefixes = { "AF_Cliff", "AF_Land", "AF_Plants", "AF_Far", "AF_Sky", "AF_Cloud", "AF_BannerCrests" };
            foreach (Renderer r in land.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !(r is MeshRenderer))
                {
                    continue;
                }

                foreach (string prefix in excludedPrefixes)
                {
                    if (r.name.StartsWith(prefix))
                    {
                        Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), $"Ashforge backdrop/ground tile {r.name} must not cast shadows.");
                    }
                }
            }

            Assert.That(land.GetComponentsInChildren<Renderer>(false).Any(r => r.name.StartsWith("AF_Stone_") && r.shadowCastingMode != ShadowCastingMode.Off),
                Is.True, "Playable Ashforge stone walls must keep shadow casting enabled.");

            GameObject works = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Works");
            Assert.That(works, Is.Not.Null);
            foreach (MeshRenderer r in works.GetComponentsInChildren<MeshRenderer>(true))
            {
                Assert.That((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0,
                    Is.True, $"Dynamic Ashforge mechanism {r.name} must never be marked BatchingStatic.");
            }
        }

        [Test]
        public void SaltPans_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(SaltPansSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "SaltPans should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(31), $"SaltPans shadow casters, the friend and what he works at among them, exceeded budget (was 26 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(540_000), $"SaltPans shadow-pass tris, the friend among them, exceeded budget (was 800,038 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(20), $"SaltPans unique materials, the friend among them, exceeded budget (14, and the mist at the pool): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(10), $"SaltPans GPU-instanced materials below budget (was 1 before opt): {stats.InstancedMaterials}");
            Assert.That(stats.StaticBatchedRenderers, Is.GreaterThanOrEqualTo(10), $"SaltPans static-batched renderers below budget: {stats.StaticBatchedRenderers}");

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Salt Pans Land");
            Assert.That(land, Is.Not.Null);
            string[] excludedPrefixes =
            {
                "SP_Land", "SP_Salt", "SP_Plants", "SP_Light", "SP_Glow",
                "SP_Water", "SP_Far", "SP_Sky", "SP_Cloud", "SP_GateGlow", "SP_Polish_Foam",
            };
            AssertExcludedShadowsOff(land, excludedPrefixes, "SaltPans");
            AssertAnyShadowCaster(land, "SP_Stone", "Playable SaltPans stone walls must keep shadow casting enabled.");
            AssertAnyShadowCaster(land, "SP_Polish_Stone", "SaltPans polish stone must keep shadow casting enabled.");
            AssertAnyShadowCaster(land, "SP_GateHouse", "SaltPans gatehouse must keep shadow casting enabled.");

            foreach (string hiddenName in new[] { "SP_GateHouse", "SP_GateGlow" })
            {
                Transform hidden = land.transform.Find(hiddenName);
                Assert.That(hidden, Is.Not.Null, $"Expected InteriorReveal target {hiddenName}.");
                foreach (MeshRenderer r in hidden.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.That((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0,
                        Is.True, $"InteriorReveal target {r.name} must never be marked BatchingStatic.");
                }
            }
        }

        [Test]
        public void Highmarch_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(HighmarchSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Highmarch should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(46), $"Highmarch shadow casters, the friend and what he works at among them, exceeded budget (was 42 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(500_000), $"Highmarch shadow-pass tris, the friend among them, exceeded budget (was 769,510 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(14), $"Highmarch unique materials, the friend among them, exceeded budget (9, and the dark in the cave's mouths): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(8), $"Highmarch GPU-instanced materials below budget (was 1 before opt): {stats.InstancedMaterials}");
            Assert.That(stats.StaticBatchedRenderers, Is.GreaterThanOrEqualTo(11), $"Highmarch static-batched renderers below budget: {stats.StaticBatchedRenderers}");

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Highmarch Land");
            Assert.That(land, Is.Not.Null);
            string[] excludedPrefixes =
            {
                "HM_Land", "HM_Cliff", "HM_CaveTop", "HM_GateCloth", "HM_Plants",
                "HM_Light", "HM_Far", "HM_Sky", "HM_Cloud", "HM_Cable", "HM_Glow", "HM_Day", "HM_GateLight",
            };
            AssertExcludedShadowsOff(land, excludedPrefixes, "Highmarch");
            AssertAnyShadowCaster(land, "HM_Stone", "Playable Highmarch stone must keep shadow casting enabled.");
            AssertAnyShadowCaster(land, "HM_GateHouse", "Highmarch gatehouse must keep shadow casting enabled.");

            foreach (string toggledName in new[]
            {
                "HM_CaveTop", "HM_Sky", "HM_Cloud", "HM_Far", "HM_Plants", "HM_Cable", "HM_Glow", "HM_Day",
                "HM_GateHouse", "HM_GateCloth", "HM_GateLight", "HM_Polish_Gate",
            })
            {
                Transform toggled = land.transform.Find(toggledName);
                Assert.That(toggled, Is.Not.Null, $"Expected dynamic CavePassage/InteriorReveal target {toggledName}.");
                foreach (MeshRenderer r in toggled.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.That((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0,
                        Is.True, $"Toggled Highmarch module {r.name} must never be marked BatchingStatic.");
                }
            }
        }

        [Test]
        public void BuriedPass_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(BuriedPassSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "BuriedPass should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(47), $"BuriedPass shadow casters, the friend and what he works at among them, exceeded budget (37: nine crates that were part of the land, the court's arch, which stands by itself so that it can fade, and the four lumps of snow at the bend): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(440_000), $"BuriedPass shadow-pass tris, the friend among them, exceeded budget (was 597,120 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(15), $"BuriedPass unique materials, the friend among them, exceeded budget (was 11 before opt): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(8), $"BuriedPass GPU-instanced materials below budget (was 1 before opt): {stats.InstancedMaterials}");
            Assert.That(stats.StaticBatchedRenderers, Is.GreaterThanOrEqualTo(10), $"BuriedPass static-batched renderers below budget: {stats.StaticBatchedRenderers}");

            GameObject land = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Buried Pass Land");
            Assert.That(land, Is.Not.Null);
            string[] excludedPrefixes =
            {
                "BP_Land", "BP_Cliff", "BP_Plants", "BP_Light", "BP_Far",
                "BP_Sky", "BP_Cloud", "BP_Glow", "BP_BannerCleanCloth",
            };
            AssertExcludedShadowsOff(land, excludedPrefixes, "BuriedPass");
            AssertAnyShadowCaster(land, "BP_Stone", "Playable BuriedPass stone walls must keep shadow casting enabled.");
            AssertAnyShadowCaster(land, "BP_KeepFoundation", "BuriedPass keep foundation must keep shadow casting enabled.");

            foreach (string dynamicRootName in new[] { "Gale Road", "Clockhorn Court" })
            {
                GameObject dynamicRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == dynamicRootName);
                Assert.That(dynamicRoot, Is.Not.Null, $"Expected dynamic root {dynamicRootName}.");
                foreach (MeshRenderer r in dynamicRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.That((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0,
                        Is.True, $"Dynamic BuriedPass renderer {r.name} under {dynamicRootName} must never be marked BatchingStatic.");
                }
            }
        }

        [Test]
        public void TideLock_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(TideLockSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "TideLock should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(29), $"TideLock shadow casters exceeded budget (was 30 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(60_000), $"TideLock shadow-pass tris exceeded budget (was 64,483 before opt): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(20), $"TideLock unique materials exceeded budget: {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(18), $"TideLock GPU-instanced materials below budget (was 2 before opt): {stats.InstancedMaterials}");
            Assert.That(stats.StaticBatchedRenderers, Is.GreaterThanOrEqualTo(4), $"TideLock static-batched cove renderers below budget: {stats.StaticBatchedRenderers}");

            GameObject cove = scene.GetRootGameObjects().FirstOrDefault(go => go.name == TideLockSceneBuilder.CoveRootName);
            Assert.That(cove, Is.Not.Null);
            AssertExcludedShadowsOff(cove, new[] { "TL_Terrain", "TL_SculptedPlants", "TL_SeaSurface", "TL_SeaFoam" }, "TideLock");
            AssertAnyShadowCaster(cove, "TL_Structures", "TideLock harbour structures must keep shadow casting enabled.");

            foreach (string fadedRootName in new[] { "Tide Lock", "Tide Lock Pieces" })
            {
                GameObject fadedRoot = scene.GetRootGameObjects().FirstOrDefault(go => go.name == fadedRootName);
                Assert.That(fadedRoot, Is.Not.Null, $"Expected CameraOccluderFade root {fadedRootName}.");
                foreach (MeshRenderer r in fadedRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.That((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0,
                        Is.True, $"CameraOccluderFade renderer {r.name} under {fadedRootName} must never be marked BatchingStatic.");
                }
            }
        }

        static void AssertExcludedShadowsOff(GameObject root, string[] excludedPrefixes, string stage)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !(r is MeshRenderer))
                {
                    continue;
                }

                foreach (string prefix in excludedPrefixes)
                {
                    if (r.name.StartsWith(prefix))
                    {
                        Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off),
                            $"{stage} backdrop/ground renderer {r.name} must not cast shadows.");
                    }
                }
            }
        }

        static void AssertAnyShadowCaster(GameObject root, string prefix, string message)
        {
            Assert.That(
                root.GetComponentsInChildren<Renderer>(false).Any(r => r.name.StartsWith(prefix) && r.shadowCastingMode != ShadowCastingMode.Off),
                Is.True,
                message);
        }
    }
}
