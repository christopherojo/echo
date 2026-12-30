using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Capital;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Story
{
    /// <summary>
    /// Story pages in the middle of a stage, which stands still behind them. As between two stages: a press brings the next
    /// panel, everybody holding leaves the story, and at its end everybody has to be ready. Removes itself when it is done.
    /// </summary>
    public sealed class StoryInterlude : MonoBehaviour
    {
        const float LongestStep = 0.1f, ComesIn = 0.6f, ReadyBeat = 0.45f;

        // Over the game, its signs and the words of a won fight.
        const int Order = 90;

        static StoryInterlude _current;

        PlayerJoinManager _joinManager;
        ReadyParty _party;
        Action _done;

        public static bool IsShown => _current != null;

        /// <summary>Who is ready at the end of the story; null while nobody is asked.</summary>
        public static ReadyUp Ready => _current != null && _current._party != null && _current._party.Open ? _current._party.Ready : null;

        static float Step => Mathf.Min(Time.unscaledDeltaTime, LongestStep);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _current = null;
        }

        /// <param name="page">Name of the pages in <c>Resources/Story</c>.</param>
        /// <param name="done">Always called once, also if there is no such page.</param>
        public static void Tell(PlayerJoinManager joinManager, string page, Action done)
        {
            if (_current != null)
            {
                done?.Invoke();
                return;
            }

            _current = new GameObject("Story Interlude").AddComponent<StoryInterlude>();
            _current._joinManager = joinManager;
            _current._done = done;
            _current.StartCoroutine(_current.Tell(page));
        }

        /// <summary>Takes the story down at once, and what waits for its end goes on. For tests that don't read it.</summary>
        public static void Abandon()
        {
            if (_current != null)
            {
                Destroy(_current.gameObject);
            }
        }

        IEnumerator Tell(string page)
        {
            ResourceRequest asked = StoryPageLink.LoadAsync(page);
            yield return asked;
            // The fight's own last words first; they slow the clock that is stopped here.
            while (BossVictoryOverlay.IsOnScreen)
            {
                yield return null;
            }

            var link = asked.asset as StoryPageLink;
            if (link != null && link.Config != null && link.Config.Pages.Length > 0 && _joinManager.Players.Count > 0)
            {
                yield return Show(link.Config);
            }

            Destroy(gameObject);
        }

        IEnumerator Show(StoryPageConfig pages)
        {
            Canvas canvas = InkUi.Screen(gameObject, Order);
            StoryPagePlayer story = StoryPagePlayer.Create(transform, pages, _joinManager.Players.Count);
            Hold(true);
            _party = new ReadyParty(_joinManager.Players.Count, ReadyBeat, DevicesOf);
            for (float t = 0f; t < 1f; t += Step / ComesIn)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            RectTransform corner = InkUi.Place(InkUi.Child<RectTransform>("Buttons", transform), 0f, 0f, 1920f, 1080f);
            var holds = new SkipTogether(_party.Seats, pages.SkipHold);
            var marks = new ReadyMark[_party.Seats];
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = ReadyMark.Create(corner, _joinManager.Players[i].Color, 804f - (marks.Length - 1 - i) * 106f, -485f, 84f);
            }

            bool skipped = false;
            for (float shown = 0f; !_party.Ready.Done && !skipped; shown += Step)
            {
                // Somebody paused: the page makes room for the menu, and going on there must not start the stage again.
                canvas.enabled = !GamePause.IsPaused;
                if (GamePause.IsPaused)
                {
                    yield return null;
                    continue;
                }

                Hold(true);
                bool wasOpen = _party.Open;
                _party.Open = story.Clock.AtEnd && story.Clock.SinceLast >= 0.7f;
                Listen();
                for (int i = 0; i < marks.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    // A panel that asks is for those who are still in it.
                    bool counts = !story.Clock.Asks || WhoIsLeft.Has(i);
                    if (!wasOpen && counts && button.PressedThisFrame)
                    {
                        story.Clock.Next();
                    }

                    // Begun before the end, a hold goes on beyond it.
                    holds.Tick(i, !wasOpen && button.PressedThisFrame, button.Held, Step);
                    float size = Mathf.MoveTowards(marks[i].transform.localScale.x, _party.Open || story.Clock.Waits && counts ? 1f : 0.7f, Step * 2f);
                    marks[i].transform.localScale = Vector3.one * (shown <= 0f ? 0.7f : size);
                    marks[i].Show(Step, InkUi.Part(shown, 0.4f, 0.4f) * Mathf.Lerp(0.6f, 1f, (size - 0.7f) / 0.3f + holds.Share(i)),
                        _party.Ready.IsReady(i), _party.Ready.IsHere(i), button.OnPad, holds.Share(i));
                }

                // Whoever has said "ready" in the meantime isn't waited for, either.
                skipped = holds.Agreed(i => _party.Ready.IsHere(i) && !_party.Ready.IsReady(i));

                story.Tick(Step, 1f, true);
                yield return null;
            }

            Destroy(corner.gameObject);
            for (float t = 1f; t > 0f; t -= Step / ComesIn)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }
        }

        void Listen()
        {
            _party.Tick(Step);
            if (_party.Changed < 0)
            {
                return;
            }

            bool ready = _party.Ready.IsReady(_party.Changed);
            bool first = _party.Changed == 0;
            SoundPlayer.PlayCue(lib => !ready ? lib.GateLatch : first ? lib.BellWest : lib.BellEast, volume: ready ? 0.5f : 0.35f, pitchJitter: 0f, cooldown: 0f);
        }

        /// <summary>The stage stands still, and nobody's press does anything there.</summary>
        void Hold(bool on)
        {
            GamePause.HoldStage(on);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = on ? Vector2.zero : (Vector2?)null;
                }
            }
        }

        IReadOnlyList<InputDevice> DevicesOf(int seat)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            return seat < players.Count && players[seat] != null ? players[seat].InputSource.Devices : Array.Empty<InputDevice>();
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }

            if (_party != null)
            {
                _party.Dispose();
                Hold(false);
            }

            // The stage may be gone already; then there is nothing left to go on with.
            if (_joinManager != null)
            {
                _done?.Invoke();
            }
        }
    }
}
