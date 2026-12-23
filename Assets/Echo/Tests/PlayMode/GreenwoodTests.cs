using System.Collections;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Greenwood's settlement road (D60), walked and fought with the players' own devices, alone and together: both ways
    /// up, every edge, the checkpoints, the shut gate and the woodcutter's echo.
    /// </summary>
    public class GreenwoodTests : HandsOnTests
    {
        const float Up = 2f;

        Woodcutter _cutter;
        StageExit _exit;

        static Vector3 Low(float x, float z) => new Vector3(x, 0f, z);
        static Vector3 High(float x, float z) => new Vector3(x, Up, z);

        /// <summary>South-east of him, a sword's length away.</summary>
        static readonly Vector3 BesideHim = High(0.6f, 27.75f);

        IEnumerator Load()
        {
            yield return Load(SceneNames.Greenwood);
            _cutter = Object.FindAnyObjectByType<Woodcutter>();
            _exit = Object.FindAnyObjectByType<StageExit>();
            yield return For(0.2f);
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

        /// <summary>Puts a player beside him, facing him, and waits until he draws back at them.</summary>
        IEnumerator DrawnAt(TestControls hands, PlayerController player)
        {
            Put(player, BesideHim);
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 6f, "He stands with his axe up");
            Put(player, BesideHim);
            yield return Face(hands, player);
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Stroke && _cutter.Brain.TargetId >= 0, 6f, "He draws back");
        }

        static bool OnScreen(PlayerController player)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
            return view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        }

        // ---- The road ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Road_UpTheMainRise_PastTheWoodcutter_ToTheShutGate_WithoutAFight()
        {
            yield return Load();
            yield return WalkTo(Keys, One, Low(0f, 9f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(0), "The lower court.");
            yield return WalkTo(Keys, One, Low(0f, 19.9f));
            Assert.That(One.transform.position.y, Is.EqualTo(1f).Within(0.2f), "Half way up the stairs.");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(0), "Not at the top yet.");
            yield return WalkTo(Keys, One, High(1f, 25f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1), "The top.");
            yield return WalkTo(Keys, One, High(2.9f, 27f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Stroke, 6f, "He cuts at his stump");
            yield return WalkTo(Keys, One, High(2.9f, 31f));
            yield return WalkTo(Keys, One, High(1f, 33.5f));
            yield return WalkTo(Keys, One, High(0f, 37.5f));
            yield return Frame();
            Assert.That(_exit.Message, Does.Contain("end of the build"));
            Assert.That(_cutter.HitsDealt, Is.Zero, "Nobody has to fight him.");

            Keys.Stick = Vector2.up;
            yield return For(0.8f);
            Assert.That(One.transform.position.z, Is.LessThan(39.4f), "The gate is shut.");
            yield return WalkTo(Keys, One, High(0f, 34f));
            Assert.That(_exit.Message, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Road_TheEastLoop_LeadsPastTheTurningWheel_ToTheSameCourt_AndBackDownTheStairs()
        {
            yield return Load();
            var wheel = Object.FindAnyObjectByType<Waterwheel>();
            Quaternion before = wheel.transform.rotation;
            yield return WalkTo(Keys, One, Low(2f, 11.5f));
            yield return WalkTo(Keys, One, Low(12f, 12f));
            Assert.That(wheel.Turned, Is.GreaterThan(20f));
            Assert.That(Quaternion.Angle(before, wheel.transform.rotation), Is.GreaterThan(20f));
            yield return WalkTo(Keys, One, new Vector3(12f, 1f, 20f));
            Assert.That(One.transform.position.y, Is.EqualTo(1f).Within(0.2f));
            yield return WalkTo(Keys, One, High(12f, 28f));
            Assert.That(One.transform.position.y, Is.EqualTo(Up).Within(0.15f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(0));
            yield return WalkTo(Keys, One, High(3f, 27.6f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1), "The same checkpoint as up the stairs.");
            yield return WalkTo(Keys, One, High(1f, 25f));
            yield return WalkTo(Keys, One, Low(0.5f, 14f));
            Assert.That(One.transform.position.y, Is.EqualTo(0f).Within(0.15f));
        }

        static IEnumerable<(Vector3 Place, Vector2 Way)> Edges()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                yield return (Low(side * 1.4f, 4f), new Vector2(side, 0f));
                yield return (Low(side * 3.2f, 9f), new Vector2(0f, -1f));
                yield return (new Vector3(side * 1.4f, 1f, 20f), new Vector2(side, 0f));
                yield return (High(side * 3.2f, 24.8f), new Vector2(0f, -1f));
                yield return (High(side * 3.2f, 31.2f), new Vector2(0f, 1f));
                yield return (High(side * 1.4f, 36f), new Vector2(side, 0f));
                yield return (new Vector3(12f + side * 1.4f, 1f, 20f), new Vector2(side, 0f));
            }

            yield return (Low(0f, 0.8f), new Vector2(0f, -1f));
            yield return (Low(-3.2f, 10f), new Vector2(-1f, 0f));
            yield return (Low(3.3f, 9f), new Vector2(1f, 0f));
            yield return (Low(3.3f, 15f), new Vector2(1f, 0f));
            yield return (Low(3.2f, 15.2f), new Vector2(0f, 1f));
            yield return (Low(7f, 10.8f), new Vector2(0f, -1f));
            yield return (Low(7f, 13.2f), new Vector2(0f, 1f));
            yield return (Low(13.2f, 12f), new Vector2(1f, 0f));
            yield return (Low(10.8f, 15f), new Vector2(-1f, 0f));
            yield return (High(10.8f, 25f), new Vector2(-1f, 0f));
            yield return (High(7f, 26.8f), new Vector2(0f, -1f));
            yield return (High(7f, 29.2f), new Vector2(0f, 1f));
            yield return (High(13.2f, 28f), new Vector2(1f, 0f));
            yield return (High(3.3f, 25f), new Vector2(1f, 0f));
            yield return (High(3.3f, 31f), new Vector2(1f, 0f));
        }

        /// <summary>Runs, then jumps, at every rail. Nobody gets past one or falls.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator Road_NoEdgeLetsAnybodyFall()
        {
            yield return Load();
            _cutter.gameObject.SetActive(false);
            foreach ((Vector3 place, Vector2 way) in Edges())
            {
                Put(One, place);
                Keys.Stick = way;
                yield return For(0.25f);
                Keys.Held = Act.Jump;
                yield return For(0.2f);
                Keys.Held = Act.None;
                yield return For(0.6f);
                Keys.Stick = Vector2.zero;
                yield return Frame();
                Vector3 now = One.transform.position;
                float over = Vector2.Dot(new Vector2(now.x - place.x, now.z - place.z), way);
                Assert.That(over, Is.LessThan(0.8f), $"Over the rail at {place} going {way}: {now}");
                Assert.That(now.y, Is.EqualTo(place.y).Within(0.35f), $"Fell at {place} going {way}: {now}");
            }
        }

        [UnityTest]
        public IEnumerator Road_Together_OneTakesTheStairs_OneTheLoop_BothStayInThePicture_AndMeet()
        {
            yield return Load();
            yield return Join();
            Put(One, Low(-0.8f, 9f));
            Put(Two, Low(1f, 11.5f));
            yield return For(0.2f);
            Vector3[] stairs = { Low(0f, 16f), new Vector3(0f, 1f, 20f), High(0.5f, 24.8f) };
            Vector3[] loop = { Low(12f, 12f), new Vector3(12f, 1f, 20f), High(12f, 28f), High(4.5f, 28f) };
            int a = 0, b = 0;
            for (float t = 0f; t < 14f && (a < stairs.Length || b < loop.Length); t += Time.deltaTime)
            {
                Steer(Keys, One, stairs, ref a);
                Steer(Pad, Two, loop, ref b);
                yield return Frame();
                Assert.That(OnScreen(One) && OnScreen(Two), Is.True, $"In the picture: {One.transform.position} and {Two.transform.position}");
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(a == stairs.Length && b == loop.Length, Is.True, $"Both at the top: {One.transform.position} and {Two.transform.position}");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1));
        }

        static void Steer(TestControls hands, PlayerController player, Vector3[] route, ref int next)
        {
            if (next < route.Length && new Vector2(route[next].x - player.transform.position.x, route[next].z - player.transform.position.z).magnitude < 0.5f)
            {
                next++;
            }

            hands.Stick = next < route.Length ? new Vector2(route[next].x - player.transform.position.x, route[next].z - player.transform.position.z).normalized : Vector2.zero;
        }

        [UnityTest]
        public IEnumerator Road_Together_EitherOneAtTheGate_ShowsTheMessage()
        {
            yield return Load();
            yield return Join();
            Put(One, High(-1f, 33f));
            Put(Two, High(1f, 37.5f));
            yield return For(0.3f);
            Assert.That(_exit.Message, Does.Contain("end of the build"));
            yield return WalkTo(Pad, Two, High(1f, 34.5f));
            Assert.That(_exit.Message, Is.Empty);
            yield return WalkTo(Keys, One, High(-1f, 37.5f));
            Assert.That(_exit.Message, Does.Contain("end of the build"));
        }

        // ---- The woodcutter ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Woodcutter_DrawsBackInPlainSight_AndAStepBackIsEnough()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            yield return For(0.35f); // a person needs a moment
            yield return WalkTo(Keys, One, BesideHim + (BesideHim - _cutter.transform.position).normalized * 1.6f);
            yield return Until(() => _cutter.Glint.gameObject.activeSelf, 1f, "The gold glint says when");
            yield return Until(() => !_cutter.Brain.Warning, 1.5f, "It has gone round");
            Assert.That(_cutter.HitsDealt, Is.Zero);
            Assert.That(_cutter.ChipsThrown, Is.GreaterThan(5), "Chips fly along the blade's way.");
        }

        [UnityTest]
        public IEnumerator Woodcutter_HitsWhoeverStaysPut_ForAQuarterOfTheirHealth()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            yield return Until(() => _cutter.HitsDealt == 1, 1.5f, "The blade comes round");
            Assert.That(One.Life.Health.Current, Is.EqualTo(100f - _cutter.Config.Damage).Within(0.1f));
            Assert.That(One.IsDead, Is.False);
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
            Put(One, BesideHim);
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 6f, "He stands with his axe up");
            yield return Face(Keys, One);
            yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "A heavy blow");
            yield return Until(() => _cutter.Brain.Answers == 1, 1.2f, "He catches it");
            Assert.That(_cutter.Health.Fraction, Is.EqualTo(1f));
            yield return Until(() => _cutter.HitsDealt == 1, 0.6f, "And swings back before they are free");
            Assert.That(One.Life.Health.Current, Is.LessThan(100f));
        }

        /// <summary>What the owner asked for (D48): the jumping heavy alone, again and again, is no answer to him.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Woodcutter_TheJumpingHeavyAgainAndAgain_LosesToHim()
        {
            yield return Load();
            Put(One, BesideHim);
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 6f, "He stands with his axe up");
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
                    for (float t = 0f; t < 0.4f && One.transform.position.y < Up + 0.9f; t += Time.deltaTime, time += Time.deltaTime)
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
            Debug.Log("[Echo] Jumping heavy only: " + how);
            Assert.That(blows, Is.GreaterThan(3), how);
            Assert.That(One.IsDead, Is.True, how);
            Assert.That(_cutter.Health.Fraction, Is.GreaterThan(0.3f), how);
        }

        /// <summary>The plain way: out of reach while he strikes, a light combo while he hangs over it.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Woodcutter_StepBackAndCutWhileHeHangsOverHisStroke_PutsHimToRest()
        {
            yield return Load();
            yield return DrawnAt(Keys, One);
            Vector3 back = BesideHim + (BesideHim - _cutter.transform.position).normalized * 1.5f;
            ComboState combo = One.GetComponent<PlayerCombat>().Combo;
            int openings = 0;
            while (!_cutter.IsAtRest && openings < 8)
            {
                yield return WalkTo(Keys, One, back);
                yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Stroke && !_cutter.Brain.Warning, 6f, "He hangs over it");
                openings++;
                yield return WalkTo(Keys, One, BesideHim);
                yield return Face(Keys, One);
                while (_cutter.Brain.Phase == WoodcutterPhase.Stroke)
                {
                    // In the combo's rhythm: pressing earlier would drop it.
                    bool now = !combo.IsAttacking || combo.Elapsed > combo.CurrentStep.ChainWindowOpen;
                    Keys.Held = now && Keys.Held == Act.None ? Act.Light : Act.None;
                    yield return Frame();
                }

                Keys.Held = Act.None;
                yield return Until(() => !One.IsAttacking, 1.6f, "The combo ends");
            }

            Debug.Log($"[Echo] Stepping back and cutting: {openings} openings, he struck {_cutter.HitsDealt} times.");
            Assert.That(_cutter.IsAtRest, Is.True, $"{_cutter.Health.Current} left after {openings} openings");
            Assert.That(openings, Is.GreaterThanOrEqualTo(2), "Not over at once.");
            Assert.That(One.IsDead, Is.False);
        }

        [UnityTest]
        public IEnumerator Woodcutter_AtRest_FadesAndLeavesTheWayFree_AlsoAfterAWipe()
        {
            yield return Load();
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
            Put(One, High(0f, 25.4f));
            yield return For(0.2f);
            yield return DrawnAt(Keys, One);
            _cutter.ReceiveHit(new HitInfo(40f, AttackKind.Light, 0, Vector3.left, 0f));
            One.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            yield return For(0.2f);
            Assert.That(_cutter.Brain.Phase, Is.EqualTo(WoodcutterPhase.Away));
            Assert.That(_cutter.Health.Fraction, Is.EqualTo(1f));
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(25.4f).Within(1f));
            Assert.That(One.transform.position.y, Is.EqualTo(Up).Within(0.3f));
            yield return Until(() => _cutter.Brain.Phase == WoodcutterPhase.Hone, 3f, "He is there again");
            yield return For(3f);
            Assert.That(_cutter.HitsDealt, Is.Zero, "Nobody is struck where they come back.");
        }

        [UnityTest]
        public IEnumerator Woodcutter_Together_OneDrawsHisAxe_TheOtherCuts()
        {
            yield return Load();
            yield return Join();
            Put(Two, High(3.3f, 25f));
            yield return DrawnAt(Keys, One);
            Assert.That(_cutter.Brain.TargetId, Is.EqualTo(0));

            // Player 2 comes in behind him while he is busy with player 1.
            Put(Two, High(0.4f, 30.3f));
            yield return Face(Pad, Two);
            yield return Do(Pad, Act.Light, () => Two.IsAttacking, "A cut in his back");
            yield return Until(() => _cutter.Health.Fraction < 1f, 0.6f, "It lands");
            Assert.That(Two.Life.Health.Current, Is.EqualTo(100f));

            // Then it is player 2's turn.
            Put(One, High(3.3f, 25f));
            yield return Until(() => _cutter.Brain.TargetId == 1, 5f, "He turns to player 2");
            Assert.That(OnScreen(One) && OnScreen(Two), Is.True);
        }
    }
}
