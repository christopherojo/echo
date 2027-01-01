using Echo.Menus;
using Echo.Progression;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>Three stages have come between the others, and the Tangled Mile later still. Whoever was on the way before goes on where they stood, and keeps what was open to them.</summary>
    public class SavesBeforeTheGuardsTests
    {
        static JourneySaveData Old(string scene, int furthest, string more = "") =>
            JourneySaveData.FromJson($"{{\"Version\":5,\"CurrentStageScene\":\"{scene}\",\"FurthestStageIndex\":{furthest}{more}}}");

        [TestCase(SceneNames.Highmarch, 4, SceneNames.MusterGround)]
        [TestCase(SceneNames.BuriedPass, 5, SceneNames.TangledMile)]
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
            Assert.That(save.StagesMet, Has.No.Member(SceneNames.TangledMile));
        }

        /// <summary>Saves of the time with the three guards, but without the Tangled Mile (version 6).</summary>
        [TestCase(SceneNames.Awakening, 0, SceneNames.WarFront)]
        [TestCase(SceneNames.MusterGround, 5, SceneNames.BuriedPass)]
        [TestCase(SceneNames.BuriedPass, 6, SceneNames.TangledMile)]
        [TestCase(SceneNames.Ashforge, 7, SceneNames.LastSpan)]
        [TestCase(SceneNames.LastSpan, 8, SceneNames.Fenlight)]
        [TestCase(SceneNames.FenFerry, 10, SceneNames.LostValley)]
        [TestCase(SceneNames.OldCapital, 12, null)]
        public void ASaveWithoutTheMile_GoesOnInItsStage_AndNothingBeyondItOpens(string scene, int furthest, string next)
        {
            JourneySaveData save = JourneySaveData.FromJson($"{{\"Version\":6,\"CurrentStageScene\":\"{scene}\",\"FurthestStageIndex\":{furthest}}}");
            Assert.That(save.Version, Is.EqualTo(JourneySaveData.CurrentVersion));
            Assert.That(save.CurrentStageScene, Is.EqualTo(scene));
            Assert.That(save.FurthestStageIndex, Is.EqualTo(JourneySaveData.StageIndexFor(scene)));
            Assert.That(save.HasReached(scene), Is.True);
            if (next != null)
            {
                Assert.That(save.HasReached(next), Is.False, "What comes after it has still to be reached.");
            }

            JourneySaveData again = JourneySaveData.FromJson(save.ToJson());
            Assert.That(again.FurthestStageIndex, Is.EqualTo(save.FurthestStageIndex), "Only brought over once.");
        }

        [Test]
        public void WhoeverIsBeyondTheMile_FindsItOpen_ButWasNeverThere()
        {
            JourneySaveData save = JourneySaveData.FromJson("{\"Version\":6,\"CurrentStageScene\":\"Fenlight\",\"FurthestStageIndex\":9,\"StagesMet\":[\"Awakening\",\"BuriedPass\",\"Ashforge\",\"Fenlight\"]}");
            Assert.That(save.HasReached(SceneNames.TangledMile), Is.True);
            Assert.That(save.StagesMet, Has.No.Member(SceneNames.TangledMile));
        }

        [Test]
        public void TheMile_LiesBetweenThePassAndAshforge()
        {
            int mile = JourneySaveData.StageIndexFor(SceneNames.TangledMile);
            Assert.That(JourneySaveData.CampaignStages[mile - 1], Is.EqualTo(SceneNames.BuriedPass));
            Assert.That(JourneySaveData.CampaignStages[mile + 1], Is.EqualTo(SceneNames.Ashforge));
        }
    }
}
