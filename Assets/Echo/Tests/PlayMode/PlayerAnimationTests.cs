using System.Collections;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>What the figures of the players do while they fight, are thrown down and call their echo.</summary>
    public class PlayerAnimationTests : HandsOnTests
    {
        static Animator Figure(PlayerController player) => player.GetComponentInChildren<Animator>();
        static bool Plays(PlayerController player, string state) => Figure(player).GetCurrentAnimatorStateInfo(0).IsName(state);

        IEnumerator LoadForTwo()
        {
            yield return Load(SceneNames.Arena);
            yield return For(0.3f);
            yield return Join();
            yield return For(0.4f);
        }

        [UnityTest]
        public IEnumerator ABlowThatLands_HoldsOnlyWhoStruckIt()
        {
            yield return LoadForTwo();
            var dummy = Object.FindAnyObjectByType<TrainingDummy>();
            One.PlaceAt(dummy.transform.position + Vector3.back * 1.4f);
            Two.PlaceAt(dummy.transform.position + Vector3.right * 6f);
            Keys.Stick = Vector2.up;
            yield return For(0.08f);
            Keys.Stick = Vector2.zero;
            bool held = false, otherHeld = false;
            Keys.Held = Act.Light;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                yield return Frame();
                Keys.Held = Act.None;
                held |= Figure(One).speed == 0f;
                otherHeld |= Figure(Two).speed == 0f;
            }

            Assert.That(dummy.HitCount, Is.GreaterThan(0), "The blow has to land for this.");
            Assert.That(held, Is.True, "Their figure stops with the sword in it.");
            Assert.That(otherHeld, Is.False, "The other one goes on.");
            Assert.That(Figure(One).speed, Is.EqualTo(1f), "And it goes on again.");
        }

        [UnityTest]
        public IEnumerator ThrownDown_TheyFall_GetUp_AndStandAgain()
        {
            yield return LoadForTwo();
            One.ReceiveHit(new IncomingHit(1f, Vector3.back, 12f, throws: true));
            yield return Until(() => Plays(One, "Thrown"), 0.2f, "They are flung on their back");
            yield return Until(() => Plays(One, "Get_Up"), 0.8f, "They get up");
            Assert.That(One.IsStunned, Is.True, "Which is over by the time they are in control again.");
            yield return Until(() => !One.IsStunned && Plays(One, "Locomotion"), 0.6f, "They stand");
        }

        [UnityTest]
        public IEnumerator CallingTheEcho_IsAGestureOfTheArms_AndDoesntStopTheLegs()
        {
            yield return LoadForTwo();
            GiveEcho(One);
            Keys.Stick = Vector2.right;
            yield return For(0.3f);
            Keys.Held = Act.Echo;
            float most = 0f, slowest = float.MaxValue;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                yield return Frame();
                Keys.Held = Act.None;
                most = Mathf.Max(most, Figure(One).GetLayerWeight(PlayerAnimator.ArmsLayer));
                slowest = Mathf.Min(slowest, new Vector2(One.Velocity.x, One.Velocity.z).magnitude);
            }

            Assert.That(most, Is.GreaterThan(0.7f), "The arms call.");
            Assert.That(slowest, Is.GreaterThan(3f), "They keep running.");
        }
    }
};