using System;
using Echo.Audio;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What would come of a side, shown in front of the thing itself (<see cref="VisionBeats"/>). The throne: gold runs out of it over the
    /// ground to violet people, and they stand still for ever. The tree: they rise as petals, and it grows green where they stood.
    /// </summary>
    public sealed class ChoiceVision : MonoBehaviour
    {
        const int Points = 26;

        static readonly Color Gold = new Color(1f, 0.72f, 0.22f), GoldPale = new Color(1f, 0.95f, 0.74f);

        [SerializeField] Side _side;
        [SerializeField] NightFigure[] _people = Array.Empty<NightFigure>();
        [SerializeField] AnimationClip[] _clips = Array.Empty<AnimationClip>();

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("The gold runs from the first of these to the second, and so on in pairs.")]
        [SerializeField] Vector3[] _roots = Array.Empty<Vector3>();

        [Tooltip("What grows where they stood.")]
        [SerializeField] Transform[] _green = Array.Empty<Transform>();
        [SerializeField] ParticleSystem _petals;

        LineRenderer[] _lines = Array.Empty<LineRenderer>();
        Vector3[] _size;
        Vector3[] _points;
        Material _made;
        MaterialPropertyBlock _block;
        float _time = -1f;
        float _length = 2.5f;
        bool _over;
        float _fades = 1f;

        /// <summary>It has begun.</summary>
        public bool IsShown => _time >= 0f;
        public VisionBeats Now => VisionBeats.Of(_side, _time, _length);

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _points = new Vector3[Points];
            _size = Array.ConvertAll(_green, one => one.localScale);
            _lines = new LineRenderer[_roots.Length / 2];
            _made = KeeperLight.Made(_light, 0, 0.6f, 0.15f, 0.7f, 0.03f);
            for (int i = 0; i < _lines.Length; i++)
            {
                _lines[i] = KeeperLight.Line(transform, "Gold Root", _made, 0.42f, new Keyframe(0f, 1f), new Keyframe(0.7f, 0.6f), new Keyframe(1f, 0.15f));
                _lines[i].enabled = false;
            }

            foreach (Transform one in _green)
            {
                one.gameObject.SetActive(false);
            }
        }

        void OnDestroy() => Destroy(_made);

        /// <param name="length">How long the camera looks at it (s).</param>
        public void Begin(float length)
        {
            _length = Mathf.Max(0.5f, length);
            _time = 0f;
            SoundPlayer.PlayCue(lib => _side == Side.HoldOn ? lib.StoneGrind : lib.BudRustle, volume: 0.8f, pitchJitter: 0f, cooldown: 0.3f, worldPos: transform.position);
        }

        /// <summary>They have seen it come before: it stands there as it ends, without a sound.</summary>
        public void Stand(float length)
        {
            _length = Mathf.Max(0.5f, length);
            _time = 2f * _length;
        }

        /// <summary>The choice is over: it goes.</summary>
        public void End() => _over = true;

        void Update()
        {
            if (_time < 0f || GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _time += dt;
            _fades = Mathf.MoveTowards(_fades, _over ? 0f : 1f, dt / 0.8f);
            VisionBeats now = Now;
            for (int i = 0; i < _people.Length; i++)
            {
                _people[i].Show(now.People * _fades);
                if (_people[i].Fade > 0f)
                {
                    _people[i].Loop(_clips[i % _clips.Length], dt, now.Walks * (0.9f + 0.1f * i));
                }
            }

            for (int i = 0; i < _green.Length; i++)
            {
                // One after the other, a little too high at first.
                float grown = Mathf.Clamp01(now.Grown * (_green.Length + 5f) / 6f - i / 6f);
                _green[i].gameObject.SetActive(grown > 0.01f);
                _green[i].localScale = _size[i] * (grown * (1f + 0.25f * Mathf.Sin(grown * Mathf.PI)));
            }

            for (int i = 0; i < _lines.Length; i++)
            {
                Root(i, now.Grown);
            }

            if (_petals != null)
            {
                ParticleSystem.EmissionModule emission = _petals.emission;
                emission.rateOverTimeMultiplier = 90f * now.Petals * _fades;
            }
        }

        /// <summary>Along the ground, winding, so far as it has come.</summary>
        void Root(int i, float grown)
        {
            LineRenderer line = _lines[i];
            Vector3 from = _roots[i * 2], way = _roots[i * 2 + 1] - from, aside = Vector3.Cross(Vector3.up, way);
            int count = Mathf.CeilToInt(Points * grown);
            if (count >= 2)
            {
                for (int k = 0; k < count; k++)
                {
                    float t = k / (Points - 1f);
                    float winds = (Mathf.Sin(t * 9f + i * 2.1f) * 0.09f + Mathf.Sin(t * 21f + i) * 0.03f) * Mathf.Sin(t * Mathf.PI);
                    _points[k] = from + way * t + aside * winds;
                }

                line.positionCount = count;
                line.SetPositions(_points);
            }

            float beats = 1f + 0.15f * Mathf.Sin(Time.time * 2f + i);
            KeeperLight.Shine(line, _block, Gold, GoldPale, count >= 2 ? beats * _fades : 0f);
        }
    }
}
