using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Mirror Ray over its pool in the salt pans. The model is Art/Blender/Claude/MirrorRay; the game holds its bones
    /// itself, so it brings no clips. The same model is used three times: the Ray, its violet reflection, and a flat dark one
    /// for its shadow under water.
    /// </summary>
    static class MirrorRayBuilder
    {
        const string Source = "Art/Blender/Claude/MirrorRay";
        const string Name = "MirrorRay";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";

        // From Art/Blender/Claude/SaltPansLand/land.py.
        static readonly Vector2 Middle = new Vector2(6f, 107f), Radii = new Vector2(17f, 13.2f);

        // From Art/Blender/Claude/MirrorRay/joints.json.
        static readonly Vector3 Relay = new Vector3(1.62f, 1.18f, -2.35f);

        internal static void Build(PlayerJoinManager joinManager, GameObject hud, Caption words)
        {
            Import();
            Transform pool = new GameObject("Mirror Ray Pool").transform;
            var holder = new GameObject("Mirror Ray");
            holder.transform.SetParent(pool, false);
            holder.transform.position = new Vector3(Middle.x, 0f, Middle.y);
            var ray = holder.AddComponent<MirrorRay>();

            Transform body = Copy("Ray", holder.transform, null);
            Transform reflection = Copy("Reflection", holder.transform, Light("MR_reflection", new Color(0.42f, 0.2f, 0.86f), new Color(0.8f, 0.6f, 1f), new Color(0.98f, 0.9f, 1f), 0.6f, 1.5f));
            Transform shadow = Copy("Shadow", holder.transform, Light("MR_shadow", new Color(0.12f, 0.09f, 0.34f), new Color(0.12f, 0.09f, 0.34f), Color.black, 0.62f, 0f));
            shadow.localScale = new Vector3(0.94f, 0.004f, 0.94f);

            var touchable = new List<Object>();
            for (int side = 0; side < 2; side++)
            {
                var relay = new GameObject(side == 0 ? "Relay Left" : "Relay Right");
                relay.transform.SetParent(body, false);
                relay.transform.localPosition = new Vector3(side == 0 ? -Relay.x : Relay.x, Relay.y, Relay.z);
                var reach = relay.AddComponent<SphereCollider>();
                reach.isTrigger = true;
                reach.radius = 1.15f;
                var part = new SerializedObject(relay.AddComponent<RayRelay>());
                part.FindProperty("_ray").objectReferenceValue = ray;
                part.FindProperty("_side").intValue = side;
                part.ApplyModifiedPropertiesWithoutUndo();
                touchable.Add(reach);
            }

            foreach ((Vector3 centre, Vector3 size) in new[] { (new Vector3(0f, 1f, 0.6f), new Vector3(2.4f, 1.6f, 7.6f)), (new Vector3(0f, 1.4f, 0.5f), new Vector3(8f, 0.6f, 2.6f)) })
            {
                var shell = body.gameObject.AddComponent<BoxCollider>();
                shell.isTrigger = true;
                shell.center = centre;
                shell.size = size;
                touchable.Add(shell);
            }

            Material glow = TideLockSceneBuilder.Glow();
            SaltcoastCrownDrop crownDrop = SaltcoastUpperBuilder.CreateCrownDrop(pool, new Vector3(Middle.x, 0f, Middle.y), joinManager, glow, "CROWN PIECE RECOVERED");

            var serialized = new SerializedObject(ray);
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<MirrorRayConfig>("Assets/Echo/Config/MirrorRay.asset");
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector2Value = Middle;
            serialized.FindProperty("_radii").vector2Value = Radii;
            serialized.FindProperty("_body").objectReferenceValue = body;
            serialized.FindProperty("_reflection").objectReferenceValue = reflection;
            serialized.FindProperty("_shadow").objectReferenceValue = shadow;
            Fill(serialized.FindProperty("_touchable"), touchable);
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_waterMaterial").objectReferenceValue = SaltcoastUpperBuilder.Painted("MR_water", "7f8fe0", Folder, sheet: true);
            serialized.FindProperty("_foamMaterial").objectReferenceValue = SaltcoastUpperBuilder.Painted("MR_foam", "fbf6ff", Folder, sheet: true);
            serialized.FindProperty("_echoWaterMaterial").objectReferenceValue = SaltcoastUpperBuilder.Painted("MR_echo_water", "a06cf2", Folder, sheet: true);
            serialized.FindProperty("_echoFoamMaterial").objectReferenceValue = SaltcoastUpperBuilder.Painted("MR_echo_foam", "ecd4ff", Folder, sheet: true);
            serialized.FindProperty("_wake").objectReferenceValue = Wake(holder.transform);
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "The Mirror Ray");
            serialized.FindProperty("_crownDrop").objectReferenceValue = crownDrop;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildArena(pool, ray, joinManager, words);
        }

        /// <summary>A strip of foam that lies flat on the water and thins out.</summary>
        static TrailRenderer Wake(Transform parent)
        {
            var trail = new GameObject("Wake").AddComponent<TrailRenderer>();
            trail.transform.SetParent(parent, false);
            trail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            trail.alignment = LineAlignment.TransformZ;
            trail.sharedMaterial = SaltcoastUpperBuilder.Painted("MR_foam", "fbf6ff", Folder, sheet: true);
            trail.time = 1.1f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.15f, 1.5f), new Keyframe(1f, 0f));
            trail.minVertexDistance = 0.3f;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            return trail;
        }

        static void BuildArena(Transform pool, MirrorRay ray, PlayerJoinManager joinManager, Caption words)
        {
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", pool, new Vector3(6f, 0.1f, 94f), 8.4f, 0f, MistGateBuilder.Sea, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", pool, new Vector3(-9.4f, 0.3f, 116.8f), 5.4f, -52f, MistGateBuilder.Sea);
            GameObject crownGate = SaltcoastUpperBuilder.Barrier("Crown Gate", pool, new Vector3(-11.4f, 0.8f, 118.4f), 5.2f, -58f, MistGateBuilder.Sea);

            // From high over the middle, so that the whole pool and what comes across it are in view.
            const string viewPath = "Assets/Echo/Config/SaltPansPoolView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 50f;
                config.Distance = 27f;
                config.Below = 0f;
                config.ClearAir = 40f;
                config.Inner = 40f;
                config.Outer = 60f;
                config.Smoothing = 0.7f;
                EditorUtility.SetDirty(config);
            }

            var rig = Object.FindAnyObjectByType<SharedCameraRig>();
            var view = new GameObject("Pool View").AddComponent<CameraOverlook>();
            view.transform.SetParent(pool, false);
            view.transform.position = ray.transform.position;
            var sight = new SerializedObject(view);
            sight.FindProperty("_joinManager").objectReferenceValue = joinManager;
            sight.FindProperty("_rig").objectReferenceValue = rig;
            sight.FindProperty("_config").objectReferenceValue = config;
            sight.ApplyModifiedPropertiesWithoutUndo();

            var serialized = new SerializedObject(pool.gameObject.AddComponent<RayPool>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_ray").objectReferenceValue = ray;
            serialized.FindProperty("_startZ").floatValue = 97.4f;
            serialized.FindProperty("_nearZ").floatValue = 94.4f;
            serialized.FindProperty("_wayBack").objectReferenceValue = back;
            serialized.FindProperty("_wayOn").objectReferenceValue = on;
            serialized.FindProperty("_crownGate").objectReferenceValue = crownGate;
            serialized.FindProperty("_view").objectReferenceValue = view;
            serialized.FindProperty("_entryView").objectReferenceValue = GameObject.Find("Refuge Overlook").GetComponent<CameraOverlook>();
            serialized.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            serialized.FindProperty("_words").objectReferenceValue = words;
            serialized.FindProperty("_hint").stringValue = "";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Import()
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            var model = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            model.animationType = ModelImporterAnimationType.Generic;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            HighmarchFoeBuilder.ImportShape(model, materials);
        }

        /// <summary>A root with the model in it; one made of light casts no shadow.</summary>
        static Transform Copy(string name, Transform parent, Material light)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Name}.fbx"), root);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            if (model.TryGetComponent(out Animator animator))
            {
                Object.DestroyImmediate(animator);
            }

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Its wings go far from where they rest.
                renderer.localBounds = new Bounds(renderer.localBounds.center, Vector3.one * 26f);
                if (light == null)
                {
                    continue;
                }

                var all = new Material[renderer.sharedMaterials.Length];
                System.Array.Fill(all, light);
                renderer.sharedMaterials = all;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return root;
        }

        static Material Light(string name, Color deep, Color bright, Color rim, float alpha, float rimStrength)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, "Echo/Memory", $"{Folder}/Materials");
            material.SetColor("_Deep", deep);
            material.SetColor("_Bright", bright);
            material.SetColor("_Rim", rim);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_RimStrength", rimStrength);
            return material;
        }
    }
}
