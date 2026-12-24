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
        /// Sculpted battered ashlar masonry and limestone cliff buttresses underneath all west-row cliffside market houses
        /// (PT-25): tapered beveled stone courses, projecting sloped buttress ribs, and faceted coastal rock footings with
        /// vertex-colored Echo/Toon shading and real URP shadows (zero flat untextured cubes, zero extra materials).
        /// </summary>
        static void BuildHouseFoundations(Transform town)
        {
            const string meshPath = "Assets/Echo/Art/Environments/Saltcoast/SM_CliffButtresses.asset";
            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/SaltcoastLand/SL_painted.mat")
                ?? MillToSaltcoastBuilder.PaintedMaterial("SL_painted", outlined: true, "Assets/Echo/Art/Environments/SaltcoastLand");

            Mesh mesh = BuildCliffButtressMesh(meshPath);
            var go = new GameObject("Market Cliff Foundations", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(town, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = stoneMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            go.isStatic = true;
        }

        static Mesh BuildCliffButtressMesh(string assetPath)
        {
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            Color copingCol = new Color(0.92f, 0.87f, 0.78f, 1f);
            Color upperStoneA = new Color(0.86f, 0.80f, 0.70f, 1f);
            Color upperStoneB = new Color(0.80f, 0.73f, 0.63f, 1f);
            Color mortarBand = new Color(0.68f, 0.61f, 0.52f, 1f);
            Color buttressTop = new Color(0.84f, 0.77f, 0.67f, 1f);
            Color buttressSide = new Color(0.75f, 0.68f, 0.58f, 1f);
            Color rockMid = new Color(0.60f, 0.56f, 0.49f, 1f);
            Color rockDeep = new Color(0.46f, 0.45f, 0.42f, 1f);

            // West-row fishmonger, weaver, chandler, and upper-town cliffside houses.
            (Rect footprint, bool southButtresses)[] piers =
            {
                (Blockout.Area(-2.72f, 4.05f, 309.72f, 318.50f), true),
                (Blockout.Area(-1.82f, 4.05f, 318.50f, 325.02f), false),
                (Blockout.Area(-2.50f, 4.05f, 325.02f, 332.80f), false),
                (Blockout.Area(-5.35f, 3.85f, 332.80f, 342.25f), false),
                (Blockout.Area(-14.60f, -5.20f, 329.40f, 336.10f), true),
            };

            foreach ((Rect f, bool southButtresses) in piers)
            {
                // 1. Projecting beveled stone coping ledge right under the house sill.
                AddFrustum(f.xMin - 0.14f, f.xMax + 0.04f, f.yMin - 0.14f, f.yMax + 0.10f,
                           f.xMin - 0.04f, f.xMax + 0.04f, f.yMin - 0.04f, f.yMax + 0.04f,
                           0.12f, -0.26f, copingCol, upperStoneA);

                // 2. Three battered ashlar masonry tiers with subtle recessed mortar shadow bands.
                AddFrustum(f.xMin - 0.02f, f.xMax + 0.02f, f.yMin - 0.02f, f.yMax + 0.02f,
                           f.xMin - 0.18f, f.xMax + 0.06f, f.yMin - 0.16f, f.yMax + 0.12f,
                           -0.26f, -1.55f, upperStoneA, upperStoneB);
                AddFrustum(f.xMin - 0.13f, f.xMax + 0.04f, f.yMin - 0.11f, f.yMax + 0.08f,
                           f.xMin - 0.24f, f.xMax + 0.08f, f.yMin - 0.22f, f.yMax + 0.16f,
                           -1.55f, -1.80f, mortarBand, mortarBand);
                AddFrustum(f.xMin - 0.24f, f.xMax + 0.08f, f.yMin - 0.22f, f.yMax + 0.16f,
                           f.xMin - 0.46f, f.xMax + 0.14f, f.yMin - 0.40f, f.yMax + 0.28f,
                           -1.80f, -3.55f, upperStoneB, buttressSide);
                AddFrustum(f.xMin - 0.40f, f.xMax + 0.12f, f.yMin - 0.34f, f.yMax + 0.24f,
                           f.xMin - 0.56f, f.xMax + 0.18f, f.yMin - 0.48f, f.yMax + 0.34f,
                           -3.55f, -4.45f, mortarBand, rockMid);

                // 3. Projecting sloped stone buttress ribs bracing the west cliff face.
                int ribCount = Mathf.Max(2, Mathf.RoundToInt(f.height / 2.6f));
                for (int i = 0; i < ribCount; i++)
                {
                    float tz = (i + 0.5f) / ribCount;
                    float cz = Mathf.Lerp(f.yMin + 0.9f, f.yMax - 0.9f, tz);
                    float hw = 0.44f;
                    AddFrustum(f.xMin - 0.38f, f.xMin + 0.12f, cz - hw * 0.85f, cz + hw * 0.85f,
                               f.xMin - 1.18f, f.xMin + 0.05f, cz - hw * 1.18f, cz + hw * 1.18f,
                               -0.18f, -4.55f, buttressTop, buttressSide);
                    // Tapered bedrock spur beneath each rib.
                    AddFrustum(f.xMin - 1.08f, f.xMin + 0.05f, cz - hw * 1.12f, cz + hw * 1.12f,
                               f.xMin - 1.85f, f.xMin + 0.05f, cz - hw * 1.55f, cz + hw * 1.55f,
                               -4.55f, -10.5f, rockMid, rockDeep);
                }

                // South-facing corner buttresses on exposed headland gable walls (directly visible from the Overlook).
                if (southButtresses)
                {
                    int sCount = Mathf.Max(2, Mathf.RoundToInt(f.width / 2.8f));
                    for (int i = 0; i < sCount; i++)
                    {
                        float tx = (i + 0.5f) / sCount;
                        float cx = Mathf.Lerp(f.xMin + 0.85f, f.xMax - 0.85f, tx);
                        float hw = 0.44f;
                        AddFrustum(cx - hw * 0.85f, cx + hw * 0.85f, f.yMin - 0.36f, f.yMin + 0.12f,
                                   cx - hw * 1.18f, cx + hw * 1.18f, f.yMin - 1.12f, f.yMin + 0.05f,
                                   -0.18f, -4.55f, buttressTop, buttressSide);
                        AddFrustum(cx - hw * 1.12f, cx + hw * 1.12f, f.yMin - 1.02f, f.yMin + 0.05f,
                                   cx - hw * 1.52f, cx + hw * 1.52f, f.yMin - 1.75f, f.yMin + 0.05f,
                                   -4.55f, -10.5f, rockMid, rockDeep);
                    }
                }

                // 4. Stepped faceted limestone cliff bedrock footing plunging cleanly to Y = -15.5.
                AddFrustum(f.xMin - 0.52f, f.xMax + 0.18f, f.yMin - 0.46f, f.yMax + 0.34f,
                           f.xMin - 1.15f, f.xMax + 0.42f, f.yMin - 0.96f, f.yMax + 0.65f,
                           -4.45f, -9.8f, rockMid, rockDeep);
                AddFrustum(f.xMin - 1.15f, f.xMax + 0.42f, f.yMin - 0.96f, f.yMax + 0.65f,
                           f.xMin - 1.65f, f.xMax + 0.65f, f.yMin - 1.35f, f.yMax + 0.90f,
                           -9.8f, -15.5f, rockDeep, rockDeep * 0.88f);
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool created = mesh == null;
            if (created)
            {
                mesh = new Mesh { name = "SM_CliffButtresses" };
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created)
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;

            void AddFrustum(float tx0, float tx1, float tz0, float tz1, float bx0, float bx1, float bz0, float bz1,
                float topY, float botY, Color topC, Color botC)
            {
                Vector3 t00 = new Vector3(tx0, topY, tz0);
                Vector3 t10 = new Vector3(tx1, topY, tz0);
                Vector3 t11 = new Vector3(tx1, topY, tz1);
                Vector3 t01 = new Vector3(tx0, topY, tz1);
                Vector3 b00 = new Vector3(bx0, botY, bz0);
                Vector3 b10 = new Vector3(bx1, botY, bz0);
                Vector3 b11 = new Vector3(bx1, botY, bz1);
                Vector3 b01 = new Vector3(bx0, botY, bz1);

                // Flat-shaded quads so every stone course & beveled buttress face catches crisp toon lighting.
                AddQuad(t00, t01, t11, t10, topC * 1.03f, topC * 1.03f);  // Top cap
                AddQuad(t00, t10, b10, b00, topC * 0.96f, botC * 0.94f);  // South face
                AddQuad(t10, t11, b11, b10, topC * 0.92f, botC * 0.90f);  // East face
                AddQuad(t11, t01, b01, b11, topC * 0.94f, botC * 0.92f);  // North face
                AddQuad(t01, t00, b00, b01, topC, botC);                  // West cliff face
            }

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color topCol, Color botCol)
            {
                int i = verts.Count;
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                verts.Add(d);
                colors.Add(topCol);
                colors.Add(topCol);
                colors.Add(botCol);
                colors.Add(botCol);
                tris.Add(i);
                tris.Add(i + 1);
                tris.Add(i + 2);
                tris.Add(i);
                tris.Add(i + 2);
                tris.Add(i + 3);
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
