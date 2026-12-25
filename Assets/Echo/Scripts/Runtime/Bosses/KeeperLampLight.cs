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

        MeshRenderer _halo;
        LineRenderer _thread, _threadCore;
        MaterialPropertyBlock _block;
        Material _round, _line;
        Func<HitInfo, bool> _struck;
        Vector3 _rests;
        Vector3 _swing;
        Vector3 _swingSpeed;
        float _flash;
        Vector3 _from;
        float _flies;

        public bool IsFoe => false;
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

        /// <summary>It can be struck now, and is told by what.</summary>
        public void BurnFor(Func<HitInfo, bool> struck)
        {
            _struck = struck;
            _rests = transform.position;
            _line = KeeperLight.Made(_light, 0, 0.5f, 0.55f, 0.3f, 0.02f);
            _thread = KeeperLight.Line(transform, "Thread", _line, 0.34f);
            _threadCore = KeeperLight.Line(transform, "Thread Core", _line, 0.07f);
            var reach = gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, -0.35f, 0f);
            reach.size = new Vector3(1f, 1.7f, 1f);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_struck != null)
            {
                bool hurt = _struck(hit);
                _swingSpeed += hit.Direction * (hurt ? 7f : 3f);
                _flash = hurt ? 1f : 0.4f;
            }

            return false;
        }

        /// <param name="to">Whose light it burns: the thread ends at their heart.</param>
        /// <param name="left">What is left of it (0 to 1).</param>
        public void Bind(Vector3 to, float left)
        {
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
            KeeperLight.Shine(_thread, _block, KeeperLight.Violet, KeeperLight.Violet, 0.75f * pulse + _flash);
            KeeperLight.Shine(_threadCore, _block, KeeperLight.Pale, KeeperLight.Pale, 1.1f * pulse);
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
            KeeperLight.FaceCamera(_halo.transform, Middle, 1.5f * Size);
            KeeperLight.Shine(_halo, _block, light, heart, (0.85f * flickers + _flash) * Bright);
            _block.Clear();
            _block.SetColor(BaseColorId, Color.Lerp(light * 0.25f, light, Bright));
            _shape.SetPropertyBlock(_block, _glowing);
        }
    }
}
