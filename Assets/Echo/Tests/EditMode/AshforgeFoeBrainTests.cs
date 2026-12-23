using System.Linq;
using Echo.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What Ashforge's enemies add to the melee brain: running again at once, and throwing a hook on a chain; and their built assets.</summary>
    public class AshforgeFoeBrainTests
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

        MeleeEnemyBrain Runner(int runs)
        {
            _config.Charges = true;
            _config.ChargeRuns = runs;
            _config.NextRunWindupTime = 0.4f;
            _config.AttackRange = 6.5f;
            _config.StrikeTime = 0.5f;
            _config.StrikeLungeDistance = 6f;
            return new MeleeEnemyBrain(_config, North);
        }

        static EnemySenses Target(float distance, bool there = true) => new EnemySenses(there, North * distance, true);

        static void RunTo(MeleeEnemyBrain brain, MeleeState state, EnemySenses senses, float most = 10f)
        {
            for (float t = 0f; brain.State != state; t += Dt)
            {
                Assert.That(t, Is.LessThan(most), $"Never came to {state}; it is in {brain.State}.");
                brain.Tick(Dt, senses);
            }
        }

        [Test]
        public void ARunThatMissed_IsFollowedByAnother_AfterAShorterWindup()
        {
            MeleeEnemyBrain brain = Runner(2);
            RunTo(brain, MeleeState.Strike, Target(6f));
            int first = brain.AttackId;
            RunTo(brain, MeleeState.Windup, Target(6f));
            Assert.That(brain.CurrentWindup, Is.EqualTo(0.4f));
            RunTo(brain, MeleeState.Strike, Target(6f), 0.45f);
            Assert.That(brain.AttackId, Is.EqualTo(first + 1), "It can strike the same player again.");
            RunTo(brain, MeleeState.Recover, Target(6f), 0.6f);
        }

        [Test]
        public void TheOwner_CanGiveItMoreRuns()
        {
            MeleeEnemyBrain brain = Runner(1);
            brain.ExtraRuns = 1;
            RunTo(brain, MeleeState.Strike, Target(6f));
            RunTo(brain, MeleeState.Windup, Target(6f));
            RunTo(brain, MeleeState.Strike, Target(6f));
            RunTo(brain, MeleeState.Recover, Target(6f), 0.6f);
        }

        [Test]
        public void ARunThatStruckSomebody_OrAWall_IsItsLast()
        {
            MeleeEnemyBrain brain = Runner(3);
            RunTo(brain, MeleeState.Strike, Target(6f));
            brain.StopShort();
            Assert.That(brain.State, Is.EqualTo(MeleeState.Recover));

            brain = Runner(3);
            RunTo(brain, MeleeState.Strike, Target(6f));
            brain.ChargeBlocked();
            Assert.That(brain.State, Is.EqualTo(MeleeState.Stagger));
            Assert.That(brain.IsDazed, Is.True);
            RunTo(brain, MeleeState.Chase, Target(6f));
        }

        [Test]
        public void WithNobodyLeft_ItDoesNotRunAgain()
        {
            MeleeEnemyBrain brain = Runner(3);
            RunTo(brain, MeleeState.Strike, Target(6f));
            RunTo(brain, MeleeState.Recover, Target(6f, there: false), 0.6f);
        }

        [Test]
        public void ACast_KeepsItsFeetWhereTheyAre_AndTellsHowFarTheHookIs()
        {
            _config.Casts = true;
            _config.AttackRange = 7f;
            _config.WindupStepBack = 0f;
            _config.StrikeTime = 0.36f;
            _config.StrikeLungeDistance = 7f;
            var brain = new MeleeEnemyBrain(_config, North);
            RunTo(brain, MeleeState.Strike, Target(6f));
            float last = -1f;
            while (brain.State == MeleeState.Strike)
            {
                Assert.That(brain.IsCasting, Is.True);
                Assert.That(brain.Velocity, Is.EqualTo(Vector2.zero));
                Assert.That(brain.StrikeProgress, Is.GreaterThan(last));
                last = brain.StrikeProgress;
                brain.Tick(Dt, Target(6f));
            }

            Assert.That(last, Is.GreaterThan(0.9f));
            Assert.That(brain.IsCasting, Is.False);
        }

        [Test]
        public void UpClose_TheHookman_CutsInstead()
        {
            _config.Casts = true;
            _config.AttackRange = 7f;
            _config.CutRange = 2.3f;
            var brain = new MeleeEnemyBrain(_config, North);
            RunTo(brain, MeleeState.Strike, Target(1.6f));
            Assert.That(brain.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Assert.That(brain.IsCasting, Is.False);
        }

        [Test]
        public void TheBuiltFoes_HaveWhatTheyNeed()
        {
            var cinderfin = AssetDatabase.LoadAssetAtPath<MeleeEnemyConfig>("Assets/Echo/Config/Cinderfin.asset");
            Assert.That(cinderfin.Charges && cinderfin.ChargeRuns > 1 && cinderfin.WakeRadius > 0f, Is.True);
            var hookhand = AssetDatabase.LoadAssetAtPath<MeleeEnemyConfig>("Assets/Echo/Config/Hookhand.asset");
            Assert.That(hookhand.Casts && hookhand.CutRange > 0f, Is.True);
            var slagtoad = AssetDatabase.LoadAssetAtPath<RangedEnemyConfig>("Assets/Echo/Config/Slagtoad.asset");
            Assert.That(slagtoad.Lobs && slagtoad.PoolRadius > 0f, Is.True);
            foreach (string name in new[] { "Cinderfin", "Hookhand", "Slagtoad" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab");
                Assert.That(prefab.GetComponent<Enemy>(), Is.Not.Null, name);
                Assert.That(prefab.GetComponentsInChildren<Renderer>(true).All(renderer => renderer.sharedMaterials.All(material => material != null)), Is.True, name);
            }
        }
    }
}
