using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class MillHareBrainTests
    {
        static readonly Vector3 Centre = new Vector3(13f, 0f, 208f);
        static readonly Vector3 Home = new Vector3(13f, 0f, 210f);
        static readonly Vector3 Spot = new Vector3(13f, 0f, 204f);
        const float Dt = 1f / 120f;
        const float Run = 7f;

        MillHareConfig _config;
        MillHareBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MillHareConfig>();
            _brain = new MillHareBrain(_config, Centre, Home, Vector3.back);
        }

        [TearDown]
        public void TearDown()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            Object.DestroyImmediate(_config);
        }

        static BossTarget[] At(params Vector3[] positions) => positions.Select((p, i) => new BossTarget(i, p, true)).ToArray();

        /// <summary>Ticks until the condition holds, with players who may move; returns every event on the way.</summary>
        List<HareEvent> RunUntil(System.Func<bool> condition, System.Func<BossTarget[]> players, float maxSeconds = 20f, string what = "Condition reached.")
        {
            var events = new List<HareEvent>();
            for (float t = 0f; t < maxSeconds && !condition(); t += Dt)
            {
                events.AddRange(_brain.Tick(Dt, players()));
            }

            Assert.That(condition(), Is.True, what);
            return events;
        }

        List<HareEvent> RunUntil(System.Func<bool> condition, BossTarget[] players, float maxSeconds = 20f, string what = "Condition reached.") =>
            RunUntil(condition, () => players, maxSeconds, what);

        List<HareEvent> RunFor(float seconds, System.Func<BossTarget[]> players)
        {
            var events = new List<HareEvent>();
            for (float t = 0f; t < seconds; t += Dt)
            {
                events.AddRange(_brain.Tick(Dt, players()));
            }

            return events;
        }

        List<HareEvent> RunFor(float seconds, BossTarget[] players) => RunFor(seconds, () => players);

        /// <summary>From the start of the fight to the end of its first great leap.</summary>
        List<HareEvent> FirstLeap(BossTarget[] players)
        {
            _brain.Begin();
            return RunUntil(() => _brain.Phase == HarePhase.Recover, players);
        }

        /// <summary>Past its first leap and out of its armour, standing in the first moment after it.</summary>
        void GoBare(BossTarget[] players)
        {
            FirstLeap(players);
            _brain.HealthLeft = 0.45f;
            RunUntil(() => _brain.IsBare && _brain.Phase != HarePhase.Shed, players, what: "Out of its armour.");
        }

        /// <summary>A player who runs round it at this distance, wherever it goes, and stays on the court.</summary>
        System.Func<BossTarget[]> Circling(float distance)
        {
            Vector3 at = Spot;
            return () =>
            {
                Vector3 from = at - _brain.Position;
                from = from.sqrMagnitude > 0.01f ? from.normalized : Vector3.back;
                Vector3 want = _brain.Position + Quaternion.Euler(0f, 25f, 0f) * from * distance;
                at += Vector3.ClampMagnitude(want - at, Run * Dt);
                at = Centre + Vector3.ClampMagnitude(at - Centre, 8.6f);
                return At(at);
            };
        }

        [Test]
        public void Dormant_UntilBegun_ThenItDrums_AndTheFirstAttackIsTheGreatLeap_EvenWithAPlayerRightBehind()
        {
            BossTarget[] players = At(Home + Vector3.forward * 1.5f); // behind: the Hare faces back (south)
            Assert.That(_brain.Tick(1f, players), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Dormant));

            _brain.Begin();
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Tell, players, 3f);
            Assert.That(events.Count(e => e.Kind == HareEventKind.Drum), Is.EqualTo(3), "Its foot strikes as often as in the take.");
            Assert.That(events.All(e => e.Hits.Count == 0), Is.True, "Drumming hurts nobody.");
            Assert.That(_brain.Leaping, Is.EqualTo(HareLeap.Big));
        }

        [Test]
        public void Leap_ComesDownWhereARunnerIsGoing_NotWhereTheyWere()
        {
            Vector3 at = new Vector3(8f, 0f, 205f);
            System.Func<BossTarget[]> runner = () => At(at);
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Tell && _brain.PhaseTime > 0.2f, runner);
            System.Func<BossTarget[]> running = () => At(at += Vector3.right * (Run * 0.8f * Dt));
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, running);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Landing).Hits, Is.EquivalentTo(new[] { 0 }), "Just walking on doesn't get out of its way.");
        }

        [Test]
        public void Leap_OnceItIsInTheAir_ItsPlaceStays_AndTurningBackDodgesIt()
        {
            Vector3 at = new Vector3(8f, 0f, 205f);
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Leap, () => At(at += _brain.Phase == HarePhase.Tell ? Vector3.right * (5f * Dt) : Vector3.zero));
            Vector3 lands = _brain.LandsAt;
            Assert.That(_brain.TargetLocked, Is.True);
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, () => At(at += Vector3.left * (Run * Dt)));
            Assert.That(_brain.LandsAt, Is.EqualTo(lands));
            Assert.That(events.Single(e => e.Kind == HareEventKind.Landing).Hits, Is.Empty, "Whoever turns round in time is clear.");
        }

        [Test]
        public void Leap_ArcsAndHitsEachPlayerInsideOnce_AtTouchdown()
        {
            Vector3 a = Spot, b = a + Vector3.right * (_config.LandingRadius - 0.05f), outside = a + Vector3.left * (_config.LandingRadius + 0.05f);
            BossTarget[] players = At(a, b, outside);
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Leap, players);
            RunFor(_config.LeapDuration * 0.5f, players);
            Assert.That(_brain.Height, Is.GreaterThan(_config.LeapHeight * 0.9f), "Highest halfway.");
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Recover, players);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Landing).Hits, Is.EquivalentTo(new[] { 0, 1 }), "Both players inside; not the one outside.");
            Assert.That(_brain.Height, Is.EqualTo(0f));
        }

        [Test]
        public void Leap_NeverLeavesTheCourt()
        {
            FirstLeap(At(Centre + Vector3.right * 20f));
            Assert.That(Vector3.Distance(_brain.Position, Centre), Is.EqualTo(_config.ArenaRadius - _config.ArenaMargin).Within(0.01f));
        }

        [Test]
        public void AfterAGreatLeap_ItIsWinded_AndABlowCountsInFull()
        {
            Assert.That(_brain.DamageShare, Is.EqualTo(_config.GuardedShare));
            FirstLeap(At(Spot));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.DamageShare, Is.EqualTo(1f));
            BossTarget[] behind = At(_brain.Position - _brain.Facing * 2f);
            Assert.That(RunFor(_config.RecoverDuration - 0.05f, behind), Is.Empty, "Nothing happens to anybody meanwhile.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Recover));
        }

        [Test]
        public void BackKick_HitsOnlyInTheRearCone_AndThenItLiesOpen()
        {
            FirstLeap(At(Spot));
            Vector3 back = -_brain.Facing, hare = _brain.Position;
            Vector3 Rotate(float degrees) => Quaternion.Euler(0f, degrees, 0f) * back;
            BossTarget[] players = At(hare + Rotate(_config.KickHalfAngle - 5f) * 2.5f, hare + Rotate(_config.KickHalfAngle + 5f) * 2f, hare + back * (_config.KickRange + 0.1f));
            RunUntil(() => _brain.Phase != HarePhase.Recover, players);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.BackKick), "It doesn't leave somebody standing behind it.");
            Assert.That(RunFor(MillHareBrain.KickAt - 0.05f, players), Is.Empty, "A whole second to get away.");
            List<HareEvent> events = RunFor(0.1f, players);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Kick).Hits, Is.EquivalentTo(new[] { 0 }), "The flanks and what is out of reach are safe.");
            Assert.That(_brain.IsOpen, Is.False);
            RunFor(MillHareBrain.KickFlop - MillHareBrain.KickAt, players);
            Assert.That(_brain.IsOpen, Is.True, "On its belly.");
        }

        [Test]
        public void SomebodyWhoWalksCirclesRoundIt_IsStruck_AgainAndAgain([Values(2.4f, 4f, 6f)] float distance)
        {
            // It chooses by chance: over ten fights no luck is left in it.
            const int Fights = 10;
            int hits = 0;
            for (int seed = 1; seed <= Fights; seed++)
            {
                _brain = new MillHareBrain(_config, Centre, Home, Vector3.back, seed);
                _brain.Begin();
                hits += RunFor(40f, Circling(distance)).Count(e => e.Hits.Count > 0);
            }

            Assert.That(hits, Is.GreaterThanOrEqualTo(4 * Fights), $"Circles at {distance} m are no safe place.");
        }

        [Test]
        public void Circles_AreAnsweredWithTheSweep_LowEnoughToJump([Values(false, true)] bool jumps)
        {
            FirstLeap(At(Spot));
            System.Func<BossTarget[]> circles = Circling(2.6f);
            RunUntil(() => _brain.Phase == HarePhase.Sweep, circles, 30f, "It sweeps.");
            BossTarget still = circles()[0];
            Vector3 beside = _brain.Position + (still.Position - _brain.Position).normalized * 2f + Vector3.up * (jumps ? 1f : 0f);
            List<HareEvent> events = RunFor(MillHareBrain.SweepEnd + 0.1f, At(beside));
            Assert.That(events.Where(e => e.Kind == HareEventKind.Sweep).Sum(e => e.Hits.Count), Is.EqualTo(jumps ? 0 : 1), "Once round, once struck.");
        }

        [Test]
        public void ASweepThatMetNobody_LeavesItSwaying_Open_AndAParriedOneDoesNot([Values(false, true)] bool jumps)
        {
            FirstLeap(At(Spot));
            RunUntil(() => _brain.Phase == HarePhase.Sweep, Circling(2.6f), 30f, "It sweeps.");
            BossTarget[] near = At(_brain.Position + _brain.Facing * 2f + Vector3.up * (jumps ? 1f : 0f));
            RunFor(MillHareBrain.SweepEnd + 0.02f, near);
            Assert.That(_brain.Parried(), Is.False, "Stopped, and no more.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Sweep));
            Assert.That(_brain.IsOpen, Is.EqualTo(jumps));
            float open = 0f;
            for (float t = 0f; t < 2f && _brain.Phase == HarePhase.Sweep; t += Dt)
            {
                _brain.Tick(Dt, near);
                open += _brain.IsOpen ? Dt : 0f;
            }

            Assert.That(open, jumps ? Is.GreaterThan(_config.SweepDizzy) : Is.Zero);
        }

        [Test]
        public void AParriedKick_IsStopped_AndEndsOnItsBellyAllTheSame()
        {
            FirstLeap(At(Spot));
            BossTarget[] behind = At(_brain.Position - _brain.Facing * 2.5f);
            RunUntil(() => _brain.Phase == HarePhase.BackKick && _brain.PhaseTime > MillHareBrain.KickAt, behind);
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.BackKick));
            RunUntil(() => _brain.IsOpen, behind, 1f, "On its belly.");
        }

        [Test]
        public void ItsWeight_IsToldAsHeavy_NeverTogetherWithABlowOneCanParry()
        {
            System.Func<BossTarget[]> pair = () => At(Centre + Vector3.right * 4f, Centre + Vector3.left * 4f);
            _brain.Begin();
            var told = new HashSet<string>();
            float heavy = 0f;
            for (float t = 0f; t < 90f; t += Dt)
            {
                _brain.HealthLeft = t < 30f ? 1f : 0.4f;
                foreach (HareEvent now in _brain.Tick(Dt, pair()))
                {
                    if (now.Kind == HareEventKind.Landing || now.Kind == HareEventKind.Slam || now.Kind == HareEventKind.Shed)
                    {
                        Assert.That(heavy, Is.InRange(0f, 0.05f), $"{now.Kind}: told to the moment it lands.");
                        told.Add(now.Kind.ToString());
                    }
                }

                _brain.ReckonBlow(pair());
                Assert.That(_brain.NextBlow > 0f && _brain.NextHeavy > 0f, Is.False, _brain.Phase.ToString());
                heavy = _brain.NextHeavy;
                if (_brain.Phase == HarePhase.Leap && _brain.Leaping != HareLeap.Rim || _brain.Phase == HarePhase.Perch)
                {
                    Assert.That(heavy, Is.GreaterThan(0f), _brain.Phase.ToString());
                }
            }

            Assert.That(told, Does.Contain(nameof(HareEventKind.Landing)).And.Contain(nameof(HareEventKind.Shed)));
        }

        /// <summary>The place on the court that is furthest from it.</summary>
        BossTarget[] FarAway()
        {
            Vector3 off = Centre - _brain.Position;
            return At(Centre + (off.sqrMagnitude > 0.01f ? off.normalized : Vector3.back) * 8.4f);
        }

        [Test]
        public void SomebodyWhoStaysFarAway_GetsPavingStones()
        {
            FirstLeap(FarAway());
            RunUntil(() => _brain.Flying.Count > 0, FarAway, 60f, "It shoots stones.");
            Assert.That(_brain.Flying.Count, Is.EqualTo(_config.Stones));

            MillHareStone stone = _brain.Flying[_config.Stones / 2];
            Vector3 ahead = stone.Position + stone.Velocity.normalized * 2f;
            ahead.y = 0f;
            HareEvent hit = RunFor(0.25f, At(ahead)).Single(e => e.Kind == HareEventKind.StoneHit);
            Assert.That(hit.Hits, Is.EquivalentTo(new[] { 0 }));
        }

        [Test]
        public void AParriedStone_FliesBack_AndKnocksItDown()
        {
            FirstLeap(FarAway());
            RunUntil(() => _brain.Flying.Count > 0, FarAway, 60f, "It shoots stones.");
            MillHareStone stone = _brain.Flying[_config.Stones / 2];
            _brain.ParriedStone(stone.Id);
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Reel, FarAway, 2f, "Its own stone knocks it down.");
            Assert.That(events.Count(e => e.Kind == HareEventKind.StoneHome), Is.EqualTo(1));
            Assert.That(_brain.IsOpen, Is.True);
        }

        [Test]
        public void SomebodyWhoChargesBeforeIt_IsLeaptOver_AndKickedFromBehind()
        {
            FirstLeap(At(Spot));
            RunUntil(() => _brain.Phase == HarePhase.Idle, At(Centre + Vector3.right * 4f));
            Vector3 at = _brain.Position + (Centre - _brain.Position).normalized * 3.5f;
            List<HareEvent> events = RunUntil(() => _brain.Kicks > 0, () =>
            {
                _brain.Watch.Charging.Add(0);
                return At(at);
            }, 8f, "It kicks.");
            Assert.That(_brain.Vaults, Is.EqualTo(1));
            Assert.That(events.Where(e => e.Kind == HareEventKind.Landing).All(e => e.Hits.Count == 0), Is.True, "Over them, not onto them.");
            events = RunUntil(() => _brain.PhaseTime > MillHareBrain.KickAt, At(at));
            Assert.That(events.Single(e => e.Kind == HareEventKind.Kick).Hits, Is.EquivalentTo(new[] { 0 }), "Still charging: kicked.");
        }

        [Test]
        public void TheLastPunchParried_ThrowsItOnItsHaunches_TheOneBeforeItIsOnlyStopped()
        {
            FirstLeap(At(Spot));
            System.Func<BossTarget[]> before = () => At(_brain.Position + _brain.Facing * 2.4f);
            RunUntil(() => _brain.Phase == HarePhase.Box, before, 30f, "It boxes whoever stands before it.");
            List<HareEvent> events = RunUntil(() => _brain.PhaseTime > 0.55f, before);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Jab).Hits, Is.EquivalentTo(new[] { 0 }));
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Box), "It goes on.");

            events = RunUntil(() => _brain.PhaseTime > 0.88f, before);
            Assert.That(events.Single(e => e.Kind == HareEventKind.Jab).Hits, Is.EquivalentTo(new[] { 0 }));
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Reel));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(RunFor(_config.ReelTime - 0.05f, before), Is.Empty);
        }

        [Test]
        public void InItsArmour_ASlowBlowThatAsksToBeParried_ComesFirst_AndAgain_AndNeverWithoutIt()
        {
            System.Func<BossTarget[]> pair = () => At(Centre + Vector3.right * 4f, Centre + Vector3.left * 4f);
            FirstLeap(pair());
            RunUntil(() => _brain.Phase == HarePhase.Haymaker, pair, 12f, "Everyone meets it early.");
            RunUntil(() => _brain.Haymakers >= 3, pair, 30f, "And it comes round again.");

            _brain.HealthLeft = 0.4f;
            RunUntil(() => _brain.IsBare, pair);
            int then = _brain.Haymakers;
            RunFor(60f, pair);
            Assert.That(_brain.Haymakers, Is.EqualTo(then));
        }

        [Test]
        public void TheSlowBlow_MeetsWhoeverStandsStill_AndParried_ItLiesOpenForLonger([Values(false, true)] bool parried)
        {
            BossTarget[] still = At(Spot);
            FirstLeap(still);
            RunUntil(() => _brain.Phase == HarePhase.Haymaker, still);
            float told = 0f, glint = 0f;
            HareEvent blow = default;
            while (_brain.Phase == HarePhase.Haymaker && blow.Hits == null)
            {
                blow = _brain.Tick(Dt, still).FirstOrDefault(e => e.Kind == HareEventKind.Haymaker);
                _brain.ReckonBlow(still);
                told += Dt;
                glint += _brain.NextBlow > 0f && _brain.NextBlow <= _config.ParryCueTime ? Dt : 0f;
            }

            Assert.That(blow.Hits, Is.EquivalentTo(new[] { 0 }));
            Assert.That(told, Is.GreaterThan(1.2f), "Slow enough for anybody to see it coming.");
            Assert.That(glint, Is.EqualTo(_config.ParryCueTime).Within(0.03f), "Its fist glints before the blow.");
            if (parried)
            {
                _brain.Parried();
            }

            float open = 0f;
            for (float t = 0f; t < 4f && _brain.Phase != HarePhase.Tell && _brain.Phase != HarePhase.Idle; t += Dt)
            {
                Assert.That(_brain.Tick(Dt, still).All(e => e.Hits.Count == 0), Is.True, "Nothing else comes with it.");
                open += _brain.IsOpen ? Dt : 0f;
            }

            Assert.That(open, Is.InRange(parried ? _config.HaymakerReel - 0.1f : 0.3f, parried ? 4f : 1f), "A parry is worth more than getting out of its way.");
        }

        [Test]
        public void AtHalfItsHealth_ItBursts_OutOfItsArmour_AndDivesOffTheWall()
        {
            FirstLeap(At(Spot));
            Assert.That(_brain.IsBare, Is.False);
            _brain.HealthLeft = 0.49f;
            List<HareEvent> events = RunUntil(() => _brain.Phase == HarePhase.Perch, At(Spot), 10f, "The first thing it does without its armour.");
            Assert.That(events.Count(e => e.Kind == HareEventKind.Shed), Is.EqualTo(1));
            Assert.That(_brain.IsBare, Is.True);
            Assert.That(Vector3.Distance(_brain.Position, Centre), Is.EqualTo(_config.RimRadius).Within(0.05f), "On the wall round the court.");
            Assert.That(_brain.Height, Is.EqualTo(_config.RimHeight).Within(0.01f));

            events = RunUntil(() => _brain.Phase != HarePhase.Perch && _brain.Phase != HarePhase.Dive, At(Spot));
            Assert.That(events.Single(e => e.Kind == HareEventKind.Dive).Hits, Is.EquivalentTo(new[] { 0 }), "Through whoever stands still.");
            Assert.That(Vector3.Distance(_brain.Position, Centre), Is.LessThan(_config.ArenaRadius), "Back on the court.");
        }

        [Test]
        public void ADiveThatMeetsNobody_EndsOnItsBelly_Open()
        {
            GoBare(At(Spot));
            RunUntil(() => _brain.Phase == HarePhase.Dive, At(Spot));
            Vector3 aside = Spot + Vector3.Cross(Vector3.up, _brain.Facing) * 3f;
            List<HareEvent> events = RunUntil(() => _brain.Phase != HarePhase.Dive, At(aside));
            Assert.That(events, Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Splat));
            Assert.That(_brain.IsOpen, Is.True);
        }

        [Test]
        public void EnoughBlowsOnTheWall_KnockItDown()
        {
            GoBare(At(Spot));
            RunUntil(() => _brain.Phase == HarePhase.Perch, At(Spot));
            _brain.Hurt(_config.PerchTopple * 0.5f);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Perch));
            _brain.Hurt(_config.PerchTopple * 0.6f);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Reel));
            RunFor(1f, At(Spot));
            Assert.That(_brain.Height, Is.EqualTo(0f));
            Assert.That(Vector3.Distance(_brain.Position, Centre), Is.LessThan(_config.ArenaRadius));
        }

        [Test]
        public void WithoutItsArmour_ItLeapsAndKicksMore_AndMixesItsMoves()
        {
            int LeapsAndKicks() => _brain.Leaps + _brain.Vaults + _brain.Dives + _brain.Kicks;
            System.Func<BossTarget[]> pair = () => At(Centre + Vector3.right * 4f, Centre + Vector3.left * 4f);
            FirstLeap(pair());
            int from = LeapsAndKicks();
            RunFor(40f, pair);
            int armoured = LeapsAndKicks() - from;

            _brain.HealthLeft = 0.4f;
            RunUntil(() => _brain.IsBare && _brain.Phase != HarePhase.Shed, pair);
            from = LeapsAndKicks();
            RunFor(40f, pair);
            Assert.That(LeapsAndKicks() - from, Is.GreaterThanOrEqualTo(armoured + 4), $"{armoured} in its armour.");
            Assert.That(_brain.Dives, Is.GreaterThan(0));
        }

        [Test]
        public void ItNeverStandsStill_ButThereIsAlwaysAnOpening([Values(false, true)] bool bare)
        {
            FirstLeap(At(Spot));
            _brain.HealthLeft = bare ? 0.4f : 1f;
            float idle = 0f, open = 0f, longest = 0f, sinceOpen = 0f;
            for (float t = 0f; t < 60f; t += Dt)
            {
                _brain.Tick(Dt, At(Centre + new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t)) * 4f));
                idle = _brain.Phase == HarePhase.Idle ? idle + Dt : 0f;
                longest = Mathf.Max(longest, idle);
                open += _brain.IsOpen ? Dt : 0f;
                sinceOpen = _brain.IsOpen ? 0f : sinceOpen + Dt;
                Assert.That(sinceOpen, Is.LessThan(16f), "An opening comes round.");
            }

            Assert.That(longest, Is.LessThan(0.5f), "Never on one spot for long.");
            Assert.That(open, Is.InRange(6f, 30f), "Open now and then, not mostly.");
        }

        [Test]
        public void CoOp_TargetsTakeTurns_AndTheDeadAreLeftAlone()
        {
            Vector3 a = new Vector3(10f, 0f, 204f), b = new Vector3(16f, 0f, 211f);
            BossTarget[] both = At(a, b);
            _brain.Begin();
            RunUntil(() => _brain.Phase == HarePhase.Tell, both);
            Assert.That(_brain.TargetId, Is.EqualTo(0));
            RunUntil(() => _brain.Phase == HarePhase.Recover, both);
            RunUntil(() => _brain.Phase == HarePhase.Haymaker, both);
            Assert.That(_brain.TargetId, Is.EqualTo(1), "Then the other player.");

            BossTarget[] oneDead = { new BossTarget(0, a, false), new BossTarget(1, b, true) };
            List<HareEvent> events = RunFor(20f, oneDead);
            Assert.That(events.Any(e => e.Hits.Contains(0)), Is.False, "The dead are never hit.");
            Assert.That(_brain.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void Defeat_StopsEverything()
        {
            GoBare(At(Spot));
            RunUntil(() => _brain.Phase == HarePhase.Perch, At(Spot));
            _brain.Defeat();
            Assert.That(RunFor(5f, At(Spot)), Is.Empty, "No hit after defeat.");
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Defeated));
            Assert.That(_brain.Height, Is.EqualTo(0f));
            Assert.That(Vector3.Distance(_brain.Position, Centre), Is.LessThan(_config.ArenaRadius));
        }

        [Test]
        public void Reset_ClearsEverything_BackToDormantAtHomeInItsArmour()
        {
            GoBare(At(Spot));
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Dormant));
            Assert.That(_brain.Position, Is.EqualTo(Home));
            Assert.That(_brain.IsBare, Is.False);
            Assert.That(_brain.HealthLeft, Is.EqualTo(1f));
            Assert.That(_brain.Leaps, Is.EqualTo(0));
            Assert.That(_brain.Flying, Is.Empty);
            Assert.That(_brain.Tick(1f, At(Home)), Is.Empty);
        }

        // ---- The players' echoes, one opening, and flasks (N427, N416) --------------------------------------------

        /// <summary>The first time it does this.</summary>
        void Reach(HarePhase phase)
        {
            switch (phase)
            {
                case HarePhase.Dormant:
                    return;
                case HarePhase.Defeated:
                    FirstLeap(At(Spot));
                    _brain.Defeat();
                    return;
                case HarePhase.Reel:
                    FirstLeap(At(Spot));
                    RunUntil(() => _brain.Phase == HarePhase.Haymaker && _brain.PhaseTime > MillHareBrain.HaymakerAt, At(Spot));
                    _brain.Parried();
                    return;
                case HarePhase.Shed:
                    FirstLeap(At(Spot));
                    _brain.HealthLeft = 0.45f;
                    break;
                case HarePhase.Dive:
                    GoBare(At(Spot));
                    break;
                default:
                    _brain.Begin();
                    break;
            }

            RunUntil(() => _brain.Phase == phase, At(Spot));
        }

        /// <summary>Who has to stand where for it to do this.</summary>
        System.Func<BossTarget[]> Asking(HarePhase phase)
        {
            switch (phase)
            {
                case HarePhase.BackKick: return () => At(_brain.Position - _brain.Facing * 2.5f);
                case HarePhase.Box: return () => At(_brain.Position + _brain.Facing * 2.4f);
                case HarePhase.Sweep: return Circling(2.6f);
                case HarePhase.Stones: return FarAway;
                default: return () => At(Spot);
            }
        }

        [Test]
        public void EnoughEchoes_ThrowItOnItsHaunches_WhateverItIsAt(
            [Values(HarePhase.Tell, HarePhase.BackKick, HarePhase.Box, HarePhase.Haymaker, HarePhase.Sweep, HarePhase.Stones, HarePhase.Perch)] HarePhase phase)
        {
            if (phase == HarePhase.Perch)
            {
                GoBare(At(Spot));
            }
            else
            {
                FirstLeap(At(Spot));
            }

            // Not just after it was open: then it stands for a moment first.
            float since = 0f;
            RunUntil(() =>
            {
                since = _brain.IsOpen ? 0f : since + Dt;
                return _brain.Phase == phase && since > 1.25f;
            }, Asking(phase), 90f, $"{phase}, a while after it was open.");
            Assert.That(_brain.StrainOpens(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Reel));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.PhaseLength, Is.EqualTo(_config.StrainReel));
            Assert.That(_brain.StrainOpens(), Is.False, "Once is enough.");
            RunFor(1f, At(Spot));
            Assert.That(_brain.Height, Is.EqualTo(0f));
        }

        [Test]
        public void EnoughEchoes_HaveToWait_WhileItCannotFall(
            [Values(HarePhase.Dormant, HarePhase.Rouse, HarePhase.Hop, HarePhase.Leap, HarePhase.Recover, HarePhase.Dive, HarePhase.Reel, HarePhase.Shed, HarePhase.Defeated)] HarePhase phase)
        {
            Reach(phase);
            Assert.That(_brain.StrainOpens(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(phase));
        }

        [Test]
        public void OnItsHaunches_ItLosesNoMoreThanAThird_AndIsUpAgainAtOnce()
        {
            Reach(HarePhase.Reel);
            Assert.That(_brain.Bears(1f), Is.EqualTo(_config.OpenMost).Within(0.001f));
            Assert.That(_brain.Bears(0.05f), Is.EqualTo(0.05f));
            _brain.HealthLeft -= 0.1f;
            RunFor(0.1f, At(Spot));
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Reel));
            _brain.HealthLeft -= _brain.Bears(1f);
            RunFor(2f * Dt, At(Spot));
            Assert.That(_brain.IsOpen, Is.False);
            Assert.That(_brain.Bears(1f), Is.EqualTo(1f));
        }

        [Test]
        public void WhoeverDrinks_MayGetStonesForIt([Values(false, true)] bool minds)
        {
            _config.DrinkAnswer = minds ? 1f : 0f;
            FirstLeap(At(Spot));
            BossTarget[] drinking = { new BossTarget(0, Centre + Vector3.right * 4f, true, drinking: true) };
            RunUntil(() => _brain.Phase == HarePhase.Idle, drinking);
            RunUntil(() => _brain.Phase != HarePhase.Idle, drinking, 1f);
            Assert.That(_brain.Volleys, Is.EqualTo(minds ? 1 : 0));
        }

        // ---- Attacks in a row (N351) ------------------------------------------------------------------------------

        const float Beat = 0.2f, OpenMore = 0.2f;

        static BossTarget[] Pair() => At(Centre + Vector3.right * 4f, Centre + Vector3.left * 4f);

        /// <summary>From now on always so many attacks, one after another.</summary>
        void InRowsOf(int length)
        {
            var chances = new float[length];
            chances[length - 1] = 1f;
            _brain.Chain.Set(chances, Beat, OpenMore);
        }

        /// <summary>What it does from one rest to the next. Every blow has its whole warning, and between two of a row there is a beat.</summary>
        List<List<string>> Rows(float seconds, System.Func<BossTarget[]> players)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            float time = 0f, told = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                HarePhase was = _brain.Phase;
                HareLeap leaping = _brain.Leaping;
                IReadOnlyList<HareEvent> events = _brain.Tick(Dt, players());
                time += Dt;
                foreach (HareEvent now in events)
                {
                    if (now.Kind == HareEventKind.Kick || now.Kind == HareEventKind.Jab || now.Kind == HareEventKind.Haymaker || now.Kind == HareEventKind.Sweep)
                    {
                        Assert.That(time, Is.GreaterThan(told - 2f * Dt), $"{now.Kind} comes no sooner than ever.");
                    }
                }

                if (_brain.Phase != was)
                {
                    switch (was)
                    {
                        case HarePhase.Tell:
                            Assert.That(time, Is.EqualTo(leaping == HareLeap.Big ? _config.TellDuration : _config.SmallTell).Within(2f * Dt), $"It crouches as long as ever: {leaping}.");
                            break;
                        case HarePhase.Perch:
                            Assert.That(time, Is.EqualTo(_config.PerchTime).Within(2f * Dt), "And gathers itself on the wall as long.");
                            break;
                        case HarePhase.Idle when row.Count > 0:
                            Assert.That(time, Is.LessThan(Beat + 3f * Dt), "Straight on.");
                            break;
                    }

                    time = 0f;
                    told = _brain.Phase == HarePhase.Haymaker ? MillHareBrain.HaymakerAt : _brain.Tell;
                    switch (_brain.Phase)
                    {
                        case HarePhase.Tell:
                            row.Add(_brain.Leaping.ToString());
                            break;
                        case HarePhase.BackKick:
                        case HarePhase.Box:
                        case HarePhase.Haymaker:
                        case HarePhase.Sweep:
                        case HarePhase.Stones:
                            row.Add(_brain.Phase.ToString());
                            break;
                    }
                }

                if (row.Count > 0 && (_brain.IsOpen || _brain.Phase == HarePhase.Idle && !_brain.Chain.IsRunning))
                {
                    rows.Add(row);
                    row = new List<string>();
                }
            }

            return rows;
        }

        /// <summary>How long it is still open, from now (s).</summary>
        float OpenFor(BossTarget[] players)
        {
            float open = 0f;
            for (; _brain.IsOpen && open < 10f; open += Dt)
            {
                _brain.Tick(Dt, players);
            }

            return open;
        }

        [Test]
        public void ThreeInARow_ThenItRests_AndEveryOneIsToldAsLongAsEver([Values(false, true)] bool bare)
        {
            Difficulty.Level = DifficultyLevel.Evil;
            if (bare)
            {
                GoBare(Pair());
                InRowsOf(3);
            }
            else
            {
                InRowsOf(3);
                FirstLeap(Pair());
            }

            List<List<string>> rows = Rows(90f, Pair);
            Assert.That(rows.Count, Is.GreaterThan(6));
            foreach (List<string> row in rows)
            {
                Assert.That(row.Count, Is.EqualTo(3), string.Join(", ", row));
                Assert.That(row.Distinct().Count(), Is.GreaterThan(1), "Not three times the same: " + string.Join(", ", row));
            }

            Assert.That(rows.Select(row => string.Join(", ", row)).Distinct().Count(), Is.GreaterThan(2), "Not always the same row.");
        }

        [Test]
        public void WherePeopleLearnIt_NoMoreThanTwoInARow_UntilItsArmourIsGone([Values(DifficultyLevel.AsMany, DifficultyLevel.ForTwo)] DifficultyLevel level)
        {
            Difficulty.Level = level;
            InRowsOf(5);
            FirstLeap(Pair());
            List<List<string>> rows = Rows(60f, Pair);
            Assert.That(rows.Max(row => row.Count), Is.EqualTo(_config.RowInArmour));

            _brain.HealthLeft = 0.4f;
            RunUntil(() => _brain.IsBare && _brain.Phase != HarePhase.Shed, Pair());
            rows = Rows(60f, Pair);
            Assert.That(rows.Max(row => row.Count), Is.EqualTo(5));
        }

        [Test]
        public void ItsFirstLeapStandsAlone_AndTheLongerTheRow_TheLongerItIsOpenAfterIt()
        {
            Difficulty.Level = DifficultyLevel.Evil;
            InRowsOf(3);
            FirstLeap(Pair());
            Assert.That(OpenFor(Pair()), Is.EqualTo(_config.RecoverDuration).Within(3f * Dt));

            RunUntil(() => _brain.Phase == HarePhase.Recover && _brain.IsOpen, Pair(), 120f, "A row that ends with a great leap.");
            Assert.That(OpenFor(Pair()), Is.EqualTo(_config.RecoverDuration * (1f + 2f * OpenMore)).Within(3f * Dt));
        }

        [Test]
        public void AParryThatThrowsItDown_EndsTheRow_AndItLiesOpenAsLongAsEver()
        {
            Difficulty.Level = DifficultyLevel.Evil;
            InRowsOf(5);
            FirstLeap(Pair());
            RunUntil(() => _brain.Phase == HarePhase.Haymaker && _brain.Chain.GoesOn, Pair(), 120f, "Its slow blow in the middle of a row.");
            RunUntil(() => _brain.PhaseTime > MillHareBrain.HaymakerAt, Pair());
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(OpenFor(Pair()), Is.EqualTo(_config.HaymakerReel).Within(3f * Dt));
        }

        [Test]
        public void AParryThatOnlyStopsItsBlow_DoesntEndTheRow()
        {
            Difficulty.Level = DifficultyLevel.Evil;
            InRowsOf(3);
            FirstLeap(At(Spot));
            BossTarget[] behind = At(_brain.Position - _brain.Facing * 2.5f);
            RunUntil(() => _brain.Phase == HarePhase.BackKick && _brain.PhaseTime > MillHareBrain.KickAt, behind);
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Chain.GoesOn, Is.True);
            RunUntil(() => _brain.Phase != HarePhase.BackKick, () =>
            {
                Assert.That(_brain.IsOpen, Is.False, "It doesn't lie on its belly.");
                return behind;
            });
            Assert.That(_brain.Phase, Is.EqualTo(HarePhase.Idle));
            RunUntil(() => _brain.Phase != HarePhase.Idle, behind, Beat + 0.05f, "Straight on.");
            Assert.That(_brain.Chain.GoesOn, Is.True, "That was the second of three at most.");
        }

        [Test]
        public void BurstingOutOfItsArmour_EndsTheRow()
        {
            Difficulty.Level = DifficultyLevel.Evil;
            InRowsOf(5);
            FirstLeap(Pair());
            RunUntil(() => _brain.Chain.IsRunning, Pair());
            _brain.HealthLeft = 0.4f;
            RunUntil(() => _brain.Phase == HarePhase.Shed, Pair(), 5f, "After this attack, not after the row.");
            Assert.That(_brain.Chain.GoesOn, Is.False);
            RunUntil(() => _brain.Phase == HarePhase.Dive, Pair(), 5f, "And off the wall, as ever.");
        }

        [Test]
        public void WithoutRows_NoAttackFollowsAtOnce()
        {
            FirstLeap(Pair());
            RunFor(40f, () =>
            {
                Assert.That(_brain.Chain.GoesOn, Is.False);
                return Pair();
            });
            Assert.That(_brain.Chain.OpenShare, Is.EqualTo(1f));
        }

        // ---- First War Front ---------------------------------------------------------------------------------------

        static ChargeBand Band(float delay) => new ChargeBand(238f, 3f, 5f, 21f, delay, 4.8f, 1.2f, 1.6f, 2.4f);

        [Test]
        public void ChargeBand_SpearsRiseBeforeMotion_ThenCrosses_ThenRests()
        {
            ChargeBand band = Band(0f);
            Assert.That(band.PhaseAt(0.5f), Is.EqualTo(ChargePhase.Warning));
            Assert.That(band.FormationX(1.1f), Is.EqualTo(5f), "No motion during the warning.");
            Assert.That(band.PhaseAt(1.3f), Is.EqualTo(ChargePhase.Crossing));
            Assert.That(band.FormationX(2.0f), Is.EqualTo(13f).Within(0.01f), "Halfway at mid-crossing.");
            Assert.That(band.PhaseAt(3.0f), Is.EqualTo(ChargePhase.Waiting));
            Assert.That(band.PhaseAt(4.8f + 0.5f), Is.EqualTo(ChargePhase.Warning), "Repeats every cycle.");
            Assert.That(band.CycleIndex(4.8f + 0.5f), Is.EqualTo(1));
        }

        [Test]
        public void ChargeBand_OnlyTheMovingFormationHits_AndTheGroundBetweenStripsIsSafe()
        {
            ChargeBand near = Band(0f);
            ChargeBand far = new ChargeBand(250f, 3f, 21f, 5f, 2.4f, 4.8f, 1.2f, 1.6f, 2.4f);
            var inStrip = new Vector3(13f, 0f, 238f);
            Assert.That(near.Strikes(0.6f, new Vector3(5f, 0f, 238f), 0.4f), Is.False, "Raised spears don't hit.");
            Assert.That(near.Strikes(2.0f, inStrip, 0.4f), Is.True, "The formation passing through hits.");
            Assert.That(near.Strikes(3.5f, inStrip, 0.4f), Is.False, "At rest on the far side: harmless.");

            for (float z = 240.3f; z <= 247.7f; z += 0.5f)
            {
                var between = new Vector3(13f, 0f, z);
                Assert.That(near.IsClearOf(between, 0.4f) && far.IsClearOf(between, 0.4f), Is.True, $"Safe ground at Z {z}.");
                for (float t = 0f; t < 9.6f; t += 0.05f)
                {
                    Assert.That(near.Strikes(t, between, 0.4f) || far.Strikes(t, between, 0.4f), Is.False);
                }
            }
        }

        [Test]
        public void ChargeBand_TheSecondStripIsOffset_SoBothNeverChargeTogether()
        {
            ChargeBand near = Band(0f);
            ChargeBand far = new ChargeBand(250f, 3f, 21f, 5f, 2.4f, 4.8f, 1.2f, 1.6f, 2.4f);
            for (float t = 0f; t < 20f; t += 0.05f)
            {
                bool both = near.PhaseAt(t) == ChargePhase.Crossing && far.PhaseAt(t) == ChargePhase.Crossing;
                Assert.That(both, Is.False, $"At {t:F2} s.");
            }
        }
    }
}
