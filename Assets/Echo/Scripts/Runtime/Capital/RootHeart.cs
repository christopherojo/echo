using System;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The heart of something that holds on, and the root round it. Open, it beats: a blaze and a quick swell that runs through the root. Shut
    /// (out of reach, or not its turn) it only glimmers. Struck, the whole of it winces: it flares white, shrinks from the blade and shivers.
    /// </summary>
    public sealed class RootHeart : MonoBehaviour
    {
        const float Beat = 1.15f, WinceTime = 0.55f;

        [SerializeField] Transform _heart;

        [Tooltip("What swells and winces with it.")]
        [SerializeField] Transform[] _root = Array.Empty<Transform>();

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("How large its light is while it beats (m).")]
        [SerializeField] float _wide = 4.2f;

        Vector3[] _sizes, _places;
        MaterialPropertyBlock _block;
        MeshRenderer _halo;
        Material _round;
        HitReel _reel;
        Vector3 _away;
        float _shown, _open, _winced, _time;

        /// <summary>It can be struck now.</summary>
        public bool IsOpen { get; set; }

        /// <summary>It is there at all.</summary>
        public bool IsThere { get; set; } = true;

        /// <summary>1 just after a blow, 0 when that is over.</summary>
        public float Winced => _winced;

        void Awake()
        {
            _sizes = Array.ConvertAll(_root, part => part.localScale);
            _places = Array.ConvertAll(_root, part => part.localPosition);
            _block = new MaterialPropertyBlock();
            _reel = new HitReel(gameObject, white: 0.75f);
            _round = KeeperLight.Made(_light, 1, 0.3f, 0f, 0.2f);
            _halo = KeeperLight.Halo(transform, "Heart Light", _round);
            _halo.gameObject.layer = _heart.gameObject.layer;
            _halo.enabled = false;
            _heart.localScale = Vector3.zero;
        }

        void OnDestroy() => Destroy(_round);

        /// <param name="way">Where the blow was going.</param>
        /// <param name="felt">It did something. If not, the root only shivers.</param>
        public void Wince(Vector3 way, bool felt)
        {
            way.y = 0f;
            _away = way.sqrMagnitude > 0.001f ? way.normalized : Vector3.forward;
            _winced = felt ? 1f : 0.35f;
            if (felt)
            {
                _reel.Hit(0f);
            }
        }

        /// <summary>Two quick beats and a rest, like a heart's (0 to 1).</summary>
        static float Beats(float time)
        {
            float t = Mathf.Repeat(time / Beat, 1f);
            return Mathf.Max(Mathf.Exp(-Mathf.Pow((t - 0.12f) / 0.07f, 2f)), 0.65f * Mathf.Exp(-Mathf.Pow((t - 0.36f) / 0.08f, 2f)));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            _reel.Tick(dt);
            _winced = Mathf.MoveTowards(_winced, 0f, dt / WinceTime);
            _shown = Mathf.MoveTowards(_shown, IsThere ? 1f : 0f, dt * 4f);
            _open = Mathf.MoveTowards(_open, IsOpen && IsThere ? 1f : 0f, dt * 3f);
            float beats = Beats(_time);
            _heart.localScale = Vector3.one * (_shown * (Mathf.Lerp(0.6f + 0.05f * Mathf.Sin(_time * 1.6f), 1.15f + 0.6f * beats, _open) + 0.5f * _winced));

            // The swell runs through it from the heart outward; a blow makes it shrink away and shiver.
            float shivers = _winced * Mathf.Sin(_time * 52f), swells = 1f + 0.09f * _open * beats - 0.16f * _winced * _winced;
            for (int i = 0; i < _root.Length; i++)
            {
                Transform part = _root[i];
                part.localScale = _sizes[i] * swells;
                Vector3 away = part.parent != null ? part.parent.InverseTransformDirection(_away) : _away;
                part.localPosition = _places[i] + away * (0.28f * _winced * _winced) + Vector3.Cross(Vector3.up, away) * (0.09f * shivers);
            }

            float light = _shown * Mathf.Lerp(0.18f, 0.75f + 0.75f * beats, _open) + 1.2f * _winced * _shown;
            Face(_wide * Mathf.Lerp(0.45f, 0.85f + 0.3f * beats, _open));
            KeeperLight.Shine(_halo, _block, Color.Lerp(KeeperLight.Violet, KeeperLight.Warm, _open), Color.Lerp(KeeperLight.Pale, KeeperLight.WarmPale, _open), light);
        }

        /// <summary>What only the lake shows is looked at from under it.</summary>
        void Face(float size)
        {
            Camera view = Camera.main;
            if (view == null || _halo.gameObject.layer != CapitalLayers.OnlyMirrored)
            {
                KeeperLight.FaceCamera(_halo.transform, _heart.position, size, 0.9f);
                return;
            }

            Vector3 eye = view.transform.position;
            eye.y = -eye.y;
            Vector3 way = (_heart.position - eye).normalized;
            _halo.transform.SetPositionAndRotation(_heart.position - way * 0.9f, Quaternion.LookRotation(way));
            _halo.transform.localScale = Vector3.one * size;
        }
    }
}
