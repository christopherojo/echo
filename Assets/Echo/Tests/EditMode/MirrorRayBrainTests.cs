using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Mirror Ray over an oval pool round the origin, as large as in the scene, at height 0.</summary>
    public class MirrorRayBrainTests
    {
        const float Step = 1f / 60f;

        static readonly PoolShape Pool = new PoolShape(Vector2.zero, new Vector2(17f, 13.2f));

        MirrorRayConfig _config;
        MirrorRayBrain _brain;
        readonly List<RayHit> _hits = new List<RayHit>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MirrorRayConfig>();
            _brain = new MirrorRayBrain(_config, Pool, 0f);
            _hits.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector3[] positions) => positions.Select((at, i) => new BossTarget(i, at, true)).ToList();

        void Tick(List<BossTarget> players) => _hits.AddRange(_brain.Tick(Step, players));

        /// <summary>The same, and does something at every step.</summary>
        void Until(System.Func<bool> so, System.Action each, List<BossTarget> players) => Until(so, each, () => players);

        void Until(System.Func<bool> so, System.Action each, System.Func<List<BossTarget>> players)
        {
            for (float t = 0f; t < 30f && !so(); t += Step)
            {
                each();
                Tick(players());
            }

            Assert.That(so(), Is.True, $"It didn't happen ({_brain.Phase}, {_brain.Attack}).");
        }

        /// <summary>Runs until something is so. Fails after a while.</summary>
        void Until(System.Func<bool> so, List<BossTarget> players, float longest = 30f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players);
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        void UntilStrike(RayAttack attack, List<BossTarget> players) => Until(() => _brain.Phase == RayPhase.Strike && _brain.Flight.Attack == attack, players, 60f);

        static Vector3 At(Vector2 at, float up = 0f) => new Vector3(at.x, up, at.y);

        // ---- One strike -----------------------------------------------------------------------------------------------

        [Test]
        public void Rake_CatchesOnlyWhatItsLowWingSweepsOver()
        {
            RayFlight flight = RayFlight.Rake(_config, Vector2.zero, 0f, 1, 14f);
            bool Caught(Vector3 player, out RayBlow blow)
            {
                blow = RayBlow.Body;
                for (float t = 0f; t < flight.Length; t += Step)
                {
                    if (flight.Catches(t, t + Step, player, 0f, out blow))
                    {
                        return true;
                    }
                }

                return false;
            }

            Assert.That(Caught(new Vector3(4.3f, 0f, 8f), out RayBlow blow), Is.True, "in the way of the low wing");
            Assert.That(blow, Is.EqualTo(RayBlow.Wing));
            Assert.That(Caught(new Vector3(-4.3f, 0f, 8f), out _), Is.False, "under the raised one");
            Assert.That(Caught(new Vector3(4.3f, 1.1f, 8f), out _), Is.False, "above the low one");
            Assert.That(Caught(new Vector3(9f, 0f, 8f), out _), Is.False, "beyond its tip");
            Assert.That(Caught(new Vector3(0.5f, 0f, 8f), out blow), Is.True, "in front of its body");
            Assert.That(blow, Is.EqualTo(RayBlow.Body));
        }

        [Test]
        public void Rake_KnowsWhenItsWingArrives()
        {
            RayFlight flight = RayFlight.Rake(_config, Vector2.zero, 90f, -1, 15f); // toward +X; its left is +Z
            var player = new Vector3(10f, 0f, 4.3f);
            float said = flight.WingReaches(player);
            Assert.That(said, Is.GreaterThan(0f));
            float caught = -1f;
            for (float t = 0f; t < flight.Length && caught < 0f; t += Step)
            {
                caught = flight.Catches(t, t + Step, player, 0f, out _) ? t : -1f;
            }

            Assert.That(caught, Is.EqualTo(said).Within(0.06f));
            Assert.That(flight.WingReaches(new Vector3(10f, 0f, -4.3f)), Is.EqualTo(-1f));
        }

        [Test]
        public void Skip_TouchesTheWaterOnItsWayAndAtItsEnd()
        {
            RayFlight flight = RayFlight.Skip(_config, new Vector2(-15f, 0f), 90f, 28f);
            Assert.That(flight.Touches, Is.EqualTo(5));
            Assert.That(flight.TouchesBy(0f), Is.EqualTo(0));
            Assert.That(flight.TouchesBy(flight.Length), Is.EqualTo(5));
            Assert.That((flight.End - new Vector2(13f, 0f)).magnitude, Is.LessThan(0.01f));
        }

        // ---- The fight ------------------------------------------------------------------------------------------------

        [Test]
        public void ItNeverStandsStill_AndNeverGoesFarFromItsPool()
        {
            var players = Players(new Vector3(3f, 0f, -4f));
            _brain.Begin();
            float furthest = 0f;
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(players);
                furthest = Mathf.Max(furthest, Pool.Share(_brain.Pose.Position));
            }

            Assert.That(furthest, Is.LessThan(1.6f));
            Assert.That(_brain.Attacks(RayAttack.Rake), Is.GreaterThan(1));
            Assert.That(_brain.Attacks(RayAttack.Breach), Is.GreaterThan(0));
            Assert.That(_brain.Attacks(RayAttack.Plunge), Is.GreaterThan(0));
            Assert.That(_brain.Attacks(RayAttack.Skip), Is.GreaterThan(0));
            Assert.That(_hits.Count, Is.GreaterThan(5), "someone who never moves is hit by nearly everything");
        }

        [Test]
        public void EveryOpeningEndsWithinReach([Values(1f, 0.5f, 0.2f)] float charge)
        {
            // Wherever they stand, what they must strike comes down inside the pool.
            foreach (Vector3 place in new[] { Vector3.zero, new Vector3(14f, 0f, 3f), new Vector3(-13f, 0f, -5f), new Vector3(0f, 0f, 12f), new Vector3(2f, 0f, -11.5f) })
            {
                _brain.Reset();
                var players = Players(place);
                _brain.Begin();
                _brain.ChargeLeft = charge;
                for (float t = 0f; t < 60f; t += Step)
                {
                    Tick(players);
                    if (_brain.Phase == RayPhase.Drift && _brain.PhaseTime > 0.3f)
                    {
                        Vector2 rear = _brain.Pose.Position - _brain.Pose.Forward * 2.35f;
                        Assert.That(Pool.Share(rear), Is.LessThan(1.05f), $"player at {place}, after {_brain.Attack}");
                    }
                }
            }
        }

        [Test]
        public void ARake_OpensTheRelayOfTheSideItUsed_OnlyTheSecondParryOpensBoth()
        {
            var players = Players(new Vector3(2f, 0f, -3f));
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            int side = _brain.Side;
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Assert.That(_brain.IsOpen(MirrorRayBrain.Right), Is.EqualTo(side > 0));
            Assert.That(_brain.IsOpen(MirrorRayBrain.Left), Is.EqualTo(side < 0));

            Until(() => _brain.Phase == RayPhase.Glide, players);
            UntilStrike(RayAttack.Rake, players);
            RayFlight flight = _brain.Flight;
            _brain.Parried();
            _brain.Parried();
            Tick(players);
            Assert.That(_brain.Flight, Is.SameAs(flight), "N305: that only took the blow away, and two parries of one blow count once.");
            Assert.That(_brain.IsShaken, Is.True);
            side = _brain.Side;
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Assert.That(_brain.IsOpen(MirrorRayBrain.Right), Is.EqualTo(side > 0));
            Assert.That(_brain.IsOpen(MirrorRayBrain.Left), Is.EqualTo(side < 0));

            Until(() => _brain.Phase == RayPhase.Glide, players);
            UntilStrike(RayAttack.Rake, players);
            _brain.Parried();
            Tick(players);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Drift));
            Assert.That(_brain.Crashes, Is.EqualTo(1));
            Assert.That(_brain.IsShaken, Is.False);
            Assert.That(_brain.IsOpen(MirrorRayBrain.Left) && _brain.IsOpen(MirrorRayBrain.Right), Is.True);
        }

        // ---- Out of the deep (N308) -----------------------------------------------------------------------------------------

        [Test]
        public void APlunge_IsGone_ThenFallsNearSomebody_WithTimeToRollOut()
        {
            var at = new Vector3(3f, 0f, 2f);
            List<BossTarget> players = Players(at);
            _brain.Begin();
            var hidden = new List<float>();
            var aims = new HashSet<RayAim>();
            for (int i = 0; i < 16; i++)
            {
                Until(() => _brain.Phase == RayPhase.Deep, players, 60f);
                float t = 0f;
                Until(() => _brain.Phase == RayPhase.Leap, () => t += Step, players);
                hidden.Add(t);
                Assert.That((_brain.Pose.Position - Vector2.zero).magnitude, Is.LessThan(17f));
                Assert.That((_brain.Pose.Position - new Vector2(at.x, at.z)).magnitude, Is.GreaterThan(4f), "It comes out under nobody.");
                Until(() => _brain.Phase == RayPhase.Strike, players);
                Assert.That(_brain.Flight.Attack, Is.EqualTo(RayAttack.Plunge));
                float centre = (_brain.Flight.End - new Vector2(at.x, at.z)).magnitude;
                Assert.That(centre, Is.LessThan(_config.PlungeOff.y + 0.01f), _brain.Aimed.ToString());
                Assert.That(centre < _config.PlungeRadius, Is.EqualTo(_brain.Aimed != RayAim.Aside), _brain.Aimed.ToString());
                aims.Add(_brain.Aimed);
                float falls = 0f;
                _hits.Clear();
                Until(() => _hits.Count > 0 || _brain.Crashed.HasValue, () => falls += Step, players);
                Assert.That(falls, Is.InRange(0.44f, 0.55f), "Its shadow is there for so long before it hits.");
            }

            Assert.That(aims.Count, Is.EqualTo(3), "Ahead of them, on them, beside them.");
            Assert.That(hidden.Min(), Is.GreaterThanOrEqualTo(_config.PlungeDeep.x - Step));
            Assert.That(hidden.Max() - hidden.Min(), Is.GreaterThan(0.4f), "Nobody can count it.");
            for (int i = 1; i < hidden.Count; i++)
            {
                Assert.That(Mathf.Abs(hidden[i] - hidden[i - 1]), Is.GreaterThan(0.2f));
            }
        }

        /// <summary>Right under the middle of it, a fifth of a second after its shadow begins to grow, with the players' own roll (3.5 m in 0.42 s).</summary>
        [Test]
        public void ARoll_FromRightUnderIt_JustGetsOut()
        {
            _config.PlungeAhead = _config.PlungeAside = 0f;
            var at = new Vector3(3f, 0f, 2f);
            _brain.Begin();
            UntilStrike(RayAttack.Plunge, Players(at));
            _hits.Clear();
            float t = 0f;
            Until(() => _brain.Crashed.HasValue, () =>
            {
                t += Step;
                at.x -= t > 0.2f ? Mathf.Lerp(12.47f, 4.2f, (t - 0.2f) / 0.42f) * Step : 0f;
            }, () => Players(at));
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void WhoeverRunsOn_IsMetWhereTheyWillBe()
        {
            _config.PlungeHere = _config.PlungeAside = 0f;
            var at = new Vector3(0f, 0f, -4f);
            float way = 1f;
            List<BossTarget> Running()
            {
                way = Mathf.Abs(at.x) > 8f ? -Mathf.Sign(at.x) : way;
                at.x += way * 7f * Step;
                return Players(at);
            }

            _brain.Begin();
            int met = 0;
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(Running());
                met += _hits.Count(hit => hit.Blow == RayBlow.Landing && _brain.Attack == RayAttack.Plunge);
                _hits.Clear();
            }

            Assert.That(_brain.Attacks(RayAttack.Plunge), Is.GreaterThan(2));
            Assert.That(met, Is.GreaterThanOrEqualTo(_brain.Attacks(RayAttack.Plunge) / 2));
        }

        [Test]
        public void TheRingOfAPlunge_WaitsUntilWhoeverRolledIsUpAgain()
        {
            List<BossTarget> players = Players(new Vector3(3f, 0f, 2f));
            _brain.Begin();
            UntilStrike(RayAttack.Plunge, players);
            Until(() => _brain.Crashed.HasValue, players, 1f);
            Vector2 at = _brain.Crashed.Value;
            float t = 0f;
            Until(() => _brain.Splashes.Count > 0, () => t += Step, players);
            Assert.That(t, Is.EqualTo(_config.PlungeHeap).Within(0.04f));
            Assert.That(_brain.Splashes[0].At, Is.EqualTo(at));
            Assert.That(_brain.Splashes[0].Big, Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Drift));
            Assert.That(_brain.IsOpen(0) && _brain.IsOpen(1), Is.True);
        }

        [Test]
        public void LaterOn_ItGoesDownAgainAtOnce_ForTheOtherOne()
        {
            _config.PlungeAgain = new[] { 0f, 1f, 1f };
            List<BossTarget> players = Players(new Vector3(6f, 0f, 2f), new Vector3(-6f, 0f, -2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            UntilStrike(RayAttack.Plunge, players);
            int first = _brain.TargetId, openings = _brain.Openings;
            Until(() => _brain.Crashed.HasValue, players, 1f);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Dive));
            Assert.That(_brain.Openings, Is.EqualTo(openings));
            UntilStrike(RayAttack.Plunge, players);
            Assert.That(_brain.TargetId, Is.Not.EqualTo(first));
            Until(() => _brain.Phase == RayPhase.Drift, players, 1f);
            Assert.That(_brain.Openings, Is.EqualTo(openings + 1));
        }

        [Test]
        public void TheWavesOfAnEcho_DrawItsPlunge()
        {
            List<BossTarget> players = Players(new Vector3(9f, 0f, -3f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Deep, players, 60f);
            var echo = new Vector2(-6f, 3f);
            _brain.Stirred(echo, 1f);
            UntilStrike(RayAttack.Plunge, players);
            _hits.Clear();
            Assert.That((_brain.Flight.End - echo).magnitude, Is.LessThan(0.05f));
            Until(() => _brain.Phase == RayPhase.Drift, players, 1f);
            Assert.That(_hits, Is.Empty);
        }

        // ---- What a parry holds, and what it doesn't -------------------------------------------------------------------------

        [Test]
        public void TheSignOfItsBody_CountsDownToItsBlow([Values(RayAttack.Skip, RayAttack.Plunge, RayAttack.Breach)] RayAttack attack)
        {
            _config.PlungeAside = 0f;
            var at = new Vector3(2f, 0f, -3f);
            List<BossTarget> players = Players(at);
            _brain.Begin();
            Until(() => _brain.Phase == (attack == RayAttack.Breach ? RayPhase.Swell : RayPhase.Strike) && _brain.Attack == attack, players, 90f);
            float said = _brain.TimeToBody(at), t = 0f;
            Assert.That(said, Is.GreaterThan(0.3f));
            Assert.That(_brain.TimeToWing(at), Is.EqualTo(-1f), "Never both signs at once.");
            _hits.Clear();
            Until(() => _hits.Count > 0, () => t += Step, players);
            Assert.That(t, Is.EqualTo(said).Within(0.06f));
        }

        [Test]
        public void TheSignOfItsTail_CountsDownToItsBlow([Values(-3f, 0f, 3f)] float aside)
        {
            var players = Players(new Vector3(1f, 0f, 1f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Until(() =>
            {
                players[0] = new BossTarget(0, At(_brain.Pose.Position - _brain.Pose.Forward * 4.5f + _brain.Pose.Right * aside), true);
                return _brain.Phase == RayPhase.Lash;
            }, players);
            float said = _brain.TimeToTail(players[0].Position), t = 0f;
            Assert.That(said, Is.GreaterThan(_config.LashTell - 0.02f));
            _hits.Clear();
            Until(() => _hits.Count > 0, () => t += Step, players);
            Assert.That(_hits[0].Blow, Is.EqualTo(RayBlow.Tail));
            Assert.That(t, Is.EqualTo(said).Within(0.06f));
        }

        [Test]
        public void ARelay_TakesOnlySoMuchInOneOpening()
        {
            var players = Players(new Vector3(2f, 0f, -3f), new Vector3(-2f, 0f, -3f));
            _brain.Together = true;
            _brain.Begin();
            Assert.That(_brain.HurtRelay(0, 10f), Is.False, "shut while it glides");
            UntilStrike(RayAttack.Breach, players);
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Assert.That(_brain.HurtRelay(0, _config.RelayRoomTogether), Is.True);
            Assert.That(_brain.IsOpen(0), Is.False, "full");
            Assert.That(_brain.IsOpen(1), Is.True, "the other flank still counts");
            _brain.HurtRelay(1, _config.RelayRoomTogether);
            Until(() => _brain.Phase != RayPhase.Drift, players, 1f);
        }

        [Test]
        public void ItsRing_StartsWhereItLands()
        {
            var players = Players(new Vector3(1f, 0f, 1f));
            _brain.Begin();
            UntilStrike(RayAttack.Breach, players);
            Vector2 end = _brain.Flight.End;
            Until(() => _brain.Splashes.Any(splash => splash.Big), players, 2f);
            Assert.That((_brain.Splashes.First(splash => splash.Big).At - end).magnitude, Is.LessThan(0.01f));
        }

        [Test]
        public void AWingThatDips_SendsOneStraightWaveOnItsWay_WhichComesWellAfterTheWing()
        {
            var at = new Vector3(0f, 0f, -3f);
            List<BossTarget> players = Players(at);
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            float wing = _brain.TimeToWing(at) + _brain.PhaseTime;
            var dips = new List<RaySplash>();
            RayFlight flight = _brain.Flight;
            Until(() => _brain.PhaseTime >= _config.DipTime, players);
            Vector2 wingSide = _brain.Pose.Right * _brain.Side;
            for (float t = 0f; t < 1.2f; t += Step)
            {
                dips.AddRange(_brain.Splashes.Where(splash => splash.Dip));
                Tick(players);
            }

            Assert.That(dips.Count, Is.EqualTo(1));
            Assert.That(Vector2.Dot(dips[0].At - flight.From, wingSide), Is.GreaterThan(2f), "Under the low wing.");
            Assert.That(Vector2.Dot(dips[0].Way, RayPose.Way(flight.Heading)), Is.GreaterThan(0.99f), "On along its flight, not round about (N407).");
            Vector2 off = new Vector2(at.x, at.z) - dips[0].At;
            Assert.That((off - dips[0].Way * Vector2.Dot(off, dips[0].Way)).magnitude, Is.LessThan(_config.DipHalf), "Whom the wing was for.");
            float wave = _config.DipTime + _config.DipRise + ((new Vector2(at.x, at.z) - dips[0].At).magnitude - 0.8f) / _config.DipSpeed;
            Assert.That(wave - wing, Is.GreaterThan(0.55f), "Time to come down from one jump.");
        }

        [Test]
        public void AWingThatIsBroughtDown_SendsNoWave_OneThatIsOnlyStoppedDoes([Values(true, false)] bool down)
        {
            _config.ParriesToCrash = down ? 1 : 2;
            List<BossTarget> players = Players(new Vector3(0f, 0f, -3f));
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            Until(() => _brain.DipRise > 0f, players, 1f);
            _brain.Parried();
            int waves = 0;
            for (float t = 0f; t < 1f; t += Step)
            {
                Tick(players);
                waves += _brain.Splashes.Count;
            }

            Assert.That(waves, Is.EqualTo(down ? 0 : 1));
        }

        [Test]
        public void KeepingToTheEdge_DrawsASkip()
        {
            var players = Players(new Vector3(0f, 0f, -12f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Strike, players);
            Until(() => _brain.Phase == RayPhase.Glide, players);
            Until(() => _brain.Phase == RayPhase.Strike, players);
            Assert.That(_brain.Attacks(RayAttack.Skip), Is.GreaterThan(0));
        }

        [Test]
        public void StayingBehindIt_MeetsTheTail_AndAJumpClearsIt()
        {
            foreach (float up in new[] { 0f, 1.2f })
            {
                _brain.Reset();
                _hits.Clear();
                var players = Players(new Vector3(1f, 0f, 1f));
                _brain.Begin();
                Until(() => _brain.Phase == RayPhase.Drift, players);
                Until(() =>
                {
                    players[0] = new BossTarget(0, At(_brain.Pose.Position - _brain.Pose.Forward * 4.5f + _brain.Pose.Right), true);
                    return _brain.Phase == RayPhase.Lash;
                }, players);
                _hits.Clear();
                for (float t = 0f; t < _config.LashTell + _config.LashTime + 0.2f; t += Step)
                {
                    players[0] = new BossTarget(0, players[0].Position + Vector3.up * (up - players[0].Position.y), true);
                    Tick(players);
                }

                Assert.That(_hits.Count(hit => hit.Blow == RayBlow.Tail), Is.EqualTo(up > 0f ? 0 : 1), $"{up} m up");
            }
        }

        /// <summary>N406: all along the tail as it is drawn, from one flank round to the other, and nowhere else. To its right and ahead of its middle (m).</summary>
        [TestCase(0f, -6f, true)]
        [TestCase(0f, -9f, true)]
        [TestCase(2.6f, -3.6f, true)]
        [TestCase(-2.6f, -3.6f, true)]
        [TestCase(4f, -5f, true)]
        [TestCase(0f, -11f, false)]
        [TestCase(0f, 4f, false)]
        [TestCase(3.4f, 0.5f, false)]
        [TestCase(-3.4f, 0.5f, false)]
        [TestCase(6f, 3f, false)]
        [TestCase(-6f, 3f, false)]
        public void ItsTail_StrikesWhereItIsSeen(float aside, float ahead, bool struck)
        {
            var players = Players(new Vector3(1f, 0f, 1f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Until(() =>
            {
                players[0] = new BossTarget(0, At(_brain.Pose.Position - _brain.Pose.Forward * 4.5f), true);
                return _brain.Phase == RayPhase.Lash;
            }, players);
            players[0] = new BossTarget(0, At(_brain.Pose.Position + _brain.Pose.Forward * ahead + _brain.Pose.Right * aside), true);
            Assert.That(_brain.TimeToTail(players[0].Position) > 0f, Is.EqualTo(struck), "The sign knows it as well.");
            _hits.Clear();
            float nearest = float.MaxValue;
            for (float t = 0f; t < _config.LashTell + _config.LashTime; t += Step)
            {
                Tick(players);
                if (_brain.LashShare >= 0f)
                {
                    nearest = Mathf.Min(nearest, RayTail.Away(_brain.Pose.Seen(new Vector2(players[0].Position.x, players[0].Position.z)), _brain.Pose.Tail));
                }
            }

            Assert.That(_hits.Count(hit => hit.Blow == RayBlow.Tail), Is.EqualTo(struck ? 1 : 0), $"The tail came as near as {nearest:F2} m.");
        }

        [Test]
        public void TheLineOfItsTail_BendsRoundToTheFlank()
        {
            Assert.That((RayTail.At(0f, 1f) - new Vector2(0f, -RayTail.Root - RayTail.Length)).magnitude, Is.LessThan(0.001f), "Straight behind it");
            Vector2 end = RayTail.At(_config.SweepAngle, 1f);
            Assert.That(end.x, Is.GreaterThan(3f), "To its right");
            Assert.That(end.y, Is.GreaterThan(-1f), "Past its relays");
            Assert.That(RayTail.Away(RayTail.At(70f, 0.6f), 70f), Is.LessThan(0.001f));
            Assert.That(RayTail.Away(new Vector2(0f, 0f), 0f), Is.EqualTo(RayTail.Root).Within(0.001f));
        }

        [Test]
        public void Together_ItGoesAfterEachInTurn()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, -3f));
            _brain.Together = true;
            _brain.Begin();
            var targets = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                Until(() => _brain.Phase == RayPhase.Strike, players);
                targets.Add(_brain.TargetId);
                Until(() => _brain.Phase == RayPhase.Glide, players);
            }

            Assert.That(targets, Is.EqualTo(new[] { 0, 1, 0, 1 }));
        }

        [Test]
        public void Together_WhenBothRelaysAreSpent_ItSlapsTheWater()
        {
            var players = Players(new Vector3(2f, 0f, -3f), new Vector3(-2f, 0f, -3f));
            _brain.Together = true;
            _brain.Begin();
            UntilStrike(RayAttack.Breach, players);
            Until(() => _brain.Phase == RayPhase.Drift, players);
            _brain.HurtRelay(0, _config.RelayRoomTogether);
            _brain.HurtRelay(1, _config.RelayRoomTogether);
            Until(() => _brain.Phase == RayPhase.Slap, players, 1f);
            Until(() => _brain.Splashes.Count > 0, players, 1f);
            Assert.That(_brain.PhaseTime, Is.GreaterThanOrEqualTo(_config.SlapTell), "not before its wings have been up");
            Assert.That(_brain.Splashes.Count, Is.EqualTo(2), "One straight wave from each wing (N407)");
            foreach (RaySplash wave in _brain.Splashes)
            {
                Assert.That(wave.IsFront, Is.True);
                Assert.That(Mathf.Abs(Vector2.Dot(wave.Way, _brain.Pose.Forward)), Is.LessThan(0.01f), "Out to its side");
                Assert.That(Vector2.Dot(wave.At - _brain.Pose.Position, wave.Way), Is.GreaterThan(0f), "From under the wing on that side");
            }

            Assert.That(Vector2.Dot(_brain.Splashes[0].Way, _brain.Splashes[1].Way), Is.LessThan(-0.99f), "To its left and to its right");
            Until(() => _brain.Phase == RayPhase.Glide, players, 1f);
        }

        [Test]
        public void ASaltShelf_IsNoRefuge()
        {
            var players = Players(new Vector3(-3f, 0.75f, 3f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Strike, players);
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(players);
            }

            Assert.That(_brain.Attacks(RayAttack.Rake), Is.Zero, "its wing would pass under them");
            Assert.That(_brain.Attacks(RayAttack.Skip), Is.GreaterThan(2));
            Assert.That(_hits.Count, Is.GreaterThan(5));
        }

        // ---- A player's echo ------------------------------------------------------------------------------------------

        [Test]
        public void TheWavesOfAnEcho_DrawIt_AwayFromThePlayer_AndNotTwiceRunning()
        {
            var player = new Vector3(7f, 0f, -4f);
            var echo = new Vector2(-6f, 3f);
            var players = Players(player);
            _brain.Begin();
            Tick(players);
            _brain.Stirred(echo, 1f);
            Assert.That(_brain.IsLured, Is.True);
            Until(() => _brain.Phase == RayPhase.Strike, players);
            Assert.That(_brain.Flight.Attack, Is.EqualTo(RayAttack.Breach));
            Assert.That((_brain.Flight.From - echo).magnitude, Is.LessThan(1.5f));
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Assert.That(_hits, Is.Empty, "it came up under nobody");

            Until(() => _brain.Phase == RayPhase.Glide, players);
            _brain.Stirred(echo, 1f);
            Assert.That(_brain.IsLured, Is.False);
        }

        [Test]
        public void TheWavesOfAnEcho_BreakItsReflection_OnceTheyReachIt()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            Until(() => _brain.EchoUp, players);
            Vector2 at = _brain.EchoPose.Position + new Vector2(5f, 0f);
            _brain.Stirred(at, 4f);
            Assert.That(_brain.EchoUp, Is.True, "not there yet");
            _brain.Stirred(at, 5.5f);
            Assert.That(_brain.EchoUp, Is.False);
            Assert.That(_brain.Broken, Is.EqualTo(1));
        }

        [Test]
        public void AnEcho_StirsTheWater_WhereItAppears_AsItGoes_AndAsItLands()
        {
            var wade = new EchoWade(_config);
            Assert.That(wade.Tick(Step, false, Vector2.zero, 0f), Is.False);
            Assert.That(wade.Tick(Step, true, Vector2.zero, 0f), Is.True, "as it appears");
            Assert.That(wade.Tick(Step, true, Vector2.zero, 0f), Is.False);
            Assert.That(wade.Tick(Step, true, new Vector2(_config.WadeStride + 0.1f, 0f), 0f), Is.True, "some way on");
            Assert.That(wade.Tick(_config.WadeEvery + 0.1f, true, new Vector2(_config.WadeStride + 0.1f, 0f), 1f), Is.False, "in the air");
            Assert.That(wade.Tick(Step, true, new Vector2(_config.WadeStride + 0.1f, 0f), 0f), Is.True, "as it lands");
        }

        // ---- Its reflection -------------------------------------------------------------------------------------------

        [Test]
        public void ItsReflection_RepeatsTheAttack_OnTheOtherPlayer_FromTheOtherSide()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift, players);
            Assert.That(_brain.EchoUp, Is.False, "not while it is whole");
            _brain.ChargeLeft = 0.55f;
            Until(() => _brain.Phase == RayPhase.Glide, players);
            Until(() => _brain.EchoUp, players);
            RayAttack attack = _brain.Attack;
            int target = _brain.TargetId;
            Assert.That(_brain.EchoAttack, Is.EqualTo(attack == RayAttack.Plunge ? RayAttack.Breach : attack));
            _hits.Clear();
            Until(() => !_brain.EchoUp, players, 6f);
            Assert.That(_hits.Any(hit => hit.ByEcho && hit.Id != target), Is.True);
        }

        /// <summary>N308: it belongs to the second part, also in the numbers the game really uses.</summary>
        [Test]
        public void ItsReflection_NeverComesInTheFirstPart([Values(true, false)] bool together)
        {
            var real = UnityEditor.AssetDatabase.LoadAssetAtPath<MirrorRayConfig>("Assets/Echo/Config/MirrorRay.asset");
            Assert.That(real.EchoFromTogether, Is.LessThanOrEqualTo(real.Stages[0]));
            Assert.That(real.EchoFrom, Is.LessThanOrEqualTo(real.Stages[0]));
            Assert.That(real.TogetherFrom, Is.LessThan(real.EchoFromTogether));
            var brain = new MirrorRayBrain(real, Pool, 0f) { Together = together };
            List<BossTarget> players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            brain.Begin();
            brain.ChargeLeft = real.Stages[0] + 0.01f;
            for (float t = 0f; t < 60f; t += Step)
            {
                brain.Tick(Step, players);
                Assert.That(brain.EchoUp, Is.False);
            }
        }

        [Test]
        public void ItNeverStrikesAgain_WhileItsReflectionIsStillComing()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(players);
                Assert.That(_brain.EchoUp && (_brain.Phase == RayPhase.Aim || _brain.Phase == RayPhase.Strike || _brain.Phase == RayPhase.Dive), Is.False, $"{_brain.Phase} at {t:F2} s");
            }

            Assert.That(_brain.Echoes, Is.GreaterThan(3));
        }

        [Test]
        public void ParryingTheReflection_BreaksIt()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            Until(() => _brain.EchoUp, players);
            _brain.EchoParried();
            Assert.That(_brain.EchoUp, Is.False);
        }

        [Test]
        public void Settling_ClearsEverythingItHadBegun()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            Until(() => _brain.EchoUp, players);
            _brain.Settle();
            _hits.Clear();
            for (float t = 0f; t < 6f; t += Step)
            {
                Tick(players);
                Assert.That(_brain.Splashes, Is.Empty);
            }

            Assert.That(_brain.EchoUp, Is.False);
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Settled));
            Assert.That(_brain.Pose.Height, Is.InRange(-0.2f, 0.3f), "Flat on the water, for all to see it burst.");
            Assert.That(Vector2.Distance(_brain.Pose.Position, _brain.SettledAt), Is.LessThan(0.01f), "Where its piece of the crown rises.");
        }

        [Test]
        public void AfterAWipe_ItIsWholeAndWaits()
        {
            var players = Players(new Vector3(4f, 0f, -3f));
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Drift, players);
            _brain.ChargeLeft = 0.2f;
            _brain.Reset();
            _hits.Clear();
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Waiting));
            Assert.That(_brain.ChargeLeft, Is.EqualTo(1f));
            for (float t = 0f; t < 20f; t += Step)
            {
                Tick(players);
            }

            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Waiting));
            Assert.That(_brain.Pose.Height, Is.GreaterThan(2f));
            Assert.That(_hits, Is.Empty);
        }

        // ---- Several attacks in a row (N351) ----------------------------------------------------------------------------

        static readonly float[] Three = { 0f, 0f, 1f }, Five = { 0f, 0f, 0f, 0f, 1f };

        [Test]
        public void ThreeInARow_EachWithItsWholeWarning_AndThenItLiesThereLonger([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            _config.RakeOpen = _config.BreachOpen = _config.SkipOpen = 2f;
            _brain = new MirrorRayBrain(_config, Pool, 0f, seed);
            _brain.Chain.Set(Three, 0.2f, 0.2f);
            List<BossTarget> players = Players(new Vector3(2f, 0f, -3f));
            _brain.Begin();
            int attacks = 0;
            RayPhase phase = _brain.Phase;
            RayAttack attack = _brain.Attack;
            float lasted = 0f;
            Until(() => _brain.Phase == RayPhase.Drift, () =>
            {
                if (_brain.Phase != phase)
                {
                    float least = phase == RayPhase.Aim ? attack == RayAttack.Skip ? _config.SkipTell : _config.RakeTell
                        : phase == RayPhase.Swell ? _config.SwellTime : phase == RayPhase.Lash ? _config.LashTell + _config.LashTime : phase == RayPhase.Turn ? 0.2f : 0f;
                    Assert.That(lasted, Is.GreaterThan(least - 0.03f), $"{phase}, {attack}");
                    Assert.That(phase != RayPhase.Turn || lasted < _config.RowMost + 0.03f, Is.True, "Straight on to the next.");
                    phase = _brain.Phase;
                    attacks += phase == RayPhase.Aim || phase == RayPhase.Dive || phase == RayPhase.Lash ? 1 : 0;
                }

                attack = _brain.Attack;
                lasted = _brain.PhaseTime;
                Assert.That(_brain.IsOpen(0) || _brain.IsOpen(1), Is.False);
            }, players);

            Assert.That(attacks, Is.EqualTo(3));
            Assert.That(_brain.IsOpen(0) && _brain.IsOpen(1), Is.True);
            float open = 0f;
            Until(() => _brain.Phase != RayPhase.Drift, () => open += Step, players);
            Assert.That(open, Is.EqualTo(2f * 1.4f).Within(0.05f));
            Assert.That(_brain.Phase, Is.Not.EqualTo(RayPhase.Turn));
        }

        [Test]
        public void AParryThatBringsItDown_EndsItsRow_OneThatOnlyStopsTheBlowDoesNot([Values(true, false)] bool down)
        {
            _config.ParriesToCrash = down ? 1 : 2;
            _brain.Chain.Set(Five, 0.2f, 0.2f);
            List<BossTarget> players = Players(new Vector3(2f, 0f, -3f));
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            _brain.Parried();
            Until(() => _brain.Phase != RayPhase.Strike, players, 2f);
            Assert.That(_brain.Phase, Is.EqualTo(down ? RayPhase.Drift : RayPhase.Turn));
            Assert.That(_brain.Chain.IsRunning, Is.EqualTo(!down));
            if (!down)
            {
                return;
            }

            Assert.That(_brain.IsOpen(0) && _brain.IsOpen(1), Is.True);
            float open = 0f;
            Until(() => _brain.Phase != RayPhase.Drift, () => open += Step, players);
            Assert.That(open, Is.EqualTo(_config.CrashOpen).Within(0.05f), "Never cut short.");
            Assert.That(_brain.Phase, Is.Not.EqualTo(RayPhase.Turn));
        }

        [Test]
        public void ANewPart_EndsItsRow([Values(RayPhase.Strike, RayPhase.Turn)] RayPhase during)
        {
            _brain.Chain.Set(Five, 0.2f, 0.2f);
            List<BossTarget> players = Players(new Vector3(2f, 0f, -3f));
            _brain.Begin();
            Until(() => _brain.Phase == during, players);
            _brain.ChargeLeft = 0.5f;
            Until(() => _brain.Phase != during, players, 2f);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Drift));
            Assert.That(_brain.Chain.IsRunning, Is.False);
        }

        [Test]
        public void LuringItWithAnEcho_EndsItsRow()
        {
            _brain.Chain.Set(Five, 0.2f, 0.2f);
            List<BossTarget> players = Players(new Vector3(7f, 0f, -4f));
            _brain.Begin();
            Tick(players);
            _brain.Stirred(new Vector2(-6f, 3f), 1f);
            Until(() => _brain.Phase == RayPhase.Strike, players);
            Until(() => _brain.Phase != RayPhase.Strike, players, 2f);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Drift));
        }

        [Test]
        public void LaterOn_FiveAtMost_NeverThreeAlike_AndTheDeepOnlyAtTheEnd([Values(1, 2, 3)] int seed, [Values(true, false)] bool together)
        {
            _brain = new MirrorRayBrain(_config, Pool, 0f, seed) { Together = together };
            _brain.Chain.Set(Five, 0.2f, 0.2f);
            List<BossTarget> players = together ? Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f)) : Players(new Vector3(4f, 0f, -3f));
            _brain.Begin();
            _brain.ChargeLeft = 0.2f;
            var row = new List<string>();
            int longest = 0, deep = 0;
            RayPhase before = _brain.Phase;
            for (float t = 0f; t < 150f; t += Step)
            {
                Tick(players);
                RayPhase now = _brain.Phase;
                if (now == before)
                {
                    continue;
                }

                if (now == RayPhase.Drift)
                {
                    row.Clear();
                }
                else if (now == RayPhase.Aim || now == RayPhase.Dive || now == RayPhase.Lash && before == RayPhase.Turn)
                {
                    row.Add(now == RayPhase.Lash ? "Tail" : _brain.Attack.ToString());
                    string so = string.Join(", ", row);
                    int last = row.Count - 1, plunges = row.IndexOf(nameof(RayAttack.Plunge));
                    Assert.That(row.Count, Is.LessThanOrEqualTo(BossChain.Longest), so);
                    Assert.That(last < 2 || row[last] != row[last - 1] || row[last] != row[last - 2], Is.True, so);
                    Assert.That(plunges < 0 || plunges == last, Is.True, so);
                    longest = Mathf.Max(longest, row.Count);
                    deep += plunges < 0 ? 0 : 1;
                }

                before = now;
            }

            Assert.That(longest, Is.EqualTo(BossChain.Longest));
            Assert.That(deep, Is.GreaterThan(0));
        }

        [Test]
        public void WithoutRows_ItLiesThereAfterEveryAttack()
        {
            List<BossTarget> players = Players(new Vector3(2f, 0f, -3f));
            _brain.Begin();
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(players);
                Assert.That(_brain.Phase, Is.Not.EqualTo(RayPhase.Turn));
            }

            Assert.That(_brain.Openings, Is.GreaterThan(4));
        }
    }
}
