using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Capital;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using Echo.Valley;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the Old Capital (docs/design/levels/old-capital.md): a broken city round a lake that shows it whole, and three roots
    /// that let the crown's isle down out of the sky. The land is Art/Blender/Claude/OldCapitalLand, at Unity's own coordinates; its
    /// places.json says where things go. Run with -executeMethod Echo.Editor.OldCapitalSceneBuilder.Build.
    /// </summary>
    public static class OldCapitalSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/OldCapital.unity";
        public const string Stage = "OldCapital";
        const string Source = "Art/Blender/Claude/OldCapitalLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/OldCapitalLand";
        const string LandName = "Old Capital Land";
        const string LevelPath = "Assets/Echo/Config/OldCapitalLevel.asset";
        const string ConfigPath = "Assets/Echo/Config/OldCapital.asset";

        static readonly string[] Tiled = { "OC_Land", "OC_Cliff", "OC_Stone", "OC_Plants", "OC_Root", "OC_Terrace", "OC_City", "OC_CityPlants", "OC_Kerb", "OC_Night", "OC_NightGlow" };
        static readonly string[] Whole = { "OC_Gold", "OC_GoldA", "OC_GoldB", "OC_GoldC", "OC_Rail", "OC_Boards" };
        static readonly string[] Lit = { "OC_Far", "OC_Sky", "OC_Cloud", "OC_Glow", "OC_Water", "OC_WaterIsle", "OC_Glass", "OC_Falls" };

        public static readonly Vector3 SpawnPosition = new Vector3(4f, 21.05f, -28f);

        [Serializable]
        internal sealed class Placed
        {
            public string name;
            public float[] at;
            public float yaw;
            public float[] hold;
            public int pan = -1;
            public int after = -1;
        }

        [Serializable]
        sealed class Look
        {
            public float[] party;
            public float[] camera;
            public float[] aim;
            public float fov;
        }

        [Serializable]
        sealed class Closed
        {
            public string until;
            public float[] at;
            public float[] size;
            public float yaw;
        }

        [Serializable]
        sealed class ScalesPlace
        {
            public float radius;
        }

        [Serializable]
        sealed class RingPlace
        {
            public float[] at;
            public float radius;
            public float half;
        }

        [Serializable]
        sealed class RoomPlace
        {
            public float[] at;
        }

        [Serializable]
        sealed class HandPlace
        {
            public float[] at;
            public float well;
        }

        [Serializable]
        sealed class Places
        {
            public HandPlace hand;
            public RoomPlace[] night;
            public RingPlace ring;
            public Placed[] placed;
            public SolidPlace[] solids;
            public float[] spawn;
            public Look first_look;
            public Closed[] closed;
            public Closed[] pans_closed;
            public ChoicePlace choice;
            public ArenaPlace arena;
            public float[] hook;
            public ScalesPlace scales;
        }

        [Serializable]
        sealed class ArenaPlace
        {
            public float[] at;
            public float radius;
        }

        [Serializable]
        sealed class ChoicePlace
        {
            public float[] hold_on, crown, let_go;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        [MenuItem("Echo/Build Old Capital")]
        public static void Build()
        {
            string[] modules = Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, modules, "OC_Land", "OC_Rail", Lit, places.solids, Folder);
            Floor(land.Find("OC_Boards"));
            foreach (string module in modules)
            {
                bool night = module.StartsWith("OC_Night");
                if (night || module.StartsWith("OC_City"))
                {
                    CapitalLayers.Move(land.Find(module).gameObject, night ? CapitalLayers.OnlyMirrored : CapitalLayers.NotMirrored);
                }
            }

            foreach (string water in new[] { "OC_Water", "OC_WaterIsle", "OC_Glass" })
            {
                CapitalLayers.Move(land.Find(water).gameObject, CapitalLayers.NotMirrored);
            }

            Physics.SyncTransforms();
            AtmosphereBuilder.ApplyCapital();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            camera.cullingMask = ~(1 << CapitalLayers.OnlyMirrored);
            Set(camera.GetComponent<CameraHaze>(), ("_ground", -2f), ("_depth", 130f));
            MirrorView mirror = SaltPansSceneBuilder.BuildMirror(camera);
            Set(mirror, ("_level", 0f), ("_detail", 0.75f));
            mirror.GetComponent<Camera>().cullingMask = ~(1 << CapitalLayers.NotMirrored | 1 << 5);

            BuildCapital(places, land, joinManager);
            Checkpoints(joinManager);
            hud.AddComponent<SceneFadeIn>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Old Capital written to {ScenePath}");
        }

        /// <summary>A floor nobody sees: a collider from every mesh of it.</summary>
        static void Floor(Transform unseen)
        {
            foreach (MeshFilter boards in unseen.GetComponentsInChildren<MeshFilter>())
            {
                boards.gameObject.AddComponent<MeshCollider>().sharedMesh = boards.sharedMesh;
                boards.GetComponent<Renderer>().enabled = false;
            }
        }

        static string[] Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material Painted(string name, bool outlined) => MillToSaltcoastBuilder.PaintedMaterial(name, outlined, Folder);
            var materials = new Dictionary<string, Material>
            {
                ["OC_painted"] = Painted("OC_painted", true),
                ["OC_soft"] = Painted("OC_soft", true),
                ["OC_leafy"] = Painted("OC_leafy", false),
                ["OC_cloth"] = Painted("OC_cloth", false),
                ["OC_far"] = Painted("OC_far", false),
                ["OC_cloud"] = Painted("OC_cloud", false),
                ["OC_night"] = Painted("OC_night", false),
                ["OC_shard"] = Unshaded("OC_shard", new Color(1.25f, 1.15f, 1.5f), Folder),
                ["OC_sky"] = Unshaded("OC_sky", Color.white, Folder),
                ["OC_glow"] = Unshaded("OC_glow", new Color(1.7f, 1.45f, 1.6f), Folder),
                ["OC_gold"] = Unshaded("OC_gold", new Color(1.35f, 1.25f, 1.05f), Folder),
                ["OC_water"] = Water(),
            };
            Material ground = Painted("OC_ground", false);
            materials["OC_unseen"] = ground;
            foreach (Material shaded in new[] { materials["OC_painted"], materials["OC_soft"], materials["OC_leafy"], materials["OC_cloth"], materials["OC_far"], ground })
            {
                shaded.SetFloat("_ShadowTint", 0.54f);
                shaded.SetColor("_ShadowHue", new Color(0.94f, 0.86f, 1.12f));
                shaded.SetColor("_Albedo", new Color(0.86f, 0.83f, 0.85f));
                shaded.SetColor("_OutlineColor", new Color(0.2f, 0.13f, 0.3f)); // where a wall is open behind, one sees this: a deep shade
            }

            ground.SetColor("_Albedo", new Color(0.7f, 0.65f, 0.7f)); // the pale guards have to stand out from it
            materials["OC_night"].SetFloat("_ShadowTint", 0.9f);
            materials["OC_night"].SetFloat("_Haze", 0.4f);
            foreach (string clear in new[] { "OC_far", "OC_sky", "OC_glow", "OC_gold" })
            {
                materials[clear].SetFloat("_Haze", 0f);
            }

            materials["OC_far"].SetFloat("_Haze", 0.25f);
            Material cloud = materials["OC_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.94f, 0.88f, 1.1f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.3f);
            foreach (Material material in materials.Values)
            {
                EditorUtility.SetDirty(material);
            }

            string[] all = Directory.GetFiles(Source, "OC_*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name).ToArray();
            foreach (string module in all)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module.StartsWith("OC_Land") || module.StartsWith("OC_Cliff"))
                {
                    own["OC_painted"] = ground; // its shade is painted on
                }
                else if (module == "OC_Glass")
                {
                    own["OC_water"] = Glass();
                }
                else if (module == "OC_Falls")
                {
                    own["OC_water"] = Falls();
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            return all.Where(name => Lit.Contains(name) || Whole.Contains(name) || Tiled.Any(tile => name == tile || name.StartsWith(tile + "_"))).ToArray();
        }

        /// <summary>Still water that shows the sky and that night.</summary>
        static Material Water()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("OC_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.44f, 0.36f, 0.7f));
            water.SetColor("_Bright", new Color(0.72f, 0.64f, 0.95f));
            water.SetColor("_Foam", new Color(0.95f, 0.9f, 1f));
            water.SetFloat("_Speed", 0.12f);
            water.SetFloat("_Painted", 1f);
            water.SetFloat("_Calm", 1f);
            water.SetFloat("_Mirror", 0.94f);
            water.SetFloat("_Ripple", 0.16f);
            water.SetColor("_MirrorTone", new Color(0.74f, 0.66f, 0.92f));
            water.SetFloat("_ShadowTint", 0.92f);
            return water;
        }

        /// <summary>Where one walks on it, it is a little brighter: a pane of light.</summary>
        static Material Glass()
        {
            Material glass = MillToSaltcoastBuilder.ModelMaterial("OC_glass", "Echo/Water", Folder);
            glass.CopyPropertiesFromMaterial(Water());
            glass.SetFloat("_Mirror", 0.9f);
            glass.SetColor("_MirrorTone", new Color(0.86f, 0.8f, 1f));
            glass.SetColor("_Deep", new Color(0.62f, 0.55f, 0.86f));
            glass.SetColor("_Bright", new Color(0.88f, 0.82f, 1f));
            EditorUtility.SetDirty(glass);
            return glass;
        }

        static Material Falls()
        {
            Material falls = MillToSaltcoastBuilder.ModelMaterial("OC_falls", "Echo/Water", Folder);
            falls.SetColor("_Deep", new Color(0.7f, 0.66f, 0.95f));
            falls.SetColor("_Bright", new Color(0.88f, 0.86f, 1f));
            falls.SetColor("_Foam", new Color(0.98f, 0.96f, 1f));
            falls.SetFloat("_Speed", 5f);
            EditorUtility.SetDirty(falls);
            return falls;
        }

        // ---- What stands in it ---------------------------------------------------------------------------------------

        static void Checkpoints(PlayerJoinManager joinManager)
        {
            void Rest(string name, float x, float z, int order) =>
                RestAt(name, Land(x, z), order);
            void RestAt(string name, Vector3 at, int order) =>
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", at, order, LevelPath, 7f, again: true);
            Rest("Terrace", -47f, 23f, 0);
            Rest("Spur", 36.4f, 56f, 1);
            Rest("Hand", 11.6f, 116f, 2);
            RestAt("Hall", OnLand(0f, 177.6f, "Capital"), 3); // on the steps: whoever comes back walks in when they are ready
            RestAt("Choice", new Vector3(0f, 2.2f, 223f), 4);
        }

        static Placed[] All(Places places, string name) => places.placed.Where(one => one.name == name).ToArray();

        static GameObject Put(Placed one, Transform parent)
        {
            GameObject holder = Child(one.name.Substring(3), parent, At(one.at), Quaternion.Euler(0f, one.yaw, 0f));
            Model(one.name, holder.transform, Folder);
            return holder;
        }

        static void BuildCapital(Places places, Transform land, PlayerJoinManager joinManager)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<CapitalConfig>(ConfigPath);
            Material debris = ArenaSceneBuilder.DebrisMaterial();
            Transform capital = new GameObject("Capital").transform;
            CapitalIsle isle = BuildIsle(places, capital, land, joinManager, config);
            BuildScales(places, capital, joinManager, config, isle, debris);
            BuildRunner(places, capital, joinManager, config, isle, debris);
            BuildHand(places, capital, joinManager, config, isle, debris);
            BuildNight(places, capital, joinManager, isle);
            BuildHall(places, capital, joinManager, config, BuildChoice(places, capital, joinManager, config, debris));
            foreach (string name in new[] { "OC_Shard0", "OC_Shard1", "OC_Shard2", "OC_Shard3" })
            {
                foreach (Placed one in All(places, name))
                {
                    Put(one, capital);
                }
            }

            // Whoever goes over an edge falls into the lake, and never far enough to land on it: only its floor by the hand can be walked on.
            var falls = ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/OldCapitalFalls.asset");
            Set(Child("Lake", capital, SpawnPosition).AddComponent<ValleyDeep>(), ("_joinManager", joinManager), ("_config", falls), ("_water", -1.2f),
                ("_from", new[] { new Vector3(-90f, -20f, 20f) }), ("_to", new[] { new Vector3(-26f, 8f, 80f) }));
        }

        static CapitalIsle BuildIsle(Places places, Transform capital, Transform land, PlayerJoinManager joinManager, CapitalConfig config)
        {
            GameObject isle = Child("Isle", capital, new Vector3(0f, 0f, 198f));
            var airborne = new List<Object> { land.Find("OC_WaterIsle").gameObject };
            foreach (string name in new[] { "OC_Isle", "OC_IsleRoots", "OC_IslePlants", "OC_IsleKeel", "OC_KeelRoots", "OC_KeelPlants", "OC_IsleFloor", "OC_Flame", "OC_Crown" })
            {
                foreach (Placed one in All(places, name))
                {
                    GameObject part = Put(one, isle.transform);
                    if (name.Contains("Keel"))
                    {
                        airborne.Add(part);
                    }
                    else if (name == "OC_IsleFloor")
                    {
                        Floor(part.transform);
                    }
                    else if (name == "OC_Flame")
                    {
                        Shadowless(part);
                    }
                }
            }

            var look = Child("Look", capital, SpawnPosition).AddComponent<CinemachineCamera>().gameObject.AddComponent<CapitalLook>();
            var eye = look.GetComponent<CinemachineCamera>();
            LensSettings lens = eye.Lens;
            lens.FarClipPlane = 1500f; // as far as the game's own camera, or the lake's mirror goes astray
            eye.Lens = lens;
            var control = capital.gameObject.AddComponent<CapitalIsle>();
            GameObject[] closed = Shut(places.closed, capital);
            Set(control, ("_joinManager", joinManager), ("_config", config), ("_look", look), ("_isle", isle.transform), ("_airborne", airborne.ToArray()), ("_closed", closed),
                ("_lookFrom", At(places.first_look.camera)), ("_lookAt", At(places.first_look.aim)), ("_lookWide", places.first_look.fov), ("_lookWhere", At(places.first_look.party)));

            // Roots A, B and C hold it at first; then B and C, drawn again for the next height; then C alone.
            string[][] holds = { new[] { "OC_HawserA_0", "OC_HawserB_0", "OC_HawserC_0" }, new[] { "OC_HawserB_1", "OC_HawserC_1" }, new[] { "OC_HawserC_2" } };
            var serialized = new SerializedObject(control);
            Fill(serialized.FindProperty("_holds"), holds.Length, (item, i) =>
                Fill(item.FindPropertyRelative("Models"), holds[i].Select(name => (Object)Put(All(places, name).Single(), capital)).ToArray()));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return control;
        }

        static GameObject[] Shut(Closed[] ways, Transform parent) => ways.Select(one =>
        {
            GameObject wall = Child($"Closed until {one.until}", parent, At(one.at), Quaternion.Euler(0f, one.yaw, 0f));
            wall.AddComponent<BoxCollider>().size = At(one.size);
            return wall;
        }).ToArray();

        static void Shadowless(GameObject part)
        {
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        // ---- The first root: the scales --------------------------------------------------------------------------------

        static void BuildScales(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, CapitalIsle isle, Material debris)
        {
            GameObject root = Child("Scales", capital, new Vector3(-48.4f, 13f, 55f));
            var scales = root.AddComponent<CapitalScales>();
            var pans = new List<Transform>();
            foreach (Placed one in All(places, "OC_Pan"))
            {
                GameObject pan = Put(one, root.transform);
                Mesh floor = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/OC_Pan.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
                MeshFilter drawn = pan.GetComponentInChildren<MeshFilter>();
                drawn.gameObject.AddComponent<MeshCollider>().sharedMesh = floor;
                pan.AddComponent<Rigidbody>().isKinematic = true;

                // Risen, it must not let anybody walk in under it.
                for (int i = 0; i < 24; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, i * 15f, 0f);
                    var skirt = Child("Skirt", pan.transform, pan.transform.position + turn * new Vector3(0f, -2.4f, places.scales.radius - 0.5f), turn).AddComponent<BoxCollider>();
                    skirt.size = new Vector3(places.scales.radius * 0.27f, 4f, 0.3f);
                }

                pans.Add(pan.transform);
            }

            Placed[] ropes = All(places, "OC_Rope"), hearts = All(places, "OC_KnotHeart");
            var knots = new List<ScaleKnot>();
            for (int i = 0; i < hearts.Length; i++)
            {
                Vector3 at = At(hearts[i].at);
                GameObject knot = Child($"Knot {i}", root.transform, at);
                Placed heart = hearts[i];
                GameObject beating = Put(heart, knot.transform);
                Shadowless(beating);
                Object[] strands = new[] { "OC_Strand0", "OC_Strand1", "OC_Strand2" }.SelectMany(name => All(places, name))
                    .Where(one => (At(one.at) - at).sqrMagnitude < 1f).OrderBy(one => one.yaw).Select(one => (Object)Put(one, knot.transform)).ToArray();
                // It is struck from the pan's rim.
                var reach = knot.AddComponent<BoxCollider>();
                reach.center = new Vector3(0f, -0.4f, -1.1f);
                reach.size = new Vector3(3f, 2.8f, 3.2f);
                var part = knot.AddComponent<ScaleKnot>();
                Set(part, ("_scales", scales), ("_pan", i), ("_strands", strands), ("_heart", beating.transform), ("_debrisMaterial", debris));
                knots.Add(part);
            }

            Enemy w = HighmarchFoeBuilder.Load().wayguard, t = AshforgeFoeBuilder.Load().slagtoad;
            Transform guards = new GameObject("Capital Guards").transform;
            var none = Array.Empty<(Enemy, float, float, float)>();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called, Func<float, float, Vector3> on) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, on, debris);
            Vector3 OnPan(float x, float z) => new Vector3(x, 13f, z);
            (Enemy raker, Enemy bell) = HookAndBell();
            Post("Terrace", new[] { (w, -51f, 34f, 170f), (t, -48f, 37f, 180f) }, new[] { (w, -44.6f, 33.4f, 190f) }, false, Land);
            Post("King's Square", new[] { (raker, 1.6f, 57.4f, 250f), (bell, -4.4f, 60f, 200f) }, new[] { (w, 3.4f, 50.6f, 270f) }, false, Land);
            Post("Scales", new[] { (t, -36f, 58f, 200f) }, new[] { (w, -61.4f, 58.6f, 170f), (w, -39.6f, 60f, 190f) }, false, OnPan);
            GuardPost west = Post("West Pan", new[] { (t, -61f, 58f, 160f) }, none, true, OnPan), east = Post("East Pan", new[] { (t, -35.6f, 58f, 200f) }, none, true, OnPan);
            Set(west, ("_floor", pans[0]));
            Set(east, ("_floor", pans[1]));

            Set(scales, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_pans", pans.Cast<Object>().ToArray()), ("_radius", places.scales.radius),
                ("_heavy", new Object[] { t.Config }), ("_more", new Object[] { west, east }), ("_shut", Shut(places.pans_closed, root.transform)));
            var serialized = new SerializedObject(scales);
            Fill(serialized.FindProperty("_ropes"), ropes.Length, (item, i) =>
            {
                item.FindPropertyRelative("Model").objectReferenceValue = Put(ropes[i], root.transform).transform;
                item.FindPropertyRelative("Pan").intValue = ropes[i].pan;
                item.FindPropertyRelative("Hold").vector3Value = At(ropes[i].hold);
                item.FindPropertyRelative("Length").floatValue = 10f;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static (Enemy raker, Enemy bell) HookAndBell() =>
            (AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Echo/Prefabs/Raker.prefab"), GreenwoodFoeBuilder.Load().tollbell);

        // ---- The second root: the runner on the round bridge -----------------------------------------------------------

        static AnimationClip GuardClip(string name) => WarFrontSceneBuilder.Clip(CharacterBuilder.AnimationsPath, name);

        /// <summary>What the lake's memories are made of.</summary>
        static Material Memory(string name, Color deep, Color bright, float alpha)
        {
            Material memory = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Memory", Folder);
            memory.SetColor("_Deep", deep);
            memory.SetColor("_Bright", bright);
            memory.SetColor("_Rim", new Color(0.95f, 0.88f, 1f));
            memory.SetFloat("_Alpha", alpha);
            memory.SetFloat("_RimStrength", 1.1f);
            EditorUtility.SetDirty(memory);
            return memory;
        }

        /// <summary>Somebody in the players' own shape, as the lake remembers them.</summary>
        static Animator Remembered(Transform holder, string material, Color deep, Color bright, float alpha)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CharacterBuilder.LoadModel(), holder);
            Material memory = Memory(material, deep, bright, alpha);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            return model.GetComponentInChildren<Animator>();
        }

        static void BuildRunner(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, CapitalIsle isle, Material debris)
        {
            Vector3 middle = At(places.ring.at);
            GameObject root = Child("Round Bridge", capital, middle);
            Object[] coils = new[] { "OC_Coil0", "OC_Coil1", "OC_Coil2" }.Select(name => (Object)Put(All(places, name).Single(), root.transform)).ToArray();
            GameObject body = Child("Runner", root.transform, middle + Vector3.right * places.ring.radius);
            Animator animator = Remembered(body.transform, "OC_runner", new Color(0.42f, 0.26f, 0.8f), new Color(0.74f, 0.58f, 1f), 0.82f);
            var struck = body.AddComponent<CapsuleCollider>();
            struck.isTrigger = true;
            struck.center = Vector3.up * 0.95f;
            struck.height = 1.9f;
            struck.radius = 0.55f;
            var tether = Child("Loose End", root.transform, middle).AddComponent<LineRenderer>();
            tether.positionCount = 22;
            tether.useWorldSpace = true;
            tether.widthCurve = new AnimationCurve(new Keyframe(0f, 0.34f), new Keyframe(0.8f, 0.2f), new Keyframe(1f, 0.1f));
            tether.sharedMaterial = Unshaded("OC_tether", new Color(0.74f, 0.62f, 0.9f), Folder);
            tether.shadowCastingMode = ShadowCastingMode.Off;

            Transform guards = GameObject.Find("Capital Guards").transform;
            (Enemy raker, Enemy bell) = HookAndBell();
            var none = Array.Empty<(Enemy, float, float, float)>();
            GuardPost first = PostGuard("Round Bridge", guards, joinManager, new[] { (raker, 60f, 88.6f, 200f) }, none, false, Land, debris);
            GuardPost later = PostGuard("Bridge Bell", guards, joinManager, new[] { (bell, 52f, 92.2f, 180f) }, none, true, Land, debris);

            var runner = root.AddComponent<BridgeRunner>();
            Set(runner, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_middle", middle), ("_radius", places.ring.radius), ("_half", places.ring.half),
                ("_coils", coils), ("_body", body.transform), ("_animator", animator), ("_wrist", Bone(animator.transform, "hand_l")), ("_tether", tether),
                ("_run", GuardClip("Sprint_Loop")), ("_jog", GuardClip("Jog_Fwd_Loop")), ("_breath", GuardClip("Guard_Idle")), ("_strike", GuardClip("Heavy")),
                ("_hit", GuardClip("Hit_Chest")), ("_air", GuardClip("Jump_Loop")), ("_held", GuardClip("Death01")), ("_guests", new Object[] { first, later }), ("_later", later),
                ("_debrisMaterial", debris), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()));
        }

        // ---- The third root: the hand ----------------------------------------------------------------------------------

        static HandPart Part(string name, Placed one, Transform parent, CapitalHand hand, int index, bool inTheWater, float high)
        {
            GameObject holder = Child($"{name} {index}", parent, At(one.at), Quaternion.Euler(0f, one.yaw, 0f));
            Model(one.name, holder.transform, Folder);
            GameObject heart = Child("Heart", holder.transform, At(one.at) + Vector3.up * high);
            Model("OC_KnotHeart", heart.transform, Folder);
            Shadowless(heart);
            if (inTheWater)
            {
                CapitalLayers.Move(holder, CapitalLayers.OnlyMirrored);
            }

            var part = holder.AddComponent<HandPart>();
            Set(part, ("_hand", hand), ("_index", index), ("_inTheWater", inTheWater), ("_heart", heart.transform));
            return part;
        }

        static void BuildHand(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, CapitalIsle isle, Material debris)
        {
            Vector3 well = At(places.hand.at);
            GameObject root = Child("Hand", capital, well);
            var hand = root.AddComponent<CapitalHand>();
            GameObject whole = Child("Fingers", root.transform, well);
            Object[] fingers = Enumerable.Range(0, ClutchedHand.Fingers).Select(i =>
            {
                GameObject finger = Put(All(places, $"OC_Finger{i}").Single(), whole.transform);
                foreach (MeshFilter lying in finger.GetComponentsInChildren<MeshFilter>())
                {
                    lying.gameObject.AddComponent<MeshCollider>().sharedMesh = lying.sharedMesh;
                }

                return (Object)finger.transform;
            }).ToArray();
            Put(All(places, "OC_Wrist").Single(), whole.transform);

            GameObject water = Child("In the Water", root.transform, well);
            Object[] pillars = All(places, "OC_NightPillar").Select((one, i) =>
            {
                HandPart part = Part("Pillar", one, water.transform, hand, i, true, 1.35f);
                var body = part.gameObject.AddComponent<CapsuleCollider>();
                body.center = Vector3.up * 3.6f;
                body.height = 7.2f;
                body.radius = 0.85f;
                return (Object)part;
            }).ToArray();
            Object[] rings = All(places, "OC_Ring").Select((one, i) =>
            {
                HandPart part = Part("Ring", one, root.transform, hand, i, false, 1f);
                var reach = part.gameObject.AddComponent<BoxCollider>();
                reach.isTrigger = true;
                reach.center = Vector3.up * 0.8f;
                reach.size = new Vector3(2.6f, 1.6f, 2.6f);
                return (Object)part;
            }).ToArray();

            // Fences run out from the well between two pillars, and a short piece shuts the way from the well to every pillar but the first.
            // They stand on its rim, so one has to be well inside before one turns (below), or one would stand before the gates in the water.
            var gates = new List<(Transform bars, int after)>();
            void Bars(string name, Vector3 at, float yaw, float wide, int after)
            {
                GameObject holder = Child(name, water.transform, at, Quaternion.Euler(0f, yaw, 0f));
                Model("OC_NightGate", holder.transform, Folder);
                holder.transform.localScale = new Vector3(wide / 11.6f, 1f, 1f);
                var body = holder.AddComponent<BoxCollider>();
                body.center = new Vector3(5.8f, 1.8f, 0f);
                body.size = new Vector3(11.6f, 3.6f, 0.36f);
                CapitalLayers.Move(holder, CapitalLayers.OnlyMirrored);
                gates.Add((holder.transform, after));
            }

            Placed[] fences = All(places, "OC_NightGate").OrderBy(one => one.after).ToArray();
            for (int i = 0; i < fences.Length; i++)
            {
                Bars($"Fence {i}", At(fences[i].at), fences[i].yaw, 11.6f, i + 1);
                if (i > 0)
                {
                    Vector3 from = At(fences[i - 1].at), way = At(fences[i].at) - from;
                    Bars($"Mouth {i}", from, Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg, way.magnitude, i);
                }
            }

            Enemy blade = FenlightFoeBuilder.Load().wakeblade;
            Transform guards = GameObject.Find("Capital Guards").transform;
            var none = Array.Empty<(Enemy, float, float, float)>();
            Vector3 OnWater(float x, float z) => new Vector3(x, 0f, z);
            GuardPost Post(string name, float x, float z, float yaw, bool called) => PostGuard(name, guards, joinManager, new[] { (blade, x, z, yaw) }, none, called, OnWater, debris);
            Object[] posts = { Post("Hand", -3f, 122.6f, 160f, false), Post("Hand Second", 3.4f, 122.4f, 200f, true), Post("Hand Third", -9f, 115.4f, 90f, true) };

            Set(hand, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_well", well), ("_radius", places.hand.well * 0.55f), ("_pillars", pillars), ("_rings", rings),
                ("_fingers", fingers), ("_whole", whole.transform), ("_guards", posts), ("_debrisMaterial", debris));
            var serialized = new SerializedObject(hand);
            Fill(serialized.FindProperty("_gates"), gates.Count, (item, i) =>
            {
                item.FindPropertyRelative("Bars").objectReferenceValue = gates[i].bars;
                item.FindPropertyRelative("After").intValue = gates[i].after;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The night walk --------------------------------------------------------------------------------------------

        static readonly Color IvoryDeep = new Color(0.45f, 0.34f, 0.7f), IvoryBright = new Color(0.98f, 0.93f, 1f);

        /// <summary>Somebody of that night. <paramref name="dark"/>: the one with the lamp, taller, whose face one never sees.</summary>
        static NightFigure Figure(string name, Transform parent, Vector3 at, float yaw, bool dark, float alpha, bool lamp)
        {
            GameObject holder = Child(name, parent, at, Quaternion.Euler(0f, yaw, 0f));
            GameObject body = Child("Body", holder.transform, at, holder.transform.rotation);
            Animator animator = dark
                ? Remembered(body.transform, "OC_other", new Color(0.05f, 0.03f, 0.13f), new Color(0.24f, 0.17f, 0.42f), alpha)
                : Remembered(body.transform, "OC_ivory", IvoryDeep, IvoryBright, alpha);
            body.transform.localScale = Vector3.one * (dark ? 1.28f : 1f);
            Renderer sword = animator.GetComponentsInChildren<Renderer>(true).FirstOrDefault(part => part.name == "Greatsword");
            GameObject flame = null;
            if (lamp)
            {
                Transform hand = Bone(animator.transform, "hand_l");
                flame = Child("Lamp", hand, hand.position - Vector3.up * 0.22f);
                Model("OC_Flame", flame.transform, Folder);
                Shadowless(flame);
            }

            var figure = holder.AddComponent<NightFigure>();
            Set(figure, ("_animator", animator), ("_alpha", alpha));
            if (sword != null)
            {
                Set(figure, ("_sword", sword.gameObject));
            }

            if (flame != null)
            {
                Set(figure, ("_lamp", flame));
            }

            return figure;
        }

        /// <summary>One of the townspeople of the other stages, as a memory.</summary>
        static NightFigure Townsman(string folder, string name, string clips, string clip, Transform parent, Vector3 at, float yaw)
        {
            GameObject holder = Child(name, parent, at, Quaternion.Euler(0f, yaw, 0f));
            Animator animator = WarFrontSceneBuilder.PlacePerson(folder, name, holder.transform, Vector3.zero, false, WarFrontSceneBuilder.Clip(clips, clip));
            Material memory = Memory("OC_ivory_town", IvoryDeep, IvoryBright, 0.66f);
            foreach (Renderer part in animator.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
            }

            var figure = holder.AddComponent<NightFigure>();
            Set(figure, ("_animator", animator), ("_alpha", 0.66f));
            return figure;
        }

        static void BuildNight(Places places, Transform capital, PlayerJoinManager joinManager, CapitalIsle isle)
        {
            Vector3 tree = At(places.night[0].at), street = At(places.night[1].at), post = At(places.night[2].at);
            Transform root = Child("Night Walk", capital, tree).transform;

            // Feet to feet with each of the players; only the water shows them.
            Object[] others = Enumerable.Range(0, 2).Select(i =>
            {
                NightFigure other = Figure($"Other {i}", root, tree, 0f, true, 0.96f, true);
                CapitalLayers.Move(other.gameObject, CapitalLayers.OnlyMirrored);
                return (Object)other;
            }).ToArray();

            Material ivory = AwakeningSceneBuilder.MemoryMaterial();
            var duel = TutorialStretchBuilder.BuildMemoryPair(root, ivory);

            // Down the street, right through them, and on the way they came.
            var road = new[] { street + new Vector3(5.6f, 0f, 9f), street + new Vector3(1f, 0f, 2f), street + new Vector3(-6f, 0f, -4.6f), street + new Vector3(-14f, 0f, -9f) };
            NightFigure runner = Figure("Runner", root, road[0], 200f, true, 0.9f, true);
            var windows = new List<Object>();
            for (int i = 0; i < 14; i++)
            {
                // In the water, on both sides of the way, in the walls that aren't there above.
                Vector3 along = Vector3.Lerp(road[0], road[3], (i / 2 + 0.5f) / 7f);
                Vector3 aside = Quaternion.Euler(0f, 90f, 0f) * (road[3] - road[0]).normalized * (i % 2 == 0 ? 5.4f : -5.4f);
                GameObject window = Child($"Window {i}", root, along + aside + Vector3.up * (2.2f + i * 7 % 3 * 1.2f));
                Model("OC_Flame", window.transform, Folder);
                window.transform.localScale = Vector3.one * 2.6f;
                Shadowless(window);
                CapitalLayers.Move(window, CapitalLayers.OnlyMirrored);
                windows.Add(window);
            }

            const string residents = "Assets/Echo/Art/Characters/Residents", valley = "Assets/Echo/Art/Characters/ValleyPeople";
            NightFigure porter = Townsman(residents, "Porter", $"{residents}/Resident_Animations.fbx", "PorterHail", root, street + new Vector3(4.8f, 0f, -1f), 238f);
            NightFigure kite = Townsman(valley, "KiteMaker", $"{valley}/People_Animations.fbx", "KiteMaker_HoldOut", root, street + new Vector3(-5.2f, 0f, 1.8f), 232f);

            Vector3 from = post + new Vector3(3.6f, 0f, 6.2f);
            NightFigure guard = Figure("Sleeping Guard", root, post + new Vector3(0f, 0f, 1.4f), 200f, false, 0.8f, false);
            NightFigure visitor = Figure("Visitor", root, from, 200f, true, 0.92f, true);
            NightFigure pale = Figure("Pale One", root, post + new Vector3(-2.6f, 0f, 4.6f), 10f, false, 0.8f, false);
            Vector3 left = guard.transform.position + (from - guard.transform.position).normalized * 0.8f;
            GameObject lamp = Child("Lamp Left There", root, new Vector3(left.x, 0.12f, left.z));
            Model("OC_Flame", lamp.transform, Folder);
            Shadowless(lamp);

            var night = root.gameObject.AddComponent<NightWalk>();
            Set(night, ("_joinManager", joinManager), ("_isle", isle), ("_others", others), ("_stand", GuardClip("Guard_Idle")), ("_walk", GuardClip("Walk_Loop")),
                ("_jog", GuardClip("Jog_Fwd_Loop")), ("_sprint", GuardClip("Sprint_Loop")), ("_duel", duel), ("_duelAt", tree + new Vector3(0f, 0f, 1.5f)), ("_duelYaw", 180f),
                ("_runner", runner), ("_road", road), ("_windows", windows.ToArray()), ("_people", new Object[] { porter, kite }),
                ("_pointing", new Object[] { WarFrontSceneBuilder.Clip($"{residents}/Resident_Animations.fbx", "PorterHail"), WarFrontSceneBuilder.Clip($"{valley}/People_Animations.fbx", "KiteMaker_HoldOut") }),
                ("_guard", guard), ("_visitor", visitor), ("_pale", pale), ("_comesFrom", from), ("_lampLeft", lamp), ("_reach", GuardClip("Hit_Chest")));
        }

        static Transform Bone(Transform body, string name)
        {
            return body.GetComponentsInChildren<Transform>().FirstOrDefault(one => one.name == name) ?? throw new InvalidOperationException($"{body.name} has no bone called {name}.");
        }

        // ---- The hall ------------------------------------------------------------------------------------------------------

        static void BuildHall(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, CapitalChoice choice)
        {
            Vector3 middle = At(places.arena.at);
            GameObject root = Child("Hall", capital, middle);
            Transform isle = capital.Find("Isle");

            // The isle's own flames burn on its broken wall and pillars. The Keeper's lamps take their places when he comes; his last one is nearest to the hook.
            Transform[] flames = isle.Cast<Transform>().Where(one => one.name == "Flame" && (one.position - middle).sqrMagnitude < 21f * 21f).ToArray();
            Vector3 hook = At(places.hook);
            int last = Enumerable.Range(0, flames.Length).OrderBy(i => (flames[i].position - hook).sqrMagnitude).First();
            var keeper = LanternKeeperBuilder.Place(root.transform, middle, places.arena.radius, flames.Select(one => one.position).ToArray(), last);

            // Golden bars across an opening, in the south so low that they hide nobody; what stops anybody is higher.
            Transform Bars(string name, Vector3 at, float wide, float high)
            {
                GameObject holder = Child(name, isle, at - new Vector3(wide / 2f, 0f, 0f));
                Transform low = Child("Low", holder.transform, holder.transform.position).transform;
                Model("OC_NightGate", low, Folder);
                low.localScale = new Vector3(1f, high, 1f);
                holder.transform.localScale = new Vector3(wide / 11.6f, 1f, 1f);
                var body = holder.AddComponent<BoxCollider>();
                body.center = new Vector3(5.8f, 2f, 0f);
                body.size = new Vector3(11.6f, 4f, 0.36f);
                return holder.transform;
            }

            Set(root.AddComponent<CapitalHall>(), ("_joinManager", joinManager), ("_config", config), ("_choice", choice), ("_rig", Object.FindAnyObjectByType<SharedCameraRig>()),
                ("_look", capital.Find("Look").GetComponent<CapitalLook>()), ("_crown", isle.Find("Crown")),
                ("_double", DoubleBuilder.Place(root.transform, middle, places.arena.radius)), ("_keeper", keeper), ("_flames", flames.Select(one => (Object)one.gameObject).ToArray()),
                ("_back", Bars("Way Back", new Vector3(0f, 1f, 180.2f), 7.8f, 0.2f)), ("_ahead", Bars("Way Up", new Vector3(0f, 1f, 215.9f), 10.8f, 0.5f)));
        }

        // ---- The last choice -------------------------------------------------------------------------------------------

        static CapitalChoice BuildChoice(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, Material debris)
        {
            GameObject root = Child("Last Choice", capital, At(places.choice.crown));
            Material light = MillToSaltcoastBuilder.ModelMaterial("OC_ring_of_light", "Universal Render Pipeline/Particles/Unlit", Folder);
            light.SetColor("_BaseColor", new Color(1.6f, 1.6f, 1.6f));
            var sides = new List<Object>();
            var breath = new List<Object>();
            var lights = new List<Object>();
            foreach ((string name, float[] at, Color color, Vector3 blow) in new[]
            {
                ("Hold On", places.choice.hold_on, new Color(1f, 0.8f, 0.38f), new Vector3(0f, 0.7f, 0f)),
                ("Let Go", places.choice.let_go, new Color(1f, 0.97f, 0.92f), new Vector3(1.5f, 0.25f, -0.5f)),
            })
            {
                GameObject place = Child(name, root.transform, At(at));
                ParticleSystem air = HighmarchSceneBuilder.Flakes($"{name} Air", place.transform, 0f, new ParticleSystem.MinMaxCurve(0.05f, 0.13f),
                    new ParticleSystem.MinMaxCurve(blow.x * 0.6f, blow.x * 1.3f + 0.05f), new ParticleSystem.MinMaxCurve(blow.y * 0.6f, blow.y * 1.4f));
                air.transform.localPosition = new Vector3(0f, 1.4f, 1.4f);
                ParticleSystem.MainModule main = air.main;
                main.prewarm = false;
                main.startLifetime = 3.6f;
                main.startColor = color;
                ParticleSystem.ShapeModule shape = air.shape;
                shape.scale = new Vector3(8f, 2.4f, 7f);
                var lamp = Child($"{name} Light", place.transform, place.transform.position + new Vector3(0f, 3f, 1f)).AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 13f;
                lamp.color = color;
                lamp.intensity = 0f;
                sides.Add(place.transform);
                breath.Add(air);
                lights.Add(lamp);
            }

            var choice = root.AddComponent<CapitalChoice>();
            Set(choice, ("_joinManager", joinManager), ("_config", config), ("_travel", JourneyBuilder.TravelTo(Echo.Menus.SceneNames.OldCapital)), ("_debrisMaterial", debris),
                ("_ringMaterial", light), ("_places", sides.ToArray()), ("_breath", breath.ToArray()), ("_lights", lights.ToArray()),
                ("_crown", capital.GetComponentsInChildren<Transform>().Single(part => part.name == "Crown").gameObject));
            return choice;
        }
    }
}
