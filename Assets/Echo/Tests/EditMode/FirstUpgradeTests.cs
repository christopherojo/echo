using Echo.Tutorial;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>N323: from level 0 to the first choice.</summary>
    public class FirstUpgradeTests
    {
        [Test]
        public void EachLesson_GivesOnce_AndOnlyUntilTheFirstLevel()
        {
            var lesson = new FirstUpgradeState();
            Assert.That(lesson.Learn(0, level: 0), Is.True);
            Assert.That(lesson.Learn(0, level: 0), Is.False);
            Assert.That(lesson.Learn(5, level: 0), Is.True);
            Assert.That(lesson.Learn(3, level: 1), Is.False, "They have it already.");

            var again = new FirstUpgradeState();
            again.SetDone(lesson.Done);
            Assert.That(again.IsOpen, Is.False);
            Assert.That(again.Learn(5, level: 0), Is.False, "Given before the checkpoint.");
            Assert.That(again.Learn(1, level: 0), Is.True);
        }

        [Test]
        public void TheGate_SendsWhatIsMissing_AndAgainOnlyIfItNeverArrives()
        {
            var lesson = new FirstUpgradeState();
            Assert.That(lesson.Sends(0.1f, near: false, level: 0), Is.False);
            Assert.That(lesson.Sends(0.1f, near: true, level: 0), Is.True);
            Assert.That(lesson.Sends(0.1f, near: true, level: 0), Is.False, "It flies.");
            Assert.That(lesson.Sends(FirstUpgradeState.Patience, near: true, level: 0), Is.True);
            Assert.That(lesson.Sends(FirstUpgradeState.Patience, near: true, level: 1), Is.False);
        }

        [Test]
        public void TheGate_WaitsForEverybody_OpensOnce_AndStaysOpen()
        {
            var lesson = new FirstUpgradeState();
            Assert.That(lesson.Opens(players: 2, level: 0, due: 0), Is.False, "Nobody has anything to choose yet.");
            Assert.That(lesson.Opens(2, 1, 2), Is.False);
            Assert.That(lesson.Opens(2, 1, 1), Is.False, "One of them still has to.");
            Assert.That(lesson.Opens(0, 1, 0), Is.False);
            Assert.That(lesson.Opens(2, 1, 0), Is.True);
            Assert.That(lesson.Opens(2, 1, 0), Is.False);
            Assert.That(lesson.IsOpen, Is.True, "Also if somebody joins later who hasn't.");
            Assert.That(lesson.Sends(9f, true, 0), Is.False);
            Assert.That(lesson.Learn(2, 0), Is.False);

            var again = new FirstUpgradeState();
            again.SetDone(lesson.Done);
            Assert.That(again.IsOpen, Is.True);
        }

        [Test]
        public void TheSixLessons_AreEnoughForTheFirstLevel()
        {
            var tutorial = UnityEditor.AssetDatabase.LoadAssetAtPath<TutorialConfig>("Assets/Echo/Config/Tutorial.asset");
            var levels = UnityEditor.AssetDatabase.LoadAssetAtPath<Echo.Progression.ProgressionConfig>("Assets/Echo/Config/Progression.asset");
            Assert.That(tutorial.LessonMemory * 6, Is.GreaterThanOrEqualTo(levels.FirstLevelMemory));
            Assert.That(tutorial.LessonMemory * 4, Is.LessThan(levels.FirstLevelMemory), "Not before the lessons are nearly over.");
        }
    }
}
