using Echo.Combat;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How much heals the players: what falls from enemies, what lies in crates, and what the lantern friend gives.</summary>
    public class LuckTests
    {
        [Test]
        public void HealthFromEnemies_IsRare_MoreForTheWounded_AndNeverForNone()
        {
            var config = ScriptableObject.CreateInstance<EchoFlaskConfig>();
            float well = config.HealthOrbChance(1f, false, false, 1f);
            float hurt = config.HealthOrbChance(0.2f, false, false, 1f);
            Assert.That(well, Is.LessThanOrEqualTo(0.15f), "The owner was never at low health (N282).");
            Assert.That(hurt, Is.GreaterThan(well).And.LessThan(0.4f));
            Assert.That(config.HealthOrbChance(1f, true, false, 1f), Is.GreaterThan(well).And.LessThan(1f), "A heavy one, more often; no longer always.");
            Assert.That(config.HealthOrbChance(1f, false, true, 1f), Is.EqualTo(1f), "A boss always.");
            Assert.That(config.HealthOrbChance(0.1f, true, true, 0f), Is.Zero);
            Assert.That(config.HealthOrbChance(1f, false, false, 2.5f), Is.EqualTo(well * 2.5f).Within(0.001f));
            Assert.That(config.FlaskChance(false, false, 2.5f), Is.Zero);
            Assert.That(config.FlaskChance(true, false, 0f), Is.Zero);
            Assert.That(config.FlaskChance(false, true, 0f), Is.EqualTo(1f), "What a boss leaves belongs to the way.");
            Object.DestroyImmediate(config);
        }

        [Test]
        public void BothCanBeChosen_AndAreKept()
        {
            var settings = new GameSettings();
            Assert.That(settings.HealthShare, Is.EqualTo(1f));
            Assert.That(settings.CrateInterval, Is.EqualTo(BreakableCrateLoot.DropInterval));
            for (int i = 0; i < 6; i++)
            {
                settings.StepHealthFromFoes(-1);
                settings.StepCrateLuck(1);
            }

            Assert.That(settings.HealthShare, Is.Zero, "It stops at none.");
            GameSettings loaded = GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.HealthLabel, Is.EqualTo("None"));
            Assert.That(loaded.CrateLabel, Is.EqualTo("Very often"));
            Assert.That(GameSettings.FromJson("{\"HealthFromFoes\":9,\"CrateLuck\":-3}").HealthLabel, Is.EqualTo("Plenty"));
            Assert.That(GameSettings.FromJson("{}").HealthShare, Is.EqualTo(1f), "Older files.");
        }

        [Test]
        public void Crates_GiveAsOftenAsChosen()
        {
            BreakableCrateLoot.Reset();
            int found = 0;
            for (int i = 0; i < 24; i++)
            {
                found += BreakableCrateLoot.RollNext(0.99f, 8) != CrateLootKind.None ? 1 : 0;
            }

            Assert.That(found, Is.EqualTo(3));
            Assert.That(BreakableCrateLoot.RollNext(0.1f, 8), Is.Not.EqualTo(CrateLootKind.None));
            BreakableCrateLoot.Reset();
        }

        [Test]
        public void TheLamp_GivesEachTheirShare_AndKeepsWhatTheyDontNeedYet()
        {
            var gift = new LampGift(2, 15f);
            Assert.That(gift.Take(0, 0f), Is.Zero, "Not hurt.");
            Assert.That(gift.Take(0, 4f), Is.Zero, "A scratch.");
            Assert.That(gift.Take(0, 11f), Is.EqualTo(11f));
            Assert.That(gift.Take(0, 80f), Is.EqualTo(4f), "The rest of it.");
            Assert.That(gift.Take(0, 80f), Is.Zero);
            Assert.That(gift.Take(1, 80f), Is.EqualTo(15f), "Their partner has their own.");
            gift.Return(1, 15f);
            Assert.That(gift.LeftFor(1), Is.EqualTo(15f));
            gift.Finish();
            Assert.That(gift.Take(1, 80f), Is.Zero);
        }

        [Test]
        public void TheLamp_HealsInSomeKingdoms_NeverInTwoInARow_NorWhereHisOtherHelpDoes()
        {
            string[] way = { SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.Highmarch, SceneNames.BuriedPass, SceneNames.Ashforge, SceneNames.Fenlight };
            // The shrine, the pot over the fire, the drifts of snow.
            string[] others = { SceneNames.Awakening, SceneNames.Greenwood, SceneNames.BuriedPass };
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<LamplighterConfig>("Assets/Echo/Config/Lamplighter.asset");
            Assert.That(config.Gift, Is.EqualTo(15f));
            Assert.That(config.LampHeals, Is.Not.Empty.And.SubsetOf(way));
            foreach (string scene in config.LampHeals)
            {
                Assert.That(others, Has.No.Member(scene));
                int next = System.Array.IndexOf(way, scene) + 1;
                Assert.That(next < way.Length ? config.GiftIn(way[next]) : 0f, Is.Zero, $"After {scene}.");
                Assert.That(config.GiftIn(scene), Is.EqualTo(config.Gift));
            }
        }
    }
}
