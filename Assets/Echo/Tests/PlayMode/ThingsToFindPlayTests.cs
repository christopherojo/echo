using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The things to find: every one of every stage can be reached and counts for whoever picked it up.</summary>
    public class ThingsToFindPlayTests : HandsOnTests
    {
        static readonly string[] Stages = StageCollectiblesCatalog.CampaignStages.Where(stage => stage.HasCollectibles).Select(stage => stage.StageScene).ToArray();

        /// <summary>Lets it out of whatever keeps it.</summary>
        IEnumerator Free(LostParcels finds, int thing)
        {
            if (finds.KindOf(thing) == FindKind.Boxed)
            {
                Assert.That(finds.BoxOf(thing), Is.Not.Null);
                finds.BoxOf(thing).ReceiveHit(new HitInfo(500f, AttackKind.Heavy, 0, Vector3.forward, 0f));
            }

            yield return Until(() => finds.IsOut(thing) || finds.FinderOf(thing) >= 0, 3f, $"Find {thing + 1} is out");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EveryThing_LiesWhereSomebodyCanStand([ValueSource(nameof(Stages))] string stage)
        {
            yield return Load(stage);
            LostParcels finds = LostParcels.Current;
            Assert.That(finds, Is.Not.Null, "Without Resources/ThingsToFind.asset there is nothing: run ThingsToFindBuilder.");
            Assert.That(finds.Total, Is.EqualTo(StageCollectiblesCatalog.ForStage(stage).ExpectedCount));
            SendGuardsAway();
            yield return For(0.2f);
            for (int i = 0; i < finds.Total; i++)
            {
                // The one of the bottom main has a test of its own work in Ashforge.
                if (finds.KindOf(i) == FindKind.Sealed)
                {
                    Assert.That(finds.IsOut(i), Is.False);
                    continue;
                }

                One.Life.Health.Set(One.Life.Health.Max);
                Vector3 at = finds.PlaceOf(i);
                if (finds.KindOf(i) == FindKind.Given)
                {
                    Put(One, at + Vector3.right * 1.6f + Vector3.up * 0.3f);
                }

                yield return Free(finds, i);
                at = finds.PlaceOf(i);
                Put(One, at);
                yield return Until(() => finds.FinderOf(i) == 0, 1.5f, $"{stage}, find {i + 1} at {at}");
                yield return Until(() => One.IsGrounded, 1.5f, $"{stage}, solid ground under find {i + 1} at {at}");
            }

            Assert.That(Party.Stats.For(0).Finds, Is.EqualTo(finds.Found));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PickedUp_TheCountStandsThere_AndTheLastBringsTheStar()
        {
            yield return Load(SceneNames.SaltPans);
            SendGuardsAway();
            yield return Join();
            LostParcels finds = LostParcels.Current;
            Put(Two, finds.PlaceOf(0));
            yield return Until(() => finds.Found == 1, 1.5f, "The first");
            Assert.That(finds.FinderOf(0), Is.EqualTo(1), "It was the second player.");
            Assert.That(Party.Stats.For(1).Finds, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<FindCount>(), Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<StageStarShow>(), Is.Null);
            for (int i = 1; i < finds.Total; i++)
            {
                Put(Two, finds.PlaceOf(i));
                yield return Until(() => finds.Found == i + 1, 1.5f, $"Find {i + 1}");
            }

            yield return Until(() => Object.FindAnyObjectByType<StageStarShow>() != null, 2f, "The star");
            Assert.That(StageStars.Has(SceneNames.SaltPans), Is.True);
            yield return Until(() => Object.FindAnyObjectByType<StageStarShow>() == null, 10f, "And it is over");
        }
    }
}
