using System.Collections;
using System.Linq;
using Echo.CameraRig;
using Echo.Capital;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Two players in the Old Capital, with or without its guests.</summary>
    public abstract class InTheCapital : HandsOnTests
    {
        protected static readonly Vector3 West = new Vector3(-59.4f, 13f, 55f), East = new Vector3(-37.4f, 13f, 55f), Well = new Vector3(0f, 0f, 118f);

        protected CapitalIsle _isle;

        protected static T The<T>() where T : Object => Object.FindAnyObjectByType<T>();

        /// <summary>Two players in the capital, without its guests.</summary>
        protected IEnumerator Arrive(bool together = true)
        {
            yield return Load("OldCapital");
            yield return For(0.3f);
            if (together)
            {
                yield return Join();
            }

            _isle = The<CapitalIsle>();
        }

        /// <summary>No guests, now or later.</summary>
        protected static void NobodyElse()
        {
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            SendGuardsAway();
        }

        protected static void Turn(PlayerController player, Vector3 to)
        {
            Vector3 way = to - player.transform.position;
            way.y = 0f;
            player.transform.rotation = Quaternion.LookRotation(way);
        }

        /// <summary>Strikes at a place until something has come of it.</summary>
        internal IEnumerator Strike(TestControls hands, PlayerController player, Vector3 at, System.Func<bool> done, float maxSeconds, string what)
        {
            int frame = 0;
            yield return Until(() =>
            {
                Turn(player, at);
                hands.Held = frame++ % 8 < 4 ? Act.Light : Act.None;
                return done();
            }, maxSeconds, what);
            hands.Held = Act.None;
            yield return For(0.5f);
        }

        /// <summary>Two that stand still and only weigh.</summary>
        protected static Enemy[] Guests(Vector3 pan, float rise)
        {
            return Enumerable.Range(0, 2).Select(i =>
            {
                Enemy guest = Object.Instantiate(Prefab("Wayguard"), pan + new Vector3(i * 3f - 1.5f, rise + 0.1f, -3f), Quaternion.identity);
                return guest;
            }).ToArray();
        }

        static Enemy Prefab(string name) => Resources.FindObjectsOfTypeAll<Enemy>().First(one => one.name == name && !one.gameObject.scene.IsValid());
    }

    /// <summary>The Old Capital's three jobs and the night walk, played through the players' own controls.</summary>
    public class OldCapitalTests : InTheCapital
    {
        // ---- The first look ------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator AtTheStub_TheCameraLooksUpOnce_AndComesBack()
        {
            yield return Arrive();
            Transform eye = Camera.main.transform;
            Assert.That(eye.forward.y, Is.LessThan(-0.3f));
            Put(One, new Vector3(-0.6f, 20.2f, 8f));
            Put(Two, new Vector3(0.8f, 20.2f, 8f));
            yield return Until(() => eye.forward.y > -0.1f, 5f, "It looks out over the lake");
            yield return Until(() => eye.forward.y < -0.3f, 9f, "And comes back");
            yield return For(3f);
            Assert.That(eye.forward.y, Is.LessThan(-0.3f));
        }

        // ---- The scales ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheScales_LiftTheLighterPan_AndEachKnotIsCutFromItsRisenPan()
        {
            yield return Arrive();
            NobodyElse();
            var scales = The<CapitalScales>();
            Assert.That(_isle.Height, Is.EqualTo(36f).Within(0.01f));

            // Both on the west: it sinks by two, and the east one rises.
            Put(One, West);
            Put(Two, West + Vector3.right * 2f);
            yield return Until(() => scales.Rules.Rise(1) > 1.95f, 6f, "The empty pan rises by two");
            Assert.That(One.transform.position.y, Is.EqualTo(11f).Within(0.25f));
            Assert.That(One.IsGrounded, Is.True);

            // One each: level again.
            Put(Two, new Vector3(East.x, 15.1f, East.z));
            yield return Until(() => Mathf.Abs(scales.Rules.Rise(0)) < 0.05f, 6f, "One on each: they are level");
            Assert.That(scales.Reaches(0) || scales.Reaches(1), Is.False);

            // The knot is out of reach from a level pan. With two guests beside the partner it isn't.
            for (int pan = 0; pan < 2; pan++)
            {
                PlayerController cutter = pan == 0 ? One : Two;
                TestControls hands = pan == 0 ? Keys : Pad;
                Vector3 here = pan == 0 ? West : East, there = pan == 0 ? East : West;
                Enemy[] guests = Guests(there, scales.Rules.Rise(1 - pan));
                yield return Until(() => scales.Reaches(pan), 8f, $"Two guests over there lift pan {pan}");
                Vector3 knot = here + new Vector3(0f, 3.2f, 12.9f);
                yield return WalkTo(hands, cutter, here + new Vector3(0f, 0f, 9.2f));
                int whole = scales.Rules.Strands(pan);
                Assert.That(whole, Is.EqualTo(scales.Config.Strands));
                yield return Strike(hands, cutter, knot, () => scales.Rules.Strands(pan) == 0, 12f, $"All strands of knot {pan} are cut");
                foreach (Enemy guest in guests)
                {
                    Object.Destroy(guest.gameObject);
                }

                yield return WalkTo(hands, cutter, here);
                yield return For(4f);
            }

            Assert.That(scales.Rules.IsFree, Is.True);
            Assert.That(_isle.Loose, Is.EqualTo(1));
            yield return Until(() => _isle.Height < 24.01f, 9f, "The isle comes down a step");
            Assert.That(scales.Rules.Rise(0), Is.EqualTo(0f).Within(0.05f), "And the pans are level for good");
            Put(One, East + Vector3.left * 2f);
            yield return WalkTo(Pad, Two, new Vector3(-22f, 13f, 54.6f), 6f);
        }

        // ---- The runner ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheRunner_IsCaughtOnlyBetweenTwo_AndThreeTimesFreesTheRoot()
        {
            yield return Arrive();
            NobodyElse();
            _isle.LoosenNext();
            yield return For(7f);
            var runner = The<BridgeRunner>();
            Vector3 middle = new Vector3(52f, 6.5f, 80f);
            Put(One, middle + Vector3.back * 12.2f);
            Put(Two, middle + Vector3.back * 12.2f + Vector3.right);
            yield return Until(() => runner.Chase.State == RunnerState.Runs, 2f, "It runs");

            Vector2 Round(PlayerController player, float way)
            {
                Vector3 off = player.transform.position - middle;
                off.y = 0f;
                Vector3 along = Vector3.Cross(off.normalized, Vector3.up) * way; // + grows the angle
                Vector3 go = along + off.normalized * (12.2f - off.magnitude) * 0.6f;
                return new Vector2(go.x, go.z).normalized;
            }


            // One after it alone never gets there.
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                Keys.Stick = Round(One, 1f);
                yield return Frame();
                Assert.That(runner.Chase.State, Is.EqualTo(RunnerState.Runs));
            }

            // From both sides: one goes one way round, the other one the other way.
            int frame = 0;
            yield return Until(() =>
            {
                foreach ((TestControls hands, PlayerController player, float way) in new[] { (Keys, One, 1f), (Pad, Two, -1f) })
                {
                    bool near = Vector3.Distance(player.transform.position, runner.At) < 2.6f;
                    if (near)
                    {
                        Turn(player, runner.At);
                    }

                    hands.Stick = near ? Vector2.zero : Round(player, way);
                    hands.Held = near && runner.Chase.State == RunnerState.Open && frame % 8 < 4 ? Act.Light : Act.None;
                    player.Life.Health.Restore();
                }

                frame++;
                return runner.Chase.State == RunnerState.Held;
            }, 90f, "Caught three times between the two");
            Keys.Stick = Pad.Stick = Vector2.zero;
            Keys.Held = Pad.Held = Act.None;
            Assert.That(_isle.Loose, Is.EqualTo(2));
            yield return For(5f);
            Assert.That(runner.enabled, Is.False, "And then there is nobody");
        }

        // ---- The hand --------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheHand_OpensFromBothSidesOfTheWater_AndTheIsleComesDown()
        {
            yield return Arrive();
            NobodyElse();
            _isle.LoosenNext();
            _isle.LoosenNext();
            yield return For(7f);
            var hand = The<CapitalHand>();
            Put(One, Well + Vector3.right * 4f);
            Put(Two, Well + Vector3.right * 5f);
            yield return For(0.5f);
            Assert.That(hand.Turns.Below, Is.EqualTo(-1));

            // The one above can do nothing to a pillar that isn't there.
            Vector3 north = hand.PillarAt(0);
            Put(Two, north + new Vector3(0f, 0f, -1.6f));
            int whole = hand.Hand.PillarLeft;
            Turn(Two, north);
            Pad.Held = Act.Light;
            yield return For(0.7f);
            Pad.Held = Act.None;
            Assert.That(hand.Hand.PillarLeft, Is.EqualTo(whole));

            yield return WalkTo(Keys, One, Well);
            Assert.That(hand.Turns.Below, Is.EqualTo(0));
            Assert.That(One.GetComponentsInChildren<SkinnedMeshRenderer>().All(part => part.gameObject.layer == CapitalLayers.OnlyMirrored), Is.True);
            for (int i = 0; i < ClutchedHand.Fingers; i++)
            {
                int turn = i;
                Vector3 pillar = hand.PillarAt(i), ring = hand.RingAt(i);
                Vector3 inward = (Well - pillar).normalized;
                yield return WalkTo(Keys, One, Well);
                yield return WalkTo(Keys, One, pillar + inward * 1.7f);
                yield return Strike(Keys, One, pillar, () => hand.Hand.PillarLeft == 0, 8f, $"Pillar {i} falls");
                yield return Until(() => hand.Hand.IsBare(turn), 4f, $"Finger {i} lets go");
                yield return For(0.6f);
                Put(Two, ring + (Well - ring).normalized * 1.8f);
                yield return Strike(Pad, Two, ring, () => hand.Hand.Turn == turn + 1, 8f, $"Ring {i} breaks");

                // Whoever is in the water walks into the bars of what isn't open yet.
                if (i == 0)
                {
                    Vector3 shut = hand.PillarAt(3) + (Well - hand.PillarAt(3)).normalized * 2f;
                    Put(One, Well + (shut - Well).normalized * 0.6f);
                    Vector3 way = (shut - Well).normalized;
                    Keys.Stick = new Vector2(way.x, way.z);
                    yield return For(1.2f);
                    Keys.Stick = Vector2.zero;
                    Assert.That(Vector3.Distance(One.transform.position, Well), Is.LessThan(2.4f), "The way to the fourth pillar is shut");
                }
            }

            Assert.That(hand.Hand.IsOpen, Is.True);
            Assert.That(_isle.Loose, Is.EqualTo(3));
            yield return Until(() => _isle.IsDown, 9f, "The isle lies on the water");
            Assert.That(hand.Turns.Below, Is.EqualTo(-1), "And everybody is above again");
            Assert.That(One.GetComponentsInChildren<SkinnedMeshRenderer>().Any(part => part.gameObject.layer == CapitalLayers.OnlyMirrored), Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheWell_HasRoomForOne()
        {
            yield return Arrive();
            NobodyElse();
            var hand = The<CapitalHand>();
            Put(One, Well + Vector3.right * 3f);
            Put(Two, Well + Vector3.back * 3f);
            yield return WalkTo(Keys, One, Well);
            Assert.That(hand.Turns.Below, Is.EqualTo(0));

            // Only the first way is open in the water, and it is the northern one.
            yield return WalkTo(Keys, One, Well + Vector3.forward * 3f);
            Assert.That(hand.Turns.Below, Is.EqualTo(0), "Out of the well, one is still in the water");
            yield return WalkTo(Pad, Two, Well);
            Assert.That(hand.Turns.Below, Is.EqualTo(1), "The second goes in, and the first comes out");
            Put(One, Well + Vector3.back * 6f); // out of the way
            yield return WalkTo(Pad, Two, Well + Vector3.forward * 3f);
            yield return WalkTo(Pad, Two, Well);
            Assert.That(hand.Turns.Below, Is.EqualTo(1), "Whoever only passes through it stays down");
            yield return For(1.6f);
            Assert.That(hand.Turns.Below, Is.EqualTo(-1), "Whoever stays comes up");
        }

        // ---- The night walk ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator OverTheLake_TheWaterShowsSomebodyElse_AndTheNightPlays()
        {
            yield return Arrive();
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
            }

            yield return Until(() => _isle.IsDown, 9f, "The isle is down");
            yield return For(3f);
            var night = The<NightWalk>();
            Put(One, new Vector3(-20.6f, 0f, 146f));
            Put(Two, new Vector3(-19f, 0f, 146f));
            yield return For(1.5f);
            Assert.That(night.ShowsOther(0) && night.ShowsOther(1), Is.True);
            Assert.That(One.GetComponentsInChildren<SkinnedMeshRenderer>().All(part => part.gameObject.layer == CapitalLayers.NotMirrored), Is.True);
            Assert.That(night.Seen(0), Is.True);
            Assert.That(night.Seen(1), Is.False);
            Put(One, new Vector3(1f, 0f, 160f));
            Put(Two, new Vector3(2.4f, 0f, 160f));
            yield return For(1f);
            Assert.That(night.Seen(1), Is.True);
            Put(One, new Vector3(14.8f, 0f, 166f));
            Put(Two, new Vector3(16f, 0f, 166f));
            yield return For(1f);
            Assert.That(night.Seen(2), Is.True);
            Put(One, new Vector3(0f, 1f, 192f));
            Put(Two, new Vector3(1.4f, 1f, 192f));
            yield return For(1f);
            Assert.That(night.ShowsOther(0), Is.False, "In the hall one's reflection is one's own again");
            Assert.That(One.IsGrounded, Is.True);
        }

        // ---- The ways ------------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheWayOn_IsShutUntilEachRootHasLetGo()
        {
            yield return Arrive();
            NobodyElse();
            (Vector3 from, Vector3 to)[] ways =
            {
                (new Vector3(-29f, 13f, 54.7f), new Vector3(-22f, 13f, 54.7f)),
                (new Vector3(44.4f, 6.5f, 87.4f), new Vector3(39f, 5.6f, 93.6f)),
                (new Vector3(-0.4f, 0f, 130.6f), new Vector3(-3.4f, 0f, 137.4f)),
            };
            for (int i = 0; i < ways.Length; i++)
            {
                Vector3 way = ways[i].to - ways[i].from;
                bool Blocked() => Physics.RaycastAll(ways[i].from + Vector3.up * 1.2f, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    .Any(hit => hit.collider.name.StartsWith("Closed"));
                Assert.That(Blocked(), Is.True, $"Way {i} is shut");
                _isle.LoosenNext();
                yield return For(7f);
                Assert.That(Blocked(), Is.False, $"Way {i} is free");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverFallsIntoTheLake_ComesBackWithALittleLess()
        {
            yield return Arrive();
            NobodyElse();
            Put(One, West);
            Put(Two, East);
            yield return For(1f);
            Put(One, new Vector3(-48.4f, 14f, 62f));
            yield return Until(() => One.Life.Health.Current < 100f, 6f, "Down between the pans");
            yield return Until(() => One.transform.position.y > 9f && One.IsGrounded, 8f, "Back up");
            Assert.That(One.IsDead, Is.False);
            Assert.That(One.Life.Health.Current, Is.LessThan(100f));
        }

        // ---- The last choice ------------------------------------------------------------------------------------------------------

        IEnumerator AtTheChoice()
        {
            yield return Arrive();
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
            }

            yield return Until(() => _isle.IsDown, 9f, "The isle is down");
            Put(One, new Vector3(-1.5f, 2.2f, 222f));
            Put(Two, new Vector3(1.5f, 2.2f, 222f));
            yield return For(0.5f);
            The<CapitalChoice>().Open();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheSameSide_EndsItThere()
        {
            yield return AtTheChoice();
            var choice = The<CapitalChoice>();
            yield return WalkTo(Keys, One, choice.PlaceOf(Side.LetGo) + Vector3.left, 6f);
            yield return For(1f);
            Assert.That(choice.Choice.Share(0), Is.GreaterThan(0.4f));
            Assert.That(choice.Choice.IsMade, Is.False);
            yield return WalkTo(Pad, Two, choice.PlaceOf(Side.LetGo) + Vector3.right, 6f);
            yield return Until(() => choice.Choice.IsMade, 4f, "Both have chosen");
            Assert.That(choice.Choice.Ending, Is.EqualTo(Side.LetGo));
            yield return UntilReal(() => Echo.World.StageTravel.Showing == Echo.World.StageTravel.Part.Story, 8f, "The ending's pages");
            Assert.That(Object.FindAnyObjectByType<Echo.Story.StoryPagePlayer>(), Is.Not.Null);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DifferentSides_AreFoughtOut_AndTheLoserGetsUpAgain()
        {
            yield return AtTheChoice();
            var choice = The<CapitalChoice>();
            Assert.That(One.GetComponent<DuelBody>(), Is.Null);
            yield return WalkTo(Keys, One, choice.PlaceOf(Side.HoldOn), 6f);
            yield return WalkTo(Pad, Two, choice.PlaceOf(Side.LetGo), 6f);
            yield return Until(() => choice.IsDuel, 4f, "They want different things");
            Put(One, new Vector3(0f, 1f, 200f));
            Put(Two, new Vector3(0f, 1f, 201.4f));
            yield return For(0.3f);
            float whole = Two.Life.Health.Current, own = One.Life.Health.Current;
            yield return Strike(Keys, One, Two.transform.position, () => Two.Life.Health.Current < whole, 3f, "A blow lands on the partner");
            Assert.That(One.Life.Health.Current, Is.EqualTo(own), "And not on oneself");
            Two.Life.Health.Set(2f);
            int frame = 0;
            yield return Until(() =>
            {
                Vector3 way = Two.transform.position - One.transform.position;
                Turn(One, Two.transform.position);
                Keys.Stick = way.magnitude > 1.6f ? new Vector2(way.x, way.z).normalized : Vector2.zero;
                Keys.Held = frame++ % 8 < 4 && way.magnitude < 2f ? Act.Light : Act.None;
                return Two.IsDead;
            }, 8f, "Two goes down");
            Keys.Held = Act.None;
            Keys.Stick = Vector2.zero;
            yield return Frame();
            Assert.That(choice.Choice.Ending, Is.EqualTo(Side.HoldOn));
            yield return Until(() => !Two.IsDead, 4f, "And gets up again");
            Assert.That(choice.IsDuel, Is.False);
            yield return UntilReal(() => Echo.World.StageTravel.Showing == Echo.World.StageTravel.Part.Story, 8f, "The ending's pages");
        }

        /// <summary>For what goes on while the stage stands still.</summary>
        IEnumerator UntilReal(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float t = 0f; t < maxSeconds && !done(); t += Time.unscaledDeltaTime)
            {
                yield return Frame();
            }

            Assert.That(done(), Is.True, what);
        }
    }
}
