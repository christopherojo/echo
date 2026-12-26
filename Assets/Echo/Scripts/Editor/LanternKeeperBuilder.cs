using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Capital;
using Echo.Enemies;
using Echo.Session;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The Lantern Keeper, last boss of the Old Capital. Model and clips are Art/Blender/Claude/LanternKeeper. <see cref="Build"/> makes prefabs
    /// (also the echoes of the bosses they have beaten, from those bosses' own models), materials and the config asset; <see cref="Place"/> puts the whole fight under any object of the open scene; <see cref="BuildHall"/> makes
    /// a scene of its own to try it in (not in the build list). Run with -executeMethod Echo.Editor.LanternKeeperBuilder.BuildHall.
    /// </summary>
    public static class LanternKeeperBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/KeeperHall.unity";
        const string Source = "Art/Blender/Claude/LanternKeeper";
        const string Folder = "Assets/Echo/Art/Characters/LanternKeeper";
        const string ModelPath = Folder + "/LanternKeeper.fbx", ClipsPath = Folder + "/LanternKeeper_Animations.fbx", DyingPath = Folder + "/LanternKeeper_Dying.fbx", EchoClipsPath = Folder + "/LanternKeeper_Echo.fbx", ShapesPath = Folder + "/LanternKeeperShapes.asset";
        const string PrefabFolder = "Assets/Echo/Prefabs/Bosses";
        const string PrefabPath = PrefabFolder + "/LanternKeeper.prefab", LampPath = PrefabFolder + "/KeeperLamp.prefab", EchoPath = PrefabFolder + "/KeeperEcho.prefab", TwinPath = PrefabFolder + "/Double.prefab";
        const string PastFolder = PrefabFolder + "/Past", Characters = "Assets/Echo/Art/Characters";
        const string ConfigPath = "Assets/Echo/Config/LanternKeeper.asset";

        // The small lamps round the hall: one every 24 degrees, and the one he hangs up himself at 48.
        const int Lamps = 15, LastLamp = 2;
        const float LampHeight = 2.1f, LampOut = 0.2f;

        [MenuItem("Echo/Build Lantern Keeper")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(PrefabFolder);
            ArenaSceneBuilder.LoadOrCreateAsset<LanternKeeperConfig>(ConfigPath);
            CharacterBuilder.CopyModel(Source, Folder, "LanternKeeper");
            TutorialStretchBuilder.ImportClips(ClipsPath, loop: false);

            // How he crawls away from his echo and lies down (dying.py).
            File.Copy($"{Source}/LanternKeeper_Dying.fbx", DyingPath, true);
            AssetDatabase.ImportAsset(DyingPath);
            TutorialStretchBuilder.ImportClips(DyingPath, loop: false);

            // What he does as the king, how he falls and is torn up, and what the great echo does with its hands and feet (echo.py).
            File.Copy($"{Source}/LanternKeeper_Echo.fbx", EchoClipsPath, true);
            AssetDatabase.ImportAsset(EchoClipsPath);
            TutorialStretchBuilder.ImportClips(EchoClipsPath, loop: false);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/LanternKeeper.materials.json", $"{Folder}/Materials");
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.isReadable = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
            EchoOfThem();
            BuildKeeper(materials);
            BuildPasts();
            AssetDatabase.SaveAssets();
        }

        // ---- Echoes of bosses they have beaten ------------------------------------------------------------------------------

        /// <summary>The file of the Pangolin's ball is drawn this large (m, as in its own builder).</summary>
        const float BallDrawn = 0.8f;

        static string PastPath(KeeperPastKind kind) => $"{PastFolder}/{kind}.prefab";

        /// <summary>Their own models and clips, nothing else of them, a third smaller: the great echo fights here as well.</summary>
        static void BuildPasts()
        {
            ArenaSceneBuilder.EnsureFolder(PastFolder);
            const float large = KeeperPast.BallSize;
            Past(KeeperPastKind.Hare, MillToSaltcoastBuilder.HarePath, MillToSaltcoastBuilder.HarePath, 1f, null);
            Past(KeeperPastKind.GuardLord, $"{Characters}/Saltcoast/GuardLord.fbx", $"{Characters}/Saltcoast/GuardLord.fbx", 1.1f, "Hook");
            Past(KeeperPastKind.Ray, $"{Characters}/MirrorRay/MirrorRay.fbx", null, 0.45f, null, turned: true);
            Past(KeeperPastKind.Stag, $"{Characters}/BelfryStag/BelfryStag.fbx", $"{Characters}/BelfryStag/BelfryStag_Animations.fbx", 2f * large, null, turned: true);
            Past(KeeperPastKind.Ram, $"{Characters}/ClockhornRam/ClockhornRam.fbx", $"{Characters}/ClockhornRam/ClockhornRam_Animations.fbx", 2.6f * large, null, turned: true);
            Past(KeeperPastKind.Pangolin, $"{Characters}/KilnPangolin/KilnPangolin.fbx", $"{Characters}/KilnPangolin/KilnPangolin_Animations.fbx", 2.2f * large, null, turned: true);
            Past(KeeperPastKind.Heron, $"{Characters}/LanternHeron/LanternHeron.fbx", $"{Characters}/LanternHeron/LanternHeron_Animations.fbx", 0.8f, null, turned: true);
            Past(KeeperPastKind.Hound, $"{Characters}/ValleyHounds/HoundDawn.fbx", $"{Characters}/ValleyHounds/Hounds_Animations.fbx", 1.15f, "jaw", turned: null);
        }

        /// <param name="tip">The bone that strikes, for the gold star.</param>
        /// <param name="turned">The file looks the other way; null: if its head says so.</param>
        static void Past(KeeperPastKind kind, string path, string clips, float size, string tip, bool? turned = false)
        {
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (file == null)
            {
                Debug.LogWarning($"[Echo] Lantern Keeper: no {path}, so its echo doesn't come. Build that boss's scene first.");
                AssetDatabase.DeleteAsset(PastPath(kind));
                return;
            }

            var root = new GameObject(kind.ToString());
            GameObject holder = Child("Model", root.transform, Vector3.zero);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(file, holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Collider one in model.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(one);
            }

            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            if (turned ?? root.transform.InverseTransformPoint(bones.First(one => one.name == "head").position).z < 0f)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            }

            holder.transform.localScale = Vector3.one * size;
            Animator animator = model.GetComponent<Animator>();
            if (clips == null)
            {
                // The Ray is held by its bones.
                Object.DestroyImmediate(animator);
            }
            else if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            Glow(model);
            GameObject ball = null;
            float rolls = 0f;
            if (kind == KeeperPastKind.Pangolin)
            {
                rolls = AssetDatabase.LoadAssetAtPath<PangolinConfig>("Assets/Echo/Config/KilnPangolin.asset").BallRadius * KeeperPast.BallSize;
                ball = Child("Ball", root.transform, Vector3.up * rolls);
                var round = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Characters}/KilnPangolin/PangolinBall.fbx"), ball.transform);
                PrefabUtility.UnpackPrefabInstance(round, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                round.transform.localScale *= rolls / BallDrawn;
                Glow(round);
            }

            AnimationClip[] moves = clips == null ? new AnimationClip[0] : TutorialStretchBuilder.LoadClips(clips);
            var body = root.AddComponent<KeeperPastBody>();
            Set(body, ("_kind", (int)kind), ("_model", clips == null ? holder : model), ("_clips", moves), ("_ballRadius", rolls), ("_size", kind == KeeperPastKind.Ray ? 1.4f : Mathf.Max(1f, size)));
            if (ball != null)
            {
                Set(body, ("_ball", ball));
            }

            if (tip != null)
            {
                Transform bone = bones.First(one => one.name == tip);
                if (kind == KeeperPastKind.GuardLord)
                {
                    // The end of her hook as her swing begins, seen from her (Art/Blender/Claude/GuardLord/contact.json).
                    moves.First(clip => clip.name.EndsWith("Reap")).SampleAnimation(model, 0f);
                    GameObject end = Child("Hook Tip", bone, holder.transform.TransformPoint(new Vector3(0.9173f, 1.6023f, 2.4186f)));
                    bone = end.transform;
                }

                Set(body, ("_tip", bone));
            }

            PrefabUtility.SaveAsPrefabAsset(root, PastPath(kind));
            Object.DestroyImmediate(root);
        }

        /// <summary>All of it is light: it throws no shadow, and it is drawn wherever its limbs go.</summary>
        static void Glow(GameObject model)
        {
            foreach (Renderer one in model.GetComponentsInChildren<Renderer>(true))
            {
                one.sharedMaterials = Enumerable.Repeat(EchoSkin(), one.sharedMaterials.Length).ToArray();
                one.shadowCastingMode = ShadowCastingMode.Off;
                if (one is SkinnedMeshRenderer skin)
                {
                    skin.localBounds = new Bounds(skin.localBounds.center, Vector3.Max(skin.localBounds.size * 2f, Vector3.one));
                    skin.updateWhenOffscreen = true;
                }
            }
        }

        /// <summary>Light that hangs in the air (Echo/KeeperLight): his, and the Old Capital's signs.</summary>
        internal static Material Light() => MillToSaltcoastBuilder.ModelMaterial("LK_keeperlight", "Echo/KeeperLight", $"{Folder}/Materials");

        /// <summary>What becomes of him while he draws from the crown, and what stands round the hall (Echo/KeeperEcho).</summary>
        static Material EchoSkin() => MillToSaltcoastBuilder.ModelMaterial("LK_keeperecho", "Echo/KeeperEcho", $"{Folder}/Materials");

        static Material Plain(string name, Color color)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Toon", $"{Folder}/Materials");
            material.SetColor("_Albedo", color);
            return material;
        }

        static Material Chain() => Plain("LK_chain", new Color(0.62f, 0.5f, 0.66f));

        static void BuildKeeper(Dictionary<string, Material> materials)
        {
            var keeper = new GameObject("LanternKeeper");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), keeper.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform Bone(string bone) => bones.First(one => one.name == bone);

            // The file looks the other way.
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer skin in skins)
            {
                skin.localBounds = new Bounds(skin.localBounds.center, skin.localBounds.size * 2.4f);
                if (skin.name.EndsWith("Light") || skin.name.EndsWith("Shreds"))
                {
                    skin.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            Animator animator = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            AnimationClip[] clips = TutorialStretchBuilder.LoadClips(ClipsPath).Concat(TutorialStretchBuilder.LoadClips(DyingPath)).Concat(TutorialStretchBuilder.LoadClips(EchoClipsPath)).ToArray();
            SkinnedMeshRenderer Skin(string name) => skins.First(one => one.name == "LK_" + name);

            AssetDatabase.DeleteAsset(ShapesPath);
            SkinnedMeshRenderer crown = Skin("Crown");
            var pieces = new List<Object>();
            for (int i = 1; i <= KeeperBrain.CrownPoints; i++)
            {
                Mesh piece = Piece(crown, "crown_" + i);
                Keep(piece);
                pieces.Add(piece);
            }

            // Where the lamp hangs once he has hung it up, and its shape there.
            AnimationClip hang = clips.First(clip => clip.name.Substring(clip.name.LastIndexOf('|') + 1) == "HangLamp");
            hang.SampleAnimation(model, KeeperMoves.LampHangs);
            SkinnedMeshRenderer lampSkin = Skin("SmallLamp");
            Mesh lamp = Hanging(lampSkin, keeper.transform, out Vector3 hangs);
            Keep(lamp);
            Debug.Log($"[Echo] Lantern Keeper: the lamp hangs at {hangs}, {pieces.Count} crown pieces, first {((Mesh)pieces[0]).vertexCount} corners, {clips.Length} clips");
            BuildLamp(lamp, lampSkin.sharedMaterials);
            clips.First(clip => clip.name.Substring(clip.name.LastIndexOf('|') + 1) == "Idle").SampleAnimation(model, 0f);

            var body = keeper.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.1f, 0f);
            body.radius = 0.5f;
            body.height = 2.2f;
            var part = keeper.AddComponent<LanternKeeper>();
            Set(part, ("_animator", animator), ("_clips", clips), ("_body", body), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()), ("_light", Light()),
                ("_chainMaterial", Chain()), ("_echoSkin", EchoSkin()), ("_pieceShapes", pieces.ToArray()), ("_pieceMaterial", materials["LK_crown"]), ("_lampHangs", hangs));
            PrefabUtility.SaveAsPrefabAsset(keeper, PrefabPath);
            Object.DestroyImmediate(keeper);
        }

        /// <summary>The figure of light the double leaves behind, as a prefab of its own: round the hall, and beside the players.</summary>
        static void EchoOfThem()
        {
            var twin = AssetDatabase.LoadAssetAtPath<GameObject>(TwinPath);
            DoubleGhost from = twin.GetComponentsInChildren<DoubleGhost>(true).First(one => one.name == "Echo 0");
            GameObject copy = Object.Instantiate(from.gameObject);
            copy.name = "KeeperEcho";
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.SaveAsPrefabAsset(copy, EchoPath);
            Object.DestroyImmediate(copy);
        }

        static void Keep(Mesh mesh)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(ShapesPath) == null)
            {
                AssetDatabase.CreateAsset(mesh, ShapesPath);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, ShapesPath);
            }
        }

        /// <summary>The part of a skinned shape that hangs on one bone, in that bone's space.</summary>
        static Mesh Piece(SkinnedMeshRenderer skin, string bone)
        {
            Mesh whole = skin.sharedMesh;
            int index = System.Array.FindIndex(skin.bones, one => one.name == bone);
            BoneWeight[] weights = whole.boneWeights;
            Matrix4x4 toBone = whole.bindposes[index];
            Vector3[] places = whole.vertices, normals = whole.normals;
            Vector2[] uv = whole.uv;
            Color[] colors = whole.colors;
            var kept = new Dictionary<int, int>();
            var vertices = new List<Vector3>();
            var ways = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tints = new List<Color>();
            var triangles = new List<int>();
            int[] all = whole.triangles;
            for (int i = 0; i < all.Length; i += 3)
            {
                if (weights[all[i]].boneIndex0 != index)
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    int from = all[i + k];
                    if (!kept.TryGetValue(from, out int to))
                    {
                        to = vertices.Count;
                        kept.Add(from, to);
                        vertices.Add(toBone.MultiplyPoint3x4(places[from]));
                        ways.Add(toBone.MultiplyVector(normals[from]).normalized);
                        uvs.Add(uv.Length > 0 ? uv[from] : Vector2.zero);
                        if (colors.Length > 0)
                        {
                            tints.Add(colors[from]);
                        }
                    }

                    triangles.Add(to);
                }
            }

            var piece = new Mesh { name = bone };
            piece.SetVertices(vertices);
            piece.SetNormals(ways);
            piece.SetUVs(0, uvs);
            if (tints.Count > 0)
            {
                piece.SetColors(tints);
            }

            piece.SetTriangles(triangles, 0);
            piece.RecalculateBounds();
            return piece;
        }

        /// <summary>A skinned shape as it hangs now, from its highest point down.</summary>
        static Mesh Hanging(SkinnedMeshRenderer skin, Transform holder, out Vector3 top)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            Matrix4x4 toHolder = holder.worldToLocalMatrix * Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, skin.transform.lossyScale);
            Vector3[] vertices = baked.vertices.Select(toHolder.MultiplyPoint3x4).ToArray();
            Vector3[] normals = baked.normals.Select(way => toHolder.MultiplyVector(way).normalized).ToArray();
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 vertex in vertices)
            {
                bounds.Encapsulate(vertex);
            }

            Vector3 from = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            top = from;
            var mesh = new Mesh { name = "Small Lamp" };
            mesh.SetVertices(vertices.Select(vertex => vertex - from).ToArray());
            mesh.SetNormals(normals);
            mesh.SetUVs(0, baked.uv);
            if (baked.colors.Length > 0)
            {
                mesh.SetColors(baked.colors);
            }

            mesh.subMeshCount = baked.subMeshCount;
            for (int i = 0; i < baked.subMeshCount; i++)
            {
                mesh.SetTriangles(baked.GetTriangles(i), i);
            }

            mesh.RecalculateBounds();
            Object.DestroyImmediate(baked);
            return mesh;
        }

        static void BuildLamp(Mesh shape, Material[] materials)
        {
            var lamp = new GameObject("KeeperLamp");
            GameObject body = Child("Shape", lamp.transform, Vector3.zero);
            body.AddComponent<MeshFilter>().sharedMesh = shape;
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            Set(lamp.AddComponent<KeeperLampLight>(), ("_shape", renderer), ("_light", Light()), ("_glowing", System.Array.FindIndex(materials, one => one.name.StartsWith("LK_small_light"))),
                ("_below", -shape.bounds.center.y));
            PrefabUtility.SaveAsPrefabAsset(lamp, LampPath);
            Object.DestroyImmediate(lamp);
        }

        // ---- In a scene -----------------------------------------------------------------------------------------------------

        /// <summary>
        /// The whole fight on a flat round floor, under <paramref name="parent"/>. It begins when somebody comes in, and tells the stage by its
        /// events Started, Lost and Beaten. After <see cref="Build"/>.
        /// </summary>
        /// <param name="centre">The middle of the floor, on it (world).</param>
        /// <param name="posts">The small lamps hang on posts of their own just outside the floor. Off: from hooks the stage has there.</param>
        /// <param name="ruins">What one sees round the hall and what has no colliders in the game: he crawls out between it.</param>
        public static KeeperFight Place(Transform parent, Vector3 centre, float radius, Vector3[] hooks = null, int last = LastLamp, Transform ruins = null)
        {
            int count = hooks?.Length ?? Lamps;
            GameObject root = Child("Lantern Keeper", parent, centre);
            root.transform.rotation = Quaternion.identity;
            var keeper = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), root.transform);
            GameObject ring = Child("Small Lamps", root.transform, centre);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LampPath);
            Material wood = Plain("LK_post", new Color(0.3f, 0.21f, 0.34f));
            var lamps = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                Vector3 way = hooks != null ? Vector3.ProjectOnPlane(hooks[i] - centre, Vector3.up) : Quaternion.Euler(0f, i * 360f / Lamps, 0f) * Vector3.forward;
                Quaternion turn = Quaternion.LookRotation(way);
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ring.transform);
                lamp.name = "Lamp " + (i + 1);
                lamp.transform.SetPositionAndRotation(hooks != null ? hooks[i] : centre + turn * new Vector3(0f, LampHeight, radius + LampOut), turn);
                lamps.Add(lamp.GetComponent<KeeperLampLight>());
                if (hooks == null)
                {
                    Post(ring.transform, centre + turn * new Vector3(0f, 0f, radius + 0.72f), turn, wood);
                }
            }

            GameObject lost = Child("Lost One", root.transform, centre);
            var fight = root.AddComponent<KeeperFight>();
            (Enemy raker, _, _, Enemy spitter, Enemy lunger) = PansFoeBuilder.Load();
            Set(fight, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<LanternKeeperConfig>(ConfigPath)), ("_joinManager", Object.FindAnyObjectByType<PlayerJoinManager>()), ("_keeper", keeper.GetComponent<LanternKeeper>()),
                ("_radius", radius), ("_lamps", lamps.ToArray()), ("_lastLamp", last), ("_lampPrefab", prefab.GetComponent<KeeperLampLight>()), ("_lostOne", lost), ("_light", Light()), ("_chainMaterial", Chain()),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()), ("_shadeMaterial", GreenwoodFoeBuilder.Shade()), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_bar", BuildBar(root.transform)),
                ("_fighters", new Object[] { lunger, raker }), ("_shooter", spitter), ("_dress", root.AddComponent<EchoDress>()), ("_echoOfThem", AssetDatabase.LoadAssetAtPath<GameObject>(EchoPath).GetComponent<DoubleGhost>()),
                ("_pasts", ((KeeperPastKind[])System.Enum.GetValues(typeof(KeeperPastKind))).Select(kind => AssetDatabase.LoadAssetAtPath<KeeperPastBody>(PastPath(kind))).Where(one => one != null).Cast<Object>().ToArray()));
            Survey(fight, ruins);
            return fight;
        }

        /// <summary>The ways out for the man who crawls, and from where one sees him there. For as long as that takes the ruins have colliders.</summary>
        static void Survey(KeeperFight fight, Transform ruins)
        {
            var made = new List<Collider>();
            string[] soft = { "Plants", "Flame", "Crown", "Keel" };
            foreach (MeshFilter one in ruins != null ? ruins.GetComponentsInChildren<MeshFilter>() : new MeshFilter[0])
            {
                if (one.GetComponent<Collider>() == null && one.TryGetComponent(out MeshRenderer shown) && shown.enabled && !soft.Any(word => one.name.Contains(word) || one.transform.parent.name.Contains(word)))
                {
                    var body = one.gameObject.AddComponent<MeshCollider>();
                    body.sharedMesh = one.sharedMesh;
                    made.Add(body);
                }
            }

            Physics.SyncTransforms();
            fight.Survey();
            foreach (Collider one in made)
            {
                Object.DestroyImmediate(one);
            }

            EditorUtility.SetDirty(fight);
            var ways = new SerializedObject(fight).FindProperty("_ways");
            Debug.Log($"[Echo] Lantern Keeper: {ways.arraySize} ways out, {string.Join(" ", Enumerable.Range(0, ways.arraySize).Select(i => ways.GetArrayElementAtIndex(i).FindPropertyRelative("Heading").floatValue))} degrees; {made.Count} ruins looked at");
        }

        /// <summary>
        /// The crown on its stand in the comic's gold (Echo/KeeperGold): light outside, dark inside, bright edges, a violet stone in every point.
        /// </summary>
        internal static void Gild(GameObject crown)
        {
            MeshRenderer[] parts = crown.GetComponentsInChildren<MeshRenderer>();
            Material gold = MillToSaltcoastBuilder.ModelMaterial("LK_gold", "Echo/KeeperGold", $"{Folder}/Materials");

            // The shader draws in the crown's own space (up is up, its middle is 0), whatever way the mesh lies in its file.
            Matrix4x4 own = crown.transform.worldToLocalMatrix * parts[0].transform.localToWorldMatrix;
            gold.SetVector("_Right", own.GetRow(0));
            gold.SetVector("_Up", own.GetRow(1));
            gold.SetVector("_Ahead", own.GetRow(2));

            // Nine points stand evenly round it. How they are turned one sees by their tips.
            Vector2 sum = Vector2.zero;
            foreach (Vector3 corner in parts[0].GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector3 at = own.MultiplyPoint3x4(corner);
                if (at.y > 0.95f)
                {
                    float turn = Mathf.Atan2(at.z, at.x) * 9f;
                    sum += new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                }
            }

            gold.SetFloat("_Turn", Mathf.Atan2(sum.y, sum.x) / 9f);
            foreach (MeshRenderer part in parts)
            {
                part.sharedMaterials = Enumerable.Repeat(gold, part.sharedMaterials.Length).ToArray();
            }
        }

        /// <summary>One long pull of the brush (<see cref="KeeperBar"/> draws it). On a canvas of its own, so that it needs nothing from the stage.</summary>
        static KeeperBar BuildBar(Transform root)
        {
            var canvas = new GameObject("Keeper Bar", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(root, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform place = Box("Place", canvas.transform, Color.clear, 0f).rectTransform;
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(0.5f, 0f);
            place.anchoredPosition = new Vector2(0f, 70f);
            place.sizeDelta = new Vector2(1000f, 40f);
            RectTransform row = Box("Row", place, Color.clear, 0f).rectTransform;
            var bar = canvas.gameObject.AddComponent<KeeperBar>();
            Set(bar, ("_row", row));
            canvas.gameObject.SetActive(false);
            return bar;
        }

        static Image Box(string name, Transform parent, Color color, float inset)
        {
            Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.one * inset;
            image.rectTransform.offsetMax = Vector2.one * -inset;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A thin post with an arm over the rim, and a hook on it.</summary>
        static void Post(Transform parent, Vector3 foot, Quaternion turn, Material wood)
        {
            GameObject post = Child("Post", parent, foot);
            post.transform.rotation = turn;
            Rod(post.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.09f, 1.2f, 0.09f), Quaternion.identity, wood);
            Rod(post.transform, new Vector3(0f, 2.37f, -0.24f), new Vector3(0.06f, 0.32f, 0.06f), Quaternion.Euler(82f, 0f, 0f), wood);
            Rod(post.transform, new Vector3(0f, 2.24f, -0.52f), new Vector3(0.025f, 0.15f, 0.025f), Quaternion.identity, wood);
            Rod(post.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.05f, 0.3f), Quaternion.identity, wood);
        }

        static void Rod(Transform parent, Vector3 at, Vector3 size, Quaternion turn, Material material)
        {
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(rod.GetComponent<Collider>());
            rod.transform.SetParent(parent, false);
            rod.transform.localPosition = at;
            rod.transform.localRotation = turn;
            rod.transform.localScale = size;
            rod.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // ---- A hall to try it in --------------------------------------------------------------------------------------------

        [MenuItem("Echo/Build Keeper Hall")]
        public static void BuildHall()
        {
            // Where it lies in the Old Capital, so that nothing works only at the origin.
            const float radius = 18f;
            var centre = new Vector3(0f, 1f, 198f);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            Vector3 spawn = centre + new Vector3(0f, 0.1f, -radius - 4f);
            ArenaSceneBuilder.CreatePartyCameraAndHud(assets, spawn);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(), ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), spawn);
            Build();
            Transform hall = new GameObject("Hall").transform;
            Material stone = Plain("LK_hall_floor", new Color(0.8f, 0.75f, 0.8f)), dark = Plain("LK_hall_wall", new Color(0.62f, 0.56f, 0.7f));
            Slab(hall, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3((radius + 0.9f) * 2f, 0.25f, (radius + 0.9f) * 2f), stone);
            Slab(hall, "Edge", new Vector3(0f, -0.9f, 0f), new Vector3((radius + 1.6f) * 2f, 0.6f, (radius + 1.6f) * 2f), dark);
            ArenaSceneBuilder.CreateBlock("Way In", hall, new Vector3(0f, -0.25f, -radius - 4.6f), new Vector3(6f, 0.5f, 9f), stone);

            // A low wall round the south, open where they come in; broken pillars in the north. Nobody walks off.
            for (int i = 0; i < 48; i++)
            {
                float angle = i * 7.5f;
                Quaternion turn = Quaternion.Euler(0f, angle, 0f);
                bool south = angle > 90f && angle < 270f, way = Mathf.Abs(angle - 180f) < 9f;
                if (south && !way)
                {
                    ArenaSceneBuilder.CreateBlock("Low Wall", hall, turn * new Vector3(0f, 0.35f, radius + 1.1f), new Vector3(2.55f, 0.7f, 0.4f), dark).transform.rotation = turn;
                }

                if (!way)
                {
                    var barrier = new GameObject("Edge").AddComponent<BoxCollider>();
                    barrier.transform.SetParent(hall, false);
                    barrier.transform.SetPositionAndRotation(turn * new Vector3(0f, 2f, radius + 1.2f), turn);
                    barrier.size = new Vector3(2.7f, 4f, 0.5f);
                }
            }

            foreach ((float angle, float height) in new[] { (-60f, 3.4f), (-22f, 5.2f), (24f, 4.1f), (62f, 2.6f) })
            {
                Slab(hall, "Pillar", Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, height * 0.5f, radius + 2.6f), new Vector3(1.7f, height * 0.5f, 1.7f), dark);
            }

            // The Old Capital's evening, near enough to judge him in.
            AtmosphereBuilder.ApplyValley();
            var haze = new Color(0.63f, 0.53f, 0.8f);
            RenderSettings.fogColor = haze;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.46f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.37f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.33f, 0.27f, 0.46f);
            GameObject.FindWithTag("MainCamera").GetComponent<Camera>().backgroundColor = haze;
            Light sun = AtmosphereBuilder.Sun();
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.26f;
            sun.transform.rotation = Quaternion.Euler(40f, 38f, 0f);
            hall.position = centre;
            Place(hall, centre, radius);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        static void Slab(Transform parent, string name, Vector3 at, Vector3 size, Material material)
        {
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            slab.name = name;
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            slab.transform.SetParent(parent, false);
            slab.transform.localPosition = at;
            slab.transform.localScale = size;
            slab.GetComponent<MeshRenderer>().sharedMaterial = material;
            slab.AddComponent<MeshCollider>();
        }
    }
}
