using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>
    /// The harmless past guard that runs to the arch in the Awakening opening. Visual only: no collider, input, hits,
    /// echo charges, player ring or camera weight. Separate from the combat echo (EchoGhost), which replays recorded
    /// sword hits. Its model, animator and material come from an <see cref="AwakeningGuideLook"/> and are built when the
    /// scene starts, so swapping the look asset changes the guide without rebuilding the scene.
    /// </summary>
    public sealed class AwakeningGuide : MonoBehaviour
    {
        [SerializeField] AwakeningGuideLook _look;

        Transform _model;
        Animator _animator;
        Renderer[] _renderers = new Renderer[0];
        MaterialPropertyBlock _block;
        int _alphaId;
        string _state;

        public AwakeningGuideLook Look => _look;

        /// <summary>Current fade, 0 (gone) to 1 (fully shown).</summary>
        public float Fade { get; private set; }

        public string State => _state;
        public bool IsVisible => Fade > 0.001f;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            Rebuild();
        }

        /// <summary>Replaces the guide's look (and its model) at runtime.</summary>
        public void SetLook(AwakeningGuideLook look)
        {
            _look = look;
            Rebuild();
        }

        void Rebuild()
        {
            if (_model != null)
            {
                Destroy(_model.gameObject);
            }

            _model = null;
            _animator = null;
            _state = null;
            _renderers = new Renderer[0];
            if (_look == null || _look.Model == null)
            {
                return;
            }

            GameObject model = Instantiate(_look.Model, transform, false);
            model.name = "Guide Model";
            _model = model.transform;
            _model.localPosition = Vector3.zero;
            _model.localRotation = Quaternion.Euler(0f, _look.ModelYaw, 0f);
            _model.localScale = Vector3.one * _look.Scale;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                Destroy(collider);
            }

            _animator = model.GetComponentInChildren<Animator>();
            if (_animator == null && _look.Controller != null)
            {
                _animator = model.AddComponent<Animator>();
            }

            if (_animator != null)
            {
                _animator.runtimeAnimatorController = _look.Controller;
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            _alphaId = Shader.PropertyToID(_look.AlphaProperty);
            _renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in _renderers)
            {
                if (_look.Material != null)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = _look.Material;
                    }

                    renderer.sharedMaterials = materials;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    skin.updateWhenOffscreen = true;
                }
            }

            ApplyFade();
        }

        /// <summary>Places the guide and plays an animator state (by name, from the look).</summary>
        public void Pose(Vector3 position, Vector3 facing, string state)
        {
            facing.y = 0f;
            transform.SetPositionAndRotation(position,
                facing.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(facing.normalized, Vector3.up) : transform.rotation);
            Play(state);
        }

        public void Play(string state)
        {
            if (state == _state || string.IsNullOrEmpty(state))
            {
                return;
            }

            _state = state;
            if (_animator != null && _animator.runtimeAnimatorController != null && _animator.isActiveAndEnabled)
            {
                int hash = Animator.StringToHash(state);
                if (_animator.HasState(0, hash))
                {
                    _animator.CrossFadeInFixedTime(hash, 0.12f, 0);
                }
            }
        }

        /// <summary>Moves the fade toward <paramref name="target"/> (0 to 1) at <paramref name="speed"/> per second.</summary>
        public void FadeTowards(float target, float speed, float deltaTime)
        {
            SetFade(Mathf.MoveTowards(Fade, target, speed * deltaTime));
        }

        public void SetFade(float fade)
        {
            Fade = Mathf.Clamp01(fade);
            ApplyFade();
        }

        void ApplyFade()
        {
            float alpha = (_look != null ? _look.Alpha : 1f) * Fade;
            bool visible = Fade > 0.001f;
            foreach (Renderer renderer in _renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                renderer.enabled = visible;
                renderer.GetPropertyBlock(_block);
                _block.SetFloat(_alphaId, alpha);
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
