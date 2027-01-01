using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Menus;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Brings in the small things of <c>Art/Blender/Claude/ThingsToFind</c> with their drawings and puts them into
    /// <see cref="ThingsToFindConfig"/>. The stages put them out themselves (<see cref="LostParcels"/>), so no scene has to be
    /// built for it. Run with -executeMethod Echo.Editor.ThingsToFindBuilder.Build.
    /// </summary>
    public static class ThingsToFindBuilder
    {
        const string Source = "Art/Blender/Claude/ThingsToFind";

        /// <summary>The couriers' seals were modelled with their road.</summary>
        const string MileSource = "Art/Blender/Claude/TangledMileLand/FBX";
        const string Folder = "Assets/Echo/Art/ThingsToFind";
        const string Pictures = "Assets/Echo/Art/UI/ThingsToFind";
        const string ConfigPath = "Assets/Echo/Resources/ThingsToFind.asset";
        const string CreditsPath = "Assets/Echo/Resources/Credits.asset";

        static readonly (string scene, string model, string picture, string color, bool rings)[] Stages =
        {
            (SceneNames.Awakening, "TF_Whirligig", "whirligig", "f0695c", false),
            (SceneNames.WarFront, "TF_Boat", "boat", "6fb3dc", false),
            (SceneNames.SaltPans, "TF_Float", "float", "6fd8cf", false),
            (SceneNames.Greenwood, "TF_Owl", "owl", "d99a5c", false),
            (SceneNames.Highmarch, "TF_Parcel", "parcel", "e0586a", false),
            (SceneNames.BuriedPass, "TF_Bell", "bell", "f2c766", true),
            (SceneNames.TangledMile, "TM_CourierSeal", "seal", "b9a6f2", false),
            (SceneNames.Ashforge, "TF_Salamander", "salamander", "ff9a4a", false),
            (SceneNames.Fenlight, "TF_Jar", "jar", "dff58a", false),
            (SceneNames.LostValley, "TF_Kite", "kite", "f4806f", false),
            (SceneNames.OldCapital, "TF_Knight", "knight", "f3e6c8", false),
            (SceneNames.LastSpan, "TF_Pulley", "pulley", "8fd0b0", false),
        };

        [MenuItem("Echo/Build Things To Find")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            ArenaSceneBuilder.EnsureFolder(Pictures);
            Material painted = MillToSaltcoastBuilder.PaintedMaterial("TF_painted", outlined: true, Folder);
            painted.enableInstancing = true;
            var materials = new Dictionary<string, Material> { ["TF_painted"] = painted, ["TM_painted"] = painted };
            GameObject Model(string name)
            {
                string path = $"{Folder}/{name}.fbx";
                MillToSaltcoastBuilder.ImportModel(name.StartsWith("TM_") ? $"{MileSource}/{name}.fbx" : $"{Source}/FBX/{name}.fbx", path, materials);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }

            var config = ArenaSceneBuilder.LoadOrCreateAsset<ThingsToFindConfig>(ConfigPath);
            config.Stages = Stages.Select(stage => new StageFindLook
            {
                Scene = stage.scene,
                Model = Model(stage.model),
                Picture = Picture(stage.picture),
                Color = ColorUtility.TryParseHtmlString("#" + stage.color, out Color color) ? color : Color.white,
                Rings = stage.rings,
            }).ToArray();
            config.Box = Model("TF_Box");
            config.Star = Model("TF_Star");
            config.Chips = ArenaSceneBuilder.DebrisMaterial();
            config.StarFull = Picture("star");
            config.StarOpen = Picture("star_open");
            config.LastBlow = Picture("last");
            config.Found = Picture("found");
            config.Streak = Picture("streak");
            config.Wreath = Picture("wreath");
            EditorUtility.SetDirty(config);

            // The text of the credits is edited in the asset; only made here if it isn't there.
            ArenaSceneBuilder.LoadOrCreateAsset<CreditsConfig>(CreditsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Things to find ready: {config.Stages.Count(stage => stage.Model != null)} stages.");
        }

        static Sprite Picture(string name)
        {
            string from = $"{Source}/glyphs/{name}.png";
            if (!File.Exists(from))
            {
                Debug.LogWarning($"[Echo] {from} is missing; that drawing stays empty.");
                return null;
            }

            string path = $"{Pictures}/{name}.png";
            InterfaceKitBuilder.ImportPicture(from, path, 2048, crisp: true, sprite: true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
