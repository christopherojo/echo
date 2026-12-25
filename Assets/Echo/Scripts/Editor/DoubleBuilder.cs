using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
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
    /// The players' own double. Its body is the guard's own model, cut into the pieces that break out of it, with the parts of
    /// Art/Blender/Claude/LanternKeeper/Double on the same bones and the poses of Art/Blender/Claude/DoubleMoves. <see cref="Build"/>
    /// makes one prefab that holds the whole fight, <see cref="Place"/> puts it into the open scene.
    /// </summary>
    public static class DoubleBuilder
    {
        const string Parts = "Art/Blender/Claude/LanternKeeper/Double", Moves = "Art/Blender/Claude/DoubleMoves";
        const string Lantern = "Art/Blender/Awakening/Expansion/FBX/AX_Lantern.fbx";
        const string Folder = "Assets/Echo/Art/Characters/Double", Materials = Folder + "/Materials";
        const string MovesPath = Folder + "/DoubleMoves_Animations.fbx", KingPath = Folder + "/DoubleKing_Animations.fbx";
        const string PiecesPath = Folder + "/DoublePieces.asset";
        const string PrefabFolder = "Assets/Echo/Prefabs/Bosses", PrefabPath = PrefabFolder + "/Double.prefab";
        const string ConfigPath = "Assets/Echo/Config/Double.asset", ViewPath = "Assets/Echo/Config/DoubleHallView.asset";
        public const string HallPath = "Assets/Echo/Scenes/DoubleHall.unity";

        /// <summary>A little larger than you.</summary>
        const float Size = 1.1f;

        /// <summary>So many figures of light: see DoubleFight._ghosts.</summary>
        const int Ghosts = 9;
        const int BladeParts = 9;

        [MenuItem("Echo/Build Double")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(PrefabFolder);
            ArenaSceneBuilder.EnsureFolder(Materials);
            var config = ArenaSceneBuilder.LoadOrCreateAsset<DoubleConfig>(ConfigPath);
            CharacterBuilder.CopyModel(Parts, Folder, "EchoDouble");
            CharacterBuilder.CopyModel(Moves, Folder, "DoubleMoves");
            CharacterBuilder.CopyModel(Moves, Folder, "DoubleKing");
            CharacterBuilder.CopyModel(Moves, Folder, "DoubleProps");
            File.Copy(Lantern, Folder + "/DoubleLantern.fbx", true);
            AssetDatabase.ImportAsset(Folder + "/DoubleLantern.fbx", ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(MovesPath, loop: false);
            TutorialStretchBuilder.ImportClips(KingPath, loop: false);

            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/EchoDouble.materials.json", Materials);
            foreach (KeyValuePair<string, Material> pair in CharacterBuilder.BuildMaterials($"{Folder}/DoubleProps.materials.json", Materials))
            {
                materials[pair.Key] = pair.Value;
            }

            foreach (string shape in new[] { "EchoDouble", "DoubleKing", "DoubleProps", "DoubleLantern" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{shape}.fbx");
                importer.animationType = shape == "EchoDouble" || shape == "DoubleKing" ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.preserveHierarchy = true;
                HighmarchFoeBuilder.ImportShape(importer, materials);
            }

            // The guard's own two materials, as the double wears them.
            materials["EG_painted"] = Painted();
            materials["EG_echo"] = materials["DB_cracks"];
            Material mask = MillToSaltcoastBuilder.ModelMaterial("DB_mask", "Echo/Toon", Materials);
            mask.CopyPropertiesFromMaterial(materials["EG_painted"]);
            mask.SetColor("_Albedo", new Color(0.98f, 0.95f, 1f));
            mask.SetFloat("_ShadowTint", 0.78f);
            materials["DB_mask"] = mask;
            AnimationClip[] clips = TutorialStretchBuilder.LoadClips(CharacterBuilder.AnimationsPath).Concat(TutorialStretchBuilder.LoadClips(MovesPath)).ToArray();
            Material debris = ArenaSceneBuilder.DebrisMaterial(), glint = ArenaSceneBuilder.ParryGlintMaterial();
            Material ghost = Memory("DB_ghost", new Color(0.4f, 0.26f, 0.7f), new Color(0.9f, 0.82f, 1f), new Color(0.75f, 0.6f, 1f), 0.4f);
            Material trail = MillToSaltcoastBuilder.ModelMaterial("DB_trail", "Echo/Trail", Materials);

            var root = new GameObject("Double");
            DoubleBody body = BuildBody(root.transform, materials, clips, trail, debris, glint);
            DoubleGhost[] ghosts = Enumerable.Range(0, Ghosts).Select(i => BuildGhost($"Echo {i}", root.transform, clips, ghost, trail)).ToArray();
            DoubleStory story = BuildStory(root.transform, clips, ghost, trail, debris, glint);
            Set(root.AddComponent<DoubleFight>(), ("_config", config), ("_body", body), ("_ghosts", ghosts), ("_story", story), ("_bar", BuildBar(root.transform)), ("_debrisMaterial", debris), ("_glintMaterial", glint));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The whole fight in the open scene, which has its players' join manager already.</summary>
        /// <param name="centre">The middle of a flat round floor, at its height.</param>
        /// <param name="radius">How far that floor reaches (m).</param>
        public static DoubleFight Place(Transform parent, Vector3 centre, float radius)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                Build();
            }

            var fight = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
            fight.transform.SetPositionAndRotation(centre, Quaternion.identity);
            var component = fight.GetComponent<DoubleFight>();
            Set(component, ("_joinManager", Object.FindAnyObjectByType<PlayerJoinManager>()), ("_radius", radius));
            return component;
        }

        // ---- Materials ------------------------------------------------------------------------------------------------------

        /// <summary>The guard's own colours, gone cold, with a dark violet nothing where it is open.</summary>
        static Material Painted()
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial("DB_painted", "Echo/Toon", Materials);
            material.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(CharacterBuilder.MaterialsFolder + "/EG_painted.mat"));
            ColorUtility.TryParseHtmlString("#a596b8", out Color cold);
            material.SetColor("_Albedo", cold);
            material.SetColor("_OutlineColor", new Color(0.1f, 0.04f, 0.18f));
            material.SetFloat("_OutlineWidth", 0.008f);
            material.SetColor("_RimColor", new Color(0.72f, 0.5f, 1f));
            material.SetFloat("_RimStrength", 0.4f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Memory(string name, Color deep, Color bright, Color rim, float alpha)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Memory", Materials);
            material.SetColor("_Deep", deep);
            material.SetColor("_Bright", bright);
            material.SetColor("_Rim", rim);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_RimStrength", 1.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- The guard's body -----------------------------------------------------------------------------------------------

        /// <summary>The guard's model under a holder, as it was drawn: it looks along -z.</summary>
        static Transform[] Guard(Transform holder, out Animator animator, out SkinnedMeshRenderer skin, out MeshRenderer sword)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterBuilder.ModelPath), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            animator = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            skin = model.GetComponentsInChildren<SkinnedMeshRenderer>().First();
            sword = model.GetComponentsInChildren<MeshRenderer>().First();
            return model.GetComponentsInChildren<Transform>();
        }

        static Transform Bone(Transform[] bones, string name) => bones.First(one => one.name == name);

        /// <summary>The two ends of the blade in the sword's own space, and which way it is broad and thin (half its size).</summary>
        static (Vector3 grip, Vector3 tip, Vector3 broad, Vector3 thin) Blade(MeshRenderer sword)
        {
            Bounds bounds = sword.GetComponent<MeshFilter>().sharedMesh.bounds;
            int[] axes = Enumerable.Range(0, 3).OrderByDescending(i => bounds.size[i]).ToArray();
            Vector3 Half(int axis)
            {
                Vector3 half = Vector3.zero;
                half[axis] = bounds.size[axis] * 0.5f;
                return half;
            }

            // The grip is at the end by the hand, which is the sword's parent.
            Vector3 along = Half(axes[0]), hand = sword.transform.InverseTransformPoint(sword.transform.parent.position);
            along = Vector3.Dot(hand - bounds.center, along) > 0f ? -along : along;
            return (bounds.center - along * 0.28f, bounds.center + along, Half(axes[1]), Half(axes[2]));
        }

        static DoubleTrail Trail(Transform parent, Material material)
        {
            var trail = Child("Trail", parent, parent.position).AddComponent<DoubleTrail>();
            Set(trail, ("_material", material));
            return trail;
        }

        static DoubleFigure Figure(GameObject holder, Animator animator, AnimationClip[] clips, Transform sword, Vector3 grip, Vector3 tip, DoubleTrail trail)
        {
            var figure = holder.AddComponent<DoubleFigure>();
            Set(figure, ("_animator", animator), ("_clips", clips), ("_sword", sword), ("_grip", grip), ("_tip", tip));
            if (trail != null)
            {
                Set(figure, ("_trail", trail));
            }

            return figure;
        }

        /// <summary>Turns a finished model round, so that it looks along the z of what holds it.</summary>
        static void Face(Transform model)
        {
            model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;
            model.localScale *= Size;
        }

        static DoubleBody BuildBody(Transform root, Dictionary<string, Material> materials, AnimationClip[] clips, Material trail, Material debris, Material glint)
        {
            GameObject holder = Child("Body", root, Vector3.zero);
            Transform[] bones = Guard(holder.transform, out Animator animator, out SkinnedMeshRenderer skin, out MeshRenderer sword);
            Dictionary<string, SkinnedMeshRenderer> pieces = Split(skin, materials, save: true);

            // Its mask stays pale: that is the face you know it by.
            foreach (SkinnedMeshRenderer one in new[] { pieces["MaskLeft"], pieces["MaskRight"] })
            {
                one.sharedMaterials = one.sharedMaterials.Select(material => material == materials["EG_painted"] ? materials["DB_mask"] : material).ToArray();
            }

            // What the double has more than the guard, on the guard's bones.
            var parts = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/EchoDouble.fbx"));
            PrefabUtility.UnpackPrefabInstance(parts, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var more = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer part in parts.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                part.bones = part.bones.Select(one => Bone(bones, one.name)).ToArray();
                part.rootBone = Bone(bones, "pelvis");
                part.transform.SetParent(animator.transform, true);
                part.updateWhenOffscreen = true;
                part.shadowCastingMode = part.name == "DB_Hollow" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                more[part.name] = part;
            }

            Object.DestroyImmediate(parts);

            // The first guards' crest, on its brow.
            Bounds mask = Drawn(pieces["MaskRight"]);
            mask.Encapsulate(Drawn(pieces["MaskLeft"]));
            GameObject crest = Prop("Crest", Bone(bones, "Head"), materials["DP_painted"]);
            crest.transform.SetPositionAndRotation(new Vector3(0f, mask.max.y - 0.035f, mask.min.z - 0.012f), Quaternion.LookRotation(Vector3.back));
            crest.transform.localScale *= 1.15f;

            SkinnedMeshRenderer light = more["DB_Light"];
            int heartSlot = Array.FindIndex(light.sharedMaterials, one => one.name == "DB_heart");
            Transform breast = Child("Breast", Bone(bones, "spine_03"), light.transform.TransformPoint(Middle(light.sharedMesh, heartSlot))).transform;

            (Vector3 grip, Vector3 tip, Vector3 broad, Vector3 thin) = Blade(sword);
            sword.sharedMaterials = sword.sharedMaterials.Select(one => materials[one.name]).ToArray();
            Renderer[] blade = Cracks(sword.transform, grip, tip, broad, thin, materials["DB_cracks"]);
            Transform ring = Ring(root, materials["DB_cracks"], out Renderer[] arcs);
            Face(animator.transform);

            var collider = holder.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.radius = 0.5f;
            collider.height = 2f;
            collider.center = new Vector3(0f, 1f, 0f);

            DoubleFigure figure = Figure(holder, animator, clips, sword.transform, grip, tip, Trail(root, trail));
            var brow = crest.GetComponent<Renderer>();
            Renderer[] Some(params string[] names) => names.Where(pieces.ContainsKey).Select(name => (Renderer)pieces[name]).ToArray();
            Renderer[] styled = pieces.Values.Where(one => one.sharedMaterials.Contains(materials["DB_cracks"])).Concat(new Renderer[] { sword, light, more["DB_Shards"] }).Concat(arcs).ToArray();
            var body = holder.AddComponent<DoubleBody>();
            Set(body, ("_figure", figure), ("_collider", collider), ("_styled", styled), ("_heart", light), ("_heartSlot", heartSlot), ("_breast", breast), ("_blade", blade), ("_ring", ring),
                ("_small", new[] { brow }.Concat(Some("Sash", "BellyRight", "CapeRight", "HoodBack", "BackRight", "WrapsRight", "HemRight", "KneeLeft", "Scarf")).ToArray()),
                ("_second", Some("CloakLeft", "CapeLeft")), ("_third", Some("ArmLeft", "MaskLeft")), ("_mask", Some("MaskRight", "MaskLeft").Concat(new[] { brow }).ToArray()),
                ("_limbs", Some("Legs", "KneeLeft", "ArmLeft", "ArmRight", "WrapsRight").Concat(more.Values).Concat(blade).Concat(new Renderer[] { sword }).ToArray()),
                ("_debrisMaterial", debris), ("_glintMaterial", glint));
            return body;
        }

        /// <summary>A skinned part moves further than it is drawn at rest.</summary>
        static void Settle(SkinnedMeshRenderer skin) => skin.updateWhenOffscreen = true;

        /// <summary>The bounds of a skinned mesh as it was drawn.</summary>
        static Bounds Drawn(SkinnedMeshRenderer skin)
        {
            Vector3[] all = skin.sharedMesh.vertices;
            var bounds = new Bounds(skin.transform.TransformPoint(all[0]), Vector3.zero);
            foreach (Vector3 one in all)
            {
                bounds.Encapsulate(skin.transform.TransformPoint(one));
            }

            return bounds;
        }

        static Vector3 Middle(Mesh mesh, int slot)
        {
            Vector3[] vertices = mesh.vertices;
            int[] corners = mesh.GetIndices(slot);
            return corners.Aggregate(Vector3.zero, (sum, i) => sum + vertices[i]) / corners.Length;
        }

        // ---- The pieces -----------------------------------------------------------------------------------------------------

        static bool IsLeg(string bone) => bone.StartsWith("thigh") || bone.StartsWith("calf") || bone.StartsWith("foot") || bone.StartsWith("ball");

        /// <summary>Which piece a triangle of the guard's body belongs to. Right, up and ahead are the figure's own (m).</summary>
        static string Piece(string bone, float right, float up, float ahead, bool mask, bool sash)
        {
            if (mask)
            {
                // Broken along a line that isn't straight.
                return right < 0.012f + 0.02f * Mathf.Sin(up * 60f) ? "MaskLeft" : "MaskRight";
            }

            if (sash)
            {
                return up < 0.9f ? "Sash" : "Core";
            }

            if (bone == "Head")
            {
                return ahead < -0.01f && right > 0.015f && up > 1.5f ? "HoodBack" : "Core";
            }

            if (IsLeg(bone))
            {
                return bone.EndsWith("_l") && up > 0.33f && up < 0.56f && ahead > -0.02f ? "KneeLeft" : "Legs";
            }

            if (!bone.StartsWith("spine") && !bone.StartsWith("clavicle") && bone != "pelvis" && bone != "neck_01" && bone != "root")
            {
                // The arms with their hands.
                return bone.EndsWith("_l") ? "ArmLeft" : bone == "lowerarm_r" && right > 0.42f ? "WrapsRight" : "ArmRight";
            }

            if (up > 1.24f && Mathf.Abs(right) < 0.14f)
            {
                return ahead > 0.02f && right < -0.02f ? "Scarf" : "Core";
            }

            if (up > 1.13f && Mathf.Abs(right) > 0.1f)
            {
                return right < 0f ? "CapeLeft" : "CapeRight";
            }

            if (ahead < 0.03f)
            {
                return right < -0.015f ? "CloakLeft" : up < 0.68f ? "HemRight" : up > 0.88f && up < 1.13f && right > 0.03f ? "BackRight" : "Core";
            }

            return right > 0.045f && up > 0.93f && up < 1.13f ? "BellyRight" : "Core";
        }

        /// <summary>Cuts the guard's one skinned mesh into the pieces that can break out of the double.</summary>
        /// <param name="save">Writes the pieces; otherwise the ones already written are used again.</param>
        static Dictionary<string, SkinnedMeshRenderer> Split(SkinnedMeshRenderer skin, Dictionary<string, Material> materials, bool save)
        {
            Mesh mesh = skin.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector3[] drawn = vertices.Select(skin.transform.TransformPoint).ToArray();
            BoneWeight[] weights = mesh.boneWeights;
            string[] names = skin.bones.Select(one => one.name).ToArray();
            int[] island = Islands(mesh, vertices);
            var bounds = new Dictionary<int, Bounds>();
            for (int i = 0; i < drawn.Length; i++)
            {
                Bounds box = bounds.TryGetValue(island[i], out Bounds found) ? found : new Bounds(drawn[i], Vector3.zero);
                box.Encapsulate(drawn[i]);
                bounds[island[i]] = box;
            }

            // The model looks along -z, so its right is -x.
            var groups = new Dictionary<string, List<int>[]>();
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                int[] corners = mesh.GetTriangles(slot);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 at = (drawn[corners[i]] + drawn[corners[i + 1]] + drawn[corners[i + 2]]) / 3f;
                    string bone = names[weights[corners[i]].boneIndex0];
                    Bounds whole = bounds[island[corners[i]]];
                    bool mask = bone == "Head" && whole.max.z < -0.085f && whole.size.y > 0.03f;
                    bool sash = bone == "pelvis" && whole.max.z < -0.05f && whole.max.y < 1.06f && whole.min.y > 0.4f;
                    string piece = Piece(bone, -at.x, at.y, -at.z, mask, sash);
                    if (!groups.TryGetValue(piece, out List<int>[] lists))
                    {
                        groups[piece] = lists = Enumerable.Range(0, mesh.subMeshCount).Select(_ => new List<int>()).ToArray();
                    }

                    lists[slot].AddRange(new[] { corners[i], corners[i + 1], corners[i + 2] });
                }
            }

            if (save)
            {
                // The first mesh of a file takes the file's name, so an empty one goes first.
                AssetDatabase.DeleteAsset(PiecesPath);
                AssetDatabase.CreateAsset(new Mesh { name = "DoublePieces" }, PiecesPath);
            }

            var made = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (KeyValuePair<string, List<int>[]> group in groups.OrderBy(one => one.Key))
            {
                Mesh piece = Part(mesh, group.Key, group.Value, out int[] slots);
                if (!save)
                {
                    Object.DestroyImmediate(piece);
                    piece = AssetDatabase.LoadAllAssetsAtPath(PiecesPath).OfType<Mesh>().First(one => one.name == group.Key);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(piece, PiecesPath);
                }

                var part = new GameObject(group.Key).AddComponent<SkinnedMeshRenderer>();
                part.transform.SetParent(skin.transform.parent, false);
                part.transform.SetLocalPositionAndRotation(skin.transform.localPosition, skin.transform.localRotation);
                part.transform.localScale = skin.transform.localScale;
                part.sharedMesh = piece;
                part.bones = skin.bones;
                part.rootBone = skin.rootBone;
                part.sharedMaterials = slots.Select(slot => materials[skin.sharedMaterials[slot].name]).ToArray();
                Settle(part);
                made[group.Key] = part;
            }

            if (save)
            {
                Debug.Log("[Echo] The double's pieces: " + string.Join(", ", made.Select(one => $"{one.Key} {one.Value.sharedMesh.triangles.Length / 3} {Drawn(one.Value).min:F2}..{Drawn(one.Value).max:F2}")));
            }

            Object.DestroyImmediate(skin.gameObject);
            return made;
        }

        /// <summary>For each vertex the number of the closed shape it belongs to.</summary>
        static int[] Islands(Mesh mesh, Vector3[] vertices)
        {
            int[] up = Enumerable.Range(0, vertices.Length).ToArray();
            int Root(int i)
            {
                while (up[i] != i)
                {
                    i = up[i] = up[up[i]];
                }

                return i;
            }

            var same = new Dictionary<Vector3, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                if (same.TryGetValue(vertices[i], out int first))
                {
                    up[Root(i)] = Root(first);
                }
                else
                {
                    same[vertices[i]] = i;
                }
            }

            int[] corners = mesh.triangles;
            for (int i = 0; i < corners.Length; i += 3)
            {
                up[Root(corners[i + 1])] = Root(corners[i]);
                up[Root(corners[i + 2])] = Root(corners[i]);
            }

            return Enumerable.Range(0, vertices.Length).Select(Root).ToArray();
        }

        /// <summary>A mesh of some of the triangles of another.</summary>
        static Mesh Part(Mesh of, string name, List<int>[] lists, out int[] slots)
        {
            slots = Enumerable.Range(0, lists.Length).Where(slot => lists[slot].Count > 0).ToArray();
            int[] used = lists.SelectMany(list => list).Distinct().OrderBy(i => i).ToArray();
            Dictionary<int, int> place = used.Select((old, now) => (old, now)).ToDictionary(pair => pair.old, pair => pair.now);
            Vector3[] vertices = of.vertices, normals = of.normals;
            Color[] colors = of.colors;
            BoneWeight[] weights = of.boneWeights;
            var mesh = new Mesh { name = name };
            mesh.vertices = used.Select(i => vertices[i]).ToArray();
            mesh.normals = used.Select(i => normals[i]).ToArray();
            mesh.boneWeights = used.Select(i => weights[i]).ToArray();
            mesh.bindposes = of.bindposes;
            if (colors.Length > 0)
            {
                mesh.colors = used.Select(i => colors[i]).ToArray();
            }

            mesh.subMeshCount = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                mesh.SetTriangles(lists[slots[i]].Select(corner => place[corner]).ToArray(), i);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Its light ------------------------------------------------------------------------------------------------------

        /// <summary>Cracks along both faces of the blade, in parts from the grip to the tip, so that a light can run through them.</summary>
        static Renderer[] Cracks(Transform sword, Vector3 grip, Vector3 tip, Vector3 broad, Vector3 thin, Material material)
        {
            var dice = new System.Random(4);
            Vector3 along = tip - grip;
            Vector3[] corners = Enumerable.Range(0, BladeParts * 2 + 1).Select(i =>
            {
                // The last stretch is the point: narrower there.
                bool end = i % 2 == 0;
                float at = (i + (end ? 0f : 0.7f * ((float)dice.NextDouble() - 0.5f))) / (BladeParts * 2);
                float aside = (0.95f * (float)dice.NextDouble() - 0.5f) * (at > 0.85f ? 0.4f : 1f);
                return grip + along * (at * 0.97f) + broad * aside;
            }).ToArray();

            var made = new List<Renderer>();
            for (int part = 0; part < BladeParts; part++)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                foreach (float face in new[] { 1.12f, -1.12f })
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 from = corners[part * 2 + k], to = corners[part * 2 + k + 1];
                        Vector3 side = Vector3.Cross(to - from, thin).normalized * (0.011f + 0.017f * (float)dice.NextDouble());
                        int first = vertices.Count;
                        vertices.AddRange(new[] { from - side, from + side, to + side, to - side }.Select(one => one + thin * face));
                        triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 }.Select(i => first + i));
                    }
                }

                var mesh = new Mesh { name = $"Blade {part}", vertices = vertices.ToArray(), triangles = triangles.ToArray(), colors = vertices.Select(_ => Color.white).ToArray() };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(mesh, PiecesPath);
                var crack = new GameObject($"Crack {part}");
                crack.transform.SetParent(sword, false);
                crack.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = crack.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                made.Add(renderer);
            }

            return made.ToArray();
        }

        /// <summary>The ring you stand in, broken into three.</summary>
        static Transform Ring(Transform root, Material material, out Renderer[] arcs)
        {
            Transform ring = Child("Ring", root, Vector3.zero).transform;
            arcs = new[] { (from: 0f, reach: 92f), (from: 138f, reach: 58f), (from: 240f, reach: 78f) }.Select(arc =>
            {
                LineRenderer line = MillToSaltcoastBuilder.Ring($"Arc {arc.from:F0}", ring, material);
                line.loop = false;
                line.widthMultiplier = 0.055f;
                Vector3[] points = Enumerable.Range(0, 15).Select(i => line.transform.InverseTransformPoint(Quaternion.Euler(0f, arc.from + arc.reach * i / 14f, 0f) * Vector3.forward * 0.66f)).ToArray();
                line.positionCount = points.Length;
                line.SetPositions(points);
                return (Renderer)line;
            }).ToArray();
            return ring;
        }

        static DoubleGhost BuildGhost(string name, Transform root, AnimationClip[] clips, Material ghost, Material trail)
        {
            GameObject holder = Child(name, root, Vector3.zero);
            Guard(holder.transform, out Animator animator, out SkinnedMeshRenderer skin, out MeshRenderer sword);
            Face(animator.transform);
            (Vector3 grip, Vector3 tip, _, _) = Blade(sword);
            Settle(skin);
            Ghostly(skin, ghost);
            Ghostly(sword, ghost);
            DoubleFigure figure = Figure(holder, animator, clips, sword.transform, grip, tip, Trail(holder.transform, trail));
            var made = holder.AddComponent<DoubleGhost>();
            Set(made, ("_figure", figure), ("_renderers", new Object[] { skin, sword }));
            holder.SetActive(false);
            return made;
        }

        static void Ghostly(Renderer one, Material material)
        {
            one.sharedMaterials = one.sharedMaterials.Select(_ => material).ToArray();
            one.shadowCastingMode = ShadowCastingMode.Off;
            one.receiveShadows = false;
        }

        // ---- Before and after -----------------------------------------------------------------------------------------------

        /// <summary>One of the small things, with its mesh straight on it, so that it can break off like a piece.</summary>
        static GameObject Prop(string name, Transform parent, Material material)
        {
            MeshFilter from = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/DoubleProps.fbx").GetComponentsInChildren<MeshFilter>().First(one => one.name == name);
            Matrix4x4 turn = Matrix4x4.TRS(Vector3.zero, from.transform.rotation, from.transform.lossyScale);
            Mesh mesh = Object.Instantiate(from.sharedMesh);
            mesh.name = name;
            mesh.vertices = mesh.vertices.Select(turn.MultiplyPoint3x4).ToArray();
            mesh.normals = mesh.normals.Select(one => turn.MultiplyVector(one).normalized).ToArray();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, PiecesPath);
            GameObject prop = Child(name, parent, parent.position);
            prop.AddComponent<MeshFilter>().sharedMesh = mesh;
            prop.AddComponent<MeshRenderer>().sharedMaterial = material;
            return prop;
        }

        static DoubleStory BuildStory(Transform root, AnimationClip[] clips, Material ghost, Material trail, Material debris, Material glint)
        {
            GameObject story = Child("Story", root, Vector3.zero);
            Material crowned = Memory("DB_crown", new Color(0.7f, 0.42f, 0.2f), new Color(1f, 0.9f, 0.62f), new Color(1f, 0.8f, 0.4f), 0.92f);

            // The king lies across your way, his head to the west, and his crown lies just out of his reach.
            Material fallen = Memory("DB_king", new Color(0.15f, 0.07f, 0.33f), new Color(0.93f, 0.85f, 1f), new Color(0.7f, 0.5f, 1f), 0.86f);
            fallen.SetFloat("_RimStrength", 0.3f);
            GameObject scene = Child("Night", story.transform, Vector3.zero);
            GameObject king = Child("King", scene.transform, new Vector3(0.6f, 0f, 0.1f));
            king.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            king.transform.localScale = Vector3.one * 1.25f;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/DoubleKing.fbx"), king.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Animator kings = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            foreach (SkinnedMeshRenderer one in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Settle(one);
                Ghostly(one, fallen);
            }

            Transform hand = model.GetComponentsInChildren<Transform>().First(one => one.name == "hand_r");
            DoubleFigure reaching = Figure(king, kings, TutorialStretchBuilder.LoadClips(KingPath), hand, Vector3.zero, Vector3.up * 0.1f, null);
            foreach ((string name, Vector3 at, Vector3 turn) in new[] { ("Crown_A", new Vector3(-1.45f, 0.02f, -0.25f), new Vector3(0f, 30f, 12f)), ("Crown_B", new Vector3(-1.75f, 0.03f, 0.4f), new Vector3(-10f, -50f, -14f)) })
            {
                GameObject half = Prop(name, scene.transform, crowned);
                half.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(turn));
                half.transform.localScale = Vector3.one * 1.7f;
                Ghostly(half.GetComponent<Renderer>(), crowned);
            }

            DoubleGhost figure = BuildGhost("Somebody", story.transform, clips, ghost, trail);

            // The hand: the right arm of a guard, and nobody behind it.
            Material dark = Memory("DB_lamp", new Color(0.1f, 0.06f, 0.24f), new Color(0.72f, 0.6f, 0.98f), new Color(0.72f, 0.52f, 1f), 0.94f);
            GameObject lamp = Child("Lantern", story.transform, Vector3.zero);
            GameObject holder = Child("Hand", lamp.transform, Vector3.zero);
            Transform[] bones = Guard(holder.transform, out Animator animator, out SkinnedMeshRenderer skin, out MeshRenderer sword);
            Dictionary<string, SkinnedMeshRenderer> pieces = Split(skin, new Dictionary<string, Material> { ["EG_painted"] = dark, ["EG_echo"] = dark }, save: false);
            foreach (KeyValuePair<string, SkinnedMeshRenderer> piece in pieces.Where(one => one.Key != "ArmRight" && one.Key != "WrapsRight").ToArray())
            {
                Object.DestroyImmediate(piece.Value.gameObject);
            }

            Object.DestroyImmediate(sword.gameObject);
            Face(animator.transform);
            lamp.transform.localScale = Vector3.one * 1.7f;
            Transform fist = Bone(bones, "hand_r");
            DoubleFigure arm = Figure(holder, animator, clips, fist, new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.2f, 0f), null);
            GameObject lantern = Child("Lamp", lamp.transform, Vector3.zero);
            var shape = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/DoubleLantern.fbx"), lantern.transform);
            PrefabUtility.UnpackPrefabInstance(shape, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            GameObject flame = Child("Flame", lantern.transform, new Vector3(0f, 0.3f, 0f));
            Material fire = MillToSaltcoastBuilder.ModelMaterial("DB_flame", "Echo/Glow", Materials);
            fire.SetColor("_BaseColor", new Color(0.8f, 0.62f, 1f));
            fire.SetFloat("_Strength", 3f);
            GameObject core = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Core", flame.transform, fire);
            core.transform.localPosition = Vector3.zero;
            core.transform.localScale = new Vector3(0.24f, 0.3f, 0.24f);
            core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Renderer[] lamps = lamp.GetComponentsInChildren<Renderer>().Where(one => one.gameObject != core).ToArray();
            foreach (Renderer one in lamps)
            {
                Ghostly(one, dark);
            }

            var component = story.AddComponent<DoubleStory>();
            Set(component, ("_night", scene), ("_king", reaching), ("_nightRenderers", scene.GetComponentsInChildren<Renderer>()), ("_figure", figure), ("_lamp", lamp), ("_hand", arm),
                ("_lampRenderers", lamps), ("_lantern", lantern.transform), ("_flame", flame.transform), ("_debrisMaterial", debris), ("_glintMaterial", glint));
            scene.SetActive(false);
            lamp.SetActive(false);
            return component;
        }

        /// <summary>On a canvas of its own, so that it needs nothing from the stage.</summary>
        static DoubleBar BuildBar(Transform root)
        {
            var canvas = new GameObject("Double Bar", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(root, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Image back = Box("Back", canvas.transform, new Color(0.08f, 0.05f, 0.12f, 0.62f), 0f);
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = back.rectTransform.pivot = new Vector2(0.5f, 0f);
            back.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            back.rectTransform.sizeDelta = new Vector2(900f, 22f);
            Image room = Box("Room", back.transform, Color.clear, 3f);
            Image fill = Box("Fill", room.transform, Color.white, 0f);
            var bar = canvas.gameObject.AddComponent<DoubleBar>();
            Set(bar, ("_fill", fill));
            canvas.gameObject.SetActive(false);
            return bar;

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
        }

        // ---- A hall to try it in --------------------------------------------------------------------------------------------

        /// <summary>A round floor and nothing else, seen as in the throne hall. Not in the build: for tests and for looking at it.</summary>
        [MenuItem("Echo/Build Double Hall")]
        public static void BuildHall()
        {
            const float radius = 18f;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();
            var assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, _) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, new Vector3(0f, 0.05f, -radius + 0.9f));
            Material stone = MillToSaltcoastBuilder.ModelMaterial("DB_floor", "Echo/Toon", Materials), wall = MillToSaltcoastBuilder.ModelMaterial("DB_wall", "Echo/Toon", Materials);
            stone.SetColor("_Albedo", new Color(0.34f, 0.29f, 0.45f));
            stone.SetFloat("_ShadowTint", 0.6f);
            wall.SetColor("_Albedo", new Color(0.55f, 0.48f, 0.66f));

            Transform hall = new GameObject("Hall").transform;
            GameObject floor = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Floor", hall, stone);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(radius * 2f, 0.5f, radius * 2f);
            floor.AddComponent<MeshCollider>().sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < 36; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 10f, 0f);
                GameObject block = ArenaSceneBuilder.CreateBlock($"Rim {i}", hall, turn * new Vector3(0f, 0.2f, radius + 0.45f), new Vector3(3.4f, 1.6f, 0.9f), wall);
                block.transform.rotation = turn;
            }

            for (int i = 0; i < 4; i++)
            {
                GameObject pillar = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, $"Pillar {i}", hall, wall);
                pillar.transform.position = Quaternion.Euler(0f, -48f + 32f * i, 0f) * new Vector3(0f, 1.6f + i % 2, radius + 2.2f);
                pillar.transform.localScale = new Vector3(1.6f, 2.4f + i % 2, 1.6f);
            }

            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(ViewPath, made =>
            {
                made.Pitch = 29f;
                made.Distance = 21f;
                made.Below = 0f;
                made.ClearAir = 40f;
                made.Inner = 40f;
                made.Outer = 60f;
                made.Smoothing = 0.6f;
            });
            var view = new GameObject("Hall View").AddComponent<CameraOverlook>();
            view.transform.SetParent(hall, false);
            Set(view, ("_joinManager", joinManager), ("_rig", Object.FindAnyObjectByType<SharedCameraRig>()), ("_config", config));

            Place(null, Vector3.zero, radius);
            EditorSceneManager.SaveScene(scene, HallPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Double hall written to {HallPath}");
        }
    }
}
