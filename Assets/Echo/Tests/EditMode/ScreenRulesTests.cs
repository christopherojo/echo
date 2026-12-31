using System.Collections.Generic;
using System.Linq;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The colours of the two cloaks, the lettering, and in which order a piece of the crown is told.</summary>
    public class ScreenRulesTests
    {
        [Test]
        public void TwoPlayers_NeverWearTheSameCloak([Values(-1, 1)] int direction, [Values(0, 1)] int player)
        {
            var settings = new GameSettings();
            settings.Sanitize();
            var worn = new HashSet<int>();
            int other = settings.CloakOf(1 - player);
            for (int i = 0; i < CloakColours.Count * 2; i++)
            {
                settings.StepCloak(player, direction, 2);
                Assert.That(settings.CloakOf(player), Is.Not.EqualTo(settings.CloakOf(1 - player)));
                worn.Add(settings.CloakOf(player));
            }

            Assert.That(worn.Count, Is.EqualTo(CloakColours.Count - 1), "All but the other one's.");
            Assert.That(settings.CloakOf(1 - player), Is.EqualTo(other), "Which stays as it is.");
        }

        /// <summary>N398: whoever isn't there keeps no colour from anybody, and never comes in looking like another.</summary>
        [Test]
        public void Alone_EveryCloakIsThere_AndWhoeverStepsInLaterHasAnother([Values(-1, 1)] int direction)
        {
            var settings = new GameSettings();
            var worn = new HashSet<int>();
            for (int i = 0; i < CloakColours.Count; i++)
            {
                settings.StepCloak(0, direction, 1);
                worn.Add(settings.CloakOf(0));
                Assert.That(new HashSet<int> { settings.CloakOne, settings.CloakTwo, settings.CloakThree, settings.CloakFour }.Count, Is.EqualTo(4));
            }

            Assert.That(worn.Count, Is.EqualTo(CloakColours.Count));
        }

        [Test]
        public void ASavedCloakThatCannotBe_IsPutRight()
        {
            var settings = new GameSettings { CloakOne = 99, CloakTwo = 99 };
            settings.Sanitize();
            Assert.That(settings.CloakOne, Is.InRange(0, CloakColours.Count - 1));
            Assert.That(settings.CloakTwo, Is.InRange(0, CloakColours.Count - 1));
            Assert.That(settings.CloakTwo, Is.Not.EqualTo(settings.CloakOne));
        }

        [Test]
        public void Cloaks_AreKeptWithTheSettings()
        {
            var settings = new GameSettings { CloakOne = 4, CloakTwo = 2 };
            var again = JsonUtility.FromJson<GameSettings>(JsonUtility.ToJson(settings));
            Assert.That(again.CloakOne, Is.EqualTo(4));
            Assert.That(again.CloakTwo, Is.EqualTo(2));
            Assert.That(settings.Clone().CloakOne, Is.EqualTo(4));
        }

        [Test]
        public void CloakColours_AreEasyToTellApart()
        {
            for (int a = 0; a < CloakColours.Count; a++)
            {
                for (int b = a + 1; b < CloakColours.Count; b++)
                {
                    Color one = CloakColours.At(a), two = CloakColours.At(b);
                    float apart = new Vector3(one.r - two.r, one.g - two.g, one.b - two.b).magnitude;
                    Assert.That(apart, Is.GreaterThan(0.25f), $"{CloakColours.NameOf(a)} and {CloakColours.NameOf(b)}");
                }
            }
        }

        [Test]
        public void ThePiece_WaitsWhileTheVictoryWordIsOnTheScreen()
        {
            var state = new CrownPieceState();
            state.Call(0.5f);
            for (int i = 0; i < 100; i++)
            {
                state.Tick(0.1f, screenTaken: true);
            }

            Assert.That(state.Phase, Is.EqualTo(CrownPiecePhase.Waiting), "First the one, then the other.");
            Assert.That(state.Light, Is.Zero);
            state.Tick(0.02f, screenTaken: false);
            Assert.That(state.Phase, Is.EqualTo(CrownPiecePhase.Rising));
        }

        [Test]
        public void ThePiece_ComesUp_AndCanBeTakenBeforeItHasSettled()
        {
            var state = new CrownPieceState();
            state.Call(0f);
            state.Tick(0.01f, false);
            Assert.That(state.CanBeTaken, Is.False);
            float highest = 0f;
            for (float t = 0f; t < CrownPieceState.RiseTime + 0.1f; t += 0.02f)
            {
                state.Tick(0.02f, false);
                highest = Mathf.Max(highest, state.Height(0.5f));
            }

            Assert.That(highest, Is.GreaterThan(1.3f), "It leaps up first.");
            Assert.That(state.Phase, Is.EqualTo(CrownPiecePhase.There));
            Assert.That(state.Height(0.5f), Is.EqualTo(1f));
            Assert.That(state.Whole, Is.EqualTo(1f));
            state.Take();
            for (float t = 0f; t < CrownPieceState.GoTime + 0.1f; t += 0.02f)
            {
                state.Tick(0.02f, false);
            }

            Assert.That(state.Phase, Is.EqualTo(CrownPiecePhase.Gone));
            Assert.That(state.IsSeen, Is.False);
        }

        [Test]
        public void TheCrown_WaitsForTheScreen_ThenSettlesOnce_AndGoes()
        {
            var show = new CrownShow();
            Assert.That(show.Tick(5f, screenTaken: true), Is.False);
            Assert.That(show.Time, Is.Zero);
            int settled = 0;
            for (float t = 0f; t < CrownShow.DefaultLength + 0.1f; t += 0.02f)
            {
                settled += show.Tick(0.02f, false) ? 1 : 0;
            }

            Assert.That(settled, Is.EqualTo(1));
            Assert.That(show.Way, Is.EqualTo(1f));
            Assert.That(show.IsOver, Is.True);
            Assert.That(show.Page, Is.Zero);
        }

        static Handwriting Hand()
        {
            const string order = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:%/-'()+!?&";
            return new Handwriting
            {
                Order = order,
                Across = 10,
                Rows = 5,
                From = order.Select(_ => 0.2f).ToArray(),
                To = order.Select(_ => 0.7f).ToArray(),
            };
        }

        [Test]
        public void Lettering_BreaksBetweenWords_AndLeavesMarksOut()
        {
            Handwriting hand = Hand();
            var lines = new List<string>();
            PenLines.Break(hand, "<b>ONE TWO</b> THREE", 0f, lines);
            Assert.That(lines, Is.EqualTo(new[] { "ONE TWO THREE" }));
            PenLines.Break(hand, "ONE TWO THREE", PenLines.Width(hand, "ONE TWO") + 0.01f, lines);
            Assert.That(lines, Is.EqualTo(new[] { "ONE TWO", "THREE" }));
            Assert.That(PenLines.Width(hand, "one"), Is.EqualTo(PenLines.Width(hand, "ONE") * PenLines.Small).Within(0.001f));
            Assert.That(hand.IndexOf('×'), Is.EqualTo(hand.IndexOf('X')));
        }

        [Test]
        public void TheKit_HasALetterForEveryWordOfTheMenus_AndAPictureForEveryGain()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Assert.That(glyphs.Letters.IsReady, Is.True, "Run InterfaceKitBuilder.Build.");
            foreach (string words in LevelsPanel.Stages.Concat(LevelsPanel.Practice).Select(level => level.Title + level.About).Concat(BossStart.All.Select(boss => boss.Title)).Append("1920 x 1080, 80% (V-Sync on) 1.25x & Cheats").Concat(QuestionWords()))
            {
                foreach (char letter in words.Where(letter => letter != ' '))
                {
                    Assert.That(glyphs.Letters.IndexOf(letter), Is.GreaterThanOrEqualTo(0), $"'{letter}' in {words}");
                }
            }

            foreach (UpgradeKind kind in PlayerUpgrades.All)
            {
                Assert.That(glyphs.GainOf(kind), Is.Not.Null, $"{kind}");
            }

            foreach (Sprite one in new[] { glyphs.Title, glyphs.TitleEcho, glyphs.Flask, glyphs.FlaskFull, glyphs.KeyQ, glyphs.KeyTab, glyphs.PadBumper, glyphs.CrossDown, glyphs.Blossom })
            {
                Assert.That(one, Is.Not.Null);
            }
        }

        /// <summary>What is asked before something is lost.</summary>
        static IEnumerable<string> QuestionWords()
        {
            var save = new JourneySaveData();
            yield return LostWords.Quit(SceneNames.Awakening, true, save);
            save.RecordStageReached(SceneNames.Highmarch, 12, 0);
            yield return LostWords.NewJourney(save);
            yield return LostWords.Quit(SceneNames.Highmarch, true, save);
            yield return LostWords.Quit(SceneNames.WarFront, false, save);
            yield return LostWords.Quit(SceneNames.Arena, true, save);
            yield return LostWords.Restart;
            yield return LostWords.Journey(save) + TitleMenu.DeleteLabel + "Delete this journey?";
            yield return JourneysPanel.Name + JourneysPanel.EmptyLabel + JourneysPanel.FinishedLabel + JourneysPanel.DeleteLabel + StoriesPanel.Name + "Stars";
            yield return TitlePair.HoldWord + TitlePair.JoinWords + TitlePair.LeaveWords + TitlePair.PadWords + "Player 1 2 3 4";
            yield return StartPage.PressWord + StartPage.OrWord + StartPage.BeginWords;
            yield return "Begin anew? Begin again? Leave?" + TitleMenu.KeepLabel + TitleMenu.BeginLabel + PauseMenu.StayLabel + PauseMenu.LeaveLabel + PadLostPage.GoOnLabel;
        }

        [Test]
        public void TwoButtonsThatWouldBothDo_TakeTurns_Slowly()
        {
            const float step = 0.02f;
            float before = TitlePair.ShareOfFirst(0f), first = 0f, second = 0f;
            Assert.That(before, Is.EqualTo(1f));
            for (float t = step; t < 9.6f; t += step)
            {
                float now = TitlePair.ShareOfFirst(t);
                Assert.That(Mathf.Abs(now - before), Is.LessThan(0.06f), $"No jump, at {t} s.");
                first += now > 0.99f ? step : 0f;
                second += now < 0.01f ? step : 0f;
                before = now;
            }

            Assert.That(first, Is.GreaterThan(3f), "Long enough to be read.");
            Assert.That(second, Is.EqualTo(first).Within(0.2f));
        }

        [Test]
        public void TheCloak_IsAPartOfTheGuardsBodyOfItsOwn()
        {
            CloakArt art = CloakArt.Load();
            Assert.That(art, Is.Not.Null, "Run InterfaceKitBuilder.Build.");
            Assert.That(art.Undyed, Is.Not.Null);
            Assert.That(art.Cloth, Is.Not.Null);
            Assert.That(art.Body.subMeshCount, Is.EqualTo(art.Undyed.subMeshCount + 1));
            Assert.That(art.Body.vertexCount, Is.EqualTo(art.Undyed.vertexCount));
            Assert.That(art.Body.bindposeCount, Is.EqualTo(art.Undyed.bindposeCount));
            uint cloth = art.Body.GetIndexCount(art.Body.subMeshCount - 1);
            uint all = 0;
            for (int i = 0; i < art.Body.subMeshCount; i++)
            {
                all += art.Body.GetIndexCount(i);
            }

            Assert.That((float)cloth / all, Is.InRange(0.1f, 0.45f), "The cloak, not the guard.");
        }
    }
}
