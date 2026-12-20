using Echo.Arena;
using Echo.Level;
using Echo.Session;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Level 01, the first greybox level slice, heading north (+z): a jump section over a pit, ledges up to a
    /// plateau ambush, a ramp down to a narrow bridge covered by a Spitter, a two-wave gauntlet, and the Bulwark's room
    /// with a gate that closes behind the party. Checkpoints sit before each fight.
    /// Run with -executeMethod Echo.Editor.LevelSceneBuilder.Build (it also rebuilds the shared prefabs).
    /// </summary>
    public static class LevelSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Level01.unity";
        public const string LevelConfigPath = "Assets/Echo/Config/Level.asset";
        const string EncounterFolder = "Assets/Echo/Config/Level01";

        /// <summary>Every gap over the pit, edge to edge (m). A test checks a running jump clears it.</summary>
        public const float JumpGap = 2.5f;

        /// <summary>Tallest ledge to jump onto (m). A test checks it is below the jump height.</summary>
        public const float StepHeight = 1.2f;

        const float PlateauHeight = StepHeight * 2f;

        public static readonly Vector3 SpawnPosition = new Vector3(0f, 0.05f, 0f);
        public static readonly Vector3 PitPosition = new Vector3(0f, 0.05f, 10f + JumpGap * 0.5f);

        public static readonly Vector3[] CheckpointPositions =
        {
            new Vector3(0f, PlateauHeight, 37f),
            new Vector3(0f, 0f, 82f),
            new Vector3(0f, 0f, 100f),
        };

        public static readonly Vector3 AmbushTrigger = new Vector3(0f, PlateauHeight, 44f);
        public static readonly Vector3 BridgeTrigger = new Vector3(0f, 0f, 64f);
        public static readonly Vector3 GauntletTrigger = new Vector3(0f, 0f, 88f);
        public static readonly Vector3 BossRoomTrigger = new Vector3(0f, 0f, 110f);

        [MenuItem("Echo/Build Level 01")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets();
            LevelConfig level = ArenaSceneBuilder.LoadOrCreateAsset<LevelConfig>(LevelConfigPath);
            Material checkpointMaterial = ArenaSceneBuilder.LoadOrCreateMaterial("Checkpoint", Color.white);
            WaveConfig ambush = Encounter("Ambush", 4f, "Area cleared", new Wave { Lungers = 2 });
            WaveConfig bridge = Encounter("Bridge", 2.5f, "Area cleared", new Wave { Lungers = 0, Spitters = 1 });
            WaveConfig gauntlet = Encounter("Gauntlet", 4f, "Area cleared", new Wave { Lungers = 2 }, new Wave { Lungers = 1, Spitters = 2 });
            WaveConfig bossRoom = Encounter("BossRoom", 5f, "Level complete!", new Wave { Lungers = 0, Boss = true });

            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            GameObject gate = CreateGeometry(assets);

            WaveArena[] encounters =
            {
                CreateTriggeredEncounter("Ambush", AmbushTrigger, ambush, joinManager, assets, new[]
                {
                    new Vector3(-7f, PlateauHeight + 0.05f, 52f), new Vector3(7f, PlateauHeight + 0.05f, 52f),
                }, null, null),
                CreateTriggeredEncounter("Bridge Sniper", BridgeTrigger, bridge, joinManager, assets, new[]
                {
                    new Vector3(6.75f, 0.05f, 73f),
                }, null, null),
                CreateTriggeredEncounter("Gauntlet", GauntletTrigger, gauntlet, joinManager, assets, new[]
                {
                    new Vector3(-6f, 0.05f, 96f), new Vector3(6f, 0.05f, 96f), new Vector3(0f, 0.05f, 97f),
                    new Vector3(-7f, 0.05f, 91f), new Vector3(7f, 0.05f, 91f),
                }, null, null),
                CreateTriggeredEncounter("Boss Room", BossRoomTrigger, bossRoom, joinManager, assets, new[]
                {
                    // Where phase two's summoned Lungers appear.
                    new Vector3(-12f, 0.05f, 131f), new Vector3(12f, 0.05f, 131f),
                    new Vector3(-12f, 0.05f, 108f), new Vector3(12f, 0.05f, 108f),
                },
                    new Vector3(0f, 0.05f, 128f), new[] { gate }),
            };

            for (int i = 0; i < CheckpointPositions.Length; i++)
            {
                CreateCheckpoint(i, CheckpointPositions[i], level, joinManager, checkpointMaterial);
            }

            ArenaSceneBuilder.AddArenaHud(hud, encounters, showStartPrompt: false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Level scene written to {ScenePath}");
        }

        /// <summary>A one-time encounter config; its values are only set when the asset is first created.</summary>
        static WaveConfig Encounter(string name, float triggerRadius, string clearedBanner, params Wave[] waves)
        {
            return ArenaSceneBuilder.LoadOrCreateAsset<WaveConfig>($"{EncounterFolder}/{name}.asset", config =>
            {
                config.Waves = waves;
                config.FirstWaveDelay = waves[0].Boss ? 1.5f : 0.5f;
                config.IntermissionTime = 2f;
                config.StartPadRadius = triggerRadius;
                config.ClearedBanner = clearedBanner;
                config.RestartAfterClear = false;
            });
        }

        static WaveArena CreateTriggeredEncounter(string name, Vector3 trigger, WaveConfig config, PlayerJoinManager joinManager,
            SharedAssets assets, Vector3[] spawns, Vector3? boss, GameObject[] gates)
        {
            var root = new GameObject(name);
            root.transform.position = trigger;

            // Invisible trigger: walking into the area starts the fight.
            var pad = new GameObject("Trigger").transform;
            pad.SetParent(root.transform, false);
            return ArenaSceneBuilder.CreateEncounter(root, config, joinManager, assets, pad, spawns, boss, gates);
        }

        static void CreateCheckpoint(int order, Vector3 position, LevelConfig config, PlayerJoinManager joinManager, Material material)
        {
            var root = new GameObject($"Checkpoint {order + 1}");
            root.transform.position = position;
            GameObject marker = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Marker", root.transform, material);
            marker.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            marker.transform.localScale = new Vector3(2f, 0.03f, 2f);

            var checkpoint = root.AddComponent<Checkpoint>();
            var serialized = new SerializedObject(checkpoint);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_order").intValue = order;
            serialized.FindProperty("_marker").objectReferenceValue = marker.GetComponent<Renderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Builds the level's blocks (tops at the listed heights) and returns the boss room's gate.</summary>
        static GameObject CreateGeometry(SharedAssets assets)
        {
            Transform level = new GameObject("Level Geometry").transform;
            Material ground = assets.Ground;
            Material wall = assets.Obstacle;

            // Start: z -6..10.
            Floor("Start", level, 0f, -6f, 10f, 12f, 0f, ground);

            // Jump section over the pit: three platforms with equal gaps.
            float z = 10f + JumpGap;
            Floor("Hop 1", level, 0f, z, z + 3.5f, 6f, 0f, ground);
            z += 3.5f + JumpGap;
            Floor("Hop 2", level, 0f, z, z + 3.5f, 6f, 0f, ground);
            z += 3.5f + JumpGap;
            Floor("Hop 3", level, 0f, z, 30f, 8f, 0f, ground);

            // Ledges up to the plateau (ambush), z 30..54.
            Floor("Ledge", level, 0f, 30f, 34f, 8f, StepHeight, wall);
            Floor("Plateau", level, 0f, 34f, 54f, 20f, PlateauHeight, ground);

            // Ramp down, then a narrow bridge over the pit with the Spitter's island beside it.
            Ramp("Ramp Down", level, new Vector3(0f, PlateauHeight, 54f), new Vector3(0f, 0f, 62f), 4f, ground);
            Floor("Bridge", level, 0f, 62f, 80f, 2.5f, 0f, wall);
            Floor("Sniper Island", level, 1.25f + JumpGap + 3f, 68f, 76f, 6f, 0f, ground);

            // Gauntlet platform and the corridor to the boss room.
            Floor("Gauntlet", level, 0f, 80f, 98f, 16f, 0f, ground);
            Floor("Corridor", level, 0f, 98f, 104f, 6f, 0f, ground);

            // Boss room: walled, with pillars to bait the charge into.
            Floor("Boss Room Floor", level, 0f, 104f, 134f, 30f, 0f, ground);
            ArenaSceneBuilder.CreateBlock("Boss Wall West", level, new Vector3(-15.5f, 1.5f, 119f), new Vector3(1f, 3f, 30f), wall);
            ArenaSceneBuilder.CreateBlock("Boss Wall East", level, new Vector3(15.5f, 1.5f, 119f), new Vector3(1f, 3f, 30f), wall);
            ArenaSceneBuilder.CreateBlock("Boss Wall North", level, new Vector3(0f, 1.5f, 134.5f), new Vector3(32f, 3f, 1f), wall);
            ArenaSceneBuilder.CreateBlock("Boss Wall South West", level, new Vector3(-9.25f, 1.5f, 104.5f), new Vector3(11.5f, 3f, 1f), wall);
            ArenaSceneBuilder.CreateBlock("Boss Wall South East", level, new Vector3(9.25f, 1.5f, 104.5f), new Vector3(11.5f, 3f, 1f), wall);
            foreach (Vector2 pillar in new[] { new Vector2(-7f, 113f), new Vector2(7f, 113f), new Vector2(-7f, 125f), new Vector2(7f, 125f) })
            {
                ArenaSceneBuilder.CreateBlock("Pillar", level, new Vector3(pillar.x, 1.5f, pillar.y), new Vector3(2f, 3f, 2f), wall);
            }

            GameObject gate = ArenaSceneBuilder.CreateBlock("Boss Room Gate", level, new Vector3(0f, 1.5f, 104.5f), new Vector3(7f, 3f, 1f), assets.Danger);
            GameObjectUtility.SetStaticEditorFlags(gate, 0);
            gate.SetActive(false);
            return gate;
        }

        /// <summary>A block whose top is at <paramref name="top"/>, spanning z from..to, centred on x, reaching down to y -1.</summary>
        static void Floor(string name, Transform parent, float x, float zFrom, float zTo, float width, float top, Material material)
        {
            float height = top + 1f;
            ArenaSceneBuilder.CreateBlock(name, parent, new Vector3(x, top - height * 0.5f, (zFrom + zTo) * 0.5f),
                new Vector3(width, height, zTo - zFrom), material);
        }

        /// <summary>A 0.5 m slab whose top surface runs from one point to another.</summary>
        static void Ramp(string name, Transform parent, Vector3 fromTop, Vector3 toTop, float width, Material material)
        {
            const float thickness = 0.5f;
            Vector3 along = toTop - fromTop;
            Quaternion rotation = Quaternion.LookRotation(along.normalized, Vector3.up);
            Vector3 normal = rotation * Vector3.up;
            GameObject ramp = ArenaSceneBuilder.CreateBlock(name, parent, (fromTop + toTop) * 0.5f - normal * (thickness * 0.5f),
                new Vector3(width, thickness, along.magnitude), material);
            ramp.transform.rotation = rotation;
        }
    }
}
