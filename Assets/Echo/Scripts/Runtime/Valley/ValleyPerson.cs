using System;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// Somebody of the valley's last morning. They go through one gesture over and over that comes to nothing; once they have what was
    /// missing they finish it, and then they let go and only light is left.
    /// </summary>
    public sealed class ValleyPerson : MonoBehaviour
    {
        static readonly int Flash = Shader.PropertyToID("_FlashColor");
        static readonly Color Light = new Color(0.93f, 0.86f, 1f);

        [SerializeField] Animator _animator;

        [Tooltip("What they do in vain, what they do once they have it, and how they come to rest.")]
        [SerializeField] AnimationClip _missing;
        [SerializeField] AnimationClip _finish;
        [SerializeField] AnimationClip _fade;

        [Tooltip("The finishing gesture happens once and is held (or goes on and on).")]
        [SerializeField] bool _once;

        [Tooltip("In their hands until they finish (optional).")]
        [SerializeField] GameObject _held;

        [Tooltip("Turns after whoever carries the missing thing.")]
        [SerializeField] Transform _head;

        [Tooltip("They turn their head at most this far (degrees).")]
        [Range(0f, 90f)] [SerializeField] float _turn = 62f;

        ClipPoser _poser;
        Renderer[] _parts;
        MaterialPropertyBlock _block;
        float _time;
        float _fading = -1f;
        float _watching;
        AnimationClip _playing;
        bool _playOnce;

        /// <summary>Who has what they are missing (null: nobody).</summary>
        public Transform Watches { get; set; }
        public bool IsGone { get; private set; }
        public Vector3 Heart => transform.position + Vector3.up * 1.1f;

        void Awake()
        {
            _poser = new ClipPoser(_animator, name);
            _parts = GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            Play(_missing, once: false);
        }

        void OnDestroy() => _poser?.Destroy();

        /// <summary>From now on they do this, once or over and over.</summary>
        public void Play(AnimationClip clip, bool once)
        {
            _playing = clip;
            _playOnce = once;
            _time = 0f;
        }

        /// <summary>They have it.</summary>
        public void Finish()
        {
            Play(_finish, _once);
            if (_held != null)
            {
                _held.SetActive(false);
            }
        }

        /// <summary>They let go long ago.</summary>
        public void BeGone()
        {
            IsGone = true;
            foreach (Renderer part in _parts)
            {
                part.enabled = false;
            }

            if (_held != null)
            {
                _held.SetActive(false);
            }
        }

        /// <summary>This has left their hands: it doesn't go when they do.</summary>
        public void HandOver(Transform thing) => _parts = Array.FindAll(_parts, part => !part.transform.IsChildOf(thing));

        /// <summary>They turn to light in so long (s), and come to rest with the last of it.</summary>
        public void LetGo(float time) => _fading = Mathf.Max(0.1f, time);

        void LateUpdate()
        {
            if (IsGone)
            {
                return;
            }

            float dt = Time.deltaTime;
            _time += dt;
            if (_fading >= 0f)
            {
                _fading -= dt;
                if (_playing != _fade && _fade != null && _fading < _fade.length)
                {
                    Play(_fade, once: true);
                }

                Shine(Mathf.Clamp01(1.1f - _fading / 0.9f));
                if (_fading <= 0f)
                {
                    foreach (Renderer part in _parts)
                    {
                        part.enabled = false;
                    }

                    IsGone = true;
                    return;
                }
            }

            if (_playing != null)
            {
                _poser.Pose(_playing, _playOnce ? Mathf.Min(_time, _playing.length) : Mathf.Repeat(_time, _playing.length), 0.35f, dt);
            }

            Look(dt);
        }

        void Shine(float share)
        {
            Color color = Light;
            color.a = share;
            foreach (Renderer part in _parts)
            {
                part.GetPropertyBlock(_block);
                _block.SetColor(Flash, color);
                part.SetPropertyBlock(_block);
            }
        }

        /// <summary>Only the head follows them; the hands go on.</summary>
        void Look(float dt)
        {
            if (_head == null)
            {
                return;
            }

            float angle = 0f;
            if (Watches != null)
            {
                Vector3 off = Watches.position - transform.position;
                angle = Vector3.SignedAngle(transform.forward, new Vector3(off.x, 0f, off.z), Vector3.up);
            }

            // Behind their back they let it go again.
            float wanted = Mathf.Abs(angle) > 140f ? 0f : Mathf.Clamp(angle, -_turn, _turn);
            _watching = Mathf.MoveTowards(_watching, wanted, dt * 130f);
            if (Math.Abs(_watching) > 0.1f)
            {
                _head.rotation = Quaternion.AngleAxis(_watching, Vector3.up) * _head.rotation;
            }
        }
    }
}
