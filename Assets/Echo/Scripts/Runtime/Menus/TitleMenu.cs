using Echo.Combat;
using Echo.Audio;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The title screen: the painting breathing slowly, in its dark middle the name of the game with its two echoes
    /// (<see cref="TitleLetters"/>), below it the choices written on it (<see cref="InkMenu"/>), at the foot who is going to play
    /// (<see cref="TitlePair"/>), and a compact Testing button in the bottom-right corner with the live testing cheats.
    /// </summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        public const string PlayLabel = "Play";
        public const string ContinueLabel = "Continue";
        public const string NewJourneyLabel = "New Journey";
        public const string KeepLabel = "Keep my journey";
        public const string BeginLabel = "Begin anew";
        public const string KeepAllLabel = "Keep everything";
        public const string ClearAllLabel = "Delete everything";

        MenuStack _stack;
        MenuPanel _root;
        Canvas _canvas;
        TitlePair _pair;

        public MenuStack Stack => _stack;
        public TitlePair Pair => _pair;

        void Awake()
        {
            GamePause.Resume();
            PartyHandoff.Clear();
            JourneyProgression.Clear();
            MoveLedger.Clear();
            JourneyFlasks.Clear();
            Echo.Tutorial.AbilityGuideState.ResetSession();
            SoundPlayer.Attach(gameObject);
            MenuUi.EnsureEventSystem();
            Canvas canvas = MenuUi.CreateCanvas("Title Menu", 0);
            canvas.transform.SetParent(transform, false);
            _canvas = canvas;

            _stack = new MenuStack(cancelAtRoot: null, () => _pair != null ? _pair.Seats : null);
            MenuPanel testing = TestingPanel.Create(canvas.transform, MenuUi.DeepNight, null, _stack.Back);
            MenuPanel settings = SettingsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            MenuPanel controls = ControlsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            testing.SetVisible(false);
            settings.SetVisible(false);
            controls.SetVisible(false);

            _root = new MenuPanel(canvas.transform, "Title", string.Empty, MenuUi.DeepNight);
            _root.TitleText.gameObject.SetActive(false);
            TitleLetters.Create(_root.Column, 300f);
            var colRect = (RectTransform)_root.Column;
            colRect.sizeDelta = new Vector2(540f, 0f);

            bool showContinue = JourneySave.CanUseDisk && JourneySave.HasActiveRun;
            if (showContinue)
            {
                ShowWhere(_root.AddButton(ContinueLabel, ContinueJourney).transform, JourneySave.Current.CurrentStageScene);
                _root.AddButton(NewJourneyLabel, AskForANewJourney);
            }
            else
            {
                _root.AddButton(PlayLabel, StartNewJourney);
            }

            _root.AddButton(LevelsPanel.Name, () => LevelsPanel.Open(canvas.transform, MenuUi.DeepNight, _stack, PlayStage,
                HasAnythingToClear ? AskToClearAll : (System.Action)null));
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton("Quit", Quit);

            // Tuck Testing cleanly into the bottom-right corner.
            Button testingButton = _root.AddButton(TestingPanel.Name, () => _stack.Push(testing));
            MenuUi.TuckToBottomRight(testingButton, _root.Root.transform, 170f);

            int stars = JourneySave.CanUseDisk ? Echo.World.StageStars.Count() : 0;
            if (stars > 0)
            {
                CreateStarBadge(_root.Root.transform, stars);
            }

            _pair = TitlePair.Create(gameObject, _root.Root.transform);
            _stack.Push(_root);
        }

        /// <summary>Beside Continue: the name of the stage it leads to.</summary>
        static void ShowWhere(Transform button, string scene)
        {
            const float wide = 420f;
            PenText where = PenText.Create("Where", button, LevelsPanel.TitleOf(scene), 27, TextAnchor.MiddleLeft, InkUi.Cream);
            where.StaysOnOneLine = true;
            InkUi.Place(where, 300f + wide * 0.5f, 0f, wide, 36f);
            InkUi.Fade(where, 0.85f);
        }

        void ContinueJourney()
        {
            JourneySave.ContinueJourney(JourneyProgression.Current);
            SetOut(JourneySave.Current.CurrentStageScene);
        }

        void AskForANewJourney()
        {
            QuestionPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, NewJourneyLabel, "Title", "Begin anew?",
                LostWords.NewJourney(JourneySave.Current), KeepLabel, BeginLabel, StartNewJourney);
        }

        static bool HasAnythingToClear => JourneySave.CanUseDisk && (!JourneySave.Current.IsBlank || JourneySave.Current.FurthestStageIndex > 0 || Echo.World.StageStars.Count() > 0);

        /// <summary>For somebody new at this computer: as if nobody had ever played.</summary>
        void AskToClearAll()
        {
            QuestionPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, LevelsPanel.ClearLabel, "Title", "Delete everything?",
                LostWords.Everything, KeepAllLabel, ClearAllLabel, () =>
                {
                    JourneySave.ClearAll();
                    SceneManager.LoadScene(SceneNames.MainMenu);
                });
        }

        void StartNewJourney()
        {
            JourneySave.StartNewJourney();
            JourneyProgression.Clear();
            JourneyFlasks.Clear();
            SetOut(SceneNames.Awakening);
        }

        void PlayStage(LevelEntry level)
        {
            JourneySave.PlayStage(JourneyProgression.Current);
            SetOut(level.Scene);
        }

        /// <summary>Everybody who stands on the title comes along.</summary>
        void SetOut(string scene)
        {
            PartyHandoff.SetOut(scene, _pair.Seats);
            Echo.World.StageTravel.Enter(scene);
        }

        /// <summary>How many stages have their star.</summary>
        static void CreateStarBadge(Transform panelRoot, int count)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            RectTransform badge = InkUi.Child<RectTransform>("Star Badge", panelRoot);
            badge.anchorMin = badge.anchorMax = badge.pivot = Vector2.zero;
            badge.anchoredPosition = new Vector2(34f, 28f);
            badge.sizeDelta = new Vector2(220f, 64f);
            InkUi.Picture("Star", badge, Echo.World.ThingsToFindConfig.Load().StarFull, InkUi.Gold, -76f, 0f, 62f, 62f);
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", badge);
            InkUi.Place(number, -34f, 0f, 10f, 44f);
            number.Init(glyphs.Numerals, 0f);
            number.color = InkUi.Gold;
            number.Value = count;
        }

        void Update()
        {
            _stack.Tick();
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
