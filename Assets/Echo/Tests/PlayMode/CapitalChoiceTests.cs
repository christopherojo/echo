using System.Collections;
using System.Linq;
using Echo.Capital;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The last choice as one plays it: the two places, one's own sign, the fight if the two don't agree or both want the crown, and the time in which nobody decides.</summary>
    public class CapitalChoiceTests : InTheCapital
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

        IEnumerator AtTheChoice(bool together = true)
        {
            Time.captureFramerate = 60;
            yield return Arrive(together);
            NobodyElse();
            for (int i = 0; i < 3; i++)
            {
                _isle.LoosenNext();
            }

            yield return Until(() => _isle.IsDown, 12f, "The isle is down");

            // They come here without having met the double: it would begin as soon as the duel takes them into its hall.
            The<CapitalHall>().Double.enabled = false;
            Put(One, new Vector3(-1.5f, 2.2f, 222f));
            if (together)
            {
                Put(Two, new Vector3(1.5f, 2.2f, 222f));
            }

            yield return Seen();
            _choice = The<CapitalChoice>();
            _choice.Open();
            yield return For(0.3f);
        }

        /// <summary>Holds the button until the sign is set.</summary>
        IEnumerator Sign(TestControls hands, int who, Side side)
        {
            hands.Held = Act.None;
            yield return Frame();
            hands.Held = Act.Jump;
            yield return Until(() => Choice.Sign(who) == side, 2.5f, $"Player {who + 1} sets their sign");
            hands.Held = Act.None;
            yield return Frame();
        }

        /// <summary>One for the throne, two for the tree, and the fight has begun.</summary>
        IEnumerator Divided()
        {
            yield return AtTheChoice();
            yield return Divide();
        }

        IEnumerator Divide()
        {
            Put(One, _choice.PlaceOf(Side.HoldOn));
            Put(Two, _choice.PlaceOf(Side.LetGo));
            yield return For(0.2f);
            yield return Sign(Keys, 0, Side.HoldOn);
            yield return Sign(Pad, 1, Side.LetGo);
            Assert.That(Choice.Divides, Is.True);
            yield return Until(() => _choice.IsDuel, 3f, "They want different things");
            yield return Until(() => Duel.IsFighting, 9f, "And fight for it");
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

        IEnumerator TheEnding() => UntilReal(() => StageTravel.Showing == StageTravel.Part.Story, 12f, "The ending's pages");

        // ---- The places -----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheSameSide_EndsItThere_AndStandingAloneDecidesNothing()
        {
            yield return AtTheChoice();

            // Two is nearer and goes first, or One would walk into them. The crown's stand is solid: One goes round the front of it.
            yield return WalkTo(Pad, Two, _choice.PlaceOf(Side.LetGo) + Vector3.right, 6f);
            yield return WalkTo(Keys, One, new Vector3(3.5f, 2.2f, 222.5f), 6f);
            yield return WalkTo(Keys, One, _choice.PlaceOf(Side.LetGo) + Vector3.left, 6f);
            yield return For(4f);
            Assert.That(Choice.At(0), Is.EqualTo(Side.LetGo));
            Assert.That(Choice.At(1), Is.EqualTo(Side.LetGo));
            Assert.That(Choice.IsMade, Is.False, "They only stand there");
            yield return Sign(Keys, 0, Side.LetGo);
            yield return For(0.5f);
            Assert.That(_choice.Signs.ShowsChoiceOf(0), Is.True, "One's own sign is seen in one's corner");
            Assert.That(_choice.Signs.ShowsChoiceOf(1), Is.False);
            Assert.That(Choice.IsMade, Is.False);
            yield return Sign(Pad, 1, Side.LetGo);
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo));
            Assert.That(StageTravel.IsTravelling, Is.False, "First they see it");
            yield return TheEnding();
            Assert.That(Object.FindAnyObjectByType<Echo.Story.StoryPagePlayer>(), Is.Not.Null);
            Assert.That(WhoIsLeft.Only, Is.Zero, "Both are in it");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ThePlace_TakesTheColourOfWhoeverStandsThere()
        {
            yield return AtTheChoice();
            ChoiceSpot throne = _choice.SpotOf(Side.HoldOn), tree = _choice.SpotOf(Side.LetGo);
            Put(One, _choice.PlaceOf(Side.HoldOn) + Vector3.left);
            yield return For(1.2f);
            Assert.That(Near(throne.ColorOf(0), One.Color) && Near(throne.ColorOf(1), One.Color), Is.True, "All of it is theirs");
            Assert.That(throne.Strength(0), Is.GreaterThan(tree.Strength(0) * 2f));
            Put(Two, _choice.PlaceOf(Side.HoldOn) + Vector3.right);
            yield return For(1.2f);
            Assert.That(Near(throne.ColorOf(0), One.Color) && Near(throne.ColorOf(1), Two.Color), Is.True, "Half and half");
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.08f;

        [UnityTest, Timeout(180000)]
        public IEnumerator ASign_IsTakenBackWithAnotherPress_AndNobodyJumps()
        {
            yield return AtTheChoice();
            Put(One, _choice.PlaceOf(Side.HoldOn));
            yield return For(0.3f);
            float stood = One.transform.position.y;
            yield return Sign(Keys, 0, Side.HoldOn);
            Assert.That(One.transform.position.y, Is.EqualTo(stood).Within(0.1f), "The button is no jump here");
            yield return For(0.3f);
            Keys.Held = Act.Jump;
            yield return Until(() => Choice.Sign(0) == Side.None, 0.5f, "Taken back");
            yield return For(2f);
            Assert.That(Choice.Sign(0), Is.EqualTo(Side.None), "Holding on after that sets nothing");
            Keys.Held = Act.None;
            yield return For(0.2f);

            Put(One, _choice.PlaceOf(Side.LetGo));
            yield return For(0.2f);
            yield return Sign(Keys, 0, Side.LetGo);
            Assert.That(Choice.IsMade, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Alone_OnesOwnSignIsEnough()
        {
            yield return AtTheChoice(together: false);
            Put(One, _choice.PlaceOf(Side.HoldOn));
            yield return For(3f);
            Assert.That(Choice.IsMade, Is.False);
            yield return Sign(Keys, 0, Side.HoldOn);
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            yield return TheEnding();
            Assert.That(Duel.Now, Is.EqualTo(LastDuel.Part.None), "There is nobody to fight");
        }

        // ---- What one sees beforehand ---------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator BeforeTheThrone_TheFriendWaits_AndBeforeTheTree_OnlyDarkEarth()
        {
            yield return AtTheChoice();
            ChoiceVision throne = _choice.VisionOf(Side.HoldOn), tree = _choice.VisionOf(Side.LetGo);
            Assert.That(throne.IsShown && tree.IsShown, Is.True);
            yield return For(5f);
            Assert.That(throne.Friend.Fade, Is.EqualTo(1f).Within(0.01f));
            Vector3 way = One.transform.position - throne.Friend.transform.position, other = Two.transform.position - throne.Friend.transform.position;
            way = way.sqrMagnitude < other.sqrMagnitude ? way : other;
            way.y = 0f;
            Assert.That(Vector3.Angle(throne.Friend.transform.forward, way), Is.LessThan(10f), "He looks at whoever is nearest");
            Assert.That(tree.Friend, Is.Null);
            Assert.That(tree.Now.Sunk, Is.EqualTo(1f));
            Assert.That(tree.GetComponentsInChildren<Light>().All(lamp => lamp.intensity < 0.01f), Is.True, "Its light has gone out");
            Assert.That(tree.GetComponentsInChildren<MeshRenderer>().Count(part => part.enabled && part.name == "Dark Earth"), Is.EqualTo(1));
        }

        // ---- Nobody decides -------------------------------------------------------------------------------------------------

        /// <summary>So much of the time has gone by.</summary>
        void Skip(float until)
        {
            while (_choice.Waited.Time < until)
            {
                _choice.Waited.Tick(0.1f);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator NobodyDecides_TheYearsGoBy_AndItEndsWithoutThem()
        {
            yield return AtTheChoice();
            Put(Two, _choice.PlaceOf(Side.LetGo));
            yield return For(0.2f);
            yield return Sign(Pad, 1, Side.LetGo);
            float before = _choice.Waited.Time;
            Assert.That(before, Is.LessThan(12f), "It has only begun");
            Assert.That(_choice.Years.Night, Is.Zero, "And nothing is seen of it");
            yield return For(1f);
            Assert.That(_choice.Waited.Time, Is.EqualTo(before + 1f).Within(0.1f), "The sign of one doesn't stop it");

            Echo.Session.GamePause.Pause();
            before = _choice.Waited.Time;
            for (int i = 0; i < 30; i++)
            {
                yield return Frame();
            }

            Assert.That(_choice.Waited.Time, Is.EqualTo(before), "It stands still with the game");
            Echo.Session.GamePause.Resume();

            Skip(38f);
            float darkest = 0f, brightest = 1f;
            for (float t = 0f; t < 14f; t += Time.deltaTime)
            {
                darkest = Mathf.Max(darkest, _choice.Years.Night);
                brightest = Mathf.Min(brightest, t > 5f ? _choice.Years.Night : 1f);
                yield return Frame();
            }

            Assert.That(darkest, Is.GreaterThan(0.8f), "It is night, ");
            Assert.That(brightest, Is.LessThan(0.2f), "and day again");
            Assert.That(_choice.Years.Dull, Is.GreaterThan(0.4f), "The crown has lost its shine");
            Assert.That(_choice.Years.MossOf(0), Is.GreaterThan(0.7f), "And they have stood there for long");
            Assert.That(Choice.IsMade, Is.False);

            Skip(59.8f);
            yield return Until(() => Choice.IsMade, 1f, "It is decided without them");
            Assert.That(Choice.IsMissed, Is.True);
            Assert.That(Choice.Ending, Is.EqualTo(Side.Neither));
            Vector3 stood = One.transform.position;
            Keys.Stick = Vector2.up;
            yield return Until(() => StageTravel.IsTravelling, 6f, "They go");
            Keys.Stick = Vector2.zero;
            Assert.That(Vector3.Distance(One.transform.position, stood), Is.LessThan(0.3f), "And can't do anything about it");
            Assert.That(Duel.Now, Is.EqualTo(LastDuel.Part.None));
            Assert.That(WhoIsLeft.Only, Is.Zero, "Nobody has lost");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheyDecideAtTheVeryEnd_AndItIsDayAgain()
        {
            yield return AtTheChoice();
            Put(One, _choice.PlaceOf(Side.LetGo) + Vector3.left);
            Put(Two, _choice.PlaceOf(Side.LetGo) + Vector3.right);
            yield return For(0.2f);
            yield return Sign(Pad, 1, Side.LetGo);
            Skip(59.7f);
            yield return Sign(Keys, 0, Side.LetGo);
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo), "Whoever has begun is let finish");
            Assert.That(Choice.IsMissed, Is.False);
            yield return Until(() => _choice.Years.Night < 0.05f || StageTravel.IsTravelling, 3f, "Day");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FarFromThePlaces_NoTimeRunsOut()
        {
            yield return AtTheChoice();
            Put(One, Well + Vector3.back * 4f);
            Put(Two, Well + Vector3.back * 4f + Vector3.right * 2f);
            yield return Frame();
            float before = _choice.Waited.Time;
            yield return For(1f);
            Assert.That(_choice.Waited.Time, Is.EqualTo(before));
        }

        // ---- The places are solid -------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator ThroneAndTree_AreAsSolidAsTheyLook()
        {
            yield return AtTheChoice();
            foreach ((TestControls hands, PlayerController player, float x) in new[] { (Keys, One, -12.5f), (Pad, Two, 12.5f) })
            {
                Put(player, new Vector3(x, 2.2f, 227f));
                hands.Stick = Vector2.up;
            }

            yield return For(3f);
            Keys.Stick = Pad.Stick = Vector2.zero;
            Vector3 one = One.transform.position, two = Two.transform.position;
            Assert.That(one.y, Is.GreaterThan(2.55f), "On the throne's steps, not in them");
            Assert.That(one.z, Is.LessThan(230.4f), "And not in the throne");
            Assert.That(two.z, Is.LessThan(231.8f), "Before the tree's root, or on it");
            foreach (Vector3 at in new[] { one, two })
            {
                bool inside = Physics.OverlapSphere(at + Vector3.up * 0.9f, 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(body => body.GetComponentInParent<PlayerController>() == null);
                Assert.That(inside, Is.False, "Nobody stands in anything");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SomebodyLeaves_WhileTheyThinkItOver()
        {
            yield return AtTheChoice();
            Put(Two, _choice.PlaceOf(Side.LetGo));
            yield return For(0.2f);
            yield return Sign(Pad, 1, Side.LetGo);
            yield return Leaves();
            yield return OnlyOne(() => Choice.Players == 1, 1f, "They think it over once more");
            Assert.That(Choice.IsMade, Is.False);
            Put(One, _choice.PlaceOf(Side.HoldOn));
            yield return OnlyOne(null, 0.3f, "");
            Keys.Held = Act.Jump;
            yield return OnlyOne(() => Choice.IsMade, 2.5f, "Whoever stays decides");
            Keys.Held = Act.None;
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
        }

        /// <summary>The second pad is pulled out, and the other one goes on without it.</summary>
        IEnumerator Leaves()
        {
            InputSystem.RemoveDevice(InputSystem.GetDevice<Gamepad>());
            yield return null;
            Party.GoOnWithoutPad();
            yield return null;
            Assert.That(Party.Players.Count, Is.EqualTo(1));
        }

        /// <summary>With the keyboard alone: the pad is gone.</summary>
        IEnumerator OnlyOne(System.Func<bool> done, float maxSeconds, string what)
        {
            for (float t = 0f; t < maxSeconds && (done == null || !done()); t += Time.deltaTime)
            {
                Keys.Send();
                yield return null;
            }

            Assert.That(done == null || done(), Is.True, what);
        }

        // ---- The fight between the two --------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator DifferentSides_AreFoughtOut_AndTheLoserBurstsLikeAnEcho([Values(0, 1)] int winner)
        {
            yield return Divided();
            PlayerController strong = Party.Players[winner], weak = Party.Players[1 - winner];
            TestControls hands = winner == 0 ? Keys : Pad;
            int downs = Party.Stats.For(1 - winner).TimesDown;
            Assert.That(One.transform.position.x, Is.LessThan(Duel.Middle.x), "Each stands on the side of what they fight for");
            Assert.That(Two.transform.position.x, Is.GreaterThan(Duel.Middle.x));
            Assert.That(Duel.Bars.Shown, Is.GreaterThan(0.9f));
            Assert.That(Duel.LightOf(0), Is.Null, "Each is a side of their own, in their own colour");
            if (winner == 0)
            {
                ScreenRoom.LeavesTheEdgeAlone(Duel.Bars, 2);
            }

            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.LessThan(8f));

            Put(strong, Duel.Middle + Vector3.left);
            Put(weak, Duel.Middle + Vector3.right * 0.4f);
            float whole = Duel.Bout.Left(1 - winner);
            yield return Strike(hands, strong, weak.transform.position, () => Duel.Bout.Left(1 - winner) < whole, 3f, "A blow lands on the partner");
            Assert.That(Duel.Bout.Left(winner), Is.EqualTo(1f), "And not on oneself");
            Assert.That(Duel.Bout.Left(1 - winner), Is.GreaterThan(0.4f), "One blow is never most of it");
            Duel.Bout.Hit(1 - winner, Duel.Bout.Left(1 - winner) - 0.02f);
            yield return Frame();

            int frame = 0;
            yield return Until(() =>
            {
                Vector3 way = weak.transform.position - strong.transform.position;
                Turn(strong, weak.transform.position);
                hands.Stick = way.magnitude > 1.6f ? new Vector2(way.x, way.z).normalized : Vector2.zero;
                hands.Held = frame++ % 8 < 4 && way.magnitude < 2f ? Act.Light : Act.None;
                return Duel.Winner != Side.None;
            }, 8f, "It is decided");
            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            Assert.That(Duel.Winner, Is.EqualTo(Duel.Bout.SideOf(winner)));
            yield return For(0.2f);
            Assert.That(Choice.Ending, Is.EqualTo(winner == 0 ? Side.HoldOn : Side.LetGo));
            Assert.That(strong.GetComponent<DuelBody>(), Is.Null, "Nobody can hurt the other any more");
            Assert.That(weak.IsDead, Is.True);
            Put(strong, weak.transform.position + Vector3.right);
            yield return Until(() => Duel.Now == LastDuel.Part.Over, 12f, "They burst, and the crown is back");
            Assert.That(weak.IsDead, Is.True, "Nobody gets up from that");
            Assert.That(strong.IsDead, Is.False);
            Assert.That(weak.GetComponentsInChildren<Renderer>(true).Any(part => part.enabled && !(part is ParticleSystemRenderer)), Is.False, "Nothing is left of them");
            Assert.That(WhoIsLeft.Only, Is.EqualTo(winner + 1), "Whoever draws the end knows it");
            Assert.That(Party.Stats.For(1 - winner).TimesDown, Is.EqualTo(downs), "That is nobody's to count");
            yield return TheEnding();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BothWantTheThrone_AndFightForIt_AndOnlyOneIsKing()
        {
            yield return AtTheChoice();
            One.Life.Health.Set(12f);
            Put(One, _choice.PlaceOf(Side.HoldOn) + Vector3.left);
            Put(Two, _choice.PlaceOf(Side.HoldOn) + Vector3.right);
            yield return For(0.2f);
            yield return Sign(Keys, 0, Side.HoldOn);
            yield return Sign(Pad, 1, Side.HoldOn);
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            Assert.That(_choice.Signs.ShowsChoiceOf(0), Is.True);
            yield return Until(() => Duel.Now == LastDuel.Part.Sinks, 4f, "But it isn't over");
            Assert.That(StageTravel.IsTravelling, Is.False);
            yield return Until(() => Duel.IsFighting, 9f, "Only one can be king");
            BothAreWhole();
            Assert.That(_choice.Signs.ShowsChoiceOf(0) || _choice.Signs.ShowsChoiceOf(1), Is.False, "Nobody is on anybody's side");
            Assert.That(One.transform.position.x < Duel.Middle.x && Two.transform.position.x > Duel.Middle.x, Is.True, "Each where their corner is");
            yield return For(0.5f);
            ScreenRoom.LeavesTheEdgeAlone(Duel.Bars, 2);
            Put(Two, Duel.Middle + Vector3.right);
            Put(One, Duel.Middle + Vector3.left * 0.4f);
            yield return Strike(Pad, Two, One.transform.position, () => Duel.Bout.Left(0) < 1f, 3f, "A blow lands on the partner");
            Duel.Bout.Hit(0, 9f);
            yield return Until(() => Duel.Now == LastDuel.Part.Over, 12f, "One is left");
            Assert.That(Duel.King, Is.EqualTo(1));
            Assert.That(WhoIsLeft.Only, Is.EqualTo(2), "Player 2 alone is in the ending");
            Assert.That(One.IsDead && !Two.IsDead, Is.True);
            yield return TheEnding();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator BothFallInTheSameMoment_AndTheNextBlowDecides()
        {
            yield return Divided();
            Duel.Bout.Hit(0, 5f);
            Duel.Bout.Hit(1, 5f);
            yield return For(0.3f);
            Assert.That(Duel.IsFighting, Is.True, "Blows of one moment don't end it");
            One.Drain(9999f);
            Two.Drain(9999f);
            yield return Until(() => !One.IsDead && !Two.IsDead, 2f, "Both up again");
            Assert.That(Duel.IsFighting, Is.True);
            yield return For(0.5f);
            BothAreWhole();
            Duel.Bout.Hit(0, 5f);
            yield return Until(() => Duel.Now == LastDuel.Part.Over, 14f, "Then it ends");
            Assert.That(Choice.Ending, Is.EqualTo(Side.LetGo));
        }

        void BothAreWhole()
        {
            for (int i = 0; i < 2; i++)
            {
                PlayerController player = Party.Players[i];
                Assert.That(Duel.Bout.Left(i), Is.EqualTo(1f), $"Player {i + 1}: a whole life");
                Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f).Within(0.001f));
                Assert.That(player.Flask.Charges, Is.EqualTo(1), $"Player {i + 1}: one flask");
                Echo.Echoes.EchoCharges charges = player.GetComponent<Echo.Echoes.EchoCaster>().Charges;
                Assert.That(charges.Ready, Is.EqualTo(charges.Max), $"Player {i + 1}: every echo");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator BothBeginItWithTheSame_WhateverTheyBroughtAlong()
        {
            yield return AtTheChoice();
            One.Life.Health.Set(12f);
            One.Flask.SetCharges(0);
            Two.Flask.SetCharges(3);
            Two.GetComponent<Echo.Echoes.EchoCaster>().Charges.Restore(0);
            yield return Divide();
            BothAreWhole();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AParry_CostsNobodyAnything_ButLeavesTheOtherOneOpen()
        {
            yield return Divided();
            Put(One, Duel.Middle + Vector3.left * 0.8f);
            Put(Two, Duel.Middle + Vector3.right * 0.8f);
            yield return For(0.2f);
            int parries = Two.ParriesLanded, frame = 0;
            yield return Until(() =>
            {
                Turn(One, Two.transform.position);
                Turn(Two, One.transform.position);
                Keys.Held = frame % 40 < 4 ? Act.Light : Act.None;
                Pad.Held = One.IsAttacking && frame % 8 < 4 ? Act.Parry : Act.None;
                frame++;
                return Two.ParriesLanded > parries;
            }, 20f, "The partner's blow is turned away");
            Keys.Held = Pad.Held = Act.None;
            float left = Duel.Bout.Left(0);
            yield return For(0.4f);
            Assert.That(Duel.Bout.Left(0), Is.EqualTo(left), "It costs nothing");
            Assert.That(One.IsStunned, Is.True, "But they stagger");
            yield return Until(() => !One.IsStunned, 1.5f, "Not for long");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SomebodyLeavesInTheMiddleOfIt_AndTheOtherOneDecides()
        {
            yield return Divided();
            yield return For(0.5f);
            yield return Leaves();
            yield return OnlyOne(() => Duel.Now == LastDuel.Part.Over, 8f, "It doesn't wait for anybody who is gone");
            Assert.That(Choice.Ending, Is.EqualTo(Side.HoldOn));
            for (float t = 0f; t < 12f && StageTravel.Showing != StageTravel.Part.Story; t += Time.unscaledDeltaTime)
            {
                Keys.Send();
                yield return null;
            }

            Assert.That(StageTravel.Showing, Is.EqualTo(StageTravel.Part.Story));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SomebodyWhoTakesNoDamage_CanStillBeBeaten()
        {
            TestingCheats.For(1).DamageTaken = 0f;
            yield return Divided();
            Put(One, Duel.Middle + Vector3.left);
            Put(Two, Duel.Middle + Vector3.right * 0.4f);
            yield return Strike(Keys, One, Two.transform.position, () => Duel.Bout.Left(1) < 1f, 3f, "It counts here");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Outside_TheTwoCantHurtEachOther()
        {
            yield return AtTheChoice();
            Put(One, new Vector3(0f, 1f, 200f));
            Put(Two, new Vector3(0f, 1f, 201.4f));
            yield return For(0.3f);
            float whole = Two.Life.Health.Current;
            for (int frame = 0; frame < 120; frame++)
            {
                Turn(One, Two.transform.position);
                Keys.Held = frame % 8 < 4 ? Act.Light : Act.None;
                yield return Frame();
            }

            Keys.Held = Act.None;
            Assert.That(Two.Life.Health.Current, Is.EqualTo(whole));
            Assert.That(Two.GetComponent<DuelBody>(), Is.Null);
        }
    }
}
