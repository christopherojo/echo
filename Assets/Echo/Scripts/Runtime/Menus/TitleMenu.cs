using Echo.Combat;
using Echo.Audio;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The title screen, after the page on which somebody begins (<see cref="StartPage"/>): the painting breathing slowly, in its dark middle the name of the game with its two echoes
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
        TitleLetters _letters;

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
            MenuUi.TakeEnterAway();
            Canvas canvas = MenuUi.CreateCanvas("Title Menu", 0);
            canvas.transform.SetParent(transform, false);
            _canvas = canvas;

            _stack = new MenuStack(BackToTheStart, () => _pair != null ? _pair.Seats : null, () => _pair.EnterGoesOn);
            _testing = TestingPanel.Create(canvas.transform, MenuUi.DeepNight, null,
                () => BossesPanel.Open(canvas.transform, MenuUi.DeepNight, _stack, PlayBoss), _stack.Back);
            _settings = SettingsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back, () => _pair != null ? _pair.Count : 1);
            _controls = ControlsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            _testing.SetVisible(false);
            _settings.SetVisible(false);
            _controls.SetVisible(false);
            _root = BuildRoot();
            _pair = TitlePair.Create(gameObject, _root.Root.transform);
            _pair.Changed += PlayersChanged;
            if (StartPage.IsOver)
            {
                _stack.Push(_root);
            }
            else
            {
                AskWhoBegins();
            }
        }

        /// <summary>Whoever stepped in while the settings are open can choose their colour there at once.</summary>
        void PlayersChanged()
        {
            _settings.Sift();
            _settings.RefreshCycleRows();
        }

        /// <summary>Only the name of the game, until somebody presses what begins it.</summary>
        void AskWhoBegins()
        {
            _stack.Clear();
            _root.SetVisible(false);
            _pair.enabled = false;
            StartPage.Open(_canvas.transform, Begin, () => _stack.Push(_root));
        }

        TitleLetters Begin(InputDevice with)
        {
            StartPage.IsOver = true;
            PartyHandoff.Began = with;
            _pair.Begin(with);
            MenuUi.PlayConfirmSfx();
            _root.SetVisible(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_root.Column);
            return _letters;
        }

        /// <summary>From there somebody can begin with the other device. Two are not taken apart by a button pressed once too often.</summary>
        void BackToTheStart()
        {
            if (_pair.Count == 1)
            {
                AskWhoBegins();
            }
        }

        /// <summary>The first page, by what there is to go on with. Its levels are those of the journey that was played last; the stars stand beside each journey (<see cref="JourneysPanel"/>).</summary>
        MenuPanel BuildRoot()
        {
            var root = new MenuPanel(_canvas.transform, "Title", string.Empty, MenuUi.DeepNight);
            root.TitleText.gameObject.SetActive(false);
            _letters = TitleLetters.Create(root.Column, 300f);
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
