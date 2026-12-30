using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The bells of the Guard-lord's ward with one to four players: a bell for each, in their colour, struck together, and then the next one round.</summary>
    public class WardBellsPlayTests : PartyHands
    {
        const float CourtFloor = 6.5f;

        /// <summary>Where one strikes each bell from.</summary>
        static readonly Vector3[] Beside =
        {
            new Vector3(15.95f, CourtFloor, 439.8f), new Vector3(33.05f, CourtFloor, 439.8f), new Vector3(28.35f, CourtFloor, 424.3f), new Vector3(20.65f, CourtFloor, 424.3f),
        };

        GuardLord _lord;
        GuardLordCourt _court;

        WardBells Bells => _court.Bells;

        IEnumerator ToTheWard(int players)
        {
            yield return LoadFor(SceneNames.WarFront, players);
            _lord = Object.FindAnyObjectByType<GuardLord>();
            _court = Object.FindAnyObjectByType<GuardLordCourt>();
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), new Vector3(22f + 1.6f * i, CourtFloor, 426f));
            }

            yield return AllUntil(() => Well() && _lord.Brain.Phase == LordPhase.Stalk, 6f, "The duel begins");
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current * 0.4f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return AllUntil(() => Well() && _lord.IsWarded, 8f, "The ward goes up");
            yield return AllFor(0.1f);
        }

        /// <summary>Nobody goes down because of her while the bells are looked at.</summary>
        bool Well()
        {
            foreach (PlayerController player in Party.Players)
            {
                if (!player.IsDead)
                {
                    player.Life.Health.Restore();
                }
            }

            return true;
        }

        /// <summary>A blow of this player on this bell.</summary>
        void Ring(int bell, int player) => _court.BellAt(bell).ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: player));

        int[] BellsOf(int players) => Enumerable.Range(0, players).Select(Bells.BellOf).ToArray();

        /// <summary>All who stand strike their own in the same frame.</summary>
        void RingTogether(params int[] players)
        {
            int[] theirs = players.Select(Bells.BellOf).ToArray();
            for (int i = 0; i < players.Length; i++)
            {
                Ring(theirs[i], players[i]);
            }
        }

        bool AllFeed() => Enumerable.Range(0, Bells.Count).All(_court.Feeds);

        /// <summary>The colour of the light round a bell.</summary>
        Color Shown(int bell)
        {
            Vector3 at = _court.BellAt(bell).transform.position;
            Renderer halo = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(one => one.transform.parent != null && one.transform.parent.name == "Bell Glow")
                .OrderBy(one => (one.transform.position - at).sqrMagnitude).First();
            Assert.That((halo.transform.position - at).magnitude, Is.LessThan(1f), $"There is a light round bell {bell}.");
            var block = new MaterialPropertyBlock();
            halo.GetPropertyBlock(block);
            return block.GetColor("_BaseColor");
        }

        static bool Same(Color one, Color other) => ((Vector4)(one - other)).magnitude < 0.02f;

        [UnityTest, Timeout(120000)]
        public IEnumerator EverybodyHasABell_InAColourOfTheirOwn([Values(1, 2, 3, 4)] int players)
        {
            yield return ToTheWard(players);
            int bells = Mathf.Max(2, players);
            Assert.That(Bells.Count, Is.EqualTo(bells));
            Assert.That(Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).Count(bell => bell.transform.position.z > 420f), Is.EqualTo(bells), "No more of them stand there than are needed.");
            Assert.That(AllFeed(), Is.True);
            if (players == 1)
            {
                Assert.That(Same(Shown(0), Shown(1)), Is.True, "Both are theirs.");
                yield break;
            }

            Assert.That(BellsOf(players), Is.EquivalentTo(Enumerable.Range(0, players)));
            for (int i = 0; i < players; i++)
            {
                for (int k = 0; k < i; k++)
                {
                    Assert.That(Same(Shown(i), Shown(k)), Is.False, $"Bells {i} and {k} wait for two different players.");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StruckTogetherHalfTheWardIsGone_TheColoursGoOneRound_AndTogetherAgainItBreaks([Values(2, 3, 4)] int players)
        {
            yield return ToTheWard(players);
            int[] first = BellsOf(players), all = Enumerable.Range(0, players).ToArray();
            Color[] colors = first.Select(Shown).ToArray();
            RingTogether(all);
            Assert.That(Bells.Cracks, Is.EqualTo(1));
            Assert.That(_lord.IsWarded, Is.True, "Half of it still holds.");
            yield return AllFor(0.1f);
            Assert.That(BellsOf(players), Is.EqualTo(first.Select(bell => (bell + 1) % players)));
            foreach (int i in all)
            {
                Assert.That(Same(Shown(Bells.BellOf(i)), colors[i]), Is.True, $"Player {i + 1}'s colour has gone on to their next bell.");
            }

            yield return AllUntil(() => Well() && AllFeed(), _lord.Config.TogetherRest + 1f, "The bells wake");
            Ring(Bells.BellOf(0), 1);
            Assert.That(AllFeed(), Is.True, "It doesn't answer anybody else.");
            RingTogether(all);
            Assert.That(_lord.IsWarded, Is.False);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OneOfThemMissing_AndAllOfItIsAsBefore([Values(2, 4)] int players)
        {
            yield return ToTheWard(players);
            RingTogether(Enumerable.Range(0, players - 1).ToArray());
            int missing = Bells.BellOf(players - 1);
            Assert.That(Bells.IsRunning, Is.True);
            Assert.That(_court.Feeds(missing), Is.True);
            yield return AllUntil(() => Well() && !Bells.IsRunning, 2f, "The time runs out");
            Assert.That(Bells.WasLate(missing), Is.True);
            Assert.That(AllFeed(), Is.True);
            Assert.That(Bells.Cracks, Is.Zero);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OfFourOneIsDown_AndTheOtherThreeBreakIt()
        {
            yield return ToTheWard(4);
            Player(3).ReceiveHit(new IncomingHit(5000f, Vector3.back, 0f));
            yield return AllUntil(() => Well() && Player(3).IsDead && Bells.Count == 3, 3f, "Three are left");
            Assert.That(Bells.BellOf(3), Is.EqualTo(-1));
            Assert.That(_court.Feeds(3), Is.False, "Nobody's bell: it is dark and still.");
            RingTogether(0, 1, 2);
            Assert.That(Bells.Cracks, Is.EqualTo(1));
            yield return AllUntil(() => Well() && AllFeed(), _lord.Config.TogetherRest + 1f, "The bells wake");
            RingTogether(0, 1, 2);
            Assert.That(_lord.IsWarded, Is.False);
        }

        /// <summary>Everybody beside their bell, turned to it, and all cut at the same moment. A ring of water may break that off: then once more.</summary>
        IEnumerator StrikeByHand(int players, System.Func<bool> done, string what)
        {
            for (int attempt = 0; attempt < 6 && !done(); attempt++)
            {
                yield return AllUntil(() => Well() && AllFeed() && Party.Players.All(player => !player.IsStunned && !player.IsAttacking), 5f, "All the bells ring");
                for (int i = 0; i < players; i++)
                {
                    int bell = Bells.BellOf(i);
                    Put(Player(i), Beside[bell]);
                    Vector3 way = _court.BellAt(bell).transform.position - Beside[bell];
                    Hands[i].Stick = new Vector2(way.x, way.z).normalized;
                }

                yield return AllFor(0.15f);
                Hands.ForEach(hands => (hands.Stick, hands.Held) = (Vector2.zero, Act.Light));
                yield return AllFor(0.1f);
                Hands.ForEach(hands => hands.Held = Act.None);
                for (float t = 0f; t < 0.9f && !done(); t += Time.deltaTime)
                {
                    yield return AllFrame();
                }
            }

            Assert.That(done(), Is.True, what);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator WithTheirOwnHands_ThreeAndFourBreakIt([Values(3, 4)] int players)
        {
            yield return ToTheWard(players);
            yield return StrikeByHand(players, () => Bells.Cracks == 1 || !_lord.IsWarded, "It cracks");
            Assert.That(_lord.IsWarded, Is.True, "Not yet: everybody has to go on to the next bell.");
            yield return StrikeByHand(players, () => !_lord.IsWarded, "And breaks");
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhileTheWardIsUp_AllFourBellsAndPlayersAreInThePicture()
        {
            yield return ToTheWard(4);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                // At their bells, whatever her rings do.
                Well();
                for (int i = 0; i < 4; i++)
                {
                    Put(Player(i), Beside[Bells.BellOf(i)]);
                }

                yield return AllFrame();
            }

            Assert.That(_lord.IsWarded, Is.True);
            foreach (Vector3 seen in Party.Players.Select(player => player.transform.position + Vector3.up).Concat(Enumerable.Range(0, 4).Select(bell => _court.BellAt(bell).transform.position)))
            {
                Vector3 view = Camera.main.WorldToViewportPoint(seen);
                Assert.That(view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {seen} at {view}");
            }
        }
    }
}
