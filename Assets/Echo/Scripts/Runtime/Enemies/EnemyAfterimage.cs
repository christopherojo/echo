using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The hollow echoes' tell (D25): during a wind-up a faint ghost of the body appears where and how the attack will
    /// land, frozen in its end pose, and grows clearer as the attack comes. The ghost is a second copy of the model
    /// with a translucent glow material.
    /// </summary>
    public sealed class EnemyAfterimage : MonoBehaviour
    {
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        [SerializeField] Animator _ghost;
        [Tooltip("Strongest the ghost gets (0 to 1).")]
        [SerializeField, Range(0f, 1f)] float _maxAlpha = 0.45f;

        Enemy _enemy;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        string _shownClip;

        void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _block = new MaterialPropertyBlock();
            if (_ghost != null)
            {
                _renderers = _ghost.GetComponentsInChildren<Renderer>(true);
                _ghost.gameObject.SetActive(false);
            }
        }

        void LateUpdate()
        {
            if (_ghost == null || _enemy == null)
            {
                return;
            }

            if (!_enemy.TryGetAfterimage(out string clip, out Vector3 offset, out float progress))
            {
                if (_shownClip != null)
                {
                    _ghost.gameObject.SetActive(false);
                    _shownClip = null;
                }

                return;
            }

            if (_shownClip != clip)
            {
                _shownClip = clip;
                _ghost.gameObject.SetActive(true);
                _ghost.speed = 0f;
                _ghost.Play(clip, 0, 1f);
                _ghost.Update(0f);
            }

            _ghost.transform.localPosition = offset;
            _block.SetFloat(AlphaId, Alpha(progress, Time.time) * _maxAlpha);
            foreach (Renderer ghostRenderer in _renderers)
            {
                ghostRenderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>0 to 1: fades in over the first part of the wind-up, flickering like the echoes do.</summary>
        public static float Alpha(float progress, float time)
        {
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / 0.4f));
            float flicker = 0.8f + 0.2f * Mathf.Sin(time * 37f);
            return Mathf.Clamp01(rise * flicker);
        }
    }
}
