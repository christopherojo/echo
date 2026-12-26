using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Last Span on its own ground, played with the players' devices: the way down, the hanging bridge, and the Cablewright, alone and in twos.</summary>
    public class LastSpanTests : LastSpanHands
    {
        IEnumerator Walk(params (float x, float z)[] places)
        {
            foreach ((float x, float z) in places)
            {
                yield return WalkTo(Pad, One, new Vector3(x, 0f, z), 7f);
            }
        }

        // ---- the way -----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWay_LeadsDownToTheBridge_WhichOnesOwnBladeHaulsUp_AndOnToTheBridgehead()
        {
            yield return Begin(two: false);
            yield return Walk((-16f, 2.6f), (-9f, 4.6f), (-1f, 9.4f), (6.4f, 14.4f), (13.4f, 20f), (19.6f, 25.4f), (16.4f, 30f), (10.6f, 35.2f), (4.4f, 39f), (-2.4f, 41.6f));
            Assert.That(One.transform.position.y, Is.EqualTo(3f).Within(0.4f), "On the shelf");
            Assert.That(Bridge.IsUp, Is.False);
            Assert.That(Bridge.PinBody.CanBeStruck, Is.True);

            float before = 0f;
            int blows = 0, notches = 0;
            for (float t = 0f; t < 12f && Bridge.Pin.State != PinState.Nailed; t += Time.deltaTime)
            {
                Vector2 to = Flat(Bridge.PinBody.Eye) - Flat(One.transform.position);
                bool near = to.magnitude < 1.2f;
                Pad.Stick = near && Vector2.Angle(Flat(One.transform.forward), to) < 40f ? Vector2.zero : to.normalized;
                Pad.Held = near && blows++ % 6 < 3 ? Act.Light : Act.None;
                if (Bridge.Pin.Notches > notches)
                {
                    notches = Bridge.Pin.Notches;
                    yield return For(0.25f);
                    Assert.That(Bridge.Raised, Is.GreaterThan(before), "Every blow brings it up a step.");
                    before = Bridge.Raised;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Pad.Stick = Vector2.zero;
            yield return Until(() => Bridge.IsUp, 3f, "It is up and holds");
            yield return Walk((0f, 44.4f), (0f, 48f), (0f, 53f), (0f, 58.4f));
            Assert.That(One.transform.position.y, Is.EqualTo(3f).Within(0.4f), "Over the cleft");
            yield return Walk((7.6f, 59.6f), (13.8f, 63.6f), (16f, 70.4f), (13.4f, 77f), (7.4f, 82f), (1f, 86.4f), (0f, 93f), (0f, 97f));
            Assert.That(One.transform.position.y, Is.EqualTo(10.5f).Within(0.4f), "On the bridgehead");
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoStepsIntoTheCleft_IsSetDownAgain()
        {
            yield return Begin(two: false);
            var edge = Object.FindAnyObjectByType<CliffEdge>();
            Put(One, new Vector3(0f, 3f, 43.6f));
            yield return For(0.8f);
            for (float t = 0f; t < 5f && edge.Falls == 0; t += Time.deltaTime)
            {
                Pad.Stick = Vector2.up;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Assert.That(edge.Falls, Is.EqualTo(1));
            yield return For(0.6f);
            Assert.That(One.transform.position.y, Is.EqualTo(3f).Within(0.5f), "Back on the shelf");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OneGroupKeepsTheLanding_AndGrowsForTwo()
        {
            yield return Begin(two: false, guards: true);
            Assert.That(Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Count(foe => !foe.IsDead), Is.EqualTo(2));
            foreach (Enemy foe in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                Assert.That(foe.transform.position.y, Is.EqualTo(4f).Within(0.5f), "It stands on the landing.");
            }
        }

        // ---- the fight ---------------------------------------------------------------------------------------------------

        IEnumerator WinByHand(bool two)
        {
            yield return BeginFight(two);
            Assert.That(Arena.Closed, Is.True, "The way back is shut.");
            Assert.That(Wright.HoldsBridge, Is.True, "It lays the bridge's cable down first.");
            yield return Until(() => Brain.Fighting, 6f, "It takes up its pin");
            Assert.That(Wright.HoldsBridge, Is.False);
            float whole = Wright.Health.Max, began = Time.time;
            Assert.That(whole, Is.EqualTo(Wright.Config.MaxHealth + (two ? Wright.Config.PartnerHealth : 0f)).Within(0.1f));
            bool shortened = false;
            for (float t = 0f; t < 200f && !Wright.IsBeaten; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (!shortened && Nailings > 0 && Wright.Health.Fraction > 0.45f)
                {
                    // Whole, it takes them two to three minutes (LastSpanCapture plays that). Two stages of it are enough here.
                    shortened = true;
                    Wright.Health.Damage(Wright.Health.Current - Wright.Health.Max * 0.45f);
                    Brain.HealthLeft = Wright.Health.Fraction;
                }

                Vector3 at = Wright.transform.position - Wright.Middle;
                Assert.That(new Vector2(at.x, at.z).magnitude, Is.LessThan(Wright.Radius), "It stays on its ground.");
                yield return Frame();
            }

            Keys.Held = Pad.Held = Act.None;
            Keys.Stick = Pad.Stick = Vector2.zero;
            Debug.Log($"[LastSpan] {(two ? "two" : "one")}: {Time.time - began:F0} s, nailed {Nailings} times, {Wright.HitsDealt} hits dealt, saw {string.Join(" ", Seen)}, left {Wright.Health.Fraction:P0}");
            Assert.That(Wright.IsBeaten, Is.True, $"Beaten ({Wright.Health.Fraction:P0} left, nailed {Nailings} times)");
            Assert.That(Nailings, Is.GreaterThan(0), "Held by a pin at least once.");
            Assert.That(Seen, Does.Contain(WrightPhase.Cast));
            Assert.That(Seen, Does.Contain(WrightPhase.Gather));
            yield return Until(() => Arena.WayOnOpen && Arena.BridgeRests, 9f, "It breaks to pieces, the bridge settles, and the way on opens");
            Assert.That(Arena.Closed, Is.False);
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Put(Party.Players[i], new Vector3(i * 1.4f, 10.5f, 125.5f));
            }

            // Side by side: the shared picture keeps two from walking far apart.
            for (float t = 0f; t < 8f && One.transform.position.z < 134f; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.transform.position.z, Is.GreaterThan(132f), () => $"Out on the great bridge: {State(player)}");
                Assert.That(player.transform.position.y, Is.EqualTo(10.4f).Within(0.3f));
            }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator One_BeatsIt_ByNailingItsPins() => WinByHand(two: false);

        [UnityTest, Timeout(400000)]
        public IEnumerator Two_BeatIt_ByNailingItsPins() => WinByHand(two: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator AWipe_PutsItBackUnderItsCable()
        {
            yield return BeginFight(two: false);
            yield return Until(() => Brain.Fighting, 6f, "It takes up its pin");
            Wright.ReceiveHit(new HitInfo(80f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(Wright.Health.Fraction, Is.LessThan(1f));
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Arena.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Arena.Wipes, Is.EqualTo(1));
            Assert.That(Wright.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Wright.HoldsBridge, Is.True);
            Assert.That(Arena.Closed, Is.False);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator ItsLine_MowsDownWhoeverStands()
        {
            yield return BeginFight(two: false);
            yield return Until(() => Brain.Fighting, 6f, "It takes up its pin");
            int stood = -1;
            for (float t = 0f; t < 70f && stood < 0; t += Time.deltaTime)
            {
                Heal();
                if (Brain.Mowing && Brain.PhaseTime < Wright.Config.Round.Tell + 0.2f)
                {
                    // Within the line's reach, on the far side of the pin.
                    int hits = Wright.HitsDealt;
                    Vector2 pin = Brain.Pins[Brain.Hub].Position;
                    Vector2 line = (Brain.Position - pin) * 0.6f;
                    Vector2 opposite = pin - line;
                    Put(One, new Vector3(opposite.x, Wright.Middle.y, opposite.y));
                    while (Brain.Mowing)
                    {
                        yield return Frame();
                    }

                    stood = Wright.HitsDealt - hits;
                    break;
                }

                Vector2 me = Flat(One.transform.position), away = (me - Brain.Position).normalized * 7f;
                Vector2 to = Vector2.ClampMagnitude(Brain.Position + away - Flat(Wright.Middle), 11f) + Flat(Wright.Middle) - me;
                Pad.Stick = to.magnitude > 0.8f ? to.normalized : Vector2.zero;
                yield return Frame();
            }

            Assert.That(stood, Is.GreaterThan(0), "The line mows down whoever stands in its way.");
        }
    }
}
