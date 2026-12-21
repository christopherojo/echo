using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Renders the enemy prefabs to PNGs in Logs/EnemyPreview so their models, tells and reactions can be checked
    /// without opening the Editor: a line-up next to the player from the game camera, and each tell and reaction.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.EnemyPreview.Render
    /// </summary>
    public static class EnemyPreview
    {
        const string OutputFolder = "Logs/EnemyPreview";
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(OutputFolder);
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = Vector3.one * 4f;
            ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Materials/Ground.mat");

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.86f, 0.84f);
            camera.fieldOfView = 30f;
            camera.targetTexture = new RenderTexture(1280, 720, 24);

            GameObject player = Spawn(ArenaSceneBuilder.PlayerPrefabPath, new Vector3(-3f, 0f, 0f), 180f);
            GameObject lunger = Spawn(ArenaSceneBuilder.LungerPrefabPath, new Vector3(-1.4f, 0f, 0f), 180f);
            GameObject spitter = Spawn(ArenaSceneBuilder.SpitterPrefabPath, new Vector3(0.3f, 0f, 0f), 180f);
            GameObject bulwark = Spawn(ArenaSceneBuilder.BossPrefabPath, new Vector3(2.6f, 0f, 0f), 180f);
            var everyone = new[] { player, lunger, spitter, bulwark };
            foreach (GameObject go in everyone)
            {
                Pose(go, "Idle", 0.5f);
            }

            foreach (GameObject go in everyone)
            {
                foreach (SkinnedMeshRenderer skinned in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var baked = new Mesh();
                    skinned.BakeMesh(baked, true);
                    Debug.Log($"[Echo] {go.name}/{skinned.name}: lossy scale {skinned.transform.lossyScale}, baked size {baked.bounds.size}, root bone {skinned.rootBone?.name} scale {skinned.rootBone?.lossyScale}");
                }
            }

            Shoot(camera, everyone, "lineup_game_camera", new Vector3(0f, 1f, 0f), 50f, 0f, 11f);
            Shoot(camera, everyone, "lineup_front", new Vector3(0f, 1.1f, 0f), 8f, 0f, 9f);

            // One enemy at a time from the side, each tell at the end of its wind-up and each reaction at its peak.
            foreach (GameObject go in everyone)
            {
                go.SetActive(false);
            }

            Single(camera, lunger, "lunger", new (string, float, string)[]
            {
                ("Windup", 0.6f, "Strike"), ("Strike", 0.2f, null), ("Recover", 0.3f, null),
                ("Cut_Windup", 0.75f, "Cut"), ("Cut", 0.1f, null), ("Cut_Recover", 0.25f, null), ("Stagger", 0.07f, null),
                ("Stagger_Heavy", 0.07f, null), ("Parried", 0.12f, null),
            }, 4.4f);
            Single(camera, spitter, "spitter", new (string, float, string)[]
            {
                ("Aim", 0.7f, null), ("Fire", 0.07f, null), ("Stagger", 0.07f, null), ("Death", 0.9f, null),
            }, 5f);
            Single(camera, bulwark, "bulwark", new (string, float, string)[]
            {
                ("Sweep_Windup", 0.9f, "Sweep"), ("Slam_Windup", 0.5f, null), ("Slam_Air", 0.55f, null),
                ("Slam_Land", 0.15f, null), ("Charge_Windup", 0.4f, null), ("Stunned", 0.8f, null),
            }, 6.5f);
            Debug.Log($"[Echo] Enemy previews written to {OutputFolder}");
        }

        static GameObject Spawn(string path, Vector3 position, float yaw)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // Telegraph markers and the aim line only show in play; hide them here.
            foreach (string marker in new[] { "Slam Marker", "Charge Marker", "Aim Line" })
            {
                Transform found = go.transform.Find(marker);
                if (found != null)
                {
                    found.gameObject.SetActive(false);
                }
            }

            return go;
        }

        static Animator Body(GameObject go)
        {
            foreach (Animator animator in go.GetComponentsInChildren<Animator>(true))
            {
                if (animator.name != "Afterimage")
                {
                    return animator;
                }
            }

            return null;
        }

        static void Pose(GameObject go, string clipName, float time, Animator animator = null)
        {
            animator = animator != null ? animator : Body(go);
            if (animator == null)
            {
                return;
            }

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == clipName || (clipName == "Idle" && clip.name == "Guard_Idle"))
                {
                    clip.SampleAnimation(animator.gameObject, Mathf.Min(time, clip.length));
                    return;
                }
            }
        }

        static void Single(Camera camera, GameObject go, string name, (string clip, float time, string ghost)[] shots, float distance)
        {
            go.SetActive(true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Transform ghost = go.transform.Find("Afterimage");
            float height = go.GetComponent<CharacterController>().height;
            foreach ((string clip, float time, string ghostClip) in shots)
            {
                Pose(go, clip, time);
                bool showGhost = ghost != null && ghostClip != null;
                if (ghost != null)
                {
                    ghost.gameObject.SetActive(showGhost);
                }

                if (showGhost)
                {
                    Animator ghostAnimator = ghost.GetComponent<Animator>();
                    Pose(go, ghostClip, 10f, ghostAnimator);
                    ghost.localPosition = ghostClip == "Strike" ? new Vector3(0f, 0f, 1.4f) : ghostClip == "Cut" ? new Vector3(0f, 0f, 0.3f) : Vector3.zero;
                    var block = new MaterialPropertyBlock();
                    block.SetFloat(AlphaId, 0.45f);
                    foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
                    {
                        r.SetPropertyBlock(block);
                    }
                }

                Shoot(camera, new[] { go }, $"{name}_{clip}", new Vector3(0.6f, height * 0.5f, 0f), 15f, -30f, distance);
            }

            if (ghost != null)
            {
                ghost.gameObject.SetActive(false);
            }

            go.SetActive(false);
        }

        static void Shoot(Camera camera, GameObject[] subjects, string name, Vector3 focus, float pitch, float yaw, float distance)
        {
            camera.transform.position = focus + Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -distance);
            camera.transform.LookAt(focus);

            // Batch mode skins meshes once per editor frame: bake each pose into stand-ins.
            var standIns = new List<GameObject>();
            var hidden = new List<SkinnedMeshRenderer>();
            foreach (GameObject go in subjects)
            {
                foreach (SkinnedMeshRenderer skinned in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var baked = new Mesh();
                    skinned.BakeMesh(baked, true);
                    var standIn = new GameObject("Baked");
                    standIn.transform.SetPositionAndRotation(skinned.transform.position, skinned.transform.rotation);
                    // The baked mesh is in the renderer's unscaled space.
                    standIn.transform.localScale = skinned.transform.lossyScale;
                    standIn.AddComponent<MeshFilter>().sharedMesh = baked;
                    var meshRenderer = standIn.AddComponent<MeshRenderer>();
                    meshRenderer.sharedMaterials = skinned.sharedMaterials;
                    var block = new MaterialPropertyBlock();
                    skinned.GetPropertyBlock(block);
                    meshRenderer.SetPropertyBlock(block);
                    skinned.enabled = false;
                    hidden.Add(skinned);
                    standIns.Add(standIn);
                }
            }

            camera.Render();
            foreach (GameObject standIn in standIns)
            {
                Object.DestroyImmediate(standIn);
            }

            foreach (SkinnedMeshRenderer skinned in hidden)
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
