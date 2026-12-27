using Echo.Combat;
using Echo.Audio;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;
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
        public const string KeepLabel = "Keep my journey";
        public const string BeginLabel = "Begin anew";
        public const string DeleteLabel = "Delete it";

        MenuStack _stack;
        MenuPanel _root;
        MenuPanel _testing;
        MenuPanel _settings;
        MenuPanel _controls;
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
            _testing = TestingPanel.Create(canvas.transform, MenuUi.DeepNight, null,
                () => BossesPanel.Open(canvas.transform, MenuUi.DeepNight, _stack, PlayBoss), _stack.Back);
            _settings = SettingsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            _controls = ControlsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            _testing.SetVisible(false);
            _settings.SetVisible(false);
            _controls.SetVisible(false);
            _root = BuildRoot();
            _pair = TitlePair.Create(gameObject, _root.Root.transform);
            _stack.Push(_root);
        }

        /// <summary>The first page, by what there is to go on with. Levels and stars are those of the journey that was played last.</summary>
        MenuPanel BuildRoot()
        {
            var root = new MenuPanel(_canvas.transform, "Title", string.Empty, MenuUi.DeepNight);
            root.TitleText.gameObject.SetActive(false);
            TitleLetters.Create(root.Column, 300f);
            var colRect = (RectTransform)root.Column;
            colRect.sizeDelta = new Vector2(540f, 0f);

            JourneySave.LeaveEmpty();
            bool any = JourneySave.CanUseDisk && JourneySave.AnyUsed;
            if (JourneySave.CanUseDisk && JourneySave.HasActiveRun)
            {
                Button goOn = root.AddButton(ContinueLabel, ContinueJourney);
                goOn.GetComponentInChildren<Text>().text = $"{ContinueLabel}: {JourneysPanel.RowOf(JourneySave.Slot)}";
                ShowWhere(goOn.transform, JourneySave.Current.CurrentStageScene);
            }
            else if (!JourneySave.Current.Finished)
            {
                // Nothing would be lost by it. After an ending the journeys come first.
                root.AddButton(PlayLabel, () => BeginJourney(JourneySave.Slot));
            }

            if (any)
            {
                root.AddButton(JourneysPanel.Name, OpenJourneys);
            }

            root.AddButton(LevelsPanel.Name, () => LevelsPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, PlayStage));
            root.AddButton(SettingsPanel.Name, () => _stack.Push(_settings));
            root.AddButton(ControlsPanel.Name, () => _stack.Push(_controls));
            root.AddButton("Quit", Quit);

            // Tuck Testing cleanly into the bottom-right corner.
            Button testingButton = root.AddButton(TestingPanel.Name, () => _stack.Push(_testing));
            MenuUi.TuckToBottomRight(testingButton, root.Root.transform, 170f);

            int stars = JourneySave.CanUseDisk ? Echo.World.StageStars.Count() : 0;
            if (stars > 0)
            {
                CreateStarBadge(root.Root.transform, stars);
            }

            return root;
        }

        /// <summary>Beside Continue, which says itself which journey it is: the name of the stage it leads to.</summary>
        static void ShowWhere(Transform button, string scene)
        {
            const float wide = 420f, from = 330f;
            PenText where = PenText.Create("Where", button, LevelsPanel.TitleOf(scene), 27, TextAnchor.MiddleLeft, InkUi.Cream);
            where.StaysOnOneLine = true;
            InkUi.Place(where, from + wide * 0.5f, 0f, wide, 36f);
            InkUi.Fade(where, 0.85f);
        }

        void ContinueJourney()
        {
            JourneySave.ContinueJourney(JourneyProgression.Current);
            SetOut(JourneySave.Current.CurrentStageScene);
        }

        void OpenJourneys() => JourneysPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, GoWith, AskToDelete);

        /// <summary>Goes on with this journey, or begins it. One that has ended is only begun anew after asking.</summary>
        void GoWith(int slot)
        {
            JourneySaveData save = JourneySave.Peek(slot);
            if (save.HasActiveRun)
            {
                JourneySave.Choose(slot);
                ContinueJourney();
            }
            else if (save.Finished)
            {
                QuestionPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, JourneysPanel.RowOf(slot), "Title", "Begin anew?",
                    LostWords.NewJourney(save), KeepLabel, BeginLabel, () => BeginJourney(slot));
            }
            else
            {
                BeginJourney(slot);
            }
        }

        void AskToDelete(int slot)
        {
            QuestionPanel.Open(_canvas.transform, MenuUi.DeepNight, _stack, JourneysPanel.DeleteOf(slot), "Title", "Delete this journey?",
                LostWords.Journey(JourneySave.Peek(slot)), KeepLabel, DeleteLabel, () =>
                {
                    JourneySave.Delete(slot);
                    ShowAgain();
                });
        }

        /// <summary>Another journey may be the last one now: the title is put together anew, and leads back to the page with the journeys. Whoever stands there stays.</summary>
        void ShowAgain()
        {
            _stack.Clear();
            MenuPanel before = _root;
            _root = BuildRoot();
            _pair.MoveTo(_root.Root.transform);
            Destroy(before.Root);
            _stack.Push(_root);
            OpenJourneys();
        }

        void BeginJourney(int slot)
        {
            JourneySave.Choose(slot);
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

        void PlayBoss(BossStart boss)
        {
            JourneySave.PlayBoss(boss, JourneyProgression.Current);
            SetOut(boss.Scene);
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
