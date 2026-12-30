using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Echo.Arena
{
    /// <summary>
    /// What an endless fight came to: the wave they reached with the best so far beside it, foes, bosses and the time, the pictures of
    /// the beaten bosses, and a row for each player. A better run than ever is wreathed in gold and blossoms open round it. Any
    /// button of anybody's leads back to the start.
    /// </summary>
    public sealed class EndlessPage : MonoBehaviour
    {
        /// <summary>Under the pause menu, over all else of the game.</summary>
        const int Order = 57;
        const float ComeTime = 0.45f, CountFrom = 0.35f, CountTime = 0.9f, BlossomsFrom = 1.1f, BlossomStep = 0.12f, BlossomTime = 0.9f;
        const float CurtainHold = 0.35f, CurtainTime = 0.5f;
        const float WaveUp = 372f, RowStep = 98f, BossesWide = 1240f, BossStep = 124f, BossSize = 112f;

        [SerializeField] EndlessConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        readonly List<(NumeralGraphic Number, int Value)> _counts = new List<(NumeralGraphic, int)>();
        readonly List<OpeningBlossom> _blossoms = new List<OpeningBlossom>();
        EchoGlyphs _glyphs;
        Canvas _canvas;
        CanvasGroup _group;
        Transform _wave;
        Image _button;
        Image _curtain;
        float _time;
        float _curtainTime = -1f;
        bool _rang;
        bool _better;

        public bool IsOpen { get; private set; }

        /// <summary>For tests: what it shows.</summary>
        public EndlessResult Result { get; private set; }

        public void Open(EndlessResult result)
        {
            Clear();
            _glyphs = EchoGlyphs.Load();
            Result = result;
            IsOpen = true;
            _time = 0f;
            _rang = false;
            _better = result.BeatsBest;
            var canvas = new GameObject("Endless Page", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            _canvas = InkUi.Screen(canvas, Order);
            _group = InkUi.Child<CanvasGroup>("Page", canvas.transform);
            InkUi.Stretch(_group);
            Draw(_group.transform, result);
            Show();
        }

        /// <summary>Its ink stays a moment longer while everybody is put back to the start, then it lifts.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Destroy(_group.gameObject);
            _curtain = InkUi.Child<Image>("Curtain", _canvas.transform);
            _curtain.color = InkUi.Night;
            _curtain.raycastTarget = false;
            InkUi.Stretch(_curtain);
            _curtainTime = 0f;
        }

        /// <summary>Somebody has seen enough. Not at once: the last blows of a lost fight must not close it.</summary>
        public bool IsWavedOn() => IsOpen && _time >= _config.PageDeaf && !GamePause.IsPaused && AnyPress(_joinManager.Players);

        /// <summary>Any button or key of theirs but the one that opens the pause menu.</summary>
        static bool AnyPress(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                for (int i = 0; player.InputSource != null && i < player.InputSource.Devices.Count; i++)
                {
                    if (player.InputSource.Devices[i] is Keyboard keys && keys.anyKey.wasPressedThisFrame && !keys.escapeKey.wasPressedThisFrame
                        || player.InputSource.Devices[i] is Gamepad pad && Buttons(pad).Any(button => button.wasPressedThisFrame))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static ButtonControl[] Buttons(Gamepad pad) => new[]
        {
            pad.buttonSouth, pad.buttonEast, pad.buttonWest, pad.buttonNorth, pad.leftShoulder, pad.rightShoulder, pad.leftTrigger, pad.rightTrigger,
        };

        void Clear()
        {
            if (_canvas != null)
            {
                Destroy(_canvas.gameObject);
            }

            _counts.Clear();
            _blossoms.Clear();
            _curtainTime = -1f;
        }

        // ---- What stands on it -------------------------------------------------------------------------------------------

        void Draw(Transform page, EndlessResult result)
        {
            Image ink = InkUi.Child<Image>("Ink", page);
            ink.color = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.88f);
            ink.raycastTarget = false;
            InkUi.Stretch(ink);
            InkUi.Stretch(InkUi.Picture("Air", page, _glyphs.Air, InkUi.Night, 0f, 0f, 0f, 0f));

            DrawWave(page, result);
            DrawNumbers(page, result);
            DrawBosses(page, result);
            for (int i = 0; i < result.Shares.Count; i++)
            {
                DrawShare(page, result.Shares[i], -72f - i * RowStep);
            }

            _button = InkUi.Picture("Any Button", page, _glyphs.YesOf(HudCorner.InHand(_joinManager.Players.Count > 0 ? _joinManager.Players[0].InputSource : null)), InkUi.Cream, 0f, -486f, 62f, 62f);
            _button.preserveAspect = true;
        }

        void DrawWave(Transform page, EndlessResult result)
        {
            ThingsToFindConfig kit = ThingsToFindConfig.Load();
            Color light = _better ? InkUi.Gold : new Color(0.66f, 0.52f, 1f);
            light.a = _better ? 0.42f : 0.28f;
            InkUi.Picture("Light", page, _glyphs.Glow, light, 0f, WaveUp, 980f, 520f);
            for (int side = -1; side <= 1; side += 2)
            {
                InkUi.Picture("Twig", page, _glyphs.Twig, InkUi.Gold, side * 296f, 300f, 300f, 75f).transform.localScale = new Vector3(side, 1f, 1f);
            }

            _wave = InkUi.Child<RectTransform>("Wave", page);
            InkUi.Place(_wave, 0f, WaveUp, 0f, 0f);
            if (_better)
            {
                InkUi.Picture("Wreath", _wave, kit.Wreath, InkUi.Gold, 0f, 0f, 310f, 310f).preserveAspect = true;
                for (int i = 0; i < 6; i++)
                {
                    float angle = (i * 60f + 30f) * Mathf.Deg2Rad;
                    _blossoms.Add(OpeningBlossom.Create(page, _glyphs, Mathf.Cos(angle) * 250f, WaveUp + Mathf.Sin(angle) * 118f, 74f));
                }
            }
            else
            {
                InkUi.Picture("Ring", _wave, _glyphs.Ring, InkUi.Gold, 0f, 0f, 250f, 250f);
            }

            Count(_wave, result.Run.Wave, 0f, 0f, 132f, 0.5f);
            Name(page, "Wave", 0f, 204f);

            if (result.Best.IsNone)
            {
                return;
            }

            RectTransform best = InkUi.Child<RectTransform>("Best", page);
            InkUi.Place(best, 560f, 392f, 0f, 0f);
            InkUi.Picture("Wreath", best, kit.Wreath, Faint(InkUi.Gold, _better ? 0.45f : 0.95f), 0f, 0f, 168f, 168f).preserveAspect = true;
            Still(best, result.Best.Wave, 0f, 0f, 62f, 0.5f, _better ? 0.6f : 1f);
            InkUi.Picture("Foes Sign", best, _glyphs.Mask, Faint(InkUi.Cream, 0.7f), -34f, -108f, 38f, 38f).preserveAspect = true;
            Still(best, result.Best.Foes, -8f, -108f, 34f, 0f, 0.8f);
            Name(page, "Best so far", 560f, 238f);
        }

        void DrawNumbers(Transform page, EndlessResult result)
        {
            const float y = 152f;
            InkUi.Picture("Foes Sign", page, _glyphs.Mask, InkUi.Cream, -420f, y, 74f, 74f).preserveAspect = true;
            Count(page, result.Run.Foes, -368f, y, 66f, 0f);
            Name(page, "Foes", -372f, y - 52f);
            InkUi.Picture("Bosses Sign", page, ThingsToFindConfig.Load().LastBlow, InkUi.Cream, -48f, y, 74f, 74f).preserveAspect = true;
            Count(page, result.Run.Bosses, 4f, y, 66f, 0f);
            Name(page, "Bosses", 0f, y - 52f);

            int seconds = Mathf.FloorToInt(result.Time), tens = seconds % 60 / 10;
            Still(page, seconds / 60, 366f, y, 66f, 1f, 1f);
            for (int dot = -1; dot <= 1; dot += 2)
            {
                InkUi.Picture("Dot", page, _glyphs.Diamond, InkUi.Gold, 380f, y + dot * 12f, 12f, 14f);
            }

            Still(page, tens, 394f, y, 66f, 0f, 1f);
            Still(page, seconds % 10, 394f + 0.535f * 66f, y, 66f, 0f, 1f);
            Name(page, "Time", 380f, y - 52f);
        }

        /// <summary>Each once; how often it fell stands at its edge.</summary>
        void DrawBosses(Transform page, EndlessResult result)
        {
            string[] titles = result.Bosses.Distinct().ToArray();
            float step = titles.Length > 1 ? Mathf.Min(BossStep, BossesWide / (titles.Length - 1)) : BossStep, size = Mathf.Min(BossSize, step * 0.92f);
            for (int i = 0; i < titles.Length; i++)
            {
                RectTransform boss = InkUi.Child<RectTransform>("Boss", page);
                InkUi.Place(boss, (i - (titles.Length - 1) * 0.5f) * step, 28f, 0f, 0f);
                EndlessSigns.Draw(boss, titles[i], size);
                int times = result.Bosses.Count(title => title == titles[i]);
                if (times > 1)
                {
                    InkUi.Picture("Times Blot", boss, _glyphs.Blot, Faint(InkUi.Night, 0.85f), size * 0.36f, -size * 0.36f, 46f, 46f);
                    Still(boss, times, size * 0.36f, -size * 0.36f, 32f, 0.5f, 1f);
                }
            }
        }

        /// <summary>As on the page after a lost stage: what they dealt, took and beat.</summary>
        void DrawShare(Transform page, EndlessResult.Share share, float y)
        {
            RectTransform row = InkUi.Child<RectTransform>($"Share {share.Player + 1}", page);
            InkUi.Place(row, 0f, y, 0f, 0f);
            InkUi.Picture("Board", row, _glyphs.Board, Faint(share.Color, 0.2f), 0f, 0f, 1180f, 90f);
            InkUi.Picture("Guard", row, _glyphs.Guard, share.Color, -486f, 0f, 80f, 80f);
            (Sprite Picture, int Value, float X)[] parts = { (_glyphs.Deal, share.Dealt, -330f), (_glyphs.Take, share.Taken, 0f), (_glyphs.Mask, share.Beaten, 310f) };
            foreach ((Sprite picture, int value, float x) in parts)
            {
                InkUi.Picture("Picture", row, picture, InkUi.Cream, x, 0f, 70f, 70f).preserveAspect = true;
                Count(row, value, x + 52f, 0f, 60f, 0f);
            }
        }

        static Color Faint(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static void Name(Transform page, string words, float x, float y)
        {
            if (SymbolNames.Shown)
            {
                SymbolNames.Write(page, words, Faint(InkUi.Cream, 0.8f), x, y, 260f, 24);
            }
        }

        void Count(Transform parent, int value, float x, float y, float height, float pivot) => _counts.Add((Still(parent, 0, x, y, height, pivot, 1f), value));

        NumeralGraphic Still(Transform parent, int value, float x, float y, float height, float pivot, float alpha)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", parent);
            InkUi.Place(number, x, y, 10f, height);
            number.Init(_glyphs.Numerals, pivot);
            number.color = Faint(InkUi.Gold, alpha);
            number.Value = value;
            return number;
        }

        // ---- How it comes and goes ---------------------------------------------------------------------------------------

        void Update()
        {
            if (IsOpen)
            {
                _time += GamePause.IsPaused ? 0f : Time.unscaledDeltaTime;
                Show();
            }
            else if (_curtainTime >= 0f)
            {
                _curtainTime += Time.unscaledDeltaTime;
                InkUi.Fade(_curtain, 1f - InkUi.InOut(InkUi.Part(_curtainTime, CurtainHold, CurtainTime)));
                if (_curtainTime >= CurtainHold + CurtainTime)
                {
                    Clear();
                }
            }
        }

        void Show()
        {
            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, ComeTime));
            _wave.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, InkUi.Out(InkUi.Part(_time, 0f, 0.6f)));
            float counted = InkUi.Out(InkUi.Part(_time, CountFrom, CountTime));
            foreach ((NumeralGraphic number, int value) in _counts)
            {
                number.Value = Mathf.RoundToInt(value * counted);
            }

            for (int i = 0; i < _blossoms.Count; i++)
            {
                _blossoms[i].Open(InkUi.Part(_time, BlossomsFrom + i * BlossomStep, BlossomTime));
            }

            if (_better && !_rang && _time >= BlossomsFrom)
            {
                _rang = true;
                SoundPlayer.PlayCue(lib => lib.LastFound, volume: 0.9f, pitchJitter: 0f);
            }

            float asks = _time < _config.PageDeaf ? 0f : 0.6f + 0.4f * Mathf.Sin((_time - _config.PageDeaf) * 3f);
            InkUi.Fade(_button, InkUi.Part(_time, _config.PageDeaf, 0.3f) * asks);
        }
    }
}
