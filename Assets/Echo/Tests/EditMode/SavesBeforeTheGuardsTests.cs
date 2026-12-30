using Echo.Menus;
using Echo.Progression;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>Three stages have come between the others. Whoever was on the way before goes on where they stood, and keeps what was open to them.</summary>
    public class SavesBeforeTheGuardsTests
    {
        static JourneySaveData Old(string scene, int furthest, string more = "") =>
            JourneySaveData.FromJson($"{{\"Version\":5,\"CurrentStageScene\":\"{scene}\",\"FurthestStageIndex\":{furthest}{more}}}");

        [TestCase(SceneNames.Highmarch, 4, SceneNames.MusterGround)]
        [TestCase(SceneNames.BuriedPass, 5, SceneNames.Ashforge)]
        [TestCase(SceneNames.Ashforge, 6, SceneNames.LastSpan)]
        [TestCase(SceneNames.Fenlight, 7, SceneNames.FenFerry)]
        [TestCase(SceneNames.LostValley, 8, SceneNames.OldCapital)]
        public void AnOldSave_GoesOnInItsStage_AndNothingBeyondItOpens(string scene, int furthest, string next)
        {
            JourneySaveData save = Old(scene, furthest);
            Assert.That(save.Version, Is.EqualTo(JourneySaveData.CurrentVersion));
            Assert.That(save.CurrentStageScene, Is.EqualTo(scene));
            Assert.That(save.HasActiveRun, Is.True);
            Assert.That(save.HasReached(scene), Is.True);
            Assert.That(save.HasReached(next), Is.False, "What comes after it has still to be reached.");
        }

        [Test]
        public void WhoeverHadBeenFurther_StillHasThoseStages_AndTheGuardsBeforeThem()
        {
            // Playing Greenwood again after the Lost Valley.
            JourneySaveData save = Old(SceneNames.Greenwood, 8);
            Assert.That(save.HasReached(SceneNames.LostValley), Is.True);
            Assert.That(save.HasReached(SceneNames.MusterGround), Is.True);
            Assert.That(save.HasReached(SceneNames.OldCapital), Is.False);
        }

        [Test]
        public void TheOldSave_IsOnlyBroughtOverOnce()
        {
            JourneySaveData save = Old(SceneNames.Fenlight, 7, ",\"SharedLevel\":9");
            JourneySaveData again = JourneySaveData.FromJson(save.ToJson());
            Assert.That(again.FurthestStageIndex, Is.EqualTo(save.FurthestStageIndex));
            Assert.That(again.SharedLevel, Is.EqualTo(9));
            Assert.That(again.CurrentStageScene, Is.EqualTo(SceneNames.Fenlight));
        }

        [Test]
        public void ASaveWithoutItsStages_HasNotMetTheGuards()
        {
            JourneySaveData save = JourneySaveData.FromJson("{\"Version\":3,\"CurrentStageScene\":\"LostValley\",\"FurthestStageIndex\":8}");
            Assert.That(save.StagesMet, Has.Member(SceneNames.Fenlight));
            Assert.That(save.StagesMet, Has.No.Member(SceneNames.FenFerry));
            Assert.That(save.StagesMet, Has.No.Member(SceneNames.MusterGround));
        }
    }
}
