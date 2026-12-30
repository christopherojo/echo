using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The best wave of a party as large as this one, cut into the stone in the middle: seen before one begins, and gone with the stone's
    /// own ways while one fights.
    /// </summary>
    public sealed class EndlessCarving : MonoBehaviour
    {
        /// <summary>Canvas units for a metre, and how high it lies over the stone (m).</summary>
        const float Units = 200f, Clear = 0.025f;

        static readonly Color Cut = new Color(0.16f, 0.1f, 0.12f, 0.72f), Edge = new Color(1f, 0.93f, 0.78f, 0.35f);

        [Tooltip("How wide the ring round the number is (m).")]
        [SerializeField, Min(0.2f)] float _width = 2.2f;

        CanvasGroup _group;
        NumeralGraphic _number, _edge;

        public int Shown => _number.Value;

        void Awake()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            var board = new GameObject("Best Wave", typeof(RectTransform)).AddComponent<Canvas>();
            board.transform.SetParent(transform, false);
            board.renderMode = RenderMode.WorldSpace;
            board.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            // Flat on the stone, its head to the north, where the camera looks.
            board.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            board.transform.position = transform.position + Vector3.up * Clear;
            Vector3 grown = transform.lossyScale;
            board.transform.localScale = new Vector3(1f / (Units * grown.x), 1f / (Units * grown.y), 1f / (Units * grown.z));
            _group = board.gameObject.AddComponent<CanvasGroup>();
            float size = _width * Units;
            // A light lower edge, as on something cut in.
            InkUi.Picture("Ring Edge", board.transform, glyphs.Ring, Edge, 0f, -size * 0.012f, size, size);
            InkUi.Picture("Ring", board.transform, glyphs.Ring, Cut, 0f, 0f, size, size);
            InkUi.Picture("Wreath", board.transform, ThingsToFindConfig.Load().Wreath, Cut, 0f, 0f, size * 0.86f, size * 0.86f).preserveAspect = true;
            _edge = Number(board.transform, glyphs, -size * 0.014f, size * 0.36f, Edge);
            _number = Number(board.transform, glyphs, 0f, size * 0.36f, Cut);
        }

        static NumeralGraphic Number(Transform board, EchoGlyphs glyphs, float y, float height, Color color)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", board);
            InkUi.Place(number, 0f, y, 10f, height);
            number.Init(glyphs.Numerals, 0.5f);
            number.color = color;
            return number;
        }

        /// <param name="wave">0: nobody has got anywhere yet, and there is no number.</param>
        /// <param name="seen">0 to 1.</param>
        public void Show(int wave, float seen)
        {
            _number.Value = _edge.Value = wave;
            _number.enabled = _edge.enabled = wave > 0;
            _group.alpha = seen;
        }
    }
}
