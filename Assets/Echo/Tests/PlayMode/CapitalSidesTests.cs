using System.Collections;
using System.Linq;
using Echo.Capital;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The last choice with three and four: one place for several, the fight of one side against the other, and the one for the crown.</summary>
    public class CapitalSidesTests : PartyHands
    {
        CapitalChoice _choice;
        GameSettings _before;

        LastChoice Choice => _choice.Choice;
        LastDuel Duel => _choice.Duel;

        public override void Setup()
        {
            base.Setup();
            _before = SettingsService.Current.Clone();
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            SettingsService.Set(_before);
            base.TearDown();
        }

        IEnumerator AtTheChoice(int players)
        {
            Time.captureFramerate = 60;
            yield return LoadFor(SceneNames.OldCapital, players);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            SendGuardsAway();
            var isle = Object.FindAnyObjectByType<CapitalIsle>();
            for (int i = 0; i < 3; i++)
            {
                isle.LoosenNext();
            }

            yield return AllUntil(() => isle.IsDown, 12f, "The isle is down");

            // They come here without having met the double: it would begin as soon as the duel takes them into its hall.
            Object.FindAnyObjectByType<CapitalHall>().Double.enabled = false;
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), new Vector3(i * 2f - players + 1f, 2.2f, 222f));
            }

            yield return AllFor(0.1f);
            yield return AllUntil(() => !isle.Look.Holds, 16f, "The camera comes back");
            _choice = Object.FindAnyObjectByType<CapitalChoice>();
            _choice.Open();
            yield return AllFor(0.3f);
        }

        /// <summary>All of them go where they want to, beside each other, and set their signs one after the other.</summary>
        IEnumerator Choose(params Side[] sides)
        {
            for (int i = 0; i < sides.Length; i++)
            {
                int row = sides.Count(side => side == sides[i]), place = sides.Take(i).Count(side => side == sides[i]);
                Put(Player(i), _choice.PlaceOf(sides[i]) + Vector3.right * (place - (row - 1) * 0.5f));
            }

            yield return AllFor(0.2f);
            for (int i = 0; i < sides.Length; i++)
            {
                int who = i;
                Hands[who].Held = Act.Jump;
                yield return AllUntil(() => Choice.Sign(who) == sides[who], 2.5f, $"Player {who + 1} sets their sign");
                Hands[who].Held = Act.None;
                yield return AllFrame();
            }
        }

        IEnumerator Divided(params Side[] sides)
        {
            yield return AtTheChoice(sides.Length);
            yield return Choose(sides);
            Assert.That(Choice.Divides, Is.True);
            yield return AllUntil(() => _choice.IsDuel, 3f, "They want different things");
            yield return AllUntil(() => Duel.IsFighting, 9f, "And fight for it");
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.08f;

        static bool IsSeen(PlayerController player) => player.GetComponentsInChildren<Renderer>(true).Any(part => part.enabled && (part is MeshRenderer || part is SkinnedMeshRenderer));

        static HitInfo BlowOf(int who) => new HitInfo(10f, AttackKind.Light, 0, Vector3.right, 0f, attackerIndex: who);

        // ---- The places -----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator ThreeInOnePlace_HaveAnArcEach_AndEndItThereTogether()
        {
            yield return AtTheChoice(3);
            ChoiceSpot tree = _choice.SpotOf(Side.LetGo);
            for (int i = 0; i < 3; i++)
            {
                Put(Player(i), _choice.PlaceOf(Side.LetGo) + Vector3.right * (i - 1f));
            }

            yield return AllFor(1.2f);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(tree.ArcShare(i), Is.EqualTo(1f / 3f).Within(0.02f), $"Player {i + 1}'s arc");
                Assert.That(Near(tree.ArcColor(i), Player(i).Color), Is.True, $"In player {i + 1}'s colour");
            }

            yield return Choose(Side.LetGo, Side.LetGo, Side.LetGo);
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo));
            Assert.That(WhoIsLeft.Only, Is.Zero, "All of them are in it");
        }

        // ---- The fight ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator OneAgainstThree_AsStrongAsTheyAre_AndAllThreeBurst()
        {
            yield return Divided(Side.HoldOn, Side.LetGo, Side.LetGo, Side.LetGo);
            Assert.That(Player(0).transform.position.x, Is.LessThan(Duel.Middle.x - 1f));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(i == 0 || Player(i).transform.position.x > Duel.Middle.x + 1f, Is.True, $"Player {i + 1} stands on their side");
                Assert.That(Duel.LightOf(i).Shown, Is.GreaterThan(0.9f), $"Player {i + 1} has the light of their side");
                Assert.That(Duel.Bars.ShownFraction(i), Is.EqualTo(1f).Within(0.01f));
            }

            Assert.That(Duel.Bars.LengthOf(0), Is.GreaterThan(Duel.Bars.LengthOf(1) * 2.9f), "One long bar against three short ones");
            ScreenRoom.LeavesTheEdgeAlone(Duel.Bars, 4);

            // A blow of the one lands, and what it costs is counted for them alone.
            Put(Player(0), Duel.Middle + Vector3.left);
            Put(Player(1), Duel.Middle + Vector3.right * 0.4f);
            Put(Player(2), Duel.Middle + new Vector3(6f, 0f, 2f));
            Put(Player(3), Duel.Middle + new Vector3(6f, 0f, -2f));
            int frame = 0;
            yield return AllUntil(() =>
            {
                Player(0).transform.rotation = Quaternion.LookRotation(Vector3.right);
                Hands[0].Held = frame++ % 8 < 4 ? Act.Light : Act.None;
                return Duel.Bout.Left(1) < 1f;
            }, 3f, "It lands");
            Hands[0].Held = Act.None;
            Assert.That(Duel.Bout.TurnOn(1), Is.EqualTo(0));
            yield return AllFor(1.2f);

            // Whose turn it is, asked of the body itself.
            var one = Player(0).GetComponent<DuelBody>();
            Assert.That(one.IsHitBy(BlowOf(1)) && one.IsHitBy(BlowOf(2)) && one.IsHitBy(BlowOf(3)), Is.True);
            Duel.Bout.TakeTurn(2, 0);
            Assert.That(one.IsHitBy(BlowOf(2)), Is.True);
            Assert.That(one.IsHitBy(BlowOf(1)) || one.IsHitBy(BlowOf(3)), Is.False, "Not all three at once");

            Duel.Bout.Hit(1, 5f);
            yield return AllFor(0.2f);
            Assert.That(Player(1).IsDead, Is.True);
            Assert.That(Duel.IsFighting, Is.True, "Two are left of them");
            Put(Player(2), Player(1).transform.position + Vector3.right);
            yield return AllFor(4f);
            Assert.That(Player(1).IsDead, Is.True, "Nobody helps them up");
            Assert.That(Player(1).IsDowned, Is.False, "And nothing says that one could");
            Assert.That(Duel.LightOf(1).Shown, Is.Zero);

            Duel.Bout.Hit(2, 5f);
            Duel.Bout.Hit(3, 5f);
            yield return AllUntil(() => Duel.Winner != Side.None, 1f, "It is decided");
            Assert.That(Duel.Winner, Is.EqualTo(Side.HoldOn));
            yield return AllUntil(() => Duel.Now == LastDuel.Part.Over, 14f, "They burst, and the crown is back");
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            Assert.That(Duel.King, Is.Zero, "There is nobody they would have to fight for the crown");
            Assert.That(Duel.Bout.EachForThemselves, Is.False);
            Assert.That(WhoIsLeft.Only, Is.EqualTo(1), "Player 1 alone");
            Assert.That(IsSeen(Player(0)), Is.True);
            for (int i = 1; i < 4; i++)
            {
                Assert.That(Player(i).IsDead, Is.True);
                Assert.That(IsSeen(Player(i)), Is.False, $"Nothing is left of player {i + 1}");
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TwoAgainstTwo_OnesOwnSideIsNeverStruck_AndWhoFellForTheWinnersGetsUp()
        {
            yield return Divided(Side.LetGo, Side.HoldOn, Side.LetGo, Side.HoldOn);
            Put(Player(0), Duel.Middle + Vector3.left * 3f);
            Put(Player(2), Duel.Middle + Vector3.left * 1.7f);
            Put(Player(1), Duel.Middle + new Vector3(6f, 0f, 2f));
            Put(Player(3), Duel.Middle + new Vector3(6f, 0f, -2f));
            int blows = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                Player(0).transform.rotation = Quaternion.LookRotation(Vector3.right);
                Hands[0].Held = frame % 8 < 4 ? Act.Light : Act.None;
                blows += Player(0).IsAttacking ? 1 : 0;
                yield return AllFrame();
            }

            Hands[0].Held = Act.None;
            Assert.That(blows, Is.GreaterThan(10));
            Assert.That(Duel.Bout.Left(2), Is.EqualTo(1f), "It goes right through them");

            Duel.Bout.Hit(0, 5f);
            yield return AllFor(0.5f);
            Assert.That(Player(0).IsDead, Is.True);
            Assert.That(Duel.IsFighting, Is.True);
            Duel.Bout.Hit(1, 5f);
            Duel.Bout.Hit(3, 5f);
            yield return AllUntil(() => Duel.Now == LastDuel.Part.Over, 14f, "It ends");
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo));
            Assert.That(Duel.King, Is.EqualTo(-1), "The tree has room for all of them");
            Assert.That(WhoIsLeft.Only, Is.EqualTo(1 + 4), "Both of the side, also the one who fell for it");
            foreach (int i in new[] { 0, 2 })
            {
                Assert.That(Player(i).IsDead, Is.False, $"Player {i + 1} stands");
                Assert.That(Player(i).enabled && Player(i).GetComponent<EchoCaster>().enabled && IsSeen(Player(i)), Is.True);
            }

            Assert.That(Player(1).IsDead && Player(3).IsDead, Is.True);
            Assert.That(IsSeen(Player(1)) || IsSeen(Player(3)), Is.False);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EverybodyDownAtOnce_BeginsAnewWithAll_AlsoWithWhoeverLayThereBefore()
        {
            yield return Divided(Side.HoldOn, Side.LetGo, Side.LetGo);
            Duel.Bout.Hit(2, 5f);
            yield return AllFor(0.5f);
            Assert.That(Player(2).IsDead, Is.True);
            Player(0).Drain(9999f);
            Player(1).Drain(9999f);
            yield return AllUntil(() => Party.Players.All(player => !player.IsDead), 2f, "All of them are up again");
            yield return AllFor(0.5f);
            Assert.That(Duel.IsFighting, Is.True);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(Duel.Bout.Left(i), Is.EqualTo(1f), $"Player {i + 1}: a whole life");
                Assert.That(Player(i).enabled, Is.True);
                Assert.That(Player(i).Flask.Charges, Is.EqualTo(1));
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SomebodyLeavesInTheMiddleOfIt_AndTheirSideGoesOn()
        {
            yield return Divided(Side.HoldOn, Side.LetGo, Side.LetGo);
            InputSystem.RemoveDevice(Devices[2]);
            Hands.RemoveAt(2);
            yield return null;
            Party.GoOnWithoutPad();
            yield return AllFor(1f);
            Assert.That(Party.Players.Count, Is.EqualTo(2));
            Assert.That(Duel.IsFighting, Is.True, "One of them is still there");
            Duel.Bout.Hit(0, 9f);
            yield return AllUntil(() => Duel.Now == LastDuel.Part.Over, 14f, "It ends");
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo));
            Assert.That(WhoIsLeft.Only, Is.EqualTo(2), "Player 2 alone: the third has left");
        }

        // ---- Only one can be king -------------------------------------------------------------------------------------------

        /// <summary>All of this side fight each other for the crown now, and each of them begins with the same.</summary>
        IEnumerator ForTheCrown(params int[] seats)
        {
            yield return AllUntil(() => Duel.Now == LastDuel.Part.Sinks, 9f, "The crown goes down between them");
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            Assert.That(Duel.IsDecided, Is.False);
            yield return AllUntil(() => Duel.IsFighting, 9f, "And they fight for it");
            Assert.That(Duel.Bout.EachForThemselves, Is.True);
            Assert.That(Duel.King, Is.EqualTo(-1));
            foreach (int i in seats)
            {
                Assert.That(Duel.Bout.TakesPart(i) && Duel.Bout.Lives(i) == 1f, Is.True, $"Player {i + 1} fights, with one life");
                Assert.That(Duel.Bout.FoesOf(i), Is.EqualTo(seats.Length - 1), $"Player {i + 1} against all the others");
                Assert.That(Player(i).Life.Health.Fraction, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Player(i).Flask.Charges, Is.EqualTo(1));
                EchoCharges charges = Player(i).GetComponent<EchoCaster>().Charges;
                Assert.That(charges.Ready, Is.EqualTo(charges.Max));
                Assert.That(Player(i).InputSource.Scripted, Is.Null, $"Nobody leads player {i + 1} any more");
                Assert.That(Duel.LightOf(i).Shown, Is.GreaterThan(0.9f));
                Assert.That(Near(Duel.LightOf(i).Color, Player(i).Color), Is.True, $"Player {i + 1} stands in their own colour");
                if (seats.Length == 2)
                {
                    Assert.That(Duel.Bars.LengthOf(i), Is.EqualTo(Duel.Bars.LengthOf(seats[0])).Within(0.1f));
                }
            }

            yield return AllFor(0.5f);
            ScreenRoom.LeavesTheEdgeAlone(Duel.Bars, Party.Players.Count);
        }

        /// <summary>It is over, and nobody but this one is there any more.</summary>
        IEnumerator OnlyTheKing(int seat, bool overHead = true)
        {
            yield return AllUntil(() => Duel.Now == LastDuel.Part.Over, 14f, "It ends");
            Assert.That(Duel.King, Is.EqualTo(seat));
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            Assert.That(WhoIsLeft.Only, Is.EqualTo(1 << seat), $"Player {seat + 1} alone is in the ending");
            Assert.That(Enumerable.Range(0, Party.Players.Count).Where(i => IsSeen(Player(i))), Is.EqualTo(new[] { seat }));
            Assert.That(Player(seat).IsDead, Is.False);
            Assert.That(!overHead || Vector3.Distance(Duel.CrownAt, Player(seat).transform.position + Vector3.up * 2.3f) < 0.6f, Is.True, "And has it over their head");
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator TheThroneHasWon_AndThoseWhoStillStand_FightEachOtherForIt()
        {
            yield return Divided(Side.HoldOn, Side.HoldOn, Side.LetGo, Side.HoldOn);
            Duel.Bout.Hit(1, 9f);
            Duel.Bout.Hit(0, 0.4f);
            yield return AllFor(0.5f);
            Assert.That(Player(1).IsDead, Is.True);
            Duel.Bout.Hit(2, 9f);
            yield return ForTheCrown(0, 3);
            Assert.That(Duel.Bout.TakesPart(1) || Duel.Bout.TakesPart(2), Is.False);
            Assert.That(Player(1).IsDead, Is.True, "Whoever fell before has no part in it, also on the side that has won");
            Assert.That(IsSeen(Player(2)), Is.False);

            // They were on one side; now a blow lands.
            Put(Player(0), Duel.Middle + Vector3.left);
            Put(Player(3), Duel.Middle + Vector3.right * 0.4f);
            int frame = 0;
            yield return AllUntil(() =>
            {
                Player(0).transform.rotation = Quaternion.LookRotation(Vector3.right);
                Hands[0].Held = frame++ % 8 < 4 ? Act.Light : Act.None;
                return Duel.Bout.Left(3) < 1f;
            }, 3f, "It lands");
            Hands[0].Held = Act.None;
            yield return AllFrame();
            Duel.Bout.Hit(0, 9f);
            yield return OnlyTheKing(3);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator AllOfThemWantTheThrone_AndExactlyOneIsLeft([Values(3, 4)] int players)
        {
            yield return AtTheChoice(players);
            yield return Choose(Enumerable.Repeat(Side.HoldOn, players).ToArray());
            Assert.That(Choice.IsMade && !Choice.Divides, Is.True);
            yield return ForTheCrown(Enumerable.Range(0, players).ToArray());

            // Whoever strikes is open for the others, and whoever was struck isn't, for a moment.
            Duel.Bout.TakeTurn(0, 1);
            Assert.That(Player(1).GetComponent<DuelBody>().IsHitBy(BlowOf(2)), Is.False);
            Assert.That(Player(0).GetComponent<DuelBody>().IsHitBy(BlowOf(2)), Is.True);
            Duel.Bout.Hit(1, 9f);
            yield return AllFor(0.5f);
            Assert.That(Player(1).IsDead && Duel.IsFighting, Is.True);
            for (int i = 0; i < players; i++)
            {
                // All the others in the same moment.
                Duel.Bout.Hit(i, 9f);
            }

            yield return AllFor(0.3f);
            Assert.That(Duel.IsFighting, Is.True, "That decides nothing");
            for (int i = 0; i < players - 1; i++)
            {
                Duel.Bout.Hit(i, 9f);
            }

            yield return OnlyTheKing(players - 1);
        }

        /// <summary>T wants the throne, G the tree, player 1 first. Nobody helps it along here, but for the first fight of four: there the one before the tree has lost most of it already.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator PlayedByPeople_ItComesToAnEnd_AndNeverToTwoKings([Values("TG", "TT", "TTT", "TTTG")] string wants)
        {
            Side[] sides = wants.Select(one => one == 'T' ? Side.HoldOn : Side.LetGo).ToArray();
            yield return AtTheChoice(sides.Length);
            yield return Choose(sides);
            var fight = new PairPlaythroughDuel(PairSkill.Of(PairLevel.VerySkilled), 7, Duel, Party.Players);
            bool crown = false, weakened = false;
            for (float t = 0f; t < 300f && Duel.Now != LastDuel.Part.Over; t += Time.deltaTime)
            {
                if (Duel.IsFighting && !weakened)
                {
                    weakened = true;
                    if (sides.Length == 4)
                    {
                        Duel.Bout.Hit(3, 2.8f);
                    }
                }

                crown |= Duel.IsFighting && Duel.Bout.EachForThemselves;
                fight.Tick();
                for (int i = 0; i < sides.Length; i++)
                {
                    fight.Frame(Hands[i], Player(i), i, sides.Length);
                }

                yield return AllFrame();
            }

            foreach (TestControls hands in Hands)
            {
                hands.Held = Act.None;
                hands.Stick = Vector2.zero;
            }

            Assert.That(Duel.Now, Is.EqualTo(LastDuel.Part.Over), "It comes to an end");
            Assert.That(fight.Won, Is.True);
            if (Choice.Ending == Side.LetGo)
            {
                Assert.That(wants, Does.Contain("G"));
                Assert.That(Duel.King, Is.EqualTo(-1));
                yield break;
            }

            Assert.That(crown || wants == "TG" || Party.Players.Count == 4, Is.True, "They have fought for the crown");
            yield return OnlyTheKing(Duel.King, overHead: crown);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator SomebodyLeavesTheFightForTheCrown_AndItGoesOnWithoutThem()
        {
            yield return AtTheChoice(3);
            yield return Choose(Side.HoldOn, Side.HoldOn, Side.HoldOn);
            yield return ForTheCrown(0, 1, 2);
            InputSystem.RemoveDevice(Devices[2]);
            Hands.RemoveAt(2);
            yield return null;
            Party.GoOnWithoutPad();
            yield return AllFor(1f);
            Assert.That(Party.Players.Count, Is.EqualTo(2));
            Assert.That(Duel.IsFighting, Is.True, "Two are still there");
            Duel.Bout.Hit(0, 9f);
            yield return OnlyTheKing(1);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator NobodyFightsForIt_AndTheCrownComesDownToWhoeverIsNearest()
        {
            yield return AtTheChoice(3);
            yield return Choose(Side.HoldOn, Side.HoldOn, Side.HoldOn);
            yield return ForTheCrown(0, 1, 2);
            Put(Player(1), Duel.Middle + Vector3.forward);
            Duel.Bout.Settle(98f);
            yield return AllUntil(() => Duel.Bout.CrownDown > 0f, 4f, "It doesn't wait for ever");
            Assert.That(Duel.IsFighting, Is.True);
            yield return AllUntil(() => Duel.IsDecided, 12f, "And they have it");
            yield return OnlyTheKing(1);
        }
    }
}
