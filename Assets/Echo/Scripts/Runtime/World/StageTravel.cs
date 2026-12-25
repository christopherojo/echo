using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Takes the party from one stage to the next: fades out, shows the road with the party on it and what each of them did,
    /// then the coming stage's story, and lets them run in. Nothing goes on by itself: every page waits until all who have
    /// something to press are ready. The next scene loads meanwhile; if it can't be, the old stage simply comes back.
    /// Lives outside both scenes and removes itself when it is done.
    /// </summary>
    public sealed class StageTravel : MonoBehaviour
    {
        /// <summary>What is on the screen between two stages.</summary>
        public enum Part
        {
            None,
            Leaving,
            Comparison,
            Story,
            Arriving,
        }

        /// <summary>A slow frame while loading must not swallow what should be seen.</summary>
        const float LongestStep = 0.1f;

        static StageTravel _current;

        StageTravelConfig _config;
        string _scene;
        Action _failed;
        PlayerJoinManager _joinManager;
        int _shards;
        CanvasGroup _group;
        TravelRoad _road;
        ReadyParty _party;
        LoadingBuds _loading;
        AsyncOperation _load;
        StoryPageConfig _story;
        GameObject _menuInput;
        RectTransform _corner;
        Part _part;
        bool _held;

        /// <summary>From leaving one stage until control returns in the next: no pausing, joining or hazards.</summary>
        public static bool IsTravelling => _current != null;

        /// <summary>True while the picture of the road is up.</summary>
        public static bool ShowingCard => _current != null && _current._road != null && _current._road.Alpha > 0f;

        public static Part Showing => _current != null ? _current._part : Part.None;

        /// <summary>Who is ready on the page that is up; null while there is nothing to be ready for.</summary>
        public static ReadyUp Ready => _current != null && _current._party != null && _current._party.Open ? _current._party.Ready : null;

        static float Step => Mathf.Min(Time.unscaledDeltaTime, LongestStep);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _current = null;
        }

        /// <summary>The party leaves its stage. An end of the journey leads to the title screen instead, over the same pages.</summary>
        /// <param name="ending">The story page that ends the journey, before they compare themselves for the last time (optional).</param>
        public static bool Begin(StageTravelConfig config, PlayerJoinManager joinManager, string scene, int shards, Action failed = null, string ending = null)
        {
            if (IsTravelling)
            {
                return false;
            }

            StageTravel travel = Create(config, scene);
            travel._joinManager = joinManager;
            travel._shards = shards;
            travel._failed = failed;
            SoundPlayer.PlayCue(lib => lib.Travel, volume: 0.85f, pitchJitter: 0f, cooldown: 0.1f);
            travel.StartCoroutine(travel.Travel(ending));
            return true;
        }

        /// <summary>From the title screen into a stage: its story first, if it has one.</summary>
        public static void Enter(string scene)
        {
            if (IsTravelling || !Application.CanStreamedLevelBeLoaded(scene))
            {
                return;
            }

            StageTravel travel = Create(ScriptableObject.CreateInstance<StageTravelConfig>(), scene);
            travel.StartCoroutine(travel.EnterFromTitle());
        }

        static StageTravel Create(StageTravelConfig config, string scene)
        {
            var root = new GameObject("Stage Travel");
            DontDestroyOnLoad(root);
            StageTravel travel = root.AddComponent<StageTravel>();
            _current = travel;
            travel._config = config;
            travel._scene = scene;
            travel._part = Part.Leaving;
            InkUi.Screen(root, 100);
            travel._group = root.AddComponent<CanvasGroup>();
            travel._group.alpha = 0f;
            travel._group.blocksRaycasts = false;
            Image dark = InkUi.Child<Image>("Dark", root.transform);
            dark.color = new Color(0.07f, 0.05f, 0.09f);
            dark.raycastTarget = false;
            InkUi.Stretch(dark);
            return travel;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        /// <summary>Somebody else has loaded a scene: the stage they were leaving is gone, and the new one must not stand still.</summary>
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && _part != Part.Arriving)
            {
                Destroy(gameObject);
            }
        }

        void OnDestroy()
        {
            _party?.Dispose();
            // Removed before the end (a test that stops, play mode left): a scene held at the door would block every later
            // load for good, so it is let in, and the stage behind stands still no longer.
            if (_load != null && !_load.allowSceneActivation)
            {
                _load.allowSceneActivation = true;
            }

            if (_held)
            {
                GamePause.HoldStage(false);
            }

            if (_menuInput != null)
            {
                _menuInput.SetActive(true);
            }

            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>Takes down any pages between stages at once, letting a waiting scene in. For tests that stop halfway.</summary>
        public static void Abandon()
        {
            if (_current != null)
            {
                Destroy(_current.gameObject);
            }
        }

        // ---- The way ----------------------------------------------------------------------------------------------

        IEnumerator Travel(string ending)
        {
            Script(_joinManager, Vector2.zero);
            yield return Fade(_group, 0f, 1f, _config.FadeTime);
            if (!Application.CanStreamedLevelBeLoaded(_scene))
            {
                yield return Fade(_group, 1f, 0f, _config.FadeTime);
                Script(_joinManager, null);
                _failed?.Invoke();
                Destroy(gameObject);
                yield break;
            }

            // However long they look at the pages, nothing happens to them behind it.
            GamePause.HoldStage(true);
            _held = true;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            var colors = new List<Color>();
            foreach (PlayerController player in players)
            {
                colors.Add(player.Color);
            }

            if (ending != null)
            {
                yield return End(ending, colors);
            }

            _road = TravelRoad.Create(transform, _config, colors);
            _party = new ReadyParty(players.Count, _config.ReadyBeat, DevicesOf);
            StageStatsSnapshot summary = _joinManager.Stats?.Snapshot(_joinManager.PartyConfig);
            ResourceRequest figures = GuardFigures.LoadAsync();
            _part = Part.Comparison;
            StageSummaryPanel panel = null;
            float shown = 0f;
            while (!_party.Ready.Done)
            {
                shown += Step;
                _road.Alpha = InkUi.InOut(InkUi.Part(shown, 0f, 0.35f));
                _road.Tick(Step, shown >= _config.CompareAfter - 0.35f);
                if (panel == null && shown >= _config.CompareAfter && figures.isDone)
                {
                    panel = StageSummaryPanel.Build(transform, summary, figures.asset as GuardFigures);
                    // Everything the pages need is in memory before the scene is asked for: from then on the queue belongs to it.
                    StartLoading();
                }

                _party.Open = panel != null && shown >= _config.CompareAfter + 0.5f;
                ListenAtSeats();
                if (panel != null)
                {
                    for (int i = 0; i < _party.Seats; i++)
                    {
                        panel.Show(players[i].PlayerIndex, _party.Ready.IsReady(i), _party.Ready.IsHere(i), _party.Button(i).OnPad, Step);
                    }

                    panel.Tick(Step);
                }

                yield return null;
            }

            if (_story == null)
            {
                yield return Waiting(() => { _road.Tick(Step, true); panel.Tick(Step); });
                yield return Arrive();
                yield break;
            }

            // The comparison goes out to the sides, and the paper comes over the road.
            StoryPagePlayer story = StoryPagePlayer.Create(transform, _story);
            for (float t = 0f; t < 1f; t += Step / 0.45f)
            {
                _road.Tick(Step, true);
                panel.Tick(Step, t);
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            Destroy(panel.gameObject);
            Destroy(_road.gameObject);
            _road = null;
            yield return Tell(story, _story, colors);
            yield return Waiting(() => story.Tick(Step, 1f, false));
            yield return Arrive();
        }

        IEnumerator EnterFromTitle()
        {
            // The menu behind must not hear what is pressed on the page.
            _menuInput = EventSystem.current != null ? EventSystem.current.gameObject : null;
            _menuInput?.SetActive(false);
            StartLoading();
            yield return Fade(_group, 0f, 1f, _config.FadeTime);
            while (_load == null)
            {
                yield return null;
            }

            if (_story != null)
            {
                _party = new ReadyParty(1, _config.ReadyBeat, _ => null);
                StoryPagePlayer story = StoryPagePlayer.Create(transform, _story);
                for (float t = 0f; t < 1f; t += Step / 0.35f)
                {
                    story.Tick(Step, InkUi.InOut(t), false);
                    yield return null;
                }

                yield return Tell(story, _story, new List<Color> { InkUi.Gold });
                yield return Waiting(() => story.Tick(Step, 1f, false));
            }

            yield return Arrive();
        }

        /// <summary>
        /// First the coming stage's story, then its scene, which waits at the door. While it waits nothing else can be loaded:
        /// asking for it would stop the game for good. So what the pages may want is fetched before.
        /// </summary>
        void StartLoading()
        {
            EchoGlyphs.Load();
            AudioLibrary.Load();
            ResourceRequest story = StoryPageLink.LoadAsync(_scene);
            story.completed += _ =>
            {
                // Gone meanwhile: nobody would ever let that scene in.
                if (this == null)
                {
                    return;
                }

                var link = story.asset as StoryPageLink;
                _story = link != null && link.Config != null && link.Config.Pages.Length > 0 ? link.Config : null;
                _load = SceneManager.LoadSceneAsync(_scene, LoadSceneMode.Single);
                _load.allowSceneActivation = false;
            };
        }

        /// <summary>The story page: a press brings the next panel, holding leaves it, and at its end everybody is asked again.</summary>
        IEnumerator Tell(StoryPagePlayer story, StoryPageConfig pages, IReadOnlyList<Color> colors)
        {
            _part = Part.Story;
            _party.Ask();
            var holds = new HoldToSkip[_party.Seats];
            var marks = new ReadyMark[_party.Seats];
            RectTransform corner = _corner = InkUi.Place(InkUi.Child<RectTransform>("Buttons", transform), 0f, 0f, 1920f, 1080f);
            for (int i = 0; i < holds.Length; i++)
            {
                holds[i] = new HoldToSkip(pages.SkipHold);
                marks[i] = ReadyMark.Create(corner, colors[i], 804f - (holds.Length - 1 - i) * 106f, -485f, 84f);
            }

            float shown = 0f;
            bool skipped = false;
            while (!_party.Ready.Done && !skipped)
            {
                shown += Step;
                bool askNow = story.Clock.AtEnd && story.Clock.SinceLast >= 0.7f;
                bool wasOpen = _party.Open;
                _party.Open = askNow;
                ListenAtSeats();
                for (int i = 0; i < holds.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    if (!wasOpen)
                    {
                        if (button.PressedThisFrame)
                        {
                            story.Clock.Next();
                        }

                        skipped |= holds[i].Tick(button.PressedThisFrame, button.Held, Step);
                    }
                    else
                    {
                        holds[i].Tick(false, false, Step);
                    }

                    // Small and dim while the page plays, there to be found; asking, once it is over.
                    float size = Mathf.MoveTowards(marks[i].transform.localScale.x, askNow ? 1f : 0.7f, Step * 2f);
                    marks[i].transform.localScale = Vector3.one * (shown <= Step ? 0.7f : size);
                    marks[i].Show(Step, InkUi.Part(shown, 0.4f, 0.4f) * Mathf.Lerp(0.6f, 1f, (size - 0.7f) / 0.3f + holds[i].Share),
                        _party.Ready.IsReady(i), _party.Ready.IsHere(i), button.OnPad, holds[i].Share);
                }

                story.Tick(Step, 1f, true);
                yield return null;
            }
        }

        /// <summary>How it all ended, in pictures.</summary>
        IEnumerator End(string ending, IReadOnlyList<Color> colors)
        {
            ResourceRequest asked = StoryPageLink.LoadAsync(ending);
            yield return asked;
            var link = asked.asset as StoryPageLink;
            if (link == null || link.Config == null)
            {
                yield break;
            }

            _party = new ReadyParty(colors.Count, _config.ReadyBeat, DevicesOf);
            StoryPagePlayer story = StoryPagePlayer.Create(transform, link.Config);
            for (float t = 0f; t < 1f; t += Step / 0.6f)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            yield return Tell(story, link.Config, colors);
            Destroy(_corner.gameObject);
            for (float t = 1f; t > 0f; t -= Step / 0.6f)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            Destroy(story.gameObject);
            _party.Dispose();
            _party = null;
        }

        void ListenAtSeats()
        {
            _party.Tick(Step);
            if (_party.Changed < 0)
            {
                return;
            }

            bool ready = _party.Ready.IsReady(_party.Changed);
            bool first = _party.Changed == 0;
            // Each their own bell; taking it back only a small click.
            SoundPlayer.PlayCue(lib => !ready ? lib.GateLatch : first ? lib.BellWest : lib.BellEast, volume: ready ? 0.5f : 0.35f, pitchJitter: 0f, cooldown: 0f);
        }

        /// <summary>Everybody is ready but the stage is not: buds light up in turn, nothing says so in words.</summary>
        IEnumerator Waiting(Action live)
        {
            while (_load == null || _load.progress < 0.9f)
            {
                if (_loading == null)
                {
                    _loading = LoadingBuds.Create(transform);
                }

                _loading.Tick(Step);
                live();
                yield return null;
            }
        }

        IEnumerator Arrive()
        {
            _part = Part.Arriving;
            if (_joinManager != null)
            {
                // Recorded at the last moment: somebody may have changed pads while they read.
                PartyHandoff.Set(PartyHandoff.Capture(_scene, _joinManager.Players, _shards));
            }

            GamePause.HoldStage(false);
            _held = false;
            bool travelled = _joinManager != null;
            _load.allowSceneActivation = true;
            while (!_load.isDone)
            {
                yield return null;
            }

            // One frame for the new stage to wake up behind the picture; then in they come.
            yield return null;
            PlayerJoinManager arrived = FindAnyObjectByType<PlayerJoinManager>();
            float runIn = travelled ? _config.RunInTime : 0f;
            float reveal = 0f;
            while (reveal < Mathf.Max(_config.RevealTime, runIn))
            {
                Script(arrived, reveal < runIn ? Vector2.up : travelled ? (Vector2?)null : Vector2.zero);
                _group.alpha = 1f - Mathf.Clamp01(reveal / Mathf.Max(0.01f, _config.RevealTime));
                // The clock that moves the players, from the next frame on: a slow first frame must not use up the run in.
                yield return null;
                reveal += Time.deltaTime;
            }

            Script(arrived, null);
            Destroy(gameObject);
        }

        IReadOnlyList<InputDevice> DevicesOf(int seat)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            return seat < players.Count && players[seat] != null ? players[seat].InputSource.Devices : Array.Empty<InputDevice>();
        }

        /// <summary>Holds every player's stick here and drops their presses; null gives control back.</summary>
        static void Script(PlayerJoinManager joinManager, Vector2? stick)
        {
            if (joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in joinManager.Players)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = stick;
                }
            }
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }

            group.alpha = to;
        }
    }
}
