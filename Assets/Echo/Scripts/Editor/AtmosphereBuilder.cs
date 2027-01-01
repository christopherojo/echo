using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echo.Editor
{
    /// <summary>
    /// The campaign's light and air, after the gameplay mockups and splash art: a low warm sun, lilac haze behind the
    /// action, cool shadows, a little bloom on the echo glows and a soft vignette. The coast is the same day out in the
    /// open: a higher, whiter sun and blue sea air. Set again on every scene build.
    /// </summary>
    internal static class AtmosphereBuilder
    {
        /// <summary>The sun of the open scene. Lamps are lights, too, so not just any light.</summary>
        public static Light Sun() => System.Array.Find(Object.FindObjectsByType<Light>(FindObjectsSortMode.None), light => light.type == LightType.Directional);

        public static void Apply()
        {
            // PT-14: Strengthened atmospheric violet-lavender horizon haze & subtle dark-violet screen edge mood lighting.
            Apply("AwakeningLook", new Color(0.60f, 0.49f, 0.76f), new Color(1f, 0.87f, 0.74f), 1.45f, Quaternion.Euler(42f, 48f, 0f),
                new Color(0.50f, 0.43f, 0.66f), new Color(0.42f, 0.34f, 0.52f), new Color(0.28f, 0.21f, 0.36f), new Color(0.11f, 0.04f, 0.22f), 0.34f,
                hazeStart: 2.0f, hazeDepth: 34f, vignetteSmoothness: 0.62f);
        }

        /// <summary>The War Front and the road to Saltcoast (escape-08 to 10): clear, bright, blue toward the horizon.</summary>
        public static void ApplyCoast()
        {
            Apply("CoastLook", new Color(0.62f, 0.78f, 0.9f), new Color(1f, 0.94f, 0.83f), 1.5f, Quaternion.Euler(48f, 40f, 0f),
                new Color(0.52f, 0.6f, 0.76f), new Color(0.44f, 0.46f, 0.52f), new Color(0.32f, 0.32f, 0.32f), new Color(0.08f, 0.12f, 0.24f), 0.16f);
        }

        /// <summary>Highmarch (docs/gameplay/highmarch/01-keep.png): thin cold air, a low clear sun, blue shadows on the snow.</summary>
        public static void ApplyPeaks()
        {
            Apply("PeaksLook", new Color(0.7f, 0.81f, 0.94f), new Color(1f, 0.93f, 0.82f), 1.42f, Quaternion.Euler(40f, 52f, 0f),
                new Color(0.55f, 0.64f, 0.84f), new Color(0.48f, 0.52f, 0.66f), new Color(0.4f, 0.42f, 0.54f), new Color(0.08f, 0.12f, 0.26f), 0.16f);
        }

        /// <summary>The salt pans (docs/gameplay/saltcoast/07-mirror-ray.png): a lilac afternoon with rose in it, everything soft and light.</summary>
        public static void ApplyPans()
        {
            Apply("PansLook", new Color(0.78f, 0.73f, 0.93f), new Color(1f, 0.92f, 0.86f), 1.4f, Quaternion.Euler(46f, 38f, 0f),
                new Color(0.62f, 0.58f, 0.82f), new Color(0.54f, 0.48f, 0.64f), new Color(0.44f, 0.4f, 0.54f), new Color(0.16f, 0.1f, 0.3f), 0.15f);
        }

        /// <summary>The Buried Pass (docs/gameplay/highmarch/02-ram.png): a violet evening over snow, with the last warm light on it.</summary>
        public static void ApplyPass()
        {
            Apply("PassLook", new Color(0.69f, 0.66f, 0.93f), new Color(1f, 0.86f, 0.84f), 1.34f, Quaternion.Euler(38f, 46f, 0f),
                new Color(0.58f, 0.58f, 0.88f), new Color(0.5f, 0.48f, 0.7f), new Color(0.4f, 0.38f, 0.56f), new Color(0.12f, 0.08f, 0.3f), 0.16f);
        }

        /// <summary>The Tangled Mile (docs/gameplay/tangled-mile/DESIGN.md): a cold evening over a deep basin; roots and lamps give the colour.</summary>
        public static void ApplyMile()
        {
            Apply("MileLook", new Color(0.56f, 0.55f, 0.84f), new Color(0.98f, 0.86f, 0.9f), 1.32f, Quaternion.Euler(37f, 46f, 0f),
                new Color(0.55f, 0.55f, 0.88f), new Color(0.48f, 0.45f, 0.7f), new Color(0.37f, 0.33f, 0.54f), new Color(0.1f, 0.06f, 0.29f), 0.18f);
        }

        /// <summary>Ashforge (docs/splashart/16-ashforge.png): a rose-coloured evening over red brick, with violet in its shade.</summary>
        public static void ApplyForge()
        {
            Apply("ForgeLook", new Color(0.86f, 0.66f, 0.8f), new Color(1f, 0.84f, 0.68f), 1.42f, Quaternion.Euler(36f, 52f, 0f),
                new Color(0.7f, 0.58f, 0.78f), new Color(0.6f, 0.46f, 0.58f), new Color(0.46f, 0.32f, 0.38f), new Color(0.24f, 0.06f, 0.2f), 0.16f);
        }

        /// <summary>Fenlight (docs/splashart/18-fenlight.png): the last rose in the sky, blue half dark below it. Lamps do the rest.</summary>
        public static void ApplyFen()
        {
            Apply("FenLook", new Color(0.46f, 0.46f, 0.76f), new Color(1f, 0.88f, 0.86f), 1.3f, Quaternion.Euler(34f, 48f, 0f),
                new Color(0.56f, 0.54f, 0.86f), new Color(0.5f, 0.42f, 0.66f), new Color(0.36f, 0.3f, 0.52f), new Color(0.1f, 0.05f, 0.28f), 0.2f);
        }

        /// <summary>The Lost Valley (docs/gameplay/menus/26-valley.png): a violet morning that never got any further, with low rose light across it.</summary>
        public static void ApplyValley()
        {
            Apply("ValleyLook", new Color(0.77f, 0.7f, 0.92f), new Color(1f, 0.84f, 0.68f), 1.5f, Quaternion.Euler(38f, 50f, 0f),
                new Color(0.6f, 0.54f, 0.86f), new Color(0.52f, 0.44f, 0.68f), new Color(0.4f, 0.34f, 0.54f), new Color(0.16f, 0.06f, 0.3f), 0.18f);
        }

        /// <summary>The Last Span (docs/gameplay/guard-boss/DESIGN.md): late sun into a deep gorge, peach in the mist and violet in the shade.</summary>
        public static void ApplySpan()
        {
            Apply("SpanLook", new Color(0.86f, 0.77f, 0.8f), new Color(1f, 0.87f, 0.68f), 1.5f, Quaternion.Euler(40f, 50f, 0f),
                new Color(0.62f, 0.6f, 0.82f), new Color(0.56f, 0.48f, 0.6f), new Color(0.44f, 0.35f, 0.42f), new Color(0.18f, 0.07f, 0.22f), 0.16f);
        }

        /// <summary>The Old Capital (docs/splashart/20-old-capital.png): the sun has gone dark, and what light is left is cold and white, in a pale haze that hides the town sooner than any other.</summary>
        public static void ApplyCapital()
        {
            Apply("CapitalLook", new Color(0.71f, 0.69f, 0.8f), new Color(0.9f, 0.93f, 1f), 1.3f, Quaternion.Euler(36f, 38f, 0f),
                new Color(0.55f, 0.55f, 0.7f), new Color(0.46f, 0.45f, 0.57f), new Color(0.34f, 0.32f, 0.43f), new Color(0.07f, 0.05f, 0.16f), 0.3f, hazeDepth: 40f);
        }

        /// <summary>The grade inside a cave, over the stage's own while <paramref name="host"/> is switched on.</summary>
        public static void Cave(GameObject host)
        {
            VolumeProfile profile = Profile("CaveGrade", new Color(0.01f, 0.02f, 0.07f), 0.34f);
            Part<Bloom>(profile).intensity.Override(1.05f);
            Part<Bloom>(profile).threshold.Override(0.85f);
            var grade = Part<ColorAdjustments>(profile);
            grade.contrast.Override(16f);
            grade.saturation.Override(10f);
            EditorUtility.SetDirty(profile);
            var volume = host.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        static void Apply(string look, Color haze, Color sunlight, float strength, Quaternion sunDirection, Color sky, Color equator, Color ground,
            Color edges, float edgeStrength, float hazeStart = 3f, float hazeDepth = 46f, float vignetteSmoothness = 0.5f)
        {
            Light sun = AtmosphereBuilder.Sun();
            sun.color = sunlight;
            sun.intensity = strength;
            sun.transform.rotation = sunDirection;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 20f + hazeDepth;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;

            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
            CameraHaze cameraHaze = camera.gameObject.AddComponent<CameraHaze>();
            var hazeSo = new SerializedObject(cameraHaze);
            hazeSo.FindProperty("_start").floatValue = hazeStart;
            hazeSo.FindProperty("_depth").floatValue = hazeDepth;
            hazeSo.ApplyModifiedPropertiesWithoutUndo();
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile(look, edges, edgeStrength, vignetteSmoothness);
        }

        static VolumeProfile Profile(string look, Color edges, float edgeStrength, float vignetteSmoothness = 0.5f)
        {
            string path = $"Assets/Echo/Config/{look}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            Part<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Part<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.6f);
            var grade = Part<ColorAdjustments>(profile);
            grade.postExposure.Override(0.38f);
            grade.contrast.Override(8f);
            grade.saturation.Override(6f);
            var vignette = Part<Vignette>(profile);
            vignette.color.Override(edges);
            vignette.intensity.Override(edgeStrength);
            vignette.smoothness.Override(vignetteSmoothness);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Part<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T part))
            {
                return part;
            }

            part = profile.Add<T>();
            part.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(part, profile);
            return part;
        }
    }
}
