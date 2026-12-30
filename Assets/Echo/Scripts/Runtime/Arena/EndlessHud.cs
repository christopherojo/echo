using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Arena
{
    /// <summary>
    /// While an endless fight runs: small under the party's level the foes beaten, the wave and the bosses beaten, each with its sign;
    /// and the number of a new wave for a moment large in the middle, with the picture of a boss that comes. Lies on the HUD's canvas.
    /// </summary>
    public sealed class EndlessHud : MonoBehaviour
    {
        /// <summary>From the upper edge to the middle of the row: the level's buds end above it.</summary>
        const float RowDown = 206f;
        const float ComeTime = 0.35f, NewWaveTime = 1.5f, PulseTime = 0.35f;

        CanvasGroup _row;
        CanvasGroup _large;
        NumeralGraphic _foes, _wave, _bosses, _largeWave;
        RectTransform _boss;
        float _shown;
        float _newWave = NewWaveTime;
        float _foePulse, _bossPulse;

        public bool IsShown { get; set; }

        /// <summary>The large number is on the screen.</summary>
        public bool Announces => _newWave < NewWaveTime;
        public int Wave => _wave.Value;
        public int Foes => _foes.Value;
        public int Bosses => _bosses.Value;

        void Awake()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _row = InkUi.Child<CanvasGroup>("Endless Count", transform);
            var row = (RectTransform)_row.transform;
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -RowDown);
            row.sizeDelta = Vector2.zero;
            InkUi.Picture("Board", row, glyphs.Board, Alpha(InkUi.Night, 0.5f), 0f, 0f, 452f, 62f);
            InkUi.Picture("Foes Sign", row, glyphs.Mask, InkUi.Cream, -176f, 0f, 42f, 42f).preserveAspect = true;
            _foes = Number("Foes", row, glyphs, -146f, 0f, 36f, 0f);
            InkUi.Picture("Wave Blot", row, glyphs.Blot, Alpha(InkUi.Night, 0.85f), 0f, 0f, 78f, 78f);
            InkUi.Picture("Wave Ring", row, glyphs.Ring, InkUi.Gold, 0f, 0f, 64f, 64f);
            _wave = Number("Wave", row, glyphs, 0f, 0f, 36f, 0.5f);
            InkUi.Picture("Bosses Sign", row, ThingsToFindConfig.Load().LastBlow, InkUi.Cream, 100f, 0f, 42f, 42f).preserveAspect = true;
            _bosses = Number("Bosses", row, glyphs, 130f, 0f, 36f, 0f);
            _row.alpha = 0f;

            _large = InkUi.Child<CanvasGroup>("Endless New Wave", transform);
            InkUi.Place(_large, 0f, 130f, 0f, 0f);
            InkUi.Picture("Blot", _large.transform, glyphs.Blot, Alpha(InkUi.Night, 0.62f), 0f, 0f, 340f, 340f);
            InkUi.Picture("Ring", _large.transform, glyphs.Ring, InkUi.Gold, 0f, 0f, 272f, 272f);
            _largeWave = Number("Number", _large.transform, glyphs, 0f, 0f, 150f, 0.5f);
            _boss = InkUi.Child<RectTransform>("Boss", _large.transform);
            InkUi.Place(_boss, 0f, -196f, 0f, 0f);
            _large.alpha = 0f;
            _large.gameObject.SetActive(false);
        }

        static NumeralGraphic Number(string name, Transform parent, EchoGlyphs glyphs, float x, float y, float height, float pivot)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>(name, parent);
            InkUi.Place(number, x, y, 10f, height);
            number.Init(glyphs.Numerals, pivot);
            number.color = InkUi.Gold;
            return number;
        }

        static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public void Count(int wave, int foes, int bosses)
        {
            _foePulse = foes > _foes.Value ? PulseTime : _foePulse;
            _bossPulse = bosses > _bosses.Value ? PulseTime : _bossPulse;
            _wave.Value = wave;
            _foes.Value = foes;
            _bosses.Value = bosses;
        }

        /// <param name="boss">The title of the boss that comes, or null.</param>
        public void NewWave(int wave, string boss)
        {
            _newWave = 0f;
            _largeWave.Value = wave;
            for (int i = _boss.childCount - 1; i >= 0; i--)
            {
                Destroy(_boss.GetChild(i).gameObject);
            }

            if (boss != null)
            {
                EndlessSigns.Draw(_boss, boss, 128f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _shown = Mathf.MoveTowards(_shown, IsShown ? 1f : 0f, dt / ComeTime);
            _row.alpha = InkUi.InOut(_shown);
            _foePulse = Pulse(_foes, _foePulse, dt);
            _bossPulse = Pulse(_bosses, _bossPulse, dt);

            _newWave = IsShown ? Mathf.Min(NewWaveTime, _newWave + dt) : NewWaveTime;
            if (_large.gameObject.activeSelf != Announces)
            {
                _large.gameObject.SetActive(Announces);
            }

            float leaves = InkUi.Part(_newWave, NewWaveTime - 0.4f, 0.4f);
            _large.alpha = InkUi.Part(_newWave, 0f, 0.18f) * (1f - leaves);
            _large.transform.localScale = Vector3.one * (Mathf.Lerp(1.5f, 1f, InkUi.OutBack(InkUi.Part(_newWave, 0f, 0.4f))) + 0.12f * leaves);
        }

        static float Pulse(NumeralGraphic number, float left, float deltaTime)
        {
            left = Mathf.Max(0f, left - deltaTime);
            number.transform.localScale = Vector3.one * (1f + 0.35f * left / PulseTime);
            return left;
        }
    }
}
