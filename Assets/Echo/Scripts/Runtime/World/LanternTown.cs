using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// What the beacons do. The first lights the net yard, the second the sluice and lets down the footbridge, the third the great
    /// lantern: the whole town burns, and the gate sinks out of the way.
    /// </summary>
    public sealed class LanternTown : MonoBehaviour
    {
        const float GateDepth = 4.8f, GateTime = 3.2f, LeafTime = 1.6f, LeafUp = 78f;

        [SerializeField] FireSpot[] _beacons = new FireSpot[0];
        [SerializeField] Dusk _dusk;
        [SerializeField] StageNotes _notes;

        [Tooltip("Turns round its x from upright to level.")]
        [SerializeField] Transform _leaf;
        [SerializeField] Transform _gate;

        [Tooltip("Called when a beacon is lit; one per beacon (optional).")]
        [SerializeField] GuardPost[] _posts = new GuardPost[0];

        [SerializeField] string[] _words = new string[0];

        Vector3 _gateAt;
        float _sunk, _down;

        public bool IsOpen => _sunk >= 1f;
        public bool IsBridged => _down >= 1f;

        void Awake()
        {
            _gateAt = _gate.localPosition;
            _leaf.localRotation = Quaternion.Euler(-LeafUp, 0f, 0f);
            for (int i = 0; i < _beacons.Length; i++)
            {
                int beacon = i;
                _beacons[i].Changed += _ => Lit(beacon);
            }
        }

        void Lit(int beacon)
        {
            _dusk.LightUp(beacon + 1);
            _notes.Say(_words[beacon], 5f);
            if (beacon < _posts.Length && _posts[beacon] != null)
            {
                _posts[beacon].Call();
            }

            if (beacon == _beacons.Length - 1)
            {
                CameraShake.Add(0.5f);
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
                _leaf.localRotation = Quaternion.Euler(-LeafUp * (1f - _down * _down), 0f, 0f);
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
