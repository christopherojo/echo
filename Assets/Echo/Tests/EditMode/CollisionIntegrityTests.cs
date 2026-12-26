using System.Collections.Generic;
using System.Linq;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Regression gate verifying collision integrity across all 9 optimized campaign scenes and unit-testing
    /// <see cref="SceneCollisionSanitizer"/>. Guards against null-mesh MeshColliders, degenerate BoxColliders,
    /// leftover active colliders on hidden legacy ground meshes, missing solid hero-prop colliders, and blocked spawns.
    /// </summary>
    public class CollisionIntegrityTests
    {
        Scene _tempScene;

        [TearDown]
        public void TearDown()
        {
            if (_tempScene.IsValid() && _tempScene.isLoaded && SceneManager.sceneCount > 1)
            {
                EditorSceneManager.CloseScene(_tempScene, true);
            }
        }

        [Test]
        public void Sanitizer_DisablesOrphanHiddenFloorAndNullMesh_AndPreservesIntentionalRails()
        {
            _tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_tempScene);

            var legacyFloor = new GameObject("AW_Flagstone_Old");
            legacyFloor.AddComponent<MeshFilter>().sharedMesh = CreateBoxMesh();
            MeshRenderer legacyMr = legacyFloor.AddComponent<MeshRenderer>();
            legacyMr.enabled = false;
            BoxCollider legacyCol = legacyFloor.AddComponent<BoxCollider>();

            var rail = new GameObject("SL_Rail");
            rail.AddComponent<MeshFilter>().sharedMesh = CreateBoxMesh();
            MeshRenderer railMr = rail.AddComponent<MeshRenderer>();
            railMr.enabled = false;
            MeshCollider railCol = rail.AddComponent<MeshCollider>();
            railCol.sharedMesh = rail.GetComponent<MeshFilter>().sharedMesh;

            var edge = new GameObject("GD_Edge");
            edge.AddComponent<MeshFilter>().sharedMesh = CreateBoxMesh();
            edge.AddComponent<MeshRenderer>().enabled = false;
            MeshCollider edgeCol = edge.AddComponent<MeshCollider>();
            edgeCol.sharedMesh = edge.GetComponent<MeshFilter>().sharedMesh;

            var wall = new GameObject("BoundaryWall");
            wall.AddComponent<MeshFilter>().sharedMesh = CreateBoxMesh();
            wall.AddComponent<MeshRenderer>().enabled = false;
            BoxCollider wallCol = wall.AddComponent<BoxCollider>();

            var nullMeshObj = new GameObject("BrokenMeshCol");
            MeshCollider nullCol = nullMeshObj.AddComponent<MeshCollider>();

            var zeroBoxObj = new GameObject("ZeroBox");
            BoxCollider zeroBox = zeroBoxObj.AddComponent<BoxCollider>();
            zeroBox.size = new Vector3(1f, 0f, 1f);

            var propMissing = new GameObject("TL_Drum");
            propMissing.AddComponent<MeshFilter>().sharedMesh = CreateBoxMesh();
            propMissing.AddComponent<MeshRenderer>().enabled = true;

            SceneCollisionSanitizer.SanitizeStats stats = SceneCollisionSanitizer.Sanitize(_tempScene);

            Assert.That(legacyCol.enabled, Is.False, "Hidden legacy flat floor collider must be disabled.");
            Assert.That(nullCol.enabled, Is.False, "Null-mesh MeshCollider must be disabled.");
            Assert.That(zeroBox.enabled, Is.False, "Zero-volume BoxCollider must be disabled.");
            Assert.That(railCol.enabled, Is.True, "Intentional *Rail* collider must remain enabled.");
            Assert.That(edgeCol.enabled, Is.True, "Intentional *_Edge collider must remain enabled.");
            Assert.That(wallCol.enabled, Is.True, "Intentional Boundary/Wall collider must remain enabled.");
            Assert.That(propMissing.GetComponent<BoxCollider>(), Is.Not.Null, "Missing TL_Drum collider should be fitted.");
            Assert.That(stats.OrphanHiddenDisabled, Is.EqualTo(1));
            Assert.That(stats.DegenerateDisabled, Is.EqualTo(2));
            Assert.That(stats.PropsFitted, Is.EqualTo(1));
        }

        [TestCase("Awakening", AwakeningSceneBuilder.ScenePath)]
        [TestCase("WarFront", WarFrontSceneBuilder.ScenePath)]
        [TestCase("SaltPans", SaltPansSceneBuilder.ScenePath)]
        [TestCase("Highmarch", HighmarchSceneBuilder.ScenePath)]
        [TestCase("BuriedPass", BuriedPassSceneBuilder.ScenePath)]
        [TestCase("Ashforge", AshforgeSceneBuilder.ScenePath)]
        [TestCase("Fenlight", FenlightSceneBuilder.ScenePath)]
        [TestCase("Greenwood", GreenwoodSceneBuilder.ScenePath)]
        [TestCase("TideLock", TideLockSceneBuilder.ScenePath)]
        public void CampaignScene_PassesCoreCollisionIntegrityChecks(string sceneName, string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            CollisionAudit.SceneReport report = CollisionAudit.AuditScene(scene, sceneName, scenePath);

            Assert.That(report.DegenerateColliders, Is.Empty,
                $"{sceneName} has degenerate/null-mesh colliders:\n{string.Join("\n", report.DegenerateColliders)}");
            Assert.That(report.OrphanHiddenColliders, Is.Empty,
                $"{sceneName} has orphan active colliders on hidden legacy meshes:\n{string.Join("\n", report.OrphanHiddenColliders)}");
            Assert.That(report.OversizedCollidersHorizontal, Is.Empty,
                $"{sceneName} has severely oversized (>1m horizontal) colliders:\n{string.Join("\n", report.OversizedCollidersHorizontal)}");
            Assert.That(report.SpawnClear, Is.True,
                $"{sceneName} spawn capsule is blocked at {report.SpawnPosition}: {report.SpawnBlockerDetails}");
        }

        /// <summary>
        /// A mesh stops only who comes at a face's front. Every upright sheet of a stage's rail has to hold from each side that has
        /// ground beside it: tried on what physics made of the mesh, not on the model.
        /// </summary>
        [TestCase(AwakeningSceneBuilder.ScenePath)]
        [TestCase(WarFrontSceneBuilder.ScenePath)]
        [TestCase(SaltPansSceneBuilder.ScenePath)]
        [TestCase(HighmarchSceneBuilder.ScenePath)]
        [TestCase(BuriedPassSceneBuilder.ScenePath)]
        [TestCase(AshforgeSceneBuilder.ScenePath)]
        [TestCase(FenlightSceneBuilder.ScenePath)]
        [TestCase(GreenwoodSceneBuilder.ScenePath)]
        [TestCase(LostValleySceneBuilder.ScenePath)]
        [TestCase(OldCapitalSceneBuilder.ScenePath)]
        public void Rail_HoldsFromTheGroundBesideIt(string scenePath)
        {
            const float Near = 0.3f;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            MeshCollider[] rails = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshCollider>()).Where(IsRail).ToArray();
            Assert.That(rails, Is.Not.Empty, "No rail: nothing keeps anyone on the land.");

            var open = new List<string>();
            int sheets = 0;
            foreach (MeshCollider rail in rails)
            {
                Assert.That(rail.enabled && !rail.convex && rail.sharedMesh != null, Is.True, $"{rail.name} is solid.");
                Vector3[] points = System.Array.ConvertAll(rail.sharedMesh.vertices, rail.transform.TransformPoint);
                int[] faces = rail.sharedMesh.triangles;
                for (int i = 0; i < faces.Length; i += 3)
                {
                    Vector3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]];
                    Vector3 facing = Vector3.Cross(b - a, c - a).normalized;
                    if (facing == Vector3.zero || Mathf.Abs(facing.y) > 0.3f)
                    {
                        continue; // a bridge's floor
                    }

                    sheets++;
                    Vector3 middle = (a + b + c) / 3f;
                    foreach (Vector3 side in new[] { facing, -facing })
                    {
                        Vector3 from = middle + side * Near;
                        if (!rail.Raycast(new Ray(from, -side), out _, Near * 2f) && GroundUnder(from, rails))
                        {
                            open.Add($"{rail.name} at {middle:0.0}, coming from {from:0.0}");
                        }
                    }
                }
            }

            Assert.That(sheets, Is.GreaterThan(100), "Upright faces in the rail.");
            Assert.That(open, Is.Empty, $"{open.Count} places of {sheets} can be walked through:\n{string.Join("\n", open.Take(20))}");
        }

        /// <summary>The unseen border of a stage's land; Greenwood's is called its edge.</summary>
        static bool IsRail(MeshCollider solid)
        {
            for (Transform at = solid.transform; at != null; at = at.parent)
            {
                if (at.name.EndsWith("_Rail") || at.name.EndsWith("_Edge"))
                {
                    return true;
                }
            }

            return false;
        }

        static bool GroundUnder(Vector3 at, MeshCollider[] rails) => Physics.RaycastAll(at + Vector3.up * 0.5f, Vector3.down, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(hit => hit.normal.y > 0.7f && !rails.Contains(hit.collider));

        [Test]
        public void RebuiltScenes_HaveAccurateHeroPropAndMechanismColliders()
        {
            // WarFront: SM_Houses, SM_Winch, TL_Drum, TL_Curb, static north TL_LiftGate, carts, stalls
            {
                Scene wf = EditorSceneManager.OpenScene(WarFrontSceneBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                AssertHasActiveColliderByName(wf, "SM_Houses");
                AssertHasActiveColliderByName(wf, "SM_Winch");
                AssertHasActiveColliderByName(wf, "TL_Drum");
                AssertHasActiveColliderByName(wf, "TL_Curb");
                AssertHasActiveColliderByName(wf, "SM_Cart");
                AssertHasActiveColliderByName(wf, "Fish Stall");
                AssertHasActiveColliderByName(wf, "Salt Stall");
                Assert.That(
                    CollisionAudit.AuditScene(wf, "WarFront", WarFrontSceneBuilder.ScenePath).MissingObstacleCollidersPlayable,
                    Is.Empty,
                    "WarFront should have zero missing playable solid obstacle colliders.");
            }

            // Highmarch: winch levers tightly aligned + carrier goods solid
            {
                Scene hm = EditorSceneManager.OpenScene(HighmarchSceneBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                Collider[] levers = hm.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<BoxCollider>(false))
                    .Where(c => c.name == "Lever")
                    .Cast<Collider>()
                    .ToArray();
                Assert.That(levers.Length, Is.EqualTo(2));
                foreach (Collider lever in levers)
                {
                    Bounds vis = CombinedVisualBounds(lever.gameObject);
                    Assert.That(Vector2.Distance(XZ(lever.bounds.center), XZ(vis.center)), Is.LessThan(0.25f),
                        "Highmarch winch lever collider must align horizontally with its lever arm.");
                    Assert.That(lever.bounds.size.x, Is.LessThan(1.0f), "Highmarch winch lever collider must not create wide side walls.");
                }

                AssertHasActiveColliderByName(hm, "SM_Cart");
                AssertHasActiveColliderByName(hm, "SM_Barrels");
            }

            // BuriedPass: Wagon, Snow Block, Low Walls, Arch Bars
            {
                Scene bp = EditorSceneManager.OpenScene(BuriedPassSceneBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                Collider wagon = FindActiveCollider(bp, "Wagon");
                Assert.That(wagon, Is.Not.Null);
                Assert.That(Vector2.Distance(XZ(wagon.bounds.center), XZ(CombinedVisualBounds(wagon.gameObject).center)), Is.LessThan(0.25f));

                Collider snowBlock = FindActiveCollider(bp, "Snow Block");
                Assert.That(snowBlock, Is.Not.Null);
                Bounds sbVis = CombinedVisualBounds(snowBlock.gameObject);
                Assert.That(snowBlock.bounds.size.z, Is.GreaterThanOrEqualTo(sbVis.size.z - 1.1f));

                Collider archBars = FindActiveCollider(bp, "Arch Bars");
                Assert.That(archBars, Is.Not.Null);
                Bounds abVis = CombinedVisualBounds(archBars.gameObject);
                Assert.That(Mathf.Abs(archBars.bounds.center.y - abVis.center.y), Is.LessThan(0.3f),
                    "Arch Bars collider must align vertically with the visible bars instead of extending underground.");
            }

            // Ashforge: all 8 hand valves tightly fitted to AF_Valve/AF_Wheel
            {
                Scene af = EditorSceneManager.OpenScene(AshforgeSceneBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                string[] valveNames = { "Quay Main", "Counterweight", "Valve 0", "Valve 1", "Valve 2", "Valve 3", "Valve 4", "Valve 5" };
                foreach (string vName in valveNames)
                {
                    Collider valve = FindActiveCollider(af, vName);
                    Assert.That(valve, Is.Not.Null, $"Missing collider on Ashforge valve '{vName}'.");
                    Bounds vis = CombinedVisualBounds(valve.gameObject);
                    Assert.That(Vector2.Distance(XZ(valve.bounds.center), XZ(vis.center)), Is.LessThan(0.2f),
                        $"Ashforge valve '{vName}' collider center misaligned with visual pipe/wheel.");
                    Assert.That(vis.max.z - valve.bounds.max.z, Is.LessThan(0.25f),
                        $"Ashforge valve '{vName}' collider must cover the protruding pipe.");
                }
            }

            // TideLock: TL_Curb solid, Echo Spring solid, bells remain triggers
            {
                Scene tl = EditorSceneManager.OpenScene(TideLockSceneBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                AssertHasActiveColliderByName(tl, "TL_Curb");
                AssertHasActiveColliderByName(tl, "Spring");
                Assert.That(FindActiveCollider(tl, "Bell West", includeTriggers: true)?.isTrigger, Is.True);
                Assert.That(FindActiveCollider(tl, "Bell East", includeTriggers: true)?.isTrigger, Is.True);
            }
        }

        static void AssertHasActiveColliderByName(Scene scene, string name)
        {
            Assert.That(FindActiveCollider(scene, name), Is.Not.Null, $"Expected active non-trigger collider on '{name}' in {scene.name}.");
        }

        static Collider FindActiveCollider(Scene scene, string name, bool includeTriggers = false)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Collider c in root.GetComponentsInChildren<Collider>(false))
                {
                    if (c.enabled && (includeTriggers || !c.isTrigger) && c.name.StartsWith(name))
                    {
                        return c;
                    }
                }
            }

            return null;
        }

        static Bounds CombinedVisualBounds(GameObject go)
        {
            MeshRenderer[] renderers = go.GetComponentsInChildren<MeshRenderer>(false);
            Assert.That(renderers, Is.Not.Empty, $"Expected visible MeshRenderer(s) under {go.name}.");
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }

            return b;
        }

        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        static Mesh CreateBoxMesh()
        {
            var mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 1f, -0.5f), new Vector3(0.5f, 1f, -0.5f),
                    new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f),
                    new Vector3(-0.5f, 1f, 0.5f), new Vector3(0.5f, 1f, 0.5f),
                },
                triangles = new[] { 0, 2, 1, 2, 3, 1, 4, 5, 6, 5, 7, 6 },
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
