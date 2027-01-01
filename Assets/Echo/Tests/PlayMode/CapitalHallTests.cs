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

            yield return Until(() => _isle.IsDown, 12f, "The isle is down");
            _hall = The<CapitalHall>();
            Put(One, Steps + Vector3.left);
            Put(Two, Steps + Vector3.right);
            yield return For(0.6f);
            Assert.That(_hall.Double.Stage, Is.EqualTo(DoubleStage.Waiting), "Nothing happens on the steps");
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.False);
            yield return Seen();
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

        /// <summary>The double has fallen: the friend comes, they watch all of it, and the page about him is put away.</summary>
        IEnumerator SeeHimCome()
        {
            yield return Unhurt(() => _hall.Reveal.IsOn, 12f, "Somebody comes in");
            Assert.That(_hall.Reveal.Friend.gameObject.activeInHierarchy, Is.False, "Far away it is only somebody in a dark hood");
            yield return Unhurt(() => _hall.Reveal.Friend.gameObject.activeInHierarchy, RevealBeats.Turns + 1f, "Nearer, it is the friend");
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.False, "He is still the friend");
            Assert.That(_hall.Double.Story.ShowsLantern, Is.False, "There is one lamp here, and it is his");
            yield return TurnThePage();
            yield return Unhurt(() => _hall.Keeper.gameObject.activeSelf, RevealBeats.Changes - RevealBeats.Page + 1f, "He takes the crown and changes");
            Assert.That(_hall.Reveal.Friend.gameObject.activeInHierarchy, Is.False, "One of him, not two");
            Assert.That(Keeper.Act, Is.EqualTo(KeeperAct.Unveil));
            Assert.That(One.IsDead || Two.IsDead, Is.False);
            yield return Unhurt(() => Keeper.Stage == KeeperStage.Fight, KeeperMoves.Unveil + 1f, "And fights, in one go");
            Assert.That(Echo.Story.StoryInterlude.IsShown, Is.False);
        }

        IEnumerator TurnThePage()
        {
            yield return Unhurt(() => Echo.Story.StoryInterlude.IsShown, RevealBeats.Page + 2f, "The page about him");
            Assert.That(_hall.Reveal.Now, Is.LessThanOrEqualTo(RevealBeats.Page + 0.01f), "All of it waits");
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.False, "First the page, then the crown");
            Echo.Story.StoryInterlude.Abandon();
            yield return null;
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
            yield return SeeHimCome();
            yield return For(0.8f);
            Assert.That(_hall.IsShut, Is.True);

            _hall.Keeper.SkipTo(KeeperPart.Echo, 1);
            Keeper.Wanted = KeeperAct.Reap;
            yield return Unhurt(() => Keeper.Act == KeeperAct.Reap && Keeper.Time >= KeeperMoves.ReapFrom + KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) + 0.05f, 40f, "His echo strikes");
            Keeper.Parried(KeeperBlow.Reap, 0);
            yield return For(0.4f);
            Keeper.Strike(0, -Keeper.Forward, false, 9999f, out _);
            Transform crown = GameObject.Find("Capital").transform.Find("Isle/Crown");
            Vector3 stand = new Vector3(0f, 2.2f, 226.5f);
            Assert.That(crown.gameObject.activeSelf, Is.False, "The echo still wears it");
            yield return Unhurt(() => crown.gameObject.activeSelf, 6f, "It bursts, and the crown is free");
            Assert.That(_hall.Keeper.Keeper.Crown.IsGiven, Is.True, "One crown, not two");
            yield return Unhurt(() => _hall.Keeper.Keeper.Man.Clip == "Dead" && Keeper.ManLamp <= 0f, 9f, "He lies there, and his lantern is out");
            Assert.That(Vector3.ProjectOnPlane(crown.position - stand, Vector3.up).magnitude, Is.GreaterThan(5f), "It waits until they have seen him");
            Vector3 lies = _hall.Keeper.Keeper.Man.Position, way = Quaternion.Euler(0f, Keeper.ManHeading, 0f) * Vector3.forward * 0.95f;
            Vector3 head = Camera.main.WorldToViewportPoint(lies + way), feet = Camera.main.WorldToViewportPoint(lies - way);
            Assert.That(new[] { head.x, head.y, feet.x, feet.y }, Is.All.InRange(0.05f, 0.95f), "All of him");
            Assert.That(Mathf.Abs(head.x - feet.x), Is.InRange(0.2f, 0.5f), "He lies across the picture, and large");
            yield return Until(() => _hall.IsOpen, 4f, "The way up is free");
            yield return Until(() => Vector3.ProjectOnPlane(crown.position - stand, Vector3.up).magnitude < 0.1f, 8f, "The crown flies to its stand");
            Assert.That(The<CapitalChoice>().Choice, Is.Null, "First they are told what it is about");

            // What has happened, on a page (time stands still behind it, so it is only put away once it is there); then a look at the throne and at the tree.
            yield return Until(() => Echo.Story.StoryInterlude.IsShown, 9f, "The page about the choice");
            Echo.Story.StoryInterlude.Abandon();
            yield return null;
            yield return Until(() => The<CapitalChoice>().VisionOf(Side.HoldOn).IsShown, 4f, "What would come of the throne");
            Assert.That(The<CapitalChoice>().Choice, Is.Null, "They look first");
            yield return Until(() => The<CapitalChoice>().VisionOf(Side.LetGo).IsShown, 6f, "And of the tree");
            yield return Until(() => The<CapitalChoice>().Choice != null, 8f, "Now they can choose");
            Assert.That(_hall.Keeper.Keeper.Crown.IsGiven, Is.True);
            Assert.That(_hall.IsShut, Is.False);

            Put(One, new Vector3(-1f, 1f, 213f));
            Put(Two, new Vector3(1f, 1f, 213f));
            yield return For(0.3f);
            Keys.Stick = Pad.Stick = Vector2.up;
            yield return Until(() => One.transform.position.z > 223f && Two.transform.position.z > 223f, 6f, "Up the steps");
            Assert.That(One.transform.position.y, Is.EqualTo(2.2f).Within(0.3f));
        }

        /// <summary>However they stand and wherever it goes, from its feet to its head the great echo is in the picture, and they are large enough to play.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator AllOfTheGreatEchoIsInThePicture()
        {
            yield return OnTheSteps();
            _hall.Double.enabled = false;
            _hall.Keeper.gameObject.SetActive(true);
            yield return null;
            Camera camera = Camera.main;
            camera.aspect = 16f / 9f;
            _hall.Keeper.SkipTo(KeeperPart.Echo);
            Assert.That(_hall.IsFighting, Is.True);
            float large = 0f, least = 1f;
            int seen = 0;
            float began = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            foreach (Vector2 at in new[] { new Vector2(0f, -4f), new Vector2(0f, -13f), new Vector2(12f, 0f), new Vector2(-12f, 4f), new Vector2(0f, 13f), new Vector2(9f, -9f) })
            {
                for (float t = 0f; t < 9f; t += Time.deltaTime)
                {
                    Heal();
                    if (Echo.Story.StoryInterlude.IsShown)
                    {
                        Echo.Story.StoryInterlude.Abandon(); // The page about him holds the time.
                    }

                    if (t < 0.1f || (Flat(One.transform.position) - at).magnitude > 3f || (Flat(Two.transform.position) - at).magnitude > 3f)
                    {
                        // Struck away: back again.
                        Put(One, _hall.Keeper.Middle + new Vector3(at.x - 1.5f, 0.05f, at.y));
                        Put(Two, _hall.Keeper.Middle + new Vector3(at.x + 1.5f, 0.05f, at.y));
                    }

                    yield return null;
                    Assert.That(Time.realtimeSinceStartup - began, Is.LessThan(240f), $"Too slow: at {at}, {t:0.0} s, {Time.frameCount - frames} frames, time runs at {Time.timeScale}, paused {Echo.Session.GamePause.IsPaused}, {Keeper.Stage} {Keeper.Act}");
                    if (t < 4f)
                    {
                        // The camera takes its time.
                        continue;
                    }

                    Assert.That(Keeper.Stage, Is.EqualTo(KeeperStage.Fight));
                    Vector3 stands = _hall.Keeper.Middle + new Vector3(Keeper.Position.x, 0f, Keeper.Position.y);
                    Vector3 feet = camera.WorldToViewportPoint(stands), head = camera.WorldToViewportPoint(stands + Vector3.up * (2f * Keeper.Size));
                    string where = $"they at {at}, it at {Keeper.Position}, {Keeper.Act}";
                    Assert.That(head.z > 0f && feet.z > 0f, Is.True, where);
                    Assert.That(head.y, Is.LessThan(0.96f), $"Its head: {where}");
                    Assert.That(feet.y, Is.GreaterThan(0.02f), $"Its feet: {where}");
                    Assert.That(new[] { head.x, feet.x }, Is.All.InRange(0.03f, 0.97f), where);
                    foreach (PlayerController player in new[] { One, Two })
                    {
                        Vector3 foot = camera.WorldToViewportPoint(player.transform.position), top = camera.WorldToViewportPoint(player.transform.position + Vector3.up * 2f);
                        Assert.That(new[] { foot.x, foot.y, top.x, top.y }, Is.All.InRange(0f, 1f), $"Player {player.PlayerIndex}: {where}");
                        large += top.y - foot.y;
                        least = Mathf.Min(least, top.y - foot.y);
                        seen++;
                    }
                }
            }

            Debug.Log($"[Echo] The great echo's picture: players {large / seen * 360f:0} of 360 lines high, at the least {least * 360f:0}");
            Assert.That(large / seen * 360f, Is.GreaterThan(26f), "They can still be played");
        }

        Vector2 Flat(Vector3 at) => new Vector2(at.x - _hall.Keeper.Middle.x, at.z - _hall.Keeper.Middle.z);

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
            yield return SeeHimCome();
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return Until(() => !One.IsDead && !Two.IsDead, 12f, "They are back again");
            yield return For(1.5f);
            Assert.That(One.transform.position.z, Is.LessThan(180.5f));
            Assert.That(Keeper.Stage, Is.EqualTo(KeeperStage.Away));
            yield return WalkIn();
            Assert.That(_hall.Double.Stage, Is.EqualTo(DoubleStage.Over));
            yield return Unhurt(() => Keeper.Stage == KeeperStage.Fight, 2f, "At once");
            Assert.That(_hall.Reveal.IsOn, Is.False, "He doesn't come in a second time");
            yield return For(1f);
            Assert.That(Echo.Story.StoryInterlude.IsShown, Is.False, "Nor is the page told again");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator HisComing_IsLeftOut_OnlyWhenBothHoldTheirButton()
        {
            yield return OnTheSteps();
            yield return WalkIn();
            yield return BeatTheDouble();
            yield return Unhurt(() => _hall.Reveal.IsOn, 12f, "The friend comes in");
            yield return For(0.5f);
            Keys.Held = Act.Jump;
            yield return For(1.2f);
            Assert.That(_hall.Reveal.IsOn, Is.True, "One alone can't take it from the other");
            Keys.Held = Act.None;
            yield return For(0.2f);
            Keys.Held = Pad.Held = Act.Jump;
            yield return TurnThePage();
            yield return Unhurt(() => _hall.Reveal.IsDone, 0.5f, "Both want to go on");
            yield return Unhurt(() => Keeper.Stage == KeeperStage.Fight, 1f, "He fights at once");
            Keys.Held = Pad.Held = Act.None;
            Assert.That(_hall.Reveal.Friend.gameObject.activeInHierarchy, Is.False);
            Assert.That(_hall.Keeper.gameObject.activeSelf, Is.True);
            yield return Unhurt(() => One.InputSource.Scripted == null && Two.InputSource.Scripted == null, 2f, "They can move");
        }
    }
}
