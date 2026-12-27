using System.Collections.Generic;
using System.Linq;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the stage's numbers and the upgrades tell: who won, whose boss it was, and what an upgrade does.</summary>
    public class StatsAndUpgradePageTests
    {
        GameObject _canvas;

        [SetUp]
        public void SetUp() => _canvas = new GameObject("Canvas", typeof(RectTransform));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        static StageStats Two()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);
            return stats;
        }

        StageSummaryPanel Page(StageStats stats)
        {
            StageSummaryPanel panel = StageSummaryPanel.Build(_canvas.transform, stats.Snapshot(), null);
            panel.ShowStage(new StageTally { Scene = SceneNames.SaltPans, Level = 1 }, new List<int>());
            return panel;
        }

        static int Count(StageSummaryPanel panel, string name) => panel.GetComponentsInChildren<Transform>(true).Count(part => part.name == name);

        [Test]
        public void WhoeverWonMoreRows_HasTheWreath_AndInADrawBothHaveOne()
        {
            StageStats stats = Two();
            StageSummaryPanel draw = Page(stats);
            Assert.That(Count(draw, "Wreath"), Is.EqualTo(2));

            stats.RecordParry(1);
            StageSummaryPanel won = Page(stats);
            Assert.That(won.Comparison.Winner, Is.EqualTo(1));
            Assert.That(won.Comparison.Won(1), Is.EqualTo(1));
            Transform wreath = won.GetComponentsInChildren<Transform>(true).Single(part => part.name == "Wreath");
            Assert.That(wreath.parent.name, Is.EqualTo("Guard 2"));
        }

        [Test]
        public void EveryBoss_HasAPictureOfItsOwn_ForWhoGaveTheLastBlow()
        {
            BossSigns signs = BossSigns.Load();
            Assert.That(signs, Is.Not.Null, "Run the interface kit builder.");
            Assert.That(signs.Cross, Is.Not.Null);
            string[] scenes =
            {
                SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.BuriedPass,
                SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.LostValley, SceneNames.OldCapital,
            };
            Assert.That(scenes.Select(signs.Of), Has.None.Null);
            Assert.That(scenes.Select(signs.Of), Is.Unique);

            StageStats stats = Two();
            stats.RecordDamageDone(0, 10f, defeated: true, boss: true);
            Transform cross = Page(stats).GetComponentsInChildren<Transform>(true).Single(part => part.name == "Cross");
            Assert.That(cross.parent.parent.name, Is.EqualTo("Guard 1"));
        }

        [Test]
        public void TheGuards_HaveADyeForEveryPicture()
        {
            var figures = Resources.Load<GuardFigures>("GuardFigures");
            Assert.That(figures.IsReady, Is.True, "Run the interface kit builder.");
            Assert.That(figures.Dyes, Has.None.Null);
            RoadDye road = RoadDye.Load();
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<World.StageTravelConfig>("Assets/Echo/Config/WarFrontTravel.asset");
            Assert.That(road.Running.Length, Is.EqualTo(config.Runner.Length));
            Assert.That(road.Standing.Length, Is.EqualTo(config.Standing.Length));
        }

        [Test]
        public void AnUpgrade_SaysWhatItGivesNow_AndWhatOnceMore()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            Assert.That(UpgradeWords.Gives(UpgradeKind.SwordDamage, 1, config), Is.EqualTo("+15%"));
            Assert.That(UpgradeWords.Gives(UpgradeKind.SwordDamage, 2, config), Is.EqualTo("+30%"));
            Assert.That(UpgradeWords.Gives(UpgradeKind.ParryWindow, 1, config), Is.EqualTo("+0.015 s"));
            Assert.That(UpgradeWords.Gives(UpgradeKind.ParryWindow, 2, config), Is.EqualTo("+0.03 s"));
            Assert.That(UpgradeWords.Gives(UpgradeKind.EchoCharge, 2, config), Is.EqualTo("+2"));
            foreach (UpgradeKind kind in PlayerUpgrades.All)
            {
                Assert.That(UpgradeWords.What(kind), Is.Not.EqualTo(kind.ToString()), "In words.");
                Assert.That(UpgradeWords.Gives(kind, 1, config), Is.Not.Empty);
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void TheRing_GoesOverTheGrid_AndNotOffIt()
        {
            Assert.That(GridWalk.Step(0, Vector2Int.right, 3, 9), Is.EqualTo(1));
            Assert.That(GridWalk.Step(1, Vector2Int.down, 3, 9), Is.EqualTo(4));
            Assert.That(GridWalk.Step(4, Vector2Int.up, 3, 9), Is.EqualTo(1));
            Assert.That(GridWalk.Step(0, Vector2Int.left, 3, 9), Is.EqualTo(0));
            Assert.That(GridWalk.Step(8, Vector2Int.down, 3, 9), Is.EqualTo(8));
            Assert.That(GridWalk.Step(5, Vector2Int.down, 3, 8), Is.EqualTo(7), "The last row may be short.");
        }

        [Test]
        public void AStickHeldAside_StepsOnce_ThenWaits_ThenGoesOn()
        {
            var stick = new StickSteps();
            Assert.That(stick.Tick(new Vector2(0.4f, 0f), 0.02f), Is.EqualTo(Vector2Int.zero));
            Assert.That(stick.Tick(new Vector2(1f, 0.2f), 0.02f), Is.EqualTo(Vector2Int.right));
            Assert.That(stick.Tick(new Vector2(0.5f, 0f), 0.02f), Is.EqualTo(Vector2Int.zero), "Still held.");
            Assert.That(stick.Tick(new Vector2(1f, 0f), 0.5f), Is.EqualTo(Vector2Int.right));
            Assert.That(stick.Tick(Vector2.zero, 0.02f), Is.EqualTo(Vector2Int.zero));
            Assert.That(stick.Tick(new Vector2(0f, -1f), 0.02f), Is.EqualTo(Vector2Int.down));
        }
    }
}
