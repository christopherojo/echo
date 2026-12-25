using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>Somebody of that night, as the lake remembers them: posed from outside, and shown or faded as a whole.</summary>
    public sealed class NightFigure : MonoBehaviour
    {
        static readonly int Alpha = Shader.PropertyToID("_Alpha");

        [SerializeField] Animator _animator;
        [SerializeField] float _alpha = 0.8f;

        [Tooltip("What they carry, which can change hands.")]
        [SerializeField] GameObject _sword;
        [SerializeField] GameObject _lamp;

        ClipPoser _poser;
        Renderer[] _parts;
        MaterialPropertyBlock _block;
        float _time;

        public float Fade { get; private set; }

        void Awake()
        {
            _poser = new ClipPoser(_animator, name);
            _parts = _animator.GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            Show(0f);
        }

        void OnDestroy() => _poser?.Destroy();

        public void Carry(bool sword, bool lamp)
        {
            if (_sword != null && _sword.activeSelf != sword)
            {
                _sword.SetActive(sword);
            }

            if (_lamp != null && _lamp.activeSelf != (lamp && Fade > 0.02f))
            {
                _lamp.SetActive(lamp && Fade > 0.02f);
            }
        }

        public void Show(float fade)
        {
            Fade = Mathf.Clamp01(fade);
            foreach (Renderer part in _parts)
            {
                part.enabled = Fade > 0.01f;
                part.GetPropertyBlock(_block);
                _block.SetFloat(Alpha, _alpha * Fade);
                part.SetPropertyBlock(_block);
            }

            if (_lamp != null && Fade <= 0.02f)
            {
                _lamp.SetActive(false);
            }
        }

        /// <summary>Goes on in a clip that repeats.</summary>
        public void Loop(AnimationClip clip, float dt, float speed = 1f)
        {
            _time = clip == _poser.Clip ? _time + dt * speed : 0f;
            _poser.Pose(clip, Mathf.Repeat(_time, clip.length), 0.2f, dt);
        }

        /// <summary>One moment of a clip.</summary>
        public void At(AnimationClip clip, float share, float dt) => _poser.Pose(clip, clip.length * Mathf.Clamp01(share), 0.2f, dt);
    }
}
