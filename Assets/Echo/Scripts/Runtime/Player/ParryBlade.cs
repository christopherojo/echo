using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Makes a parry plain to see: for as long as it would catch a blow the whole blade shines in its player's colour. A blow
    /// that is caught turns it white, and it dies down slowly; a parry that caught nothing goes dark at once.
    /// </summary>
    public sealed class ParryBlade : MonoBehaviour
    {
        const float CaughtTime = 0.45f;
        static readonly int FlashId = Shader.PropertyToID("_FlashColor");

        PlayerController _player;
        Renderer[] _blade;
        MaterialPropertyBlock _block;
        float _caught;
        bool _hadCaught;
        bool _lit;

        /// <summary>How much of the blade is light right now, 0 to 1.</summary>
        public float Shine { get; private set; }

        void Start()
        {
            _player = GetComponent<PlayerController>();
            _blade = TryGetComponent(out SwordTrail sword) ? sword.Blade : new Renderer[0];
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            ParryState parry = _player.Parry;
            bool active = parry.Phase == ParryPhase.Active;
            bool caught = parry.Succeeded && parry.IsBusy;
            _caught = caught && !_hadCaught ? CaughtTime : Mathf.Max(0f, _caught - Time.deltaTime);
            _hadCaught = caught;

            float white = Mathf.Clamp01(_caught / CaughtTime);
            Shine = Mathf.Max(active ? 0.92f : 0f, white);
            Light(Color.Lerp(Color.Lerp(_player.Color, Color.white, 0.3f), Color.white, white));
        }

        void Light(Color color)
        {
            if (Shine <= 0f && !_lit)
            {
                return;
            }

            _lit = Shine > 0f;
            color.a = Shine;
            foreach (Renderer part in _blade)
            {
                if (part != null)
                {
                    part.GetPropertyBlock(_block);
                    _block.SetColor(FlashId, color);
                    part.SetPropertyBlock(_block);
                }
            }
        }
    }
}
