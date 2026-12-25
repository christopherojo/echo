using System;
using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Lantern Keeper fought through the players' own controls: what each attack does, and what answers it.</summary>
    public class KeeperTests : KeeperHands
    {
        /// <summary>Parries whatever comes to this player at the right moment.</summary>
        void Parry(TestControls hands, int id)
        {
            float time = Brain.TimeToBlow(id, At(Party.Players[id]));
            hands.Held = time > 0f && time <= 0.09f ? PlayMode.Act.Parry : PlayMode.Act.None;
        }

        void Run(TestControls hands, Vector2 way) => hands.Stick = way.normalized;

        IEnumerator Beaten(KeeperAct act, float longest = 6f) => While(() => Brain.Act != act, longest, $"{act} is over");

        // ---- Coming and going -----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator HeHangsALamp_LaysDownHisHat_AndTheLampsTurnViolet()
        {
            yield return Enter(two: false);
            int started = 0;
            Fight.Started += () => started++;
            yield return For(0.5f);
            Assert.That(Brain.Stage, Is.EqualTo(KeeperStage.Away), "Nobody is on his floor yet");
            Put(One, On(new Vector2(0f, -12f)));
            yield return While(() => Brain.Act == KeeperAct.HangLamp, 1f, "He hangs up a lamp");
            Assert.That(started, Is.EqualTo(1));
            float health = Health(One);
            yield return While(() => Brain.Stage == KeeperStage.Fight, 20f, "He fights");
            Assert.That(Fight.transform.Find("Hat"), Is.Not.Null, "The hat lies there");
            Assert.That(Fight.transform.Find("Hat").GetComponent<Renderer>().bounds.min.y - Fight.Middle.y, Is.LessThan(0.4f));
            yield return For(0.5f);
            Assert.That(Fight.GetComponentsInChildren<KeeperLampLight>().Count(lamp => lamp.Violet > 0.9f), Is.EqualTo(15));
            Assert.That(Health(One), Is.EqualTo(health));
        }

        [UnityTest]
        public IEnumerator EverybodyDown_HeWaitsAgain_AndTheNextTimeHeFightsAtOnce()
        {
            yield return Into(KeeperPart.Hooks);
            int lost = 0;
            Fight.Lost += () => lost++;
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return While(() => lost == 1, 3f, "He has won");
            Assert.That(Brain.Stage, Is.EqualTo(KeeperStage.Away));
            Assert.That(Brain.Pieces, Is.EqualTo(6));
            Assert.That(Brain.Part, Is.EqualTo(KeeperPart.Pole));
            yield return While(() => !One.IsDead, 8f, "They come back");
            Put(One, On(new Vector2(0f, -10f)));
            yield return While(() => Brain.Stage == KeeperStage.Fight, 1f, "At once");
        }

        [UnityTest]
        public IEnumerator TheLastPiece_HeKneels_BothStandBesideHim_AndTheCrownLiesBetweenThem()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Flail, fewer: 1);
            Vector3? crown = null;
            Fight.Beaten += at => crown = at;
            yield return Act(KeeperAct.Flail, 0.3f, Heal);
            Brain.Parried(KeeperBlow.Flail, 0);
            yield return For(0.4f);
            Brain.Strike(0, -Brain.Forward, false, 900f, out _);
            yield return Act(KeeperAct.KneelHold, 0.2f);
            Put(One, On(Off(1.4f)));
            yield return For(0.2f);
            yield return Do(Keys, PlayMode.Act.Light, () => One.IsAttacking, "Strikes at him");
            yield return For(0.5f);
            Assert.That(Brain.Act, Is.EqualTo(KeeperAct.KneelHold), "The sword goes past");
            Put(One, On(Off(0.2f, 1.5f)));
            yield return For(2.6f);
            Assert.That(Brain.Vigil, Is.Zero, "One alone is not enough");
            Put(Two, On(Off(0.2f, -1.5f)));
            yield return While(() => Brain.Stage == KeeperStage.LettingGo, 2.4f, "Both beside him");
            yield return While(() => crown != null, 8f, "The crown lies there");
            Assert.That((crown.Value - One.transform.position).magnitude, Is.LessThan(2.2f));
            Assert.That((crown.Value - Two.transform.position).magnitude, Is.LessThan(2.2f));
            yield return For(3.5f);
            Assert.That(Fight.GetComponentsInChildren<KeeperLampLight>().All(lamp => lamp.Violet < 0.1f), "They burn warm again");
        }

        [UnityTest]
        public IEnumerator APieceStruckOut_RollsToTheRim_AndHeChangesHisWay()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Swing, fewer: 1);
            yield return Act(KeeperAct.Swing, 0.3f, Heal);
            Brain.Parried(KeeperBlow.Lantern, 0);
            yield return For(0.3f);
            Put(One, On(Off(1.2f)));
            float share = Brain.Share;
            yield return Tap(Keys, PlayMode.Act.Light, () => Brain.Share < share, 1.2f, "A light cut on his breast");
            Brain.Strike(0, -Brain.Forward, false, 900f, out _);
            yield return For(0.3f);
            Assert.That(Fight.Keeper.Crown.Lying, Is.EqualTo(1));
            yield return While(() => Brain.Act == KeeperAct.Break, 2f, "The pole breaks");
            yield return For(2.2f);
            Transform piece = Fight.transform.Find("Crown Piece 2");
            Vector2 lies = new Vector2(piece.localPosition.x, piece.localPosition.z);
            Assert.That(lies.magnitude, Is.InRange(Fight.Radius - 1.5f, Fight.Radius));
            Assert.That(piece.localPosition.y, Is.LessThan(0.2f));
            Assert.That(Brain.Part, Is.EqualTo(KeeperPart.Hooks));
        }

        // ---- Where to hit ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator JumpingOnHisCrown_HurtsYou_AndThrowsYouFourMetres()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Bind); // he can't do that here: he only walks
            Vector3 from = default;
            yield return While(() => Fight.Keeper.Pricks > 0, 12f, "Into the points", () =>
            {
                Run(Keys, Brain.Position - At(One));
                Keys.Held = One.IsGrounded ? (Brain.Position - At(One)).magnitude < 2.2f && Time.frameCount % 12 < 6 ? PlayMode.Act.Jump : PlayMode.Act.None : Time.frameCount % 8 < 4 ? PlayMode.Act.Heavy : PlayMode.Act.None;
                from = One.transform.position;
            });
            Keys.Held = PlayMode.Act.None;
            Keys.Stick = Vector2.zero;
            yield return For(1f);
            Assert.That(Health(One), Is.EqualTo(90f));
            Assert.That(Brain.Share, Is.EqualTo(1f));
            Assert.That((One.transform.position - from).magnitude, Is.InRange(2.5f, 5.5f));
        }

        // ---- First part -----------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Swing_HitsWithThePoleAndThenTheLantern_AndParryingTheLanternOpensHim()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Swing);
            yield return Act(KeeperAct.Swing, 0f, Heal);
            int id = Brain.TargetId;
            Put(Party.Players[id], On(Off(2.1f)));
            Put(Party.Players[1 - id], On(Off(-9f)));
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Lantern] > 0, 2f, "The lantern hits");
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Pole], Is.EqualTo(1));
            Assert.That(Health(Party.Players[id]), Is.EqualTo(100f - 10f - 18f));
            yield return For(1.2f);
            yield return Into(KeeperPart.Pole, KeeperAct.Swing);
            yield return Act(KeeperAct.Swing, 0f, Heal);
            id = Brain.TargetId;
            Put(Party.Players[id], On(Off(2.8f)));
            Put(Party.Players[1 - id], On(Off(-9f)));
            yield return While(() => Brain.Act == KeeperAct.Open, 2f, "Parried", () => Parry(id == 0 ? Keys : Pad, id));
            Assert.That(Health(Party.Players[id]), Is.EqualTo(100f), "The pole doesn't reach so far");
        }

        [UnityTest]
        public IEnumerator DropAndProd()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Drop);
            yield return Act(KeeperAct.Drop, 0f, Heal);
            Put(One, On(Off(2.4f)));
            Put(Two, On(Off(-9f)));
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Drop] > 0, 2f, "It comes down on them");
            Assert.That(Health(One), Is.EqualTo(78f));
            yield return For(1f);
            yield return Into(KeeperPart.Pole, KeeperAct.Prod);
            yield return Act(KeeperAct.Prod, 0f, () =>
            {
                Heal();
                Put(One, On(Off(1.2f, -0.4f)));
                Put(Two, On(Off(1.2f, 0.4f)));
            });
            PlayerController near = Party.Players[Brain.TargetId];
            Put(Party.Players[1 - Brain.TargetId], On(Off(-9f)));
            Vector2 stood = At(near);
            yield return Beaten(KeeperAct.Prod);
            Assert.That(Health(near), Is.EqualTo(92f));
            yield return For(0.3f);
            Assert.That((At(near) - stood).magnitude, Is.InRange(1.2f, 2.8f), "Pushed away");
        }

        [UnityTest]
        public IEnumerator Arcs_HangAtTheHeightOfAChest_ASwordCutsThemLoose_AndThreeBurstTheLantern()
        {
            yield return Into(KeeperPart.Pole);
            yield return While(() => Brain.Arcs.Count > 0, 12f, "An arc", Heal);
            yield return Frame();
            KeeperArcLight arc = Fight.Arcs.Values.First();
            Assert.That(arc.Middle.y - Fight.Middle.y, Is.InRange(0.7f, 1.7f));
            int cut = 0;
            Fight.Happened += one => cut += one.Kind == KeeperEventKind.ArcLoosed ? 1 : 0;
            Put(One, On(new Vector2(0f, 4f)));
            int frame = 0;
            yield return While(() => Brain.Opening == KeeperOpening.Burst && Brain.Act == KeeperAct.Open, 60f, "It bursts", () =>
            {
                Heal();
                Pad.Held = PlayMode.Act.None;
                Pad.Stick = Vector2.zero;
                if (Fight.Arcs.Count == 0 || Brain.Act == KeeperAct.Shut)
                {
                    return;
                }

                KeeperArc nearest = Brain.Arcs.OrderBy(one => one.Away(At(Two))).First();
                Vector3 middle = nearest.Points[nearest.Points.Length / 2];
                Run(Pad, new Vector2(middle.x, middle.z) - At(Two));
                Pad.Held = nearest.Away(At(Two)) < 1.3f && frame++ % 6 < 3 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Pad.Held = PlayMode.Act.None;
            Assert.That(cut, Is.GreaterThanOrEqualTo(3));
        }

        [UnityTest]
        public IEnumerator Shut_CutsWhoeverStandsOnAnArc()
        {
            yield return Into(KeeperPart.Pole);
            yield return Act(KeeperAct.Shut, 0f, Heal);
            Vector3 middle = Brain.Arcs.Last(arc => !arc.Upright).Points[11];
            Put(One, On(new Vector2(middle.x, middle.z)));
            Put(Two, On(Brain.Position + (Brain.Position.sqrMagnitude > 1f ? -Brain.Position.normalized : Vector2.up) * 9f));
            Heal();
            Fight.HitsBy[(int)KeeperBlow.Arc] = 0;
            yield return Beaten(KeeperAct.Shut);
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Arc], Is.GreaterThan(0));
            Assert.That(Health(One), Is.LessThan(100f));
            Assert.That(Health(Two), Is.EqualTo(100f));
            Assert.That(Fight.Arcs, Is.Empty);
        }

        // ---- Second part ----------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator OneForEach_BothParry_AndHeHangsThere_OneParries_AndHeIsOpenForAMoment()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Both);
            yield return While(() => Brain.Act == KeeperAct.Open, 12f, "Both parried", () =>
            {
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Both));
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f));
            Keys.Held = Pad.Held = PlayMode.Act.None;
            yield return Into(KeeperPart.Hooks, KeeperAct.Both);
            yield return While(() => Brain.Act == KeeperAct.Open, 12f, "One parried", () => Parry(Keys, 0));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.One));
            Assert.That(Health(One), Is.EqualTo(100f));
            Assert.That(Health(Two), Is.EqualTo(80f));
        }

        [UnityTest]
        public IEnumerator Dance_ThreeCuts_AndParryingTheThirdOpensHim()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Dance);
            Put(Two, On(new Vector2(0f, -15f)));
            yield return While(() => Brain.Act == KeeperAct.Open, 12f, "The third parried", () => Parry(Keys, 0));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Dance));
            Assert.That(One.ParriesLanded, Is.InRange(1, 3));
            Assert.That(Health(One), Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator Snatch_TakesWhoeverStands_NotWhoeverJumps()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Snatch);
            Action<Vector2, Vector2> stand = (one, two) =>
            {
                Put(One, On(one));
                Put(Two, On(two));
            };
            yield return Act(KeeperAct.Snatch, 0f, Heal);
            stand(Off(1.7f), Off(-1.5f, 1f));
            yield return While(() => Brain.Act != KeeperAct.Snatch, 3f, "Over", () => Pad.Held = Brain.Time > KeeperMoves.SnatchFrom - 0.2f && Brain.Time < KeeperMoves.SnatchFrom ? PlayMode.Act.Jump : PlayMode.Act.None);
            Assert.That(Health(One), Is.EqualTo(90f));
            Assert.That(Health(Two), Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator Tied_ItTightens_HoldsWhoeverRuns_AndBothPastHimTakeHisLegsAway()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Bind);
            yield return While(() => Brain.IsTied, 12f, "Tied", Heal);
            Put(One, On(new Vector2(-2f, -9f)));
            Put(Two, On(new Vector2(2f, -9f)));
            yield return For(0.3f);
            Vector2 stood = At(One);
            float farthest = 0f, slowest = 9f;
            yield return While(() => Brain.TieLength <= 6.01f, 6f, "It has drawn in", Heal);
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                Heal();
                Pad.Stick = Vector2.right;
                Vector2 before = At(Two);
                yield return Frame();
                farthest = Mathf.Max(farthest, (At(One) - At(Two)).magnitude);
                slowest = t > 1.2f ? Mathf.Min(slowest, (At(Two) - before).magnitude / Time.deltaTime) : slowest;
            }

            Assert.That(farthest, Is.InRange(5.4f, 6.6f));
            Assert.That(slowest, Is.LessThan(1f), "It holds them");
            Assert.That((At(One) - stood).magnitude, Is.LessThan(1f), "Whoever stands isn't dragged along");
            Pad.Stick = Vector2.zero;

            Brain.Wanted = KeeperAct.Snatch;
            yield return While(() => Brain.IsTied && Brain.Act == KeeperAct.Snatch && Brain.Time > 0.72f, 30f, "He is busy, and they are tied", () =>
            {
                Heal();
                if (Brain.Act == KeeperAct.Snatch)
                {
                    Put(One, On(Off(1f, 1.8f)));
                    Put(Two, On(Off(1f, -1.8f)));
                }
                else if (!Brain.IsTied)
                {
                    Brain.Wanted = KeeperAct.Bind;
                }
                else
                {
                    Brain.Wanted = KeeperAct.Snatch;
                }
            });
            Vector2 way = -Brain.Forward;
            yield return While(() => Brain.Act == KeeperAct.Open, 1.5f, "He falls", () =>
            {
                Heal();
                Run(Keys, way);
                Run(Pad, way);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Trip));
        }

        // ---- Third part -----------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Lighthouse_StrikesAtTheRim_AndBothPutItOutFromTheTwoDarkSides()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart);
            Put(One, On(new Vector2(0f, -16f)));
            Put(Two, On(new Vector2(15f, 0f)));
            yield return Act(KeeperAct.BeamEnd, 0f);
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Beam], Is.GreaterThanOrEqualTo(2));
            Assert.That(Health(One), Is.LessThan(100f));
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart);
            yield return Act(KeeperAct.Beam, 0.4f, Heal);
            Vector2 dark = Quaternion.Euler(0f, 0f, -Brain.BeamHeading - 90f) * Vector2.up;
            Put(One, On(dark * 1.5f));
            Put(Two, On(-dark * 1.5f));
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 1.5f, "It goes out", () =>
            {
                Run(Keys, -At(One) * 0.4f);
                Run(Pad, -At(Two) * 0.4f);
                Keys.Held = Pad.Held = frame++ % 6 < 3 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Beam));
        }

        [UnityTest]
        public IEnumerator LampForYou_YourLightGrowsWeaker_TheOtherOnePutsItOut_ElseYouGoDown()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.LightLamp);
            yield return While(() => Brain.Lamps.Count > 0, 12f, "A lamp", Heal);
            KeeperLampFor lamp = Brain.Lamps[0];
            Brain.Wanted = KeeperAct.Guide;
            yield return For(1.5f);
            PlayerController owner = Party.Players[lamp.Owner], partner = Party.Players[1 - lamp.Owner];
            TestControls hands = lamp.Owner == 0 ? Pad : Keys;
            Assert.That(owner.LightShare, Is.LessThan(0.9f));
            Assert.That(partner.LightShare, Is.EqualTo(1f));
            Vector2 beside = lamp.At - lamp.At.normalized * 1.1f;
            Put(partner, On(beside));
            int frame = 0;
            yield return While(() => Brain.Lamps.Count == 0, 3f, "Put out with the sword", () =>
            {
                hands.Stick = (lamp.At - At(partner)).normalized * 0.4f;
                hands.Held = frame++ % 6 < 3 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            hands.Held = PlayMode.Act.None;
            hands.Stick = Vector2.zero;
            yield return Frame();
            Assert.That(owner.LightShare, Is.EqualTo(1f));
            yield return Into(KeeperPart.Crown, KeeperAct.LightLamp);
            yield return While(() => Brain.Lamps.Count > 0, 12f, "Another lamp", Heal);
            owner = Party.Players[Brain.Lamps[0].Owner];
            Brain.Wanted = KeeperAct.Guide;
            yield return While(() => owner.IsDead, 9f, "It burns down, and they with it", Heal);
            Assert.That(Party.Players.Count(player => player.IsDead), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HoldsYouBoth_DrawsYouIn_AndBothBlowsTogetherOpenHim_ElseHisHandsClose()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Grasp);
            yield return Act(KeeperAct.Grasp, 0f, Heal);
            Put(One, On(Off(3f, -5f)));
            Put(Two, On(Off(3f, 5f)));
            float far = (At(One) - Brain.Position).magnitude;
            yield return Act(KeeperAct.Grasp, 2.6f);
            Assert.That((At(One) - Brain.Position).magnitude, Is.LessThan(far - 3.5f));
            yield return While(() => Brain.Act != KeeperAct.Grasp, 2f, "Over");
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Hands], Is.EqualTo(2));
            Assert.That(Health(One), Is.EqualTo(76f));
            yield return For(1f);
            yield return Into(KeeperPart.Crown, KeeperAct.Grasp);
            yield return Act(KeeperAct.Grasp, 0f, Heal);
            Put(One, On(Off(1.6f, -1.6f)));
            Put(Two, On(Off(1.6f, 1.6f)));
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 3f, "Both strike", () =>
            {
                if (Brain.Time > 1.6f)
                {
                    Keys.Stick = (Brain.Position - At(One)).normalized * 0.4f;
                    Pad.Stick = (Brain.Position - At(Two)).normalized * 0.4f;
                    Keys.Held = Pad.Held = frame++ % 6 < 3 ? PlayMode.Act.Light : PlayMode.Act.None;
                }
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Grasp));
        }

        [UnityTest]
        public IEnumerator Flail_ComesAfterYou_AndAnyParryOpensHim()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Flail] >= 2, 14f, "It hits");
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            yield return While(() => Brain.Act == KeeperAct.Open, 14f, "Parried", () =>
            {
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Flail));
        }

        [UnityTest]
        public IEnumerator OneDown_NoLampBurns_HeLightsTheWay_AndTheFallenOneGetsUp()
        {
            yield return Into(KeeperPart.Crown);
            Two.Drain(9999f);
            yield return Act(KeeperAct.Guide, 1f, Heal);
            Assert.That(Brain.Lamps, Is.Empty);
            Put(One, Two.transform.position + Vector3.right);
            yield return While(() => !Two.IsDead, 6f, "Helped up", Heal);
            yield return While(() => Brain.Act != KeeperAct.Guide, 2f, "He goes on");
        }

        // ---- Alone ----------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Alone_BothHooksOneAfterTheOther_YourOwnEcho_AndTheEndByYourself()
        {
            yield return Enter(two: false);
            yield return Into(KeeperPart.Hooks, KeeperAct.Both, two: false);
            yield return While(() => Brain.Act == KeeperAct.Open, 14f, "Both parried", () => Parry(Pad, 0));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Both));
            Assert.That(One.ParriesLanded, Is.EqualTo(2));
            Pad.Held = PlayMode.Act.None;
            yield return Into(KeeperPart.Hooks, KeeperAct.Bind, two: false);
            yield return While(() => Brain.TiedToEcho, 14f, "Tied to an echo", Heal);
            Brain.Wanted = KeeperAct.Dance;
            yield return While(() => Brain.Act == KeeperAct.Open && Brain.Opening == KeeperOpening.Trip, 9f, "Round him, and he falls", () =>
            {
                Heal();
                Vector2 off = At(One) - Brain.Position;
                float turn = Mathf.Atan2(off.x, off.y) + 1.1f;
                Run(Pad, Brain.Position + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * 2.4f - At(One));
            });
            Pad.Stick = Vector2.zero;
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart, two: false);
            yield return Act(KeeperAct.Beam, 0.4f, Heal);
            Vector2 behind = Quaternion.Euler(0f, 0f, -Brain.BeamHeading - 180f) * Vector2.up;
            Put(One, On(behind * 1.5f));
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 1.5f, "One blow from behind", () =>
            {
                Pad.Stick = -At(One).normalized * 0.4f;
                Pad.Held = frame++ % 6 < 3 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Pad.Held = PlayMode.Act.None;
            Pad.Stick = Vector2.zero;
            yield return Into(KeeperPart.Crown, KeeperAct.Flail, two: false, fewer: 1);
            yield return Act(KeeperAct.Flail, 0.3f, Heal);
            Brain.Parried(KeeperBlow.Flail, 0);
            yield return For(0.4f);
            Brain.Strike(0, -Brain.Forward, false, 900f, out _);
            yield return Act(KeeperAct.KneelHold, 0f);
            Put(One, On(Off(0.2f, 1.5f)));
            yield return While(() => Brain.Stage == KeeperStage.LettingGo, 3f, "Beside him alone");
        }
    }
}
