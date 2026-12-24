using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.Vfx;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests proving all 4 expanded mechanics trials spawn cleanly in Awakening with zero solid
    /// blockers, respond to Aerial Slash / Charged Heavy / Planted Echo / Echo Flask, and never interfere with
    /// existing TutorialDirector captions or Awakening progression.
    /// </summary>
    public class ExpandedTutorialPlayTests : InputTestFixture
    {
        PlayerJoinManager _manager;
        PlayerController _player;
        ExpandedMechanicsTrials _trials;

        public override void TearDown()
        {
            GamePause.Resume();
            JourneyProgression.Clear();
            base.TearDown();
        }

        IEnumerator LoadAwakening()
        {
            JourneyProgression.Reset();
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _player = _manager.Players[0];
            _trials = Object.FindAnyObjectByType<ExpandedMechanicsTrials>();
            Assert.That(_trials, Is.Not.Null, "ExpandedMechanicsTrials must self-attach in Awakening.");
        }

        static void Teleport(Component target, Vector3 position)
        {
            var cc = target.GetComponent<CharacterController>();
            cc.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            cc.enabled = true;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, what);
        }

        [UnityTest]
        public IEnumerator Awakening_SpawnsAllSixTrialsAndHealStationCleanly_WithZeroSolidBlockers()
        {
            yield return LoadAwakening();

            Assert.That(Object.FindObjectsByType<ExpandedMechanicsTrials>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(_trials.AerialStationRoot, Is.Not.Null);
            Assert.That(_trials.GuardBreakStationRoot, Is.Not.Null);
            Assert.That(_trials.EchoHarmonyStationRoot, Is.Not.Null);
            Assert.That(_trials.FlaskShrineStationRoot, Is.Not.Null);
            Assert.That(_trials.DodgeBellStationRoot, Is.Not.Null);
            Assert.That(_trials.PlungeSealStationRoot, Is.Not.Null);
            Assert.That(_trials.HealStationRoot, Is.Not.Null);
            Assert.That(_trials.Caption, Is.Not.Null);
            Assert.That(_trials.Caption.name, Is.EqualTo(ExpandedMechanicsTrials.CaptionObjectName));

            // Zero non-trigger colliders under ExpandedMechanicsTrials so nothing ever blocks corridor movement/tests.
            Collider[] solidColliders = _trials.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToArray();
            Assert.That(solidColliders, Is.Empty, "Expanded trial stations must never introduce solid blocking colliders.");

            // All IHittable targets exist and are trigger-based.
            Assert.That(_trials.AerialCrystalTarget(0), Is.Not.Null);
            Assert.That(_trials.AerialCrystalTarget(1), Is.Not.Null);
            Assert.That(_trials.GuardBreakWardTarget, Is.Not.Null);
            Assert.That(_trials.EchoSealTarget(0), Is.Not.Null);
            Assert.That(_trials.EchoSealTarget(1), Is.Not.Null);
            Assert.That(_trials.DodgeBellTargetAt(0), Is.Not.Null);
            Assert.That(_trials.DodgeBellTargetAt(1), Is.Not.Null);
            Assert.That(_trials.PlungeSealTargetHit, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Trial1_AerialChimes_RejectsGroundedHit_AndCompletesOnAerialSlashWithExp()
        {
            yield return LoadAwakening();

            Teleport(_player, ExpandedMechanicsTrialsState.AerialPlazaCenter + Vector3.back * 1.5f);
            yield return null;
            yield return null;

            Assert.That(_trials.Caption.Shown, Does.Contain("Aerial Slash"));

            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            IHittable left = _trials.AerialCrystalTarget(0);
            IHittable right = _trials.AerialCrystalTarget(1);

            // Grounded light swing bounces instead of shattering.
            left.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.CrystalsShatteredCount, Is.EqualTo(0));
            Assert.That(_trials.State.AerialGroundedBounces, Is.EqualTo(1));

            // Jump + Aerial Slash shatters both crystals and awards +15 EXP.
            left.ReceiveHit(new HitInfo(14f, AttackKind.Aerial, -1, Vector3.forward, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.CrystalsShatteredCount, Is.EqualTo(1));
            Assert.That(_trials.State.IsCompleted(TrialKind.AerialChimes), Is.False);

            right.ReceiveHit(new HitInfo(14f, AttackKind.Aerial, -1, Vector3.forward, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.AerialChimes), Is.True);
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.AerialExpReward));
        }

        [UnityTest]
        public IEnumerator Trial2_ChargedGuardBreak_DeflectsLight_AndShattersWithGuardBreakVfxOnChargedHeavy()
        {
            yield return LoadAwakening();

            Teleport(_player, ExpandedMechanicsTrialsState.GuardBreakWardPosition + Vector3.left * 1.5f);
            yield return null;
            yield return null;

            Assert.That(_trials.Caption.Shown, Does.Contain("Charged Heavy"));

            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            IHittable ward = _trials.GuardBreakWardTarget;

            ward.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.left, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.ChargedGuardBreak), Is.False);
            Assert.That(_trials.State.WardLightBounces, Is.EqualTo(1));

            CombatImpactVfx vfx = Object.FindAnyObjectByType<CombatImpactVfx>();
            int guardBreaksBefore = vfx != null ? vfx.GuardBreakTriggerCount : 0;

            ward.ReceiveHit(new HitInfo(51f, AttackKind.Heavy, -1, Vector3.left, 0.12f, attackerIndex: 0, chargeLevel: 2));
            yield return null;

            Assert.That(_trials.State.IsCompleted(TrialKind.ChargedGuardBreak), Is.True);
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.GuardBreakExpReward));
            vfx = Object.FindAnyObjectByType<CombatImpactVfx>();
            Assert.That(vfx, Is.Not.Null);
            Assert.That(vfx.GuardBreakTriggerCount, Is.GreaterThan(guardBreaksBefore), "Guard-break shockwave VFX triggered.");
        }

        [UnityTest]
        public IEnumerator Trial3_PlantedEchoHarmony_SpringAutoRefillsCharge_AndEchoCompletesWithBonusFlask()
        {
            yield return LoadAwakening();

            var caster = _player.GetComponent<EchoCaster>();
            Assert.That(caster, Is.Not.Null);
            while (caster.Charges.TrySpend())
            {
            }

            Assert.That(caster.Charges.Ready, Is.EqualTo(0));

            // Stepping beside the Free Echo Spring auto-refills 1 Echo charge.
            Teleport(_player, ExpandedMechanicsTrialsState.EchoSpringPosition);
            yield return WaitUntil(() => caster.Charges.Ready >= 1, 2f, "Free Echo Spring auto-refilled 1 Echo charge.");
            Assert.That(_trials.Caption.Shown, Does.Contain("Plant an Echo"));

            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            int pickupsBefore = Object.FindObjectsByType<FlaskPickup>(FindObjectsSortMode.None).Length;

            // Echo strikes Seal A while player strikes Seal B in unison.
            _trials.EchoSealTarget(0).ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0.06f, attackerIndex: 0, isEcho: true));
            yield return null;
            _trials.EchoSealTarget(1).ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0.06f, attackerIndex: 0, isEcho: false));
            yield return null;

            Assert.That(_trials.State.IsCompleted(TrialKind.PlantedEchoHarmony), Is.True);
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.EchoHarmonyExpReward));
            int pickupsAfter = Object.FindObjectsByType<FlaskPickup>(FindObjectsSortMode.None).Length;
            Assert.That(pickupsAfter, Is.GreaterThan(pickupsBefore), "Bonus Echo Flask crystal spawned on Echo Harmony.");
        }

        [UnityTest]
        public IEnumerator Trial4_EchoFlaskShrine_ClaimsAndAwardsFlaskPickupAndExp()
        {
            yield return LoadAwakening();

            _player.Flask.SetCharges(1);
            int expBefore = JourneyProgression.Current.TotalMemoryEarned;

            // Walk into the Echo Flask Shrine at the Mill Court checkpoint approach.
            Teleport(_player, ExpandedMechanicsTrialsState.FlaskShrinePosition + Vector3.left * 1.1f);
            yield return WaitUntil(() => _trials.State.IsCompleted(TrialKind.EchoFlaskShrine), 2f, "Echo Flask Shrine claimed.");
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.FlaskShrineExpReward));
            Assert.That(CheckpointRefugeVfx.Current, Is.Not.Null);
            Assert.That(CheckpointRefugeVfx.Current.FlaskRefillTriggerCount, Is.GreaterThanOrEqualTo(1));

            // Wait briefly for the spawned FlaskPickup crystal to magnetize to the player and grant +1 Flask.
            yield return WaitUntil(() => _player.Flask.Charges >= 2, 3f, "Player collected the Echo Flask Shrine crystal.");
        }

        [UnityTest]
        public IEnumerator Trial5_DodgeAttackBells_AndTrial6_PlungingSmash_CompleteWithExp()
        {
            yield return LoadAwakening();

            // Trial 5: Uncontested Village South Plaza — caption shows cleanly without duelHintActive suppression!
            Vector3 dodgeBellMid = (ExpandedMechanicsTrialsState.DodgeBellWestPosition + ExpandedMechanicsTrialsState.DodgeBellEastPosition) * 0.5f;
            Teleport(_player, dodgeBellMid + Vector3.back * 1.2f);
            yield return null;
            yield return null;
            Assert.That(_trials.Caption.Shown, Does.Contain("Dodge-Attack"));

            // Hit Bell 0 -> Dodge-Attack Bell 1
            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            _trials.DodgeBellTargetAt(0).ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.DodgeAttackBells), Is.False);
            _trials.DodgeBellTargetAt(1).ReceiveHit(new HitInfo(16f, AttackKind.Dash, -1, Vector3.right, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.DodgeAttackBells), Is.True);
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.DodgeBellExpReward));

            // Trial 6: Uncontested Village Mid Plaza — Plunging Smash Floor Medallion rejects grounded hit, shatters on AerialHeavy!
            Teleport(_player, ExpandedMechanicsTrialsState.PlungeSealPosition + Vector3.back * 1.2f);
            yield return null;
            yield return null;
            expBefore = JourneyProgression.Current.TotalMemoryEarned;
            _trials.PlungeSealTargetHit.ReceiveHit(new HitInfo(12f, AttackKind.Light, 0, Vector3.forward, 0.06f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.PlungingSmashSeal), Is.False);
            _trials.PlungeSealTargetHit.ReceiveHit(new HitInfo(30f, AttackKind.AerialHeavy, -1, Vector3.down, 0.12f, attackerIndex: 0));
            Assert.That(_trials.State.IsCompleted(TrialKind.PlungingSmashSeal), Is.True);
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(ExpandedMechanicsTrialsState.PlungeSealExpReward));
        }
    }
}
