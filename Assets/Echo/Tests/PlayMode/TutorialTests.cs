using System.Collections;
using System.Linq;
using Echo.Awakening;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>From the first arch to the Fractured Bridge: the memories, the practice courts, seams, joins and checkpoints.</summary>
    public class TutorialTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        TutorialDirector _director;
        PlayerController _player;

        public override void TearDown()
        {
            GamePause.Resume();
            base.TearDown();
        }

        IEnumerator Load()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _director = Object.FindAnyObjectByType<TutorialDirector>();
            _player = _manager.Players[0];
        }

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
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

        static IEnumerator Watch(float seconds, System.Func<bool> done, System.Func<string> state)
        {
            float end = Time.realtimeSinceStartup + seconds;
            string last = null;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                string now = state();
                if (now != last)
                {
                    Debug.Log("[Watch] " + now);
                    last = now;
                }

                yield return null;
            }
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>Three light blows in a steady beat, tried up to four times: a single press can get lost under load.</summary>
        IEnumerator Chain(UnityEngine.InputSystem.Controls.ButtonControl button, System.Func<bool> done)
        {
            for (int round = 0; round < 4 && !done(); round++)
            {
                for (int blow = 0; blow < 3; blow++)
                {
                    yield return Tap(button);
                    yield return new WaitForSeconds(0.42f);
                }

                yield return new WaitForSeconds(1f);
            }
        }

        /// <summary>Arrives in a court the way a player does: placed just short of it, then walking in.</summary>
        IEnumerator WalkInto(float z)
        {
            Teleport(_player, new Vector3(0f, 0f, z - 1.5f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > z + 0.6f, 3f, $"Walked past Z {z}.");
            Release(_keyboard.wKey);
            yield return null;
        }

        IEnumerator WaitForPractice(Lesson lesson)
        {
            yield return WaitUntil(() => _director.Progress.PhaseOf(lesson) == LessonPhase.Practising, 20f, $"{lesson} memory played.");
        }

        /// <summary>The words on the lesson strip, or nothing.</summary>
        string Hint => Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(c => c.name == "Tutorial Hint").Shown;

        /// <summary>Practice cues start hidden, so GameObject.Find can't see them.</summary>
        static Transform Cue(string name) => GameObject.Find("Tutorial Stretch").transform.Find(name);

        /// <summary>The clips move the bones, not the model's root: measure the drawn body.</summary>
        Vector3 GuardBody => _director.Replay.Guard.GetComponentInChildren<SkinnedMeshRenderer>().bounds.center;

        [UnityTest]
        public IEnumerator Stretch_IsBuilt_OldEndGone_ActorsAreVisualOnly_OnOneRoot()
        {
            yield return Load();
            Assert.That(GameObject.Find("Temporary End"), Is.Null, "The old end at Z 19 is retired.");
            Assert.That(Object.FindObjectsByType<TutorialDirector>(FindObjectsSortMode.None).Length, Is.EqualTo(1));

            MemoryReplay replay = _director.Replay;
            Assert.That(replay.Guard, Is.Not.Null, "Remembered guard imported.");
            Assert.That(replay.Assassin, Is.Not.Null, "Remembered assassin imported.");
            Assert.That(replay.Guard.parent.parent, Is.SameAs(replay.transform));
            Assert.That(replay.Assassin.parent.parent, Is.SameAs(replay.transform));
            Assert.That(replay.Guard.parent.localRotation, Is.EqualTo(replay.Assassin.parent.localRotation), "Same axis correction.");
            Assert.That(replay.Guard.parent.localPosition, Is.EqualTo(replay.Assassin.parent.localPosition), "Same root transform.");
            foreach (string take in new[] { "Pursuit", "Combo", "Dodge", "Parry", "Death" })
            {
                Assert.That(replay.Has(take), Is.True, $"{take} clips for both actors.");
            }

            Assert.That(replay.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (Animator animator in replay.GetComponentsInChildren<Animator>(true))
            {
                Assert.That(animator.runtimeAnimatorController, Is.Null, "No controller states: one clock drives both.");
                Assert.That(animator.applyRootMotion, Is.False);
            }

            Assert.That(replay.GetComponentsInChildren<Animator>(true).Length, Is.EqualTo(2));
            Assert.That(replay.GetComponentsInChildren<PlayerController>(true), Is.Empty);
            Assert.That(replay.GetComponentsInChildren<Echo.Echoes.EchoGhost>(true), Is.Empty);
            // PT-14: Stray Replay Seal gold discs, floating FB_ValleyHouse props, and Duel Street AX_Breach blocking bricks are gone.
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Replay Seal"), Is.False, "Stray gold Replay Seal discs removed.");
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name.StartsWith("FB_ValleyHouse")), Is.False, "Floating bridge houses removed.");
            GameObject duelStreet = GameObject.Find("Duel Street");
            Assert.That(duelStreet, Is.Not.Null);
            Assert.That(duelStreet.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("AX_Breach")), Is.False, "Collisionless blocking bricks removed from Duel Street.");
        }

        [UnityTest]
        public IEnumerator ThroughTheArch_ThePursuitPlays_AfterTheGuideHasGone_AndCompletesAtTheCourt()
        {
            yield return Load();
            Teleport(_player, new Vector3(0f, 0f, 8f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 14f, 4f, "Through the arch.");
            Release(_keyboard.wKey);

            AwakeningDirector opening = Object.FindAnyObjectByType<AwakeningDirector>();
            Assert.That(opening.IsComplete, Is.True);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Pursuit, 4f, "The pursuit memory starts.");
            Assert.That(opening.Guide.IsVisible, Is.False, "Never two memories at once.");
            yield return WaitUntil(() => _director.Replay.Fade > 0.5f, 1f, "The pair fades in.");
            Vector3 guard = GuardBody;
            yield return new WaitForSeconds(0.8f);
            Assert.That(Vector3.Distance(GuardBody, guard), Is.GreaterThan(0.3f), "The remembered guard runs.");

            // PT-15: Walking around the jump brick on either side is blocked — players MUST jump over it!
            Teleport(_player, new Vector3(2.2f, 0f, 26.2f));
            yield return null;
            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.8f);
            Release(_keyboard.wKey);
            Assert.That(_player.transform.position.z, Is.LessThan(27.6f), "East flank of jump hurdle blocks walking around.");

            // Jump right over the central rubble hurdle and run to the combo court.
            Teleport(_player, new Vector3(0f, 0f, 26.3f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 26.8f, 2f, "Approached rubble.");
            Press(_keyboard.spaceKey);
            yield return new WaitForSeconds(0.4f);
            Release(_keyboard.spaceKey);
            yield return WaitUntil(() => _player.transform.position.z > 32.5f, 8f, "Jumped cleanly over the rubble hurdle.");
            Release(_keyboard.wKey);
            Assert.That(_director.Progress.IsDone(Lesson.Pursuit), Is.True);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max), "The pursuit memory never hurts.");
        }

        [UnityTest]
        public IEnumerator Combo_SeamHolds_UntilAFullChain_ThenOpens()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitForPractice(Lesson.Combo);
            Assert.That(_director.IsSeamClosed(Lesson.Combo), Is.True);
            var caster = _player.GetComponent<Echo.Echoes.EchoCaster>();
            int parts = caster.Charges.Parts;

            // Mashing is one swing: no chain.
            for (int i = 0; i < 6; i++)
            {
                yield return Tap(_keyboard.jKey);
            }

            yield return new WaitForSeconds(1.2f);
            Assert.That(_director.Progress.IsDone(Lesson.Combo), Is.False);

            Debug.Log($"[Watch] before chain swing {_player.SwingId} {_player.CurrentAttack} demo {_director.Progress.Demo}");
            yield return Tap(_keyboard.jKey);
            Debug.Log($"[Watch] 1 swing {_player.SwingId} {_player.CurrentAttack} step {_player.ComboStepIndex}");
            yield return new WaitForSeconds(0.5f);
            yield return Tap(_keyboard.jKey);
            Debug.Log($"[Watch] 2 swing {_player.SwingId} {_player.CurrentAttack} step {_player.ComboStepIndex}");
            yield return new WaitForSeconds(0.5f);
            yield return Tap(_keyboard.jKey);
            yield return Watch(1.5f, () => _director.Progress.IsDone(Lesson.Combo),
                () => $"swing {_player.SwingId} {_player.CurrentAttack} step {_player.ComboStepIndex} grounded {_player.IsGrounded} z {_player.transform.position.z:F2}");
            Assert.That(_director.Progress.IsDone(Lesson.Combo), Is.True, "The full chain passes.");
            Assert.That(_director.IsSeamClosed(Lesson.Combo), Is.False, "The seam opens at once.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(1), "Checkpoint in the combo court.");
            Assert.That(caster.Charges.Parts, Is.EqualTo(parts), "No charge from swinging at a memory.");
        }

        [UnityTest]
        public IEnumerator Dodge_StandingStill_DealsNonLethalDamage_AndHealthOrbStationHeals()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 53f));
            float startHp = _player.Life.Health.Current;
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID()) >= 2, 12f, "Two misses against fast lunge.");
            Assert.That(_director.Progress.IsSeamOpen(Lesson.Dodge), Is.False, "PT-15: Must pass 3 consecutive dodges.");
            Assert.That(_director.Progress.IsDone(Lesson.Dodge), Is.False);
            Assert.That(Hint, Does.Contain("dodge-roll 3 lunges in a row"));
            Assert.That(_player.Life.Health.Current, Is.LessThan(startHp), "PT-15: Fast lunge shadow deals real non-lethal damage.");
            Assert.That(_player.Life.Health.Current, Is.GreaterThanOrEqualTo(1f), "Damage is always non-lethal.");

            // Immediately after Dodge court sits the Health Orb Healing Station at Z=65, restoring full HP.
            Teleport(_player, ExpandedMechanicsTrialsState.HealStationPosition + Vector3.back * 1.2f);
            yield return WaitUntil(() => _player.Life.Health.Current >= startHp - 0.1f, 3f, "Health Orb Station restored HP.");
        }

        [UnityTest]
        public IEnumerator Combo_MashingForAWhile_ShowsHint_WithoutBypassingSeam()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitForPractice(Lesson.Combo);
            float until = Time.time + 12f;
            while (Time.time < until && !_director.Progress.HintVisible(Lesson.Combo))
            {
                yield return Tap(_keyboard.jKey);
                yield return new WaitForSeconds(0.1f);
            }

            Assert.That(_director.Progress.HintVisible(Lesson.Combo), Is.True, "Hint appears after broken chains.");
            Assert.That(_director.Progress.IsSeamOpen(Lesson.Combo), Is.False, "PT-15: Seam stays shut until a full chain is landed.");
            Assert.That(_director.Progress.IsDone(Lesson.Combo), Is.False, "Mashing doesn't pass.");
            Assert.That(Hint, Does.Contain("each as the last one ends"));
        }

        [UnityTest]
        public IEnumerator Drills_ReachAPlayerWaitingAtTheShutBarrier()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 61f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID()) >= 1, 10f, "Dodge drill reaches the barrier.");
            Assert.That(_player.Life.Health.Current, Is.LessThan(_player.Life.Health.Max), "Lunge hurts at the barrier.");

            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 79f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()) >= 1, 14f, "Parry drill reaches the barrier.");
        }

        [UnityTest]
        public IEnumerator Dodge_ThreeConsecutiveRollsAfterTheTell_Passes()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Transform trace = Cue("Dodge Trace 1");

            for (int streak = 1; streak <= 3; streak++)
            {
                Teleport(_player, new Vector3(0f, 0f, 53f));
                yield return WaitUntil(() => trace.gameObject.activeSelf && trace.localScale.x > 1.5f, 6f, $"Tell {streak} locks.");
                if (streak == 1)
                {
                    Assert.That(Hint, Does.Contain("Shift").And.Contain("3 lunges in a row"));
                }

                Press(_keyboard.dKey);
                yield return null;
                yield return Tap(_keyboard.leftShiftKey);
                yield return new WaitForSeconds(0.45f);
                Release(_keyboard.dKey);
                yield return WaitUntil(() => !trace.gameObject.activeSelf, 2f, $"Lunge {streak} finished.");
                if (streak < 3)
                {
                    Assert.That(_director.Progress.IsDone(Lesson.Dodge), Is.False, $"Still need 3 in a row (completed {streak}).");
                }
            }

            Assert.That(_director.Progress.IsDone(Lesson.Dodge), Is.True, "3 consecutive dodge rolls pass Dodge!");
            Assert.That(_director.IsSeamClosed(Lesson.Dodge), Is.False);
        }

        [UnityTest]
        public IEnumerator Parry_RehearsalFirst_ThreeConsecutiveTimedParriesPass()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 71f));
            Transform cue = Cue("Parry Chevrons 1");
            float Gap() => cue.GetChild(1).localPosition.x;

            // First contact: a rehearsal, nothing asked.
            yield return WaitUntil(() => cue.gameObject.activeSelf, 3f, "The chevrons appear.");
            Assert.That(Hint, Does.Contain("L").And.Contain("3 strikes in a row"));
            yield return WaitUntil(() => !cue.gameObject.activeSelf, 3f, "The rehearsal contact.");
            Assert.That(_director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()), Is.EqualTo(0));

            // 3 consecutive timed parries!
            for (int streak = 1; streak <= 3; streak++)
            {
                yield return WaitUntil(() => cue.gameObject.activeSelf && Gap() < 0.56f, 4f, $"Chevrons closing ({streak}/3).");
                yield return Tap(_keyboard.lKey);
                yield return WaitUntil(() => !cue.gameObject.activeSelf, 1.5f, $"Parry {streak} judged.");
                if (streak < 3)
                {
                    Assert.That(_director.Progress.IsDone(Lesson.Parry), Is.False, $"Still need 3 in a row (completed {streak}).");
                }
            }

            Assert.That(_director.Progress.IsDone(Lesson.Parry), Is.True, "3 consecutive parries pass Parry!");
            Assert.That(_director.IsSeamClosed(Lesson.Parry), Is.False);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max));
        }

        [UnityTest]
        public IEnumerator Parry_TwoMisses_ShowsHint_WithoutOpeningSeam()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 71f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()) >= 2, 12f, "Two missed contacts.");
            Assert.That(_director.Progress.HintVisible(Lesson.Parry), Is.True);
            Assert.That(_director.Progress.IsSeamOpen(Lesson.Parry), Is.False, "PT-15: Seam stays shut until 3 parries succeed.");
            Assert.That(Hint, Does.Contain("parry 3 strikes in a row"));
        }

        [UnityTest]
        public IEnumerator Death_SlowlyFadesOutOverFiveSeconds_ThenPetalsLead_AndForkSaves()
        {
            yield return Load();
            yield return WalkInto(82f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Death, 20f, "The death memory starts.");
            yield return WaitUntil(() => _director.DeathVisionShowing, 1f, "The pear tree over the street.");
            yield return WaitUntil(() => _director.Progress.IsDone(Lesson.Death), 3f, "Cut reached.");
            // PT-15: Instead of disappearing after 0.5s, keep the memory scene visible and slowly fade over 5.0 seconds!
            Assert.That(_director.DeathVisionShowing, Is.True, "Death memory stays visible for its 5s slow fade.");
            Assert.That(_director.DeathFadeRemaining, Is.GreaterThan(4.0f));
            yield return new WaitForSeconds(2.0f);
            Assert.That(_director.DeathVisionShowing, Is.True, "Still slowly fading at 2 seconds.");
            Assert.That(_director.Replay.Fade, Is.GreaterThan(0.15f).And.LessThan(0.85f));
            yield return WaitUntil(() => !_director.DeathVisionShowing, 4.5f, "Fully faded out after 5 seconds.");
            Assert.That(GameObject.Find("Petal Stream").GetComponent<ParticleSystem>().isPlaying, Is.True);

            Teleport(_player, new Vector3(3f, 0f, 94f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 97f, 3f, "To the fork.");
            Release(_keyboard.wKey);
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(4), "The fork saves.");
        }

        [UnityTest]
        public IEnumerator TwoPlayers_BothMustPassCombo_BeforeSeamOpens()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitForPractice(Lesson.Combo);
            Teleport(_player, new Vector3(-2f, 0f, 35f));
            yield return null;

            // Held anew every frame: under load a single event can get lost.
            for (float end = Time.realtimeSinceStartup + 3f; _manager.Players.Count < 2 && Time.realtimeSinceStartup < end;)
            {
                Press(_gamepad.startButton);
                yield return null;
            }

            Release(_gamepad.startButton);
            yield return new WaitForSeconds(0.2f);
            Assert.That(_manager.Players.Count, Is.EqualTo(2));

            // Player 1 lands full 3-hit light chain -> seam stays closed waiting for Player 2!
            yield return Chain(_keyboard.jKey, () => _director.Progress.HasPassed(Lesson.Combo, _player.GetInstanceID()));
            Assert.That(_director.Progress.HasPassed(Lesson.Combo, _player.GetInstanceID()), Is.True, "P1 passed Combo.");
            Assert.That(_director.IsSeamClosed(Lesson.Combo), Is.True, "PT-15: Seam waits for Player 2 to also pass.");

            // Player 2 (on gamepad X / buttonWest) lands full 3-hit light chain -> seam opens!
            yield return Chain(_gamepad.buttonWest, () => _director.Progress.IsDone(Lesson.Combo));
            Assert.That(_director.Progress.IsDone(Lesson.Combo), Is.True, "P2 passed Combo and opened seam.");
            Assert.That(_director.IsSeamClosed(Lesson.Combo), Is.False);
        }

        [UnityTest]
        public IEnumerator LateJoin_InACourt_LandsSafely_AndTheDrillIsTheirsToo()
        {
            yield return Load();
            yield return WalkInto(50f);
            Teleport(_player, new Vector3(-7f, 0f, 52f));
            yield return null;

            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return new WaitForSeconds(0.3f);

            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            PlayerController partner = _manager.Players[1];
            Vector3 at = partner.transform.position;
            Assert.That(at.y, Is.EqualTo(0f).Within(0.2f), "On the floor.");
            Assert.That(at.x, Is.InRange(-8f, 8f));
            Assert.That(at.z, Is.InRange(50f, 64f), "In the court, not through a wall.");
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Restart_StartsTheTutorialAfresh()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Combo, 5f, "Combo memory starts.");

            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _director = Object.FindAnyObjectByType<TutorialDirector>();
            Assert.That(_director.Progress.Demo, Is.Null);
            Assert.That(_director.Progress.PhaseOf(Lesson.Combo), Is.EqualTo(LessonPhase.Waiting));
            Assert.That(_director.IsSeamClosed(Lesson.Combo), Is.True);
            Assert.That(Object.FindObjectsByType<TutorialDirector>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheMemory()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Combo, 5f, "Combo memory starts.");
            yield return Tap(_keyboard.escapeKey);
            float time = _director.Progress.DemoTime;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(_director.Progress.DemoTime, Is.EqualTo(time));
            GamePause.Resume();
        }
    }
}
