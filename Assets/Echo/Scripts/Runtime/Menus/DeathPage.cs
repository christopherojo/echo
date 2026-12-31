using System.Collections.Generic;
using Echo.Bosses;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Comes up when the whole party is down, instead of the jump back to the checkpoint: the fallen guard, what each of them did
    /// in this try, and what to do now. Any keyboard or pad steers it. The stage stands still behind it; nobody comes back before
    /// "Try again". A single fallen player is still helped up by the partner and sees none of this.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class DeathPage : MonoBehaviour
    {
        public const string TryAgainLabel = "Try again";
        public const string MainMenuLabel = "Main menu";

        /// <summary>From the last fall to the page (s), so that one sees what it was.</summary>
        public const float Wait = 1.5f;

        /// <summary>So long after it came the page hears nothing (s): the last blows of a lost fight must not choose anything on it.</summary>
        public const float Deaf = 1.2f;
        const float ComeTime = 0.45f;
        const float CountFrom = 0.35f;
        const float CountTime = 0.7f;
        const float CurtainHold = 0.3f;
        const float CurtainTime = 0.5f;
        static readonly Color Ink = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.9f);

        readonly List<(NumeralGraphic Number, int Value)> _counts = new List<(NumeralGraphic, int)>();
        PlayerJoinManager _party;
        Canvas _canvas;
        MenuStack _stack;
        CanvasGroup _group;
        Transform _fallen;
        Image _curtain;
        float _down;
        float _time;
        float _curtainTime = -1f;

        /// <summary>
        /// Off in automated runs, where a beaten party returns by itself after a while as it always did; tests of this page turn it on.
        /// </summary>
        public static bool Enabled { get; set; }

        public bool IsOpen { get; private set; }
        public MenuStack Stack => _stack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            Enabled = !Application.isBatchMode;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayerJoinManager party = FindAnyObjectByType<PlayerJoinManager>();
            if (party != null && !party.TryGetComponent(out DeathPage _))
            {
                PartyReturn.Attach(party);
                party.gameObject.AddComponent<DeathPage>()._party = party;
            }
        }

        void Update()
        {
            DrawCurtain();
            if (IsOpen)
            {
                _time += Time.unscaledDeltaTime;
                Show();
                if (_time < Deaf)
                {
                    return;
                }

                if (!_group.interactable)
                {
                    _group.interactable = true;
                    // The button they start on lights up only now.
                    EventSystem.current?.SetSelectedGameObject(_stack.Current.First.gameObject);
                }

                _stack.Tick();
                return;
            }

            if (!Enabled || StageTravel.IsTravelling || TestingCheats.InstantRespawn || !PartyFight.EveryoneDown(_party.Players))
            {
                _down = 0f;
                return;
            }

            foreach (PlayerController player in _party.Players)
            {
                player.Life.HoldReturn();
            }

            _down += Time.deltaTime;
            if (_down >= Wait && !GamePause.IsPaused)
            {
                Open();
            }
        }

        void LateUpdate()
        {
            // The pause menu ends the pause when somebody presses Start; there is nothing to go on with here.
            if (IsOpen && !GamePause.IsPaused)
            {
                GamePause.Pause();
            }
        }

        void OnDestroy()
        {
            if (IsOpen)
            {
                GamePause.Resume();
            }
        }

        void Open()
        {
            IsOpen = true;
            _time = 0f;
            GamePause.Pause();
            Build();
            Show();
        }

        void Build()
        {
            MenuUi.EnsureEventSystem();
            if (_canvas != null)
            {
                Destroy(_canvas.gameObject);
            }

            _canvas = MenuUi.CreateCanvas("Death Page", 60);
            _canvas.transform.SetParent(transform, false);
            _canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            _stack = new MenuStack(cancelAtRoot: null, () => MenuPress.SeatsOf(_party));
            var panel = new MenuPanel(_canvas.transform, "Down", string.Empty, Ink, itemHeight: 66f);
            panel.TitleText.gameObject.SetActive(false);
            ((RectTransform)panel.Column).anchoredPosition = new Vector2(0f, -318f);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(520f, 0f);
            _group = panel.Root.AddComponent<CanvasGroup>();
            DrawTry(panel.Root.transform);

            MenuPanel settings = SettingsPanel.Create(_canvas.transform, Opaque(), _stack.Back, () => _party.Players.Count);
            settings.SetVisible(false);
            panel.AddButton(TryAgainLabel, TryAgain);
            panel.AddButton(UpgradesPanel.Name, () => UpgradesPanel.Open(_canvas.transform, Opaque(), _stack, choosing: false));
            panel.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            panel.AddButton(MainMenuLabel, () => Leave(SceneNames.MainMenu));
            foreach (Selectable item in panel.Items)
            {
                item.GetComponentInChildren<Text>().fontSize = 34;
            }

            _stack.Push(panel);
            _group.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        static Color Opaque()
        {
            Color ink = InkUi.Night;
            ink.a = 0.97f;
            return ink;
        }

        /// <summary>The fallen guard, and below him a line for each player: dealt, taken, beaten.</summary>
        void DrawTry(Transform page)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _counts.Clear();
            Image air = InkUi.Picture("Air", page, glyphs.Air, InkUi.Night, 0f, 0f, 0f, 0f);
            InkUi.Stretch(air);
            air.transform.SetAsFirstSibling();
            Color light = new Color(0.66f, 0.52f, 1f, 0.3f);
            InkUi.Picture("Light", page, glyphs.Glow, light, 0f, 330f, 900f, 420f);
            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                Image twig = InkUi.Picture("Twig", page, glyphs.Twig, InkUi.Gold, hand * 390f, 262f, 420f, 105f);
                twig.transform.localScale = new Vector3(hand, 1f, 1f);
            }

            _fallen = InkUi.Picture("Fallen", page, glyphs.Fall, InkUi.Cream, 0f, 338f, 292f, 292f).transform;

            IReadOnlyList<PlayerController> players = _party.Players;
            PartyReturn back = PartyReturn.Attach(_party);
            for (int i = 0; i < players.Count; i++)
            {
                TryTally tally = back.ThisTry(players[i].PlayerIndex);
                Color color = _party.PartyConfig.ColorFor(players[i].PlayerIndex);
                RectTransform row = InkUi.Child<RectTransform>($"Try {i + 1}", page);
                InkUi.Place(row, 0f, players.Count == 1 ? 92f : 130f - i * 108f, 0f, 0f);
                Color board = color;
                board.a = 0.2f;
                InkUi.Picture("Board", row, glyphs.Board, board, 0f, 0f, 1180f, 100f);
                InkUi.Picture("Guard", row, glyphs.Guard, color, -486f, 0f, 92f, 92f);
                DrawCount(row, glyphs, glyphs.Deal, tally.Dealt, -330f);
                DrawCount(row, glyphs, glyphs.Take, tally.Taken, 0f);
                DrawCount(row, glyphs, glyphs.Mask, tally.Beaten, 310f);
            }
        }

        void DrawCount(Transform row, EchoGlyphs glyphs, Sprite picture, int value, float x)
        {
            InkUi.Picture("Picture", row, picture, InkUi.Cream, x, 0f, 80f, 80f).preserveAspect = true;
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Count", row);
            InkUi.Place(number, x + 58f, 0f, 10f, 70f);
            number.Init(glyphs.Numerals, 0f);
            number.color = InkUi.Gold;
            _counts.Add((number, value));
        }

        void Show()
        {
            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, ComeTime));
            _fallen.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, InkUi.Out(InkUi.Part(_time, 0f, 0.6f)));
            float counted = InkUi.Out(InkUi.Part(_time, CountFrom, CountTime));
            foreach ((NumeralGraphic number, int value) in _counts)
            {
                number.Value = Mathf.RoundToInt(value * counted);
            }
        }

        public void TryAgain()
        {
            if (!IsOpen)
            {
                return;
            }

            Close();
            _curtainTime = 0f;
            DrawCurtain();
            PartyReturn.Attach(_party).TryAgain();
        }

        void Close()
        {
            IsOpen = false;
            _down = 0f;
            _stack.Clear();
            GamePause.Resume();
        }

        void Leave(string scene)
        {
            Close();
            SceneManager.LoadScene(scene);
        }

        /// <summary>The page's ink stays for a moment while the camera goes back to the checkpoint, then it lifts.</summary>
        void DrawCurtain()
        {
            if (_curtainTime < 0f)
            {
                return;
            }

            if (_curtain == null)
            {
                _curtain = InkUi.Child<Image>("Curtain", _canvas.transform);
                _curtain.color = InkUi.Night;
                _curtain.raycastTarget = false;
                InkUi.Stretch(_curtain);
            }

            float lifted = InkUi.InOut(InkUi.Part(_curtainTime, CurtainHold, CurtainTime));
            InkUi.Fade(_curtain, 1f - lifted);
            _curtainTime += Time.unscaledDeltaTime;
            if (lifted >= 1f)
            {
                _curtainTime = -1f;
                Destroy(_curtain.gameObject);
                _curtain = null;
            }
        }
    }
}
