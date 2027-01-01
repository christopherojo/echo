using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Mirror Ray's straight waves (N407), what it does to those who linger at its flanks or drink, and its rows against two.</summary>
    public class MirrorRayWavesTests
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

        RayFronts Fronts() => new RayFronts(Pool, _config.WaveHalfWidth, _config.WaveHeight, 0f);

        /// <summary>When a front that runs toward +X from the middle of the pool catches somebody (s); -1 if never.</summary>
        float Caught(Vector3 player, float half = 3f, float reach = 7f)
        {
            RayFronts fronts = Fronts();
            fronts.Send(Vector2.zero, Vector2.right, half, 7.5f, reach);
            float caught = -1f;
            int times = 0;
            for (float t = Step; t < 5f; t += Step)
            {
                foreach ((int id, Vector2 way) in fronts.Tick(Step, Players(player)))
                {
                    Assert.That(way, Is.EqualTo(Vector2.right));
                    times++;
                    caught = t;
                }
            }

            Assert.That(times, Is.LessThanOrEqualTo(1));
            Assert.That(fronts.Count, Is.Zero, "It has run out.");
            return caught;
        }

        // ---- One wave -------------------------------------------------------------------------------------------------------

        [Test]
        public void AFront_IsALineWithTwoEnds()
        {
            Assert.That(Caught(new Vector3(4f, 0f, 0f)), Is.EqualTo((4f - _config.WaveHalfWidth) / 7.5f).Within(0.03f));
            Assert.That(Caught(new Vector3(4f, 0f, 2.8f)), Is.EqualTo((4f - _config.WaveHalfWidth) / 7.5f).Within(0.03f), "All of it arrives at once: a ring would be later here.");
            Assert.That(Caught(new Vector3(4f, 0f, -2.8f)), Is.GreaterThan(0f));
            Assert.That(Caught(new Vector3(2f, 0f, 3.2f)), Is.EqualTo(-1f), "Beyond its end");
            Assert.That(Caught(new Vector3(-1f, 0f, 0f)), Is.EqualTo(-1f), "Behind it");
            Assert.That(Caught(new Vector3(7.6f, 0f, 0f)), Is.EqualTo(-1f), "Farther than it runs");
            Assert.That(Caught(new Vector3(4f, 0.6f, 0f)), Is.EqualTo(-1f), "Over it");
        }

        [Test]
        public void AFront_EndsAtThePoolsEdge()
        {
            Assert.That(Caught(new Vector3(16.5f, 0f, 0f), reach: 30f), Is.GreaterThan(0f));
            Assert.That(Caught(new Vector3(19f, 0f, 0f), reach: 30f), Is.EqualTo(-1f));
        }

        [Test]
        public void AFront_SaysWhenItComes()
        {
            RayFronts fronts = Fronts();
            fronts.Send(Vector2.zero, Vector2.up, 3f, 6f, 12f);
            Assert.That(fronts.TimeTo(new Vector2(1f, 6f)), Is.EqualTo((6f - _config.WaveHalfWidth) / 6f).Within(0.001f));
            Assert.That(fronts.TimeTo(new Vector2(3.5f, 6f)), Is.EqualTo(-1f));
            Assert.That(fronts.TimeTo(new Vector2(0f, -2f)), Is.EqualTo(-1f));
            Assert.That(fronts.TimeTo(new Vector2(0f, 13f)), Is.EqualTo(-1f));
        }

        // ---- At its flanks ----------------------------------------------------------------------------------------------------

        /// <summary>At its two relays, where they strike, as soon as it lies open.</summary>
        List<BossTarget> AtTheRelays()
        {
            if (_brain.Phase != RayPhase.Drift && _brain.Phase != RayPhase.Lash && _brain.Phase != RayPhase.Slap)
            {
                return Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, -3f));
            }

            RayPose pose = _brain.Pose;
            Vector3 Beside(float aside)
            {
                Vector2 at = pose.Position + pose.Right * aside - pose.Forward * 2.6f;
                return new Vector3(at.x, 0f, at.y);
            }

            return Players(Beside(3f), Beside(-3f));
        }

        [Test]
        public void WhoeverLingersAtItsRelays_MeetsItsTail_AndTheNextTimeItsWings()
        {
            _brain.Together = true;
            _brain.Begin();
            var after = new List<RayPhase>();
            RayPhase before = _brain.Phase;
            for (float t = 0f; t < 90f && after.Count < 4; t += Step)
            {
                Tick(AtTheRelays());
                if (before == RayPhase.Drift && _brain.Phase != RayPhase.Drift)
                {
                    after.Add(_brain.Phase);
                }

                before = _brain.Phase;
            }

            Assert.That(after, Is.EqualTo(new[] { RayPhase.Lash, RayPhase.Slap, RayPhase.Lash, RayPhase.Slap }), "Never one answer they can count on.");
        }

        [Test]
        public void ItsSlap_SendsAWaveOverEitherFlank_WithTimeToJump()
        {
            _brain.Together = true;
            _brain.Begin();
            List<BossTarget> players = AtTheRelays();
            float up = 0f;
            Until(() => _brain.Phase == RayPhase.Slap, () => players = AtTheRelays());
            RayFronts fronts = Fronts();
            var caught = new Dictionary<int, float>();
            for (float t = Step; t < 2f; t += Step)
            {
                // They stay where they were as its wings went up.
                Tick(players);
                foreach (RaySplash splash in _brain.Splashes.Where(splash => splash.IsFront && !splash.Dip))
                {
                    up = t;
                    fronts.Send(splash.At, splash.Way, _config.SlapHalf, _config.WaveSpeed, _config.RippleReach);
                }

                foreach ((int id, Vector2 _) in fronts.Tick(Step, players))
                {
                    caught[id] = t;
                }
            }

            Assert.That(up, Is.GreaterThanOrEqualTo(_config.SlapTell - 0.02f));
            Assert.That(caught.Keys, Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(caught.Values.Min(), Is.GreaterThan(0.6f), "From the moment its wings go up.");
        }

        // ---- Whoever drinks (N416) ----------------------------------------------------------------------------------------------

        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void WhoeverDrinksWhereItHasRoomForARun_MayHaveItCome(float answers, bool comes)
        {
            _config.DrinkAnswer = answers;
            _config.GlideTime = _config.GlideTimeLate = 20f; // of itself it does nothing for a long time
            _brain.Together = true;
            _brain.Begin();
            Vector3 here = Vector3.zero;
            List<BossTarget> Two(bool drinks)
            {
                return new List<BossTarget> { new BossTarget(0, here, true), new BossTarget(1, new Vector3(here.x + 1.5f, 0f, here.z), true, drinking: drinks) };
            }

            for (float t = 0f; t < 2f; t += Step)
            {
                // Ten metres off all the time, across the middle of the pool.
                Vector2 at = _brain.Pose.Position - _brain.Pose.Position.normalized * 10f;
                here = new Vector3(at.x, 0f, at.y);
                Tick(Two(false));
            }

            Assert.That(_brain.Phase, Is.EqualTo(RayPhase.Glide));
            Tick(Two(true));
            Assert.That(_brain.Phase, Is.EqualTo(comes ? RayPhase.Aim : RayPhase.Glide));
            if (comes)
            {
                Assert.That(_brain.TargetId, Is.EqualTo(1));
                Assert.That(_brain.Attack, Is.EqualTo(RayAttack.Rake));
                float warned = 0f;
                Until(() => _brain.Phase == RayPhase.Strike, () => { warned += Step; return Two(true); }, 2f);
                Assert.That(warned, Is.GreaterThan(_config.RakeTell - 0.03f), "With its whole warning");
            }
        }

        // ---- A rake that hangs back -----------------------------------------------------------------------------------------------

        [Test]
        public void SomeOfItsRakes_HangBack_ButNotInItsFirstPart([Values(1f, 0.55f)] float charge)
        {
            _config.RakeHeld = 0.5f;
            List<BossTarget> players = Players(new Vector3(4f, 0f, -3f));
            _brain.Begin();
            _brain.ChargeLeft = charge;
            int usual = 0, held = 0;
            bool second = false;
            RayPhase before = _brain.Phase;
            float lasted = 0f;
            for (float t = 0f; t < 240f; t += Step)
            {
                Tick(players);
                if (_brain.Phase != before)
                {
                    if (before == RayPhase.Aim && _brain.Attack == RayAttack.Rake && !second)
                    {
                        usual += Mathf.Abs(lasted - _config.RakeTell) < 0.03f ? 1 : 0;
                        held += Mathf.Abs(lasted - _config.RakeTell - _config.RakeHold) < 0.03f ? 1 : 0;
                    }

                    // The second of two comes round straight from the first.
                    second = before == RayPhase.Strike && _brain.Phase == RayPhase.Aim;
                    before = _brain.Phase;
                }

                lasted = _brain.PhaseTime;
            }

            Assert.That(usual, Is.GreaterThan(0));
            Assert.That(held > 0, Is.EqualTo(charge < 1f), $"{held} held, {usual} as usual");
        }

        // ---- Worn down by echoes (N427) --------------------------------------------------------------------------------------------

        [TestCase(RayPhase.Waiting, false)]
        [TestCase(RayPhase.Glide, true)]
        [TestCase(RayPhase.Turn, true)]
        [TestCase(RayPhase.Aim, true)]
        [TestCase(RayPhase.Dive, false)]
        [TestCase(RayPhase.Under, false)]
        [TestCase(RayPhase.Swell, false)]
        [TestCase(RayPhase.Deep, false)]
        [TestCase(RayPhase.Leap, false)]
        [TestCase(RayPhase.Drift, false)]
        [TestCase(RayPhase.Slap, false)]
        [TestCase(RayPhase.Settled, false)]
        public void EnoughEchoes_BringItDown_WhereverItCanFall(RayPhase from, bool falls)
        {
            _brain.Together = true;
            _brain.Chain.Set(new[] { 0f, 1f }, 0.15f, 0.2f);
            _config.GlideTime = 0.3f;
            if (from != RayPhase.Waiting)
            {
                _brain.Begin();
            }

            if (from == RayPhase.Settled)
            {
                _brain.Settle();
            }

            // Overhead it falls only once it has been up for a moment: not straight out of an opening.
            bool glides = from == RayPhase.Glide;
            Until(() => _brain.Phase == from && (!glides || _brain.PhaseTime > 0.72f), glides ? (System.Func<List<BossTarget>>)FarBehindIt : AtTheRelays, 120f);
            Falls(falls);
        }

        /// <summary>From there it has to go round before it can strike.</summary>
        List<BossTarget> FarBehindIt()
        {
            Vector2 at = _brain.Pose.Position - _brain.Pose.Forward * 7f;
            return Players(new Vector3(at.x, 0f, at.y));
        }

        [TestCase(RayAttack.Rake, true)]
        [TestCase(RayAttack.Skip, true)]
        [TestCase(RayAttack.Breach, false)]
        [TestCase(RayAttack.Plunge, false)]
        public void EnoughEchoes_StopItInARun_NotInALeap(RayAttack during, bool falls)
        {
            _brain.Together = true;
            _brain.Begin();
            List<BossTarget> players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            Until(() => _brain.Phase == RayPhase.Strike && _brain.Flight.Attack == during, () => players, 120f);
            Falls(falls);
        }

        void Falls(bool falls)
        {
            RayPhase before = _brain.Phase;
            int openings = _brain.Openings;
            Assert.That(_brain.StrainOpens(), Is.EqualTo(falls));
            Assert.That(_brain.Phase, Is.EqualTo(falls ? RayPhase.Drift : before));
            Assert.That(_brain.Openings, Is.EqualTo(openings + (falls ? 1 : 0)));
            if (falls)
            {
                Assert.That(_brain.IsOpen(MirrorRayBrain.Left) && _brain.IsOpen(MirrorRayBrain.Right), Is.True);
                Assert.That(_brain.EchoUp, Is.False, "Its reflection goes with it.");
                Assert.That(_brain.Chain.GoesOn, Is.False);
                Until(() => _brain.Pose.Height < 0.4f, AtTheRelays, 1f);
                Assert.That(_brain.StrainOpens(), Is.False, "Once is enough.");
                Until(() => _brain.Phase == RayPhase.Glide, AtTheRelays, 12f);
                Assert.That(_brain.StrainOpens(), Is.False, "Nor straight after it has torn itself loose.");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BroughtDownByEchoes_ItLosesNoMoreThanAboutAThird(bool together)
        {
            _brain.Together = together;
            _brain.Begin();
            Until(() => _brain.Phase == RayPhase.Aim, AtTheRelays);
            Assert.That(_brain.StrainOpens(), Is.True);
            float lost = 0f;
            for (int blow = 0; blow < 100; blow++)
            {
                lost += _brain.HurtRelay(blow % 2, 10f) ? 10f : 0f;
            }

            Assert.That(lost / (_config.MaxCharge + (together ? _config.PartnerCharge : 0f)), Is.InRange(0.15f, 0.4f));
        }

        [Test]
        public void AnEcho_BreaksItsReflection_UntilThatHasStruck()
        {
            Assert.That(_brain.BreakEcho(), Is.False, "Nothing there");
            _brain.Together = true;
            _brain.Begin();
            _brain.ChargeLeft = 0.55f;
            List<BossTarget> players = Players(new Vector3(4f, 0f, -3f), new Vector3(-4f, 0f, 2f));
            Until(() => _brain.EchoUp, () => players);
            Assert.That(_brain.BreakEcho(), Is.True);
            Assert.That(_brain.EchoUp, Is.False);
            Assert.That(_brain.Broken, Is.EqualTo(1));
            Until(() => _brain.EchoUp && !_brain.EchoStrikes, () => players);
            Assert.That(_brain.BreakEcho(), Is.False);
            Assert.That(_brain.Broken, Is.EqualTo(1));
        }

        // ---- Its rows against two ----------------------------------------------------------------------------------------------------

        [Test]
        public void AgainstTwo_ItNeverComesOnlyOnce()
        {
            float[] usual = { 0.28f, 0.34f, 0.24f, 0.11f, 0.03f };
            float[] rows = MirrorRayBrain.NeverOnce(usual);
            Assert.That(rows, Is.EqualTo(new[] { 0f, 0.62f, 0.24f, 0.11f, 0.03f }).Within(0.0001f));
            Assert.That(usual[0], Is.EqualTo(0.28f), "The others keep theirs.");
            var chain = new BossChain();
            chain.Set(rows, 0.2f, 0.2f);
            chain.Attack(0f);
            Assert.That(chain.Length, Is.EqualTo(2));
        }
    }
}
