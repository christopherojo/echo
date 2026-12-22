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
        public static void Apply()
        {
            Apply("AwakeningLook", new Color(0.68f, 0.58f, 0.8f), new Color(1f, 0.87f, 0.74f), 1.45f, Quaternion.Euler(42f, 48f, 0f),
                new Color(0.52f, 0.46f, 0.66f), new Color(0.44f, 0.36f, 0.5f), new Color(0.3f, 0.24f, 0.34f), new Color(0.16f, 0.08f, 0.2f), 0.22f);
        }

        /// <summary>The War Front and the road to Saltcoast (escape-08 to 10): clear, bright, blue toward the horizon.</summary>
        public static void ApplyCoast()
        {
            Apply("CoastLook", new Color(0.62f, 0.78f, 0.9f), new Color(1f, 0.94f, 0.83f), 1.5f, Quaternion.Euler(48f, 40f, 0f),
                new Color(0.52f, 0.6f, 0.76f), new Color(0.44f, 0.46f, 0.52f), new Color(0.32f, 0.32f, 0.32f), new Color(0.08f, 0.12f, 0.24f), 0.16f);
        }

        static void Apply(string look, Color haze, Color sunlight, float strength, Quaternion sunDirection, Color sky, Color equator, Color ground,
            Color edges, float edgeStrength)
        {
            Light sun = Object.FindAnyObjectByType<Light>();
            sun.color = sunlight;
            sun.intensity = strength;
            sun.transform.rotation = sunDirection;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 66f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;

            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
            camera.gameObject.AddComponent<CameraHaze>();
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile(look, edges, edgeStrength);
        }

        static VolumeProfile Profile(string look, Color edges, float edgeStrength)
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
            vignette.smoothness.Override(0.5f);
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
