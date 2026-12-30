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
    /// The pump mill's valves, out on the low ground: a <see cref="ValveWork"/> in the scene. The water that goes brings out
    /// what lived in it, one post on call after another. Round each wheel a ring of teeth comes up as it opens, and a light
    /// stands over the wheel that somebody ought to hold now. With more hands than wheels holding tires (<see cref="ValveHands"/>):
    /// over each wheel hangs a light in the cloak's colour of whoever holds it, which flutters when their hands are about to slip,
    /// and then the lights of those who could take over come up above it (<see cref="HandLight"/>).
    /// </summary>
    public sealed class ValveSeal : Seal, IStageWork, IRiddle
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;

        [Tooltip("The two wheels, lying flat. They turn about Y.")]
        [SerializeField] Transform[] _valves = new Transform[ValveWork.Valves];

        [Tooltip("The mill's sails, turning about Z the faster the further the valves are open.")]
        [SerializeField] Transform _sails;

        [Tooltip("Posts on call, spread over the work. The first comes as soon as it begins.")]
        [SerializeField] GuardPost[] _roused = new GuardPost[0];

        [Header("What it shows")]
        [SerializeField] Material _tooth;
        [SerializeField] Material _toothLit;
        [SerializeField] Material _sparks;

        [Header("Turning")]
        [Tooltip("Degrees a wheel turns until it is open.")]
        [SerializeField] float _turn = 900f;

        [Tooltip("The sails' speed, idle and at the end (degrees per second).")]
        [SerializeField] Vector2 _sailSpeed = new Vector2(6f, 110f);

        const int Teeth = 12;
        const float HandsHigh = 2.35f, ReliefHigh = 2.95f, ReliefApart = 0.5f;
        static readonly Color Water = new Color(0.9f, 0.92f, 1f), WaterShade = new Color(0.62f, 0.58f, 0.96f);

        ToothRing[] _rings;
        CallLight[] _lights;
        ValveHands _hands;
        HandLight[] _holders;
        HandLight[][] _relief;
        int _party;
        DustCloud _water;
        float[] _up;
        float[] _turned;
        Quaternion[] _rest;
        bool _wiped;
        int _came;

        public ValveWork Work { get; private set; }
        public override bool IsDone => Work.IsDone;
        bool Together => _joinManager.Players.Count > 1;

        /// <summary>Whose hands are on which wheel while there are more than two pairs of them.</summary>
        public ValveHands Hands => _hands;

        /// <summary>More stand on their feet than there are wheels, so that they have to take over from each other.</summary>
        public bool TakesTurns => HandPlaces.Standing(_joinManager.Players) > ValveWork.Valves;

        /// <summary>Over the ground between its two wheels.</summary>
        public override Vector3 Heart => (_valves[0].position + _valves[1].position) * 0.5f + Vector3.up * 1.5f;

        /// <summary>A light stands over this wheel: somebody ought to hold it now.</summary>
        public bool Calls(int valve) => _lights[valve].IsOn;

        void Awake()
        {
            Work = new ValveWork(_config);
            _turned = new float[_valves.Length];
            _rest = System.Array.ConvertAll(_valves, valve => valve.localRotation);
            _up = new float[_valves.Length];
            _rings = new ToothRing[_valves.Length];
            _lights = new CallLight[_valves.Length];
            _hands = new ValveHands(_config, PlayerDeviceRoster.MaxPlayers);
            _holders = System.Array.ConvertAll(_valves, _ => new HandLight(transform, 0.44f));
            _relief = System.Array.ConvertAll(_valves, _ => System.Array.ConvertAll(new int[PlayerDeviceRoster.MaxPlayers], __ => new HandLight(transform, 0.26f)));
            for (int i = 0; i < _valves.Length; i++)
            {
                // Beside the wheel, so that they don't turn with it.
                var middle = new GameObject("Ring").transform;
                middle.SetParent(transform, false);
                middle.SetPositionAndRotation(_valves[i].position + Vector3.down * 0.1f, Quaternion.identity);
                _rings[i] = new ToothRing(middle, Teeth, 1.72f, new Vector3(0.5f, 0.52f, 0.26f), 0.14f, _tooth, _toothLit);
                _lights[i] = new CallLight(transform, null, _sparks, 0.6f);
            }

            _water = new DustCloud(transform, _sparks, Water, WaterShade, 160);
        }

        public int Done => IsDone ? 1 : 0;

        public void SetDone(int done)
        {
            Work.Finish();
            for (int i = 0; i < _valves.Length; i++)
            {
                _turned[i] = _turn;
                _up[i] = Teeth;
            }
        }

        public bool IsSolved => IsDone;
        public Vector3 Place => Heart;

        /// <summary>Both wheels run open by themselves, and nobody more comes out of the water.</summary>
        public void Solve() => Work.Finish();

        void OnDestroy()
        {
            foreach (ToothRing ring in _rings)
            {
                ring.Destroy();
            }
        }

        bool Near(Vector3 at, int valve, float range)
        {
            Vector3 offset = at - _valves[valve].position;
            return Mathf.Abs(offset.y) < 3f && new Vector2(offset.x, offset.z).magnitude <= range;
        }

        bool Held(int valve) => TakesTurns ? _hands.IsHeld(valve) : PartyFight.Anyone(_joinManager.Players, at => Near(at, valve, _config.ValveRadius));

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Work.Shut();
                _came = 0;
            }

            TireHands();
            bool first = Held(0), second = Held(1);
            Work.Tick(Time.deltaTime, first, second, Together);
            float share = Work.Share(Together);
            if (!IsDone && share > 0f)
            {
                while (_came < _roused.Length && share * _roused.Length >= _came)
                {
                    _roused[_came++].CallAgain();
                }
            }

            for (int i = 0; i < _valves.Length; i++)
            {
                _turned[i] = Mathf.MoveTowards(_turned[i], _turn * Work.Share(i, Together), 220f * Time.deltaTime);
                _valves[i].localRotation = _rest[i] * Quaternion.Euler(0f, _turned[i], 0f);
            }

            Present(first, second);
            PresentHands();
            _sails.Rotate(0f, 0f, -Mathf.Lerp(_sailSpeed.x, _sailSpeed.y, share) * Time.deltaTime, Space.Self);
        }

        void TireHands()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (_party != players.Count || !TakesTurns || IsDone)
            {
                _party = players.Count;
                _hands.Rest();
                return;
            }

            _hands.Tick(Time.deltaTime, players.Count, (one, valve) => !players[one].IsDead && Near(players[one].transform.position, valve, _config.ValveRadius));
            for (int i = 0; i < _valves.Length; i++)
            {
                if (_hands.Slipped(i))
                {
                    // The wheel tears itself loose, and the water spurts.
                    Vector3 at = _valves[i].position;
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: at);
                    CameraShake.Add(0.22f);
                    _water.Ring(at, 3.4f, 22, 0.4f);
                }
            }
        }

        void PresentHands()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool turns = TakesTurns && !IsDone;
            for (int i = 0; i < _valves.Length; i++)
            {
                bool shows = turns && Close(i), failing = shows && _hands.IsFailing(i);
                Color? cloak = shows && _hands.IsHeld(i) ? players[_hands.HolderOf(i)].Color : (Color?)null;

                // Hands about to slip: their light goes small and large again.
                bool flutters = failing && Mathf.Repeat(Time.time * 2.2f, 1f) < 0.5f;
                _holders[i].Tick(Time.deltaTime, shows, _valves[i].position + Vector3.up * HandsHigh, flutters ? null : cloak, cloak);

                int free = 0, at = 0;
                for (int one = 0; one < players.Count; one++)
                {
                    free += Relieves(one, i, shows, failing) ? 1 : 0;
                }

                for (int one = 0; one < _relief[i].Length; one++)
                {
                    bool relieves = Relieves(one, i, shows, failing);
                    Vector3 place = HandLight.InRow(_valves[i].position + Vector3.up * ReliefHigh, relieves ? at++ : 0, Mathf.Max(1, free), ReliefApart);
                    _relief[i][one].Tick(Time.deltaTime, relieves, place, null, one < players.Count ? players[one].Color : (Color?)null);
                }
            }
        }

        /// <summary>This one could take over this wheel, and somebody ought to.</summary>
        bool Relieves(int one, int valve, bool shows, bool failing) =>
            shows && (failing || !_hands.IsHeld(valve)) && one < _joinManager.Players.Count && !_joinManager.Players[one].IsDead && _hands.IsFree(one);

        void Present(bool first, bool second)
        {
            for (int i = 0; i < _valves.Length; i++)
            {
                bool held = i == 0 ? first : second, other = i == 0 ? second : first;
                float before = _up[i];
                _up[i] = Mathf.MoveTowards(_up[i], Teeth * Work.Share(i, Together), Time.deltaTime * 6f);
                _rings[i].Show(_up[i]);
                Vector3 at = _valves[i].position;
                if (Mathf.FloorToInt(_up[i] + 0.001f) > Mathf.FloorToInt(before + 0.001f))
                {
                    // Each tooth is a jolt through the ground, and water shoots out from under the wheel.
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.55f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: at);
                    CameraShake.Add(0.16f);
                    _water.Ring(at, 2.6f, 14, 0.34f);
                }

                // Two have to hold both at once: the one who stands there alone sees the other wheel call for the partner.
                bool open = Work.Share(i, Together) >= 1f;
                _lights[i].Tick(Time.deltaTime, !open && !held && Close(i), at + Vector3.up * 1.5f, urgent: Together && other);
            }
        }

        bool Close(int valve) => PartyFight.Anyone(_joinManager.Players, at => (at - _valves[valve].position).sqrMagnitude < _config.CallRange * _config.CallRange);
    }
}
