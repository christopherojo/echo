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
        readonly float _white;
        float _flash;
        float _still;

        /// <param name="white">How white it goes (0 to 1). A very large body takes less, or it blots out the fight.</param>
        public HitReel(GameObject model, float white = 0.8f)
        {
            _white = white;
            _renderers = model.GetComponentsInChildren<Renderer>(true);
        }

        /// <param name="still">Hit stop (s).</param>
        public void Hit(float still)
        {
            _flash = FlashTime;
            _still = Mathf.Max(_still, still);
            Show(_white);
        }

        /// <summary>Returns the time the body may move by this frame: none while it holds still.</summary>
        public float Tick(float deltaTime)
        {
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                Show(_flash > 0f ? _white : 0f);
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
            foreach (Renderer renderer in _renderers)
            {
                // The light in its open parts (BossHitZones) is on the same renderers, and stays.
                renderer.GetPropertyBlock(_block);
                _block.SetColor(FlashColorId, new Color(1f, 1f, 1f, amount));
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
