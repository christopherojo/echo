using System.Collections.Generic;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// What each player has left, in their own corner on a stroke of ink: their mask in the light of their echo, their life
    /// as one pull of the brush in their colour, their echoes as crystals that fill, and their flasks. No words and no numbers.
    /// The mask tells the rest: cracked when little is left, fallen when they lie down, a hand while a partner helps them up.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerHealthBars : MonoBehaviour
    {
        const float LowHealth = 0.3f;
        const float RowDown = 116f;
        const float RowStart = 178f;
        const float ChargeStep = 38f;
        const float FlaskStep = 37f;

        [SerializeField] PlayerJoinManager _joinManager;

        readonly List<Bar> _bars = new List<Bar>(PlayerDeviceRoster.MaxPlayers);

        /// <summary>Share of life shown for a player (for tests); -1 if they have no bar.</summary>
        public float ShownFraction(int playerIndex)
        {
            return playerIndex < _bars.Count && _bars[playerIndex].Corner.Root.gameObject.activeSelf ? _bars[playerIndex].Life.CurrentFraction : -1f;
        }

        void Awake()
        {
            if (GetComponent<ProgressionHud>() == null)
            {
                gameObject.AddComponent<ProgressionHud>().Initialize(_joinManager);
            }
        }

        void LateUpdate()
        {
            IReadOnlyList<PlayerController> players = _joinManager != null ? _joinManager.Players : null;
            int count = players?.Count ?? 0;
            while (_bars.Count < count)
            {
                _bars.Add(new Bar(transform, _bars.Count));
            }

            for (int i = 0; i < _bars.Count; i++)
            {
                bool show = i < count && players[i] != null;
                _bars[i].Corner.Root.gameObject.SetActive(show);
                if (show)
                {
                    CloakDye.Wear(players[i]);
                    // Only whoever joined last can go.
                    _bars[i].Show(players[i], i > 0 && i == count - 1 ? _joinManager.LeaveShare : 0f, Time.deltaTime);
                }
            }
        }

        sealed class Bar
        {
            public readonly HudCorner Corner;
            public readonly BossBarState Life = new BossBarState(chipHold: 0.4f, chipDrainRate: 0.6f);

            const float HandsFrom = 214f, HandStep = 62f, HandSize = 56f;
            static readonly Color LastHand = new Color(1f, 0.36f, 0.26f);
            readonly EchoGlyphs _glyphs = EchoGlyphs.Load();
            readonly Image _board;
            readonly Image _glow;
            readonly Image _mask;
            readonly Image _help;
            readonly Image _ghost;
            readonly Image _fill;
            readonly Image _shine;
            readonly Image _flash;
            readonly Image _drink;
            readonly List<Charge> _charges = new List<Charge>();
            readonly List<Flask> _flasks = new List<Flask>();
            readonly List<Image> _hands = new List<Image>();

            PlayerController _player;
            EchoCaster _caster;
            float _time;
            float _hurt;
            float _ready;
            bool _wasDown;

            public Bar(Transform hud, int index)
            {
                Corner = new HudCorner(hud, index, $"Health Bar P{index + 1}");
                Color night = InkUi.Night;
                _board = Corner.Picture("Ink", _glyphs.Board, Alpha(night, 0.66f), 270f, 86f, 540f, 156f, mirrored: true);
                Corner.Picture("Blot", _glyphs.Blot, Alpha(night, 0.93f), 92f, 88f, 168f, 168f, mirrored: true);
                _glow = Corner.Picture("Echo Light", _glyphs.Glow, Color.white, 92f, 84f, 214f, 214f);
                _help = Corner.Picture("Help", _glyphs.Ring, Color.white, 92f, 84f, 150f, 150f);
                _help.type = Image.Type.Filled;
                _help.fillMethod = Image.FillMethod.Radial360;
                _help.fillOrigin = (int)Image.Origin360.Top;
                _mask = Corner.Picture("Mask", _glyphs.Guard, Color.white, 92f, 84f, 116f, 116f, mirrored: true);

                Corner.Picture("Life Empty", _glyphs.Stroke, Alpha(night, 0.92f), 336f, 62f, 372f, 42f, mirrored: true);
                _ghost = Pull("Life Lost", InkUi.Cream, 62f, 358f, 28f);
                _fill = Pull("Life", Color.white, 62f, 358f, 31f);
                _shine = Pull("Life Light", Color.white, 55f, 354f, 8f);
                _flash = Pull("Life Flash", Color.white, 62f, 358f, 34f);
                _drink = Corner.Picture("Drink", _glyphs.KeyQ, InkUi.Cream, 0f, RowDown, 36f, 36f);
            }

            Image Pull(string name, Color color, float down, float width, float height)
            {
                Image image = Corner.Picture(name, _glyphs.Stroke, color, 336f, down, width, height, mirrored: true);
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                return image;
            }

            /// <param name="leaving">How far they have held the button to leave the party.</param>
            public void Show(PlayerController player, float leaving, float deltaTime)
            {
                if (_player != player)
                {
                    _player = player;
                    _caster = player.GetComponent<EchoCaster>();
                    Life.Reset();
                }

                _time += deltaTime;
                PlayerLife life = player.Life;
                bool down = life.IsDead;
                bool helped = down && life.WaitingForPartner && life.IsBeingRevived;
                float left = !down ? life.Health.Fraction : helped ? life.ReviveProgress : 0f;
                if (down != _wasDown)
                {
                    // Fallen, or up again: that is no blow, so nothing drains.
                    _wasDown = down;
                    Life.Reset();
                }

                if (Life.IsInitialized && left < Life.CurrentFraction - 0.001f)
                {
                    _hurt = 1f;
                }

                Life.SetFraction(left);
                Life.Tick(deltaTime);
                _hurt = Mathf.MoveTowards(_hurt, 0f, deltaTime * 3.2f);
                ShowMask(player.Color, left, down, helped, leaving, life);
                ShowLife(player.Color, left);
                ShowHands(player.Color, down && !helped && life.WaitingForPartner ? life.HelpsLeft : 0);
                float x = ShowCharges(player.Color, deltaTime);
                x = ShowFlasks(player, x, left, down);
                _board.rectTransform.sizeDelta = new Vector2(Mathf.Max(540f, x + 14f), 156f);
                _board.rectTransform.anchoredPosition = Corner.At(Mathf.Max(540f, x + 14f) * 0.5f, 86f);
            }

            void ShowMask(Color color, float left, bool down, bool helped, float leaving, PlayerLife life)
            {
                bool low = !down && left < LowHealth;
                float beat = 0.5f + 0.5f * Mathf.Sin(_time * (low ? 7f : 1.8f));
                _mask.sprite = helped ? _glyphs.Hand : down ? _glyphs.Fall : low ? _glyphs.Take : _glyphs.Guard;
                Color lit = Color.Lerp(color, InkUi.Cream, 0.35f);
                _mask.color = Color.Lerp(down && !helped ? Color.Lerp(lit, InkUi.Night, 0.35f) : lit, Color.white, _hurt * 0.7f);
                _mask.rectTransform.anchoredPosition = Corner.At(92f + 9f * _hurt * Mathf.Sin(_time * 60f), 84f);
                float grown = 1f + (low ? 0.05f * beat : 0f) + 0.08f * _hurt;
                float side = Mathf.Sign(_mask.transform.localScale.x);
                _mask.transform.localScale = new Vector3(side * grown, grown, 1f);
                _glow.color = Alpha(color, down ? 0.12f : low ? 0.25f + 0.4f * beat : 0.38f + 0.06f * beat);
                _help.enabled = _glyphs.Ring != null && (helped || leaving > 0f);
                _help.color = Color.Lerp(color, InkUi.Cream, 0.4f);
                _help.fillAmount = helped ? life.ReviveProgress : leaving;
                // Whoever is about to go fades with it.
                InkUi.Fade(_mask, (1f - 0.6f * leaving) * (life.IsOut ? 0.45f : 1f));
            }

            void ShowLife(Color color, float left)
            {
                _ghost.fillAmount = Drawn(Life.ChipFraction);
                InkUi.Fade(_ghost, 0.78f);
                _fill.fillAmount = Drawn(left);
                _fill.color = color;
                _shine.fillAmount = Drawn(left) * 0.985f;
                _shine.color = Alpha(Color.Lerp(color, InkUi.Cream, 0.6f), 0.7f);
                _flash.fillAmount = Drawn(left);
                InkUi.Fade(_flash, Life.FlashAlpha);
            }

            /// <summary>Down: on the empty life a hand for each time the partner can still get them up. The last one is red.</summary>
            void ShowHands(Color color, int count)
            {
                while (_hands.Count < count)
                {
                    _hands.Add(Corner.Picture($"Hand {_hands.Count + 1}", _glyphs.Hand, Color.white, HandsFrom + _hands.Count * HandStep, 60f, HandSize, HandSize));
                }

                float beat = 0.5f + 0.5f * Mathf.Sin(_time * 4.5f);
                for (int i = 0; i < _hands.Count; i++)
                {
                    _hands[i].enabled = i < count;
                    _hands[i].color = Alpha(count == 1 ? LastHand : Color.Lerp(color, InkUi.Cream, 0.55f), 0.75f + 0.25f * beat);
                }
            }

            /// <summary>The pull of the brush begins and ends dry: this is the part where one sees it.</summary>
            static float Drawn(float share) => share <= 0f ? 0f : Mathf.Lerp(0.03f, 1f, share);

            float ShowCharges(Color color, float deltaTime)
            {
                int count = _caster != null ? _caster.Charges.Max : 0;
                while (_charges.Count < count)
                {
                    _charges.Add(new Charge(Corner, _glyphs, RowStart + _charges.Count * ChargeStep));
                }

                for (int i = 0; i < _charges.Count; i++)
                {
                    _charges[i].Show(i < count, i < count ? _caster.Charges.FillOf(i) : 0f, color, deltaTime);
                }

                return RowStart + count * ChargeStep + 12f;
            }

            float ShowFlasks(PlayerController player, float x, float left, bool down)
            {
                EchoFlaskState flask = player.Flask;
                int most = flask?.MaxCharges ?? 0;
                while (_flasks.Count < most)
                {
                    _flasks.Add(new Flask(Corner, _glyphs));
                }

                for (int i = 0; i < _flasks.Count; i++)
                {
                    bool full = i < most && i < flask.Charges;
                    // The one they drink from sinks while they do.
                    float inside = !full ? 0f : i == flask.Charges - 1 && player.IsDrinkingFlask ? 1f - flask.DrinkProgress : 1f;
                    _flasks[i].Show(Corner, i < most, x + i * FlaskStep, inside);
                }

                x += most * FlaskStep;
                // Their own button beside it, for as long as drinking would help.
                bool asks = !down && left < 0.999f && flask != null && flask.Charges > 0 && !player.IsDrinkingFlask;
                _ready = Mathf.MoveTowards(_ready, asks ? 1f : 0f, Time.deltaTime * 4f);
                Sprite button = _glyphs.ButtonOf(GameButton.Heal, HudCorner.InHand(player.InputSource), player.PlayerIndex);
                _drink.sprite = button;
                _drink.preserveAspect = true;
                _drink.enabled = button != null && _ready > 0f;
                _drink.rectTransform.anchoredPosition = Corner.At(x + 10f, RowDown);
                InkUi.Fade(_drink, _ready * (left < LowHealth ? 0.75f + 0.25f * Mathf.Sin(_time * 7f) : 0.7f));
                return _ready > 0f ? x + 30f : x;
            }
        }

        sealed class Charge
        {
            readonly Image _dark;
            readonly Image _light;
            readonly Image _fill;
            float _flare;
            bool _was;

            public Charge(HudCorner corner, EchoGlyphs glyphs, float x)
            {
                _dark = corner.Picture("Echo Empty", glyphs.Diamond, Alpha(InkUi.Night, 0.96f), x, RowDown, 50f, 50f);
                _light = corner.Picture("Echo Light", glyphs.Glow, Color.white, x, RowDown, 82f, 82f);
                _fill = corner.Picture("Echo", glyphs.Diamond, Color.white, x, RowDown, 42f, 42f);
                _fill.type = Image.Type.Filled;
                _fill.fillMethod = Image.FillMethod.Vertical;
            }

            public void Show(bool any, float filled, Color color, float deltaTime)
            {
                _dark.gameObject.SetActive(any);
                _light.gameObject.SetActive(any);
                _fill.gameObject.SetActive(any);
                if (!any)
                {
                    return;
                }

                bool ready = filled >= 1f;
                if (ready && !_was)
                {
                    _flare = 1f;
                }

                _was = ready;
                _flare = Mathf.MoveTowards(_flare, 0f, deltaTime * 3f);
                _fill.fillAmount = filled;
                _fill.color = ready ? Color.Lerp(color, InkUi.Cream, 0.25f + 0.6f * _flare) : Color.Lerp(color, InkUi.Night, 0.4f);
                _fill.transform.localScale = Vector3.one * (1f + 0.25f * _flare);
                _light.color = Alpha(color, ready ? 0.5f + 0.4f * _flare : 0f);
            }
        }

        sealed class Flask
        {
            readonly Image _glass;
            readonly Image _inside;

            public Flask(HudCorner corner, EchoGlyphs glyphs)
            {
                _glass = corner.Picture("Flask", glyphs.Flask, InkUi.Cream, 0f, RowDown, 44f, 44f);
                _inside = corner.Picture("Flask Inside", glyphs.FlaskFull, InkUi.Gold, 0f, RowDown, 44f, 44f);
                _inside.type = Image.Type.Filled;
                _inside.fillMethod = Image.FillMethod.Vertical;
            }

            public void Show(HudCorner corner, bool any, float x, float inside)
            {
                _glass.gameObject.SetActive(any);
                _inside.gameObject.SetActive(any && inside > 0f);
                _glass.rectTransform.anchoredPosition = _inside.rectTransform.anchoredPosition = corner.At(x, RowDown);
                InkUi.Fade(_glass, inside > 0f ? 1f : 0.34f);
                // The liquid stands between a fifth and nine tenths of the picture.
                _inside.fillAmount = Mathf.Lerp(0.14f, 0.62f, inside);
            }
        }

        static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
