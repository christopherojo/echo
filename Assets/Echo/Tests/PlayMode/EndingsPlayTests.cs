using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Audio;
using Echo.Capital;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The three endings from the last choice to the title: what comes after what, whatever is pressed, alone and with four. The credits are made
    /// shorter for it; how long they really are is <c>CreditsCourseTests</c>'s business. Pages that aren't drawn yet are left out.
    /// </summary>
    public class EndingsPlayTests : PartyHands
    {
        /// <summary>What they do on the pages. Where it asks whether they are ready, they always say so.</summary>
        public enum Presses
        {
            Nothing,
            Often,
            Held,
        }

        readonly List<StageTravel.Part> _parts = new List<StageTravel.Part>();
        CreditsConfig _credits;
        float[] _times;
        string _save;
        float _shoot;
        float _eyes;
        bool _roadInTheDark;
        bool _musicTooEarly;
        bool _music;

        static string Scene => SceneManager.GetActiveScene().name;

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-endings-test-{Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
            _credits = CreditsConfig.Load();
            _times = new[] { _credits.Stand, _credits.ShootAt, _credits.ThanksAt, _credits.Length };
            _credits.Stand = 0.5f;
            _credits.ShootAt = 9f;
            _credits.ThanksAt = 20f;
            _credits.Length = 23f;
            _parts.Clear();
            _shoot = _eyes = 0f;
            _roadInTheDark = _musicTooEarly = _music = false;
        }

        public override void TearDown()
        {
            _credits.Stand = _times[0];
            _credits.ShootAt = _times[1];
            _credits.ThanksAt = _times[2];
            _credits.Length = _times[3];
            SetLeft(0);
            string[] files = Enumerable.Range(0, JourneySave.Slots).Select(JourneySave.PathOf).ToArray();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            foreach (string file in files.Where(File.Exists))
            {
                File.Delete(file);
            }

            base.TearDown();
        }

        /// <summary>As the last duel does it, which nobody has to fight here.</summary>
        static void SetLeft(int left) => typeof(WhoIsLeft).GetProperty(nameof(WhoIsLeft.Only)).SetValue(null, left);

        static bool IsBuilt(string page) => page != null && Resources.Load<StoryPageLink>($"Story/{page}") != null;

        IEnumerator Ends(string page, int players, int left = 0)
        {
            yield return LoadFor(SceneNames.OldCapital, players);
            SetLeft(left);
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<StageTravelConfig>("Assets/Echo/Config/OldCapitalTravel.asset");
            Assert.That(StageTravel.Begin(config, Party, SceneNames.MainMenu, 0, ending: page), Is.True);
        }

        /// <summary>Goes on until <paramref name="there"/>, and writes down what was on the screen.</summary>
        IEnumerator Until(Func<bool> there, Presses presses, float most, string what, InputDevice[] hands = null)
        {
            hands ??= Devices.ToArray();
            StageTravel.Part before = StageTravel.Part.None;
            int since = 0;
            for (float end = Time.realtimeSinceStartup + most; !there() && Time.realtimeSinceStartup < end;)
            {
                StageTravel.Part now = StageTravel.Showing;
                since = now == before ? since + 1 : 0;
                before = now;
                Watch(now);
                ReadyUp ready = StageTravel.Ready;
                for (int i = 0; i < hands.Length; i++)
                {
                    bool down = Time.frameCount % 8 < 4;
                    if (ready == null)
                    {
                        // Never with what was held on the page before.
                        down = since > 4 && (presses == Presses.Held || presses == Presses.Often && down);
                    }
                    else
                    {
                        down &= i < ready.Seats && !ready.IsReady(i);
                    }

                    OnTheWay.Set(hands[i], down);
                }

                yield return null;
            }

            foreach (InputDevice hand in hands)
            {
                OnTheWay.Set(hand, false);
            }

            yield return null;
            Assert.That(there(), Is.True, () => $"{what} [{StageTravel.Showing}, after {string.Join(", ", _parts)}]");
        }

        void Watch(StageTravel.Part now)
        {
            if (now != StageTravel.Part.None && now != StageTravel.Part.Leaving && (_parts.Count == 0 || _parts[_parts.Count - 1] != now))
            {
                _parts.Add(now);
            }

            _eyes += now == StageTravel.Part.Eyes ? Time.unscaledDeltaTime : 0f;
            var page = now == StageTravel.Part.Credits ? Object.FindAnyObjectByType<CreditsPage>() : null;
            if (page == null)
            {
                return;
            }

            _shoot = Mathf.Max(_shoot, page.Course.Shoot);
            bool plays = Object.FindAnyObjectByType<MusicRig>().State.ToTrack == MusicTrack.Credits;
            _music |= plays;
            if (page.Course.HasShoot)
            {
                _roadInTheDark |= Object.FindAnyObjectByType<TravelRoad>() != null;
                _musicTooEarly |= plays && page.Course.IsBeforeShoot;
            }
        }

        static bool AtTheTitle => Scene == SceneNames.MainMenu && !StageTravel.IsTravelling;

        static void AssertTitle()
        {
            Assert.That(Object.FindAnyObjectByType<TitleMenu>(), Is.Not.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(PartyHandoff.Current, Is.Null);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheDarkEndings_LeadThroughTheNames_ToTheShoot_AndOnlyThenToTheNumbers(
            [Values(Endings.LetGo, Endings.Stone)] string page, [Values(1, 4)] int players, [Values] Presses presses)
        {
            Ending ending = Endings.Of(page);
            yield return Ends(page, players);
            yield return Until(() => AtTheTitle, presses, 240f, "To the title");

            var wanted = new List<StageTravel.Part>();
            if (IsBuilt(ending.Page))
            {
                wanted.Add(StageTravel.Part.Story);
            }

            wanted.Add(StageTravel.Part.Credits);
            if (IsBuilt(ending.Then))
            {
                wanted.Add(StageTravel.Part.Story);
                wanted.Add(StageTravel.Part.Credits);
            }

            wanted.AddRange(new[] { StageTravel.Part.Comparison, StageTravel.Part.Journey, StageTravel.Part.Arriving });
            Assert.That(_parts, Is.EqualTo(wanted));
            Assert.That(_shoot, Is.GreaterThan(ShootDrawing.Grown), "Nothing that is pressed goes past the shoot.");
            Assert.That(_roadInTheDark, Is.False, "Black, and nothing else.");
            Assert.That(_musicTooEarly, Is.False, "And silent.");
            Assert.That(_music, Is.True, "Until the shoot is there.");
            AssertTitle();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheThrone_HasTheNumbers_TheNames_AndThenTheEyes([Values(1, 4)] int players, [Values] Presses presses)
        {
            yield return Ends(Endings.HoldOn, players, players > 1 ? WhoIsLeft.Of(new[] { 2 }) : 0);
            yield return Until(() => AtTheTitle, presses, 240f, "To the title");
            Assert.That(_parts, Is.EqualTo(new[]
            {
                StageTravel.Part.Story, StageTravel.Part.Comparison, StageTravel.Part.Journey, StageTravel.Part.Credits, StageTravel.Part.Eyes, StageTravel.Part.Arriving,
            }));
            Assert.That(_shoot, Is.Zero, "Nothing grows there.");
            Assert.That(_eyes, Is.InRange(2.5f, 5f));
            Assert.That(_music, Is.True);
            AssertTitle();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheEnding_IsWrittenDown_BeforeTheNames_WithWhoWasInIt([Values(Endings.LetGo, Endings.Stone)] string page)
        {
            yield return Ends(page, 3);
            Assume.That(JourneySave.IsOnJourney, Is.True, "Without a save the stage that is played becomes the journey.");
            yield return Until(() => StageTravel.Showing == StageTravel.Part.Credits, Presses.Often, 60f, "The names");
            JourneySave.ResetCache();
            Assert.That(JourneySave.Current.Finished, Is.True, "Whoever has seen enough now has it all the same.");
            Assert.That(JourneySave.Current.Ending, Is.EqualTo(page));
            Assert.That(JourneySave.Current.EndingAlone, Is.EqualTo(7));
            Assert.That(JourneySave.Statues, Is.EqualTo(page == Endings.Stone ? 3 : 0));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator WhatTheKingIsAsked_OnlyTheKingAnswers()
        {
            StoryPageConfig pages = Resources.Load<StoryPageLink>($"Story/{Endings.HoldOn}").Config;
            StoryPageConfig.Panel panel = pages.Pages[0].Panels[0];
            bool asked = panel.Asks;
            panel.Asks = true;
            // Loading a scene would throw it out of memory, and with it what was just changed.
            HideFlags kept = pages.hideFlags;
            pages.hideFlags = HideFlags.DontUnloadUnusedAsset;
            try
            {
                yield return Ends(Endings.HoldOn, 2, WhoIsLeft.Of(new[] { 1 }));
                yield return Until(() => StageTravel.Showing == StageTravel.Part.Story, Presses.Nothing, 15f, "The page");
                StoryClock clock = Object.FindAnyObjectByType<StoryPagePlayer>().Clock;
                yield return Until(() => clock.Waits, Presses.Nothing, 15f, "It waits");
                Assert.That((clock.Page, clock.Shown), Is.EqualTo((0, 1)));
                for (int i = 0; i < 3; i++)
                {
                    yield return OnTheWay.Tap(Devices[0]);
                }

                Assert.That((clock.Page, clock.Shown), Is.EqualTo((0, 1)), "They are not in the story any more.");
                yield return OnTheWay.Tap(Devices[1]);
                Assert.That(clock.Shown > 1 || clock.Page > 0 || clock.Turn > 0f, Is.True, "The king's own hand.");
            }
            finally
            {
                panel.Asks = asked;
                pages.hideFlags = kept;
            }
        }
    }
}
