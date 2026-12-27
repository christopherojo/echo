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
    /// <summary>From the first arch to the fork: the memories, the practice gardens, seams, joins and checkpoints.</summary>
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
            LessonsInTheWay.Clear();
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
        IEnumerator WalkInto(float z, float x = 0f, float before = 1.5f)
        {
            Teleport(_player, new Vector3(x, 0f, z - before));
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

        /// <summary>What the sign over the player asks for, or nothing.</summary>
        SignAct? Sign => _director.SignOf(_player).Shown;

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
            foreach (string take in new[] { "Pursuit", "Combo", "DodgeRoll", "Parry", "LostBattle" })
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
            Assert.That(GameObject.Find("Duel Street"), Is.Null, "The three walled gardens stand in its place.");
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
            Assert.That(_player.Life.Health.Current, Is.EqualTo(_player.Life.Health.Max * 0.5f).Within(0.01f), "The pursuit memory never hurts.");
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
            Assert.That(Object.FindObjectsByType<MistLeaving>(FindObjectsSortMode.None).Length, Is.EqualTo(1), "Its mist drifts away by itself.");
            Assert.That(_manager.CheckpointOrder, Is.LessThan(1), "The next checkpoint lies in the garden behind.");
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
            Assert.That(Sign, Is.EqualTo(SignAct.Roll));
            Assert.That(_player.Life.Health.Current, Is.LessThan(startHp), "PT-15: Fast lunge shadow deals real non-lethal damage.");
            Assert.That(_player.Life.Health.Current, Is.GreaterThanOrEqualTo(1f), "Damage is always non-lethal.");

            // Behind the court stands the basin of life.
            float hurt = _player.Life.Health.Current;
            Teleport(_player, Object.FindAnyObjectByType<LifeBasin>().transform.position + Vector3.left * 1.4f);
            yield return WaitUntil(() => _player.Life.Health.Current > hurt + 20f, 4f, "Its motes heal.");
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
            Assert.That(Sign, Is.EqualTo(SignAct.TripleLight));
        }

        [UnityTest]
        public IEnumerator Drills_ReachAPlayerWaitingAtTheShutBarrier()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(9f, 0f, 61f));
            float before = _player.Life.Health.Current;
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID()) >= 1, 10f, "Dodge drill reaches the barrier.");
            Assert.That(_player.Life.Health.Current, Is.LessThan(before), "Lunge hurts at the barrier.");

            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(-9f, 0f, 79f));
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()) >= 1, 14f, "Parry drill reaches the barrier.");
        }

        [UnityTest]
        public IEnumerator Dodge_ThreeMissesInARow_ShowIt_Again()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(0f, 0f, 56f));
            int shown = _director.Progress.DemoCount(Lesson.Dodge);
            yield return WaitUntil(() => _director.Progress.MissesOf(Lesson.Dodge, _player.GetInstanceID()) >= 3, 30f, "Standing there, they are hit three times.");
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Dodge, 1f, "The memory shows it once more (N274).");
            Assert.That(_director.Progress.DemoCount(Lesson.Dodge), Is.EqualTo(shown + 1));
            yield return WaitUntil(() => _director.DodgeOf(_player) != null, 15f, "And then it is their turn again.");
        }

        [UnityTest]
        public IEnumerator Dodge_ThreeConsecutiveRollsAfterTheTell_Passes()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            bool Lunging() => _director.DodgeOf(_player)?.Phase == DrillPhase.Locked;

            for (int streak = 1; streak <= 3; streak++)
            {
                Teleport(_player, new Vector3(4f, 0f, 51.4f)); // the lane comes from the north there: a roll east leaves it
                yield return WaitUntil(Lunging, 6f, $"Tell {streak} locks.");
                if (streak == 1)
                {
                    Assert.That(Sign, Is.EqualTo(SignAct.Roll));
                }

                Press(_keyboard.dKey);
                yield return null;
                yield return Tap(_keyboard.leftShiftKey);
                yield return new WaitForSeconds(0.45f);
                Release(_keyboard.dKey);
                yield return WaitUntil(() => !Lunging(), 2f, $"Lunge {streak} finished.");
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
            bool Swinging() => _director.ParryOf(_player)?.Phase == DrillPhase.Aiming;

            // First contact: a rehearsal, nothing asked.
            yield return WaitUntil(Swinging, 3f, "The attacker draws back.");
            Assert.That(Sign, Is.EqualTo(SignAct.Parry));
            yield return WaitUntil(() => !Swinging(), 3f, "The rehearsal contact.");
            Assert.That(_director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID()), Is.EqualTo(0));

            // Three in a row, within a few more swings: a single press can get lost under load, and then the row starts again.
            int row = 0;
            for (int swing = 1; swing <= 9 && !_director.Progress.IsDone(Lesson.Parry); swing++)
            {
                Assert.That(row, Is.LessThan(3), "Three in a row are enough.");
                yield return WaitUntil(() => Swinging() && _director.ParryOf(_player).TimeToContact < 0.1f, 8f, $"The blade is about to land (swing {swing}).");
                // Each blow comes from another side: only whoever looks at it parries.
                _player.transform.rotation = Quaternion.LookRotation(_director.ParryFrom(_player));
                yield return Tap(_keyboard.lKey);
                yield return WaitUntil(() => !Swinging(), 1.5f, $"Swing {swing} judged.");
                row = _director.Progress.IsDone(Lesson.Parry) ? row + 1 : _director.ParryOf(_player).Streak;
            }

            Assert.That(row, Is.EqualTo(3), "Not before three in a row.");
            Assert.That(_director.Progress.IsDone(Lesson.Parry), Is.True, "3 consecutive parries pass Parry!");
            Assert.That(_director.IsSeamClosed(Lesson.Parry), Is.False);
            yield return new WaitForSeconds(2.5f);
            Assert.That(Object.FindObjectsByType<PracticeAttacker>(FindObjectsSortMode.None).Any(a => a.Visible), Is.False, "Once it is passed, nobody attacks any more.");
            Assert.That(_director.ParryOf(_player), Is.Null);
        }

        [UnityTest]
        public IEnumerator Parry_WithTheBackToTheBlow_Hurts()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitForPractice(Lesson.Parry);
            Teleport(_player, new Vector3(0f, 0f, 71f));
            float full = _player.Life.Health.Current;
            int Misses() => _director.Progress.MissesOf(Lesson.Parry, _player.GetInstanceID());
            float end = Time.realtimeSinceStartup + 12f;
            while (Misses() == 0 && Time.realtimeSinceStartup < end)
            {
                ParryDrill drill = _director.ParryOf(_player);
                _player.transform.rotation = Quaternion.LookRotation(-_director.ParryFrom(_player));
                if (drill != null && !drill.IsRehearsal && drill.Phase == DrillPhase.Aiming && drill.TimeToContact < 0.1f)
                {
                    yield return Tap(_keyboard.lKey);
                }

                yield return null;
            }

            Assert.That(Misses(), Is.EqualTo(1));
            Assert.That(_player.Life.Health.Current, Is.LessThan(full).And.GreaterThanOrEqualTo(1f), "It hurts, as in the dodge lesson.");
            Assert.That(_player.ParriesLanded, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Dodge_WalkingOutAndBack_BringsTheAttackerBack_AndNobodyActing_IsLitUp()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitForPractice(Lesson.Dodge);
            Teleport(_player, new Vector3(-7f, 0f, 47.5f)); // before the line that started it, by the gate
            yield return WaitUntil(() => _director.DodgeOf(_player) != null, 2f, "The whole garden counts.");
            int shown = _director.Progress.DemoCount(Lesson.Dodge);
            yield return WaitUntil(() => _director.IsCalled(_player), _director.Config.CallAfter + 4f, "The lesson waits for them: they stand in their own light.");
            Assert.That(_director.Progress.DemoCount(Lesson.Dodge), Is.LessThanOrEqualTo(shown + 1), "The memory only shows it again after three misses in a row (N274).");
            yield return WaitUntil(() => _director.DodgeOf(_player) != null, 15f, "It didn't take the attacker away for good.");
            Teleport(_player, new Vector3(0f, 0f, 41f));
            yield return WaitUntil(() => _director.DodgeOf(_player) == null, 2f, "Away.");
            Teleport(_player, new Vector3(6f, 0f, 58f));
            yield return WaitUntil(() => _director.DodgeOf(_player) != null, 3f, "And back.");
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
            Assert.That(Sign, Is.EqualTo(SignAct.Parry));
        }

        [UnityTest]
        public IEnumerator Death_SlowlyFadesOutOverFiveSeconds_WithItsPetals_AndForkSaves()
        {
            yield return Load();
            yield return WalkInto(82f, -9f, 0.6f); // through the gate
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Death, 20f, "The death memory starts.");
            yield return WaitUntil(() => _director.DeathVisionShowing, 1f, "The pear tree over the street.");
            // N013: both blades are where the first spark flies, and the flash is where the guard is run through.
            MemoryReplay battle = _director.Replay;
            TutorialConfig config = _director.Config;
            yield return WaitUntil(() => _director.Progress.DemoFrame >= config.DeathContacts[0].Frame, 4f, "The first clash.");
            foreach (Transform figure in new[] { battle.Guard, battle.Assassin })
            {
                Vector3 hand = figure.GetComponentsInChildren<Transform>().First(t => t.name == "hand_r").position;
                Assert.That(Vector3.Distance(hand, battle.PlaceOf(config.DeathContacts[0])), Is.LessThan(1.1f), $"{figure.name}: a blade's length from the spark.");
            }

            // The camera leans toward it, and the one who watches stays in the picture.
            Vector3 watcher = Camera.main.WorldToViewportPoint(_player.transform.position);
            Assert.That(watcher.x, Is.InRange(0.1f, 0.9f));
            Assert.That(watcher.y, Is.InRange(0.1f, 0.9f));

            yield return WaitUntil(() => _director.Progress.DemoFrame >= config.DeathBlow.Frame, 10f, "The charge.");
            Vector3 chest = battle.Guard.GetComponentsInChildren<Transform>().First(t => t.name == "spine_03").position;
            Assert.That(Vector3.Distance(chest, battle.PlaceOf(config.DeathBlow)), Is.LessThan(0.35f), "The flash is on the guard's chest.");
            // Seen close and from low: both are large in the picture, and nobody can walk where they don't see themselves.
            Camera eye = Camera.main;
            Assert.That(eye.transform.position.y, Is.LessThan(1.6f), "From low.");
            foreach (Transform figure in new[] { battle.Guard, battle.Assassin })
            {
                Bounds body = figure.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
                Vector3 foot = eye.WorldToViewportPoint(new Vector3(body.center.x, body.min.y, body.center.z)), head = eye.WorldToViewportPoint(new Vector3(body.center.x, body.max.y, body.center.z));
                Assert.That(head.y - foot.y, Is.GreaterThan(0.38f), $"{figure.name}: large.");
                Assert.That((head.x + foot.x) * 0.5f, Is.InRange(0.12f, 0.88f), $"{figure.name}: in the picture.");
            }

            Assert.That(_player.InputSource.Scripted, Is.EqualTo((Vector2?)Vector2.zero), "Stands still meanwhile.");
            Assert.That(_director.IsSeamClosed(Lesson.Parry), Is.False);
            yield return WaitUntil(() => _director.Progress.IsDone(Lesson.Death), 9f, "The battle is lost.");
            // PT-15: Instead of disappearing after 0.5s, keep the memory scene visible and slowly fade over 5.0 seconds!
            Assert.That(_director.DeathVisionShowing, Is.True, "Death memory stays visible for its 5s slow fade.");
            Assert.That(_director.DeathFadeRemaining, Is.GreaterThan(4.0f));
            yield return WaitUntil(() => _player.InputSource.Scripted == null, 1f, "Theirs again.");
            Assert.That(eye.transform.position.y, Is.GreaterThan(3f), "The view from above again.");
            yield return new WaitForSeconds(2.0f);
            Assert.That(_director.DeathVisionShowing, Is.True, "Still slowly fading at 2 seconds.");
            Assert.That(_director.Replay.Fade, Is.GreaterThan(0.15f).And.LessThan(0.85f));
            yield return WaitUntil(() => !_director.DeathVisionShowing, 4.5f, "Fully faded out after 5 seconds.");
            var petals = GameObject.Find("Petal Stream").GetComponent<ParticleSystem>();
            Assert.That(petals.isEmitting, Is.False, "N013: nothing of it lingers.");
            Assert.That(petals.particleCount, Is.Zero);

            Teleport(_player, new Vector3(3f, 0f, 94f));
            yield return null;
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.transform.position.z > 97f, 3f, "To the fork.");
            Release(_keyboard.wKey);
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(2), "The fork saves.");
        }

        [UnityTest]
        public IEnumerator Death_SeenClose_EndsForWhoeverWalksOn()
        {
            yield return Load();
            yield return WalkInto(82f, -9f, 0.6f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Death, 20f, "The death memory starts.");
            yield return WaitUntil(() => _player.InputSource.Scripted != null, 10f, "Seen close.");
            Press(_keyboard.wKey);
            yield return WaitUntil(() => _player.InputSource.Scripted == null, 3f, "They push on, and have their view back.");
            Release(_keyboard.wKey);
            Assert.That(_director.Progress.DemoFrame, Is.LessThan(_director.Config.DeathCloseUntil), "Before its end.");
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
            Assert.That(at.x, Is.InRange(-11f, 13f));
            Assert.That(at.z, Is.InRange(46f, 61f), "In the garden, not through a wall.");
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
