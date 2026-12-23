using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a boss's body shows when a blow lands: it goes white for a moment and holds still as long as the sword does.</summary>
    public sealed class HitReel
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        const float FlashTime = 0.09f;

        readonly Renderer[] _renderers;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        float _flash;
        float _still;

        public HitReel(GameObject model)
        {
            _renderers = model.GetComponentsInChildren<Renderer>(true);
        }

        /// <param name="still">Hit stop (s).</param>
        public void Hit(float still)
        {
            _flash = FlashTime;
            _still = Mathf.Max(_still, still);
            Show(0.8f);
        }

        /// <summary>Returns the time the body may move by this frame: none while it holds still.</summary>
        public float Tick(float deltaTime)
        {
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                Show(_flash > 0f ? 0.8f : 0f);
            }

            float held = Mathf.Min(_still, deltaTime);
            _still -= held;
            return deltaTime - held;
        }

        public void Clear()
        {
            _flash = _still = 0f;
            Show(0f);
        }

        void Show(float amount)
        {
            _block.SetColor(FlashColorId, new Color(1f, 1f, 1f, amount));
            foreach (Renderer renderer in _renderers)
            {
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
