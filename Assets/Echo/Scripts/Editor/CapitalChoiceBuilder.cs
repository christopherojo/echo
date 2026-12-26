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
    /// what would come of each, and the fight between the two players. <see cref="OldCapitalSceneBuilder"/> calls it; it has no scene of its own.
    /// </summary>
    static class CapitalChoiceBuilder
    {
        const string Folder = "Assets/Echo/Art/Environments/OldCapitalLand";
        const string Residents = "Assets/Echo/Art/Characters/Residents", Valley = "Assets/Echo/Art/Characters/ValleyPeople";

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
                ("_halves", CrownHalves(crown, root.transform)), ("_middle", arena), ("_crownFrom", new Vector3(0f, 5.5f, 219f)),
                ("_twoFrom", arena + new Vector3(0f, 2.4f, -9f)), ("_twoAt", arena + new Vector3(0f, 2f, 7f)));

            var choice = root.AddComponent<CapitalChoice>();
            Set(choice, ("_joinManager", joinManager), ("_config", config), ("_travel", JourneyBuilder.TravelTo(Echo.Menus.SceneNames.OldCapital)), ("_scene", scene), ("_duel", duel),
                ("_spots", new Object[] { throne, tree }), ("_visions", new Object[] { Throne(root.transform, light), Tree(root.transform, light) }),
                ("_visionFrom", new[] { new Vector3(-10f, 8f, 215f), new Vector3(10f, 8f, 215f) }), ("_visionAt", new[] { new Vector3(-12.5f, 3.6f, 229f), new Vector3(12.5f, 3.6f, 229f) }));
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

        /// <summary>The crown, broken in two across its middle: each half where the whole one stands.</summary>
        static Object[] CrownHalves(Transform crown, Transform parent)
        {
            MeshFilter[] parts = crown.GetComponentsInChildren<MeshFilter>();
            return new[] { 0, 1 }.Select(half =>
            {
                GameObject holder = Child(half == 0 ? "Western Half" : "Eastern Half", parent, crown.position, crown.rotation);
                for (int p = 0; p < parts.Length; p++)
                {
                    MeshFilter whole = parts[p];
                    Matrix4x4 inCrown = crown.worldToLocalMatrix * whole.transform.localToWorldMatrix;
                    Mesh broken = Object.Instantiate(whole.sharedMesh);
                    Vector3[] at = broken.vertices;
                    for (int sub = 0; sub < broken.subMeshCount; sub++)
                    {
                        int[] faces = broken.GetTriangles(sub);
                        var left = new List<int>();
                        for (int i = 0; i < faces.Length; i += 3)
                        {
                            Vector3 centre = inCrown.MultiplyPoint3x4((at[faces[i]] + at[faces[i + 1]] + at[faces[i + 2]]) / 3f);

                            // Not cut, but broken: the edge runs to and fro.
                            if (centre.x + 0.12f * Mathf.Sin(centre.y * 9f + centre.z * 5f) < 0f == (half == 0))
                            {
                                left.AddRange(new[] { faces[i], faces[i + 1], faces[i + 2] });
                            }
                        }

                        broken.SetTriangles(left, sub);
                    }

                    MeshRenderer renderer = Shown("Piece", holder.transform, Saved(broken, $"OC_CrownHalf{half}_{p}"));
                    renderer.sharedMaterials = whole.GetComponent<MeshRenderer>().sharedMaterials;
                    renderer.transform.localPosition = crown.InverseTransformPoint(whole.transform.position);
                    renderer.transform.localRotation = Quaternion.Inverse(crown.rotation) * whole.transform.rotation;
                    renderer.transform.localScale = whole.transform.lossyScale;
                }

                return (Object)holder.transform;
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

        // ---- What would come of it ------------------------------------------------------------------------------------------

        /// <summary>Where people stand, seen from a place: outside its ring.</summary>
        static readonly Vector3[] Stand = { new Vector3(-4.1f, 0f, 0.8f), new Vector3(-3.2f, 0f, -2.6f), new Vector3(3.3f, 0f, -2.4f), new Vector3(4.2f, 0f, 0.9f), new Vector3(-5.4f, 0f, -1.1f) };

        static ChoiceVision Throne(Transform parent, Material light)
        {
            var middle = new Vector3(-12.5f, Floor, 226f);
            var roots = new List<Vector3>();
            foreach (Vector3 stand in Stand)
            {
                roots.Add(new Vector3(-12.5f + Mathf.Clamp(stand.x * 0.5f, -2.2f, 2.2f), Floor + 0.06f, 228.4f));
                roots.Add(middle + stand + Vector3.up * 0.06f);
            }

            return Vision("What Stays", Side.HoldOn, parent, middle, light, roots.ToArray(), Array.Empty<Object>(), null);
        }

        static ChoiceVision Tree(Transform parent, Material light)
        {
            var middle = new Vector3(12.5f, Floor, 226f);
            Transform meadow = Child("Meadow", parent, middle).transform;
            Mesh sprout = Saved(Sprout(), "OC_Sprout");
            var paint = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/OC_painted.mat");
            var random = new System.Random(7);
            float Between(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var green = new List<Object>();
            foreach (Vector3 stand in Stand)
            {
                for (int i = 0; i < 6; i++)
                {
                    MeshRenderer tuft = Shown("Sprout", meadow, sprout);
                    tuft.sharedMaterial = paint;
                    tuft.transform.SetPositionAndRotation(middle + stand + new Vector3(Between(-1f, 1f), 0f, Between(-0.9f, 0.9f)), Quaternion.Euler(0f, Between(0f, 360f), 0f));
                    tuft.transform.localScale = Vector3.one * Between(0.75f, 1.35f);
                    green.Add(tuft.transform);
                }
            }

            ParticleSystem petals = Flakes("Petals", meadow, 0f, new ParticleSystem.MinMaxCurve(0.1f, 0.2f), new ParticleSystem.MinMaxCurve(0.2f, 0.9f), new ParticleSystem.MinMaxCurve(0.7f, 1.8f));
            petals.transform.localPosition = new Vector3(0f, 1f, -0.8f);
            ParticleSystem.MainModule main = petals.main;
            main.prewarm = false;
            main.startLifetime = 3f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.6f, 1f), new Color(1f, 0.86f, 0.95f));
            ParticleSystem.ShapeModule shape = petals.shape;
            shape.scale = new Vector3(11f, 1.8f, 4.4f);
            var renderer = petals.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = TutorialStretchBuilder.PetalMaterial();
            renderer.maxParticleSize = 0.02f;
            return Vision("What Goes", Side.LetGo, parent, middle, light, Array.Empty<Vector3>(), green.ToArray(), petals);
        }

        static ChoiceVision Vision(string name, Side side, Transform parent, Vector3 middle, Material light, Vector3[] roots, Object[] green, ParticleSystem petals)
        {
            GameObject root = Child(name, parent, middle);
            Material violet = MillToSaltcoastBuilder.ModelMaterial("OC_violet_town", "Echo/Memory", Folder);
            violet.SetColor("_Deep", new Color(0.3f, 0.16f, 0.6f));
            violet.SetColor("_Bright", new Color(0.74f, 0.55f, 1f));
            violet.SetColor("_Rim", new Color(0.9f, 0.78f, 1f));
            violet.SetFloat("_Alpha", 0.8f);
            violet.SetFloat("_RimStrength", 1.1f);
            EditorUtility.SetDirty(violet);

            string residents = $"{Residents}/Resident_Animations.fbx", valley = $"{Valley}/People_Animations.fbx";
            (string folder, string who, string clips, string clip)[] all =
            {
                (Residents, "Porter", residents, "PorterHail"), (Residents, "Fishmonger", residents, "FishServe"), (Valley, "Baker", valley, "Baker_Give"),
                (Valley, "KiteMaker", valley, "KiteMaker_LookUp"), (Residents, "Customer", residents, "ShopIdle"),
            };
            var people = new List<Object>();
            var clips = new List<Object>();
            for (int i = 0; i < Stand.Length; i++)
            {
                // They look at each other, as people do in a street.
                Vector3 at = middle + Stand[i], looks = middle + new Vector3(0f, 0f, -2f) - at;
                GameObject holder = Child(all[i].who, root.transform, at, Quaternion.LookRotation(looks));
                AnimationClip clip = WarFrontSceneBuilder.Clip(all[i].clips, all[i].clip);
                Animator animator = WarFrontSceneBuilder.PlacePerson(all[i].folder, all[i].who, holder.transform, Vector3.zero, false, clip);
                foreach (Renderer part in animator.GetComponentsInChildren<Renderer>())
                {
                    part.sharedMaterials = Enumerable.Repeat(violet, part.sharedMaterials.Length).ToArray();
                }

                var figure = holder.AddComponent<NightFigure>();
                Set(figure, ("_animator", animator), ("_alpha", 0.8f));
                people.Add(figure);
                clips.Add(clip);
            }

            var vision = root.AddComponent<ChoiceVision>();
            Set(vision, ("_side", (int)side), ("_people", people.ToArray()), ("_clips", clips.ToArray()), ("_light", light), ("_roots", roots), ("_green", green));
            if (petals != null)
            {
                Set(vision, ("_petals", petals));
            }

            return vision;
        }

        /// <summary>A tuft of young grass with two small flowers in it.</summary>
        static Mesh Sprout()
        {
            var points = new List<Vector3>();
            var colors = new List<Color>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Color low, Color high)
            {
                // From both sides.
                points.AddRange(new[] { a, b, c, a, c, b });
                colors.AddRange(new[] { low, low, high, low, high, low });
            }

            Color dark = new Color(0.2f, 0.44f, 0.16f), fresh = new Color(0.56f, 0.82f, 0.3f), white = new Color(1f, 0.93f, 0.96f), heart = new Color(1f, 0.78f, 0.35f);
            for (int i = 0; i < 9; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 137f, 0f);
                float high = 0.34f + 0.05f * (i * 7 % 5), aside = 0.1f + 0.03f * (i % 4);
                Vector3 foot = turn * new Vector3(0f, 0f, 0.05f);
                Face(foot + turn * Vector3.left * 0.035f, foot + turn * Vector3.right * 0.035f, turn * new Vector3(0f, high, 0.05f + aside), dark, fresh);
            }

            foreach (Vector3 top in new[] { new Vector3(0.09f, 0.44f, 0.05f), new Vector3(-0.1f, 0.36f, -0.06f) })
            {
                Face(new Vector3(-0.01f, 0f, 0f), new Vector3(0.01f, 0f, 0f), top, dark, fresh);
                for (int i = 0; i < 5; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, i * 72f, 0f), next = Quaternion.Euler(0f, i * 72f + 50f, 0f);
                    Face(top + turn * new Vector3(0f, 0.025f, 0.075f), top + next * new Vector3(0f, 0.025f, 0.075f), top, white, heart);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(Enumerable.Range(0, points.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // ---- The friend -----------------------------------------------------------------------------------------------------

        /// <param name="arena">The middle of the hall's floor.</param>
        /// <param name="flames">The hall's own flames: his lamps burn in their places.</param>
        internal static CapitalReveal Reveal(Transform hall, Vector3 arena, Transform crown, PlayerJoinManager joinManager, KeeperFight keeper, Object[] flames)
        {
            GameObject root = Child("The Friend", hall, arena);
            Vector3 stands = arena + new Vector3(0f, 0f, 3.6f), comes = arena + new Vector3(9.87f, 0f, 11.55f);
            LanternFriend friend = LamplighterBuilder.PlaceFriend(root.transform, comes, stands);

            // What he brings out from under his cloak in this clip is not a lamp this time.
            foreach (SkinnedMeshRenderer mesh in friend.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(one => one.name.EndsWith("SmallLamp")))
            {
                mesh.gameObject.SetActive(false);
            }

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
                ("_crown", picture.transform), ("_sword", sword.transform), ("_swordLong", length), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_comesFrom", comes), ("_stands", stands), ("_crownHangs", arena + new Vector3(-1.3f, 1.35f, 1.9f)),
                ("_players", new[] { arena + new Vector3(-1.1f, 0f, -0.4f), arena + new Vector3(1.1f, 0f, -0.4f) }));

            // He comes; he greets, seen from between the two; the crown and he; his hand with the sword; the hood; and the hall round all of them.
            (float at, Vector3 from, Vector3 aim, float wide)[] shots =
            {
                (0f, new Vector3(-2.8f, 1.8f, -3.6f), new Vector3(1.4f, 1.3f, 5f), 42f),
                (RevealBeats.Greets - 0.35f, new Vector3(0.4f, 1.6f, 0.1f), new Vector3(0f, 1.5f, 3.6f), 47f),
                (RevealBeats.Sees - 0.2f, new Vector3(2.4f, 1.6f, 0.5f), new Vector3(-0.6f, 1.4f, 3f), 44f),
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
