using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// something to press are ready. After the last stage come the whole journey, the credits and the title screen. The next scene loads meanwhile; if it can't be, the old stage simply comes back.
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

            /// <summary>The whole journey, after the last stage.</summary>
            Journey,
            Credits,
            Story,
            Arriving,
        }

        /// <summary>A button held this long leaves the credits (s).</summary>
        const float LeaveCredits = 0.8f;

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
        bool _titleAsked;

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
        /// <param name="onward">Where they walk on by themselves until it is dark, as on the stick (optional: they stand).</param>
        /// <param name="fade">How long it takes to get dark (s), instead of the config's time (optional).</param>
        public static bool Begin(StageTravelConfig config, PlayerJoinManager joinManager, string scene, int shards, Action failed = null, string ending = null,
            Vector2 onward = default, float fade = 0f)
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
            travel.StartCoroutine(travel.Travel(ending, onward, fade > 0f ? fade : config.FadeTime));
            return true;
        }

        /// <summary>From the title screen into a stage: its story first, if it has one. Told to everybody who sets out (<see cref="PartyHandoff.SetOut"/>).</summary>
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

        IEnumerator Travel(string ending, Vector2 onward, float fade)
        {
            Script(_joinManager, onward);
            yield return Fade(_group, 0f, 1f, fade);
            Script(_joinManager, Vector2.zero);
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

            // Whoever lost the last duel is gone and doesn't walk along; they still have their seat at the pages.
            List<Color> walking = colors.Where((_, seat) => Capital.WhoIsLeft.Has(seat)).ToList();
            _road = TravelRoad.Create(transform, _config, walking, _joinManager.gameObject.scene.name);
            _party = new ReadyParty(players.Count, _config.ReadyBeat, DevicesOf);
            StageTally stage = Remember(ending, out StageStatsSnapshot summary, out int[] finders);
            // The end of the journey: the title is only asked for once the credits have all their pictures.
            bool over = _scene == Menus.SceneNames.MainMenu && StageCollectiblesCatalog.IsCampaignStage(stage.Scene);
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
                    panel.ShowStage(stage, finders);
                    // Everything the pages need is in memory before the scene is asked for: from then on the queue belongs to it.
                    if (!over)
                    {
                        StartLoading();
                    }
                }

                _party.Open = panel != null && shown >= _config.CompareAfter + 0.5f;
                ListenAtSeats();
                if (panel != null)
                {
                    ShowSeats(panel, players);
                    panel.Tick(Step);
                }

                yield return null;
            }

            if (over)
            {
                yield return Finish(panel, players, figures.asset as GuardFigures, ending, colors);
                yield return Waiting(() => _road.Tick(Step, true));
                yield return Arrive();
                yield break;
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

        /// <summary>What they did in the stage they leave, kept for the end of the journey too.</summary>
        /// <param name="ending">The page that has told the end, if this is one.</param>
        StageTally Remember(string ending, out StageStatsSnapshot summary, out int[] finders)
        {
            string scene = _joinManager.gameObject.scene.name;
            // Settles whose numbers these are: the journey's, or those of a stage played again, which nobody keeps.
            bool onJourney = Progression.JourneySave.IsOnJourney;
            LostParcels finds = LostParcels.Current;
            finders = new int[finds != null ? finds.Total : 0];
            for (int i = 0; i < finders.Length; i++)
            {
                finders[i] = finds.FinderOf(i);
            }

            Progression.SharedProgression grown = Progression.JourneyProgression.Current;
            summary = _joinManager.Stats.Snapshot(_joinManager.PartyConfig, scene, finders.Length, player => grown.UpgradesFor(player).TotalPicked);
            JourneyTally.Current.Keep(scene, summary, finds != null ? finds.Found : 0, finders.Length, grown.Level);
            if (onJourney && _scene == Menus.SceneNames.MainMenu && StageCollectiblesCatalog.IsCampaignStage(scene))
            {
                Progression.JourneySave.OnEnding(ending);
            }

            return JourneyTally.Current.Of(scene);
        }

        void ShowSeats(StageSummaryPanel panel, IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < _party.Seats; i++)
            {
                panel.Show(players[i].PlayerIndex, _party.Ready.IsReady(i), _party.Ready.IsHere(i), _party.Button(i).OnPad, Step);
            }
        }

        /// <summary>The end of the journey: all of it on one page, then the credits.</summary>
        IEnumerator Finish(StageSummaryPanel last, IReadOnlyList<PlayerController> players, GuardFigures figures, string ending, IReadOnlyList<Color> colors)
        {
            _part = Part.Journey;
            _party.Ask();
            StageSummaryPanel panel = StageSummaryPanel.Build(transform, JourneyTally.Current.Sum(_joinManager.PartyConfig), figures);
            panel.ShowJourney(JourneyTally.Current);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f, pitchJitter: 0f, cooldown: 0f);
            for (float shown = 0f; !_party.Ready.Done; shown += Step)
            {
                _road.Tick(Step, true);
                if (last != null)
                {
                    last.Tick(Step, shown / 0.45f);
                    if (shown >= 0.45f)
                    {
                        Destroy(last.gameObject);
                        last = null;
                    }
                }

                _party.Open = shown >= 1f;
                ListenAtSeats();
                ShowSeats(panel, players);
                panel.Tick(Step);
                yield return null;
            }

            yield return Roll(panel, ending, colors);
        }

        /// <summary>The credits end by themselves, with their music. A press makes them go faster for a while, and whoever holds theirs leaves them for all.</summary>
        IEnumerator Roll(StageSummaryPanel panel, string ending, IReadOnlyList<Color> colors)
        {
            _part = Part.Credits;
            _party.Ask();
            CreditsPage credits = CreditsPage.Create(transform, CreditsConfig.Load(), ending);
            var holds = new HoldToSkip[_party.Seats];
            var marks = new ReadyMark[_party.Seats];
            for (int i = 0; i < marks.Length; i++)
            {
                holds[i] = new HoldToSkip(LeaveCredits);
                marks[i] = ReadyMark.Create(credits.transform, colors[i], 804f - (marks.Length - 1 - i) * 76f, -485f, 60f);
            }

            float asked = float.PositiveInfinity;
            bool enough = false;
            for (float shown = 0f; !credits.AtEnd && !enough; shown += Step)
            {
                _road.Tick(Step, true);
                if (panel != null)
                {
                    panel.Tick(Step, shown / 0.45f);
                    if (shown >= 0.45f)
                    {
                        Destroy(panel.gameObject);
                        panel = null;
                    }
                }

                credits.Tick(Step);
                ListenAtSeats();
                asked += Step;
                for (int i = 0; i < marks.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    if (button.PressedThisFrame)
                    {
                        credits.Hurry();
                        asked = 0f;
                    }

                    enough |= holds[i].Tick(button.PressedThisFrame, button.Held, Step);
                    if (holds[i].Share > 0f)
                    {
                        asked = 0f;
                    }
                }

                // The buttons show themselves once somebody has pressed one, and not for long.
                float visible = 0.7f * (1f - InkUi.Part(asked, 2f, 0.6f));
                for (int i = 0; i < marks.Length; i++)
                {
                    marks[i].Show(Step, visible, false, _party.Ready.IsHere(i), _party.Button(i).OnPad, holds[i].Share);
                }

                AskForTitle(credits, credits.HasAll);
                yield return null;
            }

            AskForTitle(credits, true);
            if (panel != null)
            {
                Destroy(panel.gameObject);
            }

            float fade = credits.AtEnd ? 1.6f : 1.1f;
            SoundPlayer.EndCredits(fade);
            for (float t = 0f; t < 1f; t += Step / fade)
            {
                credits.Tick(Step, t);
                _road.Alpha = 1f - t;
                yield return null;
            }

            Destroy(credits.gameObject);
        }

        void AskForTitle(CreditsPage credits, bool now)
        {
            if (now && !_titleAsked)
            {
                _titleAsked = true;
                credits.Seal();
                StartLoading();
            }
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
                // One alone may use whatever is plugged in; two have brought their own from the title.
                PartyState together = PartyHandoff.For(_scene);
                int seats = together != null ? together.Members.Count : 1;
                var colors = new List<Color>();
                for (int i = 0; i < seats; i++)
                {
                    colors.Add(seats > 1 ? CloakColours.For(i) : InkUi.Gold);
                }

                _party = new ReadyParty(seats, _config.ReadyBeat, seat => seats > 1 ? together.Members[seat].Devices.FindAll(device => device.added) : null);
                StoryPagePlayer story = StoryPagePlayer.Create(transform, _story);
                for (float t = 0f; t < 1f; t += Step / 0.35f)
                {
                    story.Tick(Step, InkUi.InOut(t), false);
                    yield return null;
                }

                yield return Tell(story, _story, colors);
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
            ThingsToFindConfig.Load();
            BossSigns.Load();
            CreditsConfig.Load();
            ResourceRequest story = StoryPageLink.LoadAsync(_scene);
            story.completed += _ =>
            {
                // Gone meanwhile: nobody would ever let that scene in.
                if (this == null)
                {
                    return;
                }

                var link = story.asset as StoryPageLink;
                // Back to a checkpoint: this stage's story has been told.
                _story = !Echo.Progression.JourneySave.GoesToCheckpoint && link != null && link.Config != null && link.Config.Pages.Length > 0 ? link.Config : null;
                _load = SceneManager.LoadSceneAsync(_scene, LoadSceneMode.Single);
                _load.allowSceneActivation = false;
            };
        }

        /// <summary>The story page: a press brings the next panel, everybody holding leaves it, and at its end everybody is asked again.</summary>
        IEnumerator Tell(StoryPagePlayer story, StoryPageConfig pages, IReadOnlyList<Color> colors)
        {
            _part = Part.Story;
            _party.Ask();
            var holds = new SkipTogether(_party.Seats, pages.SkipHold);
            var marks = new ReadyMark[_party.Seats];
            RectTransform corner = _corner = InkUi.Place(InkUi.Child<RectTransform>("Buttons", transform), 0f, 0f, 1920f, 1080f);
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = ReadyMark.Create(corner, colors[i], 804f - (marks.Length - 1 - i) * 106f, -485f, 84f);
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
                for (int i = 0; i < marks.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    if (!wasOpen)
                    {
                        if (button.PressedThisFrame)
                        {
                            story.Clock.Next();
                        }

                        holds.Tick(i, button.PressedThisFrame, button.Held, Step);
                    }
                    else
                    {
                        holds.Tick(i, false, false, Step);
                    }

                    // Small and dim while the page plays, there to be found; asking, once it is over.
                    float size = Mathf.MoveTowards(marks[i].transform.localScale.x, askNow ? 1f : 0.7f, Step * 2f);
                    marks[i].transform.localScale = Vector3.one * (shown <= Step ? 0.7f : size);
                    marks[i].Show(Step, InkUi.Part(shown, 0.4f, 0.4f) * Mathf.Lerp(0.6f, 1f, (size - 0.7f) / 0.3f + holds.Share(i)),
                        _party.Ready.IsReady(i), _party.Ready.IsHere(i), button.OnPad, holds.Share(i));
                }

                skipped = !wasOpen && holds.Agreed(_party.Ready.IsHere);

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
