using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Echoes;
using Echo.Menus;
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
            Vector2 from = ComesFrom(Brain, id) ?? Brain.Position;
            hands.Stick = time > 0.35f ? Turns(Party.Players[id], from - At(Party.Players[id])) : Vector2.zero;
            hands.Held = time > 0f && time <= 0.09f ? PlayMode.Act.Parry : PlayMode.Act.None;
        }

        void Run(TestControls hands, Vector2 way) => hands.Stick = way.normalized;

        IEnumerator Beaten(KeeperAct act, Action each = null) => While(() => Brain.Act != act, 6f, $"{act} is over", each);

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
        public IEnumerator EverybodyDown_TheyBeginAgainAtItsBeginning_AndOnlyTheTestingSwitchKeepsThePart([Values] bool keeps)
        {
            TestingCheats.KeepBossProgress = keeps;
            KeeperPart part = keeps ? KeeperPart.Hooks : KeeperPart.Pole;
            yield return Into(KeeperPart.Hooks, fewer: 1);
            int lost = 0;
            Fight.Lost += () => lost++;
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return While(() => lost == 1, 3f, "He has won");
            Assert.That(Brain.Stage, Is.EqualTo(KeeperStage.Away));
            Assert.That(Brain.Pieces, Is.EqualTo(keeps ? 6 : KeeperBrain.AllPieces));
            Assert.That(Brain.Part, Is.EqualTo(part));
            yield return While(() => !One.IsDead, 8f, "They come back");
            Put(One, On(new Vector2(0f, -10f)));
            yield return While(() => Brain.Stage == KeeperStage.Fight, 1f, "At once");
            Assert.That(Brain.Part, Is.EqualTo(part));
            Assert.That(Brain.Size, Is.EqualTo(Fight.Config.SizeOf(part)).Within(0.001f));
        }

        [TearDown]
        public void SwitchOff() => TestingCheats.KeepBossProgress = false;

        [UnityTest]
        public IEnumerator TheLastPiece_TheEchoBursts_HeLiesThereDead_AndTheLampsBurnWarm()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Reap, fewer: 1);
            Vector3? crown = null;
            Fight.Beaten += at => crown = at;
            yield return ParryTheGreatOne(KeeperBlow.Reap, Heal);
            Vector3? free = null;
            Fight.CrownFreed += at => free = at;
            yield return For(0.4f);
            FellAPiece();
            Assert.That(Brain.Pieces, Is.Zero);
            Assert.That(Brain.Share, Is.Zero);
            yield return While(() => free != null, 6f, "It bursts, and the crown is free");
            Assert.That(Brain.HasBurst, Is.True);
            Assert.That(Time.timeScale, Is.LessThan(1f), "One sees it slowly");
            Assert.That(free.Value.y - Fight.Middle.y, Is.GreaterThan(2f));
            Vector3 lies = Fight.Keeper.Man.Position;
            Assert.That(Vector3.ProjectOnPlane(lies - Fight.Middle, Vector3.up).magnitude, Is.GreaterThan(Fight.Radius), "Out of the ring");
            Assert.That(Mathf.Abs(lies.y - Fight.Middle.y), Is.LessThan(1f), "On the ground there");
            yield return While(() => crown != null, 9f, "It is over");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That((crown.Value - lies).magnitude, Is.LessThan(1.2f));
            yield return For(2f);
            Assert.That(Fight.Keeper.Man.Clip, Is.EqualTo("Dead"));
            Assert.That(Fight.Keeper.Man.Position, Is.EqualTo(lies), "He doesn't get up");
            Assert.That(Fight.GetComponentsInChildren<KeeperLampLight>().All(lamp => lamp.Violet < 0.1f), "They burn warm again");
            Assert.That(Fight.Keeper.GetComponentsInChildren<SkinnedMeshRenderer>().Any(part => part.enabled), Is.False, "Nothing is left of the great echo");
            Assert.That(Fight.Bar.IsShown, Is.False);
        }

        [UnityTest]
        public IEnumerator APieceStruckOut_FallsToTheFloor_FliesBackAsHeDraws_AndHeIsLarger()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Swing, fewer: 1);
            yield return ParryTheGreatOne(KeeperBlow.Lantern, Heal);
            yield return For(0.3f);
            Put(One, On(Off(1.2f)));
            float share = Brain.Share;
            yield return Tap(Keys, PlayMode.Act.Light, () => Brain.Share < share, 1.2f, "A light cut on his breast");
            FellAPiece();
            yield return For(0.3f);
            Assert.That(Fight.Keeper.Crown.Lying, Is.EqualTo(1));
            yield return While(() => Brain.Act == KeeperAct.Break, 2f, "The pole breaks");
            Heal();
            float left = Brain.Share;
            yield return For(1.2f);
            Assert.That(Brain.Drawing, Is.EqualTo(1f), "He draws from the crown");
            yield return While(() => Brain.Act != KeeperAct.Break, 2f, "He has grown");
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f), "It hurts nobody");
            Assert.That(Brain.Share, Is.EqualTo(left).Within(0.001f), "And gives him nothing back");
            Assert.That(Fight.Keeper.Crown.Lying, Is.Zero, "It is whole again");
            Assert.That(Brain.Part, Is.EqualTo(KeeperPart.Hooks));
            Assert.That(Fight.Keeper.transform.localScale.x, Is.EqualTo(Fight.Config.SizeHooks).Within(0.01f));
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
            Assert.That(Brain.Share, Is.InRange(0.98f, 0.9999f), "A little of it counts all the same");
            Assert.That((One.transform.position - from).magnitude, Is.InRange(2.5f, 5.5f));
        }

        // ---- First part -----------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Swing_HitsWithThePoleAndThenTheLantern_AndParryingTheLanternAsItComesBackOpensHim()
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
            bool only = false;
            yield return While(() => Brain.Act == KeeperAct.SwingBack, 3f, "The first is only stopped, and it comes back", () =>
            {
                Parry(id == 0 ? Keys : Pad, id);
                only |= Party.Players[id].ParriesLanded > 0;
            });
            Assert.That(only, "It was parried");
            Assert.That(Health(Party.Players[id]), Is.EqualTo(100f), "And that took all of it; the pole doesn't reach so far");
            yield return While(() => Brain.Act == KeeperAct.Open, 3f, "Parried once more", () => Parry(id == 0 ? Keys : Pad, id));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Lantern));
        }

        /// <summary>Near him the pole comes past before the lantern. Their sign counts down to the lantern, and whoever goes by it loses nothing.</summary>
        [UnityTest]
        public IEnumerator Swing_WhoeverStandsNearAndGoesByTheSign_IsNotHurtByThePoleEither()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Swing);
            yield return Act(KeeperAct.Swing, 0f, Heal);
            int id = Brain.TargetId;
            PlayerController near = Party.Players[id];
            Put(near, On(Off(2f)));
            Put(Party.Players[1 - id], On(Off(-9f)));
            yield return While(() => Brain.Act == KeeperAct.Open, 5f, "Both parried", () => Parry(id == 0 ? Keys : Pad, id));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Lantern));
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Pole], Is.GreaterThanOrEqualTo(1), "It did come past them");
            Assert.That(Health(near), Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator DropAndProd()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Drop);
            yield return Act(KeeperAct.Drop, 0f, Heal);
            Put(One, On(Off(2.4f)));
            Put(Two, On(Off(-9f)));
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Drop] > 0, 2f, "It comes down on them");
            Assert.That(Health(One), Is.EqualTo(100f - Fight.Config.Drop.Damage));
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
            Assert.That(Health(near), Is.EqualTo(100f - Fight.Config.Prod.Damage));
            yield return For(0.3f);
            Assert.That((At(near) - stood).magnitude, Is.EqualTo(Fight.Config.Prod.Push).Within(0.5f), "Pushed away, and the lantern still reaches them");
        }

        /// <summary>It took the place of the round swing in this part: what reaches whoever keeps away.</summary>
        [UnityTest]
        public IEnumerator Cast_HitsWhoeverStandsFarOff_AndParryingItOpensHim()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Cast);
            yield return Act(KeeperAct.Cast, 0f, Heal);
            PlayerController meant = Party.Players[Brain.TargetId], other = Party.Players[1 - Brain.TargetId];
            Assert.That((At(meant) - Brain.Position).magnitude, Is.GreaterThan(Fight.Config.Lantern.Reach + 0.5f), "No swing reaches them there");
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Cast] > 0, 2f, "It comes down on them");
            yield return Beaten(KeeperAct.Cast);
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Cast], Is.EqualTo(1));
            Assert.That(Health(meant), Is.EqualTo(100f - Fight.Config.Cast.Damage));
            Assert.That(Health(other), Is.EqualTo(100f), "Three metres beside them nobody is hit");
            yield return Into(KeeperPart.Pole, KeeperAct.Cast);
            yield return While(() => Brain.Act == KeeperAct.Open, 14f, "Parried", () =>
            {
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Lantern));
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f));
        }

        [UnityTest]
        public IEnumerator Cast_HeDragsItHome_OverWhoeverStandsInTheWay_NotWhoeverJumps()
        {
            yield return Into(KeeperPart.Pole, KeeperAct.Cast);
            yield return Act(KeeperAct.Cast, KeeperMoves.CastLeaves, Heal);

            // It is on its way, and lands where they were.
            Vector2 lands = Brain.CastTo;
            Put(One, On(Vector2.Lerp(lands, Brain.Position, 0.35f)));
            Put(Two, On(Vector2.Lerp(lands, Brain.Position, 0.65f)));
            Heal();
            yield return Beaten(KeeperAct.Cast, () => Pad.Held = Brain.TimeToHeavy(1, At(Two)) is > 0f and < 0.2f ? PlayMode.Act.Jump : PlayMode.Act.None);
            Pad.Held = PlayMode.Act.None;
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Cast], Is.Zero, "It came down on nobody");
            Assert.That(Health(One), Is.EqualTo(100f - Fight.Config.Haul.Damage));
            Assert.That(Health(Two), Is.EqualTo(100f), "Over it");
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
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Both.Damage));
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
            Assert.That(Health(One), Is.EqualTo(100f - Fight.Config.Snatch.Damage));
            Assert.That(Health(Two), Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator Spin_HitsAlsoBehindHim_AndWhoeverIsOutOfItsReachIsSafe()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Spin, fewer: 1);
            yield return Act(KeeperAct.Spin, KeeperMoves.SpinFrom - 0.2f, Heal);
            Put(One, On(Off(-1.2f * Brain.Size)));
            Put(Two, On(Off(-(Fight.Config.Spin.Reach * Brain.Size + 1.5f))));
            Heal();
            yield return Beaten(KeeperAct.Spin);
            Assert.That(Health(One), Is.LessThan(100f));
            Assert.That(Health(Two), Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator Fetch_HaulsWhoeverKeepsAwayToHisFeet_AndParryingItOpensHim()
        {
            // So far off, whatever he does, that only something he throws gets there.
            Action keepsAway = () =>
            {
                Heal();
                Put(One, On(Brain.Position + new Vector2(-1.5f, -7.5f)));
                Put(Two, On(Brain.Position + new Vector2(1.5f, -7.5f)));
            };
            yield return Into(KeeperPart.Hooks, KeeperAct.Fetch);
            yield return Act(KeeperAct.Fetch, 0f, keepsAway);
            PlayerController meant = Party.Players[Brain.TargetId], other = Party.Players[1 - Brain.TargetId];
            Assert.That((At(meant) - Brain.Position).magnitude, Is.GreaterThan(Fight.Config.FetchNear - 0.5f));
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Fetch] > 0, 2f, "The hook has them");
            Assert.That(Health(meant), Is.EqualTo(100f - Fight.Config.Fetch.Damage));
            yield return While(() => (At(meant) - Brain.Position).magnitude < Fight.Config.ReelsTo + 0.5f, KeeperMoves.HookHolds + Fight.Config.ReelTakes + 0.2f, "He hauls them in");
            Assert.That(Health(other), Is.EqualTo(100f));
            yield return Into(KeeperPart.Hooks, KeeperAct.Fetch);
            yield return Act(KeeperAct.Fetch, 0f, keepsAway);
            yield return While(() => Brain.Act == KeeperAct.Open, 3f, "Parried", () =>
            {
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.One));
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f));
        }

        [UnityTest]
        public IEnumerator Rake_TheChainComesThroughWhoeverStands_AndUnderWhoeverJumps()
        {
            yield return Into(KeeperPart.Hooks, KeeperAct.Rake);
            yield return Act(KeeperAct.Rake, 0f, Heal);
            Put(One, On(Off(4f, 1.2f)));
            Put(Two, On(Off(4f, -1.2f)));
            Heal();
            yield return Beaten(KeeperAct.Rake, () => Keys.Held = Brain.TimeToHeavy(0, At(One)) is > 0f and < 0.2f ? PlayMode.Act.Jump : PlayMode.Act.None);
            Keys.Held = PlayMode.Act.None;
            Assert.That(Health(One), Is.EqualTo(100f), "Over it");
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Rake.Damage));
        }

        // ---- An echo of himself ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator HisOwnEcho_StrikesWhoeverStands([Values(KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part)
        {
            BossChain.Singly = false; // it only comes in a real fight
            yield return Into(part);
            KeeperSelf self = null;
            int struck = 0;
            Func<int> blows = () => Fight.HitsBy[(int)KeeperBlow.Self] + Fight.HitsBy[(int)KeeperBlow.SelfDrop];
            // Whoever his own blow has just thrown is spared for a moment, by his echo as well: that one doesn't count.
            yield return While(() => blows() > struck && Mathf.Min(Health(One), Health(Two)) <= 100f - Fight.Config.SelfShare * Fight.Config.Repeats(self.Kind).Damage + 0.01f, 90f, "It strikes one of them, and that costs them as much as it should", () =>
            {
                Heal();
                struck = blows();
                self = Brain.Self ?? self;
            });
            Assert.That(self.Struck, Is.True);
        }

        /// <summary>A blade that holds its swing, and an echo of theirs that is there before it strikes: each of the two breaks it.</summary>
        [UnityTest]
        public IEnumerator HisOwnEcho_BreaksOnABlade_AndOnAnEchoOfTheirs([Values] bool echoes)
        {
            BossChain.Singly = false; // it only comes in a real fight
            yield return Into(KeeperPart.Hooks);
            KeeperSelf self = null;
            int broken = 0, sent = -1;
            bool recorded = false;
            float worn = 0f;
            Fight.Happened += one =>
            {
                // As he falls open it goes as well: that isn't meant.
                if (one.Kind == KeeperEventKind.SelfBreaks && Brain.Act != KeeperAct.Open && self.Struck != echoes)
                {
                    broken++;
                    worn = Fight.Keeper.Strain.Share;
                }
            };
            yield return While(() => broken > 0, 120f, "It breaks", () =>
            {
                Heal();
                Keys.Held = Pad.Held = PlayMode.Act.None;
                Keys.Stick = Pad.Stick = Vector2.zero;
                self = Brain.Self ?? self;
                if (Brain.Self == null || self.Struck)
                {
                    recorded = false;
                    return;
                }

                PlayerController who = Party.Players[self.TargetId];
                TestControls hands = self.TargetId == 0 ? Keys : Pad;
                float left = self.StrikesAt - self.Time;
                if (!echoes)
                {
                    float cuts = Brain.TimeToSelf(self.TargetId, At(who), heavy: false);
                    hands.Stick = left > 0.2f ? Turns(who, self.At - At(who)) : Vector2.zero;
                    hands.Held = cuts > 0f && cuts <= 0.09f ? PlayMode.Act.Parry : PlayMode.Act.None;
                    return;
                }

                // The button, one cut, the button again: so short an echo is there in time.
                EchoCaster own = Echoes(who);
                bool records = own.Phase == EchoPhase.Recording;
                sent = recorded && !records ? self.Number : sent;
                recorded = records;
                if (sent == self.Number || !records && left < 1f)
                {
                    return;
                }

                if (!records && own.Charges.Ready == 0)
                {
                    GiveEcho(who);
                }

                hands.Stick = Turns(who, self.At - At(who));
                hands.Held = Time.frameCount % 4 >= 2 ? PlayMode.Act.None : records && own.Recording.FirstHit < 0f ? PlayMode.Act.Light : PlayMode.Act.Echo;
            });
            Assert.That(One.ParriesLanded + Two.ParriesLanded > 0, Is.EqualTo(!echoes));
            Assert.That(worn > 0f, Is.EqualTo(echoes), "Splinters of it stick in him, but only when an echo has broken it");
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
        public IEnumerator Lighthouse_StrikesAtTheRim_AndEveryBlowPutsOutAFlame_UntilHeIsOpen()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart);
            Put(One, On(new Vector2(0f, -16f)));
            Put(Two, On(new Vector2(15f, 0f)));
            yield return Act(KeeperAct.BeamEnd, 0f);
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Beam], Is.GreaterThanOrEqualTo(2));
            Assert.That(Health(One), Is.LessThan(100f));
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart);
            yield return Act(KeeperAct.Beam, 0.4f, Heal);
            float side = 999f;
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 6f, "It goes out", () =>
            {
                // On the two dark sides, wherever they are by now.
                if (Mathf.Abs(Mathf.DeltaAngle(side, Brain.BeamHeading)) > 35f)
                {
                    side = Brain.BeamHeading;
                    Vector2 dark = Quaternion.Euler(0f, 0f, -side - 90f) * Vector2.up;
                    Put(One, On(dark * 1.5f));
                    Put(Two, On(-dark * 1.5f));

                    // Being put somewhere turns them north, and a cut that has begun would go past him.
                    One.transform.rotation = Quaternion.LookRotation(new Vector3(-dark.x, 0f, -dark.y));
                    Two.transform.rotation = Quaternion.LookRotation(new Vector3(dark.x, 0f, dark.y));
                }

                // One cut after the other: hammering the button would lose the combo.
                Run(Keys, -At(One));
                Run(Pad, -At(Two));
                Keys.Held = Pad.Held = frame++ % 24 < 4 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Beam));
        }

        [UnityTest]
        public IEnumerator LampForYou_DrinksOfYou_TheOtherOnePutsItOut_AndYouGetItBack_ElseItIsHis()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.LightLamp);
            yield return While(() => Brain.Lamps.Count > 0, 12f, "A lamp", Heal);
            KeeperLampFor lamp = Brain.Lamps[0];
            Brain.Wanted = KeeperAct.Bind; // he can't do that here: he only drifts about
            yield return For(1.5f);
            PlayerController owner = Party.Players[lamp.Owner], partner = Party.Players[1 - lamp.Owner];
            TestControls hands = lamp.Owner == 0 ? Pad : Keys;
            Assert.That(owner.LightShare, Is.LessThan(0.9f));
            Assert.That(partner.LightShare, Is.EqualTo(1f));
            Assert.That(Health(owner), Is.LessThan(100f), "It drinks");
            Assert.That(Health(partner), Is.EqualTo(100f));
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
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Lamp), "His own light went out with it");
            float weak = Health(owner);
            yield return While(() => Health(owner) > weak, 2f, "And they get some of it back");
            yield return Into(KeeperPart.Crown, KeeperAct.LightLamp);
            yield return While(() => Brain.Lamps.Count > 0, 12f, "Another lamp", Heal);
            owner = Party.Players[Brain.Lamps[0].Owner];
            Brain.Wanted = KeeperAct.Bind; // he can't do that here: he only drifts about
            owner.Life.Health.Set(30f);
            float least = 30f, most = 0f;
            int[] struck = (int[])Fight.HitsBy.Clone();
            yield return While(() => Brain.Lamps.Count == 0, 9f, "It burns down", () =>
            {
                if ((At(owner) - Brain.Position).magnitude < 5f)
                {
                    // Only the lamp is meant here, not his pole.
                    Put(owner, On(-Brain.Position.normalized * 8f));
                }

                float now = Health(owner);
                most = Mathf.Max(most, least - now);
                least = now;
            });
            string by = string.Join(", ", Fight.HitsBy.Select((hits, i) => (hits: hits - struck[i], blow: (KeeperBlow)i)).Where(one => one.hits > 0).Select(one => $"{one.blow} {one.hits}"));
            Assert.That(owner.IsDead, Is.False, $"No lamp takes the very last of anybody: {by}, {Brain.Act}");
            Assert.That(least, Is.EqualTo(1f).Within(0.01f));
            Assert.That(most, Is.LessThan(8f), "And never much at once");
        }

        [UnityTest]
        public IEnumerator HisBar_SaysThreeParts_AndForHisEcho_ItIsFullAgain()
        {
            yield return Enter(two: true);
            Assert.That(Fight.Bar.IsShown, Is.False);
            yield return Into(KeeperPart.Hooks, fewer: 1);
            yield return For(0.2f);
            Assert.That(Fight.Bar.IsShown, Is.True);
            Assert.That(Fight.Bar.Shown, Is.EqualTo(Brain.Share).Within(0.02f));
            Assert.That(Fight.Bar.Marks.Count, Is.EqualTo(2), "Three parts, and not a word of what comes then");
            Assert.That(Fight.Bar.Marks, Is.Ordered.Descending);
            Assert.That(Fight.Bar.Shown, Is.InRange(Fight.Bar.Marks[1], Fight.Bar.Marks[0]), "Between the first two marks");
            Assert.That(Fight.Bar.GetComponentsInChildren<UnityEngine.UI.Text>(true).Where(text => text.name != "Name In Ink"), Is.Empty, "No words but his name");
            yield return Into(KeeperPart.Echo);
            yield return For(0.5f);
            Assert.That(Fight.Bar.Shown, Is.EqualTo(1f).Within(0.02f));
            Assert.That(Fight.Bar.Marks.Count, Is.EqualTo(1), "Two halves");
        }

        [UnityTest]
        public IEnumerator HoldsYouBoth_DrawsYouIn_AndTheirBlowsOpenHim_ElseHisHandsClose()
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
            Put(One, On(Off(1f, -1.1f)));
            Put(Two, On(Off(1f, 1.1f)));

            // One cut after the other, as somebody does who watches what they do; hammering the button would lose the combo.
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 4f, "Both strike", () =>
            {
                if (Brain.Time > 0.8f)
                {
                    Keys.Stick = (Brain.Position - At(One)).normalized * 0.4f;
                    Pad.Stick = (Brain.Position - At(Two)).normalized * 0.4f;
                    Keys.Held = Pad.Held = frame++ % 24 < 4 ? PlayMode.Act.Light : PlayMode.Act.None;
                }
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Grasp));
        }

        [UnityTest]
        public IEnumerator Flail_ComesAfterYou_AndOnlyParryingTheLastStrokeOpensHim()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Flail] >= 2, 14f, "It hits");
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            float last = 0f;
            yield return While(() => Brain.Act == KeeperAct.Open, 25f, "Parried", () =>
            {
                Heal();
                last = Brain.Act == KeeperAct.Flail ? Brain.Time : last;
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(last, Is.GreaterThan(KeeperMoves.Flail[KeeperMoves.Flail.Length - 1] - 0.05f), "He went on after the others");
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Flail));
        }

        [UnityTest]
        public IEnumerator OneDown_NoLampBurns_HeLeavesThemAlone_AndTheFallenOneGetsUp()
        {
            yield return Into(KeeperPart.Crown);
            yield return While(() => Brain.TargetId == 1 && Brain.Act != KeeperAct.Stalk && Brain.Time > 0.3f, 40f, "He goes for the second one", Heal);
            Two.Drain(9999f);
            yield return Frame();
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                Heal();
                Assert.That(Two.IsDead, Is.True);
                Assert.That(Brain.TargetId, Is.EqualTo(0), "From that moment on he goes for the other one");
                Assert.That(Brain.Lamps, Is.Empty);
                yield return Frame();
            }

            Brain.Wanted = KeeperAct.Bind; // he can't do that here: he only drifts about
            yield return While(() => !Two.IsDead, 12f, "Helped up", () =>
            {
                Heal();
                if ((At(One) - At(Two)).magnitude > 1.6f)
                {
                    Put(One, Two.transform.position + Vector3.right);
                }
            });
        }

        [UnityTest]
        public IEnumerator Stomp_TheRingGoesUnderWhoeverJumps()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Stomp);
            yield return Act(KeeperAct.Stomp, KeeperMoves.StompAt - 0.4f, Heal);
            Put(One, On(Off(4f, 0.8f)));
            Put(Two, On(Off(4f, -0.8f)));
            Heal();
            float comes = KeeperMoves.StompAt + 3.4f / Fight.Config.RingSpeed;
            yield return While(() => Brain.Act != KeeperAct.Stomp || Brain.Time > comes + 0.35f, 4f, "The ring has passed", () => Keys.Held = Brain.Time > comes - 0.27f && Brain.Time < comes + 0.1f ? PlayMode.Act.Jump : PlayMode.Act.None);
            Keys.Held = PlayMode.Act.None;
            Assert.That(Health(One), Is.EqualTo(100f), "Over it");
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Stomp.Damage));
        }

        [UnityTest]
        public IEnumerator Pounce_NoBladeHoldsIt_ButWhoeverRollsPastItFindsHimOpen()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Pounce);
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Pounce] > 0, 14f, "It lands on them");
            Assert.That(One.ParriesLanded + Two.ParriesLanded, Is.Zero);
            yield return Into(KeeperPart.Crown, KeeperAct.Pounce);
            float shown = 0f;
            yield return While(() => Brain.Act == KeeperAct.Open, 20f, "He came down on nobody", () =>
            {
                Heal();
                int who = Brain.TargetId;
                TestControls hands = who == 0 ? Keys : Pad;
                Keys.Held = Pad.Held = PlayMode.Act.None;
                Keys.Stick = Pad.Stick = Vector2.zero;
                if (Brain.Act != KeeperAct.Pounce)
                {
                    return;
                }

                shown = Mathf.Max(shown, Brain.TimeToHeavy(who, At(Party.Players[who])));
                Assert.That(Brain.TimeToBlow(who, At(Party.Players[who])), Is.LessThanOrEqualTo(0f), "No gold sign");
                if (Brain.Time > KeeperMoves.PounceAims + 0.05f && Brain.Time < KeeperMoves.PounceAt)
                {
                    hands.Stick = Brain.Right;
                    hands.Held = Brain.Time < KeeperMoves.PounceAims + 0.12f ? PlayMode.Act.Roll : PlayMode.Act.None;
                }
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Missed));
            Assert.That(shown, Is.GreaterThan(0.45f), "And the other sign tells them in time");
        }

        [UnityTest]
        public IEnumerator FoesJoinHimInTheThirdPart_NeverMoreThanTwo_AndGoWhenItEnds()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            Fight.ComesAlone = false;
            yield return For(3f);
            Assert.That(Fight.Company, Is.Empty, "First they see what he has become");
            int most = 0;
            for (float t = 0f; t < 22f; t += Time.deltaTime)
            {
                Heal();
                most = Mathf.Max(most, Fight.Company.Count);
                yield return Frame();
            }

            Assert.That(most, Is.InRange(1, 2));
            Assert.That(Fight.Echoes.Shown, Is.GreaterThanOrEqualTo(8), "And echoes look on round the edge");
            Fight.SkipTo(KeeperPart.Echo);
            yield return For(0.2f);
            Assert.That(Fight.Company, Is.Empty);
        }

        // ---- Last part ------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator HisEchoTearsItselfOut_AndTheManWhoLimpsAwayIsNobodysTarget()
        {
            yield return Into(KeeperPart.Crown, KeeperAct.Flail, fewer: 1);
            yield return ParryTheGreatOne(KeeperBlow.Flail, Heal);
            yield return For(0.4f);
            int ended = 0;
            Fight.Beaten += _ => ended++;
            Fight.CrownFreed += _ => ended++;
            Fight.Lost += () => ended++;
            Fight.Happened += one => ended += one.Kind == KeeperEventKind.ShowsHim || one.Kind == KeeperEventKind.Shattered || one.Kind == KeeperEventKind.Falls || one.Kind == KeeperEventKind.Ended ? 1 : 0;
            bool emptied = false, hidden = false, remembers = false;
            FellAPiece();
            yield return While(() => Brain.Act == KeeperAct.FalseEnd, 3f, "He seems to be dead");
            Heal();
            yield return While(() => Brain.Act == KeeperAct.Tear, 11f, "His echo comes", () =>
            {
                emptied |= Fight.Bar.Shown < 0.01f;
                hidden |= !Fight.Bar.IsShown;
                remembers |= Fight.Keeper.Memory != null && Fight.Keeper.Memory.IsShown;
            });
            Assert.That(emptied && hidden, "His bar runs empty and goes, as if that had been all of him");
            Assert.That(remembers, "The king turns away from him once more");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            yield return While(() => Brain.Act != KeeperAct.Tear, 6f, "It stands there");
            yield return For(0.5f);
            Assert.That(ended, Is.Zero, "Nothing of the end has happened: no crown, no page, no choice");
            Assert.That(Fight.Bar.IsShown, Is.True);
            Assert.That(Fight.Bar.Shown, Is.EqualTo(1f).Within(0.02f), "And his bar is full again");
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f), "It hurts nobody");
            Assert.That(Brain.Size, Is.EqualTo(Fight.Config.SizeEcho).Within(0.001f));
            Assert.That(Brain.HasMan, Is.True);
            Assert.That(Brain.Man.magnitude, Is.InRange(Fight.Radius - 4f, Fight.Radius));
            Brain.Wanted = KeeperAct.Idle; // it only walks
            float share = Brain.Share;
            Put(One, On(Brain.Man - Brain.Man.normalized * 1.2f));
            Put(Two, On(-Brain.Man * 0.8f));
            yield return Frame();
            One.transform.rotation = Quaternion.LookRotation(new Vector3(Brain.Man.x, 0f, Brain.Man.y));
            yield return Do(Keys, PlayMode.Act.Light, () => One.IsAttacking, "Strikes at him");
            yield return For(0.6f);
            Assert.That(Brain.Share, Is.EqualTo(share), "The sword goes past");
            Put(One, On(new Vector2(0f, -4f)));
            float far = Brain.Man.magnitude;
            yield return While(() => Fight.Keeper.Man.Clip == "Limp" && Brain.Man.magnitude > far + 1f, 12f, "He limps away", Heal);
            yield return While(() => Fight.Keeper.Man.Clip == "Dead", 30f, "And lies down", Heal);
            Assert.That(Brain.Man.magnitude, Is.GreaterThan(Fight.Radius + 1.5f), "Out of the ring");
            Assert.That(Fight.Echoes.Shown, Is.GreaterThan(15), "They look on");
            Assert.That(Fight.Echoes.ShownNear(Fight.Keeper.Man.Position, 2f), Is.Zero, "But he dies alone");
        }

        [UnityTest]
        public IEnumerator Stamp_WhoeverJumpsIsOverTheRing_AndTheLanternInTheFloorCanBeStruckOut()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Stamp);
            yield return Act(KeeperAct.Stamp, KeeperMoves.StampAt - 0.35f, Heal);
            Put(One, On(Brain.StuckAt + Brain.Right * 5f));
            Put(Two, On(Brain.StuckAt - Brain.Right * 5f));
            Heal();
            float comes = KeeperMoves.StampAt + 5f / Fight.Config.RingSpeed;
            yield return While(() => Brain.Act == KeeperAct.Stamp && Brain.Time > comes + 0.3f, 3f, "The ring has passed", () => Keys.Held = Brain.Time > comes - 0.27f && Brain.Time < comes + 0.1f ? PlayMode.Act.Jump : PlayMode.Act.None);
            Keys.Held = PlayMode.Act.None;
            Assert.That(Health(One), Is.EqualTo(100f), "Over it");
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Ring.Damage));
            yield return For(0.25f);
            Put(One, On(Brain.StuckAt + Brain.Right * 2f));
            Put(Two, On(Brain.StuckAt - Brain.Right * 2f));
            int frame = 0;
            float share = Brain.Share;
            yield return While(() => Brain.Act == KeeperAct.Open, 3f, "Both strike the lantern", () =>
            {
                Keys.Stick = (Brain.StuckAt - At(One)).normalized * 0.4f;
                Pad.Stick = (Brain.StuckAt - At(Two)).normalized * 0.4f;
                Keys.Held = Pad.Held = frame++ % 24 < 4 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Stuck));
            Assert.That(Brain.Share, Is.LessThan(share), "And every one of those counted");
            Keys.Held = Pad.Held = PlayMode.Act.None;
            yield return While(() => Brain.IsOpen, 1f, "It is down on its knee");
            yield return For(0.3f);
            Assert.That(Fight.Keeper.Heart.y - Fight.Middle.y, Is.LessThan(1.05f * Brain.Size), "Its breast has come down to them");
            Put(One, On(Off(Fight.Config.BodyRadius * Brain.Size + 0.9f)));
            share = Brain.Share;
            Pad.Stick = Vector2.zero;
            yield return While(() => Brain.Share < share, 1.6f, "A cut at it", () =>
            {
                Vector2 way = Brain.Position - At(One);
                Keys.Stick = way.normalized * 0.4f;
                Keys.Held = frame++ % 24 < 4 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
        }

        [UnityTest]
        public IEnumerator Palm_GoesUnderWhoeverJumps()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Palm);
            yield return Act(KeeperAct.Palm, KeeperMoves.PalmFrom - 0.3f, Heal);
            Put(One, On(Off(6f, 0.8f)));
            Put(Two, On(Off(6f, -0.8f)));
            Heal();
            float passes = KeeperMoves.PalmFrom + KeeperMoves.PalmTakes * 0.5f;
            yield return While(() => Brain.Act != KeeperAct.Palm, 4f, "Over", () => Keys.Held = Brain.Time > passes - 0.28f && Brain.Time < passes ? PlayMode.Act.Jump : PlayMode.Act.None);
            Assert.That(Health(One), Is.EqualTo(100f));
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Palm.Damage));
        }

        [UnityTest]
        public IEnumerator Reap_GoesRoundLow_AndWhoeverParriesItHoldsItFast()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Reap);
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Reap] > 0, 20f, "It hits whoever stands there", Heal);
            yield return Into(KeeperPart.Echo, KeeperAct.Reap);
            yield return While(() => Brain.Act == KeeperAct.Open, 20f, "Parried", () =>
            {
                Heal();
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Caught));
        }

        [UnityTest]
        public IEnumerator TheirOwnEchoes_BothParried_OpenItFully_OneParried_HalfWay()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Mirror);
            yield return While(() => Brain.Act == KeeperAct.Open, 20f, "Both parried", () =>
            {
                Parry(Keys, 0);
                Parry(Pad, 1);
            });
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Mirrored));
            Assert.That(Health(One) + Health(Two), Is.EqualTo(200f));
            Keys.Held = Pad.Held = PlayMode.Act.None;
            yield return Into(KeeperPart.Echo, KeeperAct.Mirror);
            yield return While(() => Brain.Act == KeeperAct.Open, 20f, "One parried", () => Parry(Keys, 0));
            Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.HalfMirrored));
            Assert.That(Health(Two), Is.EqualTo(100f - Fight.Config.Mirror.Damage));
        }

        [UnityTest]
        public IEnumerator Leap_CrushesWhoeverStaysUnderIt([Values] bool stays)
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Leap);
            yield return Act(KeeperAct.Leap, 0f, Heal);
            Heal();
            int hits = Fight.HitsBy[(int)KeeperBlow.Leap];
            yield return While(() => Brain.Act != KeeperAct.Leap, 5f, "It is down again", () =>
            {
                // Up the moment its shadow is there.
                Keys.Held = Pad.Held = !stays && Brain.ShadowDark > 0f ? PlayMode.Act.Jump : PlayMode.Act.None;
            });
            Keys.Held = Pad.Held = PlayMode.Act.None;
            Assert.That(Fight.HitsBy[(int)KeeperBlow.Leap] > hits, Is.EqualTo(stays));
        }

        [UnityTest]
        public IEnumerator NearItsEnd_ItCallsThree_OneAfterAnother()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Call, fewer: 1);
            NearlyFells(0.2f);
            var seen = new HashSet<int>();
            int most = 0;
            yield return While(() => seen.Count == 3, 40f, "Three of them", () =>
            {
                Heal();
                seen.UnionWith(Brain.Pasts.Select(past => past.Number));
                most = Mathf.Max(most, Brain.Pasts.Where(past => !past.IsSpent).Count());
            });
            Assert.That(most, Is.LessThanOrEqualTo(2), "The first has gone as the third comes");
        }

        /// <summary>Each of the eight as it is in the game: its own model, its one move, and it is gone.</summary>
        [UnityTest]
        public IEnumerator EchoesOfBeatenBosses_EachDoesItsOneMove_AndIsGone([Values] KeeperPastKind kind)
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Call);
            Brain.WantedPast = kind;
            yield return While(() => Brain.Pasts.Count > 0, 25f, "It comes", Heal);
            Brain.Wanted = KeeperAct.Bind; // it only walks
            yield return Frame();
            KeeperPastBody body = Fight.Pasts.There.Values.Single();
            Assert.That(body.Kind, Is.EqualTo(kind));
            Assert.That(body.GetComponentsInChildren<Collider>(true).Where(one => !one.isTrigger), Is.Empty, "Nothing of it stands in anybody's way; an echo of theirs can strike it all the same");
            Assert.That(body.GetComponentsInChildren<Renderer>().Any(part => part.enabled));
            yield return While(() => Fight.HitsBy[(int)KeeperBlow.Past] > 0, 6f, "It strikes whoever stands there");
            yield return While(() => Brain.Pasts.Count == 0, 5f, "And bursts");
            yield return Frame();
            Assert.That(Fight.Pasts.There, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ItGoesOutside_AFewFoesFight_AndItComesBackWhenTheyHaveFallen()
        {
            yield return Into(KeeperPart.Echo, KeeperAct.Away, fewer: 1);
            Fight.ComesAlone = false;
            int most = 0;
            var came = new System.Collections.Generic.HashSet<Echo.Enemies.Enemy>();
            yield return While(() => Brain.IsOutside, 40f, "It is out there", Heal);
            Assert.That(Brain.Act, Is.EqualTo(KeeperAct.Away));
            Assert.That(Fight.LampsBroken, Is.Zero, "That came with its roar, and here it was left out");
            yield return While(() => Brain.Act == KeeperAct.Leap, 20f, "It comes back", () =>
            {
                Heal();
                most = Mathf.Max(most, Fight.Company.Count(one => one != null && !one.IsDead));
                foreach (Echo.Enemies.Enemy one in Fight.Company)
                {
                    came.Add(one);
                }
            });
            Assert.That(came.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(most, Is.InRange(1, 2), "Never a crowd");
            yield return While(() => Brain.Act != KeeperAct.Leap, 5f, "It is back", Heal);
            Assert.That(Brain.Position.magnitude, Is.LessThan(Fight.Radius));
            Assert.That(Fight.Company, Is.Empty);
        }

        // ---- Alone ----------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Alone_BothHooksOneAfterTheOther_YourOwnEcho_AndTheEnd()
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
            One.transform.rotation = Quaternion.LookRotation(new Vector3(-behind.x, 0f, -behind.y));
            int frame = 0;
            yield return While(() => Brain.Act == KeeperAct.Open, 4f, "Four blows from behind", () =>
            {
                behind = Quaternion.Euler(0f, 0f, -Brain.BeamHeading - 180f) * Vector2.up;
                if (Vector2.Angle(behind, At(One)) > 60f)
                {
                    // Being put somewhere turns them north, and a cut that has begun would go past him.
                    Put(One, On(behind * 1.5f));
                    One.transform.rotation = Quaternion.LookRotation(new Vector3(-behind.x, 0f, -behind.y));
                }

                // One cut after the other: hammering the button would lose the combo.
                Pad.Stick = -At(One).normalized * 0.4f;
                Pad.Held = frame++ % 24 < 4 ? PlayMode.Act.Light : PlayMode.Act.None;
            });
            Pad.Held = PlayMode.Act.None;
            Pad.Stick = Vector2.zero;
            yield return Into(KeeperPart.Echo, KeeperAct.Reap, two: false, fewer: 1);
            yield return ParryTheGreatOne(KeeperBlow.Reap, Heal);
            yield return For(0.4f);
            FellAPiece();
            yield return While(() => Brain.Stage == KeeperStage.Over, 14f, "It is over");
        }
    }
}
