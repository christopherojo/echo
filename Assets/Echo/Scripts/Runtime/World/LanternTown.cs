using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// What the beacons do. The first lights the net yard, the second the sluice and lets down the footbridge, the third the great
    /// lantern: the whole town burns, and the gate sinks out of the way.
    /// </summary>
    public sealed class LanternTown : MonoBehaviour, IStageWork
    {
        const float GateDepth = 4.8f, GateTime = 3.2f, LeafTime = 1.6f, LeafUp = 78f;

        [SerializeField] FireSpot[] _beacons = new FireSpot[0];
        [SerializeField] Dusk _dusk;

        [Tooltip("Lies along its own -z over the gap, and turns round its x: upright it stands as a wall before whoever wants to go over.")]
        [SerializeField] Transform _leaf;
        [SerializeField] Transform _gate;

        [Tooltip("Called when a beacon is lit; one per beacon (optional).")]
        [SerializeField] GuardPost[] _posts = new GuardPost[0];

        Vector3 _gateAt;
        float _sunk, _down;

        public bool IsOpen => _sunk >= 1f;
        public bool IsBridged => _down >= 1f;

        void Awake()
        {
            _gateAt = _gate.localPosition;
            _leaf.localRotation = Quaternion.Euler(LeafUp, 0f, 0f);
            for (int i = 0; i < _beacons.Length; i++)
            {
                int beacon = i;
                _beacons[i].Changed += _ => Lit(beacon);
            }
        }

        /// <summary>One bit for each beacon that burns.</summary>
        public int Done
        {
            get
            {
                int lit = 0;
                for (int i = 0; i < _beacons.Length; i++)
                {
                    lit |= _beacons[i].Burns ? 1 << i : 0;
                }

                return lit;
            }
        }

        public void SetDone(int done)
        {
            for (int i = 0; i < _beacons.Length; i++)
            {
                if ((done & 1 << i) != 0)
                {
                    _dusk.BeLit(i + 1);
                }
            }

            if ((done & 1 << 1) != 0)
            {
                _down = 1f;
                _leaf.localRotation = Quaternion.identity;
            }

            if ((done & 1 << 2) != 0)
            {
                _sunk = 1f;
                _gate.localPosition = _gateAt + Vector3.down * GateDepth;
            }
        }

        void Lit(int beacon)
        {
            _dusk.LightUp(beacon + 1);
            if (beacon < _posts.Length && _posts[beacon] != null)
            {
                _posts[beacon].Call();
            }

            // What it opened shows itself.
            if (beacon == 1)
            {
                MechanismCameraFocus.Play(this, _leaf.position, LeafTime + 0.6f);
            }
            else if (beacon == 2)
            {
                MechanismCameraFocus.Play(this, _gate.position, GateTime, initialShake: 0.5f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_beacons[1].Burns && _down < 1f)
            {
                _down = Mathf.Min(1f, _down + Time.deltaTime / LeafTime);
                _leaf.localRotation = Quaternion.Euler(LeafUp * (1f - _down * _down), 0f, 0f);
                if (_down >= 1f)
                {
                    CameraShake.Add(0.25f);
                }
            }

            if (_beacons[2].Burns && _sunk < 1f)
            {
                _sunk = Mathf.Min(1f, _sunk + Time.deltaTime / GateTime);
                _gate.localPosition = _gateAt + Vector3.down * (GateDepth * Mathf.SmoothStep(0f, 1f, _sunk));
            }
        }
    }
}
