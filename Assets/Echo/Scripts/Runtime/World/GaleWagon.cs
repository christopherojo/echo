using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The wagon that rolls up the gale road by itself as long as somebody keeps it company, in the scene
    /// (<see cref="GaleRoad"/>). The wind pushes and bites everybody who is not in its lee, guards come to stop it on its way,
    /// and at the top it breaks through the snow that blocks the pass. With three or four two have to push it from its lee: over its
    /// tail hang as many lights as it wants hands, in the cloak's colour of whoever is there (<see cref="HandLight"/>).
    /// </summary>
    public sealed class GaleWagon : MonoBehaviour, IStageWork, IRiddle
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

        const float WheelTurn = 24f;

        /// <summary>The lights over its tail: so high over the road, and so far apart (m).</summary>
        const float LightsHigh = 3.3f, LightsApart = 0.75f;

        static readonly Color Snow = new Color(0.97f, 0.98f, 1f);
        static readonly Color SnowShade = new Color(0.74f, 0.72f, 0.98f);
        static readonly Color Gust = new Color(0.5f, 0.46f, 0.92f);

        readonly Dictionary<PlayerController, float> _bitten = new Dictionary<PlayerController, float>();
        readonly HandPlaces _pushing = new HandPlaces(PlayerDeviceRoster.MaxPlayers);
        HandLight[] _lights;
        GaleRoad _gale;
        DustCloud _drift;
        CameraHaze _haze;
        float _due;
        float _storm;
        float _sway;
        float _knocked;
        int _called;

        public GaleRoad Gale => _gale;
        public bool IsThrough { get; private set; }

        /// <summary>With three or four: how many it wants in its lee, and how many are there. One and two are wanted nowhere.</summary>
        public int PushersWanted => _pushing.Wanted;
        public int Pushers => _pushing.Held;

        /// <summary>How often the wind has bitten somebody, for tests and tuning.</summary>
        public int Bites { get; private set; }

        public int Done => IsThrough ? 1 : 0;

        public void SetDone(int done)
        {
            _gale.Finish();
            Stand(0f);
            _called = _guards.Length;
            _block.SetActive(false);
            IsThrough = true;
        }

        public bool IsSolved => IsThrough;

        /// <summary>What bars the way is the snow at the top of the road.</summary>
        public Vector3 Place => _block.transform.position;

        /// <summary>The snow gives way and the wind drops, wherever the wagon is. It rolls the rest of the way by itself.</summary>
        public void Solve()
        {
            if (!IsThrough)
            {
                _called = _guards.Length;
                Break();
            }
        }

        void Awake()
        {
            _gale = new GaleRoad(_config, _road);
            _drift = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 1200);
            _lights = new HandLight[_pushing.Most];
            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i] = new HandLight(transform, 0.42f);
            }

            Stand(0f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (IsThrough)
            {
                RollHome(dt);
                CloseIn(0f, dt);
                ShowHands(null, dt);
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector3 at = _wagon.position;
            bool company = PartyFight.Anyone(players, place => (place - at).sqrMagnitude < _config.Company * _config.Company);
            float before = _gale.Wagon;
            bool blew = _gale.Blows;
            _pushing.Tick(HandPlaces.Standing(players) > 2 ? _config.Pushers : 0, players.Count,
                (one, _) => players[one] != null && !players[one].IsDead && _gale.InLee(players[one].transform.position));
            _gale.Tick(dt, company, slips: players.Count > 1, pushed: _pushing.AreAllHeld);
            float back = Mathf.Min(_knocked, 4f * dt);
            _knocked -= back;
            _gale.Knock(back);
            float rolled = _gale.Wagon - before;
            Stand(rolled);

            if (!blew && _gale.Blows && Near(players))
            {
                CameraShake.Add(0.35f);
            }

            while (_called < _config.CallAt.Length && _called < _guards.Length && _gale.Share >= _config.CallAt[_called])
            {
                _guards[_called++].Call();
            }

            Blow(players, dt);
            KeepClear(players, Mathf.Abs(rolled), dt);
            ShowHands(players, dt);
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

        /// <summary>The way was cleared before it was up there (<see cref="Solve"/>): nobody has to go with it any more.</summary>
        void RollHome(float dt)
        {
            if (_gale.HasArrived)
            {
                return;
            }

            float before = _gale.Wagon;
            _gale.Tick(dt, company: true);
            Stand(_gale.Wagon - before);
            KeepClear(_joinManager.Players, _gale.Wagon - before, dt);
        }

        /// <summary>A snowball breaks on it: it rolls back a little.</summary>
        public void Knock(float by)
        {
            _knocked = Mathf.Min(_knocked + by, 2f);
            _sway += 7f;
        }

        /// <summary>Whether a ball there runs into it.</summary>
        public bool IsTouchedBy(Vector3 point, float radius)
        {
            Vector3 off = _wagon.InverseTransformPoint(point);
            return Mathf.Abs(off.x) < 1.35f + radius * 0.8f && Mathf.Abs(off.z) < _config.HalfLength + radius * 0.6f && off.y < 3.2f;
        }

        public bool IsNear(IReadOnlyList<PlayerController> players) => Near(players);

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

        /// <summary>As many lights over its tail as it wants hands there.</summary>
        void ShowHands(IReadOnlyList<PlayerController> players, float dt)
        {
            Vector3 tail = _wagon.position - _wagon.forward * _config.HalfLength + Vector3.up * LightsHigh;
            for (int i = 0; i < _lights.Length; i++)
            {
                bool shows = players != null && i < _pushing.Wanted;
                int holder = shows ? _pushing.HolderOf(i) : HandPlaces.Nobody;
                _lights[i].Tick(dt, shows, HandLight.InRow(tail, i, Mathf.Max(1, _pushing.Wanted), LightsApart), holder == HandPlaces.Nobody ? (Color?)null : players[holder].Color);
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
                bool shown = seen.z > 0f && seen.x > -0.1f && seen.x < 1.1f && seen.y > -0.1f && seen.y < 1.1f;
                if (shown && Random.value < 0.1f)
                {
                    Curl();
                }

                if (!shown || _gale.InLee(at) && at.y < _wagon.position.y + 2.4f)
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

        /// <summary>Snow curls round the wagon's tail along both sides of its lee, so that one sees where the quiet ends.</summary>
        void Curl()
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 at = _gale.At(_gale.Wagon - Random.Range(0f, _config.HalfLength + _config.LeeLength), out Vector3 way);
            Vector3 edge = at + Vector3.Cross(Vector3.up, way) * (side * (_config.LeeHalfWidth + 0.15f)) + Vector3.up * 0.15f;
            _drift.Throw(edge, edge - way * Random.Range(1.4f, 2.6f) + Vector3.up * Random.Range(0.1f, 0.5f), Random.Range(0.25f, 0.45f), 0.6f);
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
            SoundPlayer.PlayCue(lib => lib.Breach, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _block.transform.position);
            Vector3 at = _block.transform.position;
            _block.SetActive(false);
            CameraShake.Add(0.8f);
            for (int i = -2; i <= 2; i++)
            {
                ShardBurst.Spawn(_debrisMaterial, at + _wagon.right * (i * 1.5f) + Vector3.up * 0.8f, Vector3.up + _wagon.forward * 0.6f, Snow, SnowShade, 14, 8f, 0.4f);
            }

            _drift.Ring(at, 5f, 60, 0.9f);
        }
    }
}
