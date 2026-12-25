using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Captures real URP gameplay-camera (FOV 40, target + (0, 11, -18), looking at target) screenshots of
    /// Awakening and WarFront landmarks into <c>docs/playtests/early-terrain/</c> (or <c>before/</c> via
    /// <see cref="CaptureBefore"/>), plus logs renderer prefixes and triangle counts for before/after checks.
    /// </summary>
    public static class TerrainPreviewCapture
    {
        const int Width = 1280;
        const int Height = 720;
        const float GameplayFov = 40f;
        static readonly Vector3 GameplayOffset = new Vector3(0f, 11f, -18f);

        readonly struct Shot
        {
            public readonly string File;
            public readonly Vector3 Target;

            public Shot(string file, Vector3 target)
            {
                File = file;
                Target = target;
            }
        }

        static readonly Shot[] AwakeningShots =
        {
            new Shot("01_awakening_plaza.png", new Vector3(0f, 0f, 2f)),
            new Shot("02_awakening_street_bridge.png", new Vector3(0f, 0f, 95f)),
            new Shot("02b_awakening_duel_street.png", new Vector3(0f, 0f, 38f)),
            new Shot("03_awakening_village_orchard.png", new Vector3(13f, 0f, 146f)),
            new Shot("03b_awakening_orchard.png", new Vector3(13f, 0f, 170f)),
            new Shot("04_awakening_mill_approach.png", new Vector3(13f, 0f, 198f)),
        };

        static readonly Shot[] WarFrontShots =
        {
            new Shot("05_warfront_battlefield.png", new Vector3(13f, 0f, 240f)),
            new Shot("06_warfront_silent_road_overlook.png", new Vector3(10f, 0f, 286f)),
        };

        [MenuItem("Echo/Capture Terrain Previews (After)")]
        public static void Capture() => CaptureTo(OutputFolder(""));

        [MenuItem("Echo/Rebuild Early Scenes + Capture After")]
        public static void RebuildAndCapture()
        {
            AwakeningSceneBuilder.Build();
            WarFrontSceneBuilder.Build();
            CaptureTo(OutputFolder(""));
        }

        [MenuItem("Echo/Capture Terrain Previews (Before)")]
        public static void CaptureBefore() => CaptureTo(OutputFolder("before"));

        static string OutputFolder(string sub)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string folder = string.IsNullOrEmpty(sub)
                ? Path.Combine(root, "docs", "playtests", "early-terrain")
                : Path.Combine(root, "docs", "playtests", "early-terrain", sub);
            Directory.CreateDirectory(folder);
            return folder;
        }

        static void CaptureTo(string folder)
        {
            bool dumpInventory = string.Equals(Path.GetFileName(folder), "before", StringComparison.OrdinalIgnoreCase);
            CaptureScene(AwakeningSceneBuilder.ScenePath, AwakeningShots, folder, dumpInventory);
            CaptureScene(WarFrontSceneBuilder.ScenePath, WarFrontShots, folder, dumpInventory);
            Debug.Log($"[Echo] TerrainPreviewCapture finished -> {folder}");
        }

        static void CaptureScene(string scenePath, Shot[] shots, string folder, bool dumpInventory)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            LogStats(scene, dumpInventory);

            // Disable HUD canvas during environment screenshots so the terrain is cleanly unobstructed.
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            // Ensure Mist globals match scene's GorgeMist even in batchmode.
            foreach (var mist in UnityEngine.Object.FindObjectsByType<Echo.World.GorgeMist>(FindObjectsSortMode.None))
            {
                mist.enabled = false;
                mist.enabled = true;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam == null)
            {
                throw new InvalidOperationException($"No MainCamera found in {scenePath}");
            }

            // Disable CinemachineBrain so it doesn't fight our explicit landmark framing.
            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            cam.fieldOfView = GameplayFov;
            cam.farClipPlane = 1200f;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                // Warm up the first frame so batchmode URP doesn't output an uninitialised render target on shot #1.
                if (shots.Length > 0)
                {
                    Vector3 wp = shots[0].Target + GameplayOffset;
                    cam.transform.SetPositionAndRotation(wp, Quaternion.LookRotation(shots[0].Target - wp, Vector3.up));
                    cam.Render();
                    cam.Render();
                }

                foreach (Shot shot in shots)
                {
                    Vector3 pos = shot.Target + GameplayOffset;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(shot.Target - pos, Vector3.up));
                    float down = -cam.transform.forward.y;
                    if (down > 0.1f)
                    {
                        float ground = cam.transform.position.y / down;
                        RenderSettings.fogStartDistance = ground + 8f;
                        RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 64f;
                    }

                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    string outPath = Path.Combine(folder, shot.File);
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    Debug.Log($"[Echo] Saved {outPath} (cam={pos}, target={shot.Target}, pitch={cam.transform.eulerAngles.x:F1})");
                }
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        static void LogStats(Scene scene, bool dumpInventory)
        {
            var filters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            long totalTris = 0;
            int enabledRenderers = 0;
            var rootTris = new Dictionary<string, long>();
            var prefixInfo = new Dictionary<string, (int count, long tris, float minY, float maxY)>();

            foreach (MeshFilter mf in filters)
            {
                var r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null)
                {
                    continue;
                }

                long tris = 0;
                Mesh mesh = mf.sharedMesh;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    tris += mesh.GetIndexCount(s) / 3;
                }

                totalTris += tris;
                enabledRenderers++;
                string rootName = mf.transform.root.name;
                rootTris[rootName] = (rootTris.TryGetValue(rootName, out long cur) ? cur : 0) + tris;

                if (dumpInventory)
                {
                    string key = rootName + "/" + Regex.Replace(mf.name, @"[\.\s\(].*$", "");
                    Bounds b = r.bounds;
                    if (!prefixInfo.TryGetValue(key, out var info))
                    {
                        info = (0, 0, b.min.y, b.max.y);
                    }

                    prefixInfo[key] = (info.count + 1, info.tris + tris, Mathf.Min(info.minY, b.min.y), Mathf.Max(info.maxY, b.max.y));
                }
            }

            Debug.Log($"[EchoStats] Scene={scene.name} EnabledRenderers={enabledRenderers} TotalTris={totalTris}");
            foreach (var kv in rootTris.OrderByDescending(k => k.Value).Take(20))
            {
                Debug.Log($"[EchoStats]   Root {kv.Key}: {kv.Value} tris");
            }

            if (dumpInventory)
            {
                foreach (var kv in prefixInfo.OrderBy(k => k.Key))
                {
                    Debug.Log($"[EchoInv] {kv.Key} count={kv.Value.count} tris={kv.Value.tris} y=[{kv.Value.minY:F2},{kv.Value.maxY:F2}]");
                }
            }
        }
    }
}
