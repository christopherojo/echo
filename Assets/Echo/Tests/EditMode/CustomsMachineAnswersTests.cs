using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The customs machine against people who wait, against two at once, and with its shield away from its arm. It starts at the origin and
    /// faces south (-Z), as in its yard.
    /// </summary>
    public class CustomsMachineAnswersTests
    {
        const float Step = 1f / 60f;
        const float TurnSpeed = 115f;
        const int EchoId = CustomsMachineBrain.EchoIdOffset;

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _config.MaxRoamRadius = 9f;
            _config.RoamHalfExtents = new Vector2(6.4f, 5f);
            _brain = new CustomsMachineBrain(_config, TurnSpeed, Vector3.zero, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        static List<BossTarget> WithEcho(Vector3 echo, params Vector3[] positions)
        {
            List<BossTarget> all = Players(positions);
            all.Add(new BossTarget(EchoId, echo, true));
            return all;
        }

        void WakeUp(List<BossTarget> players)
        {
            _brain.Wake();
            Run(_config.WakeTime + Step, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
        }

        List<int> Run(float seconds, List<BossTarget> players)
        {
            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            return struck;
        }

        bool Reach(System.Func<bool> there, List<BossTarget> players, float limit = 6f, List<int> struck = null)
        {
            for (float t = 0f; t < limit && !there(); t += Step)
            {
                IReadOnlyList<int> hits = _brain.Tick(Step, players);
                struck?.AddRange(hits);
            }

            return there();
        }

        Vector3 InFront(float distance) => new Vector3(_brain.Position.x + _brain.Facing.x * distance, 0f, _brain.Position.y + _brain.Facing.y * distance);

        // ---- Somebody waits with a raised sword (N051) --------------------------------------------------------------------

        [Test]
        public void SomebodyWaitingWithARaisedSword_IsAnsweredFromOutOfTheirReach()
        {
            List<BossTarget> waiting = Players(new Vector3(0f, 0f, -5.5f));
            WakeUp(waiting);
            _brain.Watch(0, true);
            var struck = new List<int>();
            float closest = float.MaxValue;
            for (float t = 0f; t < 8f; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, waiting));
                closest = Mathf.Min(closest, Vector2.Distance(_brain.Position, new Vector2(0f, -5.5f)));
            }

            Assert.That(struck, Is.Not.Empty, "Waiting is no answer.");
            Assert.That(_brain.Throws, Is.GreaterThanOrEqualTo(1));
            Assert.That(_brain.Furrows, Is.GreaterThanOrEqualTo(1), "Not always the same answer: the furrow can't be parried.");
            Assert.That(closest, Is.GreaterThan(3.9f), "It doesn't walk into the blow.");
        }

        [Test]
        public void ARaisedSwordWithinItsReach_IsShovedAwayFasterThanABash()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.5f));
            WakeUp(close);
            _brain.Watch(0, true);
            var struck = new List<int>();
            Assert.That(Reach(() => _brain.Phase == MachinePhase.Jabbing, close, _config.NoticeCharge + 0.1f), Is.True);
            Assert.That(_brain.TimeToJab, Is.GreaterThan(0f), "It can be seen coming.");
            Assert.That(Reach(() => struck.Count > 0, close, _config.JabHitTime + 0.05f, struck), Is.True);
        }

        [Test]
        public void ABlowItWatchedBeingRaised_MeetsASetShield_UnlessSomethingElseHasItsEye()
        {
            _config.ThrowMinRange = 20f; // so that it only watches
            _config.MoveSpeed = 0f;
            List<BossTarget> close = Players(new Vector3(0f, 0f, -4f), new Vector3(2f, 0f, -4f));
            WakeUp(close);
            Assert.That(_brain.Reads(0, plunging: false), Is.False, "A quick heavy blow still cracks it.");
            Assert.That(_brain.Reads(0, plunging: true), Is.True);
            _brain.Watch(0, true);
            Assert.That(Reach(() => _brain.HoldsCharge(0), close, 1f), Is.True);
            Assert.That(_brain.Reads(0, plunging: false), Is.True);

            _brain.Watch(0, false); // the blow is let go now
            _brain.Provoke(1);
            Run(2f * Step, close);
            Assert.That(_brain.TargetId, Is.EqualTo(1));
            Assert.That(_brain.Reads(0, plunging: false), Is.False, "It looks at the other one.");
        }

        [Test]
        public void SomebodyWhoJustStandsFarAway_IsNotLeftInPeace()
        {
            _config.MoveSpeed = 0f;
            _config.ChargeInitialDelay = 60f;
            List<BossTarget> far = Players(new Vector3(0f, 0f, -7f));
            WakeUp(far);
            Assert.That(Reach(() => _brain.Throws + _brain.Furrows > 0, far, _config.NoticeStill + 1f), Is.True);
        }

        [Test]
        public void TheFurrowIsJumpedOrLeftAside()
        {
            foreach (Vector3 place in new[] { new Vector3(0f, 1.2f, 0f), new Vector3(1.6f, 0f, 0f) })
            {
                _brain.Reset();
                Vector3 at = new Vector3(0f, 0f, -5.5f);
                List<BossTarget> waiting = Players(at);
                WakeUp(waiting);
                _brain.Watch(0, true);
                Assert.That(Reach(() => _brain.Phase == MachinePhase.Furrow, waiting, 8f), Is.True);
                Run(_config.FurrowWindup - _config.ThrowLock + 2f * Step, waiting);
                Assert.That(Run(_config.FurrowTime, Players(at + place)), Is.Empty);
            }
        }

        // ---- What one sees is true: no shield in front, a blow from the front counts ------------------------------------------

        [Test]
        public void TheSlam_IsOpenInFront_FromTheMomentTheShieldIsUp_UntilItLands()
        {
            _config.MoveSpeed = 0f;
            _config.ChargeInitialDelay = 60f;
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.5f));
            WakeUp(close);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.Slamming, close, 8f), Is.True);
            float aside = 0f;
            while (_brain.Phase == MachinePhase.Slamming)
            {
                bool up = _brain.TimeToSlam > 0f && _brain.SlamWindupProgress >= _config.SlamRaised;
                Assert.That(_brain.IsShieldAside, Is.EqualTo(up), $"At {_brain.PhaseTime:0.00} s.");
                aside += _brain.IsShieldAside ? Step : 0f;
                _brain.Tick(Step, close);
            }

            Assert.That(aside, Is.InRange(0.25f, 0.45f), "Time for a blow or two, and then the slam lands.");
        }

        [Test]
        public void TheSpin_IsOpenInFront_OnceTheShieldIsBehindItsHip()
        {
            _config.MoveSpeed = 0f;
            List<BossTarget> flanked = Players(new Vector3(0f, 0f, -3.5f), new Vector3(0f, 0f, 3.8f));
            WakeUp(flanked);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.SpinWindup, flanked, 3f), Is.True);
            Assert.That(_brain.IsShieldAside, Is.False, "It is still in front.");
            while (_brain.Phase == MachinePhase.SpinWindup)
            {
                Assert.That(_brain.IsShieldAside, Is.EqualTo(_brain.SpinWindupProgress >= _config.SpinDrawn));
                _brain.Tick(Step, flanked);
            }

            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Spinning));
            Assert.That(_brain.IsShieldAside, Is.True);
        }

        [TestCase(true, MachinePhase.ThrowWindup)]
        [TestCase(false, MachinePhase.Charging)]
        public void OnlyTheDrawnBackThrowIsOpenInFront_TheChargeAndTheRestAreNot(bool waitsWithRaisedSword, MachinePhase expected)
        {
            bool seen = false;
            List<BossTarget> far = Players(new Vector3(0f, 0f, -5.5f));
            WakeUp(far);
            _brain.Watch(0, waitsWithRaisedSword);
            for (float t = 0f; t < 8f; t += Step)
            {
                if (!waitsWithRaisedSword)
                {
                    // On their feet and out of its reach: at somebody who stands about it throws as well, and near ones it shoves.
                    float round = t * 0.7f - Mathf.PI * 0.5f;
                    far = Players(new Vector3(_brain.Position.x + Mathf.Cos(round) * 6.5f, 0f, _brain.Position.y + Mathf.Sin(round) * 6.5f));
                }

                _brain.Tick(Step, far);
                seen |= _brain.Phase == expected;
                if (_brain.Phase == MachinePhase.ThrowWindup)
                {
                    Assert.That(_brain.IsShieldAside, Is.EqualTo(_brain.ThrowWindupProgress >= _config.ThrowDrawn));
                }
                else if (_brain.Phase != MachinePhase.Slamming)
                {
                    Assert.That(_brain.IsShieldAside, Is.False, $"{_brain.Phase}: its shield is in front of it, or far away.");
                }
            }

            Assert.That(seen, Is.True);
        }

        // ---- No single way in ---------------------------------------------------------------------------------------------

        [Test]
        public void TheSameWayInGivesLessEachTime_AndAnotherOneGivesAllAgain()
        {
            WakeUp(Players(new Vector3(0f, 0f, -3f)));
            _brain.Open(MachineOpening.Parry, 2f);
            float first = _brain.OpenLength;
            _brain.Open(MachineOpening.Parry, 2f);
            float second = _brain.OpenLength;
            _brain.Open(MachineOpening.Parry, 2f);
            float third = _brain.OpenLength;
            Assert.That(first, Is.EqualTo(2f));
            Assert.That(second, Is.LessThan(first));
            Assert.That(third, Is.LessThan(second).And.GreaterThan(0.4f));
            _brain.Open(MachineOpening.Bell, 2f);
            Assert.That(_brain.OpenLength, Is.EqualTo(2f));
        }

        [Test]
        public void AnEchoRingsTheBellForLonger()
        {
            WakeUp(Players(new Vector3(0f, 0f, -3f)));
            Assert.That(_brain.RingBell(byEcho: true), Is.True);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.EchoBellOpenTime));
            Assert.That(_config.EchoBellOpenTime, Is.GreaterThan(_config.BellOpenTime));
        }

        // ---- The echo as bait (N053, N054) --------------------------------------------------------------------------------

        [Test]
        public void AnEchoThatRingsItsShield_KeepsItsEye()
        {
            _config.MoveSpeed = 0f;
            WakeUp(Players(new Vector3(0f, 0f, -2.5f)));
            _brain.Provoke(EchoId);
            Run(0.5f, WithEcho(new Vector3(0f, 0f, -2.6f), new Vector3(1.5f, 0f, -1f)));
            Assert.That(_brain.TargetId, Is.EqualTo(EchoId));
        }

        [Test]
        public void AnEchoOutInFront_DrawsItsShield_WhichSticksAndHasToBePulledOut()
        {
            Vector3 aside = new Vector3(4f, 0f, 2f);
            WakeUp(Players(new Vector3(0f, 0f, -4f)));
            List<BossTarget> baited = WithEcho(new Vector3(0f, 0f, -4f), aside);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.ThrowWindup, baited, 0.5f), Is.True);
            Assert.That(_brain.Lures, Is.EqualTo(1));
            Assert.That(_brain.IsBare, Is.False);
            Assert.That(Reach(() => _brain.Shield == ShieldPlace.Stuck, baited, 2f), Is.True);
            Assert.That(_brain.IsBare, Is.True, "Nothing in front of it now.");

            // The echo has faded meanwhile. It goes to its shield and pulls; that is the time to strike.
            List<BossTarget> alone = Players(aside);
            Assert.That(Reach(() => _brain.IsWrenching, alone, _config.FetchLimit), Is.True);
            float bare = 0f;
            for (; bare < 5f && _brain.IsBare; bare += Step)
            {
                _brain.Tick(Step, alone);
            }

            Assert.That(bare, Is.GreaterThan(_config.WrenchTime - 0.1f).And.LessThan(_config.WrenchTime + 0.2f));
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Slamming), "It comes free with a slam: don't stay.");
        }

        [Test]
        public void ItDoesNotFallForEchoesAgainAndAgainWithoutRest()
        {
            WakeUp(Players(new Vector3(0f, 0f, -4f)));
            List<BossTarget> baited = WithEcho(new Vector3(0f, 0f, -4f), new Vector3(4f, 0f, 2f));
            Run(_config.LureRest - 1f, baited);
            Assert.That(_brain.Lures, Is.EqualTo(1));
        }

        [Test]
        public void TheWayToItsStuckShield_IsToldToWhoeverStandsInIt()
        {
            WakeUp(Players(new Vector3(0f, 0f, -4f)));
            Vector3 echo = new Vector3(0f, 0f, -4.5f);
            Assert.That(Reach(() => _brain.Shield == ShieldPlace.Stuck, WithEcho(echo, new Vector3(4f, 0f, 2f)), 3f), Is.True);
            List<BossTarget> inWay = Players(InFront(2.2f));
            Assert.That(_brain.TimeToBarge(Players(new Vector3(4f, 0f, 2f))), Is.Zero, "Nobody in its way.");
            float told = _brain.TimeToBarge(inWay);
            Assert.That(told, Is.GreaterThan(0f));
            var struck = new List<int>();
            float took = 0f;
            for (; took < 1f && struck.Count == 0; took += Step)
            {
                struck.AddRange(_brain.Tick(Step, inWay));
            }

            Assert.That(struck, Is.EqualTo(new[] { 0 }));
            Assert.That(took, Is.EqualTo(told).Within(0.05f));
        }

        [Test]
        public void TheStonesAreToldUntilTheyArrive()
        {
            List<BossTarget> waiting = Players(new Vector3(0f, 0f, -5.5f));
            WakeUp(waiting);
            _brain.Watch(0, true);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.Furrow, waiting, 8f), Is.True);
            float last = 0f;
            bool hit = false;
            for (float t = 0f; t < _config.FurrowTime && !hit; t += Step)
            {
                last = _brain.TimeToStones(waiting);
                hit = _brain.Tick(Step, waiting).Count > 0;
            }

            Assert.That(hit, Is.True);
            Assert.That(last, Is.InRange(0.005f, 0.07f));
            Assert.That(_brain.TimeToStones(waiting), Is.Zero);
        }

        // ---- Two of them (N052) -------------------------------------------------------------------------------------------

        [Test]
        public void AgainstTwo_ItStrikesTheOneBesideIt_WhileItsShieldStaysWithTheOther()
        {
            _config.MoveSpeed = 0f;
            _config.RelayFirst = 60f;
            List<BossTarget> both = Players(new Vector3(0f, 0f, -2.6f), new Vector3(2.4f, 0f, -0.3f));
            WakeUp(both);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.SideBlow, both, 5f), Is.True);
            Assert.That(_brain.SideTargetId, Is.Not.EqualTo(_brain.TargetId));
            int faced = _brain.TargetId;
            Assert.That(_brain.TimeToSide, Is.GreaterThan(0.3f), "There is time to see it.");
            List<int> struck = Run(_config.SideHitTime + 2f * Step, both);
            Assert.That(struck, Is.EqualTo(new[] { 1 - faced }));
            Assert.That(_brain.TargetId, Is.EqualTo(faced));
        }

        [Test]
        public void AloneThereIsNoSideBlowAndNoRelay()
        {
            Vector3 at = new Vector3(0f, 0f, -5f);
            WakeUp(Players(at));
            for (float t = 0f; t < 40f; t += Step)
            {
                at = new Vector3(4f * Mathf.Sin(t * 0.7f), 0f, -4f + 3f * Mathf.Cos(t * 0.9f));
                _brain.Tick(Step, Players(at));
                Assert.That(_brain.IsRelay, Is.False);
            }

            Assert.That(_brain.SideBlows, Is.Zero);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TheRelay_FliesFromOneToTheOther_AndOpensItWideOnlyIfBothSendItOn(int parries)
        {
            _config.MoveSpeed = 0f;
            _config.RelayFirst = 0f;
            _config.ChargeInitialDelay = 60f;
            List<BossTarget> both = Players(new Vector3(0f, 0f, -5f), new Vector3(4f, 0f, -3f));
            WakeUp(both);
            Assert.That(Reach(() => _brain.Phase == MachinePhase.Thrown, both, 4f), Is.True);
            Assert.That(_brain.IsRelay, Is.True);
            var struck = new List<int>();
            for (float t = 0f; t < 5f && _brain.Phase == MachinePhase.Thrown; t += Step)
            {
                var now = new List<int>(_brain.Tick(Step, both));
                struck.AddRange(now);
                foreach (int id in now)
                {
                    if (_brain.ShieldParries < parries)
                    {
                        Assert.That(_brain.ParryShield(), Is.True);
                    }
                }
            }

            Assert.That(struck, Does.Contain(0), "Both have to do something.");
            Assert.That(struck, Does.Contain(1), "Both have to do something.");
            Assert.That(_brain.IsBare, Is.False, "It has its shield back.");
            if (parries == 0)
            {
                Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
                return;
            }

            Assert.That(struck.Count, Is.EqualTo(2), "Whoever sent it on is not struck by it again.");
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_brain.LastOpening, Is.EqualTo(parries == 2 ? MachineOpening.Relay : MachineOpening.Parry));
            if (parries == 2)
            {
                Assert.That(_brain.OpenLength, Is.EqualTo(_config.RelayOpenTime));
            }
            else
            {
                Assert.That(_brain.OpenLength, Is.LessThan(_config.ThrowParryOpenTime));
            }
        }

        // ---- Whatever they do ---------------------------------------------------------------------------------------------

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        [TestCase(5, 2)]
        public void WhateverTheyDo_ItKeepsToItsGround_GetsItsShieldBack_AndNeverStandsIdle(int seed, int count)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var at = new Vector3[count];
            var goal = new Vector3[count];
            var echo = Vector3.zero;
            float echoFor = 0f, bare = 0f, idle = 0f, longestIdle = 0f;
            for (int i = 0; i < count; i++)
            {
                at[i] = goal[i] = new Vector3(i * 2f, 0f, -4f);
            }

            WakeUp(Players(at));
            for (float t = 0f; t < 180f; t += Step)
            {
                for (int i = 0; i < count; i++)
                {
                    if (random.Next(90) == 0)
                    {
                        goal[i] = new Vector3(Any(-8f, 8f), 0f, Any(-6f, 6f));
                    }

                    if (random.Next(120) == 0)
                    {
                        _brain.Watch(i, random.Next(2) == 0);
                    }

                    at[i] = Vector3.MoveTowards(at[i], goal[i], 6f * Step);
                }

                echoFor -= Step;
                if (echoFor < -4f)
                {
                    echoFor = 3f;
                    echo = at[0];
                }

                foreach (int id in _brain.Tick(Step, echoFor > 0f ? WithEcho(echo, at) : Players(at)))
                {
                    if (id < EchoId && random.Next(4) == 0)
                    {
                        if (_brain.LastHitKind == MachineAttackKind.Shield)
                        {
                            _brain.ParryShield();
                        }
                        else if (CustomsMachineBrain.ParryOpens(_brain.LastHitKind))
                        {
                            _brain.Open(MachineOpening.Parry, _config.ParryOpenTime);
                        }
                    }
                }

                if (random.Next(400) == 0)
                {
                    _brain.RingBell(random.Next(2) == 0);
                }

                bare = _brain.IsBare ? bare + Step : 0f;
                Assert.That(bare, Is.LessThan(9f), "The shield came back.");
                Assert.That(Mathf.Abs(_brain.Position.x), Is.LessThanOrEqualTo(6.41f));
                Assert.That(Mathf.Abs(_brain.Position.y), Is.LessThanOrEqualTo(5.01f));
                Assert.That(float.IsNaN(_brain.Facing.x) || float.IsNaN(_brain.ShieldAt.x), Is.False);
                bool idles = _brain.Phase == MachinePhase.Guarding && _brain.MoveVelocity.sqrMagnitude < 0.01f;
                idle = idles ? idle + Step : 0f;
                longestIdle = Mathf.Max(longestIdle, idle);
            }

            Assert.That(longestIdle, Is.LessThan(3.5f), "It doesn't just stand there.");
            Assert.That(_brain.Throws, Is.GreaterThan(2));
        }
    }
}
