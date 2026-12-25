using System.Collections.Generic;
using System.Linq;
using Echo.Editor;
using Echo.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What Highmarch's enemies add to the melee brain: charging, catching a smash, resting; and their built assets.</summary>
    public class HighmarchFoeBrainTests
    {
        const float Dt = 1f / 120f;
        static readonly Vector2 North = Vector2.up;

        MeleeEnemyConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            _config.CutRange = 0f;
            _config.SameAttackLimit = 0;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        MeleeEnemyBrain Ram()
        {
            _config.Charges = true;
            _config.AttackRange = 6.5f;
            _config.WindupStepBack = 0f;
            _config.StrikeTime = 0.72f;
            _config.StrikeLungeDistance = 7.5f;
            _config.RecoverStep = 1.2f;
            _config.WaitDistance = 5.5f;
            _config.CircleSpeed = 3.2f;
            return new MeleeEnemyBrain(_config, North);
        }

        static EnemySenses Target(float distance, bool mayAttack = true) => new EnemySenses(true, North * distance, mayAttack);

        /// <summary>Ticks until it is in that state, and returns how far it went on the way.</summary>
        static Vector2 RunTo(MeleeEnemyBrain brain, MeleeState state, EnemySenses senses, float dt = Dt, float most = 10f)
        {
            Vector2 moved = Vector2.zero;
            for (float t = 0f; brain.State != state; t += dt)
            {
                Assert.That(t, Is.LessThan(most), $"Never came to {state}; it is in {brain.State}.");
                brain.Tick(dt, senses);
                moved += brain.Velocity * dt;
            }

            return moved;
        }

        [Test]
        public void Charge_CoversItsDistanceEvenly_WhateverTheFrameRate([Values(1f / 30f, 1f / 60f, 1f / 144f)] float dt)
        {
            MeleeEnemyBrain brain = Ram();
            RunTo(brain, MeleeState.Strike, Target(6f), dt);
            Assert.That(brain.IsCharging, Is.True);

            brain.Tick(dt, Target(6f));
            Assert.That(brain.Velocity.magnitude, Is.EqualTo(7.5f / 0.72f).Within(0.01f), "No burst: it is up to speed at once and keeps it.");
            Vector2 moved = brain.Velocity * dt + RunTo(brain, MeleeState.Recover, Target(6f), dt);
            Assert.That(moved.y, Is.EqualTo(7.5f).Within(0.02f));
            Assert.That(brain.StrikeLiveThisTick, Is.True, "The horns are live to the end.");

            Vector2 skid = RunTo(brain, MeleeState.Chase, Target(6f), dt);
            Assert.That(skid.y, Is.EqualTo(1.2f).Within(0.02f), "Then it skids on.");
        }

        [Test]
        public void Charge_ThatStopsShort_DoesNotSkid()
        {
            MeleeEnemyBrain brain = Ram();
            RunTo(brain, MeleeState.Strike, Target(6f));
            brain.StopShort();

            Assert.That(brain.State, Is.EqualTo(MeleeState.Recover));
            Assert.That(RunTo(brain, MeleeState.Chase, Target(6f)).magnitude, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Charge_IntoAWall_DazesIt_AndNoBlowChangesHowLong()
        {
            MeleeEnemyBrain brain = Ram();
            RunTo(brain, MeleeState.Strike, Target(6f));
            brain.ChargeBlocked();
            Assert.That(brain.IsDazed, Is.True);

            brain.Tick(0.5f, Target(1f));
            Assert.That(brain.TakeHit(interrupts: false), Is.False);
            Assert.That(brain.TakeHit(interrupts: true), Is.True);
            Assert.That(brain.StaggerLeft, Is.EqualTo(_config.WallDazeTime - 0.5f).Within(1e-3f));

            RunTo(brain, MeleeState.Chase, Target(6f));
            Assert.That(brain.IsDazed, Is.False);
        }

        [Test]
        public void Wall_OnlyDazesACharge()
        {
            MeleeEnemyBrain brain = Ram();
            brain.Tick(Dt, Target(12f));
            brain.ChargeBlocked();
            Assert.That(brain.State, Is.EqualTo(MeleeState.Chase));
        }

        [Test]
        public void Charging_StopsBlowsFromTheFrontOnly()
        {
            MeleeEnemyBrain brain = Ram();
            RunTo(brain, MeleeState.Windup, Target(6f));
            Assert.That(brain.Stops(Vector2.down, plunging: false), Is.False, "While it winds up its horns aren't in the way yet.");

            RunTo(brain, MeleeState.Strike, Target(6f));
            Assert.That(brain.Stops(Vector2.down, plunging: false), Is.True, "Head on.");
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.True);
            Assert.That(brain.Stops(Vector2.right, plunging: false), Is.False, "From its side.");
            Assert.That(brain.Stops(Vector2.up, plunging: false), Is.False, "From behind.");
        }

        [Test]
        public void Rest_TrotsRoundTheTarget_LookingWhereItGoes()
        {
            _config.RestTime = 1.4f;
            MeleeEnemyBrain brain = Ram();
            _config.TurnSpeed = 400f;
            for (float t = 0f; t < 0.6f; t += Dt)
            {
                brain.Tick(Dt, Target(5.5f));
                Assert.That(brain.State, Is.EqualTo(MeleeState.Chase), "Half a rest before the first charge.");
            }

            Assert.That(brain.Velocity.magnitude, Is.EqualTo(3.2f).Within(1e-3f));
            Assert.That(Vector2.Angle(brain.Velocity, brain.Facing), Is.LessThan(0.1f));
            Assert.That(Mathf.Abs(Vector2.Dot(brain.Facing, North)), Is.LessThan(0.1f), "Side on to you.");

            RunTo(brain, MeleeState.Recover, Target(5.5f));
            RunTo(brain, MeleeState.Chase, Target(5.5f));
            float rested = 0f;
            for (; brain.State == MeleeState.Chase; rested += Dt)
            {
                brain.Tick(Dt, Target(5.5f));
            }

            Assert.That(rested, Is.InRange(1.4f - 0.03f, 1.4f + 90f / 400f), "And a whole one between two, plus the moment in which it turns to face them.");
            Assert.That(Vector2.Angle(brain.Facing, Target(5.5f).ToTarget), Is.LessThan(46f), "It doesn't wind up side on.");
        }

        [Test]
        public void Catch_TakesASmashFromTheFront_ButNotWhileItIsOpen()
        {
            _config.CatchTime = 0.45f;
            _config.AttackRange = 4f;
            var brain = new MeleeEnemyBrain(_config, North);
            brain.Tick(Dt, Target(6f));
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.True);
            Assert.That(brain.Stops(Vector2.down, plunging: false), Is.False, "Any other blow lands.");
            Assert.That(brain.Stops(Vector2.up, plunging: true), Is.False, "So does one from behind.");

            RunTo(brain, MeleeState.Windup, Target(3f));
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.True);
            brain.Catch();
            Assert.That(brain.IsAttacking, Is.False, "It gives up the thrust.");
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.True, "It holds the lance up.");

            RunTo(brain, MeleeState.Recover, Target(3f));
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.False, "After a thrust the lance is down.");
            brain.Stagger(0.4f);
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.False);
        }

        [Test]
        public void Shove_StepsBackAfterwards_AndTheRangeAloneDecides()
        {
            _config.CutRange = 1.5f;
            _config.RestTime = 100f; // it doesn't rest from someone this close
            _config.WindupStepBack = 0f;
            _config.Cut.StepDistance = 0f;
            _config.Cut.RecoverStep = -1.1f;
            var brain = new MeleeEnemyBrain(_config, North);
            for (int i = 0; i < 4; i++)
            {
                RunTo(brain, MeleeState.Recover, Target(1f));
                Assert.That(brain.Attack, Is.EqualTo(MeleeAttackKind.Cut), "However often in a row.");
                Assert.That(RunTo(brain, MeleeState.Chase, Target(1f)).y, Is.EqualTo(-1.1f).Within(0.02f));
            }
        }

        [Test]
        public void Lunger_HasNoneOfThis()
        {
            MeleeEnemyConfig plain = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            var brain = new MeleeEnemyBrain(plain, North);
            RunTo(brain, MeleeState.Strike, Target(2f));
            Assert.That(brain.IsCharging, Is.False);
            Assert.That(brain.Stops(Vector2.down, plunging: true), Is.False);
            RunTo(brain, MeleeState.Recover, Target(2f));
            Assert.That(RunTo(brain, MeleeState.Chase, Target(2f)).magnitude, Is.EqualTo(0f).Within(1e-4f), "Its recovery stands still.");
            brain.Tick(Dt, Target(2f));
            Assert.That(brain.State, Is.EqualTo(MeleeState.Windup), "It doesn't rest.");
            Object.DestroyImmediate(plain);
        }

        [Test]
        public void Prefabs_HaveEveryClipTheirMotionsAskFor()
        {
            (Enemy ramkin, Enemy wayguard, Enemy rimebell) = HighmarchFoeBuilder.Load();
            var always = new[] { EnemyMotions.Idle, EnemyMotions.Stagger, EnemyMotions.StaggerHeavy, EnemyMotions.Death };
            CheckClips(ramkin, always, EnemyMotions.Move, EnemyMotions.Windup, EnemyMotions.Charge, EnemyMotions.Recover, EnemyMotions.Dazed);
            CheckClips(wayguard, always, EnemyMotions.Move, EnemyMotions.Windup, EnemyMotions.Strike, EnemyMotions.Recover, EnemyMotions.CutWindup,
                EnemyMotions.Cut, EnemyMotions.CutRecover, EnemyMotions.Parried, EnemyMotions.Catch);
            CheckClips(rimebell, always, EnemyMotions.Aim, EnemyMotions.Fire);
        }

        static void CheckClips(Enemy prefab, IEnumerable<string> always, params string[] own)
        {
            Assert.That(prefab, Is.Not.Null);
            var controller = (AnimatorController)prefab.GetComponentInChildren<Animator>().runtimeAnimatorController;
            Assert.That(controller.layers[0].stateMachine.states.Select(state => state.state.name), Is.SupersetOf(always.Concat(own)), prefab.name);
            Assert.That(controller.layers[0].stateMachine.states.All(state => state.state.motion != null), Is.True, prefab.name);
        }

        [Test]
        public void Configs_KeepTheirPromises()
        {
            (Enemy ramkin, Enemy wayguard, Enemy rimebell) = HighmarchFoeBuilder.Load();
            const float body = 0.4f, running = 7f;

            var ram = (MeleeEnemyConfig)ramkin.Config;
            Assert.That(ram.StrikeLungeDistance / ram.StrikeTime, Is.GreaterThan(running * 1.3f), "Nobody outruns it.");
            Assert.That(ram.StrikeLungeDistance, Is.InRange(7f, 8f));
            Assert.That(ram.WindupTime - ram.WindupLockTime, Is.LessThan(ram.WindupTime), "A late step aside works.");
            Assert.That(ram.WallDazeTime, Is.GreaterThan(ram.RecoverTime));
            Assert.That(ram.ParryCueTime, Is.EqualTo(0f), "No gold glint: this can't be parried.");

            var guard = (MeleeEnemyConfig)wayguard.Config;
            float near = guard.HitboxCenter.z - guard.HitboxSize.z * 0.5f, far = guard.HitboxCenter.z + guard.HitboxSize.z * 0.5f + guard.StrikeLungeDistance;
            Assert.That(near - body, Is.EqualTo(1.3f).Within(0.05f), "Inside this the lance is past you.");
            Assert.That(far, Is.EqualTo(4f).Within(0.1f));
            Assert.That(guard.CutRange, Is.GreaterThanOrEqualTo(near - body), "There it shoves instead: no spot where it can do nothing.");
            Assert.That(guard.CatchTime, Is.GreaterThan(0f));

            var bell = (RangedEnemyConfig)rimebell.Config;
            float gap = 2f * 7f * Mathf.Sin(bell.ShardSpread * 0.5f * Mathf.Deg2Rad) - 2f * (bell.ShardRadius + body);
            Assert.That(gap, Is.GreaterThan(1f), "At 7 m there is room to stand between two shards.");
            Assert.That(bell.ShardSpeed, Is.LessThan(running));
            Assert.That(bell.MoveSpeed + bell.KnockbackSpeed, Is.EqualTo(0f), "It is rooted.");

            foreach (Enemy prefab in new[] { ramkin, wayguard, rimebell })
            {
                Assert.That(prefab.Config.KillHeight, Is.LessThan(-20f), "Highmarch's camp lies at -7.5 m.");
                Assert.That(new SerializedObject(prefab).FindProperty("_attackZoneMaterial").objectReferenceValue, Is.Null, "No marks on the ground (D49).");
            }
        }
    }
}
