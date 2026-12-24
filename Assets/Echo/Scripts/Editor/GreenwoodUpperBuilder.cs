using System;
using System.Collections.Generic;
using System.Linq;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using Object = UnityEngine.Object;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;

namespace Echo.Editor
{
    /// <summary>
    /// Greenwood behind its gate: the hollow cedar, the lift and the walks in the treetops, the log pond, the ringed cedar over the gorge,
    /// and the Root Hall's court. Everything's place comes from Art/Blender/Claude/Greenwood/upper.json.
    /// </summary>
    internal static class GreenwoodUpperBuilder
    {
        const string LiftConfigPath = "Assets/Echo/Config/GreenwoodLift.asset";
        const string ConfigPath = "Assets/Echo/Config/Greenwood.asset";

        /// <summary>The river the rafts come down: z, its middle, how far the outer lanes are from it, its surface.</summary>
        static readonly Vector4[] River =
        {
            new Vector4(187f, 35.6f, 2.9f, 6.15f), new Vector4(176f, 37f, 2.9f, 5.9f), new Vector4(167f, 40.4f, 3.4f, 5.7f), new Vector4(163f, 41.6f, 5f, 5.64f), new Vector4(158f, 42f, 8.6f, 5.6f),
            new Vector4(153f, 42f, 9f, 5.6f), new Vector4(149f, 42f, 8.4f, 5.6f), new Vector4(146.6f, 42.1f, 6.8f, 5.6f), new Vector4(143.6f, 42.4f, 3.6f, 5.5f), new Vector4(141.4f, 42.7f, 2f, 5f),
            new Vector4(139f, 43f, 1.8f, 2.4f),
        };

        const int Lanes = 5, PerLane = 4;

        public static GreenwoodConfig Config => ArenaSceneBuilder.LoadOrCreateAsset<GreenwoodConfig>(ConfigPath);

        static GameObject Piece(string module, Transform holder) => Model(module, holder, GreenwoodKit.Folder);

        public static StageNotes BuildNotes(Transform parts, PlayerJoinManager joinManager, Caption words, GreenwoodKit.Upper upper)
        {
            (string place, float reach, string words)[] lines =
            {
                ("gate", 4.6f, "Barred with banded cedar. A sword only rings on it. A feller's axe would not."),
                ("liftLow", 5f, "The lift hangs fast. Something red has taken root round its wheel."),
                ("leverWest", 3.4f, "Hold the lever, and the boom holds the rafts."),
                ("leverEast", 3.4f, "Hold the lever, and the boom holds the rafts."),
                ("tree", 6.4f, "The ringed cedar would span the gorge. They came to fell it, once."),
            };
            var notes = Child("Notes", parts, Vector3.zero).AddComponent<StageNotes>();
            Set(notes, ("_joinManager", joinManager), ("_message", words), ("_places", lines.Select(line => upper[line.place]).ToArray()),
                ("_reaches", lines.Select(line => line.reach).ToArray()), ("_words", lines.Select(line => line.words).ToArray()));
            return notes;
        }

        // ---- The gate and the great cedar ---------------------------------------------------------------------------

        public static Timber BuildGate(Transform parts, PlayerJoinManager joinManager, GreenwoodKit.Upper upper, StageNotes notes)
        {
            GameObject root = Child("Hall Gate", parts, upper["gate"]);
            Vector3 bar = (upper["barWest"] + upper["barEast"]) / 2f;
            var timber = root.AddComponent<Timber>();
            Set(timber, ("_joinManager", joinManager), ("_config", Config), ("_points", new[] { -1.7f, -0.85f, 0f, 0.85f, 1.7f }.Select(x => bar + Vector3.right * x).ToArray()),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_notes", notes), ("_cutWords", "His axe bites into the bar."), ("_felledWords", "The bar is through. The way into the cedar is open."));
            Transform[] bars = { Child("Bar West", root.transform, upper["barWest"]).transform, Child("Bar East", root.transform, upper["barEast"], Quaternion.Euler(0f, 180f, 0f)).transform };
            Transform[] leaves = { Child("Leaf West", root.transform, upper["hingeWest"]).transform, Child("Leaf East", root.transform, upper["hingeEast"]).transform };
            Piece("GU_Bar", bars[0]);
            Piece("GU_Bar", bars[1]);
            Piece("GU_Door", leaves[0]);

            // The other leaf is the same one in a mirror.
            Piece("GU_Door", leaves[1]).transform.localScale = Vector3.Scale(leaves[0].GetChild(0).localScale, new Vector3(-1f, 1f, 1f));
            Vector3 gate = upper["gate"];
            GameObject block = Block("Gate Block", root.transform, gate + new Vector3(-3.5f, -0.5f, -0.05f), gate + new Vector3(3.5f, 4.5f, 0.55f));
            Set(root.AddComponent<TimberGate>(), ("_config", Config), ("_timber", timber), ("_bars", bars), ("_leaves", leaves), ("_swings", new[] { -104f, 104f }), ("_block", block.GetComponent<Collider>()));
            return timber;
        }

        public static void BuildHall(Transform parts, Transform land, PlayerJoinManager joinManager)
        {
            var reveal = Child("Great Cedar", parts, Vector3.zero).AddComponent<InteriorReveal>();
            Set(reveal, ("_joinManager", joinManager), ("_hideWhileInside", land.Find("GU_Shell").GetComponentsInChildren<Renderer>()));
            var bounds = new UnityEditor.SerializedObject(reveal);
            var room = new Bounds();
            room.SetMinMax(new Vector3(-6.6f, 0f, 67.4f), new Vector3(10.4f, 12f, 81f));
            bounds.FindProperty("_interior").boundsValue = room;
            bounds.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The lift ----------------------------------------------------------------------------------------------

        public static void BuildLift(Transform parts, PlayerJoinManager joinManager, GreenwoodKit.Upper upper, StageNotes notes, GuardPost holders)
        {
            bool made = UnityEditor.AssetDatabase.LoadAssetAtPath<HighmarchConfig>(LiftConfigPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>(LiftConfigPath);
            if (made)
            {
                config.LiftSpeed = 2.4f;
                UnityEditor.EditorUtility.SetDirty(config);
            }

            Vector3 low = upper["liftLow"];
            PartyLift lift = HighmarchSceneBuilder.BuildLift(parts, "Timber Lift", Rect.MinMaxRect(low.x - 2.2f, low.z - 2.2f, low.x + 2.2f, low.z + 2.2f), low.y, upper["liftHigh"].y, joinManager, config, "GU_Lift", GreenwoodKit.Folder);
            GameObject drum = Child("Lift Wheel", parts, upper["drum"]);
            Piece("GU_Drum", drum.transform);
            GameObject vines = Child("Vines", parts, upper["drum"]);
            Piece("GU_Vines", vines.transform);
            Set(Child("Lift Snag", parts, upper["drum"]).AddComponent<LiftSnag>(), ("_holders", holders), ("_lift", lift), ("_vines", vines.transform), ("_wheel", drum.transform), ("_notes", notes),
                ("_words", "The vines let go. The lift will carry you."), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
        }

        // ---- Who lives there ---------------------------------------------------------------------------------------

        /// <summary>
        /// One kind at a time in the valley, all three together behind the gate. Stumplashes where there is earth to dig in,
        /// Leafwings where there is little room to step aside, a Tollbell where there is somebody to set off.
        /// </summary>
        /// <returns>The three that hold the lift's wheel.</returns>
        public static GuardPost PostGuards(Transform parts, PlayerJoinManager joinManager, GreenwoodKit.Upper upper)
        {
            (Enemy s, Enemy l, Enemy t) = GreenwoodFoeBuilder.Load();
            Physics.SyncTransforms();
            Transform guards = Child("Guards", parts, Vector3.zero).transform;
            GuardPost Post(string name, (Enemy, float, float, float)[] always, params (Enemy, float, float, float)[] forTwo) =>
                PostGuard(name, guards, joinManager, always, forTwo, called: false, (x, z) => OnLand(x, z, "Land"));

            Post("Log Court", new[] { (s, -3.2f, 25f, 190f) }, (s, 3.4f, 25.2f, 200f), (l, -6.4f, 21.6f, 160f), (l, -1f, 27.4f, 180f));
            Post("Mill Road", new[] { (l, 18.6f, 30f, 190f) }, (s, 15.2f, 40.6f, 160f), (l, 17.6f, 36f, 180f));
            Post("Wood Road", new[] { (s, -18.4f, 83.4f, 140f), (t, -22.4f, 92.6f, 160f) }, (l, -20.4f, 87.4f, 150f), (s, -22.2f, 90f, 150f), (l, -14.4f, 79.6f, 110f));
            Vector3[] buds = { upper["bud0"], upper["bud1"], upper["bud2"] };
            GuardPost holders = Post("Lift Wheel", buds.Select(bud => (s, bud.x, bud.z, 180f)).ToArray());
            Post("Yard", new[] { (l, -12f, 106.4f, 200f) }, (t, -8.6f, 108.6f, 210f), (l, -18.4f, 107.4f, 170f), (l, -21f, 103.6f, 140f), (t, -20.4f, 110f, 170f));
            Post("Treetops", new[] { (l, 5.6f, 131.4f, 250f), (t, 10.6f, 134.4f, 240f) }, (l, 8.8f, 129.6f, 270f), (l, 7.2f, 136f, 220f), (l, 4.4f, 134.6f, 240f), (l, 11.8f, 131.4f, 260f), (t, 8.2f, 137f, 200f));
            Post("West Landing", new[] { (s, 23f, 154.8f, 190f), (l, 27f, 158f, 220f) }, (t, 20.2f, 158.8f, 170f), (s, 27.8f, 152.6f, 240f), (l, 19.4f, 153.8f, 170f), (l, 24.4f, 159.6f, 200f), (s, 19f, 157f, 180f));
            Post("Pond", new[] { (l, 53.8f, 158f, 260f) }, (l, 54.2f, 149.6f, 280f));
            Post("Climb", new[] { (s, 64.6f, 168f, 200f), (l, 65.8f, 174f, 190f) }, (s, 65.4f, 177.6f, 190f), (t, 62f, 182.4f, 170f), (l, 65.4f, 171f, 190f), (l, 63.8f, 180.6f, 180f), (s, 65.8f, 172.8f, 190f));
            return holders;
        }

        /// <summary>Where the two at the ringed cedar may go: round it, and all over the ringwood.</summary>
        static readonly GreenwoodKit.Disc[] RingwoodHunt =
        {
            new GreenwoodKit.Disc { x = 47.4f, z = 195f, r = 2.9f }, new GreenwoodKit.Disc { x = 47.2f, z = 185.6f, r = 2.9f }, new GreenwoodKit.Disc { x = 50f, z = 190.3f, r = 3.6f },
            new GreenwoodKit.Disc { x = 53.5f, z = 190.2f, r = 4.6f }, new GreenwoodKit.Disc { x = 52f, z = 194.6f, r = 3.6f }, new GreenwoodKit.Disc { x = 52.2f, z = 186f, r = 3.4f },
        };

        /// <summary>He once more, and for two players twice.</summary>
        public static void BuildCutters(PlayerJoinManager joinManager, GreenwoodKit.Upper upper, Collider ground, Timber tree)
        {
            var floor = new List<Collider> { ground };
            GreenwoodSceneBuilder.BuildWoodcutter(joinManager, "Woodcutter North", upper["cutterNorth"], upper["tree"], RingwoodHunt, floor, tree, onlyTogether: false);
            GreenwoodSceneBuilder.BuildWoodcutter(joinManager, "Woodcutter South", upper["cutterSouth"], upper["tree"], RingwoodHunt, floor, tree, onlyTogether: true);
        }

        // ---- The pond ----------------------------------------------------------------------------------------------

        public static LogPond BuildPond(Transform parts, PlayerJoinManager joinManager, GreenwoodKit.Upper upper, StageNotes notes)
        {
            GameObject root = Child("Log Pond", parts, upper["west"] + Vector3.up * 0.1f);
            var rafts = new List<Transform>();
            for (int i = 0; i < Lanes * PerLane; i++)
            {
                GameObject raft = Child($"Raft {i / PerLane + 1}.{i % PerLane + 1}", root.transform, upper["pond"]);
                Piece("GU_Raft", raft.transform);
                var floor = raft.AddComponent<BoxCollider>();
                floor.size = new Vector3(2.5f, 0.5f, 5f);
                floor.center = Vector3.down * 0.25f;
                raft.AddComponent<Rigidbody>().isKinematic = true;
                rafts.Add(raft.transform);
            }

            Transform[] Pair(string module, Quaternion second, params string[] places) => places.Select((place, i) =>
            {
                GameObject holder = Child(place, root.transform, upper[place], i == 0 ? Quaternion.identity : second);
                Piece(module, holder.transform);
                return holder.transform;
            }).ToArray();

            Transform[] booms = Pair("GU_Boom", Quaternion.Euler(0f, 180f, 0f), "boomWest", "boomEast"), levers = Pair("GU_Arm", Quaternion.identity, "leverWest", "leverEast");
            var pond = root.AddComponent<LogPond>();
            Set(pond, ("_joinManager", joinManager), ("_config", Config), ("_notes", notes), ("_rafts", rafts.ToArray()), ("_river", River), ("_boomZ", upper["boomWest"].z), ("_booms", booms), ("_swings", new[] { 72f, -72f }),
                ("_levers", levers), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
            var water = new UnityEditor.SerializedObject(pond);
            water.FindProperty("_water").rectValue = Rect.MinMaxRect(30f, 140f, 54f, 166f);
            water.ApplyModifiedPropertiesWithoutUndo();
            return pond;
        }

        // ---- Ringwood ----------------------------------------------------------------------------------------------

        public static Timber BuildRingedTree(Transform parts, PlayerJoinManager joinManager, GreenwoodKit.Upper upper, StageNotes notes)
        {
            Vector3 foot = upper["tree"], lies = upper["treeLies"];
            GameObject root = Child("Ringed Cedar", parts, foot);
            Transform trunk = Child("Trunk", root.transform, foot).transform;
            Piece("GU_Ringwood", trunk);
            var timber = root.AddComponent<Timber>();
            Set(timber, ("_joinManager", joinManager), ("_config", Config), ("_isTree", true), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_notes", notes),
                ("_points", Enumerable.Range(0, 12).Select(i => foot + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 1.6f + Vector3.up * 1.4f).ToArray()),
                ("_cutWords", "The ringed cedar shudders."), ("_felledWords", "It falls!"));
            GameObject girth = Block("Girth", root.transform, foot + new Vector3(-1.7f, -1f, -1.75f), foot + new Vector3(1.6f, 6f, 1.75f));
            GameObject bridge = Block("Fallen Trunk", root.transform, new Vector3(25.2f, foot.y - 0.6f, foot.z - 1.35f), new Vector3(foot.x + 1.5f, foot.y + 0.01f, foot.z + 1.35f));
            Set(root.AddComponent<RingedTree>(), ("_config", Config), ("_timber", timber), ("_trunk", trunk), ("_lies", lies), ("_whileStanding", new Object[] { girth.GetComponent<Collider>() }),
                ("_onceDown", new Object[] { bridge.GetComponent<Collider>() }), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_from", new Vector3(26f, foot.y, foot.z)), ("_to", new Vector3(43f, foot.y, foot.z)));
            return timber;
        }

        public static void BuildCheckpoints(PlayerJoinManager joinManager, GreenwoodKit.Upper upper, string configPath)
        {
            (string name, string place)[] all = { ("Hall Checkpoint", "hall"), ("Treetop Checkpoint", "deckWest"), ("Landing Checkpoint", "east"), ("Brink Checkpoint", "brink") };
            for (int i = 0; i < all.Length; i++)
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, all[i].name, upper[all[i].place], i + 2, configPath);
            }
        }
    }
}
