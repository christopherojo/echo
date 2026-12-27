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

        /// <summary>The camera is back from whatever it looked at, and everybody may walk again.</summary>
        protected IEnumerator Seen()
        {
            yield return For(0.1f);
            yield return Until(() => !_isle.Look.Holds, 16f, "The camera comes back");
            yield return Frame();
        }

        /// <summary>No guests, now or later.</summary>
        protected static void NobodyElse()
        {
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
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
            NobodyElse();
            Transform eye = Camera.main.transform;
            Assert.That(eye.forward.y, Is.LessThan(-0.3f));
            Put(One, new Vector3(-0.6f, 20.2f, 8f));
            Put(Two, new Vector3(0.8f, 20.2f, 8f));
            yield return For(0.2f);
            Vector3 stood = One.transform.position;
            Keys.Stick = Vector2.down;
            yield return Until(() => eye.forward.y > -0.1f, 5f, "It looks out over the lake");
            yield return Until(() =>
            {
                Assert.That(Vector3.Distance(One.transform.position, stood), Is.LessThan(0.3f), "Nobody walks while the camera is away");
                return !_isle.Look.Holds;
            }, 12f, "And comes back");
            Assert.That(eye.forward.y, Is.LessThan(-0.3f), "All the way, before they walk");
            yield return For(0.6f);
            Assert.That(One.transform.position.z, Is.LessThan(stood.z - 1f), "Then they do");
            Keys.Stick = Vector2.zero;
            yield return For(3f);
            Assert.That(eye.forward.y, Is.LessThan(-0.3f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator APress_EndsTheFirstLook_AndIsNoBlow()
        {
            yield return Arrive();
            NobodyElse();
            Transform eye = Camera.main.transform;
            Put(One, new Vector3(-0.6f, 20.2f, 8f));
            Put(Two, new Vector3(0.8f, 20.2f, 8f));
            yield return Until(() => _isle.Look.Holds, 2f, "It looks");
            yield return For(1.6f);
            Keys.Held = Act.Light;
            yield return For(0.1f);
            Keys.Held = Act.None;
            yield return Until(() => !_isle.Look.Holds, 1f, "Back at once");
            Assert.That(eye.forward.y, Is.LessThan(-0.3f));
            Assert.That(One.IsAttacking, Is.False);
            yield return For(1f);
            Assert.That(_isle.Look.Holds || _isle.Look.IsLooking, Is.False, "And the second look isn't shown either");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheBrokenEnd_CantBeWalkedOff()
        {
            yield return Arrive();
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                Put(One, new Vector3(i * 1.6f - 1.6f, 20.2f, 12.6f));
                Put(Two, new Vector3(0f, 20.2f, 8f));
                yield return Seen();
                Keys.Stick = Vector2.up;
                yield return For(1.6f);
                Keys.Stick = Vector2.zero;
                Assert.That(One.transform.position.z, Is.LessThan(15f));
                Assert.That(One.transform.position.y, Is.GreaterThan(19f), "Still on the bridge");
            }
        }

        // ---- Which way now ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator TheLights_LeadToTheNextJob_AndOnlyToThat()
        {
            yield return Arrive();
            NobodyElse();
            var ways = The<CapitalWays>();
            for (int i = 0; i < 3; i++)
            {
                yield return For(1.5f);
                Assert.That(ways.Leads, Is.EqualTo(i));
                for (int way = 0; way < 4; way++)
                {
                    Assert.That(ways.Light(way).Shown, way == i ? Is.GreaterThan(0.8f) : Is.EqualTo(0f), $"Way {way} after {i} roots");
                }

                _isle.LoosenNext();
            }

            yield return Until(() => _isle.IsDown, 12f, "The isle is down");
            yield return For(1.5f);
            Assert.That(ways.Light(3).Shown, Is.GreaterThan(0.8f), "Over the lake");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheLakesPeople_LookWhereThePlayersWouldLook()
        {
            yield return Arrive();
            Transform own = One.GetComponentInChildren<Animator>().transform;
            float turned = Mathf.DeltaAngle(One.transform.eulerAngles.y, own.eulerAngles.y);
            foreach (string name in new[] { "Bridge Runner", "Runner", "Visitor", "Sleeping Guard", "Pale One", "Other 0", "Other 1" })
            {
                Transform holder = name == "Bridge Runner" ? The<BridgeRunner>().transform.Find("Runner")
                    : The<NightWalk>().GetComponentsInChildren<NightFigure>(true).Single(one => one.name == name).transform;
                Transform model = holder.GetComponentInChildren<Animator>(true).transform;
                Assert.That(Mathf.DeltaAngle(holder.eulerAngles.y + turned, model.eulerAngles.y), Is.EqualTo(0f).Within(1f), name);
            }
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
            yield return Until(() => scales.Leads == 0, 2f, "Lights climb from the other pan to the first knot");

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

                yield return Seen();
                yield return WalkTo(hands, cutter, here);
                yield return For(4f);
            }

            Assert.That(scales.Rules.IsFree, Is.True);
            Assert.That(_isle.Loose, Is.EqualTo(1));
            yield return Until(() => _isle.Height < 24.01f, 9f, "The isle comes down a step");
            Assert.That(scales.Rules.Rise(0), Is.EqualTo(0f).Within(0.05f), "And the pans are level for good");
            Put(One, West);
            yield return WalkTo(Keys, One, East + Vector3.left * 2f, 6f);
            Assert.That(One.transform.position.y, Is.EqualTo(13f).Within(0.3f), "Over the bridge between the pans, and not round the square");

            // Only now: farther apart than the two may be, nobody gets.
            yield return WalkTo(Pad, Two, new Vector3(-22f, 13f, 54.6f), 6f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverWantsOffAPan_IsLetOff()
        {
            yield return Arrive();
            NobodyElse();
            var scales = The<CapitalScales>();
            Put(One, West + Vector3.back * 4f);
            Put(Two, West + Vector3.right * 2f);
            yield return Until(() => scales.Rules.Rise(1) > 1.95f, 6f, "Both on one pan: it has sunk");
            Vector3 way = new Vector3(-55.448f, 0f, 45.894f), out_ = new Vector3(0.55f, 0f, -0.84f);
            yield return WalkTo(Keys, One, way - out_ * 1.2f + Vector3.up * One.transform.position.y);
            Keys.Stick = new Vector2(out_.x, out_.z);
            yield return For(3f);
            Keys.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(44.5f), "Out over the quay");
            Assert.That(One.transform.position.y, Is.EqualTo(13f).Within(0.4f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ARootThatLetsGo_StrikesTheLake_WhileTheCameraLooks()
        {
            yield return Arrive();
            NobodyElse();
            var fall = The<RootFall>();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
                yield return Until(() => fall.HasStruck, 5f, $"Root {i} strikes");
                Assert.That(_isle.Look.IsLooking, Is.True);
                Assert.That(fall.Rings, Is.GreaterThan(0));
                yield return Seen();
                yield return For(3f);
            }

            yield return Until(() => fall.Rings == 0, 16f, "The lake lies still again");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AfterTheRoot_TheCameraGlidesToTheWay_AndDoesntCut()
        {
            Time.captureFramerate = 60;
            yield return Arrive();
            NobodyElse();
            Transform eye = Camera.main.transform;
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
                yield return Until(() => The<RootFall>().HasStruck, 6f, $"Root {i} strikes");
                Vector3 struck = eye.forward, was = eye.position;
                Quaternion turned = eye.rotation;
                float seen = 0f;
                yield return Until(() =>
                {
                    Assert.That(Vector3.Distance(eye.position, was), Is.LessThan(8f), "No jump");
                    Assert.That(Quaternion.Angle(eye.rotation, turned), Is.LessThan(9f), "No jump");
                    (was, turned) = (eye.position, eye.rotation);
                    seen += Vector3.Angle(struck, eye.forward) < 12f ? Time.deltaTime : 0f;
                    return !_isle.Look.Holds;
                }, 16f, "And back to them");
                Assert.That(seen, Is.GreaterThan(0.9f), "It lies there for a while before the camera leaves it");
                yield return For(1f);
            }

            Time.captureFramerate = 0;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheIsle_StrikesTheLake_Dips_AndThenLocks()
        {
            yield return Arrive();
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
            }

            yield return Until(() => _isle.HasLanded, 12f, "It strikes the water");
            Assert.That(_isle.IsDown, Is.False, "It still gives");
            Assert.That(The<RootFall>().Rings, Is.GreaterThan(0), "Rings run out over the lake");
            yield return Until(() => _isle.Height < -0.2f, 1.2f, "Under its own weight it goes deeper");
            yield return Until(() => _isle.IsDown, 3f, "And locks");
            Assert.That(_isle.Height, Is.Zero.Within(0.01f));
        }

        // ---- The guests ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryStretchHasItsEchoes_NeverMoreThanFourAtOnce_AndTheyAreGoneWithTheirRoot()
        {
            yield return Arrive();
            var dress = The<EchoDress>();
            GuardPost Post(string name) => Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(one => one.name == $"{name} Guard");
            IEnumerator Meet(string name, Vector3 near)
            {
                GuardPost post = Post(name);
                Put(One, near);
                Put(Two, near + Vector3.right * 0.8f);
                yield return Until(() => post.Arrived, 3f, name);
                yield return Frame();
                Assert.That(post.Alive.Count, Is.InRange(3, 4), name);
                Assert.That(post.Alive.Select(one => one.name).Distinct().Count(), Is.InRange(2, 3), $"{name}: a mixture, but one can still read it");
                Assert.That(post.Alive.All(dress.IsDressed), Is.True, $"{name}: drawn as echoes");
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
            }

            yield return Meet("Forecourt", new Vector3(-1f, 20.2f, -8f));
            Post("Forecourt").enabled = false; // Nobody beats them here, and the next group would wait for that.
            yield return Meet("Way Down", new Vector3(-16f, 19.2f, -4.2f));
            yield return Meet("Terrace", new Vector3(-48f, 13.2f, 24f));
            yield return Meet("Scales", new Vector3(-37.4f, 13.2f, 52f));
            foreach ((string gone, string next, Vector3 near) in new[]
            {
                ("Scales", "King's Square", new Vector3(2f, 12.2f, 48f)), ("Round Bridge", "Shore", new Vector3(32.8f, 4.6f, 101.4f)), ("Hand", "Lake", new Vector3(-4f, 0.2f, 134f)),
            })
            {
                Assert.That(Post(next).isActiveAndEnabled, Is.False, $"{next}: not while the way there is shut");
                _isle.LoosenNext();
                yield return For(0.2f);
                Assert.That(Post(gone).Alive.Any(one => one != null), Is.False, $"{gone}: nobody is struck while they look");
                yield return Seen();
                yield return Meet(next, near);
            }

            Assert.That(dress.Materials, Is.LessThan(120));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ForTwo_ASecondGroupOfOtherRegions_ComesWhenTheFirstIsBeaten_NeverMoreThanFive([Values("Terrace", "Shore", "Lake")] string place)
        {
            yield return Arrive();
            var dress = The<EchoDress>();
            GuardPost Post(string name) => Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(one => one.name == $"{name} Guard");
            int Standing() => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Count(one => !one.IsDead && !one.IsPendingArrival);
            GuardPost first = Post(place), second = Post($"{place} Second");
            // As it is when one comes there: the roots before it have let go, and whoever stood at them is gone.
            for (int i = 0; i < (place == "Lake" ? 3 : place == "Shore" ? 2 : 0); i++)
            {
                _isle.LoosenNext();
                yield return For(0.2f);
                yield return Seen();
            }

            yield return Until(() => first.isActiveAndEnabled, 3f, "The way there is open");
            Vector3 near = place == "Terrace" ? new Vector3(-48f, 13.2f, 27f) : place == "Shore" ? new Vector3(28f, 2.6f, 106.4f) : new Vector3(-6f, 0.2f, 136.4f);
            Put(One, near);
            Put(Two, near + Vector3.right * 0.8f);
            yield return Until(() => first.Arrived, 3f, "The first are there");
            yield return Frame();
            string[] before = first.Alive.Select(one => one.name).ToArray();
            int most = 0;
            yield return Until(() =>
            {
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
                foreach (Enemy guest in first.Alive.Where(one => one != null).ToArray())
                {
                    Object.Destroy(guest.gameObject);
                }

                // Nobody stands where they rise.
                Put(One, near);
                Put(Two, near + Vector3.right * 0.8f);
                most = Mathf.Max(most, Standing());
                return second.Alive.Count > 0;
            }, 12f, "The second come");
            Assert.That(Mathf.Max(most, Standing()), Is.LessThanOrEqualTo(5));
            Assert.That(second.Alive.Count, Is.EqualTo(3));
            Assert.That(second.Alive.Select(dress.RegionOf).Distinct().Count(), Is.EqualTo(3), "One of each of three regions");
            Assert.That(second.Alive.All(one => dress.RegionOf(one) >= 0), Is.True);
            Assert.That(second.Alive.Select(one => one.name).Intersect(before), Is.Empty, "Others than before");
        }

        // ---- The runner ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(480000)]
        public IEnumerator TheRunner_TurnsOnThem_AndBlowForBlowTheRootGetsFree()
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

            float Angle(PlayerController player) => Mathf.Atan2(player.transform.position.z - middle.z, player.transform.position.x - middle.x) * Mathf.Rad2Deg;
            Vector2 Round(PlayerController player, float way)
            {
                Vector3 off = player.transform.position - middle;
                off.y = 0f;
                Vector3 along = Vector3.Cross(off.normalized, Vector3.up) * way; // + grows the angle
                Vector3 go = along + off.normalized * (12.2f - off.magnitude) * 0.6f;
                return new Vector2(go.x, go.z).normalized;
            }


            // It doesn't only run: it turns on whoever comes after it, and when its blow meets nobody it stands open.
            bool turned = false;
            int blows = 0;
            yield return Until(() =>
            {
                RunnerState state = runner.Chase.State;
                turned |= state == RunnerState.Draws;
                bool near = Vector3.Distance(One.transform.position, runner.At) < 2.2f;
                if (near)
                {
                    Turn(One, runner.At);
                }

                // Out of its blow, away from it: a roll towards it ends in it, and then it doesn't stand open.
                float past = runner.Chase.Along(Angle(One)) < 0f ? 1f : -1f;
                Keys.Stick = state == RunnerState.Lunges ? Round(One, -past) : near || state == RunnerState.Draws ? Vector2.zero : Round(One, past);
                Keys.Held = state == RunnerState.Lunges ? Act.Roll : near && runner.Chase.CanBeCaught && blows++ % 8 < 4 ? Act.Light : Act.None;
                One.Life.Health.Restore();
                Two.Life.Health.Restore(); // who only stands there all the while
                return runner.Chase.Coils < 3;
            }, 120f, "Caught after it has missed");
            Keys.Held = Act.None;
            Assert.That(turned, Is.True);

            // From both sides: one goes one way round, the other one the other way.
            int frame = 0;
            yield return Until(() =>
            {
                foreach ((TestControls hands, PlayerController player, float way) in new[] { (Keys, One, 1f), (Pad, Two, -1f) })
                {
                    bool near = Vector3.Distance(player.transform.position, runner.At) < 2.6f;
                    bool strikes = runner.Chase.State == RunnerState.Draws || runner.Chase.State == RunnerState.Lunges;
                    if (near || strikes)
                    {
                        Turn(player, runner.At);
                    }

                    hands.Stick = near || strikes ? Vector2.zero
                        : Round(player, runner.Chase.State != RunnerState.Open ? way : runner.Chase.Along(Angle(player)) < 0f ? 1f : -1f);
                    hands.Held = runner.Chase.State == RunnerState.Lunges ? Act.Parry : near && runner.Chase.CanBeCaught && frame % 8 < 4 ? Act.Light : Act.None;
                    player.Life.Health.Restore();
                }

                frame++;
                return runner.Chase.State == RunnerState.Held;
            }, 180f, "All of its coils, between the two");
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
            yield return Seen();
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
            yield return Until(() => _isle.IsDown, 12f, "The isle lies on the water");
            Assert.That(hand.Turns.Below, Is.EqualTo(-1), "And everybody is above again");
            Assert.That(One.GetComponentsInChildren<SkinnedMeshRenderer>().Any(part => part.gameObject.layer == CapitalLayers.OnlyMirrored), Is.False);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EachRing_CallsOthers_AndTheNextPillarIsDarkUntilTheyAreBeaten()
        {
            yield return Arrive();
            NobodyElse();
            _isle.LoosenNext();
            _isle.LoosenNext();
            yield return For(7f);
            yield return Seen();
            var hand = The<CapitalHand>();
            GuardPost Post(string name) => Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(one => one.name == $"{name} Guard");
            foreach (string name in new[] { "Hand", "Hand Second", "Hand Third", "Hand Fourth", "Hand Fifth" })
            {
                Assert.That(Post(name), Is.Not.Null);
            }

            GuardPost second = Post("Hand Second");
            second.enabled = true;
            Vector3 pillar = hand.PillarAt(0), ring = hand.RingAt(0), away = Well + Vector3.back * 6f;
            Put(Two, ring + (Well - ring).normalized * 1.8f);
            Put(One, Well + Vector3.right * 4f);
            yield return Seen(); // the camera looks into the water once, and nobody walks meanwhile
            Assert.That(second.Alive.Count, Is.Zero, "Not before the first ring is broken");
            yield return WalkTo(Keys, One, Well);
            yield return WalkTo(Keys, One, pillar + (Well - pillar).normalized * 1.7f);
            yield return Strike(Keys, One, pillar, () => hand.Hand.PillarLeft == 0, 8f, "The pillar falls");
            yield return Until(() => hand.Hand.IsBare(0), 4f, "The finger lets go");
            yield return For(0.6f);
            Put(Two, ring + (Well - ring).normalized * 1.8f);
            yield return Strike(Pad, Two, ring, () => hand.Hand.Turn == 1, 8f, "The ring breaks");
            Assert.That(hand.IsGuarded, Is.True);
            yield return Until(() =>
            {
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
                return second.Arrived;
            }, 9f, "Others come for it");
            Assert.That(second.Alive.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(second.Alive.Select(one => one.name).Distinct().Count(), Is.GreaterThan(1), "A mixture");
            Assert.That(hand.IsGuarded, Is.True, "The next pillar waits for that");
            yield return Until(() =>
            {
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
                Put(One, away);
                Put(Two, away + Vector3.right);
                foreach (Enemy guest in second.Alive.Where(one => one != null).ToArray())
                {
                    Object.Destroy(guest.gameObject);
                }

                return !hand.IsGuarded;
            }, 15f, "They are beaten, and it goes on");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator InTheWater_OnesOutlineStaysAbove_AndAJumpingStrikeBreaksOut()
        {
            yield return Arrive();
            NobodyElse();
            _isle.LoosenNext();
            _isle.LoosenNext();
            yield return For(7f);
            var hand = The<CapitalHand>();
            Put(One, Well + Vector3.right * 4f);
            Put(Two, Well + Vector3.back * 5f);
            yield return For(1.5f);
            Assert.That(hand.WellShines, Is.GreaterThan(0.8f), "Here");
            Assert.That(hand.PartShines, Is.EqualTo(0f));
            Assert.That(hand.ShowsOutline(0), Is.False);

            yield return Seen();
            yield return WalkTo(Keys, One, Well);
            yield return WalkTo(Keys, One, Well + Vector3.forward * 4f);
            yield return For(1.5f);
            Assert.That(hand.Turns.Below, Is.EqualTo(0));
            Assert.That(hand.ShowsOutline(0), Is.True, "Nobody only vanishes");
            Assert.That(hand.WellShines, Is.EqualTo(0f));
            Assert.That(hand.PartShines, Is.GreaterThan(0.8f), "Now over the pillar");
            Assert.That(Vector3.Distance(hand.PartShown, hand.PillarAt(0)), Is.LessThan(0.5f));

            for (float t = 0f; t < 2f && hand.Turns.Below == 0; t += Time.deltaTime)
            {
                Keys.Held = t < 0.08f ? Act.Jump : t > 0.24f && t < 0.32f ? Act.Heavy : Act.None;
                yield return Frame();
            }

            Keys.Held = Act.None;
            Assert.That(hand.Turns.Below, Is.EqualTo(-1), "Up through the water");
            yield return For(1.2f);
            Assert.That(hand.ShowsOutline(0), Is.False);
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
            yield return Seen();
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
            yield return Until(() => hand.Turns.Below < 0, 4f, $"Whoever stays comes up; {(Two.transform.position - Well).magnitude:F1} m from the middle, dead {Two.IsDead}");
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

            yield return Until(() => _isle.IsDown, 12f, "The isle is down");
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
        public IEnumerator WhoeverFallsIntoTheLake_LiesAtTheCheckpoint_UntilHelpedUp()
        {
            yield return Arrive();
            NobodyElse();
            Put(One, West);
            Put(Two, East);
            yield return For(1f);
            Put(One, new Vector3(-48.4f, 14f, 62f));
            yield return Until(() => One.Life.Health.Current < 100f, 6f, "Down between the pans");
            yield return Until(() => One.IsDead && One.LiesAtCheckpoint, 4f, "Out of the water, and down");
            Put(Two, One.transform.position + Vector3.right * 1.2f + Vector3.up * 0.1f);
            yield return Until(() => !One.IsDead, 8f, "Helped up");
        }
    }
}
