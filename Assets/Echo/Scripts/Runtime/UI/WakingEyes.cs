using Echo.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The dark, and in it the eyes behind a mask that light up: somebody has woken at the stone once more. After the credits of whoever took the
    /// throne, before the title. Drawn; it fetches nothing.
    /// </summary>
    public sealed class WakingEyes : MonoBehaviour
    {
        /// <summary>The light begins, is all there, and it is over (s).</summary>
        const float From = 0.6f, Lit = 1.9f, Over = 3.7f;

        const float Apart = 58f, Long = 74f;

        static readonly Color Black = new Color(0.02f, 0.016f, 0.035f);

        InkDrawing _eyes;
        Image _glow;
        Color _light;
        float _time;

        public bool IsOver => _time >= Over;

        /// <param name="light">The colour of whoever it is.</param>
        public static WakingEyes Create(Transform parent, Color light)
        {
            WakingEyes page = InkUi.Child<WakingEyes>("Eyes", parent);
            InkUi.Stretch(page);
            Image dark = InkUi.Child<Image>("Dark", page.transform);
            dark.color = Black;
            dark.raycastTarget = false;
            InkUi.Stretch(dark);
            light.a = 1f;
            page._light = light;
            page._glow = InkUi.Picture("Glow", page.transform, EchoGlyphs.Load().Glow, light, 0f, 30f, 760f, 420f);
            page._eyes = InkDrawing.Create("Light", page.transform, 0f, 30f);
            page.Tick(0f);
            SoundPlayer.PlayCue(lib => lib.WakingGather, volume: 0.8f, pitchJitter: 0f, cooldown: 0f);
            return page;
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            float lit = InkUi.InOut(InkUi.Part(_time, From, Lit - From));
            // Not at once: it flickers like a wick that catches.
            float flicker = lit * Mathf.Lerp(0.55f + 0.45f * Mathf.Sin(_time * 31f) * Mathf.Sin(_time * 13f), 1f, lit);
            InkUi.Fade(_glow, 0.34f * flicker);
            _eyes.Mesh.Clear();
            Draw(_eyes.Mesh, _light, lit, flicker);
            _eyes.SetVerticesDirty();
        }

        /// <param name="open">How far the slits are open, 0 to 1.</param>
        static void Draw(InkMesh mesh, Color light, float open, float bright)
        {
            if (open <= 0f)
            {
                return;
            }

            Color edge = light, middle = Color.Lerp(light, Color.white, 0.75f);
            edge.a = middle.a = Mathf.Clamp01(bright);
            const int around = 28;
            for (float hand = -1f; hand <= 1f; hand += 2f)
            {
                var slit = new Vector2[around];
                for (int i = 0; i < around; i++)
                {
                    // Round inside and narrower outside, as the slits of the masks are.
                    float turn = Mathf.PI * 2f * i / around;
                    float x = Mathf.Cos(turn), y = Mathf.Sin(turn);
                    float tall = 12f * open * (1f - 0.35f * x);
                    var at = new Vector2(x * Long * 0.5f, y * tall + x * 3.5f + (1f - x * x) * 3f);
                    slit[hand > 0f ? i : around - 1 - i] = new Vector2(hand * (Apart + at.x), at.y);
                }

                mesh.Patch(slit, new Vector2(hand * (Apart - 6f), 1f), middle, edge);
            }
        }
    }
}
