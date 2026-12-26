using Echo.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// An upgrade explained in one line: what it makes better, how much of it they have, and after an arrow how much they would
    /// have if they chose it once more. Around the middle of its place.
    /// </summary>
    public sealed class UpgradeNote : MonoBehaviour
    {
        const float Gap = 14f;

        PenText _what;
        PenText _now;
        PenText _next;
        Image _arrow;
        bool _stacked;
        float _size;
        UpgradeKind _kind;
        int _times = -1;
        bool _onlyNow;

        /// <param name="stacked">The numbers below the words, for a narrow place.</param>
        public static UpgradeNote Create(Transform parent, float x, float y, int size, bool stacked)
        {
            UpgradeNote note = InkUi.Child<UpgradeNote>("Upgrade Note", parent);
            InkUi.Place(note, x, y, 0f, 0f);
            note._stacked = stacked;
            note._size = size;
            note._what = note.Words("What", size, InkUi.Cream);
            note._now = note.Words("Now", size, InkUi.Gold);
            note._next = note.Words("Next", size, InkUi.Gold);
            note._arrow = InkUi.Picture("Arrow", note.transform, EchoGlyphs.Load().Arrow, InkUi.Cream, 0f, 0f, size * 0.9f, size * 0.9f);
            return note;
        }

        PenText Words(string name, int size, Color color)
        {
            PenText text = PenText.Create(name, transform, string.Empty, size, TextAnchor.MiddleCenter, color);
            InkUi.Place(text, 0f, 0f, 0f, size * 1.2f);
            return text;
        }

        /// <param name="times">How often it was chosen; at the most there is only what they have.</param>
        /// <param name="onlyNow">Nothing to choose here: only what they have, not what else there would be to get.</param>
        public void Show(UpgradeKind kind, int times, ProgressionConfig config, bool onlyNow = false)
        {
            if (_kind == kind && _times == times && _onlyNow == onlyNow)
            {
                return;
            }

            _kind = kind;
            _times = times;
            _onlyNow = onlyNow;
            bool more = !onlyNow && times < config.MostOf(kind);
            // What was never chosen gives nothing yet: only what it would give is worth a word.
            bool some = times > 0;
            _what.text = UpgradeWords.What(kind);
            _now.text = some ? UpgradeWords.Gives(kind, times, config) : string.Empty;
            _next.text = more ? UpgradeWords.Gives(kind, times + 1, config) : string.Empty;
            _arrow.enabled = some && more && _arrow.sprite != null;

            float what = _what.preferredWidth;
            float now = some ? _now.preferredWidth : 0f;
            float next = more ? _next.preferredWidth : 0f;
            float arrow = some && more ? _size * 0.9f + Gap * 2f : 0f;
            float numbers = now + arrow + next;
            float whole = _stacked ? numbers : what + Gap + numbers;
            float row = _stacked ? -_size * 1.1f : 0f;
            float x = -whole * 0.5f;
            _what.rectTransform.anchoredPosition = new Vector2(_stacked ? 0f : x + what * 0.5f, 0f);
            x += _stacked ? 0f : what + Gap;
            _now.rectTransform.anchoredPosition = new Vector2(x + now * 0.5f, row);
            _arrow.rectTransform.anchoredPosition = new Vector2(x + now + arrow * 0.5f, row);
            _next.rectTransform.anchoredPosition = new Vector2(x + now + arrow + next * 0.5f, row);
        }
    }
}
