using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What one sees in front of the throne and in front of the tree before one chooses (<see cref="VisionBeats"/>). The throne: a small image of
    /// the land under the violet; a golden ring grows out over it, pushes the violet off and holds it there; and the friend they have lost
    /// stands beside it, turns round to them and holds out his kite. The tree: the crown sinks into dark earth, its light goes out, and that is all.
    /// </summary>
    public sealed class ChoiceVision : MonoBehaviour
    {
        const int Around = 49;

        /// <summary>The violet lies so far outside the ring, and the ring itself so far outside the land when it holds (m).</summary>
        const float Off = 0.2f, Outside = 0.1f;

        /// <summary>The land turns so fast, and he does (degrees a second).</summary>
        const float Turns = 7f, Looks = 200f;

        static readonly Color Gold = new Color(1f, 0.72f, 0.22f), GoldPale = new Color(1f, 0.95f, 0.74f);

        [SerializeField] Side _side;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("The throne")]
        [Tooltip("The small land, and how far it reaches (m).")]
        [SerializeField] Transform _land;
        [SerializeField] float _landRadius = 1.35f;

        [Tooltip("What lies over it until the ring comes.")]
        [SerializeField] Transform[] _violet = Array.Empty<Transform>();
        [SerializeField] NightFigure _friend;

        [Tooltip("He stands there, and he holds out his kite.")]
        [SerializeField] AnimationClip _stands;
        [SerializeField] AnimationClip _offers;

        [Header("The tree")]
        [Tooltip("The image of the crown, how high it hangs over the earth at first, and how deep it goes (m).")]
        [SerializeField] Transform _crown;
        [SerializeField] Vector2 _way = new Vector2(1.35f, -1.5f);
        [SerializeField] Transform _earth;

        [Tooltip("What lights it.")]
        [SerializeField] Light _lamp;

        readonly Vector3[] _points = new Vector3[Around];
        readonly List<Material> _made = new List<Material>();
        LineRenderer _ring;
        MeshRenderer _shine, _dark;
        Vector3 _landSize, _earthSize, _crownSize;
        Vector3[] _violetAt, _violetSize;
        MaterialPropertyBlock _block;
        Quaternion _away;
        float _lit;
        float _time = -1f;
        float _length = 2.5f;
        bool _over;
        float _fades = 1f;

        /// <summary>It has begun.</summary>
        public bool IsShown => _time >= 0f;
        public VisionBeats Now => VisionBeats.Of(_side, _time, _length);

        /// <summary>The friend before the throne, null before the tree, for tests.</summary>
        public NightFigure Friend => _friend;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _shine = KeeperLight.Halo(transform, "Shine", Made(1, 0.05f, 0.3f, 0.6f));
            if (_land != null)
            {
                _landSize = _land.localScale;
                _violetAt = Array.ConvertAll(_violet, one => one.position - _land.position);
                _violetSize = Array.ConvertAll(_violet, one => one.localScale);
                _away = _friend.transform.rotation;
                _ring = KeeperLight.Line(transform, "Golden Ring", Made(0, 0.6f, 0.1f, 0.7f), 0.17f);
                _ring.positionCount = Around;
                _ring.enabled = false;
                _land.gameObject.SetActive(false);
                foreach (Transform one in _violet)
                {
                    one.gameObject.SetActive(false);
                }
            }

            if (_crown != null)
            {
                _crownSize = _crown.localScale;
                _earthSize = _earth.localScale;
                _lit = _lamp.intensity;
                _lamp.intensity = 0f;

                // It covers and doesn't shine: where the light was it is darker than anywhere else.
                _dark = KeeperLight.Halo(transform, "Dark", Made(1, 0f, 0.15f, 1f));
                _dark.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _dark.enabled = false;
                _crown.gameObject.SetActive(false);
                _earth.gameObject.SetActive(false);
            }

            _shine.enabled = false;
        }

        Material Made(int shape, float heart, float dust, float cover)
        {
            Material made = KeeperLight.Made(_light, shape, heart, dust, cover, 0f);
            _made.Add(made);
            return made;
        }

        void OnDestroy() => _made.ForEach(Destroy);

        /// <param name="length">How long the camera looks at it (s).</param>
        public void Begin(float length)
        {
            _length = Mathf.Max(0.5f, length);
            _time = 0f;
            SoundPlayer.PlayCue(lib => _side == Side.HoldOn ? lib.Refuge : lib.StoneGrind, volume: 0.8f, pitchJitter: 0f, cooldown: 0.3f, worldPos: transform.position);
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
            if (_land != null)
            {
                Land(now, dt);
                Friends(now, dt);
            }

            if (_crown != null)
            {
                Crown(now);
            }
        }

        /// <summary>The ring grows from its middle; what is violet is pushed before it and can't get back.</summary>
        void Land(VisionBeats now, float dt)
        {
            float there = now.There * _fades, reach = now.Ring * (_landRadius + Outside);
            Present(_land, _landSize, there);
            _land.Rotate(0f, Turns * dt, 0f, Space.World);
            for (int i = 0; i < _violet.Length; i++)
            {
                Vector3 at = _violetAt[i], out_ = new Vector3(at.x, 0f, at.z).normalized;
                float from = new Vector2(at.x, at.z).magnitude, far = Mathf.Max(from, now.Ring > 0f ? reach + Off : 0f);

                // It leans against the ring and trembles.
                float held = Mathf.Clamp01(far - from), leans = held * 0.035f * Mathf.Sin(_time * 5f + i * 2.3f);
                _violet[i].position = _land.position + out_ * (far + leans) + Vector3.up * Mathf.Lerp(at.y, 0.02f, held);
                Present(_violet[i], _violetSize[i], there);
            }

            float high = _land.position.y + Mathf.Lerp(0.42f, 0.14f, now.Ring);
            for (int i = 0; i < Around; i++)
            {
                float turn = i * 2f * Mathf.PI / (Around - 1);
                _points[i] = new Vector3(_land.position.x + Mathf.Sin(turn) * reach, high, _land.position.z + Mathf.Cos(turn) * reach);
            }

            _ring.SetPositions(_points);
            float beats = 1f + 0.12f * Mathf.Sin(Time.time * 2f);
            KeeperLight.Shine(_ring, _block, Gold, GoldPale, now.Ring > 0.03f ? 1.5f * beats * _fades : 0f);
            KeeperLight.FaceCamera(_shine.transform, _land.position, 1.5f + 3.6f * now.Ring, -1.2f);
            KeeperLight.Shine(_shine, _block, Gold, GoldPale, 0.55f * now.Ring * beats * _fades);
        }

        /// <summary>He looks at the land, turns round to whoever is nearest, and holds out his kite.</summary>
        void Friends(VisionBeats now, float dt)
        {
            _friend.Show(now.Friend * _fades);
            if (_friend.Fade <= 0f)
            {
                return;
            }

            if (now.Turned > 0f && Nearest(_friend.transform.position, out Vector3 way))
            {
                Quaternion wants = Quaternion.Slerp(_away, Quaternion.LookRotation(way), now.Turned);
                _friend.transform.rotation = Quaternion.RotateTowards(_friend.transform.rotation, wants, Looks * dt);
            }

            if (now.Offers <= 0f)
            {
                _friend.Loop(_stands, dt);
            }
            else
            {
                // Once it is held out he waits, and breathes.
                _friend.At(_offers, now.Offers < 1f ? 0.9f * now.Offers : 0.93f + 0.03f * Mathf.Sin(_time * 1.7f), dt);
            }
        }

        bool Nearest(Vector3 from, out Vector3 way)
        {
            way = Vector3.zero;
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 off = player.transform.position - from;
                off.y = 0f;
                if (off.sqrMagnitude > 0.01f && (way == Vector3.zero || off.sqrMagnitude < way.sqrMagnitude))
                {
                    way = off;
                }
            }

            return way != Vector3.zero;
        }

        void Crown(VisionBeats now)
        {
            float light = now.Light * _fades, high = Mathf.Lerp(_way.x, _way.y, now.Sunk);
            Present(_earth, _earthSize, now.There * _fades);
            Present(_crown, _crownSize, now.Sunk < 1f ? now.There * _fades : 0f);
            Vector3 at = _earth.position + Vector3.up * high;
            _crown.position = at;
            _lamp.transform.position = _earth.position + Vector3.up * Mathf.Max(0.5f, high);
            _lamp.intensity = _lit * light;
            KeeperLight.FaceCamera(_shine.transform, _earth.position + Vector3.up * Mathf.Max(0.2f, high), 3.4f, -0.9f);
            KeeperLight.Shine(_shine, _block, Gold, GoldPale, 0.6f * light);

            float dark = now.There * (1f - now.Light) * _fades;
            _dark.transform.position = _earth.position + Vector3.up * 0.04f;
            _dark.transform.localScale = Vector3.one * (3f + 4.5f * dark);
            KeeperLight.Shine(_dark, _block, Color.black, Color.black, dark);
        }

        static void Present(Transform thing, Vector3 size, float there)
        {
            bool on = there > 0.01f;
            if (thing.gameObject.activeSelf != on)
            {
                thing.gameObject.SetActive(on);
            }

            thing.localScale = size * Mathf.SmoothStep(0f, 1f, there);
        }
    }
}
