using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Mirror Ray against three and four: everybody has their turn, everybody has room to strike, and somebody has to look out for its tail.</summary>
    public class MirrorRayPartyTests
    {
        const float Step = 1f / 60f;

        static readonly PoolShape Pool = new PoolShape(Vector2.zero, new Vector2(17f, 13.2f));

        /// <summary>Four places well inside the pool, and far enough from each other that nobody helps anybody up.</summary>
        static readonly Vector3[] Places = { new Vector3(6f, 0f, 4.5f), new Vector3(-6f, 0f, 4.5f), new Vector3(-6f, 0f, -4.5f), new Vector3(6f, 0f, -4.5f) };

        MirrorRayConfig _config;
        MirrorRayBrain _brain;
        readonly List<RayHit> _hits = new List<RayHit>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MirrorRayConfig>();
            _brain = new MirrorRayBrain(_config, Pool, 0f) { Together = true };
            _hits.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(int count, params int[] down) => Places.Take(count).Select((at, i) => new BossTarget(i, at, !down.Contains(i))).ToList();

        void Tick(List<BossTarget> players) => _hits.AddRange(_brain.Tick(Step, players));

        void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 60f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        void UntilStrike(RayAttack attack, List<BossTarget> players) => Until(() => _brain.Phase == RayPhase.Strike && _brain.Flight.Attack == attack, () => players, 120f);

        int AllAttacks => ((RayAttack[])System.Enum.GetValues(typeof(RayAttack))).Sum(kind => _brain.Attacks(kind));

        /// <summary>Whom its next attacks are for, one after the other.</summary>
        List<int> Hunted(int attacks, List<BossTarget> players)
        {
            var hunted = new List<int>();
            int before = AllAttacks;
            for (float t = 0f; t < 300f && hunted.Count < attacks; t += Step)
            {
                Tick(players);
                if (AllAttacks != before)
                {
                    before = AllAttacks;
                    hunted.Add(_brain.TargetId);
                }
            }

            Assert.That(hunted.Count, Is.EqualTo(attacks));
            return hunted;
        }

        static void EachOnceInEvery(int count, List<int> hunted)
        {
            for (int i = 0; i + count <= hunted.Count; i++)
            {
                Assert.That(hunted.Skip(i).Take(count).Distinct().Count(), Is.EqualTo(count), string.Join(" ", hunted));
            }
        }

        // ---- Whom it is after ----------------------------------------------------------------------------------------------

        [Test]
        public void EverybodyHasTheirTurn([Values(3, 4)] int count)
        {
            _brain.Begin();
            EachOnceInEvery(count, Hunted(count * 3, Players(count)));
        }

        [Test]
        public void WithOneDown_TheOthersStillHaveTheirTurns([Values(0, 1, 3)] int down)
        {
            _brain.Begin();
            List<int> hunted = Hunted(9, Players(4, down));
            Assert.That(hunted, Has.None.EqualTo(down));
            EachOnceInEvery(3, hunted);
        }

        /// <summary>Whoever is left of two has it after them all the while they help: of three left the helper has it every other time.</summary>
        [Test]
        public void WhoeverHelpsSomebodyUp_HasItAfterThem_EveryOtherTime()
        {
            List<BossTarget> players = Players(4, 1);
            players[2] = new BossTarget(2, Places[1] + Vector3.right * 1.2f, true);
            _brain.Begin();
            List<int> hunted = Hunted(8, players);
            Assert.That(hunted.Count(id => id == 2), Is.EqualTo(4), string.Join(" ", hunted));
            Assert.That(hunted, Has.Some.EqualTo(0));
            Assert.That(hunted, Has.Some.EqualTo(3));
        }

        [Test]
        public void ItsReflection_IsForAnotherOne_AndEverybodyHasItInTheirTurn([Values(3, 4)] int count)
        {
            List<BossTarget> players = Players(count);
            _brain.Begin();
            _brain.ChargeLeft = 0.5f; // the reflection comes after the Ray, not with it
            var all = new List<int>();
            int attacks = 0, echoes = 0;
            for (float t = 0f; t < 200f && all.Count < 24; t += Step)
            {
                Tick(players);
                if (AllAttacks != attacks)
                {
                    attacks = AllAttacks;
                    all.Add(_brain.TargetId);
                }

                if (_brain.Echoes != echoes)
                {
                    // It makes up its mind as it begins to move.
                    echoes = _brain.Echoes;
                    Tick(players);
                    Assert.That(_brain.EchoTargetId, Is.Not.EqualTo(_brain.TargetId).And.GreaterThanOrEqualTo(0));
                    all.Add(_brain.EchoTargetId);
                }
            }

            Assert.That(echoes, Is.GreaterThan(3));
            EachOnceInEvery(count, all);
        }

        /// <summary>Of four somebody is nearly always at the edge: it goes for them first, but not every time.</summary>
        [Test]
        public void SomebodyAlwaysAtTheEdge_DoesNotMakeItSkipEveryTime()
        {
            List<BossTarget> players = Players(4);
            players[0] = new BossTarget(0, new Vector3(15.4f, 0f, 0f), true);
            players[2] = new BossTarget(2, new Vector3(0f, 0f, -12f), true);
            _brain.Begin();
            Hunted(16, players);
            Assert.That(_brain.Attacks(RayAttack.Skip), Is.InRange(5, 11));
            Assert.That(_brain.Attacks(RayAttack.Rake), Is.GreaterThan(1));
            Assert.That(_brain.Attacks(RayAttack.Breach) + _brain.Attacks(RayAttack.Plunge), Is.GreaterThan(1));
        }

        /// <summary>It is after whoever is at the edge. Another one stands to the side of the way straight across the pool; it sets off where it goes over them too.</summary>
        [Test]
        public void ASkip_GoesOverTwoOfThem()
        {
            _config.GlideMost = 12f;
            var edge = new Vector3(10f, 0f, -9f);
            var other = new Vector3(-2f, 0f, -8f);
            var players = new List<BossTarget> { new BossTarget(0, edge, true), new BossTarget(1, other, true), new BossTarget(2, new Vector3(10f, 0f, 3f), true) };
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Strike && _brain.Flight.Attack == RayAttack.Skip && _brain.TargetId == 0, () => players, 120f);
            RayFlight flight = _brain.Flight;
            Vector2 way = RayPose.Way(flight.Heading), right = new Vector2(way.y, -way.x);
            foreach (Vector3 one in new[] { edge, other })
            {
                Vector2 off = new Vector2(one.x, one.z) - flight.From;
                Assert.That(Mathf.Abs(Vector2.Dot(off, right)), Is.LessThan(3f), $"{one} lies on its way");
                Assert.That(Vector2.Dot(off, way), Is.InRange(1f, flight.Distance), $"{one} lies ahead of it");
            }
        }

        // ---- Room for all of them ------------------------------------------------------------------------------------------

        [Test]
        public void ARake_OpensBothRelays_FromTheThirdOneOn([Values(2, 3, 4)] int count)
        {
            List<BossTarget> players = Players(count);
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            int side = _brain.Side > 0 ? MirrorRayBrain.Right : MirrorRayBrain.Left;
            Until(() => _brain.Phase == RayPhase.Drift, () => players);
            Assert.That(_brain.IsOpen(side), Is.True);
            Assert.That(_brain.IsOpen(1 - side), Is.EqualTo(count > 2));

            // Two flanks give a little more than the one two players get, and grow as its charge does.
            float room = _config.RelayRoomTogether * (count > 2 ? _config.RakeRoomMany * (1f + BossNumbers.MoreForEach * (count - 2)) : 1f);
            Assert.That(_brain.HurtRelay(side, room - 0.5f), Is.True);
            Assert.That(_brain.IsOpen(side), Is.True);
            Assert.That(_brain.HurtRelay(side, 1f), Is.True);
            Assert.That(_brain.IsOpen(side), Is.False);
        }

        /// <summary>Two of four are down: the two who are left have a fight for two.</summary>
        [Test]
        public void WithTwoLeftOfFour_ItOpensAsForTwo()
        {
            List<BossTarget> players = Players(4, 1, 3);
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            int side = _brain.Side > 0 ? MirrorRayBrain.Right : MirrorRayBrain.Left;
            Until(() => _brain.Phase == RayPhase.Drift, () => players);
            Assert.That(_brain.IsOpen(1 - side), Is.False);
            _brain.HurtRelay(side, _config.RelayRoomTogether + 0.5f);
            Assert.That(_brain.IsOpen(side), Is.False);
        }

        // ---- Its tail, while it lies there ------------------------------------------------------------------------------------

        /// <summary>As soon as it lies on the water they are at its relays; until then where they were.</summary>
        List<BossTarget> AtTheRelays(int count)
        {
            if (_brain.Phase != RayPhase.Drift && _brain.Phase != RayPhase.Lash)
            {
                return Players(count);
            }

            RayPose pose = _brain.Pose;
            var beside = new[] { new Vector2(-3f, -2.9f), new Vector2(3f, -2.9f), new Vector2(3.2f, -1.6f), new Vector2(-3.2f, -1.6f) };
            return beside.Take(count).Select((off, i) =>
            {
                Vector2 at = pose.Position + pose.Right * off.x + pose.Forward * off.y;
                return new BossTarget(i, new Vector3(at.x, 0f, at.y), true);
            }).ToList();
        }

        IEnumerable<RayHit> ByItsTail => _hits.Where(hit => hit.Blow == RayBlow.Tail);

        [Test]
        public void WhileItLiesOpen_ItsTailComesRoundOnce_FromTheThirdOneOn([Values(1, 2, 3, 4)] int count)
        {
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift, () => AtTheRelays(count));
            _hits.Clear();
            int before = _brain.Lashes;
            float drawn = -1f, struck = -1f;
            bool open = true;
            for (float t = 0f; _brain.Phase == RayPhase.Drift && t < 10f; t += Step)
            {
                drawn = drawn < 0f && _brain.TailTime >= 0f ? t : drawn;
                struck = struck < 0f && ByItsTail.Any() ? t : struck;
                open &= struck >= 0f || _brain.IsOpen(MirrorRayBrain.Left) || _brain.IsOpen(MirrorRayBrain.Right);
                Tick(AtTheRelays(count));
            }

            if (count < 3)
            {
                Assert.That(drawn, Is.EqualTo(-1f), "Two are left in peace until its relays shut.");
                return;
            }

            Assert.That(open, Is.True, "They could strike all the while.");
            Assert.That(drawn, Is.EqualTo(_config.SweepAfter).Within(0.05f));
            Assert.That(struck - drawn, Is.GreaterThanOrEqualTo(_config.LashTell - 0.02f), "It draws back first, for as long as ever.");
            Assert.That(ByItsTail.Select(hit => hit.Id).OrderBy(id => id), Is.EqualTo(Enumerable.Range(0, count)), "Everybody at its relays, once.");
            Assert.That(_brain.Lashes, Is.EqualTo(before + 1));
        }

        [Test]
        public void TheSignOnItsTail_CountsDownToIt_AlsoWhileItLiesOpen()
        {
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift && _brain.TailTime >= 0.1f, () => AtTheRelays(4));
            _hits.Clear();
            float said = _brain.TimeToTail(AtTheRelays(4)[0].Position), took = 0f;
            Assert.That(said, Is.GreaterThan(0f));
            Until(() => ByItsTail.Any(hit => hit.Id == 0), () => { took += Step; return AtTheRelays(4); }, 2f);
            Assert.That(took, Is.EqualTo(said).Within(0.05f));
        }

        /// <summary>One guards those who strike: the first sword it meets stops it.</summary>
        [Test]
        public void WhoeverMeetsItsTailFirst_GuardsTheOthers()
        {
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift && _brain.TailTime >= 0f, () => AtTheRelays(4));
            _hits.Clear();
            bool toTheRight = _brain.Side > 0;
            Until(() => ByItsTail.Any(), () => AtTheRelays(4), 2f);
            Assert.That(ByItsTail.First().Id, Is.EqualTo(toTheRight ? 3 : 2), "Whoever stands first on its way");
            _brain.TailParried();
            Assert.That(_brain.TailMet, Is.True);
            Assert.That(_brain.TimeToTail(AtTheRelays(4)[toTheRight ? 1 : 0].Position), Is.EqualTo(-1f), "No sign for the others any more.");
            _hits.Clear();
            Until(() => _brain.Phase != RayPhase.Drift, () => AtTheRelays(4), 10f);
            Assert.That(ByItsTail, Is.Empty);
        }

        [Test]
        public void AgainstTwo_AParryOfItsTail_OnlyTakesTheBlowAway()
        {
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Lash && _brain.LashShare > 0f, () => AtTheRelays(2), 120f);
            _brain.TailParried();
            Assert.That(_brain.TailMet, Is.False);
        }

        [Test]
        public void WhoeverHasParriedItDown_HasEarnedTheirOpening()
        {
            _config.ParriesToCrash = 1;
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Strike && _brain.Flight.Attack == RayAttack.Rake, () => AtTheRelays(4), 120f);
            _brain.Parried();
            Until(() => _brain.Phase == RayPhase.Drift, () => AtTheRelays(4));
            Assert.That(_brain.Crashes, Is.EqualTo(1));
            for (float t = 0f; _brain.Phase == RayPhase.Drift && t < 10f; t += Step)
            {
                Assert.That(_brain.TailTime, Is.EqualTo(-1f));
                Tick(AtTheRelays(4));
            }
        }

        /// <summary>Its reflection is enough to look out for.</summary>
        [Test]
        public void WhileItsReflectionIsAbout_ItsTailRests()
        {
            _brain.Begin();
            _brain.ChargeLeft = 0.5f;
            int both = 0, sweeps = 0;
            for (float t = 0f; t < 120f; t += Step)
            {
                bool tail = _brain.TailTime >= 0f;
                Tick(AtTheRelays(4));
                bool began = !tail && _brain.Phase == RayPhase.Drift && _brain.TailTime >= 0f;
                sweeps += began ? 1 : 0;
                both += began && _brain.EchoUp ? 1 : 0;
            }

            Assert.That(both, Is.Zero, $"of {sweeps}");
            Assert.That(_brain.Echoes, Is.GreaterThan(3));
        }

        // ---- And over again --------------------------------------------------------------------------------------------------

        [Test]
        public void AfterAWipe_EverybodysTurnBeginsAnew()
        {
            List<BossTarget> players = Players(4);
            _brain.Begin();
            int first = Hunted(5, players)[0];
            _brain.Reset();
            Assert.That(_brain.TailTime, Is.EqualTo(-1f));
            _brain.Begin();
            List<int> hunted = Hunted(8, players);
            Assert.That(hunted[0], Is.EqualTo(first), "Nobody has had a turn yet: whoever is nearest to where it circles.");
            EachOnceInEvery(4, hunted);
        }
    }
}
