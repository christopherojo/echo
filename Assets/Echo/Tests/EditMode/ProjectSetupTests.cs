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

            Assert.That(enabled, Is.EqualTo(new[] { MenuSceneBuilder.ScenePath, AwakeningSceneBuilder.ScenePath, WarFrontSceneBuilder.ScenePath, ArenaSceneBuilder.ScenePath, TrainingSceneBuilder.ScenePath, TideLockSceneBuilder.ScenePath, HighmarchSceneBuilder.ScenePath, SaltPansSceneBuilder.ScenePath, BuriedPassSceneBuilder.ScenePath, AshforgeSceneBuilder.ScenePath, FenlightSceneBuilder.ScenePath, GreenwoodSceneBuilder.ScenePath, LostValleySceneBuilder.ScenePath, OldCapitalSceneBuilder.ScenePath, LastSpanSceneBuilder.ScenePath, MusterGroundSceneBuilder.ScenePath, FenFerrySceneBuilder.ScenePath, TangledMileSceneBuilder.ScenePath, CombatArenaSceneBuilder.ScenePath, TrainingGroundSceneBuilder.ScenePath }));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(WarFrontSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.WarFront));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TrainingSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Training));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TideLockSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.TideLock));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(GreenwoodSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.Greenwood));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(LostValleySceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.LostValley));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(LastSpanSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.LastSpan));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(MusterGroundSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.MusterGround));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(FenFerrySceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.FenFerry));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TangledMileSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.TangledMile));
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
            string[] built = EditorBuildSettings.scenes.Where(scene => scene.enabled && !BuildScript.TestRooms.Contains(scene.path)).Select(scene => System.IO.Path.GetFileNameWithoutExtension(scene.path))
                .Where(scene => scene != Echo.Menus.SceneNames.MainMenu).ToArray();
            string[] offered = Echo.Menus.LevelsPanel.Stages.Concat(Echo.Menus.LevelsPanel.Practice).Select(level => level.Scene).ToArray();
            Assert.That(offered, Is.EquivalentTo(built));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(CombatArenaSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.CombatArena));
            Assert.That(System.IO.Path.GetFileNameWithoutExtension(TrainingGroundSceneBuilder.ScenePath), Is.EqualTo(Echo.Menus.SceneNames.TrainingGround));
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
        public void AwakeningScene_LandAppearsOnce_TheRightWayRound_AndHoldsWhoWalksOnIt()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Transform land = roots.Single(root => root.name == AwakeningSceneBuilder.LandName).transform;
                Assert.That(roots.Count(root => root.name == AwakeningSceneBuilder.HousesName), Is.EqualTo(1));
                Assert.That(roots.Any(root => root.name == "Awakening Layout" || root.name == "Duel Street" || root.name == "Forgotten Village"), Is.False, "The old land is gone.");

                Transform rail = land.Find("WK_Rail");
                Assert.That(rail.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled), Is.False, "Nobody sees the rail...");
                Assert.That(rail.GetComponentsInChildren<MeshCollider>().All(solid => solid.enabled && solid.sharedMesh != null), Is.True, "...but it holds.");

                Physics.SyncTransforms();
                // The garden, the road's rise, the brook in the west, the belvedere in the east, the coast's pass.
                foreach (Vector3 at in new[] { Vector3.zero, new Vector3(4.2f, 1.14f, 18.2f), new Vector3(-12.6f, -3.9f, 113.6f), new Vector3(18f, 1.7f, 71.8f), new Vector3(28f, 6.4f, 254f) })
                {
                    float highest = Physics.RaycastAll(at + Vector3.up * 30f, Vector3.down, 60f).Where(hit => hit.collider is MeshCollider && hit.collider.transform.IsChildOf(land) && hit.normal.y > 0.5f)
                        .Select(hit => hit.point.y).DefaultIfEmpty(float.MinValue).Max();
                    Assert.That(highest, Is.EqualTo(at.y).Within(0.15f), $"The ground at {at}.");
                }

                // The rail holds from either side: at the lookout over the brook, and on the bridge's west side.
                foreach ((Vector3 on, Vector3 over) in new[] { (new Vector3(10.6f, 1f, 105.4f), new Vector3(17f, 1f, 105.4f)), (new Vector3(5f, 1f, 104.4f), new Vector3(-1f, 1f, 104.4f)) })
                {
                    foreach ((Vector3 from, Vector3 to) in new[] { (on, over), (over, on) })
                    {
                        Assert.That(Physics.RaycastAll(from, to - from, Vector3.Distance(from, to)).Any(hit => hit.collider.transform.IsChildOf(rail)), Is.True, $"The rail between {from} and {to}.");
                    }
                }

                Collider trunk = roots.Single(root => root.name == AwakeningSceneBuilder.CollisionRootName).GetComponentInChildren<CapsuleCollider>();
                Assert.That(trunk.transform.position.x, Is.LessThan(-2f), "The great pear stands on the left, and is solid.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        /// <summary>A model whose material isn't found by its name is drawn in the importer's plain white, without its paint.</summary>
        [TestCase(AwakeningSceneBuilder.ScenePath)]
        [TestCase(WarFrontSceneBuilder.ScenePath)]
        [TestCase(SaltPansSceneBuilder.ScenePath)]
        [TestCase(GreenwoodSceneBuilder.ScenePath)]
        [TestCase(HighmarchSceneBuilder.ScenePath)]
        [TestCase(BuriedPassSceneBuilder.ScenePath)]
        [TestCase(TangledMileSceneBuilder.ScenePath)]
        [TestCase(AshforgeSceneBuilder.ScenePath)]
        [TestCase(FenlightSceneBuilder.ScenePath)]
        [TestCase(LostValleySceneBuilder.ScenePath)]
        [TestCase(OldCapitalSceneBuilder.ScenePath)]
        public void EverythingIsPainted(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                string[] plain = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                    .Where(one => one.sharedMaterials.Any(material => material != null && AssetDatabase.GetAssetPath(material).EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)))
                    .Select(one => one.name).Distinct().ToArray();
                Assert.That(plain, Is.Empty, string.Join(", ", plain));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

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
        public void Rails_AreTallerThanAJump()
        {
            var movement = AssetDatabase.LoadAssetAtPath<Echo.Player.MovementConfig>(ArenaSceneBuilder.MovementConfigPath);
            Assert.That(AwakeningSceneBuilder.RailHeight, Is.GreaterThan(movement.JumpHeight + 1.5f));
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
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script" && !property.tooltip.StartsWith("Optional"))
                {
                    Assert.That(property.objectReferenceValue, Is.Not.Null, $"{component.GetType().Name}.{property.name} is not assigned.");
                }
            }
        }

        /// <summary>A builder once gave the sun's colour to a lamp, and the stage kept Unity's plain white sun.</summary>
        [Test]
        public void EveryStage_HasOneSun_InItsOwnColour([Values("Awakening", "WarFront", "SaltPans", "Greenwood", "Highmarch", "MusterGround", "BuriedPass", "TangledMile", "Ashforge", "LastSpan", "Fenlight", "FenFerry", "LostValley", "OldCapital")] string stage)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Echo/Scenes/{stage}.unity", OpenSceneMode.Additive);
            try
            {
                Light[] suns = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true)).Where(light => light.type == LightType.Directional).ToArray();
                Assert.That(suns.Length, Is.EqualTo(1));
                Assert.That(suns[0].color, Is.Not.EqualTo(Color.white), "The stage's own light.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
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
