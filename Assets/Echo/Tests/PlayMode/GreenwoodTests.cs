using System.Collections;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Greenwood's settlement road (D60) on its one land (D51), walked and fought with the players' own devices, alone and
    /// together: over the ridge, both ways up, every edge, the checkpoints, the barred gate and the woodcutter's echo. What
    /// lies behind the gate: <see cref="GreenwoodUpperTests"/>.
    /// </summary>
    public class GreenwoodTests : HandsOnTests
    {
        Woodcutter _cutter;
        Caption _words;
        MeshCollider _land;
        MeshCollider _edge;

        // The middle of the road, x and z, as in Art/Blender/Claude/Greenwood/land.py.
        static readonly Vector2[] OverTheRidge = { P(-16f, -21f), P(-15.4f, -17.5f), P(-12.4f, -12f), P(-7.6f, -8.2f), P(-1.4f, -7.2f), P(4.8f, -5.2f), P(10f, -2f), P(12f, 2.2f), P(9.2f, 5.6f), P(4.6f, 7.4f), P(0f, 9f), P(0f, 13f), P(0f, 17.6f) };
        static readonly Vector2[] MainRise = { P(-1.6f, 26f), P(-3.6f, 30f), P(-3.4f, 34f), P(-1.5f, 38f) };
        static readonly Vector2[] MillRoad = { P(5.6f, 20.2f), P(10.6f, 20.2f), P(16.4f, 20.4f), P(18.2f, 24.6f), P(18.6f, 29.6f), P(17.6f, 34.8f), P(15.6f, 39.8f), P(13.4f, 43.5f), P(9.2f, 43.6f), P(5f, 43.7f) };
        static readonly Vector2[] ToTheGate = { P(.2f, 49f), P(.9f, 52.6f), P(2.4f, 57f), P(3f, 60.6f) };

        static Vector2 P(float x, float z) => new Vector2(x, z);

        /// <summary>What people stand on here: the ground, or what bridges it.</summary>
        static RaycastHit Floor(Vector2 p)
        {
            RaycastHit top = default;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, 40f, p.y), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                bool somebody = hit.collider is CharacterController || hit.collider.GetComponentInParent<Woodcutter>() != null;
                top = somebody || top.collider != null && top.point.y > hit.point.y ? top : hit;
            }

            Assert.That(top.collider, Is.Not.Null, $"Ground at {p}");
            return top;
        }

        static Vector3 At(Vector2 p) => Floor(p).point;

        static Vector3 At(float x, float z) => At(P(x, z));

        /// <summary>Half way up both roads he is not in the way yet; here he sees whoever comes.</summary>
        static readonly Vector2 BeforeHim = P(-3.6f, 41.6f);

        /// <summary>At his back while he works, a sword's length away.</summary>
        static readonly Vector2 BehindHim = P(-1.35f, 47.75f);

        static readonly Vector2 Gate = P(3.05f, 62.6f);

        IEnumerator Load()
        {
            yield return Load(SceneNames.Greenwood);
            MoveDoorsInTheWay.Open();
            _cutter = GameObject.Find("Woodcutter").GetComponent<Woodcutter>();
            foreach (Caption caption in Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                _words = caption.name == "Greenwood Message" ? caption : _words;
            }

            // Who else lives by the road is not what is tried here.
            foreach (GuardPost guards in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                Object.Destroy(guards.gameObject);
            }

            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                Object.Destroy(enemy.gameObject);
            }

            foreach (MeshCollider mesh in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                _land = mesh.sharedMesh.name.Contains("GD_Land") ? mesh : _land;
                _edge = mesh.sharedMesh.name.Contains("GD_Edge") ? mesh : _edge;
            }

            Assert.That(_land != null && _edge != null, Is.True, "The land and its edge");
            yield return For(0.2f);
        }

        IEnumerator Walk(TestControls hands, PlayerController player, params Vector2[] route)
        {
            foreach (Vector2 place in route)
            {
                yield return WalkTo(hands, player, new Vector3(place.x, 0f, place.y));
            }
        }

        /// <summary>Whether somebody got out over the edge between two places: it was crossed an odd number of times.</summary>
        bool Out(Vector3 from, Vector3 to)
        {
            int crossed = 0;
            from.y = to.y = (from.y + to.y) * 0.5f + 0.4f;
            Vector3 way = (to - from).normalized;
            while (_edge.Raycast(new Ray(from, way), out RaycastHit hit, (to - from).magnitude) && crossed < 20)
            {
                crossed++;
                from = hit.point + way * 0.01f;
            }

            return crossed % 2 == 1;
        }

        /// <summary>Turns a player toward the woodcutter without going there.</summary>
        IEnumerator Face(TestControls hands, PlayerController player)
        {
            Vector3 way = _cutter.transform.position - player.transform.position;
            way.y = 0f;
            hands.Stick = new Vector2(way.x, way.z).normalized * (ReferenceEquals(hands, Pad) ? 0.25f : 1f);

            // The keyboard only knows eight ways.
            for (float t = 0f; t < 0.3f && Vector3.Angle(player.transform.forward, way) > 24f; t += Time.deltaTime)
            {
                yield return Frame();
            }

            hands.Stick = Vector2.zero;
            yield return Frame();
        }

        /// <summary>Puts a player before him and waits until he has come and draws back at them; they face him.</summary>
        IEnumerator DrawnAt(TestControls hands, PlayerController player)
        {
            Put(player, At(BeforeHim));
            yield return Until(() => _cutter.Brain.Hunting, 8f, "He has seen them");
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Stroke && _cutter.Brain.TargetId >= 0, 8f, "He draws back");
            yield return Face(hands, player);
        }

        IEnumerator AtWork()
        {
            Put(One, At(-1.5f, 38f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 6f, "He works at his stump");
            Assert.That(_cutter.Brain.Hunting, Is.False);
        }

        static Timber Bar => Object.FindAnyObjectByType<TimberGate>().GetComponent<Timber>();

        static bool OnScreen(Vector3 place)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(place);
            return view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        }

        static bool OnScreen(PlayerController player)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
            return view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        }

        // ---- The road ---------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator Road_OverTheRidge_ToTheLogCourt_UpTheMainRise_ToTheShutGate()
        {
            yield return Load();
            yield return Walk(Keys, One, OverTheRidge);
            Assert.That(One.transform.position.y, Is.EqualTo(0f).Within(0.3f), "Seven metres lower.");
            yield return Walk(Keys, One, P(0.4f, 21f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(-1), "No checkpoint before the stump court.");
            yield return Walk(Keys, One, MainRise);
            Assert.That(One.transform.position.y, Is.EqualTo(3.2f).Within(0.3f), "The stump court's height.");
            _cutter.gameObject.SetActive(false);
            yield return Walk(Keys, One, P(1.6f, 41f), P(2.4f, 45.5f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1), "The stump court.");
            yield return Walk(Keys, One, ToTheGate);
            Assert.That(_words.Shown, Is.Empty, "Nobody explains the gate.");

            Keys.Stick = Vector2.up;
            yield return For(0.8f);
            Assert.That(One.transform.position.z, Is.LessThan(Gate.y), "The gate is shut.");
            yield return Walk(Keys, One, P(1.4f, 55f));
            Assert.That(_words.Shown, Is.Empty);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Road_ByTheMill_LeadsPastTheTurningWheel_OverTheFelledTrunk_AndBackDownTheMainRise()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            Put(One, At(0.2f, 7.4f));
            yield return For(0.1f);
            Put(One, At(0.6f, 21f));
            var wheel = Object.FindAnyObjectByType<Waterwheel>();
            Quaternion before = wheel.transform.rotation;
            yield return Walk(Keys, One, MillRoad[0], MillRoad[1]);
            Assert.That(OnScreen(wheel.transform.position), Is.True);
            yield return Walk(Keys, One, MillRoad);
            Assert.That(wheel.Turned, Is.GreaterThan(20f));
            Assert.That(Quaternion.Angle(before, wheel.transform.rotation), Is.GreaterThan(20f));
            Assert.That(One.transform.position.y, Is.EqualTo(3.2f).Within(0.3f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(-1));
            yield return Walk(Keys, One, P(1.6f, 41.4f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1), "The same checkpoint as up the main rise.");
            yield return Walk(Keys, One, MainRise[3], MainRise[2], MainRise[1], MainRise[0]);
            Assert.That(One.transform.position.y, Is.EqualTo(0f).Within(0.3f));
        }

        /// <summary>D51: the goal shows from far off, goes behind the land, and shows again nearer.</summary>
        [UnityTest]
        public IEnumerator Road_TheGateIsSeenFromTheRidge_LostInTheValley_AndSeenAgainFromTheStumpCourt()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            Vector3 gate = At(Gate.x, Gate.y - 1.5f) + Vector3.up * 2.5f;
            var lookout = Object.FindAnyObjectByType<LookoutFraming>();
            Assert.That(OnScreen(gate), Is.False, "Not from the very start.");
            Put(One, At(-7.6f, -8.2f));
            yield return Until(() => lookout.Open >= 1f, 4f, "The picture opens");
            yield return For(1.5f);
            Assert.That(OnScreen(gate), Is.True, "From the ridge.");
            Assert.That(OnScreen(One.transform.position), Is.True);
            Put(One, At(0f, 21f));
            yield return Until(() => lookout.Open <= 0f, 4f, "It closes again");
            yield return For(1.5f);
            Assert.That(OnScreen(gate), Is.False, "Not from the log court.");
            Put(One, At(0f, 44f));
            yield return For(1.5f);
            Assert.That(OnScreen(gate), Is.True, "From the stump court.");
        }

        /// <summary>D51: people stand on the land's own mesh. Only the gorge is crossed on something man-made, from one end of its boards to the other: no land comes up through them.</summary>
        [UnityTest]
        public IEnumerator Road_IsSolidGroundOfTheLandItself()
        {
            yield return Load();
            foreach (Vector2[] stretch in new[] { OverTheRidge, MainRise, MillRoad, ToTheGate })
            {
                foreach (Vector2 place in stretch)
                {
                    bool overTheGorge = Mathf.Abs(place.x) < 2f && place.y > 8.96f && place.y < 17.04f || place.x > 6.6f && place.x < 14.6f && place.y > 18f && place.y < 22.4f || place.x > 5.2f && place.x < 13.2f && place.y > 42f && place.y < 45f;
                    Collider floor = Floor(place).collider;
                    Assert.That(floor == _land, Is.EqualTo(!overTheGorge), $"{place}: {floor.name}");
                }
            }
        }

        /// <summary>Runs, then jumps, at the edge on both sides of the whole road. Nobody gets out or falls.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Road_NoEdgeLetsAnybodyOut()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            foreach (Vector2[] stretch in new[] { OverTheRidge, MainRise, MillRoad, ToTheGate })
            {
                for (int i = 0; i < stretch.Length; i++)
                {
                    Vector2 along = (stretch[Mathf.Min(i + 1, stretch.Length - 1)] - stretch[Mathf.Max(i - 1, 0)]).normalized;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 place = At(stretch[i]);
                        Put(One, place);
                        Keys.Stick = new Vector2(along.y, -along.x) * side;
                        yield return For(0.3f);
                        Keys.Held = Act.Jump;
                        yield return For(0.2f);
                        Keys.Held = Act.None;
                        yield return For(0.55f);
                        Keys.Stick = Vector2.zero;
                        yield return Frame();
                        Vector3 now = One.transform.position;
                        Assert.That(Out(place, now), Is.False, $"Out over the edge from {place}, side {side}: {now}");
                        Assert.That(now.y, Is.GreaterThan(place.y - 2f), $"Fell from {place}, side {side}: {now}");
                    }
                }
            }

            // And the two ends.
            Put(One, At(OverTheRidge[0]));
            Keys.Stick = Vector2.down;
            yield return For(1.5f);
            Keys.Stick = Vector2.zero;
            Assert.That(Out(At(OverTheRidge[0]), One.transform.position), Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Road_Together_OneTakesTheMainRise_OneTheMill_BothStayInThePicture_AndMeet()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            yield return Join();
            Put(One, At(-1f, 24f));
            Put(Two, At(4.4f, 20.2f));
            yield return For(0.3f);
            var rise = new List<Vector2>(MainRise) { P(0f, 41f) };
            int a = 0, b = 0;
            for (float t = 0f; t < 20f && (a < rise.Count || b < MillRoad.Length); t += Time.deltaTime)
            {
                Steer(Keys, One, rise, ref a);
                Steer(Pad, Two, MillRoad, ref b);
                yield return Frame();
                Assert.That(OnScreen(One.transform.position) && OnScreen(Two.transform.position), Is.True, $"In the picture: {One.transform.position} and {Two.transform.position}");
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(a == rise.Count && b == MillRoad.Length, Is.True, $"Both at the top: {One.transform.position} and {Two.transform.position}");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1));
        }

        static void Steer(TestControls hands, PlayerController player, IReadOnlyList<Vector2> route, ref int next)
        {
            var now = new Vector2(player.transform.position.x, player.transform.position.z);
            if (next < route.Count && (route[next] - now).magnitude < 0.6f)
            {
                next++;
            }

            hands.Stick = next < route.Count ? (route[next] - now).normalized : Vector2.zero;
        }

        /// <summary>The bridges' rails hold whoever walks into them, from end to end.</summary>
        [UnityTest]
        public IEnumerator TheBridgesRails_HoldWhoeverWalksIntoThem()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            foreach ((Vector2 middle, Vector2 along, float half) in new[] { (P(0f, 13f), Vector2.up, 2f), (P(10.6f, 20.2f), Vector2.right, 2f), (P(9.2f, 43.6f), Vector2.right, 1.4f) })
            {
                var across = new Vector2(along.y, -along.x);
                foreach (float end in new[] { -3.4f, 0f, 3.4f })
                {
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 from = middle + along * end;
                        Put(One, At(from));
                        Keys.Stick = across * side;
                        yield return For(0.7f);
                        Keys.Stick = Vector2.zero;
                        yield return Frame();
                        Vector3 now = One.transform.position;
                        float out_ = Vector2.Dot(P(now.x, now.z) - from, across) * side;
                        Assert.That(out_, Is.GreaterThan(half - 1f).And.LessThan(half - 0.1f), $"From {from}, side {side}: {now}");
                    }
                }
            }
        }

        // ---- The woodcutter ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Woodcutter_SeesWhoeverComesUpTheMainRise_ComesAtThem_AndHitsWhoeverStaysPut()
        {
            yield return Load();
            yield return AtWork();
            Vector3 home = _cutter.transform.position;
            yield return Walk(Keys, One, P(-1.6f, 41.4f));
            yield return Until(() => _cutter.Brain.Hunting, 1f, "He has seen them");
            yield return Until(() => _cutter.HitsDealt == 1, 6f, "He comes and strikes");
            Assert.That((_cutter.transform.position - home).magnitude, Is.GreaterThan(1.5f));
            Assert.That(One.Life.Health.Current, Is.EqualTo(100f - _cutter.Config.Damage).Within(0.1f));
            Assert.That(One.IsDead, Is.False);
        }

        /// <summary>He is at it before anybody comes near, and gets through log after log; the gate's bar takes none of that.</summary>
        [UnityTest]
        public IEnumerator Woodcutter_IsAtWork_BeforeAnybodyComes()
        {
            yield return Load();
            Put(One, At(0.4f, 6f));
            var log = Object.FindAnyObjectByType<StumpLog>();
            yield return Until(() => _cutter.Swings >= 1, 6f, "He works");
            yield return Until(() => log.Done >= 1, 12f, "And cuts the log on his stump through");
            Assert.That(_cutter.Brain.Hunting, Is.False);
            Assert.That(_cutter.HitsDealt, Is.Zero);
            Assert.That(Bar.Cuts, Is.Zero);
        }

        /// <summary>A sword on the bar rings and does nothing else.</summary>
        [UnityTest]
        public IEnumerator Bar_RingsUnderASword_AndTakesNothing()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            int rang = 0;
            Bar.Rang += () => rang++;
            Put(One, At(3.05f, 61.4f));
            Keys.Stick = Vector2.up;
            yield return For(0.15f);
            Keys.Stick = Vector2.zero;
            yield return Do(Keys, Act.Light, () => rang > 0, "It rings");
            Assert.That(Bar.Cuts, Is.Zero);
        }

        /// <summary>Two have to bring him to either half of it.</summary>
        [UnityTest]
        public IEnumerator Bar_Together_TakesAStrokeOnEitherSide()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            yield return Join();
            Vector3 at = Bar.transform.position;
            Bar.Chop(at, at + Vector3.left * 1.5f);
            Bar.Chop(at, at + Vector3.left * 1.5f);
            Assert.That((Bar.CutsOn(0), Bar.CutsOn(1), Bar.IsFelled), Is.EqualTo((1, 0, false)));
            Bar.Chop(at, at + Vector3.right * 1.5f);
            Assert.That(Bar.IsFelled, Is.True);
        }

        /// <summary>What the mill road is for: it ends at his back.</summary>
        [UnityTest]
        public IEnumerator Woodcutter_FromTheMillRoad_ComesAnUnseenBlow_ThatOpensHim()
        {
            yield return Load();
            Put(One, At(15.6f, 39.8f));
            yield return Walk(Keys, One, P(13.4f, 43.5f), P(9.2f, 43.6f), P(5f, 43.8f), P(-0.7f, 48.6f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone || _cutter.Brain.Phase == WoodcutterPhase.Stroke, 2f, "He works");
            Assert.That(_cutter.Brain.Hunting, Is.False, "He hasn't seen them.");
            Vector3 to = _cutter.transform.position - One.transform.position;
            Keys.Stick = new Vector2(to.x, to.z).normalized;
            yield return Until(() => (_cutter.transform.position - One.transform.position).magnitude < 1.8f, 1f, "Up to him");
            Keys.Stick = Vector2.zero;
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "A heavy blow in his back");
            yield return Until(() => _cutter.Health.Fraction < 1f, 1.2f, "It lands");
            Assert.That(_cutter.Brain.Surprises, Is.EqualTo(1));
            Assert.That(_cutter.Brain.Phase, Is.EqualTo(WoodcutterPhase.Broken));
            yield return For(_cutter.Config.BrokenTime * 0.8f);
            Assert.That(One.Life.Health.Current, Is.EqualTo(100f));
        }

        /// <summary>D49, in the real court: standing still is no answer anywhere, not on his stump and not in a corner.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator Woodcutter_NoCornerOfTheCourtIsSafe()
        {
            yield return Load();
            yield return AtWork();
            foreach (Vector2 spot in new[] { P(-6.6f, 43.4f), P(-3.5f, 45.1f), P(-4.4f, 48.4f), P(1.8f, 48.6f), P(5f, 43.4f), P(3.6f, 40f), P(-3.6f, 39.4f), P(-1.4f, 38.2f) })
            {
                One.Life.Health.Restore();
                int before = _cutter.HitsDealt;
                Put(One, At(spot));
                for (float t = 0f; t < 14f && _cutter.HitsDealt == before; t += Time.deltaTime)
                {
                    yield return Frame();
                }

                Assert.That(_cutter.HitsDealt, Is.EqualTo(before + 1), $"Standing still at {spot}; he is at {_cutter.transform.position}, {_cutter.Brain.Phase}");
            }
        }

        [UnityTest]
        public IEnumerator Woodcutter_WhenEverybodyHasGone_GoesBackToWork_WholeAgain()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            _cutter.ReceiveHit(new HitInfo(40f, AttackKind.Light, 0, Vector3.left, 0f));
            Put(One, At(15.6f, 39.8f));
            yield return Until(() => _cutter.Brain.Returns == 1, 12f, "Back at his stump");
            yield return Frame();
            Assert.That(_cutter.Health.Fraction, Is.EqualTo(1f));
            Assert.That(_cutter.Brain.Hunting, Is.False);
        }

        [UnityTest]
        public IEnumerator Woodcutter_DrawsBackInPlainSight_AndGettingAwayIsEnough()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            yield return For(0.35f); // a person needs a moment
            Vector3 away = One.transform.position - _cutter.transform.position;
            away.y = 0f;
            Vector3 clear = One.transform.position + away.normalized * 2.6f;
            yield return Walk(Keys, One, P(clear.x, clear.z));
            yield return Until(() => _cutter.Glint.gameObject.activeSelf || !_cutter.Brain.Warning, 1f, "The gold glint says when");
            yield return Until(() => !_cutter.Brain.Warning, 1.5f, "It has gone round");
            Assert.That(_cutter.HitsDealt, Is.Zero);
            Assert.That(_cutter.ChipsThrown, Is.GreaterThan(5), "Chips fly along the blade's way.");
        }

        [UnityTest]
        public IEnumerator Woodcutter_AParryBreaksHisLoop_AndThenAHeavyBlowLands()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            yield return Until(() => _cutter.Brain.TimeToBlow < 0.12f, 1.5f, "About to land");
            Keys.Held = Act.Parry;
            yield return Until(() => _cutter.HitsDealt == 1, 0.6f, "It lands");
            Keys.Held = Act.None;
            Assert.That(One.Life.Health.Current, Is.EqualTo(100f));
            Assert.That(_cutter.Brain.Phase, Is.EqualTo(WoodcutterPhase.Broken));

            yield return Until(() => !One.Parry.IsBusy && !One.IsStunned, 1f, "Free");
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "A heavy blow");
            yield return Until(() => _cutter.Health.Current < _cutter.Config.MaxHealth, 1.2f, "It lands");
            Assert.That(_cutter.Brain.Answers, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Woodcutter_CatchesAHeavyBlowWhileHisAxeIsUp_AndAnswersIt()
        {
            yield return Load();
            Put(One, At(BeforeHim));
            yield return Until(() => _cutter.Brain.Hunting && (_cutter.transform.position - One.transform.position).magnitude < 2.2f, 8f, "He comes, his axe up");
            yield return Face(Keys, One);
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "A heavy blow");
            yield return Until(() => _cutter.Brain.Answers == 1, 1.2f, "He catches it");
            Assert.That(_cutter.Health.Fraction, Is.EqualTo(1f));
            yield return Until(() => _cutter.HitsDealt == 1, 0.6f, "And swings back before they are free");
            Assert.That(One.Life.Health.Current, Is.LessThan(100f));
        }

        /// <summary>What the owner asked for (D48): the jumping heavy alone, again and again, is no answer to him. Not even when it starts at his back.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Woodcutter_TheJumpingHeavyAgainAndAgain_LosesToHim([Values(false, true)] bool unseen)
        {
            yield return Load();
            yield return AtWork();
            Put(One, At(unseen ? BehindHim : BeforeHim));
            int blows = 0;
            float time = 0f;
            while (!One.IsDead && !_cutter.IsAtRest && time < 40f)
            {
                // Back beside him if thrown away, then up and down on him as fast as the controls allow.
                Vector3 way = _cutter.transform.position - One.transform.position;
                way.y = 0f;
                bool free = One.IsGrounded && !One.IsAttacking && !One.IsStunned;
                Keys.Stick = free && way.magnitude > 1.5f ? new Vector2(way.x, way.z).normalized : Vector2.zero;
                if (free && way.magnitude <= 1.6f)
                {
                    Keys.Stick = new Vector2(way.x, way.z).normalized;
                    Keys.Held = Act.Jump;
                    for (float t = 0f; t < 0.4f && One.transform.position.y < _cutter.transform.position.y + 0.9f; t += Time.deltaTime, time += Time.deltaTime)
                    {
                        yield return Frame();
                    }

                    Keys.Held = Act.Heavy;
                    for (float t = 0f; t < 0.4f && !One.IsAttacking; t += Time.deltaTime, time += Time.deltaTime)
                    {
                        yield return Frame();
                    }

                    blows += One.IsAttacking ? 1 : 0;
                    Keys.Held = Act.None;
                }

                time += Time.deltaTime;
                yield return Frame();
            }

            string how = $"{blows} blows in {time:0.0} s: {_cutter.Brain.Answers} caught, he struck {_cutter.HitsDealt} times and has {_cutter.Health.Current:0} left.";
            Debug.Log($"[Echo] Jumping heavy only{(unseen ? ", from behind" : "")}: {how}");
            Assert.That(blows, Is.GreaterThan(3), how);
            Assert.That(One.IsDead, Is.True, how);
            Assert.That(_cutter.Health.Fraction, Is.GreaterThan(0.3f), how);
        }

        /// <summary>The plain way: out of reach while he strikes, a light combo while he hangs over it.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Woodcutter_GetAwayAndCutWhileHeHangsOverHisStroke_PutsHimToRest()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            ComboState combo = One.GetComponent<PlayerCombat>().Combo;
            Vector3 Away() => Vector3.ProjectOnPlane(One.transform.position - _cutter.transform.position, Vector3.up);
            int openings = 0;
            float time = 0f;
            while (!_cutter.IsAtRest && time < 70f)
            {
                WoodcutterBrain brain = _cutter.Brain;
                bool open = brain.Phase == WoodcutterPhase.Stroke && !brain.Warning;
                Keys.Held = Act.None;
                if (!open)
                {
                    // Wait for his stroke, then away from it, toward the middle of the court rather than into a corner.
                    Vector3 middle = At(-0.8f, 43.6f) - One.transform.position;
                    Vector3 way = Away().normalized + Vector3.ProjectOnPlane(middle, Vector3.up) * 0.25f;
                    Keys.Stick = brain.Warning && Away().magnitude < 4.2f && !One.IsAttacking ? new Vector2(way.x, way.z).normalized : Vector2.zero;
                    time += Time.deltaTime;
                    yield return Frame();
                    continue;
                }

                openings++;
                while (brain.Phase == WoodcutterPhase.Stroke && !_cutter.IsAtRest)
                {
                    Vector3 to = -Away();
                    bool there = to.magnitude < 1.75f;
                    Keys.Stick = there && Vector3.Angle(One.transform.forward, to) < 30f ? Vector2.zero : new Vector2(to.x, to.z).normalized;

                    // In the combo's rhythm: pressing earlier would drop it.
                    bool now = there && (!combo.IsAttacking || combo.Elapsed > combo.CurrentStep.ChainWindowOpen);
                    Keys.Held = now && Keys.Held == Act.None ? Act.Light : Act.None;
                    time += Time.deltaTime;
                    yield return Frame();
                }
            }

            Keys.Held = Act.None;
            Keys.Stick = Vector2.zero;
            Debug.Log($"[Echo] Getting away and cutting: {openings} openings in {time:0} s, he struck {_cutter.HitsDealt} times.");
            Assert.That(_cutter.IsAtRest, Is.True, $"{_cutter.Health.Current} left after {openings} openings");
            Assert.That(openings, Is.GreaterThanOrEqualTo(2), "Not over at once.");
            Assert.That(One.IsDead, Is.False);
        }

        [UnityTest]
        public IEnumerator Woodcutter_AtRest_FadesAndLeavesTheWayFree_AlsoAfterAWipe()
        {
            yield return Load();
            while (!Bar.IsFelled)
            {
                Bar.Chop(Bar.transform.position, Bar.transform.position);
            }

            yield return DrawnAt(Keys, One);
            _cutter.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.left, 0f));
            yield return Frame();
            Assert.That(_cutter.IsAtRest, Is.True);
            Assert.That(_cutter.GetComponent<Collider>().enabled, Is.False);
            yield return For(_cutter.Config.RestTime + 0.2f);
            Assert.That(_cutter.GetComponentInChildren<SkinnedMeshRenderer>().enabled, Is.False);
            Assert.That(_cutter.HitsDealt, Is.Zero, "The stroke died with him.");
            yield return WalkTo(Keys, One, _cutter.transform.position);

            One.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            yield return For(1f);
            Assert.That(_cutter.IsAtRest, Is.True, "Put to rest for good.");
        }

        [UnityTest]
        public IEnumerator Woodcutter_AWipe_StartsHimOver_AndThePartyAtTheTopCheckpoint()
        {
            yield return Load();
            Put(One, At(-0.5f, 39.8f));
            yield return For(0.2f);
            yield return DrawnAt(Keys, One);
            _cutter.ReceiveHit(new HitInfo(40f, AttackKind.Light, 0, Vector3.left, 0f));
            One.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            yield return For(0.2f);
            Assert.That(_cutter.Brain.Phase, Is.EqualTo(WoodcutterPhase.Away));
            Assert.That(_cutter.Health.Fraction, Is.EqualTo(1f));
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(39.8f).Within(1f));
            Assert.That(One.transform.position.y, Is.EqualTo(3.2f).Within(0.3f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 3f, "He is there again");
            yield return For(3f);
            Assert.That(_cutter.HitsDealt, Is.Zero, "Nobody is struck where they come back.");
        }

        /// <summary>What two players make of the two ways up.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Woodcutter_Together_OneDrawsHimFromTheRise_TheOtherComesFromTheMill()
        {
            yield return Load();
            yield return Join();
            Put(One, At(-1.5f, 38f));
            Put(Two, At(9.2f, 43.6f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 6f, "He works at his stump");
            // Past the checkpoint's sign, which stands at the mouth of the court to the left of this way.
            yield return Walk(Keys, One, P(0.2f, 41.4f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Stroke && _cutter.Brain.TargetId == 0, 8f, "He strikes at player 1");
            Vector3 behind = _cutter.transform.position - _cutter.transform.forward * 1.5f;
            Put(Two, At(behind.x, behind.z));
            yield return Face(Pad, Two);
            yield return Do(Pad, Act.Light, () => Two.IsAttacking, "Player 2 cuts at his back");
            yield return Until(() => _cutter.Health.Fraction < 1f, 0.6f, "It lands");
            Assert.That(Two.Life.Health.Current, Is.EqualTo(100f));

            // Then it is player 2's turn.
            yield return Until(() => _cutter.Brain.TargetId == 1, 5f, "He turns to player 2");
            Assert.That(OnScreen(One.transform.position) && OnScreen(Two.transform.position), Is.True);
        }
    }
}
