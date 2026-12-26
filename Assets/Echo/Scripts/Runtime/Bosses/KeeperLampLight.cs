using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// One small lamp of his, with its halo. Round the hall they burn warm and turn violet; the one he lights for a player hangs in the air with a
    /// thread of light to them, and can be struck.
    /// </summary>
    public sealed class KeeperLampLight : MonoBehaviour, IHittable
    {
        [SerializeField] MeshRenderer _shape;
        [SerializeField] Material _light;

        [Tooltip("Which of the shape's materials glows.")]
        [SerializeField, Min(0)] int _glowing;

        [Tooltip("The lamp's middle, below its hook (m).")]
        [SerializeField] float _below = 0.16f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        const int Drops = 5;

        readonly MeshRenderer[] _drops = new MeshRenderer[Drops];
        MeshRenderer _halo;
        LineRenderer _thread, _threadCore;
        MaterialPropertyBlock _block;
        Material _round, _line;
        Func<HitInfo, bool> _struck;
        KeeperFlames _ring;
        int _left, _of;
        float _choked;
        Vector3 _rests;
        Vector3 _swing;
        Vector3 _swingSpeed;
        float _flash;
        Vector3 _from;
        float _flies;
        float _drunk;

        /// <summary>Only the one that drinks of somebody: echoes go for it as well then.</summary>
        public bool IsFoe => _struck != null;
        public Vector3 Middle => transform.position + Vector3.down * _below;

        /// <summary>0 out, 1 as bright as it gets.</summary>
        public float Bright { get; set; } = 1f;

        /// <summary>0 warm, 1 violet.</summary>
        public float Violet { get; set; }
        public float Size { get; set; } = 1f;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _round = KeeperLight.Made(_light, 1, 0.3f, 0f, 0.2f);
            _halo = KeeperLight.Halo(transform, "Halo", _round);
            _rests = transform.position;
        }

        void OnDestroy()
        {
            Destroy(_round);
            Destroy(_line);
        }

        /// <summary>It comes from there to where it hangs.</summary>
        public void FlyFrom(Vector3 place)
        {
            _from = place;
            _flies = 1f;
        }

        /// <summary>It can be struck now, and is told by what. So many flames burn round it.</summary>
        public void BurnFor(Func<HitInfo, bool> struck, int flames)
        {
            _struck = struck;
            _ring = new KeeperFlames(transform, _round, flames);
            _left = _of = flames;
            _rests = transform.position;
            _line = KeeperLight.Made(_light, 0, 0.5f, 0.55f, 0.3f, 0.02f);
            _thread = KeeperLight.Line(transform, "Thread", _line, 0.34f);
            _threadCore = KeeperLight.Line(transform, "Thread Core", _line, 0.07f);
            for (int i = 0; i < Drops; i++)
            {
                _drops[i] = KeeperLight.Halo(transform, "Drop", _round);
            }

            var reach = gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, -0.45f, 0f);
            reach.size = new Vector3(1.5f, 2f, 1.5f);
        }

        /// <summary>Some light has come home to it.</summary>
        public void Flash() => _flash = 1.4f;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_struck != null)
            {
                _struck(hit);
                _swingSpeed += hit.Direction * 7f;
                _flash = 1f;
            }

            return false;
        }

        /// <param name="to">Whose light it burns: the thread ends at their heart.</param>
        /// <param name="left">What is left of it (0 to 1).</param>
        /// <param name="flames">Flames round it that still burn.</param>
        /// <param name="chokes">It has been struck and drinks nothing for now.</param>
        public void Bind(Vector3 to, float left, int flames, bool chokes)
        {
            _left = flames;
            _choked = chokes ? 1f : Mathf.MoveTowards(_choked, 0f, Time.deltaTime * 4f);
            float runs = 1f - 0.9f * _choked;
            const int points = 24;
            Vector3 from = Middle, way = to - from;
            Vector3 side = Vector3.Cross(Vector3.up, way).normalized;
            for (int pass = 0; pass < 2; pass++)
            {
                LineRenderer line = pass == 0 ? _thread : _threadCore;
                line.positionCount = points;
                for (int i = 0; i < points; i++)
                {
                    float t = i / (points - 1f), slack = Mathf.Sin(t * Mathf.PI);
                    line.SetPosition(i, from + way * t + Vector3.down * (0.35f * slack) + side * (0.1f * slack * Mathf.Sin(t * 14f - Time.time * 5f)));
                }
            }

            // Light runs along it out of them into the lamp, quicker toward the end.
            float hurry = Mathf.Lerp(3f, 1f, left), pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.PI * 2f * Mathf.Min(2.8f, hurry));
            KeeperLight.Shine(_thread, _block, KeeperLight.Violet, KeeperLight.Violet, 0.75f * pulse * runs);
            KeeperLight.Shine(_threadCore, _block, KeeperLight.Pale, KeeperLight.Pale, 1.1f * pulse * runs);

            // Their life goes along it drop by drop: warm where it leaves them, violet where he has it. Quicker toward the end.
            _drunk = Mathf.Repeat(_drunk + (chokes ? 0f : Time.deltaTime * Mathf.Lerp(1.1f, 0.5f, left)), 1f);
            for (int i = 0; i < Drops; i++)
            {
                float t = 1f - Mathf.Repeat(_drunk + i / (float)Drops, 1f), slack = Mathf.Sin(t * Mathf.PI), ends = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 9f);
                Vector3 at = from + way * t + Vector3.down * (0.35f * slack) + side * (0.1f * slack * Mathf.Sin(t * 14f - Time.time * 5f));
                KeeperLight.FaceCamera(_drops[i].transform, at, 0.75f);
                KeeperLight.Shine(_drops[i], _block, Color.Lerp(KeeperLight.Violet, KeeperLight.Warm, t), KeeperLight.WarmPale, 1.7f * ends * runs);
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 3f);
            if (_struck != null && dt > 0f)
            {
                _swingSpeed += (-_swing * 90f - _swingSpeed * 5f) * dt;
                _swing += _swingSpeed * dt;
                _flies = Mathf.MoveTowards(_flies, 0f, dt / 0.55f);
                float gone = 1f - _flies * _flies;
                transform.position = Vector3.Lerp(_from, _rests, gone) + Vector3.up * (1.2f * Mathf.Sin(gone * Mathf.PI)) + Vector3.ClampMagnitude(_swing, 0.7f);
            }

            Color light = Color.Lerp(KeeperLight.Warm, KeeperLight.Violet, Violet), heart = Color.Lerp(KeeperLight.WarmPale, KeeperLight.Pale, Violet);
            float flickers = 0.93f + 0.07f * Mathf.Sin(Time.time * 7f + transform.position.x * 3f);
            // Struck, it gutters like a flame in the wind, and burns weaker for every flame that is out.
            float gutters = 1f - _choked * (0.45f + 0.4f * Mathf.Sin(Time.time * 47f) * Mathf.Sin(Time.time * 31f)), bright = Bright * gutters;
            _ring?.Show(Middle, _left, _of, 0.62f, 0.42f, true, dt);
            KeeperLight.FaceCamera(_halo.transform, Middle, 1.5f * Size);
            KeeperLight.Shine(_halo, _block, light, heart, (0.85f * flickers + _flash) * bright);
            _block.Clear();
            _block.SetColor(BaseColorId, Color.Lerp(light * 0.25f, light, bright));
            _shape.SetPropertyBlock(_block, _glowing);
        }
    }
}
