using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Combat;
using Echo.Session;
using Echo.Training;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using static Echo.Editor.TrainingShapes;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts everything to practise on onto the land of the training ground: its places, the obstacle course and the ring. The places are
    /// those of the land's own plan (Art/Blender/Claude/TrainingGroundLand/land.py); every height is measured on the land. Call it when the
    /// land, the camera, the HUD and the bosses stand, before the scene is optimized.
    /// </summary>
    public static class TrainingCourseBuilder
    {
        const string ConfigPath = "Assets/Echo/Config/TrainingCourse.asset", LessonsPath = "Assets/Echo/Config/Tutorial.asset", ShieldPath = "Assets/Echo/Config/Shield.asset";
        const string LessonFolder = "Assets/Echo/Art/Environments/AwakeningLessons";

        /// <summary>How high the holder of a lesson's disc is on its stand (m).</summary>
        const float DiscHeight = 1.02f;

        /// <summary>So high hangs what only a blow out of a jump reaches (m).</summary>
        const float HighUp = 2.7f;

        static readonly Vector3 Ring = new Vector3(0f, -1f, -31f);

        /// <summary>What every place is built with.</summary>
        sealed class Kit
        {
            public Transform Land;

            /// <summary>What moves or is struck; its MovingPlatformRiders tells the scene's optimizer to melt nothing of it together.</summary>
            public Transform Live;

            /// <summary>What only stands there.</summary>
            public Transform Still;
            public PlayerJoinManager Party;
            public TrainingCourseConfig Config;
            public TutorialConfig Lessons;
            public Material Light, Glint, Green;
        }

        public static void Build(Transform land, PlayerJoinManager joinManager, GameObject hud, BossGuests guests, FoeList foes)
        {
            Physics.SyncTransforms();
            var kit = new Kit
            {
                Land = land,
                Live = new GameObject("Training Course").transform,
                Still = new GameObject("Training Course Scenery").transform,
                Party = joinManager,
                Config = ArenaSceneBuilder.LoadOrCreateAsset<TrainingCourseConfig>(ConfigPath),
                Lessons = ArenaSceneBuilder.LoadOrCreateAsset<TutorialConfig>(LessonsPath),
                Light = ArenaSceneBuilder.GlowMaterial("LessonLight", Color.white, 1f),
                Glint = ArenaSceneBuilder.ParryGlintMaterial(),
                Green = ArenaSceneBuilder.GlowMaterial("BasinLife", new Color(0.42f, 0.96f, 0.62f), 0.95f),
            };
            Set(kit.Live.gameObject.AddComponent<PracticeSigns>(), ("_joinManager", joinManager), ("_config", kit.Config));

            BuildHub(kit);
            BuildStrikes(kit);
            BuildUpgrades(kit);
            BuildLeaps(kit);
            BuildEcho(kit);
            BuildTiming(kit);
            BuildRing(kit, guests, foes);
            BuildCourse(kit, hud);
            Physics.SyncTransforms();
        }

        // ---- The hub -----------------------------------------------------------------------------------------------------

        static void BuildHub(Kit kit)
        {
            Vector3 basin = On(kit, -4.5f, 3.5f, 0f);
            BuildBasin(kit, basin);
            Sign(kit, basin, 2.4f, SignAct.Life);
            Vector3 spring = On(kit, 6.4f, 1.4f, 0f);
            TideLockSceneBuilder.BuildSpring(spring, TideLockSceneBuilder.Config(), kit.Party).SetParent(kit.Live, true);
            Sign(kit, spring, 2.9f, SignAct.EchoBack);

            Gift(kit, PracticeGift.Life, On(kit, -6.9f, 4.7f, 0f));
            Gift(kit, PracticeGift.Life, On(kit, -7.7f, 3f, 0f));
            Gift(kit, PracticeGift.Life, On(kit, -5.4f, 6.3f, 0f));
            Gift(kit, PracticeGift.Flask, On(kit, -3f, 7.4f, 0f));
            Gift(kit, PracticeGift.Flask, On(kit, -5.8f, -6.2f, 0f));
            Gift(kit, PracticeGift.Echo, On(kit, 3f, 7.4f, 0f));
            Gift(kit, PracticeGift.Echo, On(kit, 8f, 3.1f, 0f));
        }

        static void BuildBasin(Kit kit, Vector3 at)
        {
            Transform basin = Child("Life Basin", kit.Live, at).transform;
            MillToSaltcoastBuilder.Place("TL_Basin", basin, at, 0f, LessonFolder);
            Box(basin.gameObject, new Vector3(1f, 0.9f, 1f), Vector3.up * 0.45f);
            Transform orb = Child("Orb", basin, at + Vector3.up * 1.2f).transform;
            foreach ((Vector3 mote, float wide) in new[] { (Vector3.zero, 0.34f), (new Vector3(0.3f, 0.1f, 0f), 0.13f), (new Vector3(-0.17f, -0.05f, 0.27f), 0.16f), (new Vector3(-0.12f, 0.17f, -0.26f), 0.11f) })
            {
                Ball(orb, kit.Green, mote, wide);
            }

            var lamp = orb.gameObject.AddComponent<SmallLight>();
            Set(lamp, ("_color", new Color(0.5f, 1.3f, 0.75f)), ("_reach", 5f));
            Set(basin.gameObject.AddComponent<LifeBasin>(), ("_config", kit.Lessons), ("_joinManager", kit.Party), ("_orb", orb), ("_light", lamp));
        }

        /// <summary>A jar; the light over its rim tells what is in it.</summary>
        static void Gift(Kit kit, PracticeGift gift, Vector3 at)
        {
            string color = gift == PracticeGift.Life ? "leaf" : gift == PracticeGift.Flask ? "gold" : "violet";
            Transform root = Child($"Gift {gift}", kit.Live, at).transform;
            Transform body = Child("Body", root, at).transform;
            Mesh clay = Turned("Gift", 14, new Vector2(0f, 0f), new Vector2(0.24f, 0f), new Vector2(0.38f, 0.24f), new Vector2(0.36f, 0.46f), new Vector2(0.21f, 0.62f), new Vector2(0.27f, 0.72f), new Vector2(0.2f, 0.72f), new Vector2(0.16f, 0.6f), new Vector2(0f, 0.56f));
            Part(body, "Clay", clay, Paint("cream"), Vector3.zero);
            Part(body, "Band", Band("GiftBand", 0.385f, 0.045f), Paint(color), Vector3.up * 0.33f);
            Transform light = Child("Light", body, at + Vector3.up * 0.95f).transform;
            if (gift == PracticeGift.Echo)
            {
                Light(light, "Crystal", Turned("Crystal", 6, new Vector2(0f, -0.26f), new Vector2(0.15f, 0f), new Vector2(0f, 0.26f)), TideLockSceneBuilder.EssenceMaterial(), Vector3.zero);
            }
            else
            {
                Ball(light, gift == PracticeGift.Life ? kit.Green : ArenaSceneBuilder.GlowMaterial("GiftFlask", new Color(1f, 0.78f, 0.36f), 0.95f), Vector3.zero, 0.27f);
            }

            var solid = root.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.36f;
            solid.height = 1.1f;
            solid.center = Vector3.up * 0.5f;
            Set(root.gameObject.AddComponent<GiftHolder>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_gift", (int)gift), ("_body", body), ("_light", light),
                ("_solid", solid), ("_chips", ColorOf("cream")), ("_chipsLight", ColorOf(color)));
        }

        // ---- Strikes: the chain, the heavy, the charged heavy, the shield --------------------------------------------------

        static void BuildStrikes(Kit kit)
        {
            foreach (Vector2 place in new[] { new Vector2(-26.5f, -6f), new Vector2(-23f, -7.4f), new Vector2(-19.5f, -6f) })
            {
                ChainDummy(kit, On(kit, place.x, place.y, 1f));
            }

            Sign(kit, On(kit, -23f, -7.4f, 1f), 3.4f, SignAct.TripleLight, 5f);

            GuardMove[] heavy = { GuardMove.Heavy, GuardMove.ChargedHeavy, GuardMove.RollingLunge, GuardMove.JumpingHeavy };
            Vector3 barricade = On(kit, -28.2f, 4.2f, 1f), wall = On(kit, -17.9f, 4f, 1f);
            Barrier(kit, "Barricade", barricade, -25f, new Vector3(3.7f, 3f, 0.7f), heavy, "wood", "straw", "TL_Planks", "TL_PlanksRest");
            Sign(kit, barricade, 3.5f, SignAct.Heavy);
            Barrier(kit, "Wall", wall, 25f, new Vector3(4.2f, 3f, 0.9f), new[] { GuardMove.ChargedHeavy }, "stone", "cream", "TL_Block", "TL_BlockRest");
            Sign(kit, wall, 3.5f, SignAct.ChargedHeavy);
            Board(kit, PlayerAbility.ChargedHeavy, On(kit, -14.9f, 3.1f, 1f));

            ShieldDummy(kit, On(kit, -30.6f, -1.6f, 1f));
        }

        static void ChainDummy(Kit kit, Vector3 at)
        {
            Transform root = Child("Chain Dummy", kit.Live, at).transform;
            TrainingDummy dummy = Dummy(root, at, "ochre", solid: false);
            Capsule(root.gameObject, 0.45f, 1.8f);
            Set(root.gameObject.AddComponent<ChainDummy>(), ("_dummy", dummy));
        }

        /// <summary>A stuffed one on a post: straw in cloth, a head, a hat's brim.</summary>
        static TrainingDummy Dummy(Transform root, Vector3 at, string color, bool solid)
        {
            Transform stands = Child("Dummy", root, at, Quaternion.Euler(0f, 180f, 0f)).transform;
            Transform visual = Child("Visual", stands, at).transform;
            Part(visual, "Body", Turned("DummyBody", 16, new Vector2(0f, 0.1f), new Vector2(0.2f, 0.1f), new Vector2(0.4f, 0.42f), new Vector2(0.44f, 0.85f), new Vector2(0.34f, 1.3f), new Vector2(0.13f, 1.46f), new Vector2(0f, 1.46f)), Paint("straw"), Vector3.zero);
            Part(visual, "Cloth", Turned("DummyCloth", 16, new Vector2(0.4f, 0.55f), new Vector2(0.465f, 0.55f), new Vector2(0.47f, 0.9f), new Vector2(0.4f, 1.16f), new Vector2(0.36f, 1.16f)), Paint(color), Vector3.zero);
            Part(visual, "Head", Turned("DummyHead", 14, new Vector2(0f, 1.42f), new Vector2(0.18f, 1.48f), new Vector2(0.25f, 1.68f), new Vector2(0.18f, 1.88f), new Vector2(0f, 1.95f)), Paint("cream"), Vector3.zero);
            Part(visual, "Rope", Band("DummyRope", 0.45f, 0.035f), Paint("oak"), Vector3.up * 0.7f);
            Part(visual, "Foot", Post("DummyFoot", 0.12f, 0.3f), Paint("oak"), Vector3.zero);
            if (solid)
            {
                Capsule(stands.gameObject, 0.45f, 1.8f);
            }

            var dummy = stands.gameObject.AddComponent<TrainingDummy>();
            Set(dummy, ("_visual", visual));
            return dummy;
        }

        /// <summary>The one of the old training ground, dressed for this one: its shield turns to whoever is nearest.</summary>
        static void ShieldDummy(Kit kit, Vector3 at)
        {
            Transform root = Child("Shield Dummy", kit.Live, at, Quaternion.Euler(0f, 90f, 0f)).transform;
            TrainingDummy dummy = Dummy(root, at, "slate", solid: false);
            CapsuleCollider body = Capsule(root.gameObject, 0.5f, 1.8f);
            body.center = Vector3.up * 0.9f;
            Transform shield = Child("Shield", root, root.TransformPoint(new Vector3(0f, 0.85f, 0.62f)), root.rotation).transform;
            var faces = new Vector3(90f, 0f, 0f);
            Part(shield, "Boards", Disc("ShieldBoards", 0.68f, 0.12f), Paint("slate"), Vector3.back * 0.05f, faces);
            Part(shield, "Rim", Band("ShieldRim", 0.67f, 0.06f), Paint("bronze"), Vector3.zero, faces);
            Part(shield, "Boss", Turned("ShieldBoss", 12, new Vector2(0.2f, 0f), new Vector2(0.17f, 0.09f), new Vector2(0f, 0.15f)), Paint("bronze"), Vector3.forward * 0.06f, faces);
            Set(root.gameObject.AddComponent<ShieldedDummy>(), ("_joinManager", kit.Party), ("_dummy", dummy), ("_config", ArenaSceneBuilder.LoadOrCreateAsset<ShieldConfig>(ShieldPath)),
                ("_shield", shield), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
        }

        /// <summary>One of the lesson's own barriers, which here stands up again.</summary>
        static void Barrier(Kit kit, string name, Vector3 at, float yaw, Vector3 size, GuardMove[] takes, string chips, string light, string model, string remains)
        {
            Transform root = Child(name, kit.Live, at, Quaternion.Euler(0f, yaw, 0f)).transform;
            BoxCollider solid = Box(root.gameObject, size, Vector3.up * (size.y * 0.5f));
            Transform body = Child("Body", root, at, root.rotation).transform;
            MillToSaltcoastBuilder.Place(model, body, at, yaw, LessonFolder);
            GameObject rest = MillToSaltcoastBuilder.Place(remains, root, at, yaw, LessonFolder);
            Target(kit, root.gameObject, takes, PracticeFall.Bursts, body, rest, solid, chips, light, Vector3.up * 1.2f);
        }

        static PracticeTarget Target(Kit kit, GameObject root, GuardMove[] takes, PracticeFall fall, Transform body, GameObject rest, Collider solid, string chips, string light, Vector3 heart, float depth = 0.8f)
        {
            var target = root.AddComponent<PracticeTarget>();
            Set(target, ("_joinManager", kit.Party), ("_config", kit.Config), ("_takes", takes.Select(move => (int)move).ToArray()), ("_fall", (int)fall), ("_body", body),
                ("_solid", solid), ("_chips", ColorOf(chips)), ("_chipsLight", ColorOf(light)), ("_heart", heart), ("_depth", depth));
            if (rest != null)
            {
                Set(target, ("_rest", rest));
            }

            return target;
        }

        // ---- Leaps: out of the jump, down from it, out of the dash ----------------------------------------------------------

        static void BuildLeaps(Kit kit)
        {
            foreach (Vector2 place in new[] { new Vector2(-26f, 27f), new Vector2(-23.5f, 28.6f), new Vector2(-20.6f, 29f) })
            {
                Hanging(kit, "High Lantern", On(kit, place.x, place.y, 2.2f), "sky");
            }

            MoveSign(kit, On(kit, -23.4f, 27.6f, 2.2f), PlayerAbility.AerialSlash, 5f);
            Board(kit, PlayerAbility.AerialSlash, On(kit, -28.2f, 25.2f, 2.2f));

            Vector3 stake = On(kit, -15.8f, 27.2f, 2.2f);
            Transform root = Child("Stake", kit.Live, stake).transform;
            (Transform body, Collider solid) = Stake(root, "sky");
            Target(kit, root.gameObject, new[] { GuardMove.JumpingHeavy }, PracticeFall.Sinks, body, null, solid, "wood", "straw", Vector3.up * 0.95f, 0.85f);
            MoveSign(kit, stake, PlayerAbility.PlungingSmash);
            Board(kit, PlayerAbility.PlungingSmash, On(kit, -14.1f, 28f, 2.2f));

            QuickRow(kit);
        }

        /// <summary>A paper lantern on a rope from a leaning post, too high for whoever stands under it.</summary>
        static PracticeTarget Hanging(Kit kit, string name, Vector3 at, string color, float yaw = 0f)
        {
            Transform root = Child(name, kit.Live, at, Quaternion.Euler(0f, yaw, 0f)).transform;
            Gallows(root, HighUp + 1.35f);
            Transform body = Child("Body", root, root.position + Vector3.up * (HighUp + 1.2f), root.rotation).transform;
            Part(body, "Rope", Post("Rope", 0.022f, 0.85f), Paint("oak"), Vector3.down * 0.85f);
            Part(body, "Paper", Turned("Lantern", 16, new Vector2(0f, -0.44f), new Vector2(0.2f, -0.42f), new Vector2(0.42f, -0.2f), new Vector2(0.44f, 0.1f), new Vector2(0.24f, 0.38f), new Vector2(0f, 0.4f)), Paint("cream"), Vector3.down * 1.2f);
            Part(body, "Upper Band", Band("LanternBand", 0.33f, 0.04f), Paint(color), Vector3.down * 0.92f);
            Part(body, "Lower Band", Band("LanternBand", 0.33f, 0.04f), Paint(color), Vector3.down * 1.5f);
            Collider reach = Reach(root, Vector3.up * HighUp, 0.55f);
            return Target(kit, root.gameObject, new[] { GuardMove.Aerial }, PracticeFall.Swings, body, null, reach, "cream", color, Vector3.up * HighUp);
        }

        /// <summary>A post a little to the north, and an arm from it to over the middle.</summary>
        static void Gallows(Transform root, float high)
        {
            Part(root, "Post", Post("TallPost", 0.13f, 4.2f), Paint("wood"), new Vector3(0f, high - 4.05f, 0.95f));
            Part(root, "Arm", Block("Arm", new Vector3(0.14f, 0.14f, 1.35f)), Paint("oak"), new Vector3(0f, high - 0.12f, 0.45f));
            Solid(root, "Post", new Vector3(0.24f, high, 0.24f), new Vector3(0f, high * 0.5f, 0.95f));
        }

        /// <summary>A thick stake with a ring, to be driven into the ground. Its solid part goes down with it.</summary>
        static (Transform Body, Collider Solid) Stake(Transform root, string color)
        {
            Part(root, "Collar", Turned("StakeCollar", 14, new Vector2(0.4f, 0f), new Vector2(0.62f, 0f), new Vector2(0.56f, 0.12f), new Vector2(0.4f, 0.13f)), Paint("stone"), Vector3.zero);
            Transform body = Child("Body", root, root.position).transform;
            Part(body, "Wood", Turned("Stake", 12, new Vector2(0.3f, -0.9f), new Vector2(0.3f, 0.86f), new Vector2(0.38f, 0.88f), new Vector2(0.4f, 1f), new Vector2(0.3f, 1.05f), new Vector2(0f, 1.06f)), Paint("wood"), Vector3.zero);
            Part(body, "Ring", Band("StakeRing", 0.32f, 0.05f), Paint(color), Vector3.up * 0.7f);
            var solid = body.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.36f;
            solid.height = 1.06f;
            solid.center = Vector3.up * 0.53f;
            return (body, solid);
        }

        /// <summary>Five round shields on thin posts; the last stands further off than the others.</summary>
        static void QuickRow(Kit kit)
        {
            float[] along = { -28f, -25.1f, -22.2f, -19.3f, -14.7f };
            Transform root = Child("Quick Row", kit.Live, On(kit, -21.5f, 18.4f, 2.2f)).transform;
            var plates = new Object[along.Length];
            var bodies = new Object[along.Length];
            for (int i = 0; i < along.Length; i++)
            {
                Vector3 at = On(kit, along[i], 18.4f, 2.2f);
                Transform one = Child($"Quick {i + 1}", root, at).transform;
                Part(one, "Post", Post("ThinPost", 0.075f, 1.95f), Paint("wood"), Vector3.forward * 0.16f);
                Transform body = Child("Body", one, at + Vector3.up * 1.2f).transform;
                var faces = new Vector3(90f, 0f, 0f);
                Part(body, "Shield", Disc("QuickShield", 0.44f, 0.1f), Paint(i == along.Length - 1 ? "gold" : "sky"), Vector3.back * 0.02f, faces);
                Part(body, "Rim", Band("QuickRim", 0.43f, 0.05f), Paint("cream"), Vector3.zero, faces);
                Reach(one, Vector3.up * 1.15f, 0.6f);
                plates[i] = one.gameObject.AddComponent<StrikePlate>();
                bodies[i] = body;
            }

            Set(root.gameObject.AddComponent<QuickRow>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_targets", plates), ("_bodies", bodies));
            MoveSign(kit, On(kit, -17f, 18.4f, 2.2f), PlayerAbility.DashSlash, 5f);
            Board(kit, PlayerAbility.DashSlash, On(kit, -14.6f, 20.4f, 2.2f));
        }

        // ---- The echo ----------------------------------------------------------------------------------------------------

        static void BuildEcho(Kit kit)
        {
            Vector3 middle = On(kit, 0f, 30.5f, 1.2f);
            Transform gate = Child("Practice Gate", kit.Live, middle).transform;
            Transform grate = Child("Grate", gate, middle).transform;
            MillToSaltcoastBuilder.Place("TL_Gate", grate, middle, 0f, LessonFolder);
            var blocker = Child("Shut", gate, middle).AddComponent<BoxCollider>();
            blocker.size = new Vector3(4.9f, 3f, 0.6f);
            blocker.center = Vector3.up * 1.5f;
            var eyes = new Object[2];
            var discs = new Object[2];
            var faces = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == EchoGateState.Echoed ? -1f : 1f;
                eyes[i] = Glowing("TL_GateLight", grate, middle + new Vector3(side * 0.72f, 1.62f, -0.1f), kit.Light);
                (discs[i], faces[i]) = EchoDisc(kit, gate, On(kit, side * 3f, 27f, 1.2f), 0f);
            }

            Set(gate.gameObject.AddComponent<PracticeGate>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_discs", discs), ("_faces", faces), ("_eyes", eyes),
                ("_grate", grate), ("_blocker", blocker));
            Sign(kit, On(kit, 0f, 27f, 1.2f), 3f, SignAct.EchoThenLight);
            Gift(kit, PracticeGift.Echo, On(kit, 0f, 32f, 1.2f));

            for (int side = -1; side <= 1; side += 2)
            {
                EchoStand(kit, On(kit, side * 5.9f, 20.6f, 1.2f), On(kit, side * 2.2f, 23.4f, 1.2f));
            }

            Board(kit, PlayerAbility.PlantedEcho, On(kit, 3.6f, 31f, 1.2f));
            Vector3 spring = On(kit, 5.4f, 28.2f, 1.2f);
            TideLockSceneBuilder.BuildSpring(spring, TideLockSceneBuilder.Config(), kit.Party).SetParent(kit.Live, true);
        }

        /// <summary>A disc on the lesson's own stand: what is struck, and the light on it.</summary>
        static (StrikePlate Plate, Renderer Face) EchoDisc(Kit kit, Transform parent, Vector3 at, float yaw)
        {
            Transform stand = Child("Disc", parent, at, Quaternion.Euler(0f, yaw, 0f)).transform;
            MillToSaltcoastBuilder.Place("TL_Stand", stand, at, yaw, LessonFolder);
            Box(stand.gameObject, new Vector3(1.5f, 1.9f, 0.45f), Vector3.up * 0.95f);
            Transform holder = Child("Holder", stand, at + Vector3.up * DiscHeight, stand.rotation).transform;
            Renderer face = Glowing("TL_Disc", holder, holder.position, kit.Light, yaw);
            return (stand.gameObject.AddComponent<StrikePlate>(), face);
        }

        static Renderer Glowing(string model, Transform parent, Vector3 at, Material light, float yaw = 0f)
        {
            var renderer = MillToSaltcoastBuilder.Place(model, parent, at, yaw, LessonFolder).GetComponentInChildren<Renderer>();
            renderer.sharedMaterial = light;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>A shell with a violet heart, and the plate that opens it.</summary>
        static void EchoStand(Kit kit, Vector3 shell, Vector3 plate)
        {
            Transform root = Child("Echo Shell", kit.Live, shell).transform;
            Part(root, "Foot", Disc("ShellFoot", 0.95f, 0.3f), Paint("stone"), Vector3.zero);
            Solid(root, "Foot", new Vector3(1.3f, 0.9f, 1.3f), Vector3.up * 0.45f);
            Mesh half = HalfShell("Shell", 0.7f, 0.1f);
            var halves = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Transform hinge = Child(i == 0 ? "Left Half" : "Right Half", root, shell + new Vector3(side * 0.7f, 0.3f, 0f)).transform;
                Part(hinge, "Shell", half, Paint("violet"), Vector3.zero, new Vector3(0f, i * 180f, 0f));
                halves[i] = hinge;
            }

            Renderer heart = Ball(root, kit.Light, Vector3.up * 0.72f, 0.56f);
            var target = Child("Heart", root, shell + Vector3.up * 0.75f).AddComponent<StrikePlate>();
            var reach = target.gameObject.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 0.85f;

            Transform stand = Child("Plate", root, plate).transform;
            Part(stand, "Stone", Disc("Plate", 0.95f, 0.14f), Paint("slate"), Vector3.down * 0.06f);
            Part(stand, "Ring", Band("PlateRing", 0.72f, 0.035f), Paint("violet"), Vector3.up * 0.075f);
            Set(root.gameObject.AddComponent<EchoStand>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_target", target), ("_heart", heart), ("_halves", halves), ("_plate", stand));
        }

        // ---- Timing ------------------------------------------------------------------------------------------------------

        static void BuildTiming(Kit kit)
        {
            // Arrows: roll under them.
            Vector3 lane = On(kit, 22.4f, 14.1f, 0.6f);
            Lane(kit, "Arrow Lane", lane, 18.4f, 26.4f, 2.4f, 3, onCourse: false, Rack(kit, On(kit, 21.6f, 16.6f, 0.6f)));
            Straw(kit, On(kit, 27f, 14.1f, 0.6f), 2.7f);
            Sign(kit, lane, 2.9f, SignAct.Roll, 5f);

            // The beam: jump over it.
            Vector3 beam = On(kit, 26.6f, 17.9f, 0.6f);
            Transform post = Child("Practice Beam", kit.Live, beam).transform;
            BeamPost(post, 1.5f);
            Beam(kit, post, "Beam", 2.4f, 0.24f, "gold", 0f, -1, Rack(kit, On(kit, 23.2f, 19.4f, 0.6f)));
            Sign(kit, beam, 2.6f, SignAct.Jump);

            // Whoever strikes at them with a blade: parry; whoever thrusts: roll.
            Vector3 parry = On(kit, 15.9f, 25.4f, 0.6f), dodge = On(kit, 22.6f, 27.2f, 0.6f);
            Mat(kit, parry, "gold");
            Transform partner = Child("Parry Partner", kit.Live, parry).transform;
            var posts = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                posts[i] = SpeedPost(partner, On(kit, 19.25f, 23f + i * 1.25f, 0.6f), i + 1);
            }

            Set(partner.gameObject.AddComponent<ParrySparring>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_lessons", kit.Lessons), ("_attackers", Attackers(partner)),
                ("_posts", posts), ("_rack", Rack(kit, On(kit, 16.6f, 28.6f, 0.6f))), ("_glint", kit.Glint));
            Sign(kit, parry, 3.2f, SignAct.Parry);

            Mat(kit, dodge, "ochre");
            Transform thruster = Child("Dodge Partner", kit.Live, dodge).transform;
            Set(thruster.gameObject.AddComponent<DodgeSparring>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_lessons", kit.Lessons), ("_attackers", Attackers(thruster)),
                ("_rack", Rack(kit, On(kit, 26.2f, 28.2f, 0.6f))), ("_glint", kit.Glint));
            Sign(kit, dodge, 3.2f, SignAct.Roll);
        }

        static void Mat(Kit kit, Vector3 at, string color)
        {
            float wide = kit.Config.MatReach;
            Transform mat = Child("Mat", kit.Still, at).transform;
            Part(mat, "Straw", Turned("Mat", 28, new Vector2(wide, -0.05f), new Vector2(wide, 0.025f), new Vector2(0f, 0.03f)), Paint("straw"), Vector3.zero);
            Part(mat, "Hem", Turned("MatHem", 28, new Vector2(wide + 0.12f, -0.05f), new Vector2(wide + 0.1f, 0.045f), new Vector2(wide - 0.16f, 0.045f), new Vector2(wide - 0.18f, 0f)), Paint(color), Vector3.zero);
            Part(mat, "Middle", Turned("MatMiddle", 24, new Vector2(1.05f, 0f), new Vector2(1.05f, 0.036f), new Vector2(0.86f, 0.036f), new Vector2(0.86f, 0f)), Paint(color), Vector3.zero);
        }

        /// <summary>A post with one, two or three rings round it: how fast the partner strikes.</summary>
        static StrikePlate SpeedPost(Transform parent, Vector3 at, int rings)
        {
            Transform post = Child($"Speed {rings}", parent, at).transform;
            Part(post, "Post", Post("SpeedPost", 0.2f, 1.2f), Paint("wood"), Vector3.zero);
            for (int i = 0; i < rings; i++)
            {
                Part(post, "Ring", Band("SpeedRing", 0.2f, 0.05f), Paint("gold"), Vector3.up * (0.92f - i * 0.2f));
            }

            Capsule(post.gameObject, 0.26f, 1.2f);
            return post.gameObject.AddComponent<StrikePlate>();
        }

        /// <summary>The frame in which the lamps of a place hang.</summary>
        static StreakRack Rack(Kit kit, Vector3 at)
        {
            Transform frame = Child("Lamp Frame", kit.Still, at).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                Part(frame, "Post", Post("RackPost", 0.08f, 3f), Paint("wood"), new Vector3(side * 0.95f, 0f, 0.1f));
                Solid(frame, "Post", new Vector3(0.18f, 3f, 0.18f), new Vector3(side * 0.95f, 1.5f, 0.1f));
            }

            Mesh bar = Block("RackBar", new Vector3(2.2f, 0.1f, 0.1f), 0.03f);
            Part(frame, "Lower Bar", bar, Paint("oak"), new Vector3(0f, 1.25f, 0.1f));
            Part(frame, "Upper Bar", bar, Paint("oak"), new Vector3(0f, 2.9f, 0.1f));

            Transform root = Child("Streak Lamps", kit.Live, at + Vector3.up * 1.52f).transform;
            var number = Child("Best Streak", root, root.position).AddComponent<WorldNumber>();
            Set(number, ("_height", 0.42f));
            var rack = root.gameObject.AddComponent<StreakRack>();
            Set(rack, ("_config", kit.Config), ("_number", number));
            return rack;
        }

        static void BeamPost(Transform root, float high)
        {
            Part(root, "Post", Post("BeamPost", 0.26f, high), Paint("oak"), Vector3.zero);
            Part(root, "Cap", Band("BeamCap", 0.24f, 0.06f), Paint("bronze"), Vector3.up * (high - 0.2f));
            Solid(root, "Post", new Vector3(0.44f, high, 0.44f), Vector3.up * (high * 0.5f));
        }

        /// <summary>A log that goes round a post at shin height, padded at both ends.</summary>
        static void Beam(Kit kit, Transform post, string name, float reach, float high, string color, float from, int onCourse, StreakRack rack)
        {
            Transform root = Child(name, post, post.position).transform;
            Transform arm = Child("Arm", root, root.position).transform;
            string size = $"{Mathf.RoundToInt(reach * 10f)}";
            var lies = new Vector3(90f, 0f, 0f);
            Part(arm, "Log", Turned($"Log{size}", 10, new Vector2(0f, -reach), new Vector2(0.1f, -reach), new Vector2(0.1f, reach), new Vector2(0f, reach)), Paint("wood"), Vector3.up * high, lies);
            foreach (float end in new[] { -reach + 0.45f, reach - 0.45f })
            {
                Part(arm, "Pad", Turned("BeamPad", 12, new Vector2(0f, -0.42f), new Vector2(0.13f, -0.42f), new Vector2(0.15f, 0f), new Vector2(0.13f, 0.42f), new Vector2(0f, 0.42f)), Paint(color), new Vector3(0f, high, end), lies);
            }

            var beam = root.gameObject.AddComponent<SweepBeam>();
            Set(beam, ("_joinManager", kit.Party), ("_config", kit.Config), ("_arm", arm), ("_reach", reach), ("_from", from), ("_onCourse", onCourse));
            if (rack != null)
            {
                Set(beam, ("_rack", rack));
            }
        }

        /// <summary>Bows that hang from a frame across the lane; one runs through between them.</summary>
        static void Lane(Kit kit, string name, Vector3 middle, float fromX, float toX, float depth, int count, bool onCourse, StreakRack rack)
        {
            float apart = depth / count, half = depth * 0.5f + 0.35f;
            Transform root = Child(name, kit.Live, middle).transform;
            Transform frame = Child("Bow Frame", kit.Still, new Vector3(fromX, middle.y, middle.z)).transform;
            string size = $"{Mathf.RoundToInt(half * 10f)}";
            for (int side = -1; side <= 1; side += 2)
            {
                Part(frame, "Post", Post("BowPost", 0.13f, 2.9f), Paint("wood"), Vector3.forward * (side * half));
                Solid(frame, "Post", new Vector3(0.24f, 2.9f, 0.24f), new Vector3(0f, 1.45f, side * half));
            }

            Part(frame, "Bar", Block($"BowBar{size}", new Vector3(0.18f, 0.18f, half * 2f + 0.5f)), Paint("oak"), Vector3.up * 2.72f);
            var bows = new Object[count];
            var nocked = new Object[count];
            var flying = new Object[count];
            for (int i = 0; i < count; i++)
            {
                float z = (i - (count - 1) * 0.5f) * apart;
                Part(frame, "Rope", Post("BowRope", 0.02f, 0.82f), Paint("cream"), new Vector3(0f, 1.9f, z));
                bows[i] = Held("FrontBow", $"Bow {i + 1}", root, new Vector3(fromX, middle.y + kit.Config.ArrowHeight, middle.z + z));
                nocked[i] = Held("FrontArrow", $"Nocked Arrow {i + 1}", root, middle);
                flying[i] = Held("FrontArrow", $"Flying Arrow {i + 1}", root, middle);
            }

            var lane = root.gameObject.AddComponent<ArrowLane>();
            Set(lane, ("_joinManager", kit.Party), ("_config", kit.Config), ("_fromX", fromX), ("_toX", toX), ("_depth", depth), ("_onCourse", onCourse), ("_bows", bows), ("_nocked", nocked),
                ("_flying", flying), ("_glint", kit.Glint));
            if (rack != null)
            {
                Set(lane, ("_rack", rack));
            }
        }

        /// <summary>One of the soldiers' own bows or arrows, pointing along Z.</summary>
        static Transform Held(string model, string name, Transform parent, Vector3 at)
        {
            Transform holder = Child(name, parent, at).transform;
            Animator thing = WarFrontSceneBuilder.PlacePerson(WarFrontSceneBuilder.SoldierFolder, model, holder, Vector3.zero, shadows: false, null);
            Object.DestroyImmediate(thing);
            return holder;
        }

        /// <summary>A wall of straw in which the arrows end.</summary>
        static void Straw(Kit kit, Vector3 at, float wide)
        {
            Transform root = Child("Straw", kit.Still, at).transform;
            Part(root, "Bales", Block("Straw", new Vector3(0.7f, 1.8f, wide), 0.14f), Paint("straw"), Vector3.up * 0.88f);
            foreach (float high in new[] { 0.45f, 1.35f })
            {
                Part(root, "Rope", Block("StrawRope", new Vector3(0.76f, 0.07f, wide + 0.06f), 0.02f), Paint("oak"), Vector3.up * high);
            }

            Solid(root, "Bales", new Vector3(0.7f, 1.8f, wide), Vector3.up * 0.9f);
        }

        /// <summary>One for each player, as the memories of the tutorial have them.</summary>
        static Object[] Attackers(Transform root)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(TutorialStretchBuilder.AssassinModelPath);
            var look = AssetDatabase.LoadAssetAtPath<Material>(TutorialStretchBuilder.AssassinMaterialPath);
            Object[] clips = TutorialStretchBuilder.LoadClips(TutorialStretchBuilder.MemoriesPath);
            var made = new Object[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < made.Length; i++)
            {
                Transform one = Child($"Attacker {i + 1}", root, root.position).transform;
                // The model looks the other way.
                Transform axis = Child("Axis", one, one.position, Quaternion.Euler(0f, 180f, 0f)).transform;
                GameObject body = TutorialStretchBuilder.InstantiateVisual(model, axis, "Assassin", look);
                foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = false;
                }

                var animator = body.AddComponent<Animator>();
                made[i] = one.gameObject.AddComponent<PracticeAttacker>();
                Set(made[i], ("_animator", animator), ("_clips", clips), ("_bladeTip", BladeTip(body, "hand_r")));
            }

            return made;
        }

        /// <summary>Of everything that moves only with the hand the point furthest from it, in that bone's space.</summary>
        static Vector3 BladeTip(GameObject model, string hand)
        {
            Vector3 tip = Vector3.zero;
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int bone = System.Array.FindIndex(skin.bones, one => one != null && one.name == hand);
                if (bone < 0)
                {
                    continue;
                }

                Vector3[] points = skin.sharedMesh.vertices;
                BoneWeight[] weights = skin.sharedMesh.boneWeights;
                Matrix4x4 toHand = skin.sharedMesh.bindposes[bone];
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 point = toHand.MultiplyPoint3x4(points[i]);
                    tip = weights[i].boneIndex0 == bone && weights[i].weight0 > 0.99f && point.sqrMagnitude > tip.sqrMagnitude ? point : tip;
                }
            }

            return tip;
        }

        // ---- Upgrades to try out -----------------------------------------------------------------------------------------

        /// <summary>In the middle of the pad for strikes, so that one goes from the flower to the dummies and sees what they show.</summary>
        static void BuildUpgrades(Kit kit)
        {
            Vector3 stoneAt = On(kit, -23f, 3.4f, 1f);
            Transform root = Child("Upgrades", kit.Live, stoneAt).transform;
            var flowers = new Object[3];
            for (int i = 0; i < flowers.Length; i++)
            {
                flowers[i] = Flower(root, On(kit, -23f + (i - 1) * 2.5f, i == 1 ? 1.1f : 0.5f, 1f), i);
            }

            Transform stone = Child("Upgrade Stone", root, stoneAt).transform;
            Part(stone, "Stone", Turned("CallStone", 7, new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.55f, 0.4f), new Vector2(0.46f, 1.35f), new Vector2(0.22f, 1.75f), new Vector2(0f, 1.8f)), Paint("slate"), Vector3.zero);
            Part(stone, "Foot", Disc("CallFoot", 0.95f, 0.22f), Paint("stone"), Vector3.zero);
            Bloom(stone, new Vector3(0f, 0.98f, -0.55f), new Vector3(-84f, 0f, 0f), 2, 0.42f);
            Capsule(stone.gameObject, 0.55f, 1.8f);
            var bench = root.gameObject.AddComponent<UpgradeBench>();
            Set(bench, ("_joinManager", kit.Party), ("_stone", stone.gameObject.AddComponent<StrikePlate>()), ("_flowers", flowers));
        }

        /// <summary>One of the three, in a pot: a bud, half open, or in full bloom.</summary>
        static StrikePlate Flower(Transform parent, Vector3 at, int open)
        {
            Transform flower = Child($"Flower {open}", parent, at).transform;
            Part(flower, "Pot", Turned("FlowerPot", 12, new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.46f, 0.42f), new Vector2(0.52f, 0.42f), new Vector2(0.52f, 0.54f), new Vector2(0.4f, 0.54f), new Vector2(0f, 0.5f)), Paint("cream"), Vector3.zero);
            float high = 0.75f + 0.2f * open;
            Part(flower, "Stem", Post("FlowerStem", 0.05f, 1f), Paint("leaf"), Vector3.up * 0.48f).transform.localScale = new Vector3(1f, high - 0.42f, 1f);
            for (int i = 0; i < 2; i++)
            {
                GameObject leaf = Part(flower, "Leaf", Turned("Leaf", 8, new Vector2(0f, 0f), new Vector2(0.09f, 0.16f), new Vector2(0f, 0.42f)), Paint("leaf"), Vector3.up * (0.62f + 0.1f * i), new Vector3(58f, 70f + 180f * i, 0f));
                leaf.transform.localScale = new Vector3(1f, 1f, 0.3f);
            }

            Bloom(flower, Vector3.up * high, new Vector3(-24f, 0f, 0f), open, 1f);
            Capsule(flower.gameObject, 0.5f, 1.5f);
            return flower.gameObject.AddComponent<StrikePlate>();
        }

        /// <param name="open">0 a bud, 1 half open, 2 wide open.</param>
        static void Bloom(Transform parent, Vector3 at, Vector3 turn, int open, float scale)
        {
            Transform bloom = Child("Bloom", parent, parent.position).transform;
            bloom.localPosition = at;
            bloom.localRotation = Quaternion.Euler(turn);
            bloom.localScale = Vector3.one * scale;
            Mesh petal = Turned("FlowerPetal", 10, new Vector2(0f, 0f), new Vector2(0.1f, 0.12f), new Vector2(0.15f, 0.3f), new Vector2(0.09f, 0.46f), new Vector2(0f, 0.52f));
            int petals = open == 2 ? 8 : 5;
            float leans = open == 0 ? 7f : open == 1 ? 38f : 74f;
            for (int i = 0; i < petals; i++)
            {
                GameObject one = Part(bloom, "Petal", petal, Paint(open == 0 ? "violet" : i % 2 == 0 ? "gold" : "cream"), Vector3.zero, Vector3.zero);
                one.transform.localRotation = Quaternion.Euler(0f, i * 360f / petals, 0f) * Quaternion.Euler(leans, 0f, 0f);
                one.transform.localScale = new Vector3(1f, open == 0 ? 0.8f : 1f, 0.35f);
            }

            if (open > 0)
            {
                Ball(bloom, ArenaSceneBuilder.GlowMaterial("GiftFlask", new Color(1f, 0.78f, 0.36f), 0.95f), Vector3.up * 0.06f, open == 2 ? 0.24f : 0.16f);
            }
        }

        // ---- The ring ----------------------------------------------------------------------------------------------------

        static void BuildRing(Kit kit, BossGuests guests, FoeList foes)
        {
            Vector3 middle = On(kit, Ring.x, Ring.z, Ring.y);
            Transform root = Child("Ring", kit.Live, middle).transform;
            var caller = root.gameObject.AddComponent<RingCaller>();
            Set(caller, ("_joinManager", kit.Party), ("_config", kit.Config), ("_foes", foes), ("_guests", guests));

            Vector3 at = On(kit, 3.9f, -19.2f, Ring.y);
            Transform stone = Child("Call Stone", root, at).transform;
            Part(stone, "Stone", Turned("CallStone", 7, new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.55f, 0.4f), new Vector2(0.46f, 1.35f), new Vector2(0.22f, 1.75f), new Vector2(0f, 1.8f)), Paint("slate"), Vector3.zero);
            Part(stone, "Foot", Disc("CallFoot", 0.95f, 0.22f), Paint("stone"), Vector3.zero);
            Light(stone, "Sign", Band("CallSign", 0.24f, 0.035f), ArenaSceneBuilder.GlowMaterial("CallSign", new Color(0.62f, 0.4f, 1f), 0.95f), new Vector3(0f, 0.95f, -0.52f), new Vector3(84f, 0f, 0f));
            Collider solid = Capsule(stone.gameObject, 0.55f, 1.8f);
            var plate = stone.gameObject.AddComponent<StrikePlate>();
            Set(root.gameObject.AddComponent<CallPanel>(), ("_joinManager", kit.Party), ("_ring", caller), ("_stone", plate));
            Sign(kit, at, 2.2f, SignAct.Light);

            BuildMist(kit, root, middle, caller, solid);
        }

        /// <summary>Mist round the whole ring, low where the camera looks over it.</summary>
        static void BuildMist(Kit kit, Transform root, Vector3 middle, RingCaller caller, Collider stone)
        {
            const int parts = 12;
            GameObject mist = Child("Mist", root, middle);
            float wide = 2f * kit.Config.RingRadius * Mathf.Tan(Mathf.PI / parts);
            for (int i = 0; i < parts; i++)
            {
                float yaw = i * 360f / parts;
                Vector3 outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                SaltcoastUpperBuilder.Barrier($"Mist {i + 1}", mist.transform, middle + outward * kit.Config.RingRadius, wide, yaw, MistGateBuilder.Valley, low: outward.z < -0.3f);
            }

            mist.SetActive(false);
            Set(root.gameObject.AddComponent<RingEdge>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_ring", caller), ("_mist", mist), ("_stone", stone),
                ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()));
        }

        // ---- The obstacle course -----------------------------------------------------------------------------------------

        static void BuildCourse(Kit kit, GameObject hud)
        {
            // The gate, and the lane under fire behind it.
            Vector3 gate = On(kit, 14.6f, -6.2f, 0f);
            Arch(kit, On(kit, 16.2f, -6.6f, 0f));
            Vector3 lane = On(kit, 24.5f, -7f, 0.3f);
            Lane(kit, "Course Arrows", lane, 31.6f, 17.6f, 4.2f, 5, onCourse: true, null);
            Sign(kit, On(kit, 20f, -7f, 0.3f), 2.9f, SignAct.Roll);

            // Two beams at one post, one against the other.
            Vector3 beams = On(kit, 37f, 0f, 1f);
            Transform post = Child("Course Beams", kit.Live, beams).transform;
            BeamPost(post, 1.7f);
            Beam(kit, post, "Lower Beam", 4.5f, 0.17f, "orange", 90f, 0, null);
            Beam(kit, post, "Upper Beam", 4.5f, 0.4f, "cream", 0f, 1, null);
            Sign(kit, On(kit, 34.6f, -2.6f, 1f), 2.6f, SignAct.Jump);

            BuildStones(kit);
            BuildRafts(kit);

            Vector3 hill = On(kit, 8.8f, 40.9f, 7.5f);
            StrikerMast mast = BuildMast(kit, On(kit, 3.4f, 40f, 7.6f));

            var clocks = InkUi.Child<CourseClocks>("Course Clocks", hud.transform);
            InkUi.Stretch(clocks);
            Vector3[] places =
            {
                gate, On(kit, 32.9f, -4.8f, 0.6f), On(kit, 37f, 5.3f, 1.1f), On(kit, 37f, 20.6f, 2f), On(kit, 33.9f, 31.7f, 5.6f), On(kit, 30.8f, 36.6f, 6.8f), hill,
            };
            Set(kit.Live.gameObject.AddComponent<ObstacleCourse>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_places", places), ("_mast", mast), ("_clocks", clocks),
                ("_waterLow", new Vector3(33.2f, -4f, 5.9f)), ("_waterHigh", new Vector3(41f, 0.5f, 18.1f)));
        }

        /// <summary>Two posts and a cloth between them: here one sets out.</summary>
        static void Arch(Kit kit, Vector3 at)
        {
            const float half = 1.9f;
            Transform root = Child("Start Gate", kit.Still, at).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root, "Post", Post("ArchPost", 0.16f, 3.3f), Paint("wood"), new Vector3(0f, -0.1f, side * half));
                Part(root, "Ring", Band("ArchRing", 0.17f, 0.06f), Paint("orange"), new Vector3(0f, 2.3f, side * half));
                Solid(root, "Post", new Vector3(0.3f, 3.3f, 0.3f), new Vector3(0f, 1.6f, side * half));
            }

            Part(root, "Bar", Block("ArchBar", new Vector3(0.2f, 0.2f, half * 2f + 0.7f)), Paint("oak"), Vector3.up * 3.05f);
            Part(root, "Cloth", Block("ArchCloth", new Vector3(0.06f, 0.6f, half * 2f - 0.4f), 0.02f), Paint("orange"), Vector3.up * 2.66f);
        }

        static void BuildStones(Kit kit)
        {
            // From bank to bank: one that stays, one that goes down under whoever dawdles, two that the gong calls.
            Vector2[] at = { new Vector2(36.1f, 8f), new Vector2(38f, 10.6f), new Vector2(36.1f, 13.2f), new Vector2(37.8f, 15.8f) };
            int[] kinds = { 0, 1, 2, 2 };
            Transform root = Child("Stepping Stones", kit.Live, new Vector3(37f, 1.4f, 12f)).transform;
            Mesh shape = Turned("SteppingStone", 11, new Vector2(0f, -1.5f), new Vector2(0.62f, -1.5f), new Vector2(0.86f, -0.18f), new Vector2(0.78f, 0f), new Vector2(0f, 0f));
            var stones = new Object[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                Transform stone = Child($"Stone {i + 1}", root, new Vector3(at[i].x, 1.4f, at[i].y)).transform;
                Part(stone, "Stone", shape, Paint(kinds[i] == 0 ? "stone" : kinds[i] == 1 ? "straw" : "bronze"), Vector3.zero, new Vector3(0f, i * 47f, 0f));
                var solid = stone.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh = shape;
                solid.convex = true;
                stones[i] = stone;
            }

            PracticeTarget gong = Hanging(kit, "Course Gong", On(kit, 39.7f, 4.6f, 1.1f), "orange");
            MoveSign(kit, gong.transform.position, PlayerAbility.AerialSlash, 4f);
            Board(kit, PlayerAbility.AerialSlash, On(kit, 34.3f, 5f, 1.1f));
            Set(root.gameObject.AddComponent<SteppingStones>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_stones", stones), ("_kinds", kinds), ("_gong", gong));
        }

        static void BuildRafts(Kit kit)
        {
            const float half = 1.3f;
            // Where the ravine really begins and ends, from the crag's top to the hill's.
            Vector3 from = new Vector3(28f, 6.8f, 37f), to = new Vector3(12f, 7.4f, 41f), way = to - from;
            float near = Edge(kit, from, way, 0f, 1), far = Edge(kit, from, way, 1f, -1), length = new Vector2(way.x, way.z).magnitude;
            Vector3 At(float metres)
            {
                Vector3 at = from + way * (metres / length);
                at.y = Mathf.Lerp(from.y, to.y, Mathf.InverseLerp(near * length, far * length, metres));
                return at;
            }

            // The first lies against the crag and stops a leap short of the second; that one comes to it and goes on nearly to the hill.
            float start = near * length + half + 0.15f, end = far * length - half - 1.3f, open = end - start;
            Vector3[] begins = { At(start), At(start + open * 0.73f) }, ends = { At(start + open * 0.36f), At(end) };
            Mesh deck = Block("RaftDeck", new Vector3(half * 2f, 0.22f, half * 2f), 0.06f), rail = Block("RaftRail", new Vector3(half * 2f + 0.16f, 0.16f, 0.22f), 0.05f);
            var rafts = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                Transform raft = Child($"Raft {i + 1}", kit.Live, begins[i]).transform;
                Part(raft, "Deck", deck, Paint("wood"), Vector3.down * 0.11f);
                foreach (float side in new[] { -0.8f, 0f, 0.8f })
                {
                    Part(raft, "Beam", rail, Paint(i == 0 ? "violet" : "orange"), new Vector3(0f, -0.26f, side));
                }

                Box(raft.gameObject, new Vector3(half * 2f, 0.3f, half * 2f), Vector3.down * 0.15f);
                rafts[i] = raft;
            }

            Vector3 disc = On(kit, 29.2f, 39f, 6.8f);
            (StrikePlate plate, Renderer face) = EchoDisc(kit, kit.Live, disc, 0f);
            Set(kit.Live.gameObject.AddComponent<MovingPlatformRiders>(), ("_joinManager", kit.Party), ("_config", kit.Config), ("_rafts", rafts), ("_from", begins), ("_to", ends),
                ("_half", half), ("_disc", plate), ("_face", face));
            Sign(kit, disc, 3f, SignAct.EchoThenLight);
            Gift(kit, PracticeGift.Echo, On(kit, 32f, 36.4f, 6.8f));
        }

        /// <summary>From one end of a line inwards: where the ground first falls away (0 to 1 along the line).</summary>
        static float Edge(Kit kit, Vector3 from, Vector3 way, float at, int step)
        {
            const int steps = 160;
            float level = from.y + way.y * at;
            for (int i = 0; i < steps / 2; i++)
            {
                float share = at + step * i / (float)steps;
                Vector3 there = from + way * share;
                if (!(Land(kit, there.x, there.z, level) >= level - 0.35f))
                {
                    return share;
                }
            }

            return at;
        }

        static StrikerMast BuildMast(Kit kit, Vector3 at)
        {
            const float high = 6.2f, behind = 2.1f;
            Transform root = Child("Striker Mast", kit.Live, at).transform;
            Transform stake = Child("Stake", root, at).transform;
            (Transform body, Collider _) = Stake(stake, "orange");
            var plate = body.gameObject.AddComponent<StrikePlate>();

            Transform mast = Child("Mast", root, at + Vector3.forward * behind).transform;
            Part(mast, "Pole", Turned("Mast", 12, new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.24f, 0.5f), new Vector2(0.15f, high), new Vector2(0f, high)), Paint("wood"), Vector3.zero);
            for (int i = 1; i <= 5; i++)
            {
                Part(mast, "Mark", Band("MastMark", 0.23f, 0.045f), Paint(i % 2 == 0 ? "cream" : "orange"), Vector3.up * (i * 0.95f), default, 1f - i * 0.045f);
            }

            Part(mast, "Arm", Block("MastArm", new Vector3(0.16f, 0.16f, 0.9f)), Paint("oak"), new Vector3(0f, high - 0.12f, -0.35f));
            Solid(mast, "Pole", new Vector3(0.5f, high, 0.5f), Vector3.up * (high * 0.5f));
            StrikeBell bell = TideLockSceneBuilder.Bell(root, mast.position, "Course Bell");
            bell.transform.position = mast.position + new Vector3(0f, high - 0.25f, -0.62f);

            Vector3 tilt = new Vector3(32f, 0f, 0f);
            var wreath = Child("Wreath", root, mast.position + new Vector3(0f, 2.55f, -0.45f), Quaternion.Euler(tilt)).AddComponent<SpriteRenderer>();
            Fit(wreath, ThingsToFindConfig.Load().Wreath, 1.75f);
            var best = Child("Best Time", root, mast.position + new Vector3(0f, 2.55f, -0.6f)).AddComponent<WorldNumber>();
            Set(best, ("_height", 0.42f));

            Transform low = Child("Low", root, mast.position + new Vector3(0f, 0.4f, -0.4f)).transform, top = Child("High", root, mast.position + new Vector3(0f, high - 0.9f, -0.62f)).transform;
            var striker = root.gameObject.AddComponent<StrikerMast>();
            Set(striker, ("_joinManager", kit.Party), ("_stake", plate), ("_stakeBody", body), ("_low", low), ("_high", top), ("_bell", bell), ("_wreath", wreath), ("_best", best));
            MoveSign(kit, at, PlayerAbility.PlungingSmash);
            Board(kit, PlayerAbility.PlungingSmash, at + new Vector3(-2.3f, 0f, 1.7f));
            return striker;
        }

        // ---- Signs -------------------------------------------------------------------------------------------------------

        static void Sign(Kit kit, Vector3 at, float over, SignAct act, float reach = 0f)
        {
            Set(Child($"Sign {act}", kit.Live, at + Vector3.up * over).AddComponent<PracticeSign>(), ("_act", (int)act), ("_reach", reach));
        }

        static void MoveSign(Kit kit, Vector3 at, PlayerAbility move, float reach = 0f)
        {
            Set(Child($"Sign {move}", kit.Live, at + Vector3.up).AddComponent<PracticeSign>(), ("_isMove", true), ("_move", (int)move), ("_reach", reach));
        }

        /// <summary>A small board with the picture of the move that belongs here, to be seen from afar.</summary>
        static void Board(Kit kit, PlayerAbility move, Vector3 at)
        {
            const float lean = 28f;
            Transform root = Child($"Board {move}", kit.Still, at).transform;
            Part(root, "Post", Post("BoardPost", 0.08f, 1f), Paint("oak"), Vector3.zero);
            Part(root, "Board", Block("Board", new Vector3(1.25f, 1.05f, 0.09f), 0.04f), Paint("wood"), Vector3.up * 1.35f, new Vector3(lean, 0f, 0f));
            Quaternion faces = Quaternion.Euler(lean, 0f, 0f);
            Vector3 front = at + Vector3.up * 1.35f - faces * Vector3.forward * 0.07f;
            Part(root, "Paper", Block("BoardPaper", new Vector3(1.07f, 0.88f, 0.03f), 0.01f), Paint("cream"), front - at, new Vector3(lean, 0f, 0f));
            var picture = Child("Picture", root, front - faces * Vector3.forward * 0.03f, faces).AddComponent<SpriteRenderer>();
            Fit(picture, EchoGlyphs.Load().Moves.ElementAtOrDefault((int)move), 0.98f, 0.8f);
            picture.color = new Color(0.2f, 0.15f, 0.2f);
            Solid(root, "Board", new Vector3(0.9f, 1.7f, 0.3f), Vector3.up * 0.85f);
        }

        /// <summary>A picture so large that it fits in there.</summary>
        static void Fit(SpriteRenderer on, Sprite picture, float wide, float high = 0f)
        {
            on.sprite = picture;
            if (picture == null)
            {
                Debug.LogWarning($"[Echo] {on.transform.parent.name} of the training ground has no picture.");
                return;
            }

            Vector2 size = picture.bounds.size;
            on.transform.localScale = Vector3.one * Mathf.Min(wide / size.x, (high > 0f ? high : wide) / size.y);
        }

        // ---- Small things ------------------------------------------------------------------------------------------------

        /// <summary>On the land there; the plan's height where no land is.</summary>
        static Vector3 On(Kit kit, float x, float z, float plan)
        {
            float? land = Land(kit, x, z, plan);
            if (land == null)
            {
                Debug.LogWarning($"[Echo] The training ground has no land at ({x}, {z}); the plan's height is taken.");
            }

            return new Vector3(x, land ?? plan, z);
        }

        /// <summary>How high somebody could stand there, nearest to the plan; null where there is nothing, or only a wall.</summary>
        static float? Land(Kit kit, float x, float z, float plan)
        {
            float? best = null;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 40f, z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Of what lies over one another, a tree's crown and the ground, what is nearest to the plan.
                if (hit.transform.IsChildOf(kit.Land) && hit.normal.y > 0.5f && (best == null || Mathf.Abs(hit.point.y - plan) < Mathf.Abs(best.Value - plan)))
                {
                    best = hit.point.y;
                }
            }

            return best;
        }

        static BoxCollider Box(GameObject on, Vector3 size, Vector3 middle)
        {
            var box = on.AddComponent<BoxCollider>();
            box.size = size;
            box.center = middle;
            return box;
        }

        static CapsuleCollider Capsule(GameObject on, float radius, float high)
        {
            var capsule = on.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = high;
            capsule.center = Vector3.up * (high * 0.5f);
            return capsule;
        }

        /// <summary>Something unseen that stands in the way.</summary>
        static void Solid(Transform root, string name, Vector3 size, Vector3 middle) => Box(Child($"{name} Solid", root, root.position, root.rotation), size, middle);

        /// <summary>What a blade meets there, without standing in anybody's way.</summary>
        static Collider Reach(Transform root, Vector3 middle, float radius)
        {
            var reach = root.gameObject.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.center = middle;
            reach.radius = radius;
            return reach;
        }

        static Renderer Ball(Transform parent, Material light, Vector3 at, float wide)
        {
            GameObject ball = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Glow", parent, light);
            ball.transform.localPosition = at;
            ball.transform.localScale = Vector3.one * wide;
            var renderer = ball.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
