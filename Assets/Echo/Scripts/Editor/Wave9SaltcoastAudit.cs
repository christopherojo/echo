using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Wave 9 Track 4 rebuild & real URP screenshot verification harness (PT-23 through PT-29).
    /// Run WITHOUT -nographics: -executeMethod Echo.Editor.Wave9SaltcoastAudit.RebuildAllAndCapture
    /// </summary>
    public static class Wave9SaltcoastAudit
    {
        public static void RebuildAllAndCapture()
        {
            AudioLibraryBuilder.Build();
            WarFrontSceneBuilder.Build();
            SaltPansSceneBuilder.Build();
            TideLockSceneBuilder.Build();
            CaptureAll();
        }

        public static void CaptureAll()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w9-saltcoast");
            Directory.CreateDirectory(outDir);

            // WarFront / Saltcoast shots (matching owner playtest screenshot angles!)
            CaptureSceneShots(WarFrontSceneBuilder.ScenePath, outDir, new[]
            {
                // 01: Matches 01_saltcoast_floating_house.jpg — looks at west-row fishmonger house & cliff piers
                ("01_grounded_market_house.png", new Vector3(1.5f, 0.4f, 312.5f), new Vector3(0.5f, 10.5f, -15.5f)),
                // 02: Matches 02_saltcoast_wave_blue_arrows.jpg — West Dry Tide channel (zero blue arrows!)
                ("02_dry_tide_no_blue_arrows.png", new Vector3(46.0f, 0.6f, 388.0f), new Vector3(0f, 9.5f, -14.5f)),
                // 03: Matches 03_saltcoast_crab_camera_blocker.jpg — 2-wave crab island corner (zero yellow blocker!)
                ("03_crab_corner_clear_camera.png", new Vector3(56.0f, 0.75f, 388.5f), new Vector3(0f, 11.0f, -18.0f)),
                // 05: Expanded CustomsMachine yard + Post-Customs checkpoint beacon
                ("05_customs_yard_expanded.png", new Vector3(12.0f, 1.0f, 366.0f), new Vector3(0f, 12.0f, -18.5f)),
                // 06: Expanded WarFront battlefield (clean opening, no placeholder vignette)
                ("06_warfront_battlefield.png", new Vector3(13.0f, 0.5f, 244.0f), new Vector3(0f, 11.5f, -18.5f)),
            });

            // 03b: Live active FlowingWaterBarrier shot across Island Crabs' EastChannel crossing (PT-28).
            CaptureActiveWaterBarrierShot(WarFrontSceneBuilder.ScenePath, outDir);

            // 04: Expanded Twin Bells court + floating glowing purple Echo Essence orb (unobstructed in TideLock!)
            CaptureSceneShots(TideLockSceneBuilder.ScenePath, outDir, new[]
            {
                ("04_twin_bells_expanded_purple_orb.png", new Vector3(12.0f, 0.9f, 349.0f), new Vector3(0f, 11.5f, -18.0f)),
            });

            // SaltPans open western causeway exit shot
            CaptureSceneShots(SaltPansSceneBuilder.ScenePath, outDir, new[]
            {
                ("07_saltpans_open_left_exit.png", new Vector3(-34.0f, 1.3f, 122.8f), new Vector3(4.0f, 12.5f, -19.5f)),
            });

            // Copy Highmarch connecting road diorama so all Wave 9 Track 4 visuals live together
            string roadSrc = Path.Combine(root, "Assets", "Echo", "Art", "UI", "Travel", "Highmarch", "road.png");
            string roadDst = Path.Combine(outDir, "08_highmarch_road_diorama.png");
            if (File.Exists(roadSrc))
            {
                File.Copy(roadSrc, roadDst, true);
                Debug.Log($"[Echo] Copied Highmarch diorama to {roadDst}");
            }

            Debug.Log($"[Echo] Wave 9 Saltcoast verification screenshots saved to {outDir}");
        }

        static void CaptureActiveWaterBarrierShot(string scenePath, string outDir)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (Echo.World.FlowingWaterBarrier b in Object.FindObjectsByType<Echo.World.FlowingWaterBarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                b.gameObject.SetActive(true);
            }

            CaptureCurrentSceneShots(outDir, new[]
            {
                ("03b_flowing_water_barrier_active.png", new Vector3(57.2f, 0.8f, 396.1f), new Vector3(-3.5f, 8.2f, -12.8f)),
            });
        }

        static void CaptureSceneShots(string scenePath, string outDir, (string file, Vector3 target, Vector3 offset)[] shots, bool dumpMats = false)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            CaptureCurrentSceneShots(outDir, shots);

            var stats = ScenePerfOptimizer.MeasureScene(scene);
            Debug.Log($"[EchoPerf] {scene.name}: {ScenePerfOptimizer.FormatStats(stats)}");
            if (dumpMats)
            {
                var names = new System.Collections.Generic.SortedSet<string>();
                foreach (GameObject r in scene.GetRootGameObjects())
                {
                    foreach (Renderer ren in r.GetComponentsInChildren<Renderer>(false))
                    {
                        if (!ren.enabled || (!(ren is MeshRenderer) && !(ren is SkinnedMeshRenderer))) continue;
                        foreach (Material m in ren.sharedMaterials)
                        {
                            if (m != null) names.Add($"{m.name} ({AssetDatabase.GetAssetPath(m)})");
                        }
                    }
                }
                Debug.Log($"[EchoMats] {scene.name} ({names.Count}): " + string.Join(" | ", names));
            }
        }

        static void CaptureCurrentSceneShots(string outDir, (string file, Vector3 target, Vector3 offset)[] shots)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            cam.fieldOfView = 40f;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1200f);

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            float origFogStart = RenderSettings.fogStartDistance;
            float origFogEnd = RenderSettings.fogEndDistance;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                RenderSettings.fogStartDistance = 42f;
                RenderSettings.fogEndDistance = 160f;

                if (shots.Length > 0)
                {
                    Vector3 wp = shots[0].target + shots[0].offset;
                    cam.transform.SetPositionAndRotation(wp, Quaternion.LookRotation(shots[0].target - wp, Vector3.up));
                    cam.Render();
                    cam.Render();
                }

                foreach ((string file, Vector3 target, Vector3 offset) in shots)
                {
                    Vector3 pos = target + offset;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    string path = Path.Combine(outDir, file);
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    Debug.Log($"[Echo] Saved W9 screenshot {path} (cam={pos}, target={target})");
                }
            }
            finally
            {
                RenderSettings.fogStartDistance = origFogStart;
                RenderSettings.fogEndDistance = origFogEnd;
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
