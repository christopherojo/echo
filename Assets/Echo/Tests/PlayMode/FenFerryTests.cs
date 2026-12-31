using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Ferry Warden on her own deck, played with the players' devices, alone and in twos.</summary>
    public class FenFerryTests : FenFerryHands
    {
        IEnumerator BeginAndWait(bool two)
        {
            yield return BeginFight(two);
            yield return Until(() => Brain.Fighting, 9f, "She takes in the oar and comes");
        }

        IEnumerator WinByHand(bool two)
        {
            yield return BeginAndWait(two);
            float whole = Warden.Health.Max, began = Time.time;
            Assert.That(whole, Is.EqualTo(BossNumbers.Health(Warden.Config.MaxHealth, Warden.Config.PartnerHealth, two ? 2 : 1)).Within(0.1f));
            bool shortened = false;
            for (float t = 0f; t < 200f && !Warden.IsBeaten; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (!shortened && Openings > 0 && Warden.Health.Fraction > 0.42f)
                {
                    // The whole of it is played by FenFerryCapture. Two stages of it are enough here.
                    shortened = true;
                    Warden.Health.Damage(Warden.Health.Current - Warden.Health.Max * 0.42f);
                    Brain.HealthLeft = Warden.Health.Fraction;
                }

                yield return Frame();
            }

            Rest();
            Debug.Log($"[FenFerry] {(two ? "two" : "one")}: {Time.time - began:F0} s, open {Openings} times, {Warden.HitsDealt} hits dealt, {Warden.Overboards} overboard, steepest {Steepest:F1}, saw {string.Join(" ", Seen)}, left {Warden.Health.Fraction:P0}");
            Assert.That(Warden.IsBeaten, Is.True, $"Beaten ({Warden.Health.Fraction:P0} left, open {Openings} times)");
            Assert.That(Openings, Is.GreaterThan(0), "She was wide open at least once.");
            Assert.That(Seen, Does.Contain(FerryPhase.TakeYoke));
            yield return For(0.1f);
            Vector3 clasp = Object.FindAnyObjectByType<BossCrownDrop>().transform.position - Warden.Middle;
            Assert.That(clasp.y, Is.Zero.Within(0.02f), "On the planks.");
            Assert.That(Warden.Boat.Deck.ToEdge(new Vector2(clasp.x, clasp.z)), Is.GreaterThan(1.5f), "Not in the rail, and not in the water.");
            yield return TakeClasp(Arena, 12);
            yield return Until(() => Arena.HasLanded && Arena.WayOnOpen, 45f, "The ferry goes on, lands, and lets its ramp down");
            Assert.That(Leaning.Lean.magnitude, Is.LessThan(0.05f), "It lies level there.");
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Put(Party.Players[i], AtDeck(new Vector2(11.5f, 0.8f - 1.6f * i)));
            }

            yield return For(0.2f);
            for (float t = 0f; t < 6f && One.transform.position.x < 20.6f; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.right;
                yield return Frame();
            }

            Rest();
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.transform.position.x, Is.GreaterThan(19.5f), () => $"Over the ramp onto the landing: {State(player)}");
                Assert.That(player.transform.position.y, Is.EqualTo(Warden.Middle.y).Within(0.35f), () => State(player));
            }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator One_BeatsHer_AndGoesAshore() => WinByHand(two: false);

        [UnityTest, Timeout(400000)]
        public IEnumerator Two_BeatHer_AndGoAshore() => WinByHand(two: true);

        [UnityTest, Timeout(120000)]
        public IEnumerator AWipe_TiesEverythingDownAgain([Values(false, true)] bool two)
        {
            yield return BeginAndWait(two);
            Warden.ReceiveHit(new HitInfo(80f, AttackKind.Light, 0, Vector3.forward, 0f));
            Warden.LoadBodies[0].ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Boat.Deck.Rails[5].Broken = true;
            yield return For(0.2f);
            Assert.That(Warden.Health.Fraction, Is.LessThan(1f));
            Assert.That(Warden.LoadBodies[0].IsLashed, Is.False);
            Assert.That(Warden.RailBodies[5].IsBroken, Is.True);
            yield return Until(() =>
            {
                foreach (PlayerController player in Party.Players)
                {
                    player.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                }

                return Party.Players.All(player => player.IsDead) || Arena.Wipes > 0;
            }, 6f, "They fall");
            yield return Until(() => Arena.State == CourtState.Waiting && Party.Players.All(player => !player.IsDead), 9f, "Everything as before");
            yield return For(0.2f);
            Assert.That(Arena.Wipes, Is.EqualTo(1));
            Assert.That(Warden.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Brain.Phase, Is.EqualTo(FerryPhase.Waiting));
            Assert.That(Warden.LoadBodies.All(load => load.IsLashed && load.IsThere), Is.True);
            Assert.That(Warden.RailBodies.Any(rail => rail.IsBroken), Is.False);
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(OnDeck(player).x, Is.LessThan(-7f), () => $"By the ramp again: {State(player)}");
                Assert.That(player.transform.position.y, Is.EqualTo(Warden.Middle.y).Within(0.3f));
            }
        }

        /// <summary>Everywhere on it, however it leans, one stands on planks and can walk away.</summary>
        [UnityTest, Timeout(200000)]
        public IEnumerator TheDeck_CarriesWhoeverWalksOnIt_WhileItLeans()
        {
            yield return BeginAndWait(two: true);
            int walks = 0;
            foreach (float share in new[] { 0.97f, 0.62f })
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f * Mathf.Deg2Rad;
                    Vector2 at = Boat.Deck.Keep(new Vector2(Mathf.Cos(a) * 14f, Mathf.Sin(a) * 10.5f) * share, 0.75f, 0.6f);
                    Keep(new Vector2(a % 2f > 1f ? 10f : -10f, 0f));
                    Heal();
                    Put(One, AtDeck(at));
                    Put(Two, AtDeck(Boat.Deck.Keep(-at, 0.75f, 0.6f)));
                    yield return For(0.25f);
                    Assert.That(One.transform.position.y, Is.EqualTo(Warden.Middle.y).Within(0.2f), () => $"On the planks at {at}: {State(One)}");
                    Assert.That(One.IsGrounded, Is.True, () => State(One));
                    // Along the rail rather than against what stands in the middle.
                    Vector2 before = OnDeck(One), way = new Vector2(-before.y, before.x * 0.7f).normalized;
                    for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                    {
                        Keep(new Vector2(a % 2f > 1f ? 10f : -10f, 0f));
                        Keys.Stick = way;
                        NobodyFalls();
                        yield return Frame();
                    }

                    Keys.Stick = Vector2.zero;
                    walks += Vector2.Distance(before, OnDeck(One)) > 1f ? 1 : 0;
                    Assert.That(Vector2.Distance(before, OnDeck(One)), Is.GreaterThan(0.3f), () => $"Stuck at {at}: {State(One)}");
                }
            }

            Assert.That(walks, Is.GreaterThan(24), "Hardly anything is in the way.");
            Assert.That(Warden.Overboards, Is.Zero, "The rail holds.");
        }

        /// <summary>She stands there and does nothing: what is tried here is the deck.</summary>
        void Keep(Vector2 at)
        {
            Brain.Force(FerryPhase.Rise);
            Brain.Place(at, at.x > 0f ? Vector2.left : Vector2.right);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoGoesOverboard_IsHurtAndPutBack_AndNeverDiesOfIt()
        {
            yield return BeginAndWait(two: true);
            // A gap in the northern rail, and straight through it.
            Boat.Deck.Rails[1].Broken = true;
            Vector2 gap = Boat.Deck.Rails[1].Middle;
            foreach (float health in new[] { One.Life.Health.Max, 3f })
            {
                int before = Warden.Overboards;
                Put(One, AtDeck(gap + Vector2.down * 1.2f));
                One.Life.Health.Set(health);
                for (float t = 0f; t < 4f && Warden.Overboards == before; t += Time.deltaTime)
                {
                    Keep(new Vector2(0f, -7f));
                    Keys.Stick = Vector2.up;
                    yield return Frame();
                }

                Keys.Stick = Vector2.zero;
                Assert.That(Warden.Overboards, Is.EqualTo(before + 1), () => $"Over the edge: {State(One)}");
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    Keep(new Vector2(0f, -7f));
                    yield return Frame();
                }

                Assert.That(One.IsDead, Is.False);
                Assert.That(One.Life.Health.Current, Is.LessThan(health));
                Assert.That(One.transform.position.y, Is.EqualTo(Warden.Middle.y).Within(0.3f), () => $"On the deck again: {State(One)}");
                Assert.That(Boat.Deck.ToEdge(OnDeck(One)), Is.GreaterThan(1f));
            }

            Assert.That(Warden.Overboards, Is.EqualTo(2));
        }

        /// <summary>The one idea of the fight: she and both of them on one side make it so steep that she loses her feet.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator BothAtHerSide_MakeHerSlide_OneAloneDoesNot()
        {
            yield return BeginAndWait(two: true);
            foreach (bool both in new[] { false, true })
            {
                bool slid = false;
                Vector2 hers = new Vector2(4f, 6f); // no load between her and the rail
                Brain.Force(FerryPhase.Rise);
                Brain.Place(hers, Vector2.up);
                Put(One, AtDeck(new Vector2(2.2f, 8.8f)));
                Put(Two, AtDeck(both ? new Vector2(5.8f, 8.8f) : new Vector2(0f, -3f)));
                // The deck takes its time.
                for (float t = 0f; t < 2.2f; t += Time.deltaTime)
                {
                    Heal();
                    Brain.Force(FerryPhase.Rise);
                    Brain.Place(hers, Vector2.up);
                    yield return Frame();
                }

                float steep = Boat.Lean.Steepness;
                Assert.That(Leaning.Lean.y, Is.GreaterThan(1.5f), "The northern side is down.");
                Brain.Force(FerryPhase.Chop, 0);
                for (float t = 0f; t < 2.4f && !slid; t += Time.deltaTime)
                {
                    Heal();
                    slid = Brain.Phase == FerryPhase.Slide || Brain.Phase == FerryPhase.Crashed;
                    yield return Frame();
                }

                Debug.Log($"[FenFerry] {(both ? "both" : "one")} at her side: {steep:F1} degrees, {(slid ? "she slides" : "she stands")}");
                Assert.That(slid, Is.EqualTo(both));
            }

            string trace = "";
            for (float t = 0f; t < 3f && Brain.Phase != FerryPhase.Crashed; t += Time.deltaTime)
            {
                trace += $" {Brain.Phase} {Brain.Position} {Boat.Lean.Steepness:F1};";
                yield return Frame();
            }

            Assert.That(Brain.Phase, Is.EqualTo(FerryPhase.Crashed), () => $"Into the rail:{trace}");
            Assert.That(Brain.IsOpen, Is.True);
        }

        /// <summary>On screen the water stays level and the deck leans: the camera and the world are turned, the deck isn't.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator OnScreen_TheDeckLeansAndTheWorldStaysLevel()
        {
            yield return BeginAndWait(two: false);
            Transform marsh = GameObject.Find("Marsh").transform;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Heal();
                Keep(new Vector2(10f, 0f));
                yield return Frame();
            }

            Assert.That(Leaning.Lean.x, Is.GreaterThan(1.5f), "The eastern side is down.");
            Assert.That(GameObject.Find("Ferry").transform.rotation, Is.EqualTo(Quaternion.identity));
            // Where the water is seen from the camera does not change with the lean.
            Vector3 up = Quaternion.Inverse(Camera.main.transform.rotation) * marsh.up;
            Assert.That(up.x, Is.EqualTo(0f).Within(0.02f), "The horizon is level.");
            Vector3 east = marsh.InverseTransformPoint(AtDeck(new Vector2(14f, 0f))), west = marsh.InverseTransformPoint(AtDeck(new Vector2(-14f, 0f)));
            Assert.That(east.y, Is.LessThan(west.y - 0.6f), "Seen from the water its eastern end is lower.");
            Assert.That(east.y, Is.GreaterThan(0f), "And still above it.");
        }
    }
}
