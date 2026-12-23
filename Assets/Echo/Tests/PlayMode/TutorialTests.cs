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
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(1), "Only real players are framed.");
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

            // Up the street through the gap beside the rubble (a jump works too).
            Teleport(_player, new Vector3(1.5f, 0f, _player.transform.position.z));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 32.5f, 8f, "Up the street; the rubble has a way round.");
            Release(_keyboard.wKey);
            Assert.That(_director.Progress.IsDone(Lesson.Pursuit), Is.True);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max), "The memory never hurts.");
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
        public IEnumerator Dodge_StandingStill_MissesTwice_ThenHintAndTheWayOpens()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 53f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID()) >= 2, 12f, "Two harmless misses.");
            Assert.That(_director.Progress.IsSeamOpen(Lesson.Dodge), Is.True, "Never forced.");
            Assert.That(_director.Progress.IsDone(Lesson.Dodge), Is.False);
            Assert.That(Hint, Does.Contain("Step or roll (Shift)").And.Contain("walk on"));
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max), "No damage.");
        }

        [UnityTest]
        public IEnumerator Combo_MashingForAWhile_GetsAHint_AndTheWayOpens()
        {
            yield return Load();
            yield return WalkInto(32f);
            yield return WaitForPractice(Lesson.Combo);
            float until = Time.time + 12f;
            while (Time.time < until && !_director.Progress.IsSeamOpen(Lesson.Combo))
            {
                yield return Tap(_keyboard.jKey);
                yield return new WaitForSeconds(0.1f);
            }

            Assert.That(_director.Progress.IsSeamOpen(Lesson.Combo), Is.True, "Never trapped.");
            Assert.That(_director.Progress.IsDone(Lesson.Combo), Is.False, "But mashing doesn't pass.");
            Assert.That(Hint, Does.Contain("each as the last one ends — or walk on"));
        }

        [UnityTest]
        public IEnumerator Drills_ReachAPlayerWaitingAtTheShutBarrier()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 61f));
            yield return WaitUntil(() => _director.Progress.IsSeamOpen(Lesson.Dodge), 14f, "Two misses at the barrier open the way.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max), "No damage.");

            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 79f));
            yield return WaitUntil(() => _director.Progress.IsSeamOpen(Lesson.Parry), 24f, "And at the parry's.");
        }

        [UnityTest]
        public IEnumerator Dodge_RollingOutAfterTheTell_Passes()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 53f));
            Transform trace = Cue("Dodge Trace 1");
            yield return WaitUntil(() => trace.gameObject.activeSelf && trace.localScale.x > 1f, 6f, "The line locks (the tell).");
            Assert.That(Hint, Is.EqualTo("Shift — roll out of the line"), "The key is named from the first try.");

            Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.1f);
            yield return Tap(_keyboard.leftShiftKey);
            yield return new WaitForSeconds(0.5f);
            Release(_keyboard.dKey);
            yield return Watch(1.5f, () => _director.Progress.IsDone(Lesson.Dodge),
                () => $"pos {_player.transform.position} rolling {_player.IsRolling} trace {trace.gameObject.activeSelf} {trace.localScale} misses {_director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID())}");
            Assert.That(_director.Progress.IsDone(Lesson.Dodge), Is.True, "Rolled clear.");
            Assert.That(_director.IsSeamClosed(Lesson.Dodge), Is.False);
        }

        [UnityTest]
        public IEnumerator Parry_RehearsalFirst_TimedParryPasses()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 71f));
            Transform cue = Cue("Parry Chevrons 1");
            float Gap() => cue.GetChild(1).localPosition.x;

            // First contact: a rehearsal, nothing asked.
            yield return WaitUntil(() => cue.gameObject.activeSelf, 3f, "The chevrons appear.");
            Assert.That(Hint, Is.EqualTo("L — parry on the flash"), "The key is named from the first try.");
            yield return WaitUntil(() => !cue.gameObject.activeSelf, 3f, "The rehearsal contact.");
            Assert.That(_director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()), Is.EqualTo(0));

            // Second: parry as they close.
            yield return WaitUntil(() => cue.gameObject.activeSelf && Gap() < 0.54f, 4f, "The chevrons nearly closed.");
            yield return Tap(_keyboard.lKey);
            yield return WaitUntil(() => _director.Progress.IsDone(Lesson.Parry), 1f, "Deflected.");
            Assert.That(_director.IsSeamClosed(Lesson.Parry), Is.False);
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max));
        }

        [UnityTest]
        public IEnumerator Parry_TwoMisses_HintAndContinue_NeverForced()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 71f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()) >= 2, 12f, "Two missed contacts.");
            Assert.That(_director.Progress.IsSeamOpen(Lesson.Parry), Is.True);
            Assert.That(Hint, Does.Contain("Parry (L)").And.Contain("walk on"));
            yield return WaitUntil(() => !_director.IsSeamClosed(Lesson.Parry), 1f, "The seam lets them on.");
        }

        [UnityTest]
        public IEnumerator Death_IsInterrupted_ThenPetalsLead_AndTheForkCheckpointSaves()
        {
            yield return Load();
            yield return WalkInto(82f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Death, 20f, "The death memory starts.");
            yield return WaitUntil(() => _director.DeathVisionShowing, 1f, "The pear tree over the street.");
            yield return WaitUntil(() => _director.Progress.IsDone(Lesson.Death), 3f, "Cut short.");
            Assert.That(_director.DeathVisionShowing, Is.False, "The picture breaks at the cut.");
            Assert.That(_director.Progress.DemoTime, Is.LessThanOrEqualTo(32f / 30f + 0.001f));
            Assert.That(GameObject.Find("Petal Stream").GetComponent<ParticleSystem>().isPlaying, Is.True);

            Teleport(_player, new Vector3(3f, 0f, 94f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 97f, 3f, "To the fork.");
            Release(_keyboard.wKey);
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(4), "The fork saves.");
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
