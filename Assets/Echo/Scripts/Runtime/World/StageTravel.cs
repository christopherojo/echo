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
    /// something to press are ready. After the last stage come the ending, the numbers and the credits, in the order of that ending
    /// (<see cref="Endings"/>), and the title screen. The next scene loads meanwhile; if it can't be, the old stage simply comes back.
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

            /// <summary>In the middle of the credits too, if something is told there.</summary>
            Story,

            /// <summary>After the credits of the throne: two eyes in the dark.</summary>
            Eyes,
            Arriving,
        }

        /// <summary>A button held this long leaves the credits (s).</summary>
        const float LeaveCredits = 0.8f;

        /// <summary>From the black of an ending into its credits, and from them into what is told in their middle and back (s).</summary>
        const float IntoTheDark = 0.9f;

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
        StoryPagePlayer _told;
        StageSummaryPanel _panel;
        GuardFigures _figures;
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

            string from = _joinManager.gameObject.scene.name;
            bool over = _scene == Menus.SceneNames.MainMenu && StageCollectiblesCatalog.IsCampaignStage(from);
            _party = new ReadyParty(players.Count, _config.ReadyBeat, DevicesOf);
            if (over)
            {
                yield return Finish(ending, colors);
                yield return Waiting(() => { TickRoad(); TickPanel(); });
                yield return Arrive();
                yield break;
            }

            if (ending != null)
            {
                yield return End(ending, colors, false);
            }

            StageTally stage = Remember(ending, out StageStatsSnapshot summary, out int[] finders);
            yield return Compare(stage, summary, finders, true);
            if (_story == null)
            {
                yield return Waiting(() => { TickRoad(); TickPanel(); });
                yield return Arrive();
                yield break;
            }

            // The comparison goes out to the sides, and the paper comes over the road.
            StoryPagePlayer story = StoryPagePlayer.Create(transform, _story, players.Count);
            for (float t = 0f; t < 1f; t += Step / 0.45f)
            {
                TickRoad();
                _panel.Tick(Step, t);
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            Destroy(_panel.gameObject);
            Destroy(_road.gameObject);
            _road = null;
            yield return Tell(story, _story, colors);
            yield return Waiting(() => story.Tick(Step, 1f, false));
            yield return Arrive();
        }

        void TickRoad()
        {
            if (_road != null)
            {
                _road.Tick(Step, true);
            }
        }

        void TickPanel()
        {
            if (_panel != null)
            {
                _panel.Tick(Step);
            }
        }

        /// <summary>The road, with the party on it, and what each of them did in this stage. Until all are ready.</summary>
        /// <param name="loads">Nothing more is fetched after this page: the next scene is asked for.</param>
        IEnumerator Compare(StageTally stage, StageStatsSnapshot summary, int[] finders, bool loads)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            // Whoever lost the last duel is gone and doesn't walk along; they still have their seat at the pages.
            List<Color> walking = players.Where((_, seat) => Capital.WhoIsLeft.Has(seat)).Select(player => player.Color).ToList();
            _road = TravelRoad.Create(transform, _config, walking, _joinManager.gameObject.scene.name);
            _road.Alpha = 0f;
            _party.Ask();
            ResourceRequest figures = GuardFigures.LoadAsync();
            _part = Part.Comparison;
            float shown = 0f;
            while (!_party.Ready.Done)
            {
                shown += Step;
                _road.Alpha = InkUi.InOut(InkUi.Part(shown, 0f, 0.35f));
                _road.Tick(Step, shown >= _config.CompareAfter - 0.35f);
                if (_panel == null && shown >= _config.CompareAfter && figures.isDone)
                {
                    _figures = figures.asset as GuardFigures;
                    _panel = StageSummaryPanel.Build(transform, summary, _figures);
                    _panel.ShowStage(stage, finders);
                    // Everything the pages need is in memory before the scene is asked for: from then on the queue belongs to it.
                    if (loads)
                    {
                        StartLoading();
                    }
                }

                _party.Open = _panel != null && shown >= _config.CompareAfter + 0.5f;
                ListenAtSeats();
                if (_panel != null)
                {
                    ShowSeats(_panel, players);
                    _panel.Tick(Step);
                }

                yield return null;
            }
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
                Progression.JourneySave.OnEnding(ending, InTheEnd);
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

        /// <summary>Who is in the pictures of the ending: those who are left of the last choice.</summary>
        int InTheEnd => StoryCast.AtTheEnd(Capital.WhoIsLeft.Only, _joinManager.Players.Count);

        /// <summary>The end of the journey, in the order of its ending. Written down as soon as that has been told, so that nobody loses it who has seen enough.</summary>
        IEnumerator Finish(string page, IReadOnlyList<Color> colors)
        {
            Ending ending = Endings.Of(page);
            StageTally stage = null;
            StageStatsSnapshot summary = default;
            int[] finders = null;
            for (int i = 0; i < ending.Order.Count; i++)
            {
                // The title is only asked for once nothing else has to be fetched any more. The credits see to that themselves.
                bool loads = !ending.Order.Skip(i + 1).Contains(EndPart.Credits);
                switch (ending.Order[i])
                {
                    case EndPart.Pages:
                        if (page != null)
                        {
                            yield return End(page, colors, ending.EndsInBlack);
                        }

                        stage = Remember(page, out summary, out finders);
                        break;
                    case EndPart.Comparison:
                        yield return Compare(stage, summary, finders, loads);
                        break;
                    case EndPart.Journey:
                        yield return WholeJourney();
                        break;
                    case EndPart.Credits:
                        yield return Roll(ending, colors, loads && !ending.Order.Skip(i + 1).Contains(EndPart.Comparison));
                        break;
                    case EndPart.Eyes:
                        yield return Eyes(colors);
                        break;
                }
            }
        }

        /// <summary>All of the journey on one page.</summary>
        IEnumerator WholeJourney()
        {
            _part = Part.Journey;
            _party.Ask();
            StageSummaryPanel last = _panel;
            _panel = StageSummaryPanel.Build(transform, JourneyTally.Current.Sum(_joinManager.PartyConfig), _figures);
            _panel.ShowJourney(JourneyTally.Current);
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f, pitchJitter: 0f, cooldown: 0f);
            for (float shown = 0f; !_party.Ready.Done; shown += Step)
            {
                TickRoad();
                PutAway(ref last, shown);
                _party.Open = shown >= 1f;
                ListenAtSeats();
                ShowSeats(_panel, _joinManager.Players);
                _panel.Tick(Step);
                yield return null;
            }

            PutAway(ref last, 1f);
        }

        /// <summary>A panel goes out to the sides while the next page comes.</summary>
        static void PutAway(ref StageSummaryPanel panel, float shown)
        {
            if (panel == null)
            {
                return;
            }

            panel.Tick(Step, shown / 0.45f);
            if (shown >= 0.45f)
            {
                Destroy(panel.gameObject);
                panel = null;
            }
        }

        /// <summary>
        /// The credits end by themselves, with their music. A press makes them go faster for a while, and whoever holds theirs leaves them for all.
        /// If a shoot breaks through them, holding first leads there; then what was under it is told, and the rest of them is green.
        /// </summary>
        /// <param name="loads">Nothing is fetched after them: they ask for the title.</param>
        IEnumerator Roll(Ending ending, IReadOnlyList<Color> colors, bool loads)
        {
            _part = Part.Credits;
            _party.Ask();
            CreditsPage credits = CreditsPage.Create(transform, CreditsConfig.Load(), ending, InTheEnd);
            if (_told != null)
            {
                // The ending has left everything black: the names stand in the same black.
                credits.transform.SetSiblingIndex(_told.transform.GetSiblingIndex());
            }

            ResourceRequest then = ending.Then != null ? StoryPageLink.LoadAsync(ending.Then) : null;
            CreditsCourse course = credits.Course;
            var marks = new ReadyMark[_party.Seats];
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = ReadyMark.Create(credits.transform, colors[i], 804f - (marks.Length - 1 - i) * 76f, -485f, 60f);
            }

            HoldToSkip[] holds = Holds();
            float asked = float.PositiveInfinity;
            bool enough = false;
            for (float shown = 0f; !credits.AtEnd && !enough; shown += Step)
            {
                TickRoad();
                PutAway(ref _panel, shown);
                PutAwayTold(shown);
                credits.Tick(Step);
                if (course.Waits && then.isDone)
                {
                    var link = then.asset as StoryPageLink;
                    yield return InTheMiddle(credits, link != null ? link.Config : null, colors);
                    // Whoever still holds what they skipped that page with doesn't leave the names with it as well.
                    holds = Holds();
                    asked = float.PositiveInfinity;
                    continue;
                }

                ListenAtSeats();
                asked += Step;
                bool held = false;
                for (int i = 0; i < marks.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    if (button.PressedThisFrame)
                    {
                        credits.Hurry();
                        asked = 0f;
                    }

                    held |= holds[i].Tick(button.PressedThisFrame, button.Held, Step);
                    if (holds[i].Share > 0f)
                    {
                        asked = 0f;
                    }
                }

                if (held && !course.IsPastShoot)
                {
                    course.ToShoot();
                }

                enough = held && course.IsPastShoot;
                // The buttons show themselves once somebody has pressed one, and not for long.
                float visible = 0.7f * (1f - InkUi.Part(asked, 2f, 0.6f));
                for (int i = 0; i < marks.Length; i++)
                {
                    marks[i].Show(Step, visible, false, _party.Ready.IsHere(i), _party.Button(i).OnPad, holds[i].Share);
                }

                AskForTitle(credits, loads && credits.HasAll);
                yield return null;
            }

            AskForTitle(credits, loads);
            PutAway(ref _panel, 1f);
            PutAwayTold(float.PositiveInfinity);
            float fade = credits.AtEnd ? 1.6f : 1.1f;
            SoundPlayer.EndCredits(fade);
            for (float t = 0f; t < 1f; t += Step / fade)
            {
                credits.Tick(Step, t);
                if (_road != null)
                {
                    _road.Alpha = 1f - t;
                }

                yield return null;
            }

            Destroy(credits.gameObject);
            if (_road != null)
            {
                Destroy(_road.gameObject);
                _road = null;
            }
        }

        HoldToSkip[] Holds() => Enumerable.Range(0, _party.Seats).Select(_ => new HoldToSkip(LeaveCredits)).ToArray();

        /// <summary>The ending's own page goes once the credits stand behind it in the same black.</summary>
        void PutAwayTold(float shown)
        {
            if (_told == null)
            {
                return;
            }

            float gone = InkUi.Part(shown, IntoTheDark, IntoTheDark);
            _told.Tick(Step, 1f - InkUi.InOut(gone), false);
            if (gone >= 1f)
            {
                Destroy(_told.gameObject);
                _told = null;
            }
        }

        /// <summary>The shoot stands among the names. What was under it all the time is told, if it is drawn already, and after it nothing is dark any more.</summary>
        IEnumerator InTheMiddle(CreditsPage credits, StoryPageConfig pages, IReadOnlyList<Color> colors)
        {
            if (pages == null)
            {
                credits.GoOn(covered: false);
                yield break;
            }

            StoryPagePlayer story = StoryPagePlayer.Create(transform, pages, _joinManager.Players.Count, InTheEnd);
            for (float t = 0f; t < 1f; t += Step / IntoTheDark)
            {
                credits.Tick(Step);
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            yield return Tell(story, pages, colors, () => credits.Tick(Step));
            Destroy(_corner.gameObject);
            credits.GoOn(covered: true);
            _part = Part.Credits;
            _party.Ask();
            for (float t = 1f; t > 0f; t -= Step / IntoTheDark)
            {
                credits.Tick(Step);
                ListenAtSeats();
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            Destroy(story.gameObject);
        }

        /// <summary>The throne: after the last name it is dark, and at the stone two eyes light up. The title is waiting at the door, so nothing may be fetched here.</summary>
        IEnumerator Eyes(IReadOnlyList<Color> colors)
        {
            _part = Part.Eyes;
            int king = Enumerable.Range(0, colors.Count).FirstOrDefault(seat => WhoIsIn(seat));
            WakingEyes eyes = WakingEyes.Create(transform, colors[king]);
            while (!eyes.IsOver)
            {
                eyes.Tick(Step);
                yield return null;
            }
        }

        bool WhoIsIn(int seat) => Capital.WhoIsLeft.Has(InTheEnd, seat);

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
                StoryPagePlayer story = StoryPagePlayer.Create(transform, _story, seats);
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

        /// <summary>
        /// The story page: a press brings the next panel, everybody holding leaves it, and at its end everybody is asked again. A panel that asks
        /// (<see cref="StoryPageConfig.Panel.Asks"/>) only hears those who are still in the story.
        /// </summary>
        /// <param name="behind">What goes on behind it every frame (optional).</param>
        /// <param name="endsInBlack">Nobody is asked at its end: it goes on by itself, or with a press.</param>
        IEnumerator Tell(StoryPagePlayer story, StoryPageConfig pages, IReadOnlyList<Color> colors, Action behind = null, bool endsInBlack = false)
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
                behind?.Invoke();
                bool asks = story.Clock.Asks;
                bool pressed = false;
                bool askNow = !endsInBlack && story.Clock.AtEnd && story.Clock.SinceLast >= 0.7f;
                bool wasOpen = _party.Open;
                _party.Open = askNow;
                ListenAtSeats();
                for (int i = 0; i < marks.Length; i++)
                {
                    ConfirmButton button = _party.Button(i);
                    if (!wasOpen)
                    {
                        pressed |= button.PressedThisFrame && (!asks || WhoMayAnswer(i));
                        holds.Tick(i, button.PressedThisFrame, button.Held, Step);
                    }
                    else
                    {
                        holds.Tick(i, false, false, Step);
                    }

                    // Small and dim while the page plays, there to be found; asking, once it is over.
                    float size = Mathf.MoveTowards(marks[i].transform.localScale.x, askNow || story.Clock.Waits && (!asks || WhoMayAnswer(i)) ? 1f : 0.7f, Step * 2f);
                    marks[i].transform.localScale = Vector3.one * (shown <= Step ? 0.7f : size);
                    marks[i].Show(Step, InkUi.Part(shown, 0.4f, 0.4f) * Mathf.Lerp(0.6f, 1f, (size - 0.7f) / 0.3f + holds.Share(i)),
                        _party.Ready.IsReady(i), _party.Ready.IsHere(i), button.OnPad, holds.Share(i));
                }

                skipped = !wasOpen && holds.Agreed(_party.Ready.IsHere);
                if (endsInBlack && story.Clock.AtEnd)
                {
                    skipped |= pressed && story.Clock.SinceLast >= 0.7f || story.Clock.HasPlayed;
                }
                else if (pressed)
                {
                    story.Clock.Next();
                }

                story.Tick(Step, 1f, true);
                yield return null;
            }
        }

        bool WhoMayAnswer(int seat) => _joinManager == null || WhoIsIn(seat);

        /// <summary>How it all ended, in pictures.</summary>
        /// <param name="staysBlack">It ends in black, and stays there until the credits have come behind it (<see cref="PutAwayTold"/>).</param>
        IEnumerator End(string ending, IReadOnlyList<Color> colors, bool staysBlack)
        {
            ResourceRequest asked = StoryPageLink.LoadAsync(ending);
            yield return asked;
            var link = asked.asset as StoryPageLink;
            if (link == null || link.Config == null)
            {
                yield break;
            }

            StoryPagePlayer story = StoryPagePlayer.Create(transform, link.Config, _joinManager.Players.Count, InTheEnd);
            for (float t = 0f; t < 1f; t += Step / 0.6f)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            yield return Tell(story, link.Config, colors, null, staysBlack);
            Destroy(_corner.gameObject);
            if (staysBlack)
            {
                _told = story;
                yield break;
            }

            for (float t = 1f; t > 0f; t -= Step / 0.6f)
            {
                story.Tick(Step, InkUi.InOut(t), false);
                yield return null;
            }

            Destroy(story.gameObject);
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
