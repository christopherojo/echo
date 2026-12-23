using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The wagon that rolls up the gale road by itself as long as somebody keeps it company, in the scene
    /// (<see cref="GaleRoad"/>). The wind pushes and bites everybody who is not in its lee, guards come to stop it on its way,
    /// and at the top it breaks through the snow that blocks the pass.
    /// </summary>
    public sealed class GaleWagon : MonoBehaviour
    {
        [SerializeField] GaleConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The middle of the road, from its foot to its top.")]
        [SerializeField] Vector3[] _road = new Vector3[0];

        [Tooltip("The model, and the solid box round it.")]
        [SerializeField] Transform _wagon;

        [Tooltip("One post for each of the places where guards come.")]
        [SerializeField] GuardPost[] _guards = new GuardPost[0];

        [Tooltip("The snow across the road at its top.")]
        [SerializeField] GameObject _block;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("The wind itself, as streaks. They are thrown from here.")]
        [SerializeField] ParticleSystem _streaks;
        [SerializeField] Caption _message;
        [SerializeField] string _hint = "The wagon climbs while someone stays with it. When the gale blows, keep behind it.";
        [SerializeField] string _done = "The wagon breaks through the snow. The way to the court is open.";

        const float WheelTurn = 24f;

        static readonly Color Snow = new Color(0.97f, 0.98f, 1f);
        static readonly Color SnowShade = new Color(0.74f, 0.72f, 0.98f);
        static readonly Color Gust = new Color(0.5f, 0.46f, 0.92f);

        readonly Dictionary<PlayerController, float> _bitten = new Dictionary<PlayerController, float>();
        GaleRoad _gale;
        DustCloud _drift;
        CameraHaze _haze;
        float _due;
        float _storm;
        float _sway;
        float _words;
        int _called;
        bool _hinted;

        public GaleRoad Gale => _gale;
        public bool IsThrough { get; private set; }

        /// <summary>How often the wind has bitten somebody, for tests and tuning.</summary>
        public int Bites { get; private set; }

        void Awake()
        {
            _gale = new GaleRoad(_config, _road);
            _drift = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 1200);
            Stand(0f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_words > 0f && (_words -= dt) <= 0f)
            {
                _message.Show("");
            }

            if (IsThrough)
            {
                CloseIn(0f, dt);
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector3 at = _wagon.position;
            bool company = PartyFight.Anyone(players, place => (place - at).sqrMagnitude < _config.Company * _config.Company);
            float before = _gale.Wagon;
            bool blew = _gale.Blows;
            _gale.Tick(dt, company);
            float rolled = _gale.Wagon - before;
            Stand(rolled);
            if (company && !_hinted)
            {
                _hinted = true;
                Say(_hint, 7f);
            }

            if (!blew && _gale.Blows && Near(players))
            {
                CameraShake.Add(0.35f);
            }

            while (_called < _config.CallAt.Length && _called < _guards.Length && _gale.Share >= _config.CallAt[_called])
            {
                _guards[_called++].Call();
            }

            Blow(players, dt);
            KeepClear(players, rolled, dt);
            bool near = Near(players);
            if (near)
            {
                Streak(dt);
            }

            CloseIn(near ? _gale.Wind : 0f, dt);

            if (_gale.HasArrived)
            {
                Break();
            }
        }

        void Say(string words, float time)
        {
            _message.Show(words);
            _words = time;
        }

        bool Near(IReadOnlyList<PlayerController> players) =>
            PartyFight.Anyone(players, place => _gale.Nearest(place, out float aside, out _) > 0.5f && aside < 9f);

        void Stand(float rolled)
        {
            Vector3 at = _gale.At(_gale.Wagon, out Vector3 way);
            Vector3 front = _gale.At(_gale.Wagon + 1.2f, out _), back = _gale.At(_gale.Wagon - 1.2f, out _);
            _sway = Mathf.Repeat(_sway + rolled * WheelTurn, 360f);
            Quaternion turn = Quaternion.LookRotation(front - back, Vector3.up) * Quaternion.Euler(0f, 0f, 1.3f * Mathf.Sin(_sway * Mathf.Deg2Rad * 5f));
            _wagon.SetPositionAndRotation(at, Quaternion.Slerp(_wagon.rotation, turn, rolled == 0f ? 1f : 0.2f));
            if (rolled > 0f && Random.value < 0.5f)
            {
                // Snow falls up from its wheels.
                Vector3 wheel = at - way * 1.6f + Vector3.Cross(Vector3.up, way) * (Random.value < 0.5f ? -1.2f : 1.2f);
                _drift.Throw(wheel, wheel + way * Random.Range(0.2f, 1f) + Vector3.up * Random.Range(0.5f, 1.4f), 0.28f, 0.8f);
            }
        }

        void Blow(IReadOnlyList<PlayerController> players, float dt)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                _bitten.TryGetValue(player, out float since);
                if (!_gale.Catches(player.transform.position, out Vector3 push))
                {
                    _bitten[player] = Mathf.Max(0f, since - dt);
                    continue;
                }

                player.Shove(push * (_config.Push * _gale.Wind * dt));
                since += dt;
                if (since >= _config.BiteEvery)
                {
                    since -= _config.BiteEvery;
                    Bites++;
                    player.ReceiveHit(new IncomingHit(_config.BiteDamage, push, 3f));
                }

                _bitten[player] = since;
            }
        }

        /// <summary>Nobody is rolled over: whoever stands in front of it or in it is put beside it.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players, float rolled, float dt)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = _wagon.InverseTransformPoint(player.transform.position);
                float wide = 1.3f + player.BodyRadius, along = _config.HalfLength + 0.2f + player.BodyRadius;
                if (off.y > -1f && off.y < 2.2f && Mathf.Abs(off.x) < wide && off.z > -along + 0.3f && off.z < along)
                {
                    float side = off.x >= 0f ? 1f : -1f;
                    player.Shove(_wagon.right * (side * Mathf.Min(wide - Mathf.Abs(off.x), 6f * dt + rolled)));
                }
            }
        }

        /// <summary>The wind as it is seen: snow that runs down the road, thicker the harder it blows, and parts at the wagon.</summary>
        void Streak(float dt)
        {
            Camera view = Camera.main;
            if (view == null || _gale.Wind <= 0f)
            {
                return;
            }

            float middle = _gale.Wagon;
            _due += dt * 520f * _gale.Wind;
            for (; _due >= 1f; _due -= 1f)
            {
                float along = Mathf.Clamp(middle + Random.Range(-14f, 20f), 0f, _gale.Length);
                Vector3 at = _gale.At(along, out Vector3 way) + Vector3.Cross(Vector3.up, way) * Random.Range(-5.5f, 5.5f) + Vector3.up * Random.Range(0.1f, 2.4f);
                Vector3 seen = view.WorldToViewportPoint(at);
                if (seen.z < 0f || seen.x < -0.1f || seen.x > 1.1f || seen.y < -0.1f || seen.y > 1.1f || _gale.InLee(at) && at.y < _wagon.position.y + 2.4f)
                {
                    continue;
                }

                if (Random.value < 0.12f)
                {
                    // Snow it has torn off the ground rolls along with it.
                    Vector3 low = at + Vector3.down * (at.y - _gale.At(along, out _).y - 0.15f);
                    _drift.Throw(low, low - way * Random.Range(4f, 7f) + Vector3.up * Random.Range(0.1f, 0.6f), Random.Range(0.35f, 0.7f), 0.7f);
                    continue;
                }

                _streaks.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = -way * Random.Range(17f, 25f) + Vector3.up * Random.Range(-0.8f, 0.4f),
                    startSize = Random.Range(0.06f, 0.13f),
                    startLifetime = Random.Range(0.25f, 0.5f),
                    startColor = Random.value < 0.55f ? Color.white : Gust,
                }, 1);
            }
        }

        /// <summary>The road ahead goes white while it blows.</summary>
        void CloseIn(float wind, float dt)
        {
            if (_haze == null && Camera.main != null)
            {
                _haze = Camera.main.GetComponent<CameraHaze>();
            }

            _storm = Mathf.MoveTowards(_storm, wind, dt * 1.6f);
            if (_haze != null)
            {
                _haze.Storm = (_wagon.position.y, _config.Sight, _storm);
            }
        }

        void Break()
        {
            IsThrough = true;
            Vector3 at = _block.transform.position;
            _block.SetActive(false);
            CameraShake.Add(0.8f);
            for (int i = -2; i <= 2; i++)
            {
                ShardBurst.Spawn(_debrisMaterial, at + _wagon.right * (i * 1.5f) + Vector3.up * 0.8f, Vector3.up + _wagon.forward * 0.6f, Snow, SnowShade, 14, 8f, 0.4f);
            }

            _drift.Ring(at, 5f, 60, 0.9f);
            Say(_done, 5f);
        }
    }
}
