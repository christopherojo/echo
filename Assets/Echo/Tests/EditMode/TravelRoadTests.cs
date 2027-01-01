using System.IO;
using Echo.Menus;
using Echo.Progression;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The painted roads between the stages, as the game has them: each has its own picture, and both runners stay on it.</summary>
    public class TravelRoadTests
    {
        [Test]
        public void TheStageLeftBehind_HasItsStarOverTheRoad_LitOnlyWithEverythingFound()
        {
            string path = Path.Combine(Path.GetTempPath(), $"echo-road-test-{System.Guid.NewGuid():N}.json");
            JourneySave.CustomPath = path;
            JourneySave.ResetCache();
            var parent = new GameObject("Way", typeof(RectTransform));
            try
            {
                var config = AssetDatabase.LoadAssetAtPath<StageTravelConfig>($"Assets/Echo/Config/{SceneNames.Highmarch}Travel.asset");
                var party = new[] { Color.white };
                Transform Star(TravelRoad road, string name)
                {
                    foreach (Transform child in road.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name == name)
                        {
                            return child;
                        }
                    }

                    return null;
                }

                TravelRoad first = TravelRoad.Create(parent.transform, config, party, SceneNames.Greenwood);
                Assert.That(Star(first, "Star To Come"), Is.Not.Null, "Something is still there to find.");
                for (int i = 0; i < StageCollectiblesCatalog.ForStage(SceneNames.Greenwood).ExpectedCount; i++)
                {
                    JourneySave.RecordHareCaught(StageStars.IdOf(SceneNames.Greenwood, i));
                }

                TravelRoad second = TravelRoad.Create(parent.transform, config, party, SceneNames.Greenwood);
                Assert.That(Star(second, "Star"), Is.Not.Null);
                Assert.That(TravelRoad.Create(parent.transform, config, party).HasStar, Is.False, "From the title there is no stage behind them.");
            }
            finally
            {
                Object.DestroyImmediate(parent);
                JourneySave.CustomPath = null;
                JourneySave.ResetCache();
                File.Delete(path);
            }
        }

        /// <summary>Until theirs is painted their page is dark: no other land's road is shown for it.</summary>
        [Test]
        public void ARoadNobodyHasPainted_IsDark([Values(SceneNames.MusterGround, SceneNames.TangledMile, SceneNames.LastSpan, SceneNames.FenFerry)] string stage)
        {
            var road = AssetDatabase.LoadAssetAtPath<StageTravelConfig>($"Assets/Echo/Config/{stage}Travel.asset");
            Assert.That(road, Is.Not.Null, "Run the Journey builder.");
            if (road.Picture != null)
            {
                Assert.That(AssetDatabase.GetAssetPath(road.Picture), Is.EqualTo($"Assets/Echo/Art/UI/Travel/{stage}/road.png"));
                return;
            }

            var parent = new GameObject("Way", typeof(RectTransform));
            try
            {
                Assert.That(TravelRoad.Create(parent.transform, road, new[] { Color.white, Color.white }), Is.Not.Null, "The page is there all the same.");
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void EveryRoad_HasItsOwnPicture_AndTheRunnersStayOnIt(
            [Values(SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.Highmarch, SceneNames.BuriedPass,
                SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.LostValley, SceneNames.OldCapital,
                SceneNames.MusterGround, SceneNames.LastSpan, SceneNames.FenFerry)] string stage)
        {
            var road = AssetDatabase.LoadAssetAtPath<StageTravelConfig>($"Assets/Echo/Config/{stage}Travel.asset");
            Assert.That(road, Is.Not.Null, "Run the Journey builder.");
            string folder = stage == SceneNames.WarFront ? "Travel" : $"Travel/{stage}";
            Assert.That(AssetDatabase.GetAssetPath(road.Picture), Is.EqualTo($"Assets/Echo/Art/UI/{folder}/road.png"));

            for (int place = 0; place < 2; place++)
            {
                Vector3 before = road.RunAt(0f, place, 2);
                for (float t = 0f; t <= road.CardTime; t += 0.1f)
                {
                    Vector3 at = road.RunAt(t, place, 2);
                    Assert.That(at.x, Is.InRange(before.x - 1e-4f, 0.65f), "From the land they leave, on the left, toward the new one.");
                    Assert.That(at.y, Is.InRange(0.1f, 0.5f), "On the ground, not in the sky.");
                    Assert.That(at.z, Is.InRange(0.04f, 0.1f), "Small in a wide land.");
                    before = at;
                }

                Assert.That(before.x - road.RunAt(0f, place, 2).x, Is.GreaterThan(0.06f), "They get somewhere.");
            }
        }
    }
}
