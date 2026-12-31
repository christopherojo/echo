using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Echoes;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// What teaches by standing in the way of Awakening (Art/Blender/Claude/TutorialSigns): the thorns before the first court,
    /// the barricade on the village road, the walled-up village gate, the echo gate at the end of the market, the basin of life
    /// after the dodge court and an echo spring; the remembered guard who shows each blow; and the pictures of the signs.
    /// Part of <see cref="TutorialStretchBuilder"/>.
    /// </summary>
    internal static class LessonBuilder
    {
        public const string Folder = "Assets/Echo/Art/Environments/AwakeningLessons";
        public const string SignsPath = "Assets/Echo/Resources/TutorialSigns.asset";
        const string Source = "Art/Blender/Claude/TutorialSigns";
        const string SignFolder = "Assets/Echo/Art/UI/Kit/Tutorial";

        static readonly string[] Models =
        {
            "TL_Bramble", "TL_BrambleRest", "TL_Planks", "TL_PlanksHurt", "TL_PlanksRest", "TL_Block", "TL_BlockRest",
            "TL_Stand", "TL_Disc", "TL_Gate", "TL_GateLight", "TL_Basin", "TL_Wing", "TL_Bolt", "TL_BoltGem",
        };

        /// <summary>Across the narrow street behind the hurdle, before the combo court.</summary>
        public static readonly Vector3 Bramble = new Vector3(0f, 0f, 31.2f);

        /// <summary>Across the middle of the bridge, past the lookout; old wall fills the rest of its width.</summary>
        public static readonly Vector3 Barricade = new Vector3(8.1f, 0f, 109.6f);
        const float BridgeYaw = 18f;
        const float BarricadeWing = 2.5f;

        /// <summary>In the gateway of the village.</summary>
        public static readonly Vector3 WalledGate = new Vector3(13f, 0f, 120.4f);

        /// <summary>The pear gate, between the pickets.</summary>
        public static readonly Vector3 EchoGatePlace = new Vector3(13f, 0f, 148f);
        public static readonly Vector3 DiscForEcho = new Vector3(10.1f, 0f, 144.6f);
        public static readonly Vector3 DiscForBlade = new Vector3(15.9f, 0f, 144.6f);

        /// <summary>Between the gate's right post and the edge of the land.</summary>
        static readonly Vector3 EchoGateWing = new Vector3(17.3f, 0f, 148f);

        /// <summary>Beside the market street, on the way to the echo gate and in sight of it.</summary>
        public static readonly Vector3 Spring = new Vector3(10.7f, 0f, 139f);

        /// <summary>In the neck behind the dodge court.</summary>
        public static readonly Vector3 Basin = new Vector3(1.9f, 0f, 65f);

        const float DiscHeight = 1.02f;
        const float BlockHeight = 3f;

        public static void ImportAssets()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["AW_painted"] = AssetDatabase.LoadAssetAtPath<Material>($"{SculptedEarlyLandBuilder.AwFolder}/AW_painted.mat"),
            };
            foreach (string model in Models)
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/FBX/{model}.fbx", $"{Folder}/{model}.fbx", materials);
            }

            var signs = ArenaSceneBuilder.LoadOrCreateAsset<TutorialSigns>(SignsPath);
            signs.PadEast = Sign("pad_east");
            signs.PadBumper = Sign("pad_bumper");
            signs.PadStick = Sign("pad_stick");
            signs.KeyL = Sign("key_l");
            signs.KeyQ = Sign("key_q");
            signs.KeysMove = Sign("keys_move");
            signs.Life = Sign("life");
            signs.Flask = Sign("flask");
            signs.Roll = Sign("roll");
            EditorUtility.SetDirty(signs);
            AssetDatabase.SaveAssets();
        }

        static Sprite Sign(string name)
        {
            string path = $"{SignFolder}/{name}.png";
            InterfaceKitBuilder.ImportPicture($"{Source}/glyphs/{name}.png", path, 2048, crisp: true, sprite: true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Everything under the tutorial director, who starts it.</summary>
        public static void Build(Transform director, TutorialConfig config, PlayerJoinManager joinManager, Material glint)
        {
            Transform root = Child(ExpandedMechanicsTrials.RootObjectName, director, Vector3.zero, 0f);

            var thorns = new Color(0.34f, 0.24f, 0.2f);
            var wood = new Color(0.5f, 0.33f, 0.2f);
            var stone = new Color(0.62f, 0.58f, 0.55f);
            WayBarrier[] barriers =
            {
                Barrier(root, "Thorns", Bramble, 0f, new Vector2(6f, 0.8f), BlowNeeded.Any, thorns, new Color(0.5f, 0.56f, 0.3f), config, joinManager, "TL_BrambleRest", "TL_Bramble"),
                Barrier(root, "Barricade", Barricade, BridgeYaw, new Vector2(3.7f, 0.7f), BlowNeeded.Heavy, wood, new Color(0.85f, 0.65f, 0.42f), config, joinManager, "TL_PlanksRest", "TL_Planks", "TL_PlanksHurt"),
                Barrier(root, "Walled Gate", WalledGate, 0f, new Vector2(4.2f, 0.9f), BlowNeeded.ChargedHeavy, stone, new Color(0.86f, 0.82f, 0.76f), config, joinManager, "TL_BlockRest", "TL_Block"),
            };

            // The thorns take one blow by anybody. These two want one from each player, whose own bolt it knocks down.
            FenlightSceneBuilder.Set(barriers[1], ("_bolts", Bolts(barriers[1].transform, 0.72f, 0.5f, -0.44f, 1.05f)));
            FenlightSceneBuilder.Set(barriers[2], ("_bolts", Bolts(barriers[2].transform, 0.72f, 0.5f, -0.64f, 1.2f)));

            // Nobody walks round what is meant to be broken or opened.
            Vector3 across = Quaternion.Euler(0f, BridgeYaw, 0f) * Vector3.right * BarricadeWing;
            Wing(root, Barricade + across, BridgeYaw);
            Wing(root, Barricade - across, BridgeYaw + 180f);
            Wing(root, EchoGateWing, 0f);

            FenlightSceneBuilder.Set(root.gameObject.AddComponent<ExpandedMechanicsTrials>(),
                ("_config", config),
                ("_barriers", barriers),
                ("_gate", BuildGate(root, config, joinManager)),
                ("_guard", BuildGuard(root, glint)),
                ("_basin", BuildBasin(root, config, joinManager)),
                ("_springs", new Object[] { BuildSpring(root, joinManager) }));
        }

        /// <summary>A piece of old wall that stays, its low end to the right.</summary>
        static void Wing(Transform root, Vector3 at, float yaw)
        {
            Transform wing = Child("Wing", root, at, yaw);
            MillToSaltcoastBuilder.Place("TL_Wing", wing, at, yaw, Folder);
            var blocker = wing.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(1.4f, BlockHeight, 0.6f);
            blocker.center = Vector3.up * (BlockHeight * 0.5f);
        }

        static WayBarrier Barrier(Transform root, string name, Vector3 at, float yaw, Vector2 size, BlowNeeded needs, Color chips, Color light,
            TutorialConfig config, PlayerJoinManager joinManager, string rest, params string[] looks)
        {
            Transform barrier = Child(name, root, at, yaw);
            var blocker = barrier.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(size.x, BlockHeight, size.y);
            blocker.center = Vector3.up * (BlockHeight * 0.5f);
            GameObject[] shown = looks.Select(look => MillToSaltcoastBuilder.Place(look, barrier, at, yaw, Folder)).ToArray();
            for (int i = 1; i < shown.Length; i++)
            {
                shown[i].SetActive(false);
            }

            GameObject remains = MillToSaltcoastBuilder.Place(rest, barrier, at, yaw, Folder);
            remains.SetActive(false);

            // He stands a little to the left, so that there is room beside him to do the same.
            Transform lesson = Child("Lesson", barrier, Vector3.zero, 0f);
            lesson.localPosition = new Vector3(-0.8f, 0f, -size.y * 0.5f - 1.05f);
            var made = barrier.gameObject.AddComponent<WayBarrier>();
            FenlightSceneBuilder.Set(made, ("_config", config), ("_joinManager", joinManager), ("_needs", (int)needs), ("_looks", shown), ("_rest", remains),
                ("_blocker", blocker), ("_chips", chips), ("_chipsLight", light), ("_lesson", lesson));
            return made;
        }

        /// <summary>
        /// A bolt for each player across the front of something, the first player's on top. They stay outside of what breaks, so
        /// that the last one is still seen to fall.
        /// </summary>
        /// <param name="low">Height of the lowest (m).</param>
        /// <param name="front">How far before it they hang (local z, m).</param>
        static LessonBolts Bolts(Transform thing, float low, float apart, float front, float wide)
        {
            Material light = ArenaSceneBuilder.GlowMaterial("LessonLight", Color.white, 1f);
            Transform root = Child("Bolts", thing, thing.position, thing.eulerAngles.y);
            var bolts = new Transform[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < bolts.Length; i++)
            {
                Vector3 at = root.TransformPoint(new Vector3(0f, low + apart * (bolts.Length - 1 - i), front));
                bolts[i] = Child($"Bolt {i + 1}", root, at, thing.eulerAngles.y);
                foreach (string model in new[] { "TL_Bolt", "TL_BoltGem" })
                {
                    GameObject part = MillToSaltcoastBuilder.Place(model, bolts[i], at, thing.eulerAngles.y, Folder);
                    part.transform.localScale = Vector3.Scale(part.transform.localScale, new Vector3(model == "TL_Bolt" ? wide : 1.4f, 1.4f, 1.3f));
                    if (model == "TL_BoltGem")
                    {
                        Renderer gem = part.GetComponentInChildren<Renderer>();
                        gem.sharedMaterial = light;
                        gem.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
            }

            var made = root.gameObject.AddComponent<LessonBolts>();
            FenlightSceneBuilder.Set(made, ("_bolts", bolts), ("_low", low - 0.1f));
            return made;
        }

        // ---- The echo --------------------------------------------------------------------------------------------------

        static EchoGate BuildGate(Transform root, TutorialConfig config, PlayerJoinManager joinManager)
        {
            Transform gate = Child("Echo Gate", root, EchoGatePlace, 0f);
            var blocker = gate.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(4.9f, BlockHeight, 0.6f);
            blocker.center = Vector3.up * (BlockHeight * 0.5f);

            Transform grate = Child("Grate", gate, EchoGatePlace, 0f);
            MillToSaltcoastBuilder.Place("TL_Gate", grate, EchoGatePlace, 0f, Folder);
            Material light = ArenaSceneBuilder.GlowMaterial("LessonLight", Color.white, 1f);
            var eyes = new Renderer[2];
            var discs = new Renderer[2];
            var hits = new EchoDisc[2];
            foreach (int i in new[] { EchoGateState.Echoed, EchoGateState.Living })
            {
                float side = i == EchoGateState.Echoed ? -1f : 1f;
                eyes[i] = Glowing("TL_GateLight", grate, EchoGatePlace + new Vector3(side * 0.72f, 1.62f, -0.1f), light);

                Vector3 at = i == EchoGateState.Echoed ? DiscForEcho : DiscForBlade;
                Transform stand = Child(i == EchoGateState.Echoed ? "Echo Disc" : "Living Disc", gate, at, 0f);
                MillToSaltcoastBuilder.Place("TL_Stand", stand, at, 0f, Folder);
                var body = stand.gameObject.AddComponent<BoxCollider>();
                body.size = new Vector3(1.5f, 1.9f, 0.45f);
                body.center = Vector3.up * 0.95f;
                Transform holder = Child("Holder", stand, at + Vector3.up * DiscHeight, 0f);
                discs[i] = Glowing("TL_Disc", holder, holder.position, light);
                hits[i] = stand.gameObject.AddComponent<EchoDisc>();
            }

            Transform lesson = Child("Lesson", gate, (DiscForEcho + DiscForBlade) * 0.5f + Vector3.back * 1.25f, 0f);
            var made = gate.gameObject.AddComponent<EchoGate>();
            FenlightSceneBuilder.Set(made, ("_config", config), ("_discs", discs), ("_eyes", eyes), ("_grate", grate), ("_blocker", blocker), ("_lesson", lesson),
                ("_joinManager", joinManager), ("_bolts", Bolts(grate, 0.62f, 0.4f, -0.3f, 1.35f)));
            for (int i = 0; i < hits.Length; i++)
            {
                FenlightSceneBuilder.Set(hits[i], ("_gate", made), ("_index", i));
            }

            return made;
        }

        static Renderer Glowing(string model, Transform parent, Vector3 at, Material light)
        {
            var renderer = MillToSaltcoastBuilder.Place(model, parent, at, 0f, Folder).GetComponentInChildren<Renderer>();
            renderer.sharedMaterial = light;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        static EchoSpring BuildSpring(Transform root, PlayerJoinManager joinManager)
        {
            Transform spring = TideLockSceneBuilder.BuildSpring(Spring, TideLockSceneBuilder.Config(), joinManager);
            spring.SetParent(root, true);
            return spring.GetComponentInChildren<EchoSpring>();
        }

        // ---- Life ------------------------------------------------------------------------------------------------------

        static LifeBasin BuildBasin(Transform root, TutorialConfig config, PlayerJoinManager joinManager)
        {
            Transform basin = Child("Life Basin", root, Basin, 0f);
            MillToSaltcoastBuilder.Place("TL_Basin", basin, Basin, 0f, Folder);
            var body = basin.gameObject.AddComponent<BoxCollider>();
            body.size = new Vector3(1f, 0.9f, 1f);
            body.center = Vector3.up * 0.45f;

            // The same green light as the motes it gives.
            Material green = ArenaSceneBuilder.GlowMaterial("BasinLife", new Color(0.42f, 0.96f, 0.62f), 0.95f);
            Transform orb = Child("Orb", basin, Basin + Vector3.up * 1.2f, 0f);
            foreach ((Vector3 at, float wide) in new[] { (Vector3.zero, 0.34f), (new Vector3(0.3f, 0.1f, 0f), 0.13f), (new Vector3(-0.17f, -0.05f, 0.27f), 0.16f), (new Vector3(-0.12f, 0.17f, -0.26f), 0.11f) })
            {
                GameObject mote = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Mote", orb, green);
                mote.transform.localPosition = at;
                mote.transform.localScale = Vector3.one * wide;
                mote.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var lamp = orb.gameObject.AddComponent<SmallLight>();
            FenlightSceneBuilder.Set(lamp, ("_color", new Color(0.5f, 1.3f, 0.75f)), ("_reach", 5f));
            var made = basin.gameObject.AddComponent<LifeBasin>();
            FenlightSceneBuilder.Set(made, ("_config", config), ("_joinManager", joinManager), ("_orb", orb), ("_light", lamp));
            return made;
        }

        // ---- The remembered guard ----------------------------------------------------------------------------------------

        static RememberedGuard BuildGuard(Transform root, Material glint)
        {
            Material ghost = MillToSaltcoastBuilder.ModelMaterial("TL_ghost", "Echo/Remembered", Folder);
            ghost.shader = Shader.Find("Echo/Remembered");
            ghost.SetColor("_Deep", new Color(0.4f, 0.26f, 0.7f));
            ghost.SetColor("_Bright", new Color(0.95f, 0.88f, 1f));
            ghost.SetColor("_Rim", new Color(1f, 0.86f, 0.7f));
            ghost.SetFloat("_Alpha", 0.9f);
            ghost.SetFloat("_RimStrength", 0.5f);
            Material trail = MillToSaltcoastBuilder.ModelMaterial("TL_trail", "Echo/Trail", Folder);
            AnimationClip[] clips = TutorialStretchBuilder.LoadClips(CharacterBuilder.AnimationsPath)
                .Where(clip => clip.name is "Guard_Idle" or "Slash1" or "Heavy" or "Heavy_Charge" or "Jog_Fwd_Loop").ToArray();

            Transform guard = Child("Remembered Guard", root, Vector3.zero, 0f);
            var made = guard.gameObject.AddComponent<RememberedGuard>();
            FenlightSceneBuilder.Set(made, ("_guard", Figure("Guard", guard, clips, ghost, trail)), ("_echo", Figure("Echo", guard, clips, ghost, trail)), ("_glintMaterial", glint));
            return made;
        }

        /// <summary>The guard's own model, out of a memory. It is drawn looking along -z, so it is turned round.</summary>
        static DoubleGhost Figure(string name, Transform parent, AnimationClip[] clips, Material ghost, Material trail)
        {
            Transform holder = Child(name, parent, Vector3.zero, 0f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterBuilder.ModelPath), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            Animator animator = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            SkinnedMeshRenderer skin = model.GetComponentsInChildren<SkinnedMeshRenderer>().First();
            MeshRenderer sword = model.GetComponentsInChildren<MeshRenderer>().First();
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            skin.updateWhenOffscreen = true;
            foreach (Renderer one in new Renderer[] { skin, sword })
            {
                one.sharedMaterials = one.sharedMaterials.Select(_ => ghost).ToArray();
                one.shadowCastingMode = ShadowCastingMode.On;
                one.receiveShadows = false;
            }

            // The blade lies along the longest side of the sword; the grip is at the end by the hand, which holds it.
            Bounds bounds = sword.GetComponent<MeshFilter>().sharedMesh.bounds;
            int longest = Enumerable.Range(0, 3).OrderByDescending(i => bounds.size[i]).First();
            Vector3 along = Vector3.zero;
            along[longest] = bounds.extents[longest];
            Vector3 hand = sword.transform.InverseTransformPoint(sword.transform.parent.position);
            along = Vector3.Dot(hand - bounds.center, along) > 0f ? -along : along;

            var streak = Child("Trail", holder, Vector3.zero, 0f).gameObject.AddComponent<DoubleTrail>();
            FenlightSceneBuilder.Set(streak, ("_material", trail));
            var figure = holder.gameObject.AddComponent<DoubleFigure>();
            FenlightSceneBuilder.Set(figure, ("_animator", animator), ("_clips", clips), ("_sword", sword.transform),
                ("_grip", bounds.center - along * 0.28f), ("_tip", bounds.center + along), ("_trail", streak));
            var made = holder.gameObject.AddComponent<DoubleGhost>();
            FenlightSceneBuilder.Set(made, ("_figure", figure), ("_renderers", new Object[] { skin, sword }));
            holder.gameObject.SetActive(false);
            return made;
        }

        static Transform Child(string name, Transform parent, Vector3 at, float yaw)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return child;
        }
    }
}
