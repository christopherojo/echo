using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A load on the ferry's deck in the world: solid, struck by players, and tied down until the first blow.</summary>
    public sealed class FerryLoadBody : MonoBehaviour, IHittable
    {
        [SerializeField] GameObject _model;

        [Tooltip("The ropes that hold it, gone once it is loose.")]
        [SerializeField] GameObject _lashing;
        [SerializeField] Collider _solid;

        const float ShakeTime = 0.24f;

        HitReel _reel;
        Func<HitInfo, bool> _struck;
        float _shake, _tilt;
        Vector3 _shakeWay = Vector3.forward;

        HitReel White => _reel ??= new HitReel(_model);
        public bool IsFoe => false;
        public bool IsLashed => _lashing.activeSelf;
        public bool IsThere => _model.activeSelf;

        /// <param name="struck">What a blow does. False: nothing.</param>
        public void Own(Func<HitInfo, bool> struck) => _struck = struck;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_struck != null && _struck(hit))
            {
                White.Hit(0f);
                _shake = ShakeTime;
                _shakeWay = hit.Direction;
            }

            return false;
        }

        /// <param name="speed">It leans back a little from where it slides to (m/s).</param>
        public void Place(Vector3 at, Vector3 speed, bool lashed, bool there, float deltaTime)
        {
            if (_model.activeSelf != there)
            {
                _model.SetActive(there);
                _solid.enabled = there;
            }

            if (_lashing.activeSelf != (lashed && there))
            {
                _lashing.SetActive(lashed && there);
            }

            transform.position = at;
            _shake = Mathf.Max(0f, _shake - deltaTime);
            _tilt = Mathf.Lerp(_tilt, Mathf.Clamp(speed.magnitude * 1.1f, 0f, 7f), 1f - Mathf.Exp(-9f * deltaTime));
            Quaternion turn = Quaternion.AngleAxis(6f * Mathf.Sin(_shake * 80f) * (_shake / ShakeTime), Vector3.Cross(Vector3.up, _shakeWay));
            if (speed.sqrMagnitude > 0.01f)
            {
                turn = Quaternion.AngleAxis(-_tilt, Vector3.Cross(Vector3.up, speed.normalized)) * turn;
            }

            _model.transform.localRotation = Quaternion.Slerp(_model.transform.localRotation, turn, 1f - Mathf.Exp(-18f * deltaTime));
            White.Tick(deltaTime);
        }
    }
}
