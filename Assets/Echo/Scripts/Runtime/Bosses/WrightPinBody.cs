using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Cablewright's pins in the world: the thing players strike. The deeper it is in, the less of it is to be seen.</summary>
    public sealed class WrightPinBody : MonoBehaviour, IHittable
    {
        [SerializeField] GameObject _model;
        [SerializeField] CapsuleCollider _touchable;

        [Tooltip("From its eye to its tip (m).")]
        [Min(0.1f)] [SerializeField] float _length = 1.18f;

        [Tooltip("How high its eye is above the ground as it sticks, and nailed fast (m).")]
        [SerializeField] Vector2 _eye = new Vector2(0.88f, 0.2f);

        const float ShakeTime = 0.22f;

        HitReel _reel;
        Func<HitInfo, bool> _struck;
        float _shake, _shownDepth;
        Vector3 _shakeWay;

        /// <summary>Its owner may wake before it does.</summary>
        HitReel White => _reel ??= new HitReel(_model);

        /// <summary>Its eye, which the cable runs through.</summary>
        public Vector3 Eye => transform.position;
        public Vector3 Tip => transform.position - transform.up * _length;

        /// <summary>Somebody can strike it just now.</summary>
        public bool CanBeStruck => _touchable.enabled;

        /// <param name="struck">What a blow does. False: nothing.</param>
        public void Own(Func<HitInfo, bool> struck) => _struck = struck;

        void Awake()
        {
            _touchable.enabled = false;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_struck != null && _struck(hit))
            {
                White.Hit(0f);
                Shake(hit.Direction);
            }

            return false;
        }

        /// <summary>It jars: struck, or the line pulls at it.</summary>
        public void Shake(Vector3 way)
        {
            _shake = ShakeTime;
            _shakeWay = way;
        }

        /// <summary>In a hand, on a belt, flying or on its way home.</summary>
        /// <param name="point">Where its tip points.</param>
        public void Carry(Vector3 eye, Vector3 point)
        {
            _touchable.enabled = false;
            _shownDepth = 0f;
            transform.SetPositionAndRotation(eye, Quaternion.FromToRotation(Vector3.down, point));
        }

        /// <summary>In the ground.</summary>
        /// <param name="lean">Its head leans this way, where the line pulls.</param>
        /// <param name="depth">0: just stuck. 1: nailed fast.</param>
        public void Stand(Vector3 ground, Vector3 lean, float depth, bool canBeStruck, float deltaTime)
        {
            _shownDepth = depth < _shownDepth ? depth : Mathf.MoveTowards(_shownDepth, depth, 3f * deltaTime);
            _shake = Mathf.Max(0f, _shake - deltaTime);
            float jar = 9f * Mathf.Sin(_shake * 90f) * (_shake / ShakeTime);
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, (Vector3.up + lean * Mathf.Lerp(0.26f, 0.1f, depth)).normalized);
            turn = Quaternion.AngleAxis(jar, Vector3.Cross(Vector3.up, _shakeWay)) * turn;
            float eye = Mathf.Lerp(_eye.x, _eye.y, _shownDepth);
            transform.SetPositionAndRotation(ground + turn * Vector3.up * eye, turn);
            _touchable.enabled = canBeStruck;
        }

        public void Tick(float deltaTime) => White.Tick(deltaTime);

        public void Show(bool shown)
        {
            if (_model.activeSelf != shown)
            {
                _model.SetActive(shown);
            }

            _touchable.enabled &= shown;
        }
    }
}
