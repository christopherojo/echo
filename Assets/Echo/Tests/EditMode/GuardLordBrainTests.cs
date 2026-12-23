using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The Guard-lord waits in the middle of her court (the origin, 2 m up) and faces south (-Z). Her right is west (-X). The
    /// floor is as large as in the scene.
    /// </summary>
    public class GuardLordBrainTests
    {
        const float Step = 1f / 60f;
        const float Floor = 2f;

        static readonly Rect Ground = Rect.MinMaxRect(-5.9f, -6f, 5.9f, 4.5f);

        GuardLordConfig _config;
        GuardLordBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _brain = new GuardLordBrain(_config, Ground, Vector3.up * Floor, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static Vector3 At(float x, float z, float up = 0f) => new Vector3(x, Floor + up, z);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        /// <summary>From her: so far to her right, so far ahead.</summary>
        Vector3 Seen(float right, float ahead, float up = 0f)
        {
            Vector2 f = _brain.Facing;
            Vector2 at = _brain.Position + f * ahead + new Vector2(f.y, -f.x) * right;
            return At(at.x, at.y, up);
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

        /// <summary>Runs until she starts this; false if she doesn't in time.</summary>
        bool RunTo(LordPhase phase, List<BossTarget> players, float limit = 10f)
        {
            for (float t = 0f; t < limit && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            return _brain.Phase == phase;
        }

        /// <summary>Runs into this attack up to a time in its take.</summary>
        void RunInto(LordPhase phase, float time, List<BossTarget> players)
        {
            _brain.Reset();
            _brain.Begin();
            Assert.That(RunTo(phase, players), Is.True, $"{phase}");
            while (_brain.PhaseTime < time - Step * 0.5f)
            {
                _brain.Tick(Step, players);
            }
        }

        [Test]
        public void WaitsUntilTheDuelBegins()
        {
            Assert.That(Run(5f, Players(At(0f, -2f))), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Waiting));
            Assert.That(_brain.Position, Is.EqualTo(Vector2.zero));
            _brain.Begin();
            Assert.That(Run(_config.Pauses[0] - 2f * Step, Players(At(0f, -2f))), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk), "Nobody is attacked before they can read her.");
        }

        [Test]
        public void StandingStillIsSafeNowhereInTheCourt()
        {
            var slow = new List<string>();
            for (float x = -6.5f; x <= 6.5f; x += 1.3f)
            {
                for (float z = -6.8f; z <= 6.7f; z += 1.35f)
                {
                    if (new Vector2(x, z).magnitude < 0.9f)
                    {
                        continue; // she stands there herself, and pushes them out
                    }

                    _brain.Reset();
                    _brain.Begin();
                    List<BossTarget> players = Players(At(x, z));
                    float hit = -1f;
                    for (float t = 0f; t < 15f && hit < 0f; t += Step)
                    {
                        hit = _brain.Tick(Step, players).Count > 0 ? t : hit;
                    }

                    if (hit < 0f || hit > 9f)
                    {
                        slow.Add($"({x:0.0}, {z:0.0}): {hit:0.0} s");
                    }
                }
            }

            Assert.That(slow, Is.Empty, string.Join("; ", slow));
        }

        [Test]
        public void SheLeavesTheMiddleAndGoesAfterWhoeverKeepsAway()
        {
            var runner = new Vector2(5f, -5f);
            float walked = 0f, middle = 0f, time = 30f;
            _brain.Begin();
            for (float t = 0f; t < time; t += Step)
            {
                // Somebody who keeps running round the edge.
                float around = t * 1.1f;
                runner = new Vector2(Mathf.Cos(around) * 5.6f, Mathf.Sin(around) * 5.6f - 0.5f);
                Vector2 was = _brain.Position;
                _brain.Tick(Step, Players(At(runner.x, runner.y)));
                walked += (_brain.Position - was).magnitude;
                middle += _brain.Position.magnitude < 1f ? Step : 0f;
            }

            Assert.That(walked, Is.GreaterThan(35f), "Metres in half a minute.");
            Assert.That(middle, Is.LessThan(time * 0.25f), "Seconds spent in the middle.");
        }

        [Test]
        public void HerFeetNeverLeaveHerGround()
        {
            var random = new System.Random(5);
            _brain.Begin();
            Vector2 a = new Vector2(3f, 3f), b = new Vector2(-3f, 3f), toA = a, toB = b;
            for (int i = 0; i < 60 * 120; i++)
            {
                if (i % 40 == 0)
                {
                    toA = new Vector2((float)random.NextDouble() * 13f - 6.5f, (float)random.NextDouble() * 13f - 6.6f);
                    toB = new Vector2((float)random.NextDouble() * 13f - 6.5f, (float)random.NextDouble() * 13f - 6.6f);
                    _brain.Hurt(12f);
                    _brain.ResolveLeft = Mathf.Max(0.1f, _brain.ResolveLeft - 0.006f);
                }

                // As fast as players run.
                a = Vector2.MoveTowards(a, toA, 7f * Step);
                b = Vector2.MoveTowards(b, toB, 7f * Step);
                Vector2 was = _brain.Position;
                _brain.Tick(Step, Players(At(a.x, a.y), At(b.x, b.y)));
                Vector2 at = _brain.Position;
                Assert.That(at.x >= Ground.xMin - 0.001f && at.x <= Ground.xMax + 0.001f && at.y >= Ground.yMin - 0.001f && at.y <= Ground.yMax + 0.001f, Is.True, $"{at} in {_brain.Phase}");
                Assert.That((at - was).magnitude, Is.LessThan(0.75f), $"No jump cuts: {_brain.Phase} at {_brain.PhaseTime:0.00}");
            }

            Assert.That(_brain.Wards, Is.EqualTo(2));
        }

        [Test]
        public void ReapsWhoIsNear_LungesAtWhoStandsOff_LeapsOrDashesAtWhoKeepsAway()
        {
            foreach ((float away, LordPhase[] wanted) in new[]
            {
                (2f, new[] { LordPhase.Reap }), (4.6f, new[] { LordPhase.Lunge, LordPhase.Reap }), (6.4f, new[] { LordPhase.Leap, LordPhase.Dash, LordPhase.Lunge }),
            })
            {
                _brain.Reset();
                _brain.Begin();
                for (float t = 0f; t < 5f && !_brain.Attacking; t += Step)
                {
                    _brain.Tick(Step, Players(At(0f, -away)));
                }

                Assert.That(wanted, Does.Contain(_brain.Phase), $"At {away} m");
            }
        }

        [Test]
        public void TheReapHitsWhoStands_AndPassesUnderAJumpOrShortOfWhoGetsBack()
        {
            List<BossTarget> near = Players(At(0f, -2f));
            RunInto(LordPhase.Reap, _config.Reap.HitFrom, near);
            Assert.That(Run(0.4f, near), Is.EqualTo(new[] { 0 }), "Once.");

            RunInto(LordPhase.Reap, _config.Reap.HitFrom, near);
            Assert.That(Run(0.4f, Players(At(0f, -2f, _config.ReapHeight + 0.1f))), Is.Empty, "Over it.");

            RunInto(LordPhase.Reap, _config.Reap.HitFrom, near);
            Assert.That(Run(0.4f, Players(Seen(0f, _config.ReapReach + _config.Reap.Distance + 0.1f))), Is.Empty, "Out of its way.");
        }

        [Test]
        public void ASecondSwingFollowsOnceSheIsHurt()
        {
            List<BossTarget> near = Players(At(0f, -2f));
            RunInto(LordPhase.Reap, _config.Reap.HitFrom, near);
            Run(_config.Reap.Length, near);
            Assert.That(_brain.Attacks(LordPhase.ReapBack), Is.Zero, "Not at first.");

            _brain.Reset();
            _brain.Begin();
            _brain.ResolveLeft = 0.6f;
            Assert.That(RunTo(LordPhase.Ward, near), Is.True);
            _brain.SilenceBells();
            Assert.That(RunTo(LordPhase.Reap, near), Is.True);
            Assert.That(RunTo(LordPhase.ReapBack, near, _config.ReapAgainAt + 0.1f), Is.True);
            Assert.That(Run(0.7f, Players(Seen(0f, 2f))), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AStepAsideOnceSheIsCommittedBeatsTheLunge()
        {
            List<BossTarget> players = Players(At(0f, -4.4f));
            RunInto(LordPhase.Lunge, _config.Lunge.Lock + Step, players);
            Vector2 facing = _brain.Facing;
            Assert.That(Run(0.5f, Players(Seen(0.8f, 4f))), Is.Empty);
            Assert.That(_brain.Facing, Is.EqualTo(facing), "She no longer turns.");

            RunInto(LordPhase.Lunge, _config.Lunge.Lock + Step, players);
            Assert.That(Run(0.5f, players), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AParriedLungeLeavesHerOpen()
        {
            RunInto(LordPhase.Lunge, _config.Lunge.HitFrom, Players(At(0f, -4.4f)));
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            Assert.That(Run(_config.ParryOpenTime - 2f * Step, Players(At(0f, -2f))), Is.Empty);
            Run(3f * Step, Players(At(0f, -2f)));
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk));
        }

        [Test]
        public void TheDashRunsPast_OnlyTheHooksSideIsDangerous()
        {
            foreach ((float right, int hits) in new[] { (1.8f, 1), (-1.4f, 0) })
            {
                _brain.Reset();
                _brain.Begin();
                List<BossTarget> far = null;
                for (float t = 0f; t < 20f && _brain.Phase != LordPhase.Dash; t += Step)
                {
                    // After every attack off to the corner furthest from her.
                    if (_brain.Phase == LordPhase.Stalk && _brain.PhaseTime < Step * 0.5f)
                    {
                        far = Players(At(_brain.Position.x > 0f ? -5.5f : 5.5f, _brain.Position.y > -1f ? -6f : 5f));
                    }

                    _brain.Tick(Step, far ?? Players(At(5.5f, -6f)));
                }

                Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Dash));
                Run(_config.Dash.Lock + Step, far);
                Vector2 from = _brain.Position;
                List<BossTarget> beside = Players(Seen(right, 2f));
                Assert.That(Run(0.6f, beside).Count, Is.EqualTo(hits), $"{right} m to her right");
                Assert.That((_brain.Position - from).magnitude, Is.GreaterThan(2.5f));
            }
        }

        [Test]
        public void TheLeapComesDownWhereTheyStood_AndMissesWhoMoved()
        {
            List<BossTarget> far = Players(At(5.5f, -5.5f));
            RunInto(LordPhase.Leap, _config.Leap.Lock + Step, far);
            Assert.That(Vector2.Distance(_brain.LeapMark, new Vector2(5.5f, -5.5f)), Is.LessThan(0.8f), "On top of them.");
            Assert.That(_brain.Height, Is.GreaterThan(1f), "Already in the air when she can no longer turn.");
            Assert.That(Run(0.6f, far), Is.EqualTo(new[] { 0 }));

            RunInto(LordPhase.Leap, _config.Leap.Lock + Step, far);
            Vector2 mark = _brain.LeapMark;
            Vector2 aside = mark + new Vector2(-_brain.Facing.y, _brain.Facing.x) * (_config.LeapRadius + 0.1f);
            Assert.That(Run(0.6f, Players(At(aside.x, aside.y))), Is.Empty);
        }

        [Test]
        public void HitTooOftenSheHopsAwayAndStrikesBack()
        {
            List<BossTarget> near = Players(At(0f, -1.6f));
            _brain.Begin();
            Run(0.2f, near);
            _brain.Hurt(_config.Patience - 5f);
            Run(Step, near);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk));
            _brain.Hurt(10f);
            Vector2 from = _brain.Position;
            Run(Step, near);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop));
            Run(_config.HopLength, near);
            Assert.That((_brain.Position - from).magnitude, Is.GreaterThan(2.5f));
            Run(_config.HopPause + 0.25f, near);
            Assert.That(_brain.Attacking, Is.True, "At once.");
        }

        [Test]
        public void SheFallsForAPlungingSmashOnce_ThenHopsOutFromUnderIt()
        {
            Vector3 above = At(0f, -1.6f, 1.2f);
            var plunging = new List<BossTarget> { new BossTarget(0, above, true, true) };
            List<BossTarget> near = Players(At(0f, -1.6f));
            _brain.Begin();
            Run(0.1f, near);
            Run(0.3f, plunging);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk), "The first one lands.");
            Run(0.1f, near);
            Run(2f * Step, plunging);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop), "The second doesn't.");
            Run(0.32f, plunging);
            Assert.That(_brain.Position.magnitude, Is.GreaterThan(2f), "Gone before it comes down.");
        }

        [Test]
        public void SheIsNeverPushedOutOfABlowSheIsMaking()
        {
            List<BossTarget> near = Players(At(0f, -2f));
            RunInto(LordPhase.Reap, 0.3f, near);
            _brain.Hurt(100f);
            Run(0.2f, near);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Reap));
            Run(0.5f, near);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop), "Right after it.");
        }

        [Test]
        public void AtEachStageSheLeapsHomeAndRaisesTheWardOnce_AndItSinksByItself()
        {
            List<BossTarget> far = Players(At(4f, -5f));
            _brain.Begin();
            Run(6f, far);
            Assert.That(_brain.Wards, Is.Zero);
            for (int stage = 0; stage < 2; stage++)
            {
                _brain.ResolveLeft = _config.Stages[stage] - 0.01f;
                Assert.That(RunTo(LordPhase.Ward, far), Is.True);
                Assert.That(_brain.Position.magnitude, Is.LessThan(0.05f), "In the middle.");
                int waves = _brain.Waves;
                Assert.That(Run(_config.WardTime - 2f * Step, Players(At(0f, -1f))), Is.Empty, "Only the water is dangerous now.");
                Assert.That(_brain.Waves - waves, Is.InRange(5, 7));
                Run(3f * Step, far);
                Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk));
                Run(10f, far);
                Assert.That(_brain.Wards, Is.EqualTo(stage + 1), "Once each.");
            }
        }

        [Test]
        public void SilencedBellsBreakOnlyAWard()
        {
            List<BossTarget> far = Players(At(4f, -5f));
            _brain.Begin();
            Assert.That(_brain.SilenceBells(), Is.False);
            _brain.ResolveLeft = 0.5f;
            Assert.That(RunTo(LordPhase.Ward, far), Is.True);
            Assert.That(_brain.SilenceBells(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            Assert.That(_brain.SilenceBells(), Is.False);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.BellOpenTime));
            Assert.That(Run(_config.BellOpenTime - 2f * Step, Players(At(0f, -1.5f))), Is.Empty);
        }

        [Test]
        public void TurnsToThePlayersOneAfterTheOther()
        {
            _brain.Begin();
            var targets = new List<int>();
            LordPhase last = _brain.Phase;
            List<BossTarget> players = Players(At(4f, -4f), At(-4f, -4f));
            for (float t = 0f; t < 25f; t += Step)
            {
                _brain.Tick(Step, players);
                if (_brain.Phase != last && _brain.Attacking)
                {
                    targets.Add(_brain.TargetId);
                }

                last = _brain.Phase;
            }

            Assert.That(targets.Count, Is.GreaterThan(5));
            for (int i = 1; i < targets.Count; i++)
            {
                Assert.That(targets[i], Is.Not.EqualTo(targets[i - 1]), string.Join(" ", targets));
            }
        }

        [Test]
        public void LeavesADownedPlayerForTheOneStillUp()
        {
            var players = new List<BossTarget> { new BossTarget(0, At(0f, -1.5f), false), new BossTarget(1, At(4f, -4f), true) };
            _brain.Begin();
            for (float t = 0f; t < 5f && !_brain.Attacking; t += Step)
            {
                Assert.That(_brain.Tick(Step, players), Has.No.Member(0));
            }

            Assert.That(_brain.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void OnceDisarmedSheNeverMovesOrAttacksAgain()
        {
            _brain.Begin();
            Run(1f, Players(At(0f, -4f)));
            _brain.Disarm();
            Vector2 at = _brain.Position;
            Assert.That(Run(20f, Players(At(at.x, at.y - 1.2f))), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Disarmed));
            Assert.That(_brain.Position, Is.EqualTo(at));
        }

        [Test]
        public void EveryAttackCanBeReadAndLeavesTimeToHitHer()
        {
            foreach (LordMove move in new[] { _config.Reap, _config.Lunge, _config.Dash, _config.Leap })
            {
                Assert.That(move.HitFrom, Is.GreaterThan(0.6f), "To see it coming.");
                Assert.That(move.Length - move.HitTo, Is.GreaterThan(0.6f), "To hit her.");
            }
        }
    }
}
