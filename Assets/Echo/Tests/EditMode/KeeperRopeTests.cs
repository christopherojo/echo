using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The chains of the Lantern Keeper: they keep their length, lie on the floor, come after both ends, and no frame tears them apart.</summary>
    public class KeeperRopeTests
    {
        const float Frame = 1f / 60f, Floor = 0.05f;

        static void Run(KeeperRope rope, Vector3 a, Vector3 b, float length, float seconds, float frame = Frame)
        {
            for (float t = 0f; t < seconds; t += frame)
            {
                rope.Move(a, b, length, Floor, frame);
            }
        }

        static void IsWhole(KeeperRope rope, float length, string when)
        {
            for (int i = 0; i < KeeperRope.Points; i++)
            {
                Vector3 at = rope.Place(i);
                Assert.That(float.IsNaN(at.x + at.y + at.z), Is.False, when);
                Assert.That(at.y, Is.GreaterThanOrEqualTo(Floor - 0.001f), $"{when}: nothing of it is in the floor");
            }

            Assert.That(rope.Length, Is.LessThan(length * 1.1f), $"{when}: it isn't torn");
        }

        [Test]
        public void Slack_ItHangsBelowBothEnds_AndKeepsItsLength()
        {
            var rope = new KeeperRope();
            Vector3 a = new Vector3(0f, 4f, 0f), b = new Vector3(3f, 4f, 0f);
            Run(rope, a, b, 4.5f, 3f);
            Assert.That(rope.IsTight, Is.False);
            Assert.That(rope.Place(0), Is.EqualTo(a));
            Assert.That(rope.Place(KeeperRope.Points - 1), Is.EqualTo(b));
            Assert.That(rope.Length, Is.EqualTo(4.5f).Within(0.25f));
            Assert.That(rope.Place(KeeperRope.Points / 2).y, Is.LessThan(3f));
            IsWhole(rope, 4.5f, "hanging");
        }

        [Test]
        public void Long_ItLiesOnTheFloor_AndComesToRest()
        {
            var rope = new KeeperRope();
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(4f, 0.1f, 0f);
            Run(rope, a, b, 6f, 3f);
            IsWhole(rope, 6f, "lying");
            Vector3 before = rope.Place(10);
            Assert.That(before.y, Is.EqualTo(Floor).Within(0.02f), "its middle is down");
            Run(rope, a, b, 6f, 0.5f);
            Assert.That((rope.Place(10) - before).magnitude, Is.LessThan(0.1f), "it no longer moves");
        }

        [Test]
        public void ItFallsWithWeight_NotAtOnce()
        {
            var rope = new KeeperRope();
            Vector3 a = new Vector3(0f, 3f, 0f), b = new Vector3(6f, 3f, 0f);
            rope.Move(a, b, 6f, Floor, Frame);
            Assert.That(rope.IsTight, Is.True);
            // His hand lets it go slack.
            Vector3 comes = new Vector3(3f, 3f, 0f);
            rope.Move(a, comes, 6f, Floor, Frame);
            rope.Move(a, comes, 6f, Floor, Frame);
            float soon = rope.Place(10).y;
            Run(rope, a, comes, 6f, 0.5f);
            Assert.That(soon, Is.GreaterThan(1.5f), "it is still on its way");
            Assert.That(rope.Place(10).y, Is.LessThan(1f), "and then it is down");
        }

        [Test]
        public void ItComesAfterBothEnds()
        {
            var rope = new KeeperRope();
            for (float t = 0f; t < 1.5f; t += Frame)
            {
                // The hand walks, and the hook is dragged after it.
                Vector3 a = new Vector3(4f * t, 1.2f, 0f), b = new Vector3(4f * t - 4f, 0.1f, 1f);
                rope.Move(a, b, 5f, Floor, Frame);
                Assert.That(rope.Place(0), Is.EqualTo(a));
                Assert.That(rope.Place(KeeperRope.Points - 1), Is.EqualTo(b));
                IsWhole(rope, 5f, $"after {t:0.00} s");
            }

            Assert.That(rope.Place(10).x, Is.InRange(1.5f, 6f), "all of it has come along");
        }

        [TestCase(0.25f)]
        [TestCase(1f)]
        [TestCase(7f)]
        public void ALongFrame_DoesNotTearIt(float frame)
        {
            var rope = new KeeperRope();
            Run(rope, new Vector3(0f, 2f, 0f), new Vector3(3f, 2f, 0f), 5f, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                rope.Move(new Vector3(i * 1.5f, 2f, 0f), new Vector3(3f - i, 0.1f, 2f), 11f, Floor, frame);
                IsWhole(rope, 11f, $"frame {i}");
            }
        }

        [Test]
        public void AnEndThatIsSuddenlyElsewhere_LaysItAnew()
        {
            var rope = new KeeperRope();
            Run(rope, new Vector3(0f, 2f, 0f), new Vector3(3f, 2f, 0f), 5f, 0.5f);
            Vector3 away = new Vector3(100f, 0f, 0f);
            rope.Move(away + new Vector3(0f, 2f, 0f), away + new Vector3(3f, 2f, 0f), 5f, Floor, Frame);
            for (int i = 0; i < KeeperRope.Points; i++)
            {
                Assert.That(rope.Place(i).x, Is.InRange(98f, 105f));
            }
        }

        [Test]
        public void Tight_ItIsStraight_AndNoTimePassing_ChangesNothing()
        {
            var rope = new KeeperRope();
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(0f, 2f, 8f);
            rope.Move(a, b, 0f, Floor, Frame);
            for (int i = 0; i < KeeperRope.Points; i++)
            {
                Assert.That((rope.Place(i) - Vector3.Lerp(a, b, i / (KeeperRope.Points - 1f))).magnitude, Is.LessThan(0.001f));
            }

            rope.Move(a, b, 9f, Floor, 0f);
            IsWhole(rope, 9f, "in a pause");
        }

        [Test]
        public void ItsLinks_AreLaidFromWhatHangsOnIt_AndDontWander()
        {
            var rope = new KeeperRope();
            var links = new Vector3[60];
            Vector3 hand = new Vector3(0f, 1f, 0f), hook = new Vector3(5f, 1f, 0f);
            rope.Move(hand, hook, 0f, Floor, Frame);
            int count = rope.Links(0.2f, links);
            Assert.That(count, Is.EqualTo(26).Within(1));
            Assert.That(links[0], Is.EqualTo(hook));
            Assert.That((links[7] - new Vector3(3.6f, 1f, 0f)).magnitude, Is.LessThan(0.01f));
            // He takes a step back: at the hook nothing changes.
            rope.Move(hand + Vector3.left, hook, 0f, Floor, Frame);
            rope.Links(0.2f, links);
            Assert.That((links[7] - new Vector3(3.6f, 1f, 0f)).magnitude, Is.LessThan(0.01f));
            // And never more than there is room for.
            rope.Move(hand, hand + Vector3.right * 500f, 0f, Floor, Frame);
            Assert.That(rope.Links(0.2f, links), Is.LessThanOrEqualTo(links.Length));
        }
    }
}
