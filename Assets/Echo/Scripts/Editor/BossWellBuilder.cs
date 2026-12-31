using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// The well before every boss (Resources/BossWell): the bowl of the first lessons, the green light of life, and flasks round it.
    /// Run with -executeMethod Echo.Editor.BossWellBuilder.Build; no stage has to be built again for it.
    /// </summary>
    public static class BossWellBuilder
    {
        const string Path = "Assets/Echo/Resources/BossWell.prefab";
        const string Bowl = "Assets/Echo/Art/Environments/AwakeningLessons";

        [MenuItem("Echo/Build Boss Well")]
        public static void Build()
        {
            Transform well = new GameObject("BossWell").transform;
            MillToSaltcoastBuilder.Place("TL_Basin", well, Vector3.zero, 0f, Bowl);
            var body = well.gameObject.AddComponent<BoxCollider>();
            body.size = new Vector3(1f, 0.9f, 1f);
            body.center = Vector3.up * 0.45f;

            Transform orb = Child("Life", well, Vector3.up * 1.3f);
            Material green = ArenaSceneBuilder.GlowMaterial("BasinLife", new Color(0.42f, 0.96f, 0.62f), 0.95f);
            foreach ((Vector3 at, float wide) in new[] { (Vector3.zero, 0.46f), (new Vector3(0.34f, 0.14f, 0f), 0.15f), (new Vector3(-0.2f, -0.08f, 0.31f), 0.18f), (new Vector3(-0.15f, 0.24f, -0.3f), 0.13f) })
            {
                Part(PrimitiveType.Sphere, orb, green, at, Vector3.one * wide, Quaternion.identity);
            }

            // The same golden crystals that enemies leave: a drink for the flask.
            Transform flasks = Child("Flasks", orb, Vector3.zero);
            Material gold = ArenaSceneBuilder.GlowMaterial("WellFlask", new Color(1f, 0.86f, 0.42f), 1f);
            for (int i = 0; i < 2; i++)
            {
                Part(PrimitiveType.Cube, flasks, gold, Quaternion.Euler(0f, i * 180f, 0f) * new Vector3(0.62f, 0.05f, 0f), new Vector3(0.17f, 0.27f, 0.17f), Quaternion.Euler(22f, 45f, 22f));
            }

            // The water is painted into the bowl. A well that gives nothing has this dark floor over it.
            GameObject dry = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Dry", well, ArenaSceneBuilder.LoadOrCreateMaterial("DryWell", new Color(0.23f, 0.2f, 0.25f)));
            dry.transform.localPosition = Vector3.up * 0.85f;
            dry.transform.localScale = new Vector3(0.81f, 0.007f, 0.81f);
            dry.SetActive(false);

            var lamp = orb.gameObject.AddComponent<SmallLight>();
            FenlightSceneBuilder.Set(lamp, ("_color", new Color(0.55f, 1.4f, 0.8f)), ("_reach", 6f));
            var made = well.gameObject.AddComponent<BossWell>();
            FenlightSceneBuilder.Set(made, ("_orb", orb), ("_flasks", flasks), ("_light", lamp), ("_dry", dry));
            PrefabUtility.SaveAsPrefabAsset(well.gameObject, Path);
            Object.DestroyImmediate(well.gameObject);
            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] Boss well ready.");
        }

        static Transform Child(string name, Transform parent, Vector3 at)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        static void Part(PrimitiveType shape, Transform parent, Material material, Vector3 at, Vector3 size, Quaternion turn)
        {
            GameObject part = ArenaSceneBuilder.CreateVisual(shape, "Part", parent, material);
            part.transform.localPosition = at;
            part.transform.localRotation = turn;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
