using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A figure of light: the pale picture ahead of the double, the ones left behind its blade, and its echoes.</summary>
    public sealed class DoubleGhost : MonoBehaviour
    {
        [SerializeField] DoubleFigure _figure;
        [SerializeField] Renderer[] _renderers = new Renderer[0];

        static readonly int DeepId = Shader.PropertyToID("_Deep"), BrightId = Shader.PropertyToID("_Bright"), RimId = Shader.PropertyToID("_Rim");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), FadeId = Shader.PropertyToID("_Fade");

        MaterialPropertyBlock _block;

        public DoubleFigure Figure => _figure;
        public bool IsShown => gameObject.activeSelf;

        /// <param name="alpha">0 to 1; at 0 it is gone.</param>
        /// <param name="pale">How far its colour is washed out.</param>
        public void Show(Vector3 at, float heading, Color color, float alpha, float pale = 0f)
        {
            if (alpha <= 0.01f)
            {
                Hide();
                return;
            }

            if (!IsShown)
            {
                gameObject.SetActive(true);
                _figure.Trail.Forget();
            }

            _block ??= new MaterialPropertyBlock();
            Color light = Color.Lerp(color, Color.white, pale);
            _block.SetColor(DeepId, Color.Lerp(new Color(0.2f, 0.1f, 0.34f), light, 0.4f));
            _block.SetColor(BrightId, Color.Lerp(light, Color.white, 0.3f));
            _block.SetColor(RimId, light);
            _block.SetFloat(AlphaId, Mathf.Clamp01(alpha));
            _block.SetFloat(FadeId, Mathf.Clamp01(alpha * 1.6f));
            foreach (Renderer one in _renderers)
            {
                one.SetPropertyBlock(_block);
            }

            _figure.Stand(at, heading);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
