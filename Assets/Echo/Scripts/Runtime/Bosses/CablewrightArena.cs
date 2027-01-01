using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round bridgehead at the end of the Last Span. Its keeper stands under the bridge's great cable; it lays the cable over a
    /// bollard to fight, and when it lets go at the end the bridge drops a hand's breadth, and holds.
    /// </summary>
    public sealed class CablewrightArena : BossGround
    {
        [SerializeField] Cablewright _wright;

        [Header("The bridge's cable")]
        [Tooltip("Where it is made fast behind the keeper: west, east.")]
        [SerializeField] Transform[] _ends = new Transform[0];

        [Tooltip("Over these it lies while the keeper fights: west, east.")]
        [SerializeField] Transform[] _bollard = new Transform[0];
        [SerializeField] Material _cableMaterial;
        [Min(0.01f)] [SerializeField] float _thick = 0.1f;

        [Tooltip("Up in the towers, this high over the cable's own ends, the two cables are fixed that take the keeper up (m).")]
        [Min(0f)] [SerializeField] float _mastHigh = 5.2f;

        [Header("The bridge")]
        [SerializeField] Transform _bridge;

        [Tooltip("It sinks so far at the end (m).")]
        [Min(0f)] [SerializeField] float _drop = 0.12f;
        [SerializeField] Material _debrisMaterial;

        readonly List<Vector3> _line = new List<Vector3>();
        WrightCable _cable;
        Vector3 _bridgeAt;
        float _laid, _since = -1f;

        public Cablewright Wright => _wright;

        /// <summary>The bridge has settled onto its stones.</summary>
        public bool BridgeRests => _since > 0.6f;

        protected override string BossTitle => "THE CABLEWRIGHT";
        protected override Transform BossFocus => _wright != null ? _wright.transform : null;
        protected override Vector3 Middle => _wright.Middle;

        /// <summary>The camera goes a little of the way with it, so that both ends of a long line stay in the picture.</summary>
        protected override Vector3 Watched => Vector3.Lerp(Middle, _wright.transform.position, 0.3f);
        protected override bool IsBeaten => _wright.IsBeaten;
        protected override bool WaitForCrownPickup => _wright.HasPendingCrownDrop;

        /// <summary>Whoever goes over the edge still belongs to it, and is brought back there.</summary>
        protected override bool IsInside(Vector3 position)
        {
            Vector2 off = new Vector2(position.x - Middle.x, position.z - Middle.z);
            float radius = _wright.Radius;
            return off.magnitude < radius - 0.1f || off.magnitude < radius + 10f && off.y > 1.6f - radius;
        }

        protected override void Awake()
        {
            base.Awake();
            _cable = new WrightCable(transform, "Great Cable", _cableMaterial, _thick);
            _bridgeAt = _bridge.position;
            _wright.KeepsCrownPart = true;
            _wright.Masts = System.Array.ConvertAll(_ends, end => end.position + Vector3.up * _mastHigh);
        }

        void OnDestroy() => _cable?.Destroy();

        protected override void StartFight() => _wright.Begin();

        protected override void ResetFight()
        {
            _wright.ResetFight();
            _laid = 0f;
        }

        protected override void LieBeaten(bool pieceTaken)
        {
            _wright.BeGone(pieceTaken);
            _laid = 1f;
            _since = 9f;
            _bridge.position = _bridgeAt + Vector3.down * _drop;
        }

        void LateUpdate()
        {
            bool held = _wright.gameObject.activeInHierarchy && _wright.HoldsBridge;
            _laid = Mathf.MoveTowards(_laid, held ? 0f : 1f, Time.deltaTime / 0.28f);
            float fall = _laid * _laid;
            bool there = _wright.gameObject.activeInHierarchy;
            Vector3 west = there ? Vector3.Lerp(_wright.Fist(FistWest), _bollard[0].position, fall) : _bollard[0].position;
            Vector3 east = there ? Vector3.Lerp(_wright.Fist(!FistWest), _bollard[1].position, fall) : _bollard[1].position;
            _line.Clear();
            Hang(_ends[0].position + _bridge.position - _bridgeAt, west, 0.5f);
            Hang(west, east, 0.04f);
            Hang(east, _ends[1].position + _bridge.position - _bridgeAt, 0.5f);
            _cable.Show(_line);
            Settle();
        }

        /// <summary>It looks south, so its right hand is the western one.</summary>
        bool FistWest => _wright.transform.forward.z < 0f;

        void Hang(Vector3 a, Vector3 b, float sag)
        {
            for (int i = _line.Count > 0 ? 1 : 0; i <= 12; i++)
            {
                float t = i / 12f;
                _line.Add(Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t)));
            }
        }

        /// <summary>Everybody holds their breath: the bridge sinks onto its stones, shudders and stays.</summary>
        void Settle()
        {
            if (_wright.IsBeaten && _since < 0f && (_wright.IsGone || !_wright.gameObject.activeInHierarchy))
            {
                _since = 0f;
                BossSounds.Do(lib => lib.BridgeRests, _bridgeAt, 1f);
                Echo.CameraRig.CameraShake.Add(0.6f);
                for (int i = 0; i < 7; i++)
                {
                    ShardBurst.Spawn(_debrisMaterial, _bridgeAt + new Vector3((i - 3) * 0.9f, 0.1f, 0f), Vector3.up, new Color(0.86f, 0.8f, 0.74f), new Color(0.56f, 0.5f, 0.52f), 5, 3f, 0.14f);
                }
            }

            if (_since >= 0f && _since < 2f)
            {
                _since += Time.deltaTime;
                float down = Mathf.Clamp01(_since / 0.16f), shudder = 0.025f * Mathf.Sin(_since * 46f) * Mathf.Clamp01(1f - _since / 0.9f);
                _bridge.position = _bridgeAt + Vector3.down * (_drop * down * down + shudder);
            }
        }
    }
}
