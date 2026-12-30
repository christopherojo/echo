using System.Linq;
using Echo.Arena;
using Echo.CameraRig;
using Echo.Session;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The endless fight on the land of the combat arena: its stones, where foes step out, the lamps for the night, the view for the
    /// bosses, and what is written on the screen. Call it when the land, the camera and the HUD stand, before the scene is optimized.
    /// </summary>
    public static class EndlessArenaBuilder
    {
        const string ConfigPath = "Assets/Echo/Config/Endless.asset", ViewPath = "Assets/Echo/Config/EndlessView.asset";
        const string LampFolder = "Assets/Echo/Art/Environments/Lamplighter";

        /// <summary>The unseen rail that shuts the floor stands this far from its middle (m), and the lamps a little outside of it.</summary>
        const float RailRadius = 14.2f, LampRadius = 15.3f;

        /// <summary>From the foot of a lamp's staff to the ring the lamp hangs from, and from there down to its light (m).</summary>
        static readonly Vector3 LampRing = new Vector3(0.3f, 1.52f, 0f);
        const float LampHeart = 0.34f;

        static readonly Vector2[] Mouths = { new Vector2(-20f, 8f), new Vector2(20f, 8f), new Vector2(-20f, -7f), new Vector2(20f, -7f), new Vector2(-9f, 21f), new Vector2(9f, 21f) };

        /// <summary>Between the mouths and beside the way in (degrees from the north).</summary>
        static readonly float[] Lamps = { 0f, 46f, 89f, 130f, 160f, 200f, 230f, 271f, 314f };

        /// <summary>In the order of <see cref="EndlessStonePlan"/>, for a land that has none yet.</summary>
        static readonly Vector2[] StonePlaces =
        {
            new Vector2(0f, 0f), new Vector2(-7f, 5f), new Vector2(7f, 5f), new Vector2(-8f, -4f), new Vector2(8f, -4f), new Vector2(0f, 9.5f), new Vector2(-4.4f, -9.4f), new Vector2(4.4f, -9.4f),
        };

        public static void Build(Transform land, PlayerJoinManager joinManager, GameObject hud, BossGuests guests, FoeList foes)
        {
            Physics.SyncTransforms();
            var config = ArenaSceneBuilder.LoadOrCreateAsset<EndlessConfig>(ConfigPath);
            Material ring = ArenaSceneBuilder.GlowMaterial("StandRing", new Color(1f, 0.74f, 0.26f), 0.9f), debris = ArenaSceneBuilder.DebrisMaterial();
            var rig = Object.FindAnyObjectByType<SharedCameraRig>();
            Transform root = new GameObject("Endless Arena").transform;
            Transform middle = Child("Middle", root, Vector3.zero).transform;

            Transform[] mouths = Mouths.Select((at, i) => Mouth(land, root, at, i + 1)).ToArray();
            Transform[] stones = StonePlaces.Select((at, i) => Stone(land, root, at, i + 1)).ToArray();
            var ground = Child("Stones", root, Vector3.zero).AddComponent<ArenaStones>();
            Set(ground, ("_config", config), ("_joinManager", joinManager), ("_stones", stones.Cast<Object>().ToArray()), ("_dustMaterial", debris));
            var carving = Child("Best Wave", stones[0], stones[0].position).AddComponent<EndlessCarving>();

            var rail = Child("Boss Rail", root, Vector3.zero).AddComponent<EndlessRail>();
            Set(rail, ("_joinManager", joinManager), ("_radius", RailRadius), ("_ringMaterial", ring));

            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            Transform lamps = Child("Lamps", root, Vector3.zero).transform;
            Object[] lit = Lamps.Select(angle => (Object)Lamp(land, lamps, angle)).ToArray();
            var light = Child("Light of the Day", root, Vector3.zero).AddComponent<EndlessLight>();
            Set(light, ("_config", config), ("_sun", AtmosphereBuilder.Sun()), ("_camera", camera), ("_lamps", lit));
            if (Object.FindAnyObjectByType<LocalLampRig>() == null)
            {
                light.gameObject.AddComponent<LocalLampRig>();
            }

            var count = new GameObject("Endless HUD", typeof(RectTransform)).AddComponent<EndlessHud>();
            count.transform.SetParent(hud.transform, false);
            Echo.UI.InkUi.Stretch(count);
            var page = Child("Endless Page", root, Vector3.zero).AddComponent<EndlessPage>();
            Set(page, ("_config", config), ("_joinManager", joinManager));

            Set(root.gameObject.AddComponent<EndlessArena>(), ("_config", config), ("_joinManager", joinManager), ("_foes", foes), ("_guests", guests), ("_stones", ground),
                ("_light", light), ("_hud", count), ("_page", page), ("_rail", rail), ("_carving", carving), ("_mouths", mouths.Cast<Object>().ToArray()),
                ("_view", View(root, joinManager, rig)), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_rig", rig), ("_middle", middle),
                ("_ringMaterial", ring), ("_debrisMaterial", debris));
        }

        // ---- On the land -------------------------------------------------------------------------------------------------

        /// <summary>The land there, no matter what hangs or stands over it: the lowest ground that isn't under the floor.</summary>
        static Vector3 On(Transform land, Vector2 at)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(at.x, 30f, at.y), Vector3.down, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(hit => hit.transform.IsChildOf(land) && hit.normal.y > 0.5f && hit.point.y > -0.5f).ToArray();
            if (hits.Length == 0)
            {
                Debug.LogWarning($"[Echo] The arena has no land at ({at.x}, {at.y}); the floor's height is taken.");
                return new Vector3(at.x, 0f, at.y);
            }

            return hits.OrderBy(hit => hit.point.y).First().point;
        }

        static Transform Mouth(Transform land, Transform root, Vector2 at, int number)
        {
            Vector3 place = On(land, at) + Vector3.up * 0.05f;
            return Child($"Mouth {number}", root, place, Quaternion.LookRotation(new Vector3(-at.x, 0f, -at.y))).transform;
        }

        /// <summary>
        /// The land's own stone, solid and free to move. A body that nothing pushes tells the physics that it moves, and the scene's
        /// optimizer that it must not be melted into the land.
        /// </summary>
        static Transform Stone(Transform land, Transform root, Vector2 at, int number)
        {
            string name = $"AR_Stone{number}";
            Transform stone = land.GetComponentsInChildren<Transform>(true).FirstOrDefault(one => one.name == name);
            if (stone == null)
            {
                Debug.LogWarning($"[Echo] The arena's land has no {name}; a plain one stands in for it.");
                stone = Child(name, root, new Vector3(at.x, 0f, at.y)).transform;
                GameObject body = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Body", stone, ArenaSceneBuilder.LoadOrCreateMaterial("Obstacle", new Color(0.42f, 0.47f, 0.55f)));
                body.transform.localScale = new Vector3(3.2f, 1.6f, 3.2f);
                body.transform.localPosition = Vector3.down * 1.6f;
            }

            if (stone.GetComponentInChildren<Collider>() == null)
            {
                MeshFilter shape = stone.GetComponentInChildren<MeshFilter>();
                shape.gameObject.AddComponent<MeshCollider>().sharedMesh = shape.sharedMesh;
            }

            if (!stone.TryGetComponent(out Rigidbody moves))
            {
                moves = stone.gameObject.AddComponent<Rigidbody>();
            }

            moves.isKinematic = true;
            moves.useGravity = false;
            foreach (Transform part in stone.GetComponentsInChildren<Transform>(true))
            {
                Blockout.ClearStatic(part.gameObject);
            }

            return stone;
        }

        /// <summary>One of the friend's lamps on its crooked staff (Art/Blender/Claude/Lamplighter): dark by day.</summary>
        static WarmLight Lamp(Transform land, Transform parent, float angle)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{LampFolder}/LF_Lamp.fbx") == null)
            {
                LamplighterStages.ImportModels();
            }

            float turn = angle * Mathf.Deg2Rad;
            Vector3 foot = On(land, new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * LampRadius), ring = foot + LampRing;
            Transform stand = Child("Lamp on a Staff", parent, foot).transform;
            Model("LF_Stand", stand, LampFolder);
            Transform lamp = Child("Lamp", stand, ring).transform;
            Model("LF_Lamp", lamp, LampFolder);
            Renderer[] glass = Model("LF_LampGlass", Child("Glass", lamp, ring).transform, LampFolder).GetComponentsInChildren<Renderer>();
            foreach (Renderer part in glass)
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            var warm = Child("Warm Light", lamp, ring + Vector3.down * LampHeart).AddComponent<WarmLight>();
            Set(warm, ("_shows", glass.Cast<Object>().ToArray()), ("_burnsFirst", false), ("_reach", 9f), ("_halo", 2.2f), ("_light", LanternKeeperBuilder.Light()));
            return warm;
        }

        // ---- The view ----------------------------------------------------------------------------------------------------

        /// <summary>From over the southern edge: the whole floor, as on the other bosses' round grounds.</summary>
        static CameraOverlook View(Transform root, PlayerJoinManager joinManager, SharedCameraRig rig)
        {
            var look = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(ViewPath, made =>
            {
                made.Pitch = 38f;
                made.Distance = 22f;
                made.Below = 0.2f;
                made.ClearAir = 40f;
                made.Inner = 40f;
                made.Outer = 60f;
                made.Smoothing = 0.7f;
            });
            var view = Child("Boss View", root, Vector3.zero).AddComponent<CameraOverlook>();
            Set(view, ("_joinManager", joinManager), ("_rig", rig), ("_config", look));
            return view;
        }
    }
}
