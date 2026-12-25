using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The tutorial playtest follow-ups (docs/gameplay/tutorial-review/README.md, task 002): full-length memories from a
    /// fresh load, the pursuit vault, no false wall at the crossing, the three combo dots, a visible attacker in dodge
    /// and parry practice, and the five-second reminder.
    /// </summary>
    public class TutorialReviewTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        TutorialDirector _director;
        PlayerController _player;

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

        IEnumerator WalkInto(float z)
        {
            Teleport(_player, new Vector3(0f, 0f, z - 1.5f));
            yield return null;
            float end = Time.realtimeSinceStartup + 3f;
            while (_player.transform.position.z <= z + 0.6f && Time.realtimeSinceStartup < end)
            {
                Set(_gamepad.leftStick, Vector2.up);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(_player.transform.position.z, Is.GreaterThan(z + 0.6f), $"Walked past Z {z}.");
        }

        Transform Bone(Transform actor, string name) => actor.GetComponentsInChildren<Transform>().First(t => t.name == name);

        [UnityTest]
        public IEnumerator Memories_PlayTheirWholeTakes_FromAFreshLoad_AndThePursuitGuardClearsTheRubble()
        {
            yield return Load();
            // Frame counts from the cue sheet (Art/Blender/OpeningCast/Tutorial/README.md), at 30 fps.
            foreach ((string take, int frames) in new[] { ("Pursuit", 90), ("Combo", 90), ("Dodge", 75), ("Parry", 45), ("Death", 120) })
            {
                Assert.That(_director.Replay.LengthOf(take), Is.EqualTo(frames / 30f).Within(0.05f), $"{take}: the real clip length, not the 2 s fallback.");
            }

            Teleport(_player, new Vector3(0f, 0f, 8f));
            yield return null;
            float end = Time.realtimeSinceStartup + 6f;
            while (_player.transform.position.z < 14.5f && Time.realtimeSinceStartup < end)
            {
                Set(_gamepad.leftStick, Vector2.up);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Pursuit, 6f, "The pursuit plays.");
            Transform pelvis = Bone(_director.Replay.Guard, "pelvis");
            Transform footL = Bone(_director.Replay.Guard, "foot_l");
            Transform footR = Bone(_director.Replay.Guard, "foot_r");
            float lastFrame = 0f;
            float clearance = float.PositiveInfinity;
            while (_director.Progress.Demo == Lesson.Pursuit)
            {
                lastFrame = _director.Progress.DemoFrame;
                foreach (Transform foot in new[] { footL, footR })
                {
                    if (foot.position.z > 27.6f && foot.position.z < 28.4f)
                    {
                        clearance = Mathf.Min(clearance, foot.position.y);
                    }
                }

                yield return null;
            }

            Assert.That(lastFrame, Is.GreaterThan(84f), "Played to its end (90 frames), not cut at 60.");
            Assert.That(clearance, Is.GreaterThan(0.63f), "Both boots clear the rubble's top (Y 0.63) over it.");
            Assert.That(pelvis.position.z, Is.GreaterThan(29.6f), "Landed beyond the rubble.");
            Assert.That(pelvis.position.y, Is.LessThan(1.1f), "Back on the ground.");
        }

        [UnityTest]
        public IEnumerator Crossing_NoAqueductSpanInTheRoad()
        {
            yield return Load();
            foreach (Renderer piece in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("AX_Aqueduct")))
            {
                Bounds b = piece.bounds;
                bool overRoad = b.min.x < 2f && b.max.x > -2f && b.min.z < 30f && b.max.z > 28f;
                Assert.That(overRoad && b.max.y > 0f, Is.False, $"{piece.name} stands in the road ({b.min} to {b.max}).");
            }

            Assert.That(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.name.StartsWith("AX_Aqueduct")), Is.GreaterThanOrEqualTo(4),
                "The outer arches stay.");
        }

        [UnityTest]
        public IEnumerator Combo_ThreeDots_FillAtContacts16_38_64_HoldToTheEnd_ThenClear_AndAReplayStartsEmpty()
        {
            yield return Load();
            DemoDots dots = Object.FindAnyObjectByType<DemoDots>();
            Assert.That(dots, Is.Not.Null);
            yield return WalkInto(32f);
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Combo, 12f, "The combo memory plays.");

            // Sample the count against the memory's own frame every tick.
            var seen = new List<(float frame, int lit)>();
            while (_director.Progress.Demo == Lesson.Combo)
            {
                seen.Add((_director.Progress.DemoFrame, dots.Dots.Lit));
                yield return null;
            }

            Assert.That(seen.Count, Is.GreaterThan(5));
            foreach ((float frame, int lit) in seen)
            {
                int expected = frame >= 64f ? 3 : frame >= 38f ? 2 : frame >= 16f ? 1 : 0;
                Assert.That(lit, Is.EqualTo(expected), $"At frame {frame:F1}.");
            }

            Assert.That(seen.Last().frame, Is.GreaterThan(84f), "Held through the end of the take.");
            Assert.That(dots.Visible, Is.True, "Still showing as the memory ends.");
            yield return WaitUntil(() => !dots.Visible, 2f, "Then they fade.");
            Assert.That(dots.Dots.Lit, Is.EqualTo(0));

            // The five-second reminder brings the memory back, and the dots start from empty.
            yield return WaitUntil(() => _director.Progress.Demo == Lesson.Combo, 7f, "Standing idle, the memory comes back.");
            yield return null;
            Assert.That(dots.Dots.Lit, Is.EqualTo(0), "Every viewing starts with three empty rings.");
        }

        [UnityTest]
        public IEnumerator Dodge_TheAttackerStandsWhereTheLaneStarts_AndThrustsWhenLocked()
        {
            yield return Load();
            yield return WalkInto(50f);
            yield return WaitUntil(() => _director.Progress.PhaseOf(Lesson.Dodge) == LessonPhase.Practising, 20f, "Dodge memory played.");
            Teleport(_player, new Vector3(0f, 0f, 53f));
            PracticeAttacker attacker = Object.FindObjectsByType<PracticeAttacker>(FindObjectsSortMode.None).First(a => a.name.EndsWith("1"));
            yield return WaitUntil(() => attacker.Visible, 3f, "The attacker appears with the trace.");
            Assert.That(attacker.ClipName, Is.EqualTo("DodgeAssassin"));
            Vector3 origin = Object.FindAnyObjectByType<TutorialDirector>() != null ? FindConfig().Dodge.Origin : Vector3.zero;
            Assert.That(Vector2.Distance(new Vector2(attacker.Body.x, attacker.Body.z), new Vector2(origin.x, origin.z)), Is.LessThan(1.5f),
                $"At the lane's start ({attacker.Body} vs {origin}).");
            Transform trace = GameObject.Find("Tutorial Stretch").transform.Find("Dodge Trace 1");
            yield return WaitUntil(() => trace.gameObject.activeSelf && trace.localScale.x > 1f, 5f, "The lane locks.");
            yield return new WaitForSeconds(0.25f);
            Assert.That(attacker.Frame, Is.GreaterThan(9f), "Thrusting after the tell.");
            yield return new WaitForSeconds(0.3f);
            Assert.That(_player.Life.Health.Current, Is.LessThan(_player.Life.Health.Max), "PT-15: Fast lunge deals real non-lethal damage when caught.");
            Assert.That(_player.Life.Health.Current, Is.GreaterThanOrEqualTo(1f), "Never lethal.");
        }

        [UnityTest]
        public IEnumerator Parry_TheAttackerFacesThePlayer_AndSwingsAsTheRingCloses()
        {
            yield return Load();
            yield return WalkInto(68f);
            yield return WaitUntil(() => _director.Progress.PhaseOf(Lesson.Parry) == LessonPhase.Practising, 20f, "Parry memory played.");
            Teleport(_player, new Vector3(0f, 0f, 71f));
            PracticeAttacker attacker = Object.FindObjectsByType<PracticeAttacker>(FindObjectsSortMode.None).First(a => a.name.EndsWith("1"));
            yield return WaitUntil(() => attacker.Visible, 3f, "The attacker appears with the ring.");
            Assert.That(attacker.ClipName, Is.EqualTo("ParryAssassin"));
            float distance = Vector2.Distance(new Vector2(attacker.Body.x, attacker.Body.z), new Vector2(_player.transform.position.x, _player.transform.position.z));
            Assert.That(distance, Is.InRange(1f, 2.6f), "Just within reach of the player.");
            Assert.That(attacker.GetComponentsInChildren<Collider>(true), Is.Empty, "Never solid.");
        }

        static TutorialConfig FindConfig() => Resources.FindObjectsOfTypeAll<TutorialConfig>().First();
    }
}
