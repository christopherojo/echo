using System;
using System.Linq;
using Echo.Editor;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echo.Tests.EditMode
{
    public class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_TitleAwakeningWarFrontArenaTraining()
        {
            string[] enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();

            Assert.That(enabled, Is.EqualTo(new[] { MenuSceneBuilder.ScenePath, AwakeningSceneBuilder.ScenePath, WarFrontSceneBuilder.ScenePath, ArenaSceneBuilder.ScenePath, TrainingSceneBuilder.ScenePath, TideLockSceneBuilder.ScenePath, HighmarchSceneBuilder.ScenePath, SaltPansSceneBuilder.ScenePath, BuriedPassSceneBuilder.ScenePath, AshforgeSceneBuilder.ScenePath, FenlightSceneBuilder.ScenePath, GreenwoodSceneBuilder.ScenePath, LostValleySceneBuilder.ScenePath, OldCapitalSceneBuilder.ScenePath }));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(WarFrontSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.WarFront));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TrainingSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Training));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TideLockSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.TideLock));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(GreenwoodSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Greenwood));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(LostValleySceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.LostValley));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(OldCapitalSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.OldCapital));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(MenuSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.MainMenu));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(AwakeningSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Awakening));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(ArenaSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Arena));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(LevelSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Level01));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(AwakeningSceneBuilder.ScenePath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaSceneBuilder.ScenePath), Is.Not.Null);
        }

        [Test]
        public void LevelSelector_OffersEveryBuildSceneOnce()
        {
            string[] built = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => System.IO.Path.GetFileNameWithoutExtension(scene.path))
                .Where(scene => scene != Echo.Menus.SceneNames.MainMenu).ToArray();
            string[] offered = Echo.Menus.LevelsPanel.Stages.Concat(Echo.Menus.LevelsPanel.Practice).Select(level => level.Scene).ToArray();
            Assert.That(offered, Is.EquivalentTo(built));
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        [TestCase(typeof(Echo.Awakening.AwakeningDirector))]
        [TestCase(typeof(Echo.Awakening.AwakeningGuide))]
        public void AwakeningScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"Awakening has no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void AwakeningScene_LayoutsAppearOnce_InMetres_TreeLeftArchAhead_OnlyPropsSolid()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Assert.That(roots.Count(root => root.name == AwakeningSceneBuilder.LayoutRootName), Is.EqualTo(1));
                Assert.That(roots.Count(root => root.name == AwakeningSceneBuilder.SceneryRootName), Is.EqualTo(1));
                GameObject layout = roots.Single(root => root.name == AwakeningSceneBuilder.LayoutRootName);
                GameObject scenery = roots.Single(root => root.name == AwakeningSceneBuilder.SceneryRootName);

                Renderer flagstone = layout.GetComponentsInChildren<Renderer>().First(renderer => renderer.name.StartsWith("AW_Flagstone1"));
                Assert.That(flagstone.bounds.size.x, Is.EqualTo(2f).Within(0.1f), "A flagstone spans 2 m.");
                Assert.That(flagstone.bounds.size.z, Is.EqualTo(2f).Within(0.1f));

                Bounds tree = AwakeningSceneBuilder.BoundsOf(layout, "AW_PearTree").Value;
                Bounds arch = AwakeningSceneBuilder.BoundsOf(layout, "AW_ArchLeft").Value;
                Assert.That(tree.center.x, Is.LessThan(-2f), "Tree on the left.");
                Assert.That(arch.center.z, Is.GreaterThan(6f), "Arch ahead.");
                // Solid props get collision; the walkable paving, petals and memories never do.
                Collider[] solid = layout.GetComponentsInChildren<Collider>(true).Concat(scenery.GetComponentsInChildren<Collider>(true)).ToArray();
                Assert.That(solid.Any(c => c.name.StartsWith("AW_Well")), Is.True, "The well is solid.");
                Assert.That(solid.Any(c => c.name.StartsWith("AX_Handcart")), Is.True, "The handcart is solid.");
                Assert.That(solid.Where(c => c.name.StartsWith("AW_Flagstone") || c.name.StartsWith("AW_Petals") || c.name.StartsWith("AW_HouseMemory")
                    || c.name.StartsWith("AX_Aqueduct") || c.name.StartsWith("AW_Marker")), Is.Empty, "Paving, petals, memories, the aqueduct and edge markers stay open.");

                foreach (Renderer memory in layout.GetComponentsInChildren<Renderer>().Where(renderer => renderer.name.StartsWith("AW_HouseMemory")))
                {
                    Assert.That(memory.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), "The memory house casts no shadow.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(AwakeningSceneBuilder.ScenePath)]
        [TestCase(WarFrontSceneBuilder.ScenePath)]
        public void Rails_NeverStandInAFloor(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                BoxCollider[] boxes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BoxCollider>()).ToArray();
                BoxCollider[] floors = boxes.Where(box => box.name == "Floor").ToArray();
                BoxCollider[] rails = boxes.Where(box => box.name == "Rail West" || box.name == "Rail East" || box.name == "Rail Shoulder").ToArray();
                Assert.That(floors.Length, Is.GreaterThan(1));
                Assert.That(rails.Length, Is.GreaterThan(3));
                var lips = new System.Collections.Generic.List<string>();
                foreach (BoxCollider rail in rails)
                {
                    foreach (BoxCollider floor in floors)
                    {
                        Rect a = Footprint(rail), b = Footprint(floor);
                        float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
                        float z = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                        if (x > 0.01f && z > 0.01f)
                        {
                            lips.Add($"{rail.name} {a} stands {x:0.00} x {z:0.00} m in the floor {b}");
                        }
                    }
                }

                Assert.That(lips, Is.Empty);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static Rect Footprint(BoxCollider box)
        {
            Vector3 centre = box.transform.TransformPoint(box.center);
            Vector3 size = box.transform.TransformVector(box.size);
            size = new Vector3(Mathf.Abs(size.x), 0f, Mathf.Abs(size.z));
            return new Rect(centre.x - size.x * 0.5f, centre.z - size.z * 0.5f, size.x, size.z);
        }

        [Test]
        public void AwakeningRails_AreTallerThanAJump_AndTheRoadFitsTwoPlayers()
        {
            var movement = AssetDatabase.LoadAssetAtPath<Echo.Player.MovementConfig>(ArenaSceneBuilder.MovementConfigPath);
            Assert.That(AwakeningSceneBuilder.RailHeight, Is.GreaterThan(movement.JumpHeight + 1.5f));
            Assert.That(AwakeningSceneBuilder.RoadSize.x, Is.GreaterThanOrEqualTo(4f), "The 4 m opening stays clear.");
        }

        [Test]
        public void AwakeningGuide_IsVisualOnly()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var guide = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<Echo.Awakening.AwakeningGuide>()).Single(found => found != null);
                Assert.That(guide.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(guide.GetComponentInChildren<Echo.Echoes.EchoGhost>(true), Is.Null, "Not the combat echo.");
                Assert.That(guide.Look.Model, Is.Not.Null);
                Assert.That(guide.Look.Controller, Is.Not.Null);
                Assert.That(guide.Look.Material, Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        [TestCase(typeof(Echo.Training.TrainingSpawner))]
        [TestCase(typeof(Echo.Combat.TrainingDummy))]
        [TestCase(typeof(Echo.Training.ShieldedDummy))]
        public void TrainingScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(TrainingSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"Training ground has no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.World.TideLock))]
        [TestCase(typeof(Echo.World.StrikeBell))]
        [TestCase(typeof(Echo.Echoes.EchoSpring))]
        public void TideLockScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(TideLockSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"The twin bells have no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void MainMenuScene_HasTitleMenuAndCamera()
        {
            Scene scene = EditorSceneManager.OpenScene(MenuSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Assert.That(roots.Any(root => root.GetComponentInChildren<Echo.Menus.TitleMenu>() != null), Is.True);
                Assert.That(roots.Any(root => root.GetComponentInChildren<Camera>() != null), Is.True);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.Arena.WaveArena))]
        [TestCase(typeof(Echo.UI.ArenaHud))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Level.Checkpoint))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        public void LevelScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(LevelSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(componentType, true))
                    .ToArray();
                Assert.That(components, Is.Not.Empty, $"Level has no {componentType.Name}.");
                foreach (Component component in components)
                {
                    AssertAllReferencesAssigned(component);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [TestCase(typeof(PlayerJoinManager))]
        [TestCase(typeof(OffscreenPlayerIndicators))]
        [TestCase(typeof(Echo.Combat.TrainingDummy))]
        [TestCase(typeof(Echo.CameraRig.SharedCameraRig))]
        [TestCase(typeof(Echo.Arena.WaveArena))]
        [TestCase(typeof(Echo.UI.ArenaHud))]
        [TestCase(typeof(Echo.UI.PlayerHealthBars))]
        [TestCase(typeof(Echo.Menus.PauseMenu))]
        public void ArenaScene_ComponentReferencesAreAllAssigned(Type componentType)
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Component component = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren(componentType))
                    .FirstOrDefault(found => found != null);
                Assert.That(component, Is.Not.Null, $"Arena has no {componentType.Name}.");
                AssertAllReferencesAssigned(component);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void PlayerPrefab_ReferencesAreAllAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Player.PlayerController>());
            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Combat.PlayerCombat>());
            AssertAllReferencesAssigned(prefab.GetComponent<Echo.Echoes.EchoCaster>());
        }

        [Test]
        public void PlayerPrefab_CharacterControllerKeepsTinyMoves()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);

            // A non-zero minimum drops the per-frame ground-stick move at high frame rates, so grounding flickers.
            Assert.That(prefab.GetComponent<CharacterController>().minMoveDistance, Is.EqualTo(0f));
        }

        [Test]
        public void EnemyPrefabs_HaveConfigVisualsAndHealthBar()
        {
            var lunger = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.LungerPrefabPath).GetComponent<Echo.Enemies.Enemy>();
            var spitter = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.SpitterPrefabPath).GetComponent<Echo.Enemies.Enemy>();

            Assert.That(lunger.Config, Is.InstanceOf<Echo.Enemies.MeleeEnemyConfig>());
            Assert.That(spitter.Config, Is.InstanceOf<Echo.Enemies.RangedEnemyConfig>());
            foreach (string field in new[] { "_config", "_visual", "_healthBarFill" })
            {
                Assert.That(new SerializedObject(lunger).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Lunger {field}");
            }

            foreach (string field in new[] { "_config", "_visual", "_healthBarFill", "_muzzle", "_aimLine", "_laserMaterial", "_debrisMaterial" })
            {
                Assert.That(new SerializedObject(spitter).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Spitter {field}");
            }

            var boss = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.BossPrefabPath).GetComponent<Echo.Enemies.Enemy>();
            Assert.That(boss.Config, Is.InstanceOf<Echo.Enemies.BossConfig>());
            foreach (string field in new[] { "_config", "_visual", "_healthBarFill", "_debrisMaterial" })
            {
                Assert.That(new SerializedObject(boss).FindProperty(field).objectReferenceValue, Is.Not.Null, $"Bulwark {field}");
            }
        }

        static void AssertAllReferencesAssigned(Component component)
        {
            SerializedProperty property = new SerializedObject(component).GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                {
                    Assert.That(property.objectReferenceValue, Is.Not.Null, $"{component.GetType().Name}.{property.name} is not assigned.");
                }
            }
        }

        [Test]
        public void RenderPipeline_IsUniversal()
        {
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.InstanceOf<UniversalRenderPipelineAsset>());
        }

        [Test]
        public void ActiveInputHandling_IsInputSystemOnly()
        {
            // Legacy UnityEngine.Input must stay disabled so gameplay cannot read global device state.
            // 0 = legacy, 1 = Input System, 2 = both.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Assert.That(settings.FindProperty("activeInputHandler").intValue, Is.EqualTo(1));
        }
    }
}
