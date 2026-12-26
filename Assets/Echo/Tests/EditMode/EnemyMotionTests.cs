using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class EnemyMotionTests
    {
        MeleeEnemyConfig _melee;
        RangedEnemyConfig _ranged;
        BossConfig _boss;

        [SetUp]
        public void SetUp()
        {
            _melee = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            _ranged = ScriptableObject.CreateInstance<RangedEnemyConfig>();
            _boss = ScriptableObject.CreateInstance<BossConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_melee);
            Object.DestroyImmediate(_ranged);
            Object.DestroyImmediate(_boss);
        }

        [Test]
        public void Lunger_EachAttackPhase_PlaysItsOwnClipFittedToItsTime()
        {
            EnemyMotion windup = EnemyMotions.Melee(MeleeState.Windup, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 0);
            EnemyMotion strike = EnemyMotions.Melee(MeleeState.Strike, MeleeAttackKind.Lunge, 9f, _melee, HitReaction.Light, _melee.StaggerDuration, 0);
            EnemyMotion recover = EnemyMotions.Melee(MeleeState.Recover, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 0);

            Assert.That((windup.Clip, windup.Duration), Is.EqualTo((EnemyMotions.Windup, _melee.WindupTime)));
            Assert.That((strike.Clip, strike.Duration), Is.EqualTo((EnemyMotions.Strike, _melee.StrikeTime)));
            Assert.That((recover.Clip, recover.Duration), Is.EqualTo((EnemyMotions.Recover, _melee.RecoverTime)));
        }

        [Test]
        public void Lunger_WideCut_HasItsOwnClips()
        {
            string Clip(MeleeState state) => EnemyMotions.Melee(state, MeleeAttackKind.Cut, 0f, _melee, HitReaction.Light, 0f, 0).Clip;

            Assert.That((Clip(MeleeState.Windup), Clip(MeleeState.Strike), Clip(MeleeState.Recover)),
                Is.EqualTo((EnemyMotions.CutWindup, EnemyMotions.Cut, EnemyMotions.CutRecover)));
            Assert.That(EnemyMotions.Melee(MeleeState.Windup, MeleeAttackKind.Cut, 0f, _melee, HitReaction.Light, 0f, 0).Duration,
                Is.EqualTo(_melee.Cut.WindupTime));
        }

        [Test]
        public void Chasing_WalksWhenMovingAndStandsWhenNot()
        {
            Assert.That(EnemyMotions.Melee(MeleeState.Chase, MeleeAttackKind.Lunge, 3.5f, _melee, HitReaction.Light, _melee.StaggerDuration, 0).Clip, Is.EqualTo(EnemyMotions.Move));
            Assert.That(EnemyMotions.Melee(MeleeState.Chase, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 0).Clip, Is.EqualTo(EnemyMotions.Idle));
            Assert.That(EnemyMotions.Ranged(RangedState.Reposition, 3f, _ranged, HitReaction.Light, 0).Clip, Is.EqualTo(EnemyMotions.Move));
        }

        [Test]
        public void Stagger_PicksTheReactionByHowHardItWasHit()
        {
            EnemyMotion light = EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 1);
            EnemyMotion heavy = EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Heavy, _melee.StaggerDuration, 2);
            EnemyMotion parried = EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Parried, _melee.ParriedStaggerDuration, 3);

            Assert.That((light.Clip, light.Duration), Is.EqualTo((EnemyMotions.Stagger, _melee.StaggerDuration)));
            Assert.That((heavy.Clip, heavy.Duration), Is.EqualTo((EnemyMotions.StaggerHeavy, _melee.StaggerDuration)));
            Assert.That((parried.Clip, parried.Duration), Is.EqualTo((EnemyMotions.Parried, _melee.ParriedStaggerDuration)));
        }

        [Test]
        public void SecondHit_RestartsTheStagger()
        {
            EnemyMotion first = EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 1);
            EnemyMotion second = EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 2);

            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(EnemyMotions.Melee(MeleeState.Stagger, MeleeAttackKind.Lunge, 0f, _melee, HitReaction.Light, _melee.StaggerDuration, 1), Is.EqualTo(first));
        }

        [Test]
        public void Spitter_AimsThenFiresThroughItsRecovery()
        {
            EnemyMotion aim = EnemyMotions.Ranged(RangedState.Aim, 0f, _ranged, HitReaction.Light, 0);
            EnemyMotion fire = EnemyMotions.Ranged(RangedState.Recover, 0f, _ranged, HitReaction.Light, 0);

            Assert.That((aim.Clip, aim.Duration), Is.EqualTo((EnemyMotions.Aim, _ranged.AimTime)));
            Assert.That((fire.Clip, fire.Duration), Is.EqualTo((EnemyMotions.Fire, _ranged.RecoverTime)));
        }

        [Test]
        public void Bulwark_RecoveryMatchesTheAttackBeforeIt()
        {
            Assert.That(EnemyMotions.Boss(BossState.Recover, BossState.Sweep, 0f, 0f, 0.9f, _boss).Clip, Is.EqualTo(EnemyMotions.SweepRecover));
            Assert.That(EnemyMotions.Boss(BossState.Recover, BossState.SlamLeap, 0f, 0f, 1f, _boss).Clip, Is.EqualTo(EnemyMotions.SlamLand));
            Assert.That(EnemyMotions.Boss(BossState.Recover, BossState.Charge, 0f, 0f, 0.8f, _boss).Clip, Is.EqualTo(EnemyMotions.ChargeRecover));
            Assert.That(EnemyMotions.Boss(BossState.Recover, BossState.Charge, 0f, 0f, 0.8f, _boss).Duration, Is.EqualTo(0.8f));
        }

        [Test]
        public void Bulwark_WindupsStretchToTheCurrentWindup()
        {
            // Phase two shortens the wind-up; the clip follows.
            EnemyMotion sweep = EnemyMotions.Boss(BossState.SweepWindup, BossState.Sweep, 0f, 0.675f, 0f, _boss);

            Assert.That((sweep.Clip, sweep.Duration), Is.EqualTo((EnemyMotions.SweepWindup, 0.675f)));
        }

        [Test]
        public void SpeedFor_FitsTheClipOrMatchesTheFeet()
        {
            Assert.That(new EnemyMotion("Windup", 0.6f).SpeedFor(1.2f, 0f), Is.EqualTo(2f).Within(1e-5));
            Assert.That(new EnemyMotion("Move", 0f, 3f).SpeedFor(1f, 4.5f), Is.EqualTo(1.5f).Within(1e-5));
            Assert.That(new EnemyMotion("Move", 0f, 3f).SpeedFor(1f, 30f), Is.EqualTo(2.6f).Within(1e-5));
            Assert.That(new EnemyMotion("Move", 0f, 5f).SpeedFor(1f, 1.6f), Is.EqualTo(0.32f).Within(1e-5), "A crab that circles slowly doesn't patter.");
            Assert.That(new EnemyMotion("Move", 0f, 3f, way: StepWay.Back).SpeedFor(1f, 3f), Is.EqualTo(-1f).Within(1e-5), "Backing off, the feet go backwards.");
            Assert.That(new EnemyMotion("Death").SpeedFor(1.5f, 0f), Is.EqualTo(1f));
        }

        /// <summary>Rushing changes the shape of a swing, never when it ends.</summary>
        [Test]
        public void Rush_BendsTheClip_ButStillFinishesOnTime()
        {
            foreach (float rush in new[] { 0.9f, 0.6f, 0f, -0.5f })
            {
                var motion = new EnemyMotion("Windup", 0.5f, rush: rush);
                float played = 0f, half = 0f;
                const int steps = 1000;
                for (int i = 0; i < steps; i++)
                {
                    float at = (i + 0.5f) / steps * 0.5f;
                    played += motion.SpeedFor(1.2f, 0f, at) * 0.5f / steps;
                    half = i < steps / 2 ? played : half;
                }

                Assert.That(played, Is.EqualTo(1.2f).Within(0.01f), $"rush {rush}");
                Assert.That(half, rush > 0f ? Is.GreaterThan(0.75f) : rush < 0f ? Is.LessThan(0.5f) : Is.EqualTo(0.6f).Within(0.01f), $"rush {rush}");
            }
        }
    }
}
