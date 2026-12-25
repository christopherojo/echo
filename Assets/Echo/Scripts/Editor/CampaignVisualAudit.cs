using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Echo.Arena;
using Echo.Bosses;
using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Captures two real URP gameplay-camera (FOV 40, target + (0, 11, -18)) screenshots (spawn + dynamically
    /// discovered mid/boss landmark) and exact scene performance statistics for all eight campaign stages into
    /// <c>docs/playtests/campaign-tour/</c>. Run in batchmode WITHOUT <c>-nographics</c>:
    /// <c>-executeMethod Echo.Editor.CampaignVisualAudit.Run</c>.
    /// </summary>
    public static class CampaignVisualAudit
    {
        const int Width = 1280;
        const int Height = 720;
        const float GameplayFov = 40f;
        const int MaxShaderLamps = 24;
        static readonly Vector3 GameplayOffset = new Vector3(0f, 11f, -18f);

        static readonly int MistColorId = Shader.PropertyToID("_EchoMistColor");
        static readonly int MistId = Shader.PropertyToID("_EchoMist");
        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int LampCountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps");
        static readonly int LampLightId = Shader.PropertyToID("_EchoLampLight");
        static readonly int MirrorOnId = Shader.PropertyToID("_EchoMirrorOn");
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");

        static readonly (string Index, string Name, string Slug, string Path)[] Stages =
        {
            ("01", "Awakening", "awakening", "Assets/Echo/Scenes/Awakening.unity"),
            ("02", "WarFront", "warfront", "Assets/Echo/Scenes/WarFront.unity"),
            ("03", "SaltPans", "saltpans", "Assets/Echo/Scenes/SaltPans.unity"),
            ("04", "Highmarch", "highmarch", "Assets/Echo/Scenes/Highmarch.unity"),
            ("05", "BuriedPass", "buriedpass", "Assets/Echo/Scenes/BuriedPass.unity"),
            ("06", "Ashforge", "ashforge", "Assets/Echo/Scenes/Ashforge.unity"),
            ("07", "Fenlight", "fenlight", "Assets/Echo/Scenes/Fenlight.unity"),
            ("08", "Greenwood", "greenwood", "Assets/Echo/Scenes/Greenwood.unity"),
        };

        sealed class StageReport
        {
            public string Index;
            public string Name;
            public string Slug;
            public string ScenePath;
            public string SpawnFile;
            public string SpawnLabel;
            public Vector3 SpawnTarget;
            public string LandmarkFile;
            public string LandmarkLabel;
            public Vector3 LandmarkTarget;
            public int EnabledRenderers;
            public int MeshRenderers;
            public int SkinnedRenderers;
            public long TotalTriangles;
            public int ShadowCasters;
            public int ActiveRealtimeLights;
            public int DirectionalLights;
            public int LocalLights;
            public int ActiveColliders;
            public int UniqueMaterials;
            public int ParticleSystems;
            public int SmallLights;
            public bool HasGorgeMist;
            public bool HasDusk;
            public bool HasLocalLampRig;
            public bool HasMirrorView;
            public bool HasCavePassage;
            public bool HasCameraHaze;
            public float FogStartSpawn;
            public float FogEndSpawn;
            public float FogStartLandmark;
            public float FogEndLandmark;
            public string FogMode;
            public Color FogColor;
            public string TopTriRoots;
            public string TopRendererRoots;
        }

        [MenuItem("Echo/Campaign Visual Audit")]
        public static void Run()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "campaign-tour");
            Directory.CreateDirectory(outDir);

            var reports = new List<StageReport>(Stages.Length);
            try
            {
                foreach (var stage in Stages)
                {
                    if (!File.Exists(Path.Combine(root, stage.Path)))
                    {
                        throw new FileNotFoundException($"Campaign scene missing: {stage.Path}");
                    }

                    reports.Add(AuditStage(stage, outDir));
                }

                string reportPath = Path.Combine(outDir, "REPORT.md");
                File.WriteAllText(reportPath, BuildMarkdownReport(reports), Encoding.UTF8);
                Debug.Log($"[EchoAudit] Completed {reports.Count} stages ({reports.Count * 2} screenshots) -> {reportPath}");
            }
            finally
            {
                ResetShaderGlobals();
            }
        }

        /// <summary>Captures the 3 P0-fix stages (Awakening, BuriedPass, Ashforge) into <c>docs/playtests/p0-fixes/</c>.</summary>
        public static void RunP0Fixes()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "p0-fixes");
            Directory.CreateDirectory(outDir);
            string[] slugs = { "awakening", "buriedpass", "ashforge" };
            try
            {
                foreach (var stage in Stages)
                {
                    if (Array.IndexOf(slugs, stage.Slug) < 0)
                    {
                        continue;
                    }

                    AuditStage(stage, outDir);
                }

                Debug.Log($"[EchoAudit] P0 fix captures written to {outDir}");
            }
            finally
            {
                ResetShaderGlobals();
            }
        }

        static StageReport AuditStage((string Index, string Name, string Slug, string Path) stage, string outDir)
        {
            Scene scene = EditorSceneManager.OpenScene(stage.Path, OpenSceneMode.Single);
            ResetShaderGlobals();

            // Disable UI canvases so world geometry and landmarks are unobstructed.
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            // Collect stats before toggling any runtime helpers (renderers/lights/colliders are untouched).
            var report = new StageReport
            {
                Index = stage.Index,
                Name = stage.Name,
                Slug = stage.Slug,
                ScenePath = stage.Path,
                SpawnFile = $"{stage.Index}_{stage.Slug}_spawn.png",
                LandmarkFile = $"{stage.Index}_{stage.Slug}_landmark.png",
            };
            CollectStats(report);

            // Re-enable GorgeMist globals cleanly if present.
            GorgeMist[] mists = UnityEngine.Object.FindObjectsByType<GorgeMist>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            report.HasGorgeMist = mists.Length > 0;
            foreach (GorgeMist mist in mists)
            {
                mist.enabled = false;
                mist.enabled = true;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam == null)
            {
                cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                throw new InvalidOperationException($"No camera found in {stage.Path}");
            }

            // Disable Cinemachine components so framing matches our exact target + (0, 11, -18) shot.
            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            cam.fieldOfView = GameplayFov;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1200f);

            (Vector3 spawnPos, string spawnLabel) = FindSpawn(cam);
            (Vector3 landmarkPos, string landmarkLabel) = FindLandmark(scene, spawnPos);
            report.SpawnTarget = spawnPos;
            report.SpawnLabel = spawnLabel;
            report.LandmarkTarget = landmarkPos;
            report.LandmarkLabel = landmarkLabel;

            CameraHaze haze = cam.GetComponent<CameraHaze>();
            report.HasCameraHaze = haze != null;
            report.FogMode = RenderSettings.fog ? RenderSettings.fogMode.ToString() : "Off";
            report.FogColor = RenderSettings.fogColor;

            Dusk dusk = UnityEngine.Object.FindAnyObjectByType<Dusk>();
            LocalLampRig lampRig = UnityEngine.Object.FindAnyObjectByType<LocalLampRig>();
            report.HasDusk = dusk != null;
            report.HasLocalLampRig = lampRig != null;
            report.HasMirrorView = UnityEngine.Object.FindAnyObjectByType<MirrorView>() != null;
            report.HasCavePassage = UnityEngine.Object.FindAnyObjectByType<CavePassage>() != null;

            float origFogStart = RenderSettings.fogStartDistance;
            float origFogEnd = RenderSettings.fogEndDistance;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;

                // Two warmup renders so URP batchmode never outputs an uninitialised target on shot #1.
                AimCamera(cam, spawnPos);
                ApplyShotAtmosphere(cam, spawnPos, haze, dusk, lampRig, origFogStart, origFogEnd);
                cam.Render();
                cam.Render();

                // Shot 1: Spawn
                AimCamera(cam, spawnPos);
                ApplyShotAtmosphere(cam, spawnPos, haze, dusk, lampRig, origFogStart, origFogEnd);
                report.FogStartSpawn = RenderSettings.fogStartDistance;
                report.FogEndSpawn = RenderSettings.fogEndDistance;
                RenderAndSave(cam, tex, Path.Combine(outDir, report.SpawnFile));

                // Shot 2: Landmark (mid / boss arena)
                AimCamera(cam, landmarkPos);
                ApplyShotAtmosphere(cam, landmarkPos, haze, dusk, lampRig, origFogStart, origFogEnd);
                report.FogStartLandmark = RenderSettings.fogStartDistance;
                report.FogEndLandmark = RenderSettings.fogEndDistance;
                RenderAndSave(cam, tex, Path.Combine(outDir, report.LandmarkFile));
            }
            finally
            {
                RenderSettings.fogStartDistance = origFogStart;
                RenderSettings.fogEndDistance = origFogEnd;
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            Debug.Log(string.Format(
                CultureInfo.InvariantCulture,
                "[EchoAudit] {0}: renderers={1} (mesh={2}, skin={3}) tris={4} shadows={5} lights={6} colliders={7} mats={8} | spawn=({9}) landmark=({10}) [{11}]",
                stage.Name, report.EnabledRenderers, report.MeshRenderers, report.SkinnedRenderers,
                report.TotalTriangles, report.ShadowCasters, report.ActiveRealtimeLights, report.ActiveColliders,
                report.UniqueMaterials, Fmt(spawnPos), Fmt(landmarkPos), landmarkLabel));

            return report;
        }

        static void AimCamera(Camera cam, Vector3 target)
        {
            Vector3 pos = target + GameplayOffset;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
        }

        static void RenderAndSave(Camera cam, Texture2D tex, string path)
        {
            cam.Render();
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[EchoAudit] Saved {path} (pitch={cam.transform.eulerAngles.x:F1})");
        }

        static void ApplyShotAtmosphere(Camera cam, Vector3 target, CameraHaze haze, Dusk dusk, LocalLampRig lampRig,
            float origFogStart, float origFogEnd)
        {
            if (haze != null)
            {
                // Mirror CameraHaze.LateUpdate() using the scene's serialized _start, _depth, _ground values.
                var so = new SerializedObject(haze);
                float start = so.FindProperty("_start")?.floatValue ?? 3f;
                float depth = so.FindProperty("_depth")?.floatValue ?? 46f;
                float groundLevel = so.FindProperty("_ground")?.floatValue ?? 0f;
                float down = -cam.transform.forward.y;
                if (down > 0.1f && cam.transform.position.y > groundLevel)
                {
                    float ground = (cam.transform.position.y - groundLevel) / down;
                    RenderSettings.fogStartDistance = ground + start;
                    RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + depth;
                }
                else
                {
                    RenderSettings.fogStartDistance = origFogStart;
                    RenderSettings.fogEndDistance = origFogEnd;
                }
            }
            else
            {
                RenderSettings.fogStartDistance = origFogStart;
                RenderSettings.fogEndDistance = origFogEnd;
            }

            if (dusk != null)
            {
                ApplyDuskGlobals(cam, target, dusk);
            }
            else if (lampRig != null)
            {
                ApplyLocalLampGlobals(cam.transform.position + cam.transform.forward * 18f);
            }
            else
            {
                Shader.SetGlobalVector(GloomId, Vector4.zero);
                Shader.SetGlobalFloat(LampCountId, 0f);
            }
        }

        static void ApplyDuskGlobals(Camera cam, Vector3 target, Dusk dusk)
        {
            var so = new SerializedObject(dusk);
            Color gloomColor = so.FindProperty("_gloom")?.colorValue ?? new Color(0.54f, 0.6f, 0.86f);
            float share = so.FindProperty("_share")?.floatValue ?? 0.9f;
            Color lampColor = so.FindProperty("_lamp")?.colorValue ?? new Color(1.75f, 0.92f, 0.34f);
            Color fireColor = so.FindProperty("_fire")?.colorValue ?? new Color(2.3f, 1.15f, 0.42f);
            Color litColor = so.FindProperty("_lit")?.colorValue ?? new Color(1.35f, 0.94f, 0.62f);
            Color darkColor = so.FindProperty("_dark")?.colorValue ?? new Color(0.2f, 0.22f, 0.4f);

            SerializedProperty burningProp = so.FindProperty("_burning");
            bool[] burning = new bool[burningProp != null ? burningProp.arraySize : 0];
            for (int i = 0; i < burning.Length; i++)
            {
                burning[i] = burningProp.GetArrayElementAtIndex(i).boolValue;
            }

            // Light starting quarter windows/papers accurately in EditMode.
            SerializedProperty papersProp = so.FindProperty("_papers");
            SerializedProperty paperQuartersProp = so.FindProperty("_paperQuarters");
            if (papersProp != null && paperQuartersProp != null)
            {
                var block = new MaterialPropertyBlock();
                int count = Mathf.Min(papersProp.arraySize, paperQuartersProp.arraySize);
                for (int i = 0; i < count; i++)
                {
                    var r = papersProp.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                    int q = paperQuartersProp.GetArrayElementAtIndex(i).intValue;
                    if (r == null)
                    {
                        continue;
                    }

                    bool isLit = q >= 0 && q < burning.Length && burning[q];
                    block.SetColor(AlbedoId, isLit ? litColor : darkColor);
                    r.SetPropertyBlock(block);
                }
            }

            var near = new List<(float Far, Vector4 Place, Color Light)>();
            void Add(Vector3 at, float reach, Color color)
            {
                if (reach <= 0.01f)
                {
                    return;
                }

                var off = new Vector2(at.x - target.x, at.z - target.z);
                near.Add((off.magnitude, new Vector4(at.x, at.y, at.z, reach), color));
            }

            // Active burning FireSpots.
            foreach (FireSpot spot in UnityEngine.Object.FindObjectsByType<FireSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var fso = new SerializedObject(spot);
                bool burnsFirst = fso.FindProperty("_burnsFirst")?.boolValue ?? false;
                float reach = fso.FindProperty("_reach")?.floatValue ?? 9f;
                var fireTr = fso.FindProperty("_fire")?.objectReferenceValue as Transform;
                if (burnsFirst && fireTr != null)
                {
                    Add(fireTr.position + Vector3.up * 0.45f, reach, fireColor);
                }
            }

            // SmallLights.
            foreach (SmallLight small in UnityEngine.Object.FindObjectsByType<SmallLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Add(small.transform.position, small.Reach, small.Color * small.Glow);
            }

            // Fixed Dusk quarter lamps.
            SerializedProperty lampsProp = so.FindProperty("_lamps");
            SerializedProperty quartersProp = so.FindProperty("_quarters");
            if (lampsProp != null && quartersProp != null)
            {
                int count = Mathf.Min(lampsProp.arraySize, quartersProp.arraySize);
                for (int i = 0; i < count; i++)
                {
                    int q = quartersProp.GetArrayElementAtIndex(i).intValue;
                    if (q >= 0 && q < burning.Length && burning[q])
                    {
                        Vector4 v = lampsProp.GetArrayElementAtIndex(i).vector4Value;
                        Add(new Vector3(v.x, v.y, v.z), v.w, lampColor);
                    }
                }
            }

            PushLamps(near, gloomColor.linear, share);
        }

        static void ApplyLocalLampGlobals(Vector3 focus)
        {
            var near = new List<(float Far, Vector4 Place, Color Light)>();
            foreach (SmallLight small in UnityEngine.Object.FindObjectsByType<SmallLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (small.Glow <= 0.01f || small.Reach <= 0.01f)
                {
                    continue;
                }

                Vector3 p = small.transform.position;
                near.Add(((p - focus).sqrMagnitude, new Vector4(p.x, p.y, p.z, small.Reach), small.Color * small.Glow));
            }

            PushLamps(near, Color.black, 0f);
        }

        static void PushLamps(List<(float Far, Vector4 Place, Color Light)> near, Color gloomLinear, float share)
        {
            near.Sort((a, b) => a.Far.CompareTo(b.Far));
            var places = new Vector4[MaxShaderLamps];
            var lights = new Vector4[MaxShaderLamps];
            int count = Mathf.Min(MaxShaderLamps, near.Count);
            float edge = near.Count > MaxShaderLamps ? near[MaxShaderLamps].Far : float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                places[i] = near[i].Place;
                float fade = share > 0f ? Mathf.Clamp01((edge - near[i].Far) / 4f) : 1f;
                lights[i] = near[i].Light * fade;
            }

            Shader.SetGlobalVector(GloomId, share > 0f ? new Vector4(gloomLinear.r, gloomLinear.g, gloomLinear.b, share) : Vector4.zero);
            Shader.SetGlobalFloat(LampCountId, count);
            Shader.SetGlobalVectorArray(LampsId, places);
            Shader.SetGlobalVectorArray(LampLightId, lights);
        }

        static void ResetShaderGlobals()
        {
            Shader.SetGlobalVector(MistId, Vector4.zero);
            Shader.SetGlobalColor(MistColorId, Color.black);
            Shader.SetGlobalVector(GloomId, Vector4.zero);
            Shader.SetGlobalFloat(LampCountId, 0f);
            Shader.SetGlobalFloat(MirrorOnId, 0f);
        }

        static (Vector3 Pos, string Label) FindSpawn(Camera cam)
        {
            PlayerJoinManager pjm = UnityEngine.Object.FindAnyObjectByType<PlayerJoinManager>();
            if (pjm != null)
            {
                var so = new SerializedObject(pjm);
                var spawn = so.FindProperty("_spawnPoint")?.objectReferenceValue as Transform;
                if (spawn != null)
                {
                    return (spawn.position, $"PlayerJoinManager._spawnPoint ({spawn.name})");
                }
            }

            Vector3 fallback = cam.transform.position + cam.transform.forward * 21f;
            return (fallback, "Camera fallback");
        }

        static (Vector3 Pos, string Label) FindLandmark(Scene scene, Vector3 spawn)
        {
            // 1. Prefer BossGround subclass (SaltPans, BuriedPass, Ashforge, Fenlight, Greenwood).
            //    Check serialized boss actor / overlook transforms FIRST because runtime properties like
            //    Middle depend on Awake()-initialized fields (e.g., KilnPangolin.Floor reads 0 instead of 22).
            BossGround boss = UnityEngine.Object.FindAnyObjectByType<BossGround>();
            if (boss != null)
            {
                var so = new SerializedObject(boss);
                string[] preferredFields = { "_ray", "_ram", "_pangolin", "_heron", "_stag", "_view", "_entryView" };
                foreach (string field in preferredFields)
                {
                    SerializedProperty prop = so.FindProperty(field);
                    if (prop == null || prop.propertyType != SerializedPropertyType.ObjectReference)
                    {
                        continue;
                    }

                    Vector3? p = ExtractPosition(prop.objectReferenceValue);
                    if (p.HasValue && IsFinite(p.Value) && Vector3.Distance(p.Value, spawn) > 5f)
                    {
                        return (p.Value, $"BossGround.{field} ({boss.GetType().Name})");
                    }
                }

                Vector3? middle = TryReadBossMiddle(boss, spawn);
                if (middle.HasValue)
                {
                    return (middle.Value, $"BossGround ({boss.GetType().Name})");
                }

                if (Vector3.Distance(boss.transform.position, spawn) > 5f)
                {
                    return (boss.transform.position, $"BossGround transform ({boss.GetType().Name})");
                }
            }

            // 2. Awakening's Mill Hare boss court.
            MillHareArena hare = UnityEngine.Object.FindAnyObjectByType<MillHareArena>();
            if (hare != null)
            {
                var so = new SerializedObject(hare);
                SerializedProperty centre = so.FindProperty("_centre");
                if (centre != null && IsFinite(centre.vector3Value) && Vector3.Distance(centre.vector3Value, spawn) > 5f)
                {
                    return (centre.vector3Value, "MillHareArena._centre");
                }

                if (Vector3.Distance(hare.transform.position, spawn) > 5f)
                {
                    return (hare.transform.position, "MillHareArena transform");
                }
            }

            // 3. Log all checkpoints for transparency and pick the furthest mid/climax checkpoint.
            Checkpoint[] checkpoints = UnityEngine.Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (checkpoints.Length > 0)
            {
                List<Checkpoint> ordered = checkpoints
                    .OrderBy(c => c.Order)
                    .ThenBy(c => Vector3.Distance(c.transform.position, spawn))
                    .ToList();
                string names = string.Join(", ", ordered.Select(c => $"{c.name}#{c.Order}@{Fmt(c.transform.position)}"));
                Debug.Log($"[EchoAudit] {scene.name} checkpoints: {names}");

                // Prefer a distinct mid/far landmark (if a scene has >= 3 checkpoints, pick late/high-order landmark).
                List<Checkpoint> far = ordered.Where(c => Vector3.Distance(c.transform.position, spawn) > 5f).ToList();
                if (far.Count > 0)
                {
                    Checkpoint picked = far[far.Count - 1];
                    return (picked.transform.position, $"Checkpoint ({picked.name}, order {picked.Order})");
                }
            }

            // 4. WaveArena fallback (e.g., Saltcoast Upper Guard-Lord if no checkpoint further).
            WaveArena wave = UnityEngine.Object.FindAnyObjectByType<WaveArena>();
            if (wave != null)
            {
                var so = new SerializedObject(wave);
                SerializedProperty area = so.FindProperty("_area");
                if (area != null && area.boundsValue.size.sqrMagnitude > 0.1f && Vector3.Distance(area.boundsValue.center, spawn) > 5f)
                {
                    return (area.boundsValue.center, $"WaveArena ({wave.name})");
                }
            }

            return (spawn + new Vector3(0f, 0f, 40f), "Spawn + (0, 0, 40) fallback");
        }

        static Vector3? TryReadBossMiddle(BossGround boss, Vector3 spawn)
        {
            try
            {
                PropertyInfo prop = boss.GetType().GetProperty("Middle", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (prop != null && prop.PropertyType == typeof(Vector3))
                {
                    var value = (Vector3)prop.GetValue(boss);
                    if (IsFinite(value) && Vector3.Distance(value, spawn) > 5f)
                    {
                        return value;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"[EchoAudit] Could not reflect {boss.GetType().Name}.Middle in EditMode ({ex.InnerException?.Message ?? ex.Message}); using serialized fallback.");
            }

            return null;
        }

        static Vector3? ExtractPosition(UnityEngine.Object obj)
        {
            if (obj is Transform t)
            {
                return t.position;
            }

            if (obj is Component c)
            {
                return c.transform.position;
            }

            if (obj is GameObject g)
            {
                return g.transform.position;
            }

            return null;
        }

        static bool IsFinite(Vector3 v) =>
            !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
              || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        static void CollectStats(StageReport report)
        {
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var uniqueMats = new HashSet<Material>();
            var rootTris = new Dictionary<string, long>();
            var rootRenderers = new Dictionary<string, int>();

            foreach (Renderer r in renderers)
            {
                if (!r.enabled)
                {
                    continue;
                }

                Mesh mesh = null;
                if (r is MeshRenderer)
                {
                    report.MeshRenderers++;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    mesh = mf != null ? mf.sharedMesh : null;
                }
                else if (r is SkinnedMeshRenderer smr)
                {
                    report.SkinnedRenderers++;
                    mesh = smr.sharedMesh;
                }
                else
                {
                    continue;
                }

                report.EnabledRenderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    report.ShadowCasters++;
                }

                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null)
                    {
                        uniqueMats.Add(m);
                    }
                }

                long tris = CountTriangles(mesh);
                report.TotalTriangles += tris;

                string rootName = r.transform.root.name;
                rootTris[rootName] = (rootTris.TryGetValue(rootName, out long curT) ? curT : 0) + tris;
                rootRenderers[rootName] = (rootRenderers.TryGetValue(rootName, out int curR) ? curR : 0) + 1;
            }

            report.UniqueMaterials = uniqueMats.Count;

            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Light light in lights)
            {
                if (!light.enabled || light.lightmapBakeType == LightmapBakeType.Baked)
                {
                    continue;
                }

                report.ActiveRealtimeLights++;
                if (light.type == LightType.Directional)
                {
                    report.DirectionalLights++;
                }
                else
                {
                    report.LocalLights++;
                }
            }

            Collider[] colliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Collider col in colliders)
            {
                if (col.enabled)
                {
                    report.ActiveColliders++;
                }
            }

            report.ParticleSystems = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            report.SmallLights = UnityEngine.Object.FindObjectsByType<SmallLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;

            report.TopTriRoots = string.Join(", ", rootTris.OrderByDescending(kv => kv.Value).Take(3)
                .Select(kv => $"`{kv.Key}` ({kv.Value:N0})"));
            report.TopRendererRoots = string.Join(", ", rootRenderers.OrderByDescending(kv => kv.Value).Take(3)
                .Select(kv => $"`{kv.Key}` ({kv.Value:N0})"));
        }

        static long CountTriangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            long tris = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) == MeshTopology.Triangles)
                {
                    tris += mesh.GetIndexCount(s) / 3;
                }
            }

            return tris;
        }

        static string BuildMarkdownReport(List<StageReport> reports)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Campaign Visual & Performance Audit (All 8 Stages)");
            sb.AppendLine();
            sb.AppendLine($"- **Unity:** `{Application.unityVersion}`");
            sb.AppendLine($"- **Camera:** `{Width}x{Height}`, FOV `{GameplayFov:0}`, offset `({GameplayOffset.x:0}, {GameplayOffset.y:0}, {GameplayOffset.z:0})` (pitch `{Mathf.Atan2(GameplayOffset.y, -GameplayOffset.z) * Mathf.Rad2Deg:F1}°`, matching `TerrainPreviewCapture.cs`), URP batchmode render with 2 warmup frames per scene.");
            sb.AppendLine("- **EditMode Lighting Parity:** `GorgeMist`, `CameraHaze`, `Dusk`, and `LocalLampRig` shader globals are applied per shot from serialized scene data. `MirrorView` planar reflections and dynamic `CavePassage` volumes are inactive in EditMode (flagged below).");
            sb.AppendLine("- **UI:** All `Canvas` components hidden for unobstructed environment inspection.");
            sb.AppendLine();
            sb.AppendLine("## Scene Performance & Landmark Summary");
            sb.AppendLine();
            sb.AppendLine("| # | Stage | Enabled Renderers (Mesh / Skin) | Triangles | Shadow Casters | Active RT Lights (Dir / Local) | Active Colliders | Unique Mats | Spawn Target | Landmark Target |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---|---|");
            foreach (StageReport r in reports)
            {
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "| {0} | **{1}** | {2:N0} ({3:N0} / {4:N0}) | {5:N0} | {6:N0} | {7} ({8} / {9}) | {10:N0} | {11:N0} | `({12})` | `({13})` — {14} |",
                    r.Index, r.Name, r.EnabledRenderers, r.MeshRenderers, r.SkinnedRenderers,
                    r.TotalTriangles, r.ShadowCasters, r.ActiveRealtimeLights, r.DirectionalLights, r.LocalLights,
                    r.ActiveColliders, r.UniqueMaterials, Fmt(r.SpawnTarget), Fmt(r.LandmarkTarget), r.LandmarkLabel));
            }

            sb.AppendLine();
            sb.AppendLine("## Atmosphere, Systems & Geometry Hotspots");
            sb.AppendLine();
            sb.AppendLine("| Stage | Fog (Spawn / Landmark) | Active Systems | Top-3 Triangle Roots | Top-3 Renderer Roots |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (StageReport r in reports)
            {
                var systems = new List<string>();
                if (r.HasCameraHaze) systems.Add("CameraHaze");
                if (r.HasGorgeMist) systems.Add("GorgeMist");
                if (r.HasDusk) systems.Add("Dusk");
                if (r.HasLocalLampRig) systems.Add("LocalLampRig");
                if (r.SmallLights > 0) systems.Add($"SmallLight×{r.SmallLights}");
                if (r.ParticleSystems > 0) systems.Add($"Particles×{r.ParticleSystems}");
                if (r.HasMirrorView) systems.Add("MirrorView*");
                if (r.HasCavePassage) systems.Add("CavePassage*");
                string fogInfo = $"{r.FogMode} `{r.FogStartSpawn:F0}-{r.FogEndSpawn:F0}m` / `{r.FogStartLandmark:F0}-{r.FogEndLandmark:F0}m`";
                sb.AppendLine($"| **{r.Name}** | {fogInfo} | {string.Join(", ", systems)} | {r.TopTriRoots} | {r.TopRendererRoots} |");
            }

            sb.AppendLine();
            sb.AppendLine("> *`*` = runtime-only shader/camera effect (`MirrorView` planar water reflection texture and `CavePassage` indoor/gloom toggle) is not active in EditMode static captures.*");
            sb.AppendLine();
            sb.AppendLine("## Screenshots (16 URP Gameplay-Camera Captures)");
            sb.AppendLine();
            foreach (StageReport r in reports)
            {
                sb.AppendLine($"### {r.Index}. {r.Name}");
                sb.AppendLine($"- **Spawn:** `{r.SpawnLabel}` at `({Fmt(r.SpawnTarget)})`");
                sb.AppendLine($"- **Landmark:** `{r.LandmarkLabel}` at `({Fmt(r.LandmarkTarget)})`");
                sb.AppendLine();
                sb.AppendLine($"![{r.Name} Spawn]({r.SpawnFile})");
                sb.AppendLine($"![{r.Name} Landmark]({r.LandmarkFile})");
                sb.AppendLine();
            }

            return sb.ToString();
        }

        static string Fmt(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{0:F1}, {1:F1}, {2:F1}", v.x, v.y, v.z);
    }
}
