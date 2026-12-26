using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Stumplash under the ground, the Leafwing over its target, the Tollbell and those it sets off.</summary>
    public class GreenwoodFoeBrainTests
    {
        const float Dt = 1f / 60f;
        MeleeEnemyConfig _config;
        MeleeEnemyBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            _config.RestTime = 0f;
            _config.CutRange = 3f;
            _config.AttackRange = 10f;
            _config.WindupTime = 0.6f;
            _config.StrikeTime = 0.25f;
            _config.RecoverTime = 1f;
            _config.SameAttackLimit = 2;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Digger()
        {
            _config.Digs = true;
            _config.MoveSpeed = 0f;
            _config.DigSpeed = 6f;
            _config.DigTime = 2f;
            _config.HeaveTime = 0.5f;
            _brain = new MeleeEnemyBrain(_config, Vector2.up);
        }

        static EnemySenses At(Vector2 offset, bool free = true) => new EnemySenses(true, offset, free);

        /// <summary>Moves it as it wants to and gives it its target's place anew each tick.</summary>
        Vector2 Follow(Vector2 self, Vector2 target)
        {
            _brain.Tick(Dt, At(target - self));
            return self + _brain.Velocity * Dt;
        }

        [Test]
        public void Digger_NeverWalks()
        {
            Digger();
            for (float t = 0f; t < 1f; t += Dt)
            {
                _brain.Tick(Dt, At(new Vector2(0f, 14f)));
                Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
            }

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Chase));
        }

        [Test]
        public void Digger_RunsUnderTheGround_HeavesBesideThem_AndComesUp()
        {
            Digger();
            Vector2 self = Vector2.zero, target = new Vector2(0f, 8f);
            float under = 0f, heaving = 0f;
            for (float t = 0f; t < 5f && _brain.State != MeleeState.Strike; t += Dt)
            {
                self = Follow(self, target);
                under += _brain.IsUnder ? Dt : 0f;
                heaving += _brain.IsHeaving ? Dt : 0f;
                Assert.That(_brain.StrikeLiveThisTick, Is.EqualTo(_brain.State == MeleeState.Strike));
            }

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Strike));
            Assert.That(Vector2.Distance(self, target), Is.LessThan(1.1f));
            Assert.That(heaving, Is.EqualTo(_config.HeaveTime).Within(3f * Dt), "It shows where it comes up.");
            Assert.That(under, Is.GreaterThan(7f / _config.DigSpeed));
            Assert.That(_brain.AttackId, Is.EqualTo(1));
        }

        [Test]
        public void Digger_ComesUpWhereItIs_WhenItCannotCatchThem()
        {
            Digger();
            Vector2 self = Vector2.zero, target = new Vector2(0f, 8f);
            float under = 0f;
            for (float t = 0f; t < 6f && _brain.State != MeleeState.Strike; t += Dt)
            {
                target += Vector2.up * (7f * Dt);
                self = Follow(self, target);
                under += _brain.IsUnder ? Dt : 0f;
            }

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Strike));
            Assert.That(under, Is.EqualTo(_config.DigTime + _config.HeaveTime).Within(4f * Dt));
        }

        [Test]
        public void Digger_IsCutLooseWhileItDigsIn_ButNotWhileItSweeps_NorUnderTheGround()
        {
            Digger();
            _config.ResistLightHits = true;
            _brain.Tick(Dt, At(new Vector2(0f, 8f)));
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Windup));
            Assert.That(_brain.TakeHit(interrupts: false), Is.True, "Any cut stops it from digging in.");
            Assert.That(_brain.State, Is.EqualTo(MeleeState.Stagger));

            _brain = new MeleeEnemyBrain(_config, Vector2.up);
            _brain.Tick(Dt, At(new Vector2(0f, 2f)));
            Assert.That(_brain.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Assert.That(_brain.TakeHit(interrupts: false), Is.False);

            _brain = new MeleeEnemyBrain(_config, Vector2.up);
            for (float t = 0f; t < 2f && !_brain.IsUnder; t += Dt)
            {
                _brain.Tick(Dt, At(new Vector2(0f, 8f)));
            }

            Assert.That(_brain.IsUnder && _brain.IsAttacking, Is.True, "It keeps its turn while it is on its way.");
            Assert.That(_brain.TakeHit(interrupts: true), Is.False);
            Assert.That(_brain.IsUnder, Is.True);
        }

        [Test]
        public void Digger_NeverSweepsAtSomebodyOutOfReach()
        {
            Digger();
            for (float t = 0f; t < 30f; t += Dt)
            {
                _brain.Tick(Dt, At(new Vector2(0f, 7f)));
                Assert.That(_brain.State == MeleeState.Windup && _brain.Attack == MeleeAttackKind.Cut, Is.False);
            }
        }

        [Test]
        public void Digger_StoppedShort_ComesUpThere()
        {
            Digger();
            for (float t = 0f; t < 2f && !_brain.IsUnder; t += Dt)
            {
                _brain.Tick(Dt, At(new Vector2(0f, 8f)));
            }

            _brain.StopShort();
            Assert.That(_brain.IsHeaving, Is.True);
            _brain.Tick(Dt, At(new Vector2(0f, 8f)));
            Assert.That(_brain.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Dropper_StaysOverThem_UntilTheLastMoment()
        {
            _config.Drops = true;
            _config.CutRange = 0f;
            _config.AttackRange = 4f;
            _config.MoveSpeed = 6f;
            _config.WindupTime = 1.2f;
            _config.WindupLockTime = 0.2f;
            _brain = new MeleeEnemyBrain(_config, Vector2.up);
            Vector2 self = Vector2.zero, target = new Vector2(0f, 3f), locked = Vector2.zero;
            for (float t = 0f; t < 3f && _brain.State != MeleeState.Strike; t += Dt)
            {
                target += Vector2.right * (4f * Dt);
                self = Follow(self, target);
                if (_brain.State == MeleeState.Windup && _brain.WindupProgress < 0.8f && _brain.WindupProgress > 0.7f)
                {
                    Assert.That(Vector2.Distance(self, target), Is.LessThan(0.2f), "Slower than it, they can't get out from under it.");
                    locked = self;
                }
            }

            Assert.That(_brain.State, Is.EqualTo(MeleeState.Strike));
            Assert.That(Vector2.Distance(self, target), Is.GreaterThan(0.6f), "It no longer follows at the end.");
            Assert.That(Vector2.Distance(self, locked), Is.LessThan(1f));
        }

        [Test]
        public void Ringer_KeepsAway_UntilItIsAlone()
        {
            _config.Tolls = true;
            _config.AttackRange = 13f;
            _config.CutRange = 1.9f;
            _config.RestTime = 6f;
            _config.WaitDistance = 8f;
            _config.MoveSpeed = 4f;
            _brain = new MeleeEnemyBrain(_config, Vector2.up);
            Vector2 self = Vector2.zero, target = new Vector2(0f, 5f);
            for (float t = 0f; t < 2f; t += Dt)
            {
                self = Follow(self, target);
            }

            Assert.That(Vector2.Distance(self, target), Is.GreaterThan(6.5f), "It backs off while it rests.");
            for (float t = 0f; t < 3f && _brain.State != MeleeState.Strike; t += Dt)
            {
                self = Follow(self, target);
            }

            Assert.That(_brain.State == MeleeState.Strike && _brain.Attack == MeleeAttackKind.Lunge, Is.True, "It rings from there.");
            _brain.IsAlone = true;
            for (float t = 0f; t < 6f && !(_brain.State == MeleeState.Strike && _brain.Attack == MeleeAttackKind.Cut); t += Dt)
            {
                self = Follow(self, target);
            }

            Assert.That(_brain.Attack, Is.EqualTo(MeleeAttackKind.Cut), "With nobody to ring for it comes itself.");
            Assert.That(Vector2.Distance(self, target), Is.LessThan(2.6f));
        }

        [Test]
        public void SetOff_ItWalksFaster_AndRestsLess()
        {
            _config.RestTime = 4f;
            _config.CutRange = 0f;
            _config.AttackRange = 2f;
            _config.MoveSpeed = 3f;
            _brain = new MeleeEnemyBrain(_config, Vector2.up) { Haste = 1.5f };
            var calm = new MeleeEnemyBrain(_config, Vector2.up);
            float first = 0f, second = 0f;
            for (float t = 0f; t < 4f; t += Dt)
            {
                _brain.Tick(Dt, At(new Vector2(0f, 1.5f)));
                calm.Tick(Dt, At(new Vector2(0f, 1.5f)));
                first = first == 0f && _brain.State == MeleeState.Windup ? t : first;
                second = second == 0f && calm.State == MeleeState.Windup ? t : second;
            }

            Assert.That(first, Is.GreaterThan(0f).And.LessThan(second * 0.5f));
            _brain = new MeleeEnemyBrain(_config, Vector2.up) { Haste = 1.5f };
            _brain.Tick(Dt, At(new Vector2(0f, 12f)));
            Assert.That(_brain.Velocity.magnitude, Is.EqualTo(4.5f).Within(0.01f));
        }

        [Test]
        public void ADazedPlayer_IsSafeFromTheNextBell_ForAWhile()
        {
            var daze = new Daze();
            Assert.That(daze.Begin(1f, 5f), Is.True);
            for (float t = 0f; t < 1.1f; t += Dt)
            {
                daze.Tick(Dt);
            }

            Assert.That(daze.IsOn, Is.False, "About a second.");
            Assert.That(daze.Begin(1f, 5f), Is.False, "Not again right after.");
            for (float t = 0f; t < 5.1f; t += Dt)
            {
                daze.Tick(Dt);
            }

            Assert.That(daze.Begin(1f, 5f), Is.True);
            daze.End();
            Assert.That(daze.MayBegin, Is.False, "Freed early, they are safe all the same.");
        }

        [Test]
        public void TheRing_MeetsEachWhereItsEdgeIs_AndStops()
        {
            var ring = new RingSpread(9f, 13f);
            var near = new Vector3(4f, 0.5f, 0f);
            for (float t = 0f; t < 0.25f; t += Dt)
            {
                ring.Tick(Dt);
            }

            Assert.That(ring.Reaches(near), Is.False, "It takes its time to get there.");
            for (float t = 0f; t < 1f; t += Dt)
            {
                ring.Tick(Dt);
            }

            Assert.That(ring.IsOver && ring.Reaches(near), Is.True);
            Assert.That(ring.Reaches(new Vector3(9.3f, 0f, 0f)), Is.False, "Here it ends.");
            Assert.That(ring.Reaches(new Vector3(4f, 5f, 0f)), Is.False, "Up on a ledge.");
        }

        [Test]
        public void ASweepThatGoesRound_KeepsAnEvenPace()
        {
            _config.Cut.Round = 1f;
            EnemyMotion sweep = EnemyMotions.Melee(MeleeState.Strike, MeleeAttackKind.Cut, 0f, _config, HitReaction.Light, 0f, 0);
            Assert.That(sweep.Rush, Is.Zero, "The blow is where the picture shows it.");
            Assert.That(EnemyMotions.Melee(MeleeState.Under, MeleeAttackKind.Lunge, 0f, _config, HitReaction.Light, 0f, 0).Clip, Is.EqualTo(EnemyMotions.Under));
        }
    }
}
