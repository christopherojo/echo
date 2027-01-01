using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The gear the party has cast. It rolls ahead of them on its rail, waits before each press until that has lifted (and so shows
    /// them how), quenches itself in the bath, and ends in the hub of the hoist's drive, where it turns.
    /// </summary>
    public sealed class CastGear : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Heat = new Color(1f, 0.46f, 0.1f);
        static readonly Color Steam = new Color(0.95f, 0.95f, 0.98f), SteamShade = new Color(0.78f, 0.76f, 0.86f);

        const float Radius = 1.45f;

        /// <summary>Out of its mould, and into the hub, within this time (s).</summary>
        const float LeapTime = 1f, SeatTime = 0.8f;

        /// <summary>It stops this far before the middle of a press, and needs a clear run of the second (m).</summary>
        const float StopsBefore = 4f, ClearRun = 7f;

        /// <summary>From the middle of a press to its edge, along the rail (m).</summary>
        const float PressReach = 2.2f;

        /// <summary>The bars sink once it is this near them, so far, at this speed (m, m, m/s).</summary>
        const float BarsReach = 9f, BarsDepth = 3.7f, BarsSpeed = 4f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AshforgeConfig _config;
        [SerializeField] PressWalk _presses;

        [Tooltip("The model, standing in its x-y plane with its middle at its origin.")]
        [SerializeField] Transform _model;

        [Tooltip("The rail from the yard to the hub, on the ground.")]
        [SerializeField] Vector3[] _way = Array.Empty<Vector3>();
        [SerializeField] Vector3 _bath;
        [SerializeField] Vector3 _hub;

        [Tooltip("Bars across its way that sink before it: until then nobody comes through from the other side.")]
        [SerializeField] Transform _bars;
        [SerializeField] Hoist _hoist;

        [Tooltip("Called as it leaves the bath.")]
        [SerializeField] GuardPost _ambush;
        [SerializeField] Material _debrisMaterial;

        readonly HashSet<Enemy> _met = new HashSet<Enemy>();
        float[] _along;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        DustCloud _steam;
        Vector3 _from;
        float _leap;
        float _heat = 1f;
        float _quench;
        float _seat;
        int _bathStop;
        float _sunk;

        public GearRun Run { get; private set; }

        /// <summary>It has left its mould; it is hard; it turns in the drive.</summary>
        public bool IsOut { get; private set; }
        public bool IsQuenched => _quench >= _config.QuenchTime;
        public bool IsSeated => _seat >= SeatTime;
        public Vector3 Position => _model.position;
        public bool BarsOpen => _sunk > 0f;

        /// <summary>Once it is out of its mould nobody has to bring it here again.</summary>
        public int Done => IsOut ? 1 : 0;

        /// <summary>It turns in its hub, and the bars are down.</summary>
        public void SetDone(int done)
        {
            IsOut = true;
            _leap = LeapTime;
            _quench = _config.QuenchTime;
            _seat = SeatTime;
            _heat = 0f;
            _model.gameObject.SetActive(true);
            _model.position = _hub;
            _bars.position += Vector3.down * (BarsDepth - _sunk);
            _sunk = BarsDepth;
            _hoist.StandReady();
        }

        void Start()
        {
            _along = new float[_way.Length];
            for (int i = 1; i < _way.Length; i++)
            {
                _along[i] = _along[i - 1] + Vector3.Distance(_way[i - 1], _way[i]);
            }

            var stops = new List<float>();
            for (int i = 0; i < _presses.Count; i++)
            {
                stops.Add(Nearest(_presses.Bed(i) + Vector3.right * StopsBefore));
            }

            _bathStop = stops.Count;
            stops.Add(Nearest(_bath));
            Run = new GearRun(_along[_way.Length - 1], _config.GearSpeed, stops, _presses.Count, StopsBefore + PressReach + Radius);
            _renderers = _model.GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _steam = new DustCloud(transform, _debrisMaterial, Steam, SteamShade, 500);
            _model.gameObject.SetActive(IsOut);
        }

        /// <summary>How far along the way the point nearest to a place is.</summary>
        float Nearest(Vector3 place)
        {
            int best = 0;
            for (int i = 1; i < _way.Length; i++)
            {
                if ((_way[i] - place).sqrMagnitude < (_way[best] - place).sqrMagnitude)
                {
                    best = i;
                }
            }

            return _along[best];
        }

        Vector3 At(float distance)
        {
            int i = 1;
            while (i < _way.Length - 1 && _along[i] < distance)
            {
                i++;
            }

            return Vector3.Lerp(_way[i - 1], _way[i], Mathf.InverseLerp(_along[i - 1], _along[i], distance));
        }

        /// <summary>Out of its mould, still glowing, and off.</summary>
        public void Release(Vector3 mould)
        {
            if (IsOut)
            {
                return;
            }

            IsOut = true;
            _from = mould;
            _model.gameObject.SetActive(true);
            _model.position = mould;
            ShardBurst.Spawn(_debrisMaterial, mould + Vector3.up, Vector3.up, Heat, Color.white, 40, 8f, 0.2f);
        }

        public bool IsSolved => IsSeated;
        public Vector3 Place => _hub;

        /// <summary>It is in its hub at once, wherever it was on its way: the hoist can go, and the bars sink.</summary>
        public void Solve()
        {
            if (!IsSeated)
            {
                Skip();
            }
        }

        /// <summary>Straight into the hub, for tests and for whoever begins at the hoist.</summary>
        public void Skip()
        {
            Release(_hub);
            _leap = LeapTime;
            _quench = _config.QuenchTime;
            _seat = SeatTime;
            Seat();
        }

        void Update()
        {
            if (GamePause.IsPaused || !IsOut)
            {
                return;
            }

            float dt = Time.deltaTime;
            _heat = Mathf.MoveTowards(_heat, _quench > 0.3f ? 0f : 1f, dt * 0.7f);
            if (IsSeated)
            {
                _model.rotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
            }
            else if (_leap < LeapTime)
            {
                // It climbs out of the mould and drops onto its rail.
                _leap += dt;
                float u = Mathf.Clamp01(_leap / LeapTime);
                _model.position = Vector3.Lerp(_from, _way[0], u) + Vector3.up * (Radius * u + 12f * u * (1f - u) * 0.6f);
                _model.rotation = Facing(_way[1] - _way[0], 0f);
                if (_leap >= LeapTime)
                {
                    CameraShake.Add(0.3f);
                }
            }
            else if (!Run.IsDone)
            {
                Roll(dt);
            }
            else
            {
                _seat += dt;
                float u = Mathf.SmoothStep(0f, 1f, _seat / SeatTime);
                _model.position = Vector3.Lerp(At(Run.Distance) + Vector3.up * Radius, _hub, u);
                _model.rotation = Quaternion.Slerp(_model.rotation, Quaternion.identity, u);
                if (IsSeated)
                {
                    Seat();
                }
            }

            if (_sunk < BarsDepth && (_sunk > 0f || IsSeated || Vector3.Distance(_model.position, _bars.position) < BarsReach && IsQuenched))
            {
                float sink = Mathf.Min(BarsSpeed * dt, BarsDepth - _sunk);
                _sunk += sink;
                _bars.position += Vector3.down * sink;
            }

            Color heat = Heat;
            heat.a = _heat * 0.8f;
            _block.SetColor(FlashColorId, heat);
            foreach (Renderer renderer in _renderers)
            {
                renderer.SetPropertyBlock(_block);
            }
        }

        void Seat()
        {
            _model.position = _hub;
            CameraShake.Add(0.6f);
            _heat = 0f;
            _hoist.Release();
        }

        void Roll(float dt)
        {
            float lead = _config.GearLead;
            Vector3 at = At(Run.Distance);
            bool followed = PartyFight.Anyone(_joinManager.Players, player => (player - at).sqrMagnitude < lead * lead);
            bool inBath = Run.IsAtStop && Run.Passed == _bathStop;
            if (inBath)
            {
                if (_quench <= 0f)
                {
                    CameraShake.Add(0.4f);
                    _steam.Ring(_bath, 3f, 60, 1.4f);
                }

                _quench += dt;
                _steam.Scuff(_bath + Vector3.up * 0.4f, 2f, 2, 1.1f);
            }

            float rolled = Run.Tick(dt, followed, IsClear);
            if (inBath && !Run.IsAtStop)
            {
                _ambush.Call();
            }

            at = At(Run.Distance);
            Vector3 way = At(Run.Distance + 0.4f) - At(Run.Distance - 0.4f);
            float sunk = inBath ? Mathf.Sin(Mathf.Clamp01(_quench / _config.QuenchTime) * Mathf.PI) * 0.9f : 0f;
            _model.SetPositionAndRotation(at + Vector3.up * (Radius - sunk), Facing(way, Run.Distance));
            if (rolled > 0f)
            {
                RunOver(at, way.normalized);
            }
        }

        bool IsClear(int stop) => stop == _bathStop ? IsQuenched : _presses.IsClearFor(stop, ClearRun / _config.GearSpeed);

        /// <summary>Standing upright, its axle across the way.</summary>
        static Quaternion Facing(Vector3 way, float rolled)
        {
            way.y = 0f;
            Vector3 axle = Vector3.Cross(way.normalized, Vector3.up);
            return Quaternion.LookRotation(axle, Vector3.up) * Quaternion.Euler(0f, 0f, -rolled / Radius * Mathf.Rad2Deg);
        }

        void RunOver(Vector3 at, Vector3 way)
        {
            foreach (Collider body in Physics.OverlapSphere(at + Vector3.up, 1.3f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                var enemy = body.GetComponentInParent<Enemy>();
                if (enemy != null && !enemy.IsDead && _met.Add(enemy))
                {
                    enemy.ReceiveHit(new HitInfo(_config.GearDamage, AttackKind.Heavy, -1, way, 0.04f));
                }
            }
        }
    }
}
