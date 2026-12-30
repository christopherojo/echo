using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The pad somebody played with is gone: the game stands still and shows whose it was, their mask in their colour beside a pad's
    /// button that fades in and out. It ends by itself when a pad is back, or when somebody decides to go on without it.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class PadLostPage : MonoBehaviour
    {
        public const string GoOnLabel = "Go on without it";
        static readonly Color Ink = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.88f);

        PlayerJoinManager _party;
        Canvas _canvas;
        MenuStack _stack;
        Image _button;
        int _shownFor = -1;

        /// <summary>What pad each of them has, or had: when one is gone it can't be asked any more.</summary>
        readonly PadMake[] _makes = new PadMake[PlayerDeviceRoster.MaxPlayers];

        /// <summary>Off in automated runs, which pull devices out for their own reasons; tests of this page turn it on.</summary>
        public static bool Enabled { get; set; }

        public bool IsOpen => _shownFor >= 0;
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
            if (party != null && !party.TryGetComponent(out PadLostPage _))
            {
                party.gameObject.AddComponent<PadLostPage>()._party = party;
            }
        }

        void Update()
        {
            int lost = _party.PadLostBy;
            if (IsOpen)
            {
                if (lost != _shownFor)
                {
                    Close();
                    return;
                }

                InkUi.Fade(_button, 0.3f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.2f));
                _stack.Tick();
                return;
            }

            for (int i = 0; lost < 0 && i < _party.Players.Count && i < _makes.Length; i++)
            {
                Gamepad pad = LastInput.PadOf(_party.Players[i].InputSource?.Devices);
                _makes[i] = pad != null ? PadInHand.MakeOf(pad) : _makes[i];
            }

            // On the pages between two stages nobody is held up by a missing pad, and another menu comes first.
            if (Enabled && lost >= 0 && lost < _party.Players.Count && !GamePause.IsPaused && !StageTravel.IsTravelling && !StoryInterlude.IsShown)
            {
                Open(lost);
            }
        }

        void LateUpdate()
        {
            // The pause menu ends the pause when somebody presses Start.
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

        void Open(int player)
        {
            _shownFor = player;
            GamePause.Pause();
            MenuUi.EnsureEventSystem();
            _canvas = MenuUi.CreateCanvas("Pad Lost", 62);
            _canvas.transform.SetParent(transform, false);
            _canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            _stack = new MenuStack(cancelAtRoot: null);
            var panel = new MenuPanel(_canvas.transform, "Pad Lost", string.Empty, Ink, itemHeight: 66f);
            panel.TitleText.gameObject.SetActive(false);
            ((RectTransform)panel.Column).anchoredPosition = new Vector2(0f, -210f);

            EchoGlyphs glyphs = EchoGlyphs.Load();
            Color color = _party.PartyConfig.ColorFor(player);
            Transform page = panel.Root.transform;
            Color light = color;
            light.a = 0.3f;
            InkUi.Picture("Light", page, glyphs.Glow, light, 0f, 90f, 1100f, 620f);
            InkUi.Picture("Guard", page, glyphs.Guard, color, -120f, 90f, 230f, 230f);
            InkUi.Picture("Ring", page, glyphs.Ring, InkUi.Cream, 130f, 90f, 190f, 190f);
            _button = InkUi.Picture("Button", page, glyphs.YesOf(new PadInHand(true, _makes[player])), InkUi.Cream, 130f, 90f, 120f, 120f);
            panel.AddButton(GoOnLabel, _party.GoOnWithoutPad);
            _stack.Push(panel);
        }

        void Close()
        {
            _shownFor = -1;
            _stack.Clear();
            Destroy(_canvas.gameObject);
            GamePause.Resume();
        }
    }
}
