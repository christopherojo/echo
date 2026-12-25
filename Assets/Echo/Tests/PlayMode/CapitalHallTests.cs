using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The hall on the crown's isle, from the steps up to the choice: one fight, then the other, and no way round either.</summary>
    public class CapitalHallTests : InTheCapital
    {
        static readonly Vector3 Steps = new Vector3(0f, 1f, 178f);

        CapitalHall _hall;

        DoubleBrain Double => _hall.Double.Brain;
        KeeperBrain Keeper => _hall.Keeper.Brain;

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            base.TearDown();
        }

        IEnumerator OnTheSteps()
        {
            Time.captureFramerate = 60;
            yield return Arrive();
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
            }

            yield return Until(() => _isle.IsDown, 9f, "The isle is down");
            _hall = The<CapitalHall>();
            Put(One, Steps + Vector3.left);
            Put(Two, Steps + Vector3.right);
            yield return For(0.6f);
            Assert.That(_hall.Double.Stage, Is.EqualTo(DoubleStage.Waiting), "Nothing happens on the steps");
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.False);
        }

        IEnumerator WalkIn()
        {
            Keys.Stick = Pad.Stick = Vector2.up;
            yield return Until(() => _hall.IsFighting, 4f, "It begins when they walk in");
            Keys.Stick = Pad.Stick = Vector2.zero;
        }

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(one => !one.IsDead))
            {
                player.Life.Health.Restore();
            }
        }

        IEnumerator Unhurt(System.Func<bool> done, float maxSeconds, string what) => Until(() =>
        {
            Heal();
            return done();
        }, maxSeconds, what);

        /// <summary>The double stands open: down to this share of its health.</summary>
        IEnumerator Wear(float share)
        {
            yield return Unhurt(() => Double.IsOpen, 25f, "It is open");
            for (int i = 0; i < 400 && Double.Health > Double.MaxHealth * share; i++)
            {
                Double.Strike(0, (GuardMove)(i % MoveLedger.Attacks), 0, 6f, Double.Body.At - Double.Body.Forward, false, 0f, Time.time, echo: true);
            }
        }

        IEnumerator BeatTheDouble()
        {
            yield return Unhurt(() => _hall.Double.Stage == DoubleStage.Fighting, 10f, "It fights");
            foreach (float share in new[] { 0.6f, 0.3f, 0f })
            {
                yield return Wear(share);
                yield return For(0.5f);
            }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator FirstTheDouble_ThenTheKeeper_ThenTheWayUp()
        {
            yield return OnTheSteps();
            yield return WalkIn();
            yield return For(0.8f);
            Assert.That(_hall.IsShut, Is.True, "Nobody walks out of it");
            yield return BeatTheDouble();
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.False, "Not both at once");
            yield return Unhurt(() => _hall.Keeper.gameObject.activeSelf, 20f, "The Keeper is there");
            yield return Unhurt(() => Keeper.Stage == KeeperStage.Fight, 25f, "He fights");
            Assert.That(_hall.IsShut, Is.True);

            _hall.Keeper.SkipTo(KeeperPart.Crown, 1);
            Keeper.Wanted = KeeperAct.Flail;
            yield return Unhurt(() => Keeper.Act == KeeperAct.Flail && Keeper.Time >= 0.3f, 40f, "He strikes");
            Keeper.Parried(KeeperBlow.Flail, 0);
            yield return For(0.4f);
            Keeper.Strike(0, -Keeper.Forward, false, 900f, out _);
            yield return Unhurt(() => Keeper.Act == KeeperAct.KneelHold && Keeper.Time > 0.2f, 12f, "He kneels");
            Vector3 Beside(float right) => _hall.Keeper.Middle + new Vector3(Keeper.Position.x + Keeper.Right.x * right, 0f, Keeper.Position.y + Keeper.Right.y * right);
            Put(One, Beside(1.5f));
            Put(Two, Beside(-1.5f));
            Assert.That(_hall.IsOpen, Is.False);
            yield return Until(() => _hall.IsOpen, 14f, "He lets go, and the way up is free");
            Assert.That(The<CapitalChoice>().Choice, Is.Null, "Nobody can choose before the crown is there");
            Transform crown = GameObject.Find("Capital").transform.Find("Isle/Crown");
            Assert.That(crown.gameObject.activeSelf, Is.False, "One crown, not two");
            Vector3 stand = new Vector3(0f, 2.2f, 226.5f);
            yield return Until(() => crown.gameObject.activeSelf && Vector3.ProjectOnPlane(crown.position - stand, Vector3.up).magnitude < 0.1f, 6f, "The crown comes to its stand");
            yield return Until(() => The<CapitalChoice>().Choice != null, 2f, "Now they can choose");
            Assert.That(_hall.Keeper.Keeper.Crown.IsGiven, Is.True);
            Assert.That(_hall.IsShut, Is.False);

            Put(One, new Vector3(-1f, 1f, 213f));
            Put(Two, new Vector3(1f, 1f, 213f));
            yield return For(0.3f);
            Keys.Stick = Pad.Stick = Vector2.up;
            yield return Until(() => One.transform.position.z > 223f && Two.transform.position.z > 223f, 6f, "Up the steps");
            Assert.That(One.transform.position.y, Is.EqualTo(2.2f).Within(0.3f));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BothDown_TheyComeBackOnTheSteps_AndADoubleThatIsBeatenStaysBeaten()
        {
            yield return OnTheSteps();
            yield return WalkIn();
            yield return Unhurt(() => _hall.Double.Stage == DoubleStage.Fighting, 10f, "It fights");
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return Until(() => !One.IsDead && !Two.IsDead, 12f, "They are back");
            yield return For(1.5f);
            Assert.That(One.transform.position.z, Is.LessThan(180.5f), "On the steps, not in the fight");
            Assert.That(_hall.IsShut, Is.False);
            Assert.That(_hall.IsFighting, Is.False);

            yield return WalkIn();
            yield return BeatTheDouble();
            Put(One, new Vector3(-1f, 1f, 190f)); // well inside: he waits for somebody on his floor
            yield return Unhurt(() => _hall.Keeper.gameObject.activeSelf && Keeper.Stage == KeeperStage.Fight, 45f, "The Keeper fights");
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return Until(() => !One.IsDead && !Two.IsDead, 12f, "They are back again");
            yield return For(1.5f);
            Assert.That(One.transform.position.z, Is.LessThan(180.5f));
            Assert.That(Keeper.Stage, Is.EqualTo(KeeperStage.Away));
            yield return WalkIn();
            Assert.That(_hall.Double.Stage, Is.EqualTo(DoubleStage.Over));
            yield return Unhurt(() => Keeper.Stage == KeeperStage.Fight, 2f, "At once");
        }
    }
}
