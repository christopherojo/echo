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
            Places places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            string[] modules = Import(places);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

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

        static string[] Import(Places places)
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
                ["OC_glow"] = Unshaded("OC_glow", new Color(1.5f, 1.45f, 1.8f), Folder),
                ["OC_gold"] = Unshaded("OC_gold", new Color(0.98f, 1.02f, 1.3f), Folder), // worn thin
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

            // The worst of the lost lands (the owner's N218): pale, cold and dead, with hardly a colour left. Only what still holds on,
            // the roots, keeps some of its violet. The ground stays the darker: the pale guards have to stand out from it.
            materials["OC_painted"].SetColor("_Albedo", new Color(1.04f, 1.04f, 1.08f));
            materials["OC_far"].SetColor("_Albedo", new Color(1f, 1f, 1.05f));
            ground.SetColor("_Albedo", new Color(0.86f, 0.87f, 0.92f));
            // One thing is alive: the young tree at the choice, and the grass around it.
            Vector3 tree = At(places.choice.let_go) + new Vector3(0f, 2.4f, 2.6f);
            var living = new Vector4(tree.x, tree.y, tree.z, 10f);
            foreach ((string name, float faded) in new[] { ("OC_painted", 0.86f), ("OC_far", 0.8f), ("OC_leafy", 0.88f), ("OC_cloth", 0.6f), ("OC_soft", 0.45f), ("OC_unseen", 0.86f) })
            {
                materials[name].SetFloat("_Faded", faded);
                materials[name].SetVector("_Living", living);
            }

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
            water.SetFloat("_Mirror", 0.66f); // any clearer, and nobody sees where the water is
            water.SetFloat("_Ripple", 0.16f);
            water.SetColor("_MirrorTone", new Color(0.74f, 0.66f, 0.92f));
            water.SetFloat("_ShadowTint", 0.92f);
            return water;
        }

        /// <summary>Where one walks on it, it is brighter and mirrors less: a pane of light one can stand on.</summary>
        static Material Glass()
        {
            Material glass = MillToSaltcoastBuilder.ModelMaterial("OC_glass", "Echo/Water", Folder);
            glass.CopyPropertiesFromMaterial(Water());
            glass.SetFloat("_Mirror", 0.44f);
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
            Rest("Spur", 36.4f, 56f, 1);
            Rest("Square", -22f, 55.2f, 1); // in the middle of the bridge to the scales, away from its edges
            RestAt("Hall", OnLand(0f, 177.6f, "Capital"), 3); // on the steps: whoever comes back walks in when they are ready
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
            CapitalIsle isle = BuildIsle(places, capital, land, joinManager, config, debris);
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

            // The bridge that breaks off at the first look: its rails run on past its last boards, and one could walk out between them and down
            // onto land that nobody was meant to reach. Golden bars stand before the break, and nobody gets through above them either.
            GameObject broken = Child("Broken End", capital, new Vector3(-3.6f, 20f, 14.9f));
            Transform low = Child("Low", broken.transform, broken.transform.position).transform;
            Model("OC_NightGate", low, Folder);
            broken.transform.localScale = new Vector3(7.2f / 11.6f, 1f, 1f);
            low.localScale = new Vector3(1f, 0.34f, 1f);
            var stops = Child("Closed for Good", capital, new Vector3(0f, 22f, 14.9f)).AddComponent<BoxCollider>();
            stops.size = new Vector3(8f, 12f, 0.3f);

            // Whoever goes over an edge falls into the lake, and never far enough to land on it: only its floor by the hand can be walked on.
            var falls = ArenaSceneBuilder.LoadOrCreateAsset<ValleyConfig>("Assets/Echo/Config/OldCapitalFalls.asset");
            Set(Child("Lake", capital, SpawnPosition).AddComponent<ValleyDeep>(), ("_joinManager", joinManager), ("_config", falls), ("_water", -1.2f),
                ("_from", new[] { new Vector3(-90f, -20f, 20f), new Vector3(-14f, -20f, 6f) }), ("_to", new[] { new Vector3(-26f, 8f, 80f), new Vector3(20f, 16f, 40f) }));
            BuildWays(capital, joinManager, isle);
            BuildGuests(capital, joinManager, isle, debris);
        }

        /// <summary>
        /// Who isn't part of a job: on every stretch between two of them stand echoes of one place they have come through, and those of the jobs
        /// belong to another one each. Coast, forest, frost, embers, salt, the round bridge's mixture, valley, dusk; and over the lake one of each.
        /// Two or three kinds at once, more only for two players, and never where the camera looks away (<see cref="CapitalLook"/>).
        /// For two a few more come at the terrace, on the pans, on the shore and over the lake when the first are nearly beaten: one of each of
        /// other regions (N147, N194, N199; <see cref="SecondWave"/>).
        /// </summary>
        static void BuildGuests(Transform capital, PlayerJoinManager joinManager, CapitalIsle isle, Material debris)
        {
            (Enemy ramkin, Enemy wayguard, Enemy rimebell) = HighmarchFoeBuilder.Load();
            (Enemy cinderfin, Enemy hookhand, Enemy slagtoad) = AshforgeFoeBuilder.Load();
            (Enemy wakeblade, Enemy snuffwing, Enemy falselight) = FenlightFoeBuilder.Load();
            (Enemy stumplash, Enemy leafwing, Enemy tollbell) = GreenwoodFoeBuilder.Load();
            (Enemy raker, Enemy skate, Enemy crab, Enemy spitter, Enemy lunger) = PansFoeBuilder.Load();
            (Enemy gleaner, Enemy snarebloom, Enemy pipback) = LostValleyFoeBuilder.Load();
            Transform guards = GameObject.Find("Capital Guards").transform;
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, Func<float, float, Vector3> on) =>
                PostGuard(name, guards, joinManager, always, forTwo, false, on, debris);

            GuardPost first = Post("Forecourt", new[] { (lunger, -2.4f, -1f, 170f), (crab, 1f, -2.4f, 180f) }, new[] { (lunger, -4f, -3.4f, 150f), (crab, -1f, 1f, 180f) }, Land);
            Post("Way Down", new[] { (stumplash, -26f, -1f, 110f), (leafwing, -22f, -2.4f, 95f) }, new[] { (leafwing, -29.6f, 1.6f, 120f) }, Land);
            Post("Terrace", new[] { (wayguard, -51f, 34f, 170f), (ramkin, -45.6f, 31f, 180f) }, new[] { (rimebell, -47.5f, 36.4f, 185f), (ramkin, -52.6f, 30.4f, 160f), (wayguard, -44.6f, 33.4f, 190f) }, Land);
            Post("King's Square", new[] { (raker, 1.6f, 57.4f, 250f), (skate, -2f, 52f, 270f) }, new[] { (crab, 4.6f, 56f, 250f), (skate, 3.4f, 50.6f, 270f), (raker, -2f, 57f, 240f) }, Land);
            Post("Shore", new[] { (gleaner, 28f, 106.6f, 40f), (pipback, 24f, 109.8f, 50f) }, new[] { (pipback, 32.6f, 102.4f, 35f) }, Land);
            Post("Lake", new[] { (cinderfin, -8.4f, 139.6f, 160f), (ramkin, -11.4f, 141f, 150f) }, new[] { (wakeblade, -5.6f, 137.6f, 165f) }, (x, z) => new Vector3(x, 0f, z));
            Set(isle, ("_lookAfter", first), ("_lookNear", 14f));

            GuardPost Named(string name) => guards.Find($"{name} Guard").GetComponent<GuardPost>();

            // Up the way from where one comes, and all on ground that has been measured (OldCapitalLand.blend).
            void Second(string after, string[] beside, Func<float, float, Vector3> on, params (string name, Transform floor, (Enemy, float x, float z, float)[] foes)[] groups)
            {
                GuardPost[] posts = groups.Select(group =>
                {
                    GuardPost post = PostGuard(group.name, guards, joinManager, Array.Empty<(Enemy, float, float, float)>(), group.foes, true, on, debris);
                    if (group.floor != null)
                    {
                        Set(post, ("_floor", group.floor)); // a pan goes up and down with them
                    }

                    return post;
                }).ToArray();
                Set(Child($"{after} Second Wave", guards, posts[0].transform.position).AddComponent<SecondWave>(), ("_joinManager", joinManager), ("_after", Named(after)),
                    ("_beside", beside.Select(name => (Object)Named(name)).ToArray()), ("_second", posts.Cast<Object>().ToArray()),
                    ("_places", groups.SelectMany(group => group.foes).Select(foe => on(foe.x, foe.z)).ToArray()));
            }

            Vector3 OnPan(float x, float z) => new Vector3(x, 13f, z);
            Vector3 OnLake(float x, float z) => new Vector3(x, 0f, z);
            Transform Pan(string name) => (Transform)new SerializedObject(Named(name)).FindProperty("_floor").objectReferenceValue;
            string[] hand = { "Hand", "Hand Second", "Hand Third", "Hand Fourth", "Hand Fifth" };
            Second("Terrace", new[] { "Scales" }, Land, ("Terrace Second", null, new[] { (cinderfin, -54.4f, 36f, 165f), (raker, -49.4f, 39.4f, 180f), (gleaner, -43.4f, 37f, 200f) }));
            Second("Scales", new[] { "West Pan", "East Pan" }, OnPan, ("West Pan Second", Pan("West Pan"), new[] { (ramkin, -62.2f, 59.8f, 160f), (crab, -56.4f, 60.4f, 190f) }),
                ("East Pan Second", Pan("East Pan"), new[] { (stumplash, -40.2f, 60.2f, 170f), (pipback, -34.4f, 59.8f, 200f) }));
            Second("Shore", hand, Land, ("Shore Second", null, new[] { (hookhand, 18.6f, 112.8f, 55f), (leafwing, 15.4f, 113.8f, 60f), (crab, 17f, 115.2f, 50f) }));
            Second("Lake", Array.Empty<string>(), OnLake, ("Lake Second", null, new[] { (lunger, -14f, 143f, 130f), (stumplash, -16.6f, 142.8f, 120f), (pipback, -15.6f, 145f, 130f) }));

            string[][] at = { new[] { "Terrace", "Terrace Second", "Scales", "West Pan", "East Pan", "West Pan Second", "East Pan Second" }, new[] { "Round Bridge", "Bridge Bell" }, hand };
            var serialized = new SerializedObject(isle);
            for (int i = 0; i < at.Length; i++)
            {
                SerializedProperty hold = serialized.FindProperty("_holds").GetArrayElementAtIndex(i);
                Fill(hold.FindPropertyRelative("Guests"), at[i].Select(name => (Object)Named(name)).ToArray());
                GuardPost next = Named(new[] { "King's Square", "Shore", "Lake" }[i]);
                Fill(hold.FindPropertyRelative("Next"), new Object[] { next });
                next.gameObject.SetActive(false); // and with it, whoever comes second there
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            var dress = guards.gameObject.AddComponent<EchoDress>();
            Set(dress, ("_posts", guards.GetComponentsInChildren<GuardPost>(true).Cast<Object>().ToArray()));
            (Enemy[] foes, Color edge, ParticleSystem motes)[] regions =
            {
                // The coast's drops, the pass's snow, the forge's embers, the wood's leaves, the lamps' sparks, the valley's petals.
                (new[] { raker, skate, crab, spitter, lunger }, new Color(0.45f, 1.75f, 1.75f), Motes("Drops", guards, new Color(0.75f, 1f, 1f), 0.05f, -0.2f, 1.1f, 0.1f, 0.7f, false)),
                (new[] { ramkin, wayguard, rimebell }, new Color(0.95f, 1.5f, 2.3f), Motes("Snow", guards, Color.white, 0.08f, -0.45f, 0f, 0.3f, 1.6f, false)),
                (new[] { cinderfin, hookhand, slagtoad }, new Color(2.3f, 0.95f, 0.35f), Motes("Embers", guards, new Color(1f, 0.5f, 0.14f), 0.06f, 1.1f, 0f, 0.35f, 1.1f, false)),
                (new[] { stumplash, leafwing, tollbell }, new Color(0.8f, 1.85f, 0.5f), Motes("Leaves", guards, new Color(0.5f, 0.78f, 0.3f), 0.11f, -0.55f, 0f, 0.6f, 1.7f, true)),
                (new[] { wakeblade, snuffwing, falselight }, new Color(2f, 1.65f, 0.5f), Motes("Sparks", guards, new Color(1f, 0.88f, 0.45f), 0.09f, 0.08f, 0f, 0.7f, 1.4f, false)),
                (new[] { gleaner, snarebloom, pipback }, new Color(2.1f, 0.7f, 1.45f), Motes("Petals", guards, new Color(1f, 0.55f, 0.76f), 0.11f, 0.3f, 0f, 0.6f, 1.7f, true)),
            };
            var dressed = new SerializedObject(dress);
            Fill(dressed.FindProperty("_regions"), regions.Length, (item, i) =>
            {
                Fill(item.FindPropertyRelative("Foes"), regions[i].foes.Cast<Object>().ToArray());
                item.FindPropertyRelative("Edge").colorValue = regions[i].edge;
                item.FindPropertyRelative("Motes").objectReferenceValue = regions[i].motes;
            });
            dressed.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>What a region's foes carry about them. It is strewn by <see cref="EchoDress"/>.</summary>
        /// <param name="rises">Up, or down if less than nothing (m/s).</param>
        /// <param name="sheets">Small turning sheets, like leaves; otherwise soft points.</param>
        static ParticleSystem Motes(string name, Transform parent, Color color, float size, float rises, float gravity, float sways, float lives, bool sheets)
        {
            var motes = Child(name, parent, Vector3.zero).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lives * 0.7f, lives * 1.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            ParticleSystem.EmissionModule emission = motes.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = motes.shape;
            shape.enabled = false;
            ParticleSystem.VelocityOverLifetimeModule way = motes.velocityOverLifetime;
            way.enabled = true;
            way.space = ParticleSystemSimulationSpace.World;
            way.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            way.y = new ParticleSystem.MinMaxCurve(rises * 0.7f, rises * 1.3f);
            way.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            ParticleSystem.NoiseModule noise = motes.noise;
            noise.enabled = true;
            noise.strength = sways;
            noise.frequency = 0.6f;
            ParticleSystem.SizeOverLifetimeModule fades = motes.sizeOverLifetime;
            fades.enabled = true;
            fades.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            if (sheets)
            {
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                ParticleSystem.RotationOverLifetimeModule turns = motes.rotationOverLifetime;
                turns.enabled = true;
                turns.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            }

            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sheets ? TutorialStretchBuilder.PetalMaterial() : AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/HighmarchLand/HM_flake.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return motes;
        }

        static CapitalIsle BuildIsle(Places places, Transform capital, Transform land, PlayerJoinManager joinManager, CapitalConfig config, Material debris)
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
                    else if (name == "OC_Crown")
                    {
                        LanternKeeperBuilder.Gild(part);
                    }
                }
            }

            var look = Child("Look", capital, SpawnPosition).AddComponent<CinemachineCamera>().gameObject.AddComponent<CapitalLook>();
            var eye = look.GetComponent<CinemachineCamera>();
            LensSettings lens = eye.Lens;
            lens.FarClipPlane = 1500f; // as far as the game's own camera, or the lake's mirror goes astray
            eye.Lens = lens;
            Set(look, ("_joinManager", joinManager));
            // The lake where a root strikes it.
            var fall = Child("Root Fall", capital, Vector3.zero).AddComponent<RootFall>();
            Set(fall, ("_config", config), ("_water", Water()), ("_foam", Unshaded("OC_foam", new Color(1.05f, 1f, 1.15f), Folder)), ("_debrisMaterial", debris));
            var control = capital.gameObject.AddComponent<CapitalIsle>();
            GameObject[] closed = Shut(places.closed, capital);
            Set(control, ("_joinManager", joinManager), ("_config", config), ("_look", look), ("_fall", fall), ("_debrisMaterial", debris), ("_isle", isle.transform), ("_airborne", airborne.ToArray()), ("_closed", closed),
                ("_lookFrom", At(places.first_look.camera)), ("_lookAt", At(places.first_look.aim)), ("_lookWide", places.first_look.fov), ("_lookWhere", At(places.first_look.party)));

            // Roots A, B and C hold it at first; then B and C, drawn again for the next height; then C alone.
            string[][] holds = { new[] { "OC_HawserA_0", "OC_HawserB_0", "OC_HawserC_0" }, new[] { "OC_HawserB_1", "OC_HawserC_1" }, new[] { "OC_HawserC_2" } };
            var serialized = new SerializedObject(control);
            Fill(serialized.FindProperty("_holds"), holds.Length, (item, i) =>
            {
                GameObject[] models = holds[i].Select(name => Put(All(places, name).Single(), capital)).ToArray();
                Fill(item.FindPropertyRelative("Models"), models.Cast<Object>().ToArray());
                Vector3[] line = Underside(models[0]);
                Fill(item.FindPropertyRelative("Line"), line.Length, (point, k) => point.vector3Value = line[k]);
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return control;
        }

        /// <summary>Along a root from the south to the north, every so often the lowest it hangs there: there it strikes the lake first.</summary>
        static Vector3[] Underside(GameObject root)
        {
            Vector3[] points = root.GetComponentsInChildren<MeshFilter>().SelectMany(part => part.sharedMesh.vertices.Select(part.transform.TransformPoint)).ToArray();
            float from = points.Min(point => point.z), to = points.Max(point => point.z);
            int parts = Mathf.Clamp(Mathf.RoundToInt((to - from) / 15f), 4, 9);
            return points.GroupBy(point => Mathf.Min(parts - 1, (int)((point.z - from) / (to - from) * parts)))
                .Select(piece => new Vector3(piece.Average(point => point.x), piece.Min(point => point.y), piece.Average(point => point.z))).OrderBy(point => point.z).ToArray();
        }

        /// <summary>The way to each job as lights run along it: from the start to the scales, on to the round bridge, to the hand, and over the lake to the hall.</summary>
        static void BuildWays(Transform capital, PlayerJoinManager joinManager, CapitalIsle isle)
        {
            (Vector3 look, Vector3[] path)[] all =
            {
                (new Vector3(-15f, 19f, -4.4f), new[]
                {
                    new Vector3(4f, 21f, -29f), new Vector3(3f, 20.8f, -20f), new Vector3(0f, 20.3f, -12f), new Vector3(-2f, 20f, -5f), new Vector3(-7f, 20f, -3.4f),
                    new Vector3(-11.2f, 19.8f, -4f), new Vector3(-15f, 18.9f, -4.4f), new Vector3(-24f, 17.4f, -2f), new Vector3(-32.6f, 15.8f, 4f), new Vector3(-39.6f, 14.3f, 11.6f),
                    new Vector3(-45f, 13f, 20f), new Vector3(-49.4f, 13f, 30f), new Vector3(-52f, 13f, 38f),
                }),
                (new Vector3(-14f, 12.2f, 54.8f), new[]
                {
                    new Vector3(-57f, 13f, 55f), new Vector3(-48.4f, 13.1f, 55f), new Vector3(-37.4f, 13f, 55f), new Vector3(-27.2f, 13f, 54.6f), new Vector3(-21f, 12.7f, 55.4f), new Vector3(-14f, 12.2f, 54.8f), new Vector3(-9f, 12f, 54f),
                    new Vector3(0f, 12f, 50f), new Vector3(9f, 12f, 52.4f), new Vector3(13.2f, 12f, 51.2f), new Vector3(19.8f, 10f, 50.6f), new Vector3(26.6f, 7.6f, 52.2f),
                    new Vector3(32f, 7.6f, 55.6f), new Vector3(39.4f, 7.6f, 63f), new Vector3(41f, 7.5f, 65.4f), new Vector3(43f, 6.5f, 68.9f), new Vector3(44.4f, 6.5f, 71.2f),
                }),
                (new Vector3(36f, 5f, 98f), new[]
                {
                    new Vector3(43f, 6.5f, 88.6f), new Vector3(40.8f, 6.5f, 91.4f), new Vector3(38.4f, 5.9f, 94.6f), new Vector3(33.6f, 4.2f, 101f), new Vector3(28f, 2.3f, 107f),
                    new Vector3(21.6f, 0.9f, 111.6f), new Vector3(16.6f, 0.12f, 114.3f), new Vector3(13f, 0.12f, 115.6f), new Vector3(3f, 0f, 118f),
                }),
                (new Vector3(-10f, 0f, 140f), new[]
                {
                    new Vector3(0f, 0f, 121f), new Vector3(-3.5f, 0f, 131f), new Vector3(-20.6f, 0f, 149f), new Vector3(1f, 0f, 161.6f), new Vector3(14.8f, 0f, 168.6f),
                    new Vector3(2.8f, 0.1f, 175.2f), new Vector3(0f, 1f, 180f),
                }),
            };
            var ways = Child("Ways", capital, SpawnPosition).AddComponent<CapitalWays>();
            Set(ways, ("_joinManager", joinManager), ("_isle", isle), ("_light", LanternKeeperBuilder.Light()));
            var serialized = new SerializedObject(ways);
            Fill(serialized.FindProperty("_ways"), all.Length, (item, i) =>
            {
                item.FindPropertyRelative("Look").vector3Value = all[i].look;
                Fill(item.FindPropertyRelative("Path"), all[i].path.Length, (point, k) => point.vector3Value = all[i].path[k] + Vector3.up * 0.55f);
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A heart that beats while it can be struck, and the root round it.</summary>
        static RootHeart Beats(GameObject on, Transform heart, IEnumerable<Transform> root, float wide)
        {
            var beats = on.AddComponent<RootHeart>();
            Set(beats, ("_heart", heart), ("_root", root.Cast<Object>().ToArray()), ("_light", LanternKeeperBuilder.Light()), ("_wide", wide));
            return beats;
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
                pan.AddComponent<Rigidbody>().isKinematic = true;
                // One walks on a smooth round floor and not on the slabs that are drawn: in their joints, and on the knobs that the ropes hold,
                // one got stuck. It goes down far enough that nobody walks in under a risen pan.
                Floor(Model("OC_PanFloor", pan.transform, Folder).transform);
                pans.Add(pan.transform);
            }

            PanBridge bridge = BuildPanBridge(root.transform, pans[0], debris);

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
                Set(part, ("_scales", scales), ("_pan", i), ("_strands", strands), ("_heart", beating.transform), ("_debrisMaterial", debris),
                    ("_beats", Beats(knot, beating.transform, strands.Select(strand => ((GameObject)strand).transform), 4.6f)));
                knots.Add(part);
            }

            // Embers here: whoever comes along with something heavy is welcome on the other pan. Each fight is another mix, so that two have to
            // share it out. Never more than four at once (GuardPost); the rest rise when some have fallen.
            (Enemy cinderfin, Enemy hookhand, Enemy t) = AshforgeFoeBuilder.Load();
            Transform guards = new GameObject("Capital Guards").transform;
            var none = Array.Empty<(Enemy, float, float, float)>();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, (x, z) => new Vector3(x, 13f, z), debris);
            Post("Scales", new[] { (t, -36f, 58f, 200f) }, new[] { (cinderfin, -61.4f, 58.6f, 170f), (hookhand, -39.6f, 60f, 190f), (t, -57f, 59f, 170f) }, false);
            GuardPost west = Post("West Pan", new[] { (t, -61f, 58f, 160f) }, none, true), east = Post("East Pan", new[] { (t, -35.6f, 58f, 200f) }, none, true);
            Set(west, ("_floor", pans[0]));
            Set(east, ("_floor", pans[1]));

            Set(scales, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_pans", pans.Cast<Object>().ToArray()), ("_radius", places.scales.radius),
                ("_heavy", new Object[] { t.Config }), ("_more", new Object[] { west, east }), ("_shut", Shut(places.pans_closed, root.transform)), ("_bridge", bridge),
                ("_shine", LanternKeeperBuilder.Light()), ("_hearts", knots.Select(knot => (Object)knot.transform).ToArray()));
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

        /// <summary>
        /// Between the pans there is a gap of two metres, and the land's unseen rail runs round both of them. Where the bridge comes down a piece
        /// of it is taken out, and walls that go away with the bridge stand there instead.
        /// </summary>
        static PanBridge BuildPanBridge(Transform root, Transform west, Material debris)
        {
            const float half = 1.75f, foot = -49.7f, end = -47f, middle = 55f;
            GameObject holder = Child("Pan Bridge", root, new Vector3((foot + end) / 2f, 13f, middle));
            foreach (MeshCollider rail in GameObject.Find(LandName).transform.Find("OC_Rail").GetComponentsInChildren<MeshCollider>())
            {
                rail.sharedMesh = Without(rail.sharedMesh, rail.transform, "OC_Rail_open", at => at.x > -50.2f && at.x < -46.6f && Mathf.Abs(at.z - middle) < half);
            }

            BoxCollider Wall(string name, Vector3 at, Vector3 size)
            {
                var wall = Child(name, holder.transform, at).AddComponent<BoxCollider>();
                wall.size = size;
                return wall;
            }

            Object[] shut = new[] { -49.3f, -47.5f }.Select(x => (Object)Wall("Shut until it lies", new Vector3(x, 14.4f, middle), new Vector3(0.1f, 11.6f, 2f * half + 0.3f)).gameObject).ToArray();
            foreach (float side in new[] { -1f, 1f })
            {
                Wall("Its Side", new Vector3(-48.4f, 14.4f, middle + side * (half + 0.1f)), new Vector3(2.3f, 11.6f, 0.2f));
            }

            BoxCollider floor = Wall("Its Floor", new Vector3(-48.4f, 12.55f, middle), new Vector3(3.2f, 1f, 2f * half));
            floor.enabled = false;

            // It stands on the west pan and goes up and down with it. Lying, its top is a hand's breadth over the floor.
            GameObject slab = Child("Slab", west, new Vector3(foot, 13f, middle));
            Mesh pan = west.GetComponentsInChildren<MeshFilter>().First(part => part.GetComponent<Renderer>().enabled).sharedMesh;
            var body = new GameObject("Stone", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(slab.transform, false);
            body.GetComponent<MeshFilter>().sharedMesh = SlabMesh(end - foot, half - 0.1f, pan.colors);
            body.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_painted.mat");
            var bridge = holder.AddComponent<PanBridge>();
            Set(bridge, ("_slab", slab.transform), ("_floor", floor), ("_shut", shut), ("_debrisMaterial", debris));
            return bridge;
        }

        /// <summary>The same surface without the faces whose middle lies there (in the world), saved beside the land.</summary>
        static Mesh Without(Mesh whole, Transform at, string name, Func<Vector3, bool> there)
        {
            Vector3[] points = whole.vertices;
            int[] faces = whole.triangles;
            var left = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                if (!there(at.TransformPoint((points[faces[i]] + points[faces[i + 1]] + points[faces[i + 2]]) / 3f)))
                {
                    left.AddRange(new[] { faces[i], faces[i + 1], faces[i + 2] });
                }
            }

            if (left.Count == faces.Length)
            {
                throw new InvalidOperationException($"{whole.name}: nothing to take out for {name}.");
            }

            return Saved(new Mesh { indexFormat = IndexFormat.UInt32, vertices = points, triangles = left.ToArray() }, name);
        }

        static Mesh Saved(Mesh made, string name)
        {
            made.name = name;
            made.RecalculateBounds();
            string path = $"{Folder}/{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }

            EditorUtility.CopySerialized(made, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(made);
            return saved;
        }

        /// <summary>
        /// Four worn blocks in a row, standing on the foot (0, 0, 0): <paramref name="high"/> up, and as wide to both sides. When it has fallen
        /// toward +x its western face lies on top. In the greys of the pan's own stones.
        /// </summary>
        static Mesh SlabMesh(float high, float half, Color[] stones)
        {
            Color[] pale = stones.OrderByDescending(one => one.grayscale).Skip(stones.Length / 10).Take(Mathf.Max(1, stones.Length / 3)).ToArray();
            Color stone = pale.Length == 0 ? new Color(0.72f, 0.68f, 0.74f) : new Color(pale.Average(one => one.r), pale.Average(one => one.g), pale.Average(one => one.b), 1f);
            const float thick = 0.34f, over = 0.08f, edge = 0.06f;
            const int blocks = 4;
            var points = new List<Vector3>();
            var colours = new List<Color>();
            var faces = new List<int>();
            for (int b = 0; b < blocks; b++)
            {
                float low = high * b / blocks + 0.02f, top = high * (b + 1) / blocks - 0.02f, worn = b % 2 * 0.05f;
                // West is what will be its upper side, a little over the floor; the rest of it hangs in the gap.
                Vector3 min = new Vector3(-over, low, -half + worn), max = new Vector3(thick - over, top, half - 0.05f + worn);
                var ring = new[] { (0f, edge), (edge, 0f), (max.x - min.x, 0f) };
                Color own = stone * (0.94f + 0.04f * (b * 7 % 3));
                own.a = 1f;
                Vector3[] Around((float deep, float inward) at) => new[]
                {
                    new Vector3(min.x + at.deep, min.y + at.inward, min.z + at.inward), new Vector3(min.x + at.deep, min.y + at.inward, max.z - at.inward),
                    new Vector3(min.x + at.deep, max.y - at.inward, max.z - at.inward), new Vector3(min.x + at.deep, max.y - at.inward, min.z + at.inward),
                };
                void Quad(Vector3 a, Vector3 c, Vector3 d, Vector3 e, float shade)
                {
                    int n = points.Count;
                    points.AddRange(new[] { a, c, d, e });
                    colours.AddRange(Enumerable.Repeat(new Color(own.r * shade, own.g * shade, own.b * shade, 1f), 4));
                    faces.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }

                Vector3[] face = Around(ring[0]);
                Quad(face[0], face[1], face[2], face[3], 1f);
                for (int r = 1; r < ring.Length; r++)
                {
                    Vector3[] inner = Around(ring[r - 1]), outer = Around(ring[r]);
                    for (int i = 0; i < 4; i++)
                    {
                        int next = (i + 1) % 4;
                        Quad(inner[next], inner[i], outer[i], outer[next], r == 1 ? 1.08f : 0.78f);
                    }
                }

                Vector3[] back = Around(ring[ring.Length - 1]);
                Quad(back[3], back[2], back[1], back[0], 0.7f);
            }

            var mesh = new Mesh { vertices = points.ToArray(), colors = colours.ToArray(), triangles = faces.ToArray() };
            mesh.RecalculateNormals();
            return Saved(mesh, "OC_PanSlab");
        }

        static (Enemy raker, Enemy bell) HookAndBell() =>
            (AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Echo/Prefabs/Raker.prefab"), GreenwoodFoeBuilder.Load().tollbell);

        // ---- The second root: the runner on the round bridge -----------------------------------------------------------

        internal static AnimationClip GuardClip(string name) => WarFrontSceneBuilder.Clip(CharacterBuilder.AnimationsPath, name);

        /// <summary>What the lake's memories are made of.</summary>
        internal static Material Memory(string name, Color deep, Color bright, float alpha)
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

        /// <summary>
        /// Somebody in the players' own shape, as the lake remembers them. The model looks backwards: it is turned on a holder of its own, which
        /// the clips never touch, or they would all run backwards.
        /// </summary>
        static Animator Remembered(Transform holder, string material, Color deep, Color bright, float alpha)
        {
            Transform axis = new GameObject("Axis").transform;
            axis.SetParent(holder, false);
            axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CharacterBuilder.LoadModel(), axis);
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
            GuardPost first = PostGuard("Round Bridge", guards, joinManager, new[] { (raker, 60f, 88.6f, 200f) }, new[] { (HighmarchFoeBuilder.Load().ramkin, 46.5f, 90.9f, 160f) }, false, Land, debris);
            GuardPost later = PostGuard("Bridge Bell", guards, joinManager, new[] { (bell, 52f, 92.2f, 180f) }, new[] { (FenlightFoeBuilder.Load().snuffwing, 41f, 84f, 100f) }, true, Land, debris);

            var runner = root.AddComponent<BridgeRunner>();
            Set(runner, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_middle", middle), ("_radius", places.ring.radius), ("_half", places.ring.half),
                ("_coils", coils), ("_body", body.transform), ("_animator", animator), ("_wrist", Bone(animator.transform, "hand_l")), ("_tether", tether),
                ("_run", GuardClip("Sprint_Loop")), ("_jog", GuardClip("Jog_Fwd_Loop")), ("_breath", GuardClip("Guard_Idle")), ("_strike", GuardClip("Heavy")),
                ("_hit", GuardClip("Hit_Chest")), ("_air", GuardClip("Jump_Loop")), ("_held", GuardClip("Death01")), ("_roll", GuardClip("Roll")), ("_guests", new Object[] { first, later }), ("_later", later),
                ("_debrisMaterial", debris), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()), ("_light", LanternKeeperBuilder.Light()));
        }

        // ---- The third root: the hand ----------------------------------------------------------------------------------

        static HandPart Part(string name, Placed one, Transform parent, CapitalHand hand, int index, bool inTheWater, float high)
        {
            GameObject holder = Child($"{name} {index}", parent, At(one.at), Quaternion.Euler(0f, one.yaw, 0f));
            GameObject drawn = Model(one.name, holder.transform, Folder);
            GameObject heart = Child("Heart", holder.transform, At(one.at) + Vector3.up * high);
            Model("OC_KnotHeart", heart.transform, Folder);
            Shadowless(heart);
            if (inTheWater)
            {
                CapitalLayers.Move(holder, CapitalLayers.OnlyMirrored);
            }

            var part = holder.AddComponent<HandPart>();
            Set(part, ("_hand", hand), ("_index", index), ("_inTheWater", inTheWater), ("_heart", heart.transform),
                ("_beats", Beats(holder, heart.transform, new[] { drawn.transform }, inTheWater ? 5f : 3.6f)));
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

            // Two at first, for whoever is above while the other one is in the water. Then a group for every finger that lets go (N254): each
            // rises from other sides than the last, has other kinds in it, and for two there is one more to come from the third on.
            (Enemy blade, Enemy snuffwing, Enemy _) = FenlightFoeBuilder.Load();
            (Enemy ramkin, Enemy wayguard, Enemy rimebell) = HighmarchFoeBuilder.Load();
            (Enemy cinderfin, Enemy hookhand, Enemy _) = AshforgeFoeBuilder.Load();
            (Enemy stumplash, Enemy leafwing, Enemy _) = GreenwoodFoeBuilder.Load();
            (Enemy _, Enemy skate, Enemy crab, Enemy _, Enemy lunger) = PansFoeBuilder.Load();
            (Enemy gleaner, Enemy _, Enemy pipback) = LostValleyFoeBuilder.Load();
            Transform guards = GameObject.Find("Capital Guards").transform;
            Vector3 OnWater(float x, float z) => new Vector3(x, 0f, z);
            GuardPost Post(string name, bool called, (Enemy, float, float, float)[] always, params (Enemy, float, float, float)[] forTwo) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, OnWater, debris);

            // The bays between the fingers, where one can stand: north-west, north-east, west, east and south.
            Object[] posts =
            {
                Post("Hand", false, new[] { (blade, -3f, 122.6f, 160f) }, (snuffwing, 4f, 123f, 160f), (crab, 9f, 115f, 280f)),
                Post("Hand Second", true, new[] { (blade, 6.2f, 126.8f, 215f), (crab, -10.6f, 115f, 75f) }, (hookhand, -0.2f, 107.4f, 0f), (rimebell, -6.4f, 126.6f, 145f)),
                Post("Hand Third", true, new[] { (ramkin, 10.4f, 115.6f, 285f), (snuffwing, -6.4f, 126.6f, 145f) }, (blade, -10.6f, 115f, 75f), (skate, -0.2f, 107.4f, 0f), (gleaner, 6.2f, 126.8f, 215f)),
                Post("Hand Fourth", true, new[] { (blade, -0.2f, 107.4f, 0f), (leafwing, 6.2f, 126.8f, 215f) }, (hookhand, -10.6f, 115f, 75f), (stumplash, 10.4f, 115.6f, 285f),
                    (pipback, -6.4f, 126.6f, 145f), (cinderfin, 9f, 115f, 280f)),
                Post("Hand Fifth", true, new[] { (blade, -6.4f, 126.6f, 145f), (wayguard, 10.4f, 115.6f, 285f) }, (rimebell, -0.2f, 107.4f, 0f), (lunger, 6.2f, 126.8f, 215f),
                    (cinderfin, -10.6f, 115f, 75f), (gleaner, -9f, 115.4f, 90f)),
            };

            Set(hand, ("_joinManager", joinManager), ("_config", config), ("_isle", isle), ("_well", well), ("_radius", places.hand.well * 0.55f), ("_pillars", pillars), ("_rings", rings),
                ("_fingers", fingers), ("_whole", whole.transform), ("_guards", posts), ("_debrisMaterial", debris), ("_light", LanternKeeperBuilder.Light()));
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
        internal static NightFigure Figure(string name, Transform parent, Vector3 at, float yaw, bool dark, float alpha, bool lamp)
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

            // The same two as in the gardens, he in the lake's ivory.
            Material ivory = MillToSaltcoastBuilder.ModelMaterial("OC_duel_guard", "Echo/Remembered", Folder);
            ivory.SetColor("_Deep", IvoryDeep);
            ivory.SetColor("_Bright", IvoryBright);
            ivory.SetColor("_Rim", new Color(0.42f, 0.3f, 0.6f));
            ivory.SetFloat("_RimStrength", 0.5f);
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
            var keeper = LanternKeeperBuilder.Place(root.transform, middle, places.arena.radius, flames.Select(one => one.position).ToArray(), last, isle);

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
                ("_double", DoubleBuilder.Place(root.transform, middle, places.arena.radius)), ("_keeper", keeper),
                ("_reveal", CapitalChoiceBuilder.Reveal(root.transform, middle, isle.Find("Crown"), joinManager, keeper, flames.Select(one => (Object)one.gameObject).ToArray())),
                ("_back", Bars("Way Back", new Vector3(0f, 1f, 180.2f), 7.8f, 0.2f)), ("_ahead", Bars("Way Up", new Vector3(0f, 1f, 215.9f), 10.8f, 0.5f)));
        }

        // ---- The last choice -------------------------------------------------------------------------------------------

        static CapitalChoice BuildChoice(Places places, Transform capital, PlayerJoinManager joinManager, CapitalConfig config, Material debris)
        {
            return CapitalChoiceBuilder.Build(capital, joinManager, config, debris, At(places.choice.hold_on), At(places.choice.let_go), At(places.choice.crown), At(places.arena.at));
        }
    }
}
