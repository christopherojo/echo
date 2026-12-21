using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Renders the player prefab in a few animator states to PNGs in Logs/CharacterPreview, so the imported character
    /// can be checked without opening the Editor.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.CharacterPreview.Render
    /// </summary>
    public static class CharacterPreview
    {
        const string OutputFolder = "Logs/CharacterPreview";

        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(OutputFolder);

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Materials/Ground.mat");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);
            var player = (GameObject)Object.Instantiate(prefab);
            Animator animator = player.GetComponentInChildren<Animator>();

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.86f, 0.84f);
            camera.fieldOfView = 30f;
            var target = new RenderTexture(720, 900, 24);
            camera.targetTexture = target;

            Shot(camera, animator, "front", 0f, a => a.SetFloat("Speed", 0f), 0.6f);
            Shot(camera, animator, "three_quarter", 40f, a => a.SetFloat("Speed", 0f), 0.6f);
            Shot(camera, animator, "jog", 40f, a => a.SetFloat("Speed", 5f), 0.5f);

            // Each swing at its wind-up, mid-cut and follow-through, from the game camera's side of the player.
            // Clip index and three moments (s): end of wind-up, mid-cut, follow-through.
            (int clip, float[] at)[] swings =
            {
                (0, new[] { 0.2f, 0.25f, 0.45f }), (1, new[] { 0.17f, 0.23f, 0.42f }), (2, new[] { 0.15f, 0.37f, 0.6f }),
                (4, new[] { 0.1f, 0.25f, 0.45f }), (3, new[] { 0.12f, 0.3f, 0.6f }), (6, new[] { 0.02f, 0.15f, 0.45f }),
            };
            foreach ((int clip, float[] at) in swings)
            {
                for (int m = 0; m < 3; m++)
                {
                    int index = clip;
                    Shot(camera, animator, $"swing_{Echo.Player.AnimationCues.SwingClips[clip]}_{m}", 200f, a =>
                    {
                        a.SetFloat("Speed", 0f);
                        a.SetBool("Attacking", true);
                        a.SetInteger("AttackClip", index);
                        a.SetTrigger("Attack");
                    }, at[m] + 0.1f, 2.4f);
                }
            }

            Debug.Log($"[Echo] Character previews written to {OutputFolder}");
        }

        /// <summary>
        /// Logs where the sword sits in the model's hierarchy and whether it keeps its offset from the right hand
        /// while the animator plays (it should never drift).
        /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.CharacterPreview.CheckSword
        /// </summary>
        public static void CheckSword()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);
            var player = (GameObject)Object.Instantiate(prefab);
            Animator animator = player.GetComponentInChildren<Animator>();
            Transform hand = FindBone(player.transform, "hand_r");
            Transform sword = null;
            foreach (MeshRenderer r in player.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("Greatsword"))
                {
                    sword = r.transform;
                }
            }

            string path = sword == null ? "none" : sword.name;
            for (Transform t = sword != null ? sword.parent : null; t != null && t != player.transform; t = t.parent)
            {
                path = t.name + "/" + path;
            }

            Debug.Log($"[Echo] Sword path: {path}; avatar hand bone: {(hand != null ? hand.name : "none")}");
            var trail = new SerializedObject(player.GetComponent<Echo.Player.SwordTrail>());
            Vector3 tipWorld = sword.TransformPoint(trail.FindProperty("_tipPoint").vector3Value);
            Vector3 baseWorld = sword.TransformPoint(trail.FindProperty("_basePoint").vector3Value);
            Debug.Log($"[Echo] Trail base {Vector3.Distance(baseWorld, hand.position):F2} m and tip {Vector3.Distance(tipWorld, hand.position):F2} m from the hand; sword scale {sword.lossyScale}");
            if (sword == null || hand == null)
            {
                return;
            }

            Matrix4x4 rest = hand.worldToLocalMatrix * sword.localToWorldMatrix;
            float worst = 0f;
            animator.SetInteger("AttackClip", 0);
            animator.SetTrigger("Attack");
            for (int i = 0; i < 60; i++)
            {
                animator.Update(1f / 30f);
                Matrix4x4 now = hand.worldToLocalMatrix * sword.localToWorldMatrix;
                worst = Mathf.Max(worst, Vector3.Distance(now.GetColumn(3), rest.GetColumn(3)));
            }

            Debug.Log($"[Echo] Sword drift from hand over 2 s of animation: {worst:F4} m; hand moved to {hand.position}");
        }

        /// <summary>
        /// Logs, for each attack, the box (player space: x right, y up, z forward) that the model's sword sweeps
        /// through during the attack's active window, next to the hitbox the config uses.
        /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.CharacterPreview.MeasureSwordPaths
        /// </summary>
        public static void MeasureSwordPaths()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.PlayerPrefabPath);
            var player = (GameObject)Object.Instantiate(prefab);
            Animator animator = player.GetComponentInChildren<Animator>();
            MeshFilter sword = null;
            foreach (MeshFilter f in player.GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.StartsWith("Greatsword"))
                {
                    sword = f;
                }
            }

            Vector3[] vertices = sword.sharedMesh.vertices;
            var config = AssetDatabase.LoadAssetAtPath<Echo.Combat.ComboConfig>(ArenaSceneBuilder.ComboConfigPath);
            (string clip, Echo.Combat.AttackStep step, bool landing)[] attacks =
            {
                ("Slash1", config.Steps[0], false), ("Slash2", config.Steps[1], false), ("Finisher", config.Steps[2], false),
                ("Heavy", config.Heavy, false), ("Dash", config.Dash, false), ("Lunge", config.DashHeavy, false),
                ("Aerial", config.Aerial, false), ("Plunge_Land", config.AerialHeavy, true),
            };
            var log = new System.Text.StringBuilder("[Echo] Sword paths during the active window (player space)\n");
            foreach ((string clip, Echo.Combat.AttackStep step, bool landing) in attacks)
            {
                float total = landing ? step.Active + step.Recovery : step.Total;
                float from = landing ? 0f : step.Startup / total;
                float to = landing ? step.Active / total : step.ActiveEnd / total;
                var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 max = -min;
                var tips = new System.Text.StringBuilder();
                for (int i = 0; i <= 8; i++)
                {
                    animator.Play(clip, 0, Mathf.Lerp(from, to, i / 8f));
                    animator.Update(0f);
                    Vector3 tip = Vector3.zero;
                    float far = -1f;
                    Vector3 hand = FindBone(player.transform, "hand_r").position;
                    foreach (Vector3 v in vertices)
                    {
                        Vector3 world = sword.transform.TransformPoint(v);
                        Vector3 local = player.transform.InverseTransformPoint(world);
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                        float d = (world - hand).sqrMagnitude;
                        if (d > far)
                        {
                            far = d;
                            tip = local;
                        }
                    }

                    Vector3 h = player.transform.InverseTransformPoint(hand);
                    tips.Append($" h({h.x:F2},{h.y:F2},{h.z:F2})t({tip.x:F2},{tip.y:F2},{tip.z:F2})");
                }

                log.Append($"{clip}: swept centre {(min + max) * 0.5f:F2} size {max - min:F2}; config centre {step.HitboxCenter:F2} size {step.HitboxSize:F2}\n   tip:{tips}\n");
            }

            Debug.Log(log.ToString());
        }

        public static void DumpBindings()
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(CharacterBuilder.AnimationsPath))
            {
                if (o is AnimationClip clip && clip.name == "Slash1")
                {
                    var b = AnimationUtility.GetCurveBindings(clip);
                    Debug.Log($"[Echo] Slash1 {b.Length} curves, e.g. {b[0].path} {b[0].propertyName} | {b[b.Length / 2].path}");
                }
            }

            var model = CharacterBuilder.LoadModel();
            Transform hand = FindBone(model.transform, "hand_r");
            string path = hand.name;
            for (Transform t = hand.parent; t != model.transform; t = t.parent)
            {
                path = t.name + "/" + path;
            }

            Debug.Log($"[Echo] model hand path {path}; animator avatar {model.GetComponent<Animator>()?.avatar}");
        }

        static Transform FindBone(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }

        static void Shot(Camera camera, Animator animator, string name, float yaw, System.Action<Animator> setup, float time,
            float height = 0.5f)
        {
            animator.Rebind();
            animator.Update(0f);
            for (int i = 0; i < 6; i++)
            {
                animator.Update(1f / 60f);
            }

            setup(animator);
            for (float t = 0.1f; t < time; t += 1f / 60f)
            {
                animator.Update(1f / 60f);
            }

            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 focus = new Vector3(0f, 0.95f, 0f);
            camera.transform.position = focus + turn * new Vector3(0f, height, 4.6f);
            camera.transform.LookAt(focus);

            // Batch mode skins meshes once per editor frame, not per Animator.Update: bake the pose into stand-ins.
            var standIns = new System.Collections.Generic.List<GameObject>();
            foreach (SkinnedMeshRenderer skinned in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                skinned.BakeMesh(baked, true);
                var standIn = new GameObject("Baked");
                standIn.transform.SetPositionAndRotation(skinned.transform.position, skinned.transform.rotation);
                standIn.AddComponent<MeshFilter>().sharedMesh = baked;
                standIn.AddComponent<MeshRenderer>().sharedMaterials = skinned.sharedMaterials;
                skinned.enabled = false;
                standIns.Add(standIn);
            }

            camera.Render();
            foreach (GameObject standIn in standIns)
            {
                Object.DestroyImmediate(standIn);
            }

            foreach (SkinnedMeshRenderer skinned in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skinned.enabled = true;
            }

            RenderTexture.active = camera.targetTexture;
            var image = new Texture2D(camera.targetTexture.width, camera.targetTexture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OutputFolder, $"{name}.png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
    }
}
