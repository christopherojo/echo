using System.Collections.Generic;
using System.IO;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Saltcoast's market, the street behind the Overlook's gate (docs/production/tasks/004-saltcoast-market.md): shops and
    /// stalls on the west, the harbour on the east, steps up to the salt gate, and the first living people. Art from
    /// Art/Blender/Claude/Market and Residents. Part of the War Front scene; built by <see cref="WarFrontSceneBuilder"/>.
    /// </summary>
    internal static class SaltcoastMarketBuilder
    {
        const string Source = "Art/Blender/Claude/Market";
        public const string Folder = "Assets/Echo/Art/Environments/Market";
        const string PeopleSource = "Art/Blender/Claude/Residents";
        public const string PeopleFolder = "Assets/Echo/Art/Characters/Residents";
        const string ClipsPath = PeopleFolder + "/Resident_Animations.fbx";

        /// <summary>The gate's passage and the street. The steps and the landing go on from its north edge.</summary>
        public static readonly Rect Passage = Blockout.Area(8f, 12f, 307.2f, 309f);
        public static readonly Rect Street = Blockout.Area(4f, 18f, 309f, 333f);
        public static readonly Rect Steps = Blockout.Area(9f, 15f, 333f, 339.9f);
        public const float LandingHeight = 0.75f;

        /// <summary>The salt gate's opening (X from, to).</summary>
        public static readonly Vector2 GateOpening = new Vector2(10f, 14f);

        /// <summary>At the foot of the steps, which everybody climbs.</summary>
        public static readonly Vector3 Checkpoint = new Vector3(12f, 0f, 330f);

        static readonly string[] Ground = { "SM_Street", "SM_Houses", "SM_Gate", "SM_GatePlants", "SM_Pans", "SM_Town", "SM_Plants", "SM_Water" };
        static readonly string[] Pieces =
        {
            "SM_StallFish", "SM_StallSalt", "SM_Cart", "SM_Table", "SM_Baskets", "SM_Barrels", "SM_Pot", "SM_Boat", "SM_Winch", "SM_Gull", "SM_Portcullis",
        };

        readonly struct Person
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly string Work, React, After;
            public readonly float TriggerZ;
            public readonly bool Solid;

            public Person(string name, Vector3 position, float yaw, string work, string react, string after, float triggerZ, bool solid)
            {
                (Name, Position, Yaw, Work, React, After, TriggerZ, Solid) = (name, position, yaw, work, react, after, triggerZ, solid);
            }
        }

        static readonly Person[] People =
        {
            new Person("Fishmonger", new Vector3(4.95f, 0f, 314f), 90f, "FishServe", "FishLook", "FishStare", 311.5f, false),   // behind his counter
            new Person("Customer", new Vector3(7.1f, 0f, 313.7f), -90f, "ShopIdle", "ShopTurn", "ShopStare", 312.2f, true),
            new Person("Porter", new Vector3(14.75f, 0f, 319.2f), -25f, "PorterWait", "PorterHail", "PorterStand", 315f, true),
            new Person("Salter", new Vector3(20.9f, 0.28f, 336.3f), -50f, "Rake", null, null, 0f, false),   // out on the pans
        };

        public static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["SM_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SM_painted", outlined: true, Folder),
                ["SM_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("SM_leafy", outlined: false, Folder),
                ["SM_water"] = MillToSaltcoastBuilder.ModelMaterial("SM_water", "Echo/Water", Folder),
            };
            materials["SM_water"].SetColor("_Deep", new Color(0.05f, 0.43f, 0.5f));
            materials["SM_water"].SetColor("_Bright", new Color(0.24f, 0.7f, 0.7f));
            foreach (string[] set in new[] { Ground, Pieces })
            {
                foreach (string module in set)
                {
                    MillToSaltcoastBuilder.ImportModel($"{Source}/FBX/{module}.fbx", $"{Folder}/{module}.fbx", materials);
                }
            }

            ArenaSceneBuilder.EnsureFolder(PeopleFolder);
            Material people = MillToSaltcoastBuilder.PaintedMaterial("RD_painted", outlined: true, PeopleFolder);
            people.SetFloat("_OutlineWidth", 0.006f);
            foreach (Person person in People)
            {
                WarFrontSceneBuilder.ImportPerson(PeopleSource, PeopleFolder, person.Name, "RD", people);
            }

            WarFrontSceneBuilder.ImportPersonClips($"{PeopleSource}/Resident_Animations.fbx", ClipsPath);
        }

        /// <summary>The town and its loose pieces, each a separate object so whatever hides a player can fade alone.</summary>
        public static void Place(Transform town, Transform pieces)
        {
            foreach (string module in Ground)
            {
                WarFrontSceneBuilder.PlaceGround(module, town, Folder);
            }

            BuildHouseFoundations(town);
            WarFrontSceneBuilder.PlacePieces(pieces, _ => true, Source, Folder);
        }

        /// <summary>
        /// Sturdy stone cliff/quay foundation piers underneath all west-row cliffside market houses so zero houses
        /// float over the water edge from any angle (PT-25).
        /// </summary>
        static void BuildHouseFoundations(Transform town)
        {
            Transform foundations = new GameObject("Market Cliff Foundations").transform;
            foundations.SetParent(town, false);
            Material wallMat = SaltcoastUpperBuilder.Painted("QuayWall", "e6d8c2", "Assets/Echo/Art/Environments/Saltcoast");
            Material footMat = SaltcoastUpperBuilder.Painted("QuayFoot", "a89684", "Assets/Echo/Art/Environments/Saltcoast");

            // Under fishmonger (-2.6..4.0, z 309.8..318.4), weaver (-1.6..4.0, z 318.7..324.9),
            // chandler (-2.4..4.0, z 325.2..332.6), and upper town (-14.5..3.8, z 329.5..342.1).
            (Rect footprint, float topY, float midY, float botY)[] piers =
            {
                (Blockout.Area(-2.75f, 4.10f, 309.65f, 318.55f), 0.12f, -4.8f, -15.5f),
                (Blockout.Area(-1.85f, 4.10f, 318.55f, 325.05f), 0.12f, -4.8f, -15.5f),
                (Blockout.Area(-2.55f, 4.10f, 325.05f, 332.85f), 0.12f, -4.8f, -15.5f),
                (Blockout.Area(-5.40f, 3.90f, 332.85f, 342.30f), 0.12f, -4.8f, -15.5f),
                (Blockout.Area(-14.65f, -5.20f, 329.35f, 336.15f), 0.12f, -4.8f, -15.5f),
            };

            foreach ((Rect slab, float topY, float midY, float botY) in piers)
            {
                AddPierBlock("Cliff Pier Upper", slab, 0.0f, midY, topY, wallMat);
                AddPierBlock("Cliff Pier Foot", slab, -0.35f, botY, midY, footMat);
            }

            void AddPierBlock(string name, Rect slab, float inset, float bottom, float top, Material mat)
            {
                GameObject block = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, name, foundations, mat);
                block.transform.position = new Vector3(slab.center.x, (bottom + top) * 0.5f, slab.center.y);
                block.transform.localScale = new Vector3(slab.width - inset * 2f, top - bottom, slab.height - inset * 2f);
                block.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                block.isStatic = true;
            }
        }

        /// <summary>What may hide a player: not the street or cliff foundation piers underneath the houses.</summary>
        public static IEnumerable<Object> MayHide(Transform town)
        {
            foreach (Transform module in town)
            {
                if (module.name != "SM_Street" && module.name != "Market Cliff Foundations")
                {
                    yield return module;
                }
            }
        }

        /// <summary>Everything past the street's own floor and rails: the steps, the landing, the stalls and the flower box.</summary>
        public static void BuildCollision(Transform collision)
        {
            // The steps are a slope from just before the first to just before the landing.
            var foot = new Vector3(Steps.center.x, 0f, 332.65f);
            var head = new Vector3(Steps.center.x, LandingHeight, 334.25f);
            Quaternion slope = Quaternion.LookRotation(head - foot);
            const float thick = 0.4f;
            Blockout.Box(collision, "Steps", (foot + head) * 0.5f - slope * Vector3.up * (thick * 0.5f), new Vector3(Steps.width, thick, (head - foot).magnitude), slope);
            Blockout.Solid(collision, "Landing", Blockout.Area(Steps.xMin, Steps.xMax, head.z, Steps.yMax + 0.6f), LandingHeight);

            var middle = new Vector3(Steps.center.x, 0f, Steps.center.y);
            foreach (float x in new[] { Steps.xMin, Steps.xMax })
            {
                Blockout.Rail(collision, new Vector3(x, 0f, Steps.yMin), new Vector3(x, 0f, Steps.yMax), middle, "Steps Rail", flush: true);
            }

            Blockout.Edge(collision, Steps, Steps.yMax, new[] { GateOpening });

            // Counters and poles; the awnings reach a little further, overhead.
            Blockout.Solid(collision, "Fish Stall", Blockout.Area(3.5f, 6.35f, 312.4f, 316.8f));
            Blockout.Solid(collision, "Salt Stall", Blockout.Area(3.5f, 6.35f, 319.2f, 323.6f));
            Blockout.Solid(collision, "Flower Box", Blockout.Area(16.6f, 17.7f, 317.1f, 319.1f), 1.2f);
        }

        /// <summary>The salt gate's bars. They lift into the wall as the first player comes up the steps.</summary>
        public static Transform BuildGate(PlayerJoinManager joinManager)
        {
            Transform root = new GameObject("Salt Gate").transform;
            GameObject bars = MillToSaltcoastBuilder.Place("SM_Portcullis", root, Vector3.zero, 0f, Folder);
            GameObject block = Blockout.Solid(root, "Salt Gate Block", Blockout.Area(GateOpening.x, GateOpening.y, Steps.yMax, Steps.yMax + 0.6f));
            Blockout.ClearStatic(block);
            SaltcoastUpperBuilder.Gate(root.gameObject, bars.transform, block.GetComponent<Collider>(), Vector3.up * 2.75f, joinManager, 334.6f);
            return root;
        }

        public static void BuildPeople(PlayerJoinManager joinManager)
        {
            Transform root = new GameObject("Saltcoast People").transform;
            foreach (Person person in People)
            {
                var place = new GameObject(person.Name).transform;
                place.SetParent(root, false);
                place.SetPositionAndRotation(person.Position, Quaternion.Euler(0f, person.Yaw, 0f));
                AnimationClip work = WarFrontSceneBuilder.Clip(ClipsPath, person.Work);
                Animator animator = WarFrontSceneBuilder.PlacePerson(PeopleFolder, person.Name, place, Vector3.zero, shadows: true, work);
                if (person.Solid)
                {
                    WarFrontSceneBuilder.MakeSolid(place.gameObject);
                }

                var serialized = new SerializedObject(place.gameObject.AddComponent<Bystander>());
                serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                serialized.FindProperty("_animator").objectReferenceValue = animator;
                serialized.FindProperty("_work").objectReferenceValue = work;
                if (person.React != null)
                {
                    serialized.FindProperty("_react").objectReferenceValue = WarFrontSceneBuilder.Clip(ClipsPath, person.React);
                    serialized.FindProperty("_after").objectReferenceValue = WarFrontSceneBuilder.Clip(ClipsPath, person.After);
                    serialized.FindProperty("_triggerZ").floatValue = person.TriggerZ;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
