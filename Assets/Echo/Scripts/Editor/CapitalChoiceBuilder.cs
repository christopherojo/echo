using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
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
    /// What is told and decided on the crown's isle: the friend who turns out to be the one, the two places before the throne and the tree,
    /// what one sees of each beforehand, the fight for it, and what the hall shows while nobody decides. <see cref="OldCapitalSceneBuilder"/> calls
    /// it; it has no scene of its own.
    /// </summary>
    static class CapitalChoiceBuilder
    {
        const string Folder = "Assets/Echo/Art/Environments/OldCapitalLand";
        const string Valley = "Assets/Echo/Art/Characters/ValleyPeople", ValleyLand = "Assets/Echo/Art/Environments/LostValleyLand";

        /// <summary>The floor before the throne, and how far in front of the things themselves one stands (m).</summary>
        const float Floor = 2.2f, Before = 2.5f;

        static readonly Color Gold = new Color(1f, 0.8f, 0.38f), Green = new Color(0.8f, 1f, 0.78f);

        // ---- The choice -----------------------------------------------------------------------------------------------------

        /// <param name="holdOn">The foot of the throne.</param>
        /// <param name="letGo">The foot of the tree.</param>
        /// <param name="arena">The middle of the hall's floor.</param>
        internal static CapitalChoice Build(Transform capital, PlayerJoinManager joinManager, CapitalConfig config, Material debris, Vector3 holdOn, Vector3 letGo, Vector3 crownAt, Vector3 arena)
        {
            Transform isle = capital.Find("Isle"), crown = isle.Find("Crown");
            GameObject root = Child("Last Choice", capital, crownAt);
            Material light = LanternKeeperBuilder.Light();
            Solids(isle);

            ToldScene scene = Told("Choice Scene", root.transform, joinManager);
            ChoiceSpot throne = Spot("Hold On", root.transform, holdOn + Vector3.back * Before, Gold, light, new Vector3(0f, 0.7f, 0f),
                Skins(isle, root.transform, "OC_ThroneSkin", new Bounds(new Vector3(-12.5f, 7.25f, 232.4f), new Vector3(10f, 10f, 8f)), -12.5f));
            ChoiceSpot tree = Spot("Let Go", root.transform, letGo + Vector3.back * Before, Green, light, new Vector3(1.5f, 0.25f, -0.5f),
                Skins(isle, root.transform, "OC_TreeSkin", new Bounds(new Vector3(12.5f, 9.25f, 231f), new Vector3(11f, 14f, 8f)), 12.5f));

            var duel = root.AddComponent<LastDuel>();
            Set(duel, ("_joinManager", joinManager), ("_config", config), ("_scene", scene), ("_debrisMaterial", debris), ("_light", light), ("_crown", crown),
                ("_echo", OldCapitalSceneBuilder.Memory("OC_fallen", new Color(0.3f, 0.14f, 0.7f), new Color(0.72f, 0.52f, 1f), 0.75f)), ("_middle", arena), ("_crownFrom", new Vector3(0f, 5.5f, 219f)),
                ("_twoFrom", arena + new Vector3(0f, 2.4f, -9f)), ("_twoAt", arena + new Vector3(0f, 2f, 7f)));

            var years = Child("Passing Years", root.transform, crownAt).AddComponent<PassingYears>();
            Mesh moss = Saved(Moss(), "OC_Moss");
            Set(years, ("_sun", AtmosphereBuilder.Sun()), ("_camera", GameObject.FindWithTag("MainCamera").GetComponent<Camera>()),
                ("_crown", crown.GetComponentsInChildren<MeshRenderer>().Cast<Object>().ToArray()),
                ("_moss", Enumerable.Range(0, PlayerDeviceRoster.MaxPlayers).Select(_ => (Object)Painted("Moss", years.transform, moss).transform).ToArray()));

            var choice = root.AddComponent<CapitalChoice>();
            Set(choice, ("_joinManager", joinManager), ("_config", config), ("_travel", JourneyBuilder.TravelTo(Echo.Menus.SceneNames.OldCapital)), ("_scene", scene), ("_duel", duel), ("_years", years),
                ("_spots", new Object[] { throne, tree }), ("_visions", new Object[] { Throne(root.transform, joinManager, light), Tree(root.transform, joinManager, light, crown) }),
                ("_visionFrom", new[] { new Vector3(-11.6f, 7.2f, 215.4f), new Vector3(11.8f, 7f, 216.2f) }), ("_visionAt", new[] { new Vector3(-12.9f, 3.4f, 227.4f), new Vector3(12.5f, 3.1f, 228.4f) }));
            return choice;
        }

        static ToldScene Told(string name, Transform parent, PlayerJoinManager joinManager)
        {
            var eye = Child(name, parent, parent.position).AddComponent<CinemachineCamera>();
            LensSettings lens = eye.Lens;
            lens.FarClipPlane = 1500f; // as far as the game's own camera, or the lake's mirror goes astray
            eye.Lens = lens;
            var scene = eye.gameObject.AddComponent<ToldScene>();
            Set(scene, ("_joinManager", joinManager));
            return scene;
        }

        /// <summary>What was only drawn until now, and is as solid as it looks: the throne's steps, the tree's great root, the banners' poles.</summary>
        static void Solids(Transform isle)
        {
            Transform solids = Child("Throne And Tree", isle, isle.position).transform;
            const float back = 234.1f;
            foreach ((float wide, float deep, float top) in new[] { (9.4f, 5.6f, 2.42f), (7.8f, 4.6f, 2.64f), (6.2f, 3.6f, 2.86f) })
            {
                Block("Step", solids, new Vector3(-12.5f - wide / 2f, Floor - 0.3f, back - deep), new Vector3(-12.5f + wide / 2f, top, back));
            }

            foreach (float x in new[] { -18.9f, -6.7f })
            {
                Block("Pole", solids, new Vector3(x - 0.2f, Floor - 0.3f, 234.7f), new Vector3(x + 0.2f, Floor + 5f, 235.1f));
            }

            (Vector3 at, float r)[] root =
            {
                (new Vector3(7.5f, 2f, 229.9f), 0.42f), (new Vector3(10.5f, 2.6f, 231.5f), 0.6f), (new Vector3(12.8f, 3f, 232.3f), 0.75f),
                (new Vector3(15.5f, 2.65f, 231.7f), 0.6f), (new Vector3(17.9f, 1.9f, 230.1f), 0.4f),
            };
            for (int i = 0; i + 1 < root.Length; i++)
            {
                Vector3 way = root[i + 1].at - root[i].at;
                float thick = (root[i].r + root[i + 1].r) / 2f;
                var piece = Child("Root", solids, (root[i].at + root[i + 1].at) / 2f, Quaternion.LookRotation(way)).AddComponent<CapsuleCollider>();
                piece.direction = 2;
                piece.radius = thick;
                piece.height = way.magnitude + 2f * thick;
            }
        }

        static ChoiceSpot Spot(string name, Transform parent, Vector3 at, Color own, Material light, Vector3 blows, Object[] halves)
        {
            GameObject place = Child(name, parent, at);
            ParticleSystem air = Flakes($"{name} Air", place.transform, 0f, new ParticleSystem.MinMaxCurve(0.05f, 0.13f),
                new ParticleSystem.MinMaxCurve(blows.x * 0.6f, blows.x * 1.3f + 0.05f), new ParticleSystem.MinMaxCurve(blows.y * 0.6f, blows.y * 1.4f));
            air.transform.localPosition = new Vector3(0f, 1.4f, 2.4f);
            ParticleSystem.MainModule main = air.main;
            main.prewarm = false;
            main.startLifetime = 3.6f;
            main.startColor = own;
            ParticleSystem.ShapeModule shape = air.shape;
            shape.scale = new Vector3(8f, 2.4f, 7f);

            Object[] lamps = new[] { -2.4f, 2.4f }.Select(x =>
            {
                var lamp = Child("Light", place.transform, at + new Vector3(x, 2.4f, 1.6f)).AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 11f;
                lamp.color = own;
                lamp.intensity = 0f;
                return (Object)lamp;
            }).ToArray();

            var spot = place.AddComponent<ChoiceSpot>();
            Set(spot, ("_light", light), ("_halves", halves), ("_lamps", lamps), ("_air", air), ("_own", own));
            return spot;
        }

        // ---- The throne and the tree themselves -----------------------------------------------------------------------------

        /// <summary>
        /// A thin skin of light over whatever of the isle stands in a box, in two halves: west and east of a line. Its own z points up, as
        /// Echo/KeeperLight draws a surface.
        /// </summary>
        static Object[] Skins(Transform isle, Transform parent, string name, Bounds box, float middle)
        {
            const float over = 0.025f;
            Quaternion up = Quaternion.Euler(-90f, 0f, 0f);
            Quaternion back = Quaternion.Inverse(up);
            var points = new[] { new List<Vector3>(), new List<Vector3>() };
            var normals = new[] { new List<Vector3>(), new List<Vector3>() };
            var corner = new Vector3[3];
            foreach (string part in new[] { "Isle", "IsleRoots", "IslePlants" })
            {
                foreach (MeshFilter filter in isle.Find(part).GetComponentsInChildren<MeshFilter>())
                {
                    Vector3[] at = filter.sharedMesh.vertices, facing = filter.sharedMesh.normals;
                    int[] faces = filter.sharedMesh.triangles;
                    Matrix4x4 world = filter.transform.localToWorldMatrix;
                    int[] round = world.determinant < 0f ? new[] { 0, 2, 1 } : new[] { 0, 1, 2 };
                    for (int i = 0; i < faces.Length; i += 3)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            corner[k] = world.MultiplyPoint3x4(at[faces[i + k]]);
                        }

                        Vector3 centre = (corner[0] + corner[1] + corner[2]) / 3f;
                        if (!box.Contains(centre))
                        {
                            continue;
                        }

                        int half = centre.x < middle ? 0 : 1;
                        foreach (int k in round)
                        {
                            Vector3 normal = filter.transform.TransformDirection(facing[faces[i + k]]).normalized;
                            points[half].Add(back * (corner[k] + normal * over - parent.position));
                            normals[half].Add(back * normal);
                        }
                    }
                }
            }

            return new[] { 0, 1 }.Select(half =>
            {
                int count = points[half].Count;
                if (count == 0)
                {
                    throw new InvalidOperationException($"{name}: nothing of the isle stands there.");
                }

                var skin = new Mesh { indexFormat = IndexFormat.UInt32 };
                skin.SetVertices(points[half]);
                skin.SetNormals(normals[half]);
                skin.SetUVs(0, Enumerable.Repeat(new Vector2(0.3f, 0f), count).ToList());
                skin.SetColors(Enumerable.Repeat(Color.white, count).ToList());
                skin.SetTriangles(Enumerable.Range(0, count).ToArray(), 0);
                MeshRenderer renderer = Shown(name + half, parent, Saved(skin, name + half));
                renderer.transform.SetPositionAndRotation(parent.position, up);
                return (Object)renderer;
            }).ToArray();
        }

        static MeshRenderer Shown(string name, Transform parent, Mesh mesh)
        {
            var shown = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shown.transform.SetParent(parent, false);
            shown.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shown.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>Beside the land's own meshes; the one of the last build is written over, so that its references hold.</summary>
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

        // ---- What one sees beforehand ---------------------------------------------------------------------------------------

        /// <summary>
        /// West of the place the small land in the air, with the violet over it, and east of it the friend they have lost, in the colours he had: red
        /// coat, dark curls, the kite in his hand. He looks at the land.
        /// </summary>
        static ChoiceVision Throne(Transform parent, PlayerJoinManager joinManager, Material light)
        {
            const float radius = 1.35f;
            Vector3 middle = new Vector3(-12.5f, Floor, 226f), landAt = new Vector3(-16.5f, Floor + 0.95f, 226.6f), friendAt = new Vector3(-9.3f, Floor, 224.7f);
            GameObject root = Child("What He Shows", parent, middle);
            MeshRenderer land = Painted("Small Land", root.transform, Saved(Land(radius), "OC_SmallLand"));
            land.transform.position = landAt;
            Mesh tangle = Saved(Tangle(), "OC_SmallTangle");
            var violet = new List<Object>();
            for (int i = 0; i < 11; i++)
            {
                // Over all of the land; the ring will push each straight outwards.
                float turn = i * 137.5f, far = radius * (0.24f + 0.72f * Mathf.Sqrt((i + 0.5f) / 11f));
                MeshRenderer piece = Painted("Violet", root.transform, tangle);
                piece.transform.SetPositionAndRotation(landAt + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 0f, far) + Vector3.up * 0.16f, Quaternion.Euler(0f, i * 71f, 0f));
                piece.transform.localScale = Vector3.one * (0.85f + 0.13f * (i % 4));
                violet.Add(piece.transform);
            }

            GameObject holder = Child("The Friend They Lost", root.transform, friendAt, Quaternion.LookRotation(new Vector3(landAt.x - friendAt.x, 0f, 3f)));
            string clips = $"{Valley}/People_Animations.fbx";
            AnimationClip stands = WarFrontSceneBuilder.Clip(clips, "KiteMaker_Stand"), offers = WarFrontSceneBuilder.Clip(clips, "KiteMaker_HoldOut");
            Animator animator = WarFrontSceneBuilder.PlacePerson(Valley, "KiteMaker", holder.transform, Vector3.zero, false, stands);
            Transform hand = animator.GetComponentsInChildren<Transform>().First(one => one.name == "hold_l");
            GameObject kite = Child("Kite", hand, hand.position);
            HighmarchSceneBuilder.Model("LV_Kite", kite.transform, ValleyLand);
            kite.transform.localRotation = Quaternion.identity;
            kite.transform.localScale = Vector3.one * (0.22f / hand.lossyScale.x);

            // He is there, not a violet echo of himself: the painted colours, a little warmer, and mist only at his edges.
            Material look = MillToSaltcoastBuilder.ModelMaterial("OC_lost_friend", "Echo/Remembered", Folder);
            look.SetColor("_Deep", new Color(0.16f, 0.07f, 0.08f));
            look.SetColor("_Bright", new Color(1f, 0.82f, 0.7f));
            look.SetColor("_Rim", new Color(1f, 0.78f, 0.4f));
            look.SetFloat("_RimStrength", 0.35f);
            look.SetFloat("_Paint", 1f);
            look.SetFloat("_Shimmer", 0.15f);
            EditorUtility.SetDirty(look);
            foreach (Renderer part in animator.GetComponentsInChildren<Renderer>(true))
            {
                part.sharedMaterials = Enumerable.Repeat(look, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;

                // The light in his mask is that of an echo.
                part.gameObject.SetActive(!part.name.EndsWith("_Light"));
            }

            var friend = holder.AddComponent<NightFigure>();
            Set(friend, ("_animator", animator), ("_alpha", 0.98f));
            var vision = root.AddComponent<ChoiceVision>();
            Set(vision, ("_side", (int)Side.HoldOn), ("_light", light), ("_joinManager", joinManager), ("_land", land.transform), ("_landRadius", radius), ("_violet", violet.ToArray()),
                ("_friend", friend), ("_stands", stands), ("_offers", offers));
            return vision;
        }

        /// <summary>Between the place and the tree's root: dark earth, and an image of the crown that sinks into it.</summary>
        static ChoiceVision Tree(Transform parent, PlayerJoinManager joinManager, Material light, Transform crown)
        {
            var at = new Vector3(12.5f, Floor, 228.5f);
            GameObject root = Child("What Nobody Knows", parent, at);
            MeshRenderer earth = Painted("Dark Earth", root.transform, Saved(Earth(), "OC_DarkEarth"));
            earth.transform.position = at;
            GameObject picture = Object.Instantiate(crown.gameObject, root.transform);
            picture.name = "Crown That Sinks";
            picture.transform.SetPositionAndRotation(at, crown.rotation);
            picture.transform.localScale *= 0.85f;
            foreach (Collider body in picture.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(body);
            }

            Material memory = OldCapitalSceneBuilder.Memory("OC_crown_memory", new Color(0.62f, 0.32f, 0.06f), new Color(1f, 0.8f, 0.34f), 0.94f);
            foreach (Renderer part in picture.GetComponentsInChildren<Renderer>(true))
            {
                part.sharedMaterials = Enumerable.Repeat(memory, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            var lamp = Child("Its Light", root.transform, at + Vector3.up).AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 7f;
            lamp.color = Gold;
            lamp.intensity = 5f;
            var vision = root.AddComponent<ChoiceVision>();
            Set(vision, ("_side", (int)Side.LetGo), ("_light", light), ("_joinManager", joinManager), ("_crown", picture.transform), ("_earth", earth.transform), ("_lamp", lamp));
            return vision;
        }

        /// <summary>One of the meshes below, in their own painted colours.</summary>
        static MeshRenderer Painted(string name, Transform parent, Mesh mesh)
        {
            MeshRenderer shown = Shown(name, parent, mesh);
            shown.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_painted.mat");
            return shown;
        }

        /// <summary>Flat faces with a colour for each: what the small things here are made of.</summary>
        sealed class Facets
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Color> _colors = new List<Color>();

            public void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                _points.AddRange(new[] { a, b, c });
                _colors.AddRange(new[] { color, color, color });
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                Face(a, b, c, color);
                Face(a, c, d, color);
            }

            /// <summary>Round a foot up to a tip, or to a smaller ring at the top.</summary>
            public void Cone(Vector3 foot, float wide, float high, int sides, Color color, float top = 0f, float turned = 0f)
            {
                Vector3 At(int i, float r, float y) => foot + new Vector3(Mathf.Sin(turned + i * 2f * Mathf.PI / sides) * r, y, Mathf.Cos(turned + i * 2f * Mathf.PI / sides) * r);
                for (int i = 0; i < sides; i++)
                {
                    Color shade = Color.Lerp(color, Color.black, 0.08f * (i % 3));
                    if (top > 0f)
                    {
                        Face(At(i, wide, 0f), At(i + 1, wide, 0f), At(i + 1, top, high), At(i, top, high), shade);
                        Face(At(i, top, high), At(i + 1, top, high), foot + Vector3.up * high * 1.25f, Color.Lerp(shade, Color.white, 0.12f));
                    }
                    else
                    {
                        Face(At(i, wide, 0f), At(i + 1, wide, 0f), foot + Vector3.up * high, shade);
                    }
                }
            }

            public Mesh Made()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_points);
                mesh.SetColors(_colors);
                mesh.SetTriangles(Enumerable.Range(0, _points.Count).ToArray(), 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }

        /// <summary>
        /// A small image of the land in the air: hills and a mountain with snow, a river from it to the edge, woods, a village, and in the middle the white
        /// tower with its golden roof. Below it is rock.
        /// </summary>
        static Mesh Land(float radius)
        {
            const int rings = 9, around = 30;
            var made = new Facets();
            var random = new System.Random(11);
            float Between(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            float Hill(float x, float z, float at, float to, float high, float wide) => high * Mathf.Exp(-((x - at) * (x - at) + (z - to) * (z - to)) / (wide * wide));

            // In shares of its radius.
            float High(float x, float z) => 0.04f + Hill(x, z, -0.5f, 0.45f, 0.5f, 0.24f) + Hill(x, z, -0.2f, 0.66f, 0.26f, 0.2f) + Hill(x, z, 0.55f, 0.5f, 0.17f, 0.28f) + Hill(x, z, 0.62f, -0.35f, 0.1f, 0.25f)
                + 0.012f * Mathf.Sin(x * 17f + z * 9f) - 0.04f * Mathf.Max(0f, x * x + z * z - 0.7f);
            float River(float x, float z) => z < 0.3f ? Mathf.Abs(x + 0.32f - 0.3f * Mathf.Sin((0.4f - z) * 2.6f)) : 1f;
            Vector3 On(float x, float z) => new Vector3(x, High(x, z), z) * radius;
            Vector3 At(int ring, int i)
            {
                i %= around;
                float turn = i * 2f * Mathf.PI / around + ring * 0.09f, far = ring / (float)rings * (ring == rings ? 0.97f + 0.05f * Mathf.Sin(i * 2.7f) : 1f);
                return On(Mathf.Sin(turn) * far, Mathf.Cos(turn) * far);
            }

            Color ColorOf(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 at = (a + b + c) / (3f * radius);
                float patch = Mathf.PerlinNoise(at.x * 5f + 7f, at.z * 5f + 3f);
                if (River(at.x, at.z) < 0.05f)
                {
                    return new Color(0.3f, 0.62f, 0.86f);
                }

                return at.y > 0.36f ? new Color(0.95f, 0.96f, 1f) : at.y > 0.21f ? Color.Lerp(new Color(0.5f, 0.47f, 0.46f), new Color(0.64f, 0.6f, 0.56f), patch)
                    : Color.Lerp(new Color(0.33f, 0.58f, 0.24f), new Color(0.68f, 0.78f, 0.34f), patch);
            }

            for (int ring = 0; ring < rings; ring++)
            {
                for (int i = 0; i < around; i++)
                {
                    Vector3 a = At(ring, i), b = At(ring, i + 1), c = At(ring + 1, i + 1), d = At(ring + 1, i);
                    made.Face(a, d, c, ColorOf(a, d, c));
                    if (ring > 0)
                    {
                        made.Face(a, c, b, ColorOf(a, c, b));
                    }
                }
            }

            // Rock, down to a point.
            (float far, float down)[] below = { (1f, 0f), (0.86f, 0.16f), (0.55f, 0.4f), (0.2f, 0.6f), (0f, 0.68f) };
            Vector3 Under(int step, int i)
            {
                i = (i % around + around) % around;
                if (step == 0)
                {
                    return At(rings, i);
                }

                float turn = i * 2f * Mathf.PI / around + rings * 0.09f, far = below[step].far * (1f + 0.12f * Mathf.Sin(i * 1.9f + step * 2f));
                return new Vector3(Mathf.Sin(turn) * far, -below[step].down * (1f + 0.1f * Mathf.Sin(i * 2.7f + step)), Mathf.Cos(turn) * far) * radius;
            }

            for (int step = 0; step + 1 < below.Length; step++)
            {
                for (int i = 0; i < around; i++)
                {
                    Color rock = Color.Lerp(new Color(0.46f, 0.34f, 0.26f), new Color(0.27f, 0.21f, 0.23f), (step + 0.5f * (i % 2)) / 4f);
                    made.Face(Under(step, i), Under(step + 1, i), Under(step + 1, i + 1), Under(step, i + 1), rock);
                }
            }

            var middle = new Vector2(0.15f, 0.04f);
            for (int i = 0; i < 46; i++)
            {
                // Two woods, and a tree here and there.
                float wood = i % 5 == 0 ? 0.75f : 0.24f;
                Vector2 heart = i % 2 == 0 ? new Vector2(0.52f, 0.3f) : new Vector2(-0.62f, -0.2f);
                float x = heart.x + Between(-wood, wood), z = heart.y + Between(-wood, wood);
                if (x * x + z * z > 0.82f || River(x, z) < 0.09f || High(x, z) > 0.2f || (new Vector2(x, z) - middle).magnitude < 0.2f || (new Vector2(x, z) - new Vector2(0.26f, -0.46f)).magnitude < 0.2f)
                {
                    continue;
                }

                made.Cone(On(x, z) + Vector3.down * 0.01f, Between(0.045f, 0.065f), Between(0.13f, 0.2f), 5, Color.Lerp(new Color(0.16f, 0.4f, 0.2f), new Color(0.3f, 0.52f, 0.2f), Between(0f, 1f)), turned: Between(0f, 2f));
            }

            foreach ((float x, float z, float turn) in new[] { (0.2f, -0.42f, 20f), (0.32f, -0.5f, 75f), (0.22f, -0.58f, -30f), (0.36f, -0.36f, 110f), (0.12f, -0.52f, 50f), (0.32f, -0.63f, 10f) })
            {
                House(made, On(x, z), Quaternion.Euler(0f, turn, 0f), 0.055f * radius);
            }

            Vector3 tower = On(middle.x, middle.y);
            made.Cone(tower, 0.1f, 0.05f, 8, new Color(0.8f, 0.76f, 0.7f), 0.095f);
            made.Cone(tower, 0.055f, 0.3f, 8, new Color(0.95f, 0.92f, 0.86f), 0.045f);
            made.Cone(tower + Vector3.up * 0.3f, 0.07f, 0.13f, 8, new Color(1f, 0.76f, 0.26f));
            return made.Made();
        }

        /// <summary>White walls and a red roof.</summary>
        static void House(Facets made, Vector3 at, Quaternion turn, float size)
        {
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z) * size;
            Color wall = new Color(0.95f, 0.89f, 0.78f), roof = new Color(0.86f, 0.4f, 0.24f);
            made.Face(P(-0.8f, -0.2f, -0.55f), P(-0.8f, 0.8f, -0.55f), P(0.8f, 0.8f, -0.55f), P(0.8f, -0.2f, -0.55f), wall);
            made.Face(P(0.8f, -0.2f, 0.55f), P(0.8f, 0.8f, 0.55f), P(-0.8f, 0.8f, 0.55f), P(-0.8f, -0.2f, 0.55f), wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 a = P(side * 0.8f, -0.2f, side * -0.55f), b = P(side * 0.8f, 0.8f, side * -0.55f), c = P(side * 0.8f, 0.8f, side * 0.55f), d = P(side * 0.8f, -0.2f, side * 0.55f);
                made.Face(a, b, c, d, wall);
                made.Face(b, P(side * 0.8f, 1.5f, 0f), c, wall);
            }

            made.Face(P(-0.95f, 0.68f, -0.72f), P(-0.95f, 1.55f, 0f), P(0.95f, 1.55f, 0f), P(0.95f, 0.68f, -0.72f), roof);
            made.Face(P(0.95f, 0.68f, 0.72f), P(0.95f, 1.55f, 0f), P(-0.95f, 1.55f, 0f), P(-0.95f, 0.68f, 0.72f), Color.Lerp(roof, Color.black, 0.12f));
        }

        /// <summary>A piece of the violet tangle: a few roots in a knot, half a metre across.</summary>
        static Mesh Tangle()
        {
            const int steps = 9, sides = 4;
            var made = new Facets();
            for (int root = 0; root < 6; root++)
            {
                Quaternion turn = Quaternion.Euler(0f, root * 61f, 0f) * Quaternion.Euler(root % 3 * 17f - 14f, 0f, 0f);
                float wide = 0.17f + 0.04f * (root % 3), high = 0.1f + 0.06f * (root % 2);
                Vector3 At(float t) => turn * new Vector3((t - 0.5f) * 2f * wide, high * Mathf.Sin(t * Mathf.PI) + 0.03f * Mathf.Sin(t * 11f + root), 0.07f * Mathf.Sin(t * 6f + root * 1.4f));
                for (int i = 0; i < steps; i++)
                {
                    float t = i / (float)steps, next = (i + 1f) / steps;
                    Vector3 a = At(t), b = At(next);
                    Quaternion along = Quaternion.LookRotation(b - a);
                    float thick = 0.032f * (1f - 0.75f * Mathf.Abs(2f * t - 1f)), thickNext = 0.032f * (1f - 0.75f * Mathf.Abs(2f * next - 1f));
                    Color color = Color.Lerp(new Color(0.24f, 0.1f, 0.42f), new Color(0.66f, 0.4f, 1f), 0.25f + 0.6f * Mathf.Sin(t * Mathf.PI) * (0.6f + 0.1f * (root % 4)));
                    for (int k = 0; k < sides; k++)
                    {
                        Vector3 one = along * (Quaternion.Euler(0f, 0f, k * 360f / sides) * Vector3.up), two = along * (Quaternion.Euler(0f, 0f, (k + 1) * 360f / sides) * Vector3.up);
                        made.Face(a + one * thick, a + two * thick, b + two * thickNext, b + one * thickNext, color);
                    }
                }
            }

            return made.Made();
        }

        /// <summary>A patch of dark earth with clods in it, ragged at the edge.</summary>
        static Mesh Earth()
        {
            const int around = 26;
            var made = new Facets();
            Color deep = new Color(0.1f, 0.065f, 0.055f), dry = new Color(0.23f, 0.16f, 0.12f);
            Vector3 At(int ring, int i)
            {
                i %= around;
                float turn = i * 2f * Mathf.PI / around, ragged = 1f + (ring == 3 ? 0.14f * Mathf.Sin(i * 2.4f) + 0.08f * Mathf.Sin(i * 5.3f) : 0f);
                float far = new[] { 0f, 0.6f, 1.25f, 1.75f }[ring] * ragged, high = ring == 3 ? 0.005f : ring == 0 ? 0.05f : 0.06f + 0.045f * Mathf.Sin(i * 1.7f + ring * 2.2f);
                return new Vector3(Mathf.Sin(turn) * far, high, Mathf.Cos(turn) * far);
            }

            for (int ring = 0; ring < 3; ring++)
            {
                for (int i = 0; i < around; i++)
                {
                    Color color = Color.Lerp(deep, dry, ring * 0.3f + 0.12f * (i % 3));
                    made.Face(At(ring, i), At(ring + 1, i), At(ring + 1, i + 1), color);
                    if (ring > 0)
                    {
                        made.Face(At(ring, i), At(ring + 1, i + 1), At(ring, i + 1), Color.Lerp(color, deep, 0.3f));
                    }
                }
            }

            for (int i = 0; i < 17; i++)
            {
                float turn = i * 137.5f * Mathf.Deg2Rad, far = 0.5f + 1.15f * Mathf.Sqrt(i / 17f), size = 0.07f + 0.025f * (i * 7 % 4);
                made.Cone(new Vector3(Mathf.Sin(turn) * far, 0.02f, Mathf.Cos(turn) * far), size, size * 0.8f, 5, Color.Lerp(deep, dry, 0.3f + 0.2f * (i % 4)), size * 0.6f, i);
            }

            return made.Made();
        }

        /// <summary>Cushions of moss round somebody's feet, with a few stalks in them.</summary>
        static Mesh Moss()
        {
            var made = new Facets();
            Color dark = new Color(0.12f, 0.38f, 0.08f), fresh = new Color(0.46f, 0.86f, 0.14f);
            for (int i = 0; i < 27; i++)
            {
                float turn = i * 137.5f * Mathf.Deg2Rad, far = 0.2f + 0.48f * Mathf.Sqrt((i + 0.5f) / 27f), size = 0.17f - 0.09f * (far - 0.2f) + 0.02f * (i % 3);
                var at = new Vector3(Mathf.Sin(turn) * far, -0.01f, Mathf.Cos(turn) * far);
                made.Cone(at, size, size * 0.42f, 7, Color.Lerp(dark, fresh, 0.2f + 0.18f * (i % 4)), size * 0.62f, i);
                if (i % 4 == 1)
                {
                    made.Cone(at + Vector3.up * size * 0.4f, 0.007f, 0.11f, 3, new Color(0.55f, 0.4f, 0.2f));
                    made.Cone(at + Vector3.up * (size * 0.4f + 0.1f), 0.014f, 0.035f, 4, new Color(0.86f, 0.52f, 0.2f));
                }
            }

            return made.Made();
        }

        // ---- The friend -----------------------------------------------------------------------------------------------------

        /// <param name="arena">The middle of the hall's floor.</param>
        /// <param name="flames">The hall's own flames: his lamps burn in their places.</param>
        internal static CapitalReveal Reveal(Transform hall, Vector3 arena, Transform crown, PlayerJoinManager joinManager, KeeperFight keeper, Object[] flames)
        {
            GameObject root = Child("The Friend", hall, arena);
            Vector3 stands = arena + new Vector3(0f, 0f, 3.6f), comes = arena + new Vector3(-3f, 1.2f, 28f), halts = arena + new Vector3(0f, 0.1f, 18.9f);
            LanternFriend friend = LamplighterBuilder.PlaceFriend(root.transform, comes, stands);

            // What he brings out from under his cloak in this clip is not a lamp this time.
            foreach (SkinnedMeshRenderer mesh in friend.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(one => one.name.EndsWith("SmallLamp")))
            {
                mesh.gameObject.SetActive(false);
            }

            // From far away, down from the throne, somebody in a dark hood: the one of that night. No lamp, and the sword stays under the cloak.
            NightFigure hooded = OldCapitalSceneBuilder.Figure("Hooded One", root.transform, comes, 180f, true, 0.97f, false);

            GameObject picture = Object.Instantiate(crown.gameObject, root.transform);
            picture.name = "Crown He Sees";
            picture.transform.SetPositionAndRotation(arena + Vector3.up * 2f, Quaternion.identity);
            foreach (Collider body in picture.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(body);
            }

            GameObject sword = Sword(root.transform, out float length);
            var reveal = root.AddComponent<CapitalReveal>();
            Set(reveal, ("_joinManager", joinManager), ("_scene", Told("Reveal Scene", root.transform, joinManager)), ("_keeper", keeper), ("_friend", friend), ("_flames", flames),
                ("_hooded", hooded), ("_stand", OldCapitalSceneBuilder.GuardClip("Guard_Idle")), ("_walk", OldCapitalSceneBuilder.GuardClip("Walk_Loop")), ("_halts", halts),
                ("_crown", picture.transform), ("_sword", sword.transform), ("_swordLong", length), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_comesFrom", comes), ("_stands", stands), ("_crownHangs", arena + new Vector3(-1.3f, 1.35f, 1.9f)),
                ("_players", new[] { arena + new Vector3(-1.1f, 0f, -0.4f), arena + new Vector3(1.1f, 0f, -0.4f) }));

            // Small and far away at the end of the hall; nearer, where he turns into the friend; he greets, seen from between the two, and there the page is told; the crown and he; his hand with the sword; the hood; and the hall round all of them.
            (float at, Vector3 from, Vector3 aim, float wide)[] shots =
            {
                (0f, new Vector3(-1.6f, 1.5f, 0.6f), new Vector3(-0.2f, 1.9f, 18f), 28f),
                (RevealBeats.Glows - 1.2f, new Vector3(1.5f, 1.2f, 1f), new Vector3(0f, 1.6f, 9f), 36f),
                (RevealBeats.Greets - 0.35f, new Vector3(0.4f, 1.6f, 0.1f), new Vector3(0f, 1.5f, 3.6f), 47f),
                (RevealBeats.Sees + 0.05f, new Vector3(2.4f, 1.6f, 0.5f), new Vector3(-0.6f, 1.4f, 3f), 44f),
                (RevealBeats.Draws + 0.15f, new Vector3(2.1f, 1.2f, 0.9f), new Vector3(0.2f, 1.15f, 3.4f), 42f),
                (RevealBeats.Changes - 0.1f, new Vector3(-0.3f, 0.95f, -0.1f), new Vector3(0f, 1.6f, 3.6f), 48f),
                (RevealBeats.Changes + 3f, new Vector3(0f, 3.4f, -6.6f), new Vector3(0f, 1.5f, 4f), 52f),
            };
            var serialized = new SerializedObject(reveal);
            Fill(serialized.FindProperty("_shots"), shots.Length, (item, i) =>
            {
                item.FindPropertyRelative("At").floatValue = shots[i].at;
                item.FindPropertyRelative("From").vector3Value = arena + shots[i].from;
                item.FindPropertyRelative("Aim").vector3Value = arena + shots[i].aim;
                item.FindPropertyRelative("Wide").floatValue = shots[i].wide;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return reveal;
        }

        /// <summary>The players' own sword, hanging from its grip: its point straight down.</summary>
        static GameObject Sword(Transform parent, out float length)
        {
            GameObject holder = Child("Their Sword", parent, parent.position);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CharacterBuilder.LoadModel());
            MeshFilter own = model.GetComponentsInChildren<MeshFilter>(true).First(part => part.name.StartsWith("Greatsword"));
            Bounds bounds = own.sharedMesh.bounds;
            int axis = bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z ? 0 : bounds.size.y >= bounds.size.z ? 1 : 2;
            Vector3 along = Vector3.zero;
            along[axis] = bounds.size[axis] / 2f;

            // The hand is at the grip: the other end is the point.
            Vector3 hand = own.transform.InverseTransformPoint(own.transform.parent.position), tip = bounds.center + along, end = bounds.center - along;
            if ((end - hand).sqrMagnitude > (tip - hand).sqrMagnitude)
            {
                (tip, end) = (end, tip);
            }

            float scale = own.transform.lossyScale.x;
            Vector3 grip = Vector3.Lerp(end, tip, 0.12f);
            length = (tip - grip).magnitude * scale;
            MeshRenderer blade = Shown("Blade", holder.transform, own.sharedMesh);
            blade.sharedMaterials = own.GetComponent<MeshRenderer>().sharedMaterials;
            blade.shadowCastingMode = ShadowCastingMode.On;
            Quaternion turn = Quaternion.FromToRotation(tip - grip, Vector3.down);
            blade.transform.localRotation = turn;
            blade.transform.localScale = Vector3.one * scale;
            blade.transform.localPosition = -(turn * (grip * scale));
            Object.DestroyImmediate(model);
            return holder;
        }
    }
}
