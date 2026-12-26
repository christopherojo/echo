using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Capital;
using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Where the friend stands in each kingdom and what he works at there (Art/Blender/Claude/Lamplighter). Each stage's builder calls its
    /// own one here when all else is placed. Nothing of it is solid but the war's beam while it lies across the road.
    /// </summary>
    public static class LamplighterStages
    {
        const string Source = "Art/Blender/Claude/Lamplighter/FBX", Folder = "Assets/Echo/Art/Environments/Lamplighter", ConfigPath = "Assets/Echo/Config/Lamplighter.asset";

        /// <summary>From the ring of a lamp down to its light, and up to the wheel of the mast (m).</summary>
        const float LampHeart = 0.34f, MastWheel = 3.2f;

        /// <summary>The place on the ground there whose height is about this. The stage's own colliders say how high exactly.</summary>
        static Vector3 On(float x, float about, float z)
        {
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, about + 1.3f, z), Vector3.down, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(hit => hit.normal.y > 0.5f && !(hit.collider is CharacterController)).ToArray();
            if (hits.Length == 0)
            {
                throw new InvalidOperationException($"The friend has no ground at ({x}, {about}, {z}).");
            }

            return hits.OrderByDescending(hit => hit.point.y).First().point;
        }

        static Vector3 Heading(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        // ---- Models --------------------------------------------------------------------------------------------------------

        /// <summary>Brings the models in. LamplighterBuilder.Build does it; a stage that is built without that does it once.</summary>
        internal static void ImportModels()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["LF_painted"] = MillToSaltcoastBuilder.PaintedMaterial("LF_painted", outlined: true, Folder),
                ["LF_glow"] = Unshaded("LF_glow", new Color(2.2f, 1.45f, 0.58f), Folder),
            };
            foreach (string file in Directory.GetFiles(Source, "LF_*.fbx"))
            {
                MillToSaltcoastBuilder.ImportModel(file, $"{Folder}/{Path.GetFileName(file)}", materials);
            }
        }

        static Transform Thing(string module, Transform parent, Vector3 at, float yaw = 0f)
        {
            Transform holder = Child(module.Substring(3), parent, at, Quaternion.Euler(0f, yaw, 0f)).transform;
            GameObject model = Model(module, holder, Folder);
            if (module == "LF_Flame" || module == "LF_LampGlass" || module == "LF_Broth")
            {
                foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            return holder;
        }

        static WarmLight Warm(Transform parent, Vector3 at, Object[] shows, Transform fire, bool burns, float reach, float halo)
        {
            var warm = Child("Warm Light", parent, at).AddComponent<WarmLight>();
            Set(warm, ("_shows", shows), ("_burnsFirst", burns), ("_reach", reach), ("_halo", halo), ("_light", LanternKeeperBuilder.Light()));
            if (fire != null)
            {
                Set(warm, ("_fire", fire));
            }

            return warm;
        }

        static Object[] Renderers(Transform of) => of.GetComponentsInChildren<Renderer>().Cast<Object>().ToArray();

        /// <summary>A lamp like his own, by the ring it hangs from.</summary>
        static WarmLight Lamp(Transform parent, Vector3 ring, bool burns, float reach = 7f, float halo = 1.8f)
        {
            Transform lamp = Thing("LF_Lamp", parent, ring), glass = Thing("LF_LampGlass", lamp, ring);
            return Warm(lamp, ring + Vector3.down * LampHeart, Renderers(glass), null, burns, reach, halo);
        }

        /// <summary>A lamp on a crooked staff.</summary>
        static WarmLight LampOnStaff(Transform parent, Vector3 at, bool burns, float reach = 7f, float halo = 1.8f)
        {
            Transform stand = Thing("LF_Stand", parent, at);
            return Lamp(stand, at + new Vector3(0.3f, 1.52f, 0f), burns, reach, halo);
        }

        static StretchedRope Rope(Transform parent, Transform from, Transform to)
        {
            StretchedRope rope = Thing("LF_Rope", parent, from.position).gameObject.AddComponent<StretchedRope>();
            Set(rope, ("_from", from), ("_to", to));
            rope.Stretch();
            return rope;
        }

        // ---- The meeting ---------------------------------------------------------------------------------------------------

        static Transform Root(bool lights)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/LF_Lamp.fbx") == null)
            {
                ImportModels();
            }

            var root = new GameObject("Friend on the Way");
            if (lights)
            {
                root.AddComponent<FriendLights>();
            }

            return root.transform;
        }

        static T Meet<T>(Transform root, PlayerJoinManager joinManager, Vector3 at, float yaw, string waits = "Idle", Vector3? middle = null, bool helpsFirst = false)
            where T : FriendHelp
        {
            LanternFriend friend = LamplighterBuilder.PlaceFriend(root, at, at + Heading(yaw));
            T help = root.gameObject.AddComponent<T>();
            Set(root.gameObject.AddComponent<Lamplighter>(), ("_joinManager", joinManager), ("_config", ArenaSceneBuilder.LoadOrCreateAsset<LamplighterConfig>(ConfigPath)),
                ("_friend", friend), ("_help", help), ("_waits", waits), ("_middle", middle ?? at), ("_helpsFirst", helpsFirst));

            // He comes after the stage has been tidied, and brings paints that are the same as each other or as the stage's own.
            ScenePerfOptimizer.DeduplicateIdenticalMaterials(root.gameObject.scene.GetRootGameObjects().Select(one => one.transform));
            return help;
        }

        /// <summary>Before the bridge to the village. The party has long come back to here (Tutorial.asset, second checkpoint); now one sees where.</summary>
        internal static void Awakening(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: false);
            Vector3 at = On(6.7f, 0f, 96f), shrine = On(5.8f, 0f, 95f);
            root.position = shrine;
            CheckpointMarks marks = CheckpointMarks.Load();
            CheckpointMarks.Stand stand = marks.For("Awakening");
            var bowl = (GameObject)PrefabUtility.InstantiatePrefab(stand.Model, root);
            bowl.transform.position = shrine;
            bowl.name = "First Shrine";
            var fire = (GameObject)PrefabUtility.InstantiatePrefab(marks.Flame, root);
            fire.transform.position = shrine + stand.Flame;
            fire.transform.localScale = Vector3.one * stand.Size;
            foreach (Renderer part in fire.GetComponentsInChildren<Renderer>())
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            WarmLight flame = Warm(root, shrine + stand.Flame + Vector3.up * 0.3f, Renderers(fire.transform), fire.transform, false, 9f, 2.4f);
            Set(Meet<ShrineHelp>(root, joinManager, at, 200f), ("_flame", flame));
        }

        /// <summary>The silent road before the square with the compass.</summary>
        internal static void WarFront(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: false);
            Vector3 foot = On(16.2f, 0f, 285.5f), at = On(16.9f, 0f, 285.6f);
            Transform post = Thing("LF_GateFoot", root, foot), boom = Thing("LF_Boom", post, foot + Vector3.up * 1.05f);
            Transform wheel = Child("Wheel", post, foot + Vector3.up * 2.86f).transform, eye = Child("Eye", boom, boom.position + Vector3.left * 2.4f).transform;
            Transform cleat = Child("Cleat", post, foot + new Vector3(0.12f, 1.1f, -0.4f)).transform;
            Rope(root, wheel, eye);
            StretchedRope chain = Rope(root, wheel, cleat);
            var block = boom.gameObject.AddComponent<BoxCollider>();
            block.center = new Vector3(-4f, -0.1f, 0f);
            block.size = new Vector3(7.8f, 1.7f, 0.5f);
            GateHelp gate = Meet<GateHelp>(root, joinManager, at, 185f, middle: new Vector3(12f, foot.y, 285.5f), helpsFirst: true);
            Set(gate, ("_boom", boom), ("_block", block), ("_chain", chain));
        }

        /// <summary>Where the stairs come down to the field, and lamps on what stays dry.</summary>
        internal static void SaltPans(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: true);
            var dry = new[] { On(-2.2f, 1.3f, 31.6f), On(13.2f, 1.29f, 32.4f), On(-2.6f, 1.3f, 36.6f), On(-11.6f, 1.32f, 24.4f), On(-12.6f, 1.36f, 35.6f), On(13.4f, 1.31f, 43.6f) };
            Object[] lamps = dry.Select(at => (Object)LampOnStaff(root, at, burns: false, halo: 2.2f)).ToArray();
            Set(Meet<LampPathHelp>(root, joinManager, On(16.6f, 2.43f, 12.6f), 215f), ("_lamps", lamps), ("_tide", Object.FindAnyObjectByType<PansTide>()));
        }

        /// <summary>At the edge of the yard with the lift, after the guards of the wood road.</summary>
        internal static void Greenwood(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: true);
            Vector3 fire = On(-12f, 6.97f, 100.2f), at = On(-10.6f, 6.98f, 101.6f);
            root.position = fire;
            Thing("LF_FirePlace", root, fire);
            Thing("LF_Seat", root, On(-10.4f, 6.98f, 101.9f), 215f);
            Transform flame = Thing("LF_Flame", root, fire), broth = Thing("LF_Broth", root, fire);
            WarmLight warm = Warm(root, fire + Vector3.up * 0.45f, Renderers(flame).Concat(Renderers(broth)).ToArray(), flame, true, 8f, 2.4f);
            Set(Meet<FireHelp>(root, joinManager, at, 215f, waits: "Sit"), ("_fire", warm));
        }

        /// <summary>The road along the gorge, above the ramp one has come up.</summary>
        internal static void Highmarch(PlayerJoinManager joinManager)
        {
            const float yaw = 190f;
            Transform root = Root(lights: true);
            Vector3 at = On(26.6f, 12.09f, 53f), far = On(21.2f, 5.03f, 24.9f), near = On(25.2f, 12.17f, 53.3f);
            Thing("LF_Mast", root, far);
            Thing("LF_Mast", root, near);
            Transform farWheel = Child("Far Wheel", root, far + Vector3.up * MastWheel).transform, nearWheel = Child("Near Wheel", root, near + Vector3.up * MastWheel).transform;

            // Its handle comes to his left hand: .26 m left of him and .36 m ahead ("Crank").
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            Vector3 winch = at + facing * new Vector3(-0.94f, 0f, 0.36f);
            Transform foot = Thing("LF_WinchFoot", root, winch, yaw), drum = Thing("LF_Drum", foot, winch + Vector3.up * 1.06f, yaw);
            Transform basket = Thing("LF_Basket", root, farWheel.position);
            Rope(root, farWheel, nearWheel);
            Rope(root, nearWheel, foot);
            Set(Meet<BasketHelp>(root, joinManager, at, yaw), ("_basket", basket), ("_far", farWheel), ("_nearWheel", nearWheel), ("_drum", drum));
        }

        /// <summary>From the snowed-in train up to the wind break, where the gale begins.</summary>
        internal static void BuriedPass(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: true);
            Transform[] drifts = { Thing("LF_Drift", root, On(20.6f, 0.28f, 44.4f), 20f), Thing("LF_Drift", root, On(17.2f, 1.1f, 45.8f), 30f), Thing("LF_Drift", root, On(13.8f, 2.03f, 47.4f), 24f) };
            Vector3[] way = { On(20.5f, 0.3f, 44.8f), On(17f, 1.15f, 46f), On(13.6f, 2.1f, 47.4f), On(11.6f, 3f, 51f) };
            Set(Meet<LeadHelp>(root, joinManager, On(23.6f, -0.43f, 43f), 140f), ("_way", way), ("_drifts", drifts));
        }

        /// <summary>Before the first of the presses, behind the rails.</summary>
        internal static void Ashforge(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: true);
            Vector3 at = On(38.6f, 9.03f, 106f), foot = On(38f, 9f, 105.2f);
            PressWalk presses = Object.FindAnyObjectByType<PressWalk>();
            var press = (Transform)new SerializedObject(presses).FindProperty("_presses").GetArrayElementAtIndex(0).objectReferenceValue;
            Thing("LF_Mast", root, foot);
            Transform wheel = Child("Wheel", root, foot + Vector3.up * MastWheel).transform, cleat = Child("Cleat", root, foot + new Vector3(0.1f, 0.9f, 0f)).transform;
            Transform hammer = press.GetChild(0), ring = Child("Ring", hammer, hammer.position + new Vector3(2f, 1.2f, 2f)).transform;
            Rope(root, wheel, ring);
            StretchedRope chain = Rope(root, wheel, cleat);
            Vector3 bed = press.position;
            Set(Meet<PressHelp>(root, joinManager, at, 190f), ("_presses", presses), ("_chain", chain), ("_bed", bed),
                ("_comingFrom", new Vector3(bed.x - 2.6f, 0f, bed.z - 6f)), ("_comingTo", new Vector3(bed.x + 9f, 0f, bed.z + 6f)));
        }

        /// <summary>His home: the market of the town of lamps.</summary>
        internal static void Fenlight(PlayerJoinManager joinManager)
        {
            const float yaw = -25f;
            Transform root = Root(lights: false);
            Vector3 rack = On(16.7f, 1f, 24.2f), at = On(17.5f, 1f, 23.1f);
            SpareLantern other = Object.FindAnyObjectByType<SpareLantern>();
            Object otherModel = ((Transform)new SerializedObject(other).FindProperty("_model").objectReferenceValue).gameObject;
            Thing("LF_Rack", root, rack, yaw);
            Quaternion turned = Quaternion.Euler(0f, yaw, 0f);
            Vector3 Hook(int i) => rack + turned * new Vector3(-1.9f + 0.76f * i, 1.98f, 0f);
            GameObject taken = null;
            for (int i = 0; i < 5; i++)
            {
                WarmLight lamp = Lamp(root, Hook(i), burns: true, reach: 4f, halo: 1.3f);
                taken = i == 4 ? lamp.transform.parent.gameObject : taken;
            }

            // Out of his hand: off until he has given it. It hangs round the party's light by its ring, as the one in the boat house does.
            GameObject gift = Child("Lamp for You", root, at);
            GameObject model = Child("Lantern", gift.transform, at + Vector3.up * 1.7f);
            Model("FL_Hand", model.transform, FenlightSceneBuilder.Folder).transform.localScale *= 1.35f;
            Warm(model.transform, model.transform.position + Vector3.down * 0.4f, new Object[0], null, true, 4f, 1.6f);
            SpareLantern spare = gift.AddComponent<SpareLantern>();
            Set(spare, ("_joinManager", joinManager), ("_flame", Object.FindAnyObjectByType<Flame>()), ("_model", model.transform), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
            gift.SetActive(false);

            Vector3 empty = Hook(5) - at;
            Set(Meet<RackHelp>(root, joinManager, at, Mathf.Atan2(empty.x, empty.z) * Mathf.Rad2Deg, waits: "Mourn"),
                ("_onHook", taken), ("_gift", spare), ("_giftModel", model), ("_other", other), ("_otherModel", otherModel));
        }

        /// <summary>He isn't there. A lamp of his is, by the road under the pear trees.</summary>
        internal static void LostValley(PlayerJoinManager joinManager)
        {
            Transform root = Root(lights: true);
            Vector3 at = On(-14.6f, 15.2f, 6f);
            WarmLight lamp = LampOnStaff(root, at, burns: true, reach: 8f, halo: 2.6f);
            Object[] ahead = new[] { new Vector2(0f, 26f), new Vector2(0f, 160f) }
                .Select(spot => (Object)Warm(root, OnLand(spot.x, spot.y, "Lost Valley Land") + Vector3.up * 1.7f, new Object[0], null, true, 7f, 3f)).ToArray();

            Vector3 from = OnLand(-12.2f, 3f, "Lost Valley Land");
            Vector3[] way = { from, OnLand(-12.4f, 8f, "Lost Valley Land"), OnLand(-9f, 12.6f, "Lost Valley Land"), OnLand(-5f, 16f, "Lost Valley Land") };
            (NightFigure hooded, Transform carried) = Hooded(root, from);
            Set(root.gameObject.AddComponent<LampLeft>(), ("_joinManager", joinManager), ("_lamp", lamp), ("_ahead", ahead), ("_hooded", hooded), ("_carried", carried),
                ("_walk", WarFrontSceneBuilder.Clip(CharacterBuilder.AnimationsPath, "Walk_Loop")), ("_way", way));
        }

        /// <summary>The hooded one, dark and tall as in the Old Capital's night, with the friend's lamp in his hand.</summary>
        static (NightFigure, Transform) Hooded(Transform root, Vector3 at)
        {
            Transform holder = Child("Hooded Memory", root, at).transform;
            // The model looks backwards: it is turned on a holder of its own, which the clips never touch.
            Transform axis = Child("Axis", holder, at, Quaternion.Euler(0f, 180f, 0f)).transform;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CharacterBuilder.LoadModel(), axis);
            axis.localScale = Vector3.one * 1.28f;
            Material memory = MillToSaltcoastBuilder.ModelMaterial("LF_hooded", "Echo/Memory", Folder);
            memory.SetColor("_Deep", new Color(0.05f, 0.03f, 0.13f));
            memory.SetColor("_Bright", new Color(0.24f, 0.17f, 0.42f));
            memory.SetColor("_Rim", new Color(0.95f, 0.88f, 1f));
            memory.SetFloat("_Alpha", 0.86f);
            memory.SetFloat("_RimStrength", 1.1f);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            Animator animator = model.GetComponentInChildren<Animator>();
            Renderer sword = model.GetComponentsInChildren<Renderer>(true).FirstOrDefault(part => part.name == "Greatsword");
            Transform hand = model.GetComponentsInChildren<Transform>().First(bone => bone.name == "hand_l");
            WarmLight lamp = Lamp(hand, hand.position, burns: true, reach: 5f, halo: 2.2f);
            var figure = holder.gameObject.AddComponent<NightFigure>();
            Set(figure, ("_animator", animator), ("_alpha", 0.86f), ("_lamp", lamp.transform.parent.gameObject));
            if (sword != null)
            {
                Set(figure, ("_sword", sword.gameObject));
            }

            return (figure, lamp.transform.parent);
        }
    }
}
