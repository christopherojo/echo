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
    /// GPU-instancing budget guards across the optimized Wave 5 campaign scenes (Greenwood, WarFront, Fenlight).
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
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(180), $"Greenwood shadow casters exceeded budget (was 310 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(2_000_000), $"Greenwood shadow-pass tris exceeded budget (was 2,791,647): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(40), $"Greenwood unique materials exceeded budget: {stats.UniqueMaterials}");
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
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(175), $"WarFront shadow casters exceeded budget: {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(600_000), $"WarFront shadow-pass tris exceeded budget (was 811,493): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(25), $"WarFront GPU-instanced materials below budget: {stats.InstancedMaterials}");
        }

        [Test]
        public void Fenlight_MeetsShadowInstancingAndMaterialBudgets()
        {
            Scene scene = EditorSceneManager.OpenScene(FenlightSceneBuilder.ScenePath, OpenSceneMode.Single);
            ScenePerfOptimizer.ScenePerfStats stats = ScenePerfOptimizer.MeasureScene(scene);

            Assert.That(stats.DuplicateGroups, Is.Empty, "Fenlight should have zero identical duplicate materials.");
            Assert.That(stats.ShadowCasters, Is.LessThanOrEqualTo(95), $"Fenlight shadow casters exceeded budget (was 113 before opt): {stats.ShadowCasters}");
            Assert.That(stats.ShadowPassTriangles, Is.LessThanOrEqualTo(960_000), $"Fenlight shadow-pass tris exceeded budget (was 1,006,383): {stats.ShadowPassTriangles:N0}");
            Assert.That(stats.UniqueMaterials, Is.LessThanOrEqualTo(14), $"Fenlight unique materials exceeded budget (was 15): {stats.UniqueMaterials}");
            Assert.That(stats.InstancedMaterials, Is.GreaterThanOrEqualTo(10), $"Fenlight GPU-instanced materials below budget: {stats.InstancedMaterials}");
        }
    }
}
