using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Imports all painted Blender TravelCard road maps into Assets/Echo/Art/UI/Travel/ and updates all seven
    /// StageTravelConfig assets under Assets/Echo/Config/. Run with -executeMethod Echo.Editor.TravelCardBuilder.BuildAll.
    /// </summary>
    public static class TravelCardBuilder
    {
        public static readonly (string ConfigPath, string StageFolder, string Title)[] AllCards =
        {
            ("Assets/Echo/Config/WarFrontTravel.asset", "", "The First War Front"),
            ("Assets/Echo/Config/SaltPansTravel.asset", "SaltPans/", "The Salt Pans"),
            ("Assets/Echo/Config/HighmarchTravel.asset", "Highmarch/", "Highmarch Road"),
            ("Assets/Echo/Config/BuriedPassTravel.asset", "BuriedPass/", "The Buried Pass"),
            ("Assets/Echo/Config/AshforgeTravel.asset", "Ashforge/", "Ashforge"),
            ("Assets/Echo/Config/FenlightTravel.asset", "Fenlight/", "Fenlight"),
            ("Assets/Echo/Config/GreenwoodTravel.asset", "Greenwood/", "Greenwood"),
        };

        [MenuItem("Echo/Build Travel Cards")]
        public static void BuildAll()
        {
            int built = 0;
            foreach ((string configPath, string stageFolder, string title) in AllCards)
            {
                StageTravelConfig config = WarFrontSceneBuilder.TravelConfig(configPath, stageFolder, title);
                if (config != null && config.Picture != null && config.Path != null && config.Path.Length > 0)
                {
                    built++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Echo] Built/updated {built}/{AllCards.Length} stage travel cards.");
        }

        [MenuItem("Echo/Rebuild Updated Campaign Scenes")]
        public static void RebuildCampaignScenes()
        {
            AudioLibraryBuilder.Build();
            BuildAll();
            AwakeningSceneBuilder.Build();
            WarFrontSceneBuilder.Build();
            SaltPansSceneBuilder.Build();
            HighmarchSceneBuilder.Build();
            BuriedPassSceneBuilder.Build();
            AshforgeSceneBuilder.Build();
            FenlightSceneBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] Rebuilt all 7 updated campaign scenes cleanly.");
        }
    }
}
