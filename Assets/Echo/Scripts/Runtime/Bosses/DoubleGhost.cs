using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A figure of light: the ones left behind the double's blade, and its echoes. While it is an echo that moves by itself
    /// (<see cref="Is"/>) a player's blade meets it.
    /// </summary>
    public sealed class DoubleGhost : MonoBehaviour, IHittable
    {
        /// <summary>What a blow on an echo does. True if it stopped an attack.</summary>
        public delegate bool Blow(DoubleGhost ghost, in HitInfo hit);

        [SerializeField] DoubleFigure _figure;

        [Tooltip("What a blade meets. Off unless it is an echo that moves by itself; a mere picture has none.")]
        [SerializeField] Collider _collider;
        [SerializeField] Renderer[] _renderers = new Renderer[0];

        static readonly int DeepId = Shader.PropertyToID("_Deep"), BrightId = Shader.PropertyToID("_Bright"), RimId = Shader.PropertyToID("_Rim");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), FadeId = Shader.PropertyToID("_Fade"), TornId = Shader.PropertyToID("_Torn");

        const float FlashTime = 0.14f;

        MaterialPropertyBlock _block;
        DoubleFighter _is;
        float _flash;

        /// <summary>The echo this shows, or null for a picture that nothing can touch.</summary>
        public DoubleFighter Is
        {
            get => _is;
            set
            {
                _is = value;
                if (_collider != null)
                {
                    _collider.enabled = value != null;
                }
            }
        }

        /// <summary>Only these slices of it show (<c>EchoTorn.hlsl</c>); zero for all of it. Set before <see cref="Show"/>, each time.</summary>
        public Vector4 Torn { private get; set; }

        /// <summary>Set by the fight.</summary>
        public Blow Struck { get; set; }

        /// <summary>One that only waits for its turn no sword can touch, but an echo of theirs can (N427).</summary>
        public bool IsHitBy(in HitInfo hit) => _is != null && Struck != null && _is.Act != DoubleAct.Met && (_is.Act != DoubleAct.Waits || hit.IsEcho);

        public bool ReceiveHit(in HitInfo hit)
        {
            _flash = 1f;
            return Struck(this, hit);
        }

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
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime / FlashTime);
            Color light = Color.Lerp(color, Color.white, Mathf.Max(pale, 0.85f * _flash));
            _block.SetColor(DeepId, Color.Lerp(new Color(0.2f, 0.1f, 0.34f), light, 0.4f));
            _block.SetColor(BrightId, Color.Lerp(light, Color.white, 0.3f));
            _block.SetColor(RimId, light);
            _block.SetFloat(AlphaId, Mathf.Clamp01(alpha));
            _block.SetFloat(FadeId, Mathf.Clamp01(alpha * 1.6f));
            _block.SetVector(TornId, Torn);
            Torn = Vector4.zero;
            foreach (Renderer one in _renderers)
            {
                one.SetPropertyBlock(_block);
            }

            _figure.Stand(at, heading);
        }

        public void Hide()
        {
            Is = null;
            _flash = 0f;
            gameObject.SetActive(false);
        }
    }
}
