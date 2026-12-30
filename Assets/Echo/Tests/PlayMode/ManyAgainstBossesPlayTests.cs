using System.Collections;
using System.Collections.Generic;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>What three and four find in the scenes themselves: the Bulwark and the Woodcutter with more health, and the Bulwark after each of them.</summary>
    public class ManyAgainstBossesPlayTests : PartyHands
    {
        DifficultyLevel _before;

        public override void Setup()
        {
            base.Setup();
            _before = Difficulty.Level;
            Difficulty.Level = DifficultyLevel.AsMany;
        }

        public override void TearDown()
        {
            Difficulty.Level = _before;
            base.TearDown();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheBulwark_GoesForEachOfThem_AndCallsOneMore([Values(3, 4)] int players)
        {
            yield return LoadFor(SceneNames.Arena, players);
            var corners = new[] { new Vector3(-6f, 0f, -3f), new Vector3(6f, 0f, -3f), new Vector3(-6f, 0f, 3f), new Vector3(6f, 0f, 3f) };
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), corners[i]);
            }

            var arena = Object.FindAnyObjectByType<WaveArena>();
            arena.Begin(arena.State.WaveCount - 1);
            yield return AllUntil(() => arena.ActiveBoss != null && arena.ActiveBoss.Boss.State != BossState.Idle, 15f, "It comes");
            Enemy bulwark = arena.ActiveBoss;
            Assert.That(bulwark.Health.Max, Is.EqualTo(bulwark.Config.MaxHealth * (1f + 0.25f * (players - 2))).Within(0.1f));
            Assert.That(bulwark.Health.Fraction, Is.EqualTo(1f));

            // They stand there and take it; only whom it goes for counts.
            var goneFor = new HashSet<PlayerController>();
            yield return AllUntil(() =>
            {
                foreach (PlayerController player in Party.Players)
                {
                    player.Life.Health.Restore();
                }

                if (bulwark.Boss.IsTelegraphing)
                {
                    goneFor.Add(bulwark.Target);
                }

                return goneFor.Count == players;
            }, 60f, "It goes for each of them");

            bulwark.ReceiveHit(new HitInfo(bulwark.Health.Max * 0.6f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return AllFrame();
            yield return AllFrame();
            Assert.That(bulwark.Boss.IsPhaseTwo, Is.True);
            Assert.That(arena.Alive.Count, Is.EqualTo(4), "Itself, and three small ones.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheWoodcutter_HasHealthForAsManyAsCome([Values(2, 4)] int players)
        {
            yield return LoadFor(SceneNames.Greenwood, players);
            yield return AllFor(0.3f);
            var cutter = GameObject.Find("Woodcutter").GetComponent<Woodcutter>();
            Assert.That(cutter.Health.Max, Is.EqualTo(cutter.Config.MaxHealth * (players > 2 ? 1.5f : 1f)).Within(0.1f));
            Assert.That(cutter.Health.Fraction, Is.EqualTo(1f));
        }
    }
}
