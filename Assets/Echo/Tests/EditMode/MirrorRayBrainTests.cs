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
            Assert.That(_brain.Attacks(RayAttack.Breach), Is.GreaterThan(1));
            Assert.That(_brain.Attacks(RayAttack.Skip), Is.GreaterThan(0));
            Assert.That(_hits.Count, Is.GreaterThan(5), "someone who never moves is hit by nearly everything");
        }

        [Test]
        public void EveryOpeningEndsWithinReach()
        {
            // Wherever they stand, what they must strike comes down inside the pool.
            foreach (Vector3 place in new[] { Vector3.zero, new Vector3(14f, 0f, 3f), new Vector3(-13f, 0f, -5f), new Vector3(0f, 0f, 12f), new Vector3(2f, 0f, -11.5f) })
            {
                _brain.Reset();
                var players = Players(place);
                _brain.Begin();
                for (float t = 0f; t < 40f; t += Step)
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
        public void ARake_OpensTheRelayOfTheSideItUsed_AParryOpensBoth()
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
            _brain.Parried();
            Tick(players);
            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Drift));
            Assert.That(_brain.IsOpen(MirrorRayBrain.Left) && _brain.IsOpen(MirrorRayBrain.Right), Is.True);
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
        public void AWingThatDips_SendsOneWaveFromThere_WhichComesWellAfterTheWing()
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
            float wave = _config.DipTime + _config.DipRise + ((new Vector2(at.x, at.z) - dips[0].At).magnitude - 0.8f) / _config.DipSpeed;
            Assert.That(wave - wing, Is.GreaterThan(0.55f), "Time to come down from one jump.");
        }

        [Test]
        public void AParriedWing_SendsNoWave()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -3f));
            _brain.Begin();
            UntilStrike(RayAttack.Rake, players);
            Until(() => _brain.DipRise > 0f, players, 1f);
            _brain.Parried();
            for (float t = 0f; t < 1f; t += Step)
            {
                Tick(players);
                Assert.That(_brain.Splashes, Is.Empty);
            }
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
            _brain.ChargeLeft = 0.7f;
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
            _brain.ChargeLeft = 0.7f;
            Until(() => _brain.Phase == RayPhase.Glide, players);
            Until(() => _brain.EchoUp, players);
            RayAttack attack = _brain.Attack;
            int target = _brain.TargetId;
            Assert.That(_brain.EchoAttack, Is.EqualTo(attack));
            _hits.Clear();
            Until(() => !_brain.EchoUp, players, 6f);
            Assert.That(_hits.Any(hit => hit.ByEcho && hit.Id != target), Is.True);
        }

        [Test]
        public void ItNeverStrikesAgain_WhileItsReflectionIsStillComing()
        {
            var players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.7f;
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
            _brain.ChargeLeft = 0.7f;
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
            _brain.ChargeLeft = 0.7f;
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
    }
}
