using System.Collections.Generic;
using System.IO;
using Echo.Arena;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// The road past the Fractured Bridge (docs/gameplay/opening/CLAUDE_NEXT.md): the Forgotten Village
    /// (Art/Blender/ForgottenVillage) with its looping villagers and the open cottage, then the entry to Orchard Crossing
    /// with one fight against the existing enemies and a safe end before the mill. Collision is invisible and simple;
    /// the art is the picture. Called by <see cref="TutorialStretchBuilder"/>.
    /// </summary>
    public static class VillageOrchardBuilder
    {
        public const string VillageFolder = "Assets/Echo/Art/Environments/ForgottenVillage";
        public const string VillagePath = VillageFolder + "/Village.fbx";
        public const string VillagersFolder = "Assets/Echo/Art/Characters/Villagers";
        public const string OrchardFolder = "Assets/Echo/Art/Environments/OrchardCrossing";
        public const string FightConfigPath = "Assets/Echo/Config/Orchard/OrchardFight.asset";
        public const string VillageRootName = "Forgotten Village";
        public const string OrchardRootName = "Orchard Crossing";

        const string VillageSource = "Art/Blender/ForgottenVillage/Village.fbx";
        const string ActorsSource = "Art/Blender/ForgottenVillage/Actors";
        const string OrchardSource = "Art/Blender/OrchardCrossing/FBX";

        static readonly string[] OrchardModules = { "OC_HarvestBasket", "OC_FallenPears", "OC_MillWheel" };

        /// <summary>Villagers from Art/Blender/ForgottenVillage/actors.json: where each repeats its chore, and its facing.</summary>
        public static readonly (string Name, Vector3 Position, float Yaw)[] Villagers =
        {
            ("PearSeller", new Vector3(9.88f, 0f, 130.1f), 90f),
            ("Baker", new Vector3(16.14f, 0f, 129f), -90f),
            ("Gardener", new Vector3(16.55f, 0f, 141f), -90f),
            ("Host", new Vector3(20.79f, 0.04f, 137.73f), -90f),
            ("Visitor", new Vector3(17.28f, 0.045f, 137f), -90f),
        };

        /// <summary>The market street, ground X 3-23, Z 120-152.</summary>
        public static readonly Rect Village = Blockout.Area(3f, 23f, 120f, 152f);

        /// <summary>The open cottage on the right; its interior runs east to the rear wall.</summary>
        public static readonly Rect Cottage = Blockout.Area(18.6f, 24.6f, 133.93f, 140.07f);

        /// <summary>All five open-door village houses in Forgotten Village, now enterable with smooth semi-transparent walls (PT-16).</summary>
        public static readonly (string Name, Rect Area, bool FacesWest, float DoorZ)[] EnterableHouses =
        {
            ("House West 125", Blockout.Area(1.4f, 7.4f, 121.93f, 128.07f), false, 125.0f),
            ("House West 133", Blockout.Area(1.4f, 7.4f, 129.93f, 136.07f), false, 133.0f),
            ("House East 125", Blockout.Area(18.6f, 24.6f, 121.93f, 128.07f), true, 125.0f),
            ("Open Cottage", Blockout.Area(18.6f, 24.6f, 133.93f, 140.07f), true, 137.0f),
            ("House East 145", Blockout.Area(18.6f, 24.6f, 141.93f, 148.07f), true, 145.0f),
        };

        /// <summary>Orchard Crossing's first stretch: a walled path, the fight court, and the way on toward the mill.</summary>
        public static readonly Rect[] Orchard =
        {
            Blockout.Area(9f, 17f, 152f, 162f),
            Blockout.Area(5f, 21f, 162f, 182f),
            Blockout.Area(11f, 15f, 182f, MillToSaltcoastBuilder.CourtSouthZ), // on into the mill court
        };

        public static readonly Vector3 FightCentre = new Vector3(13f, 0f, 167f);

        /// <summary>Where Stage 02's orchard ended; the corridor (X 11-15) now runs on into the mill court.</summary>
        public const float OrchardEndZ = 197f;

        public static void ImportAssets()
        {
            MillToSaltcoastBuilder.ImportAssets();
            TideLockSceneBuilder.ImportSpring();
            AwakeningSceneBuilder.ImportLayout(VillageSource, VillagePath);
            if (Directory.Exists(ActorsSource))
            {
                foreach (string source in Directory.GetFiles(ActorsSource, "*.fbx"))
                {
                    string destination = $"{VillagersFolder}/{Path.GetFileName(source)}";
                    if (TutorialStretchBuilder.CopyIfChanged(source.Replace('\\', '/'), destination))
                    {
                        TutorialStretchBuilder.ImportClips(destination, loop: true);
                    }
                }
            }

            foreach (string module in OrchardModules)
            {
                string source = $"{OrchardSource}/{module}.fbx";
                string destination = $"{OrchardFolder}/{module}.fbx";
                if (File.Exists(source) || File.Exists(destination))
                {
                    AwakeningSceneBuilder.ImportLayout(source, destination);
                }
            }
        }

        /// <summary>Builds the village and the Orchard entry; returns their scenery roots (for the camera's occlusion fade)
        /// and appends enterable-house shells/arches to <paramref name="skipSceneryCollision"/> because BuildVillageCollision
        /// owns their exact open-door perimeter rails.</summary>
        internal static GameObject[] Build(SharedAssets assets, PlayerJoinManager joinManager, GameObject hud, Transform tutorialRoot,
            ICollection<GameObject> skipSceneryCollision = null)
        {
            GameObject village = AwakeningSceneBuilder.PlaceLayout(VillagePath, VillageRootName);
            DressVillage(village, joinManager, skipSceneryCollision);
            BuildVillageCollision(tutorialRoot);
            PlaceVillagers(tutorialRoot);

            GameObject orchard = new GameObject(OrchardRootName);
            DressOrchard(orchard.transform, assets);
            WaveArena fight = BuildOrchard(orchard.transform, tutorialRoot, assets, joinManager);
            BuildOrchardLanternsAndSpring(tutorialRoot, joinManager);
            ArenaSceneBuilder.AddArenaHud(hud, new[] { fight }, showStartPrompt: false);
            GameObject mill = MillToSaltcoastBuilder.Build(assets, joinManager, hud, tutorialRoot);
            return new[] { village, orchard, mill };
        }

        // ---- Village ----------------------------------------------------------------------------------------------

        static void DressVillage(GameObject village, PlayerJoinManager joinManager, ICollection<GameObject> skipSceneryCollision)
        {
            Material memory = AwakeningSceneBuilder.MemoryMaterial();
            var perHouse = new List<Object>[EnterableHouses.Length];
            for (int i = 0; i < perHouse.Length; i++)
            {
                perHouse[i] = new List<Object>();
            }

            foreach (Renderer renderer in village.GetComponentsInChildren<Renderer>(true))
            {
                // Nudge FV_Handcart south by 1.4m so it doesn't crowd House West 125's open doorway at Z=125.
                if (renderer.name.StartsWith("FV_Handcart"))
                {
                    renderer.transform.position += Vector3.back * 1.4f;
                    continue;
                }

                // Open closed-door mesh panels if present so every enterable house doorway looks visually open.
                if (renderer.name.StartsWith("FV_Door"))
                {
                    renderer.enabled = false;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }

                Vector3 centre = renderer.bounds.center;
                bool roof = renderer.name.StartsWith("FV_Roof");

                // The one impossible roof over the western ruin is a memory.
                if (roof && Mathf.Abs(centre.z - 141f) < 3.5f && centre.x < 12f)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = memory;
                    }

                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }

                // PT-16: Wire smooth semi-transparent InteriorReveal for every open-door village house (roof, arch, shell).
                bool revealable = roof || renderer.name.StartsWith("FV_BlueArch") || renderer.name.StartsWith("FV_Shell");
                if (!revealable)
                {
                    continue;
                }

                for (int i = 0; i < EnterableHouses.Length; i++)
                {
                    Rect area = EnterableHouses[i].Area;
                    if (centre.x > area.xMin - 1.0f && centre.x < area.xMax + 1.0f
                        && centre.z > area.yMin - 0.6f && centre.z < area.yMax + 0.6f)
                    {
                        perHouse[i].Add(renderer);
                        // BuildVillageCollision already creates exact open-door perimeter rails for all 5 enterable houses;
                        // skip SceneryCollision MeshColliders on their shells/arches so closed door meshes never block entry!
                        if (!roof && skipSceneryCollision != null)
                        {
                            skipSceneryCollision.Add(renderer.gameObject);
                        }

                        break;
                    }
                }
            }

            for (int i = 0; i < EnterableHouses.Length; i++)
            {
                Rect area = EnterableHouses[i].Area;
                var houseRevealGo = new GameObject($"Interior Reveal - {EnterableHouses[i].Name}");
                houseRevealGo.transform.SetParent(village.transform, false);
                var interior = houseRevealGo.AddComponent<InteriorReveal>();
                var serialized = new SerializedObject(interior);
                serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                serialized.FindProperty("_interior").boundsValue = new Bounds(
                    new Vector3(area.center.x, 1f, area.center.y), new Vector3(area.width, 4f, area.height));
                serialized.FindProperty("_semiTransparentFade").boolValue = true;
                serialized.FindProperty("_fadedAlpha").floatValue = 0.20f;
                serialized.FindProperty("_fadeSpeed").floatValue = 5.5f;
                SerializedProperty list = serialized.FindProperty("_hideWhileInside");
                list.arraySize = perHouse[i].Count;
                for (int k = 0; k < perHouse[i].Count; k++)
                {
                    list.GetArrayElementAtIndex(k).objectReferenceValue = perHouse[i][k];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            // PT-16: Place opaque sculpted oak-plank floors + woven rugs (NEVER faded by InteriorReveal!) and rich
            // Blender 4.2 cottage furnishings + real harvest baskets & fallen pears inside every enterable house!
            var interiors = new GameObject("Village House Interiors").transform;
            interiors.SetParent(village.transform, false);
            for (int i = 0; i < EnterableHouses.Length; i++)
            {
                (string houseName, Rect area, bool facesWest, float doorZ) = EnterableHouses[i];
                float yaw = facesWest ? 0f : 180f;

                // Always place the opaque sculpted wooden floor deck + hearth rug inside EVERY enterable house
                // so the floor beneath the player's feet stays 100% solid & opaque while walls/roof fade!
                GameObject floorDeck = MillToSaltcoastBuilder.Place("AW_CottageFloor", interiors,
                    new Vector3(area.center.x, 0f, doorZ), yaw, SculptedEarlyLandBuilder.AwFolder);
                if (floorDeck != null)
                {
                    floorDeck.name = $"{houseName} Opaque Floor";
                    foreach (Renderer r in floorDeck.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.gameObject.isStatic = true;
                    }
                }

                if (houseName == "Open Cottage")
                {
                    continue; // Already has supper table, hearth, and Village Hearth lamp.
                }

                var lampGo = new GameObject($"{houseName} Hearth Glow");
                lampGo.transform.SetParent(interiors, false);
                lampGo.transform.position = new Vector3(area.center.x, 1.45f, doorZ);
                var lamp = lampGo.AddComponent<SmallLight>();
                var lampSo = new SerializedObject(lamp);
                lampSo.FindProperty("_color").colorValue = new Color(1.48f, 0.92f, 0.42f);
                lampSo.FindProperty("_reach").floatValue = 7.2f;
                lampSo.ApplyModifiedPropertiesWithoutUndo();

                // Sculpted Blender 4.2 cottage furniture set (4-legged dining table, bowls/pitcher, bench, stone hearth, amphorae, crate).
                GameObject furn = MillToSaltcoastBuilder.Place("AW_CottageFurniture", interiors,
                    new Vector3(area.center.x, 0f, doorZ), yaw, SculptedEarlyLandBuilder.AwFolder);
                if (furn != null)
                {
                    furn.name = $"{houseName} Furniture";
                    foreach (Renderer r in furn.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.gameObject.isStatic = true;
                    }
                }

                // Real Blender harvest basket & fallen pears tucked in the front corner of each cottage.
                float basketX = facesWest ? area.xMin + 1.15f : area.xMax - 1.15f;
                float basketZ = doorZ + (i % 2 == 0 ? 1.85f : -1.85f);
                GameObject basket = MillToSaltcoastBuilder.Place("OC_HarvestBasket", interiors,
                    new Vector3(basketX, 0.04f, basketZ), i * 53f, OrchardFolder);
                if (basket != null)
                {
                    basket.name = $"{houseName} Harvest Basket";
                    foreach (Renderer r in basket.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.gameObject.isStatic = true;
                    }
                }
            }
        }

        static void BuildVillageCollision(Transform root)
        {
            Transform collision = new GameObject("Village Collision").transform;
            collision.SetParent(root, false);
            Blockout.Floor(collision, Village);

            Vector3 inside = new Vector3(Village.center.x, 0f, Village.center.y);
            Blockout.Edge(collision, Village, Village.yMin, new[] { new Vector2(11f, 15f) });
            Blockout.Edge(collision, Village, Village.yMax, new[] { new Vector2(Orchard[0].xMin, Orchard[0].xMax) });

            // West village boundary: open at House West 125 and House West 133 interiors so players can walk right in!
            Blockout.Rail(collision, new Vector3(Village.xMin, 0f, Village.yMin), new Vector3(Village.xMin, 0f, 121.93f), inside, "Rail West");
            Blockout.Rail(collision, new Vector3(Village.xMin, 0f, 128.07f), new Vector3(Village.xMin, 0f, 129.93f), inside, "Rail West");
            Blockout.Rail(collision, new Vector3(Village.xMin, 0f, 136.07f), new Vector3(Village.xMin, 0f, Village.yMax), inside, "Rail West");

            // East village boundary: open at House East 125, Open Cottage (137), and House East 145!
            Blockout.Rail(collision, new Vector3(Village.xMax, 0f, Village.yMin), new Vector3(Village.xMax, 0f, 121.93f), inside, "Rail East");
            Blockout.Rail(collision, new Vector3(Village.xMax, 0f, 128.07f), new Vector3(Village.xMax, 0f, 133.93f), inside, "Rail East");
            Blockout.Rail(collision, new Vector3(Village.xMax, 0f, 140.07f), new Vector3(Village.xMax, 0f, 141.93f), inside, "Rail East");
            Blockout.Rail(collision, new Vector3(Village.xMax, 0f, 148.07f), new Vector3(Village.xMax, 0f, Village.yMax), inside, "Rail East");

            // Western ruin and market props (trimmed clear of every open house doorway!).
            Blockout.Solid(collision, "Ruin West 141", Blockout.Area(3f, 7.4f, 137.96f, 144.04f));
            Blockout.Solid(collision, "Pear Stalls", Blockout.Area(7.8f, 9.7f, 126.4f, 131.4f), 1.2f);
            Blockout.Solid(collision, "Ruin Counter", Blockout.Area(7.4f, 9.7f, 136.2f, 137.8f), 1.2f);
            Blockout.Solid(collision, "Baker Stall", Blockout.Area(16.5f, 18.2f, 128.2f, 130.4f), 1.2f);
            Blockout.Solid(collision, "Handcart", Blockout.Area(8.4f, 9.9f, 121.0f, 122.3f), 1.2f);

            // PT-16: Walkable floors + open-door perimeter collision for ALL FIVE enterable village houses!
            for (int i = 0; i < EnterableHouses.Length; i++)
            {
                (string houseName, Rect area, bool facesWest, float doorZ) = EnterableHouses[i];
                Blockout.Floor(collision, area, $"{houseName} Floor");
                Vector3 room = new Vector3(area.center.x, 0f, area.center.y);
                Blockout.Rail(collision, new Vector3(area.xMin, 0f, area.yMin), new Vector3(area.xMax, 0f, area.yMin), room, $"{houseName} South");
                Blockout.Rail(collision, new Vector3(area.xMin, 0f, area.yMax), new Vector3(area.xMax, 0f, area.yMax), room, $"{houseName} North");

                float backX = facesWest ? area.xMax : area.xMin;
                float frontX = facesWest ? area.xMin : area.xMax;
                Vector3 streetSide = room + (facesWest ? Vector3.left : Vector3.right) * 10f;
                Blockout.Rail(collision, new Vector3(backX, 0f, area.yMin), new Vector3(backX, 0f, area.yMax), room, $"{houseName} Back");
                Blockout.Rail(collision, new Vector3(frontX, 0f, area.yMin), new Vector3(frontX, 0f, doorZ - 1.1f), streetSide, $"{houseName} Front");
                Blockout.Rail(collision, new Vector3(frontX, 0f, doorZ + 1.1f), new Vector3(frontX, 0f, area.yMax), streetSide, $"{houseName} Front");
            }

            // Furnishings inside the original Open Cottage.
            Blockout.Solid(collision, "Supper Table", Blockout.Area(21.5f, 22.5f, 136.1f, 137.9f), 0.8f);
            Blockout.Solid(collision, "Hearth", Blockout.Area(23.5f, Cottage.xMax, 136.2f, 137.8f), 1.2f);

            // The pear gate: pickets either side of the baskets.
            Vector3 north = new Vector3(13f, 0f, 146f);
            Blockout.Rail(collision, new Vector3(Village.xMin, 0f, 148f), new Vector3(10.6f, 0f, 148f), north, "Picket West");
            Blockout.Rail(collision, new Vector3(15.4f, 0f, 148f), new Vector3(Village.xMax, 0f, 148f), north, "Picket East");
        }

        static void PlaceVillagers(Transform root)
        {
            Material lilac = VillagerMaterial();
            var parent = new GameObject("Villagers").transform;
            parent.SetParent(root, false);
            for (int i = 0; i < Villagers.Length; i++)
            {
                (string name, Vector3 position, float yaw) = Villagers[i];
                string path = $"{VillagersFolder}/{name}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                AnimationClip[] clips = TutorialStretchBuilder.LoadClips(path);
                if (model == null || clips.Length == 0)
                {
                    Debug.LogWarning($"[Echo] Villager {name} missing ({path}); skipped.");
                    continue;
                }

                // A stationary wrapper; the clip's root bone carries any walking (the visitor's trip to the door and back).
                var wrapper = new GameObject(name).transform;
                wrapper.SetParent(parent, false);
                wrapper.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                // Exported facing -Z, like the memories: one turn on an axis wrapper the clip never touches.
                var axis = new GameObject(name + " Axis").transform;
                axis.SetParent(wrapper, false);
                axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
                GameObject instance = TutorialStretchBuilder.InstantiateVisual(model, axis, name + " Model", lilac);
                Animator animator = instance.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var actor = wrapper.gameObject.AddComponent<LoopingActor>();
                var serialized = new SerializedObject(actor);
                serialized.FindProperty("_animator").objectReferenceValue = animator;
                serialized.FindProperty("_clip").objectReferenceValue = clips[0];
                serialized.FindProperty("_phase").floatValue = 0.23f * i % 1f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Material VillagerMaterial()
        {
            string path = $"{VillagersFolder}/Villager.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(VillagersFolder);
                material = new Material(Shader.Find("Echo/Memory"));
                material.name = "Villager";
            }

            AwakeningSceneBuilder.ConfigureMemoryMaterial(material, new Color(0.42f, 0.24f, 0.68f), new Color(0.86f, 0.74f, 1f), 0.74f);
            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        // ---- Orchard Crossing ---------------------------------------------------------------------------------------

        static WaveArena BuildOrchard(Transform orchard, Transform root, SharedAssets assets, PlayerJoinManager joinManager)
        {
            Transform collision = new GameObject("Orchard Collision").transform;
            collision.SetParent(root, false);
            foreach (Rect floor in Orchard)
            {
                Blockout.Floor(collision, floor);
            }

            // The north end stays open across the corridor (X 11-15): the mill court continues it.
            Blockout.Outline(collision, Orchard, Village, Blockout.Area(4f, 22f, MillToSaltcoastBuilder.CourtSouthZ, 210f));
            Rect last = Orchard[Orchard.Length - 1];

            var config = ArenaSceneBuilder.LoadOrCreateAsset<WaveConfig>(FightConfigPath, created =>
            {
                created.Waves = new[] { new Wave { Lungers = 2 }, new Wave { Lungers = 1, Spitters = 1 } };
                created.FirstWaveDelay = 0.5f;
                created.IntermissionTime = 1.35f;
                created.ResultTime = 2.5f;
                created.StartPadRadius = 5f;
                created.ClearedBanner = "The orchard is quiet";
                created.RestartAfterClear = false;
            });

            var fightRoot = new GameObject("Orchard Fight");
            fightRoot.transform.SetParent(orchard, false);
            fightRoot.transform.position = FightCentre;
            var pad = new GameObject("Trigger").transform;
            pad.SetParent(fightRoot.transform, false);

            // While the fight runs, the way back and the way on close; they open when it is won.
            Material gateMaterial = AwakeningSceneBuilder.MemoryMaterial();
            GameObject entry = ArenaSceneBuilder.CreateBlock("Gate Behind", fightRoot.transform, Vector3.zero, new Vector3(Orchard[0].width, 3f, 0.4f), gateMaterial);
            entry.transform.position = new Vector3(Orchard[0].center.x, 1.5f, Orchard[1].yMin - 0.3f);
            GameObject exit = ArenaSceneBuilder.CreateBlock("Gate Ahead", fightRoot.transform, Vector3.zero, new Vector3(last.width, 3f, 0.4f), gateMaterial);
            exit.transform.position = new Vector3(last.center.x, 1.5f, Orchard[1].yMax + 0.3f);
            foreach (GameObject gate in new[] { entry, exit })
            {
                Blockout.ClearStatic(gate);
                gate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                gate.SetActive(false);
            }

            Vector3[] spawns =
            {
                new Vector3(8f, 0f, 177f), new Vector3(18f, 0f, 177f), new Vector3(13f, 0f, 179.5f), new Vector3(10.5f, 0f, 174f),
            };

            WaveArena arena = ArenaSceneBuilder.CreateEncounter(fightRoot, config, joinManager, assets, pad, spawns, null, new[] { entry, exit });
            Rect court = Orchard[1];
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_area").boundsValue = new Bounds(new Vector3(court.center.x, 1f, court.center.y), new Vector3(court.width, 4f, court.height));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arena;
        }

        /// <summary>Walls, trees, baskets and fallen pears; dressing only, no collision. MC_Path supplies the paving.</summary>
        static void DressOrchard(Transform orchard, SharedAssets assets)
        {
            GameObject Module(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{OrchardFolder}/{name}.fbx");
            void Place(string module, Vector3 position, float yaw)
            {
                GameObject model = Module(module);
                if (model == null)
                {
                    return;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, orchard);
                instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(collider);
                }
            }

            // Low walls along the fight court, blossom trees beyond them.
            Rect court = Orchard[1];
            for (float z = court.yMin + 1f; z < court.yMax; z += 2f)
            {
                MillToSaltcoastBuilder.Place("MC_LowWall", orchard, new Vector3(court.xMin - 0.25f, 0f, z), 90f, MillToSaltcoastBuilder.CourtFolder);
                MillToSaltcoastBuilder.Place("MC_LowWall", orchard, new Vector3(court.xMax + 0.25f, 0f, z), 270f, MillToSaltcoastBuilder.CourtFolder);
            }

            foreach (Vector3 tree in new[]
                     {
                         new Vector3(6f, 0f, 155f), new Vector3(20f, 0f, 157f), new Vector3(1.5f, 0f, 166f), new Vector3(24.5f, 0f, 168f),
                         new Vector3(1.5f, 0f, 177f), new Vector3(24.5f, 0f, 179f), new Vector3(8f, 0f, 188f), new Vector3(19f, 0f, 186f),
                     })
            {
                MillToSaltcoastBuilder.Place(MillToSaltcoastBuilder.BlossomModule, orchard, tree, tree.x * 37f % 360f, MillToSaltcoastBuilder.CourtFolder);
            }

            Place("OC_HarvestBasket", new Vector3(6f, 0f, 163.5f), 0f);
            Place("OC_HarvestBasket", new Vector3(20f, 0f, 180.5f), 30f);
            Place("OC_FallenPears", new Vector3(7f, 0f, 164.5f), 0f);
            Place("OC_FallenPears", new Vector3(18.5f, 0f, 172f), 120f);
        }

        /// <summary>
        /// Places an Echo Spring right outside the Mill Gate so players enter the Mill Hare fight with echo charges ready,
        /// and warm stone-wall lantern pools guiding the eye through Orchard Crossing into the Mill corridor.
        /// </summary>
        static void BuildOrchardLanternsAndSpring(Transform root, PlayerJoinManager joinManager)
        {
            Vector3 springPos = new Vector3(10.5f, 0f, 195f);
            Transform spring = TideLockSceneBuilder.BuildSpring(springPos, TideLockSceneBuilder.Config(), joinManager);
            spring.SetParent(root, false);

            var lamps = new GameObject("Orchard Lantern Pools").transform;
            lamps.SetParent(root, false);
            AddSmallLight(lamps, "Mill Gate Spring Glow", springPos + Vector3.up * 1.0f, new Color(0.55f, 0.92f, 1.35f), 6.5f);

            Color warmLantern = new Color(1.5f, 0.94f, 0.46f);
            (string Name, Vector3 At, float Reach)[] pools =
            {
                ("Orchard Entry Lantern W", new Vector3(8.65f, 1.7f, 154f), 8f),
                ("Orchard Entry Lantern E", new Vector3(17.35f, 1.7f, 154f), 8f),
                ("Orchard Wall Lantern SW", new Vector3(5.2f, 1.5f, 164f), 8f),
                ("Orchard Wall Lantern SE", new Vector3(20.8f, 1.5f, 164f), 8f),
                ("Orchard Wall Lantern NW", new Vector3(5.2f, 1.5f, 179f), 8f),
                ("Orchard Wall Lantern NE", new Vector3(20.8f, 1.5f, 179f), 8f),
                ("Mill Approach Lantern W", new Vector3(10.6f, 1.5f, 189f), 7.5f),
                ("Mill Approach Lantern E", new Vector3(15.4f, 1.5f, 189f), 7.5f),
            };

            foreach ((string name, Vector3 at, float reach) in pools)
            {
                AddSmallLight(lamps, name, at, warmLantern, reach);
            }
        }

        static void AddSmallLight(Transform parent, string name, Vector3 at, Color color, float reach)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var lamp = go.AddComponent<SmallLight>();
            var so = new SerializedObject(lamp);
            so.FindProperty("_color").colorValue = color;
            so.FindProperty("_reach").floatValue = reach;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
