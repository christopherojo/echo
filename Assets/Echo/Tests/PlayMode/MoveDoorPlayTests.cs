using System.Collections;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The four places that open to a combined move (N012), played by hand: shut at first, a single blow leaves them so, the move in
    /// the picture opens them, and then one walks through.
    /// </summary>
    public sealed class MoveDoorPlayTests : HandsOnTests
    {
        MoveDoor _door;

        public override void Setup()
        {
            base.Setup();
            AbilityGuideState.ResetSession();
        }

        IEnumerator Before(string stage, GuardMove needs, float away)
        {
            yield return Load(stage);
            SendGuardsAway();
            yield return For(0.3f);
            _door = Object.FindAnyObjectByType<MoveDoor>();
            Assert.That(_door, Is.Not.Null, "Without it the scene is older than its builder.");
            Assert.That(_door.State.Needs, Is.EqualTo(needs));
            yield return Stand(One, away);
        }

        /// <summary>In front of the middle of it, looking at it.</summary>
        IEnumerator Stand(PlayerController player, float away, float aside = 0f)
        {
            Transform door = _door.transform;
            Vector3 place = door.position - door.forward * away + door.right * aside;
            Assert.That(Physics.Raycast(place + Vector3.up * 1.5f, Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground before it at {place}");
            Put(player, ground.point);
            player.transform.rotation = door.rotation;
            yield return For(0.25f);
        }

        /// <summary>How far through it somebody is (m); below zero is before it.</summary>
        float Through(PlayerController player) => Vector3.Dot(player.transform.position - _door.transform.position, _door.transform.forward);

        Vector2 Ahead => new Vector2(_door.transform.forward.x, _door.transform.forward.z).normalized;

        IEnumerator PushOn(float seconds)
        {
            Keys.Stick = Pad.Stick = Vector2.zero;
            Pad.Stick = Ahead;
            yield return For(seconds);
            Pad.Stick = Vector2.zero;
            yield return Frame();
        }

        IEnumerator ASingleBlow_LeavesItShut(Act blow, float away)
        {
            yield return Stand(One, away);
            yield return Do(Pad, blow, () => One.IsAttacking, "A single blow");
            float most = 0f;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                most = Mathf.Max(most, Mathf.Abs(_door.State.Nudge));
                yield return Frame();
            }

            Assert.That(most, Is.GreaterThan(0.1f), "It answers: it swings.");
            Assert.That(_door.IsOpen, Is.False, "And stays shut.");
            yield return PushOn(1f);
            Assert.That(Through(One), Is.LessThan(0f), "Nobody pushes through.");
        }

        /// <summary>One button, and the other out of it, as anybody would: again, if it came to nothing.</summary>
        IEnumerator TheMove_OpensIt(Act first, Act then, AttackKind kind, float away)
        {
            for (int again = 0; again < 3 && !_door.IsOpen; again++)
            {
                yield return Stand(One, away);
                Pad.Stick = first == Act.Roll ? Ahead : Vector2.zero;
                yield return Do(Pad, first, () => first == Act.Roll ? One.IsRolling : !One.IsGrounded, "The first button");
                yield return For(first == Act.Jump && then == Act.Heavy ? 0.16f : 0.05f);
                yield return Tap(Pad, then, () => One.CurrentAttack == kind, 0.6f, $"Out of it comes {kind}");
                Pad.Stick = Vector2.zero;
                for (float t = 0f; t < 1.2f && !_door.IsOpen; t += Time.deltaTime)
                {
                    yield return Frame();
                }
            }

            Assert.That(_door.IsOpen, Is.True, () => $"{kind} opens it ({State(One)})");
            yield return Until(() => _door.WayClear && !One.IsAttacking, 2f, "The way is clear");
            Assert.That(_door.Shown, Is.Null, "No picture any more.");
            yield return Stand(One, 2.4f);
            yield return PushOn(1f);
            Assert.That(Through(One), Is.GreaterThan(1.2f), () => $"Through it ({State(One)})");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WarFront_ALeapingLight_CutsTheRopeThatHoldsTheBoard()
        {
            yield return Before(SceneNames.WarFront, GuardMove.Aerial, 2f);
            yield return ASingleBlow_LeavesItShut(Act.Light, 1.6f);
            yield return ASingleBlow_LeavesItShut(Act.Heavy, 1.6f);
            yield return TheMove_OpensIt(Act.Jump, Act.Light, AttackKind.Aerial, 1.5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SaltPans_ALeapingHeavy_DrivesTheWedgeIn()
        {
            yield return Before(SceneNames.SaltPans, GuardMove.JumpingHeavy, 2f);
            yield return ASingleBlow_LeavesItShut(Act.Heavy, 1.6f);
            yield return TheMove_OpensIt(Act.Jump, Act.Heavy, AttackKind.AerialHeavy, 1.5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Greenwood_ASlashOutOfARoll_CutsTheShoots()
        {
            yield return Before(SceneNames.Greenwood, GuardMove.DashSlash, 2f);
            yield return ASingleBlow_LeavesItShut(Act.Light, 1.6f);
            yield return TheMove_OpensIt(Act.Roll, Act.Light, AttackKind.Dash, 4.5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Highmarch_ALungeOutOfARoll_DrivesTheRamThrough()
        {
            yield return Before(SceneNames.Highmarch, GuardMove.RollingLunge, 3f);
            yield return ASingleBlow_LeavesItShut(Act.Heavy, 2.5f);
            yield return TheMove_OpensIt(Act.Roll, Act.Heavy, AttackKind.DashHeavy, 5.5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThePicture_IsUpWhileSomebodyStandsBeforeIt_AndOnlyThere()
        {
            yield return Before(SceneNames.Greenwood, GuardMove.DashSlash, 2f);
            var guide = Object.FindAnyObjectByType<AbilityGuide>();
            for (float t = 0f; t < 7f && _door.Shown == null; t += Time.deltaTime)
            {
                yield return Frame();
            }

            Assert.That(_door.Shown, Is.EqualTo(PlayerAbility.DashSlash));
            Assert.That(guide.Shown, Is.Null, "One picture at a time.");
            Put(One, _door.transform.position + new Vector3(5.7f, 1f, 5f)); // the lookout
            yield return For(0.3f);
            float far = Vector3.Distance(One.transform.position, _door.transform.position);
            Assert.That(_door.Shown.HasValue, Is.EqualTo(far < 7.5f), $"{far:F1} m away.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Together_EitherOpensIt_ForBoth_AndItStaysOpenAfterAFall()
        {
            yield return Before(SceneNames.Greenwood, GuardMove.DashSlash, 5f);
            yield return Join();
            yield return Stand(Two, 4.5f, 0.6f);
            _door.ReceiveHit(new HitInfo(1f, AttackKind.Dash, -1, _door.transform.forward, 0f, attackerIndex: 1));
            yield return Until(() => _door.WayClear, 2f, "Open");
            foreach (PlayerController player in Party.Players)
            {
                player.ReceiveHit(new Echo.Combat.IncomingHit(1000f, Vector3.forward, 0f));
            }

            yield return Until(() => !One.IsDead && !Two.IsDead, 15f, "Back on their feet");
            Assert.That(_door.IsOpen, Is.True);
            Assert.That(_door.WayClear, Is.True);
        }
    }
}
