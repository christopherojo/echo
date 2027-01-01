using System.Linq;
using Echo.Bosses;
using Echo.Editor;
using Echo.Level;
using Echo.Menus;
using Echo.Progression;
using Echo.Story;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>The three stages between two others that are kept by a guard who has a clasp of the crown and no piece of its band: how they hang in the journey.</summary>
    public class GuardStagesTests
    {
        [Test]
        public void TheWaysOut_FollowTheListOfStages()
        {
            string[] stages = LevelsPanel.Stages.Select(stage => stage.Scene).ToArray();
            for (int i = 0; i < stages.Length; i++)
            {
                Assert.That(JourneyBuilder.After(stages[i]), Is.EqualTo(i + 1 < stages.Length ? stages[i + 1] : ""), stages[i]);
            }

            Assert.That(StageCollectiblesCatalog.CampaignStages.Select(stage => stage.StageScene), Is.EqualTo(stages));
        }

        [TestCase(SceneNames.Highmarch, SceneNames.MusterGround, SceneNames.BuriedPass)]
        [TestCase(SceneNames.BuriedPass, SceneNames.TangledMile, SceneNames.Ashforge)]
        [TestCase(SceneNames.Ashforge, SceneNames.LastSpan, SceneNames.Fenlight)]
        [TestCase(SceneNames.Fenlight, SceneNames.FenFerry, SceneNames.LostValley)]
        public void AGuardsStage_LiesBetweenItsTwoLands(string before, string stage, string after)
        {
            Assert.That(JourneyBuilder.After(before), Is.EqualTo(stage));
            Assert.That(JourneyBuilder.After(stage), Is.EqualTo(after));
        }

        [Test]
        public void TheBosses_AreListedAlongTheJourney()
        {
            string[] stages = LevelsPanel.Stages.Select(stage => stage.Scene).ToArray();
            Assert.That(BossStart.All.Select(boss => System.Array.IndexOf(stages, boss.Scene)), Is.Ordered);
            Assert.That(BossStart.All.Select(boss => boss.Scene).Distinct().Count(), Is.EqualTo(stages.Length - 2), "Highmarch's road and the Tangled Mile have none.");
        }

        /// <summary>No page is better than a wrong one, but a page that is there is shown.</summary>
        [Test]
        public void TheStagesWithoutAPage_AreExactlyTheUndrawnOnes()
        {
            // A page of the end that is built but still called undrawn would never be in the list of the comics.
            string[] undrawn = LevelsPanel.Stages.Select(stage => stage.Scene).Concat(Endings.All.SelectMany(ending => new[] { ending.Page, ending.Then })).Where(page => page != null).Where(scene => Resources.Load<StoryPageLink>($"Story/{scene}") == null).ToArray();
            Assert.That(StoryPageLink.NotDrawnYet, Is.EquivalentTo(undrawn));
            Assert.That(StoryPageLink.IsTold(SceneNames.BuriedPass), Is.True);
            Assert.That(StoryPageLink.IsTold(SceneNames.MusterGround), Is.True);
        }

        /// <summary>Its guard's checkpoint lies before the fight; behind it the way is shut until they are beaten, and leads on.</summary>
        [TestCase(SceneNames.MusterGround, "Drum Captain", 1)]
        [TestCase(SceneNames.LastSpan, "Cablewright", 3)]
        [TestCase(SceneNames.FenFerry, "Ferry Warden", 1)]
        public void AGuardsStage_HasAFireBeforeTheFight_AndAWayOnBehindIt(string stage, string boss, int fires)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Echo/Scenes/{stage}.unity", OpenSceneMode.Additive);
            try
            {
                T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
                BossStart start = BossStart.All.Single(one => one.Title == boss);
                Assert.That(start.Scene, Is.EqualTo(stage));

                Checkpoint[] all = All<Checkpoint>();
                Assert.That(all.Select(one => one.Order), Is.EquivalentTo(Enumerable.Range(1, fires)), $"Run {stage}SceneBuilder.");
                Checkpoint last = all.Single(one => one.Order == start.Order);
                Vector3 off = last.transform.position - start.Place;
                Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(2f), "The list of bosses begins at the last fire.");

                StageExit exit = All<StageExit>().Single();
                Assert.That(exit.NextScene, Is.EqualTo(JourneyBuilder.After(stage)), $"Run {stage}SceneBuilder.");
                var way = new SerializedObject(exit);
                Assert.That(way.FindProperty("_guard").objectReferenceValue, Is.SameAs(All<BossGround>().Single()));
                Assert.That(way.FindProperty("_config").objectReferenceValue, Is.Not.Null);
                Assert.That(exit.IsOpen, Is.False, "Shut until the guard is beaten.");

                OnwardLight light = All<OnwardLight>().Single();
                Assert.That(new SerializedObject(light).FindProperty("_exit").objectReferenceValue, Is.SameAs(exit));
                Assert.That(way.FindProperty("_area").rectValue.Contains(new Vector2(light.To.x, light.To.z)), Is.True, "The light flies into the way out.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }
    }
}
