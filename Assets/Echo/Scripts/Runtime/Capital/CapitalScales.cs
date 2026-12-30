using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The first root's job (<see cref="Scales"/>): the two pans, whoever stands on them, and the ropes they hang on. Nobody is locked in
    /// on them: whoever walks against a way off is let off. With three or four players the knot wants two of them by turns, so weight alone
    /// never does it: with three one holds out over there among the guests for both, with four it is two and two.
    /// </summary>
    public sealed class CapitalScales : MonoBehaviour, IStageWork, IRiddle
    {
        // Feet this far below or above a pan's floor still ride it; riders are pressed onto it after each move, or they would report
        // leaving the ground (m).
        const float RideBelow = 0.6f, RideAbove = 3f, Settle = 0.05f;

        /// <summary>This near to the middle of a way off (m), and with the stick pushed that much toward it, somebody wants to leave.</summary>
        const float AtWay = 4.6f, Pushes = 0.45f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] CapitalIsle _isle;

        [Tooltip("West and east, standing in the scene where they are in balance.")]
        [SerializeField] Transform[] _pans = Array.Empty<Transform>();
        [SerializeField] float _radius = 10f;

        [SerializeField] Rope[] _ropes = Array.Empty<Rope>();

        [Tooltip("Guests that weigh twice as much.")]
        [SerializeField] EnemyConfig[] _heavy = Array.Empty<EnemyConfig>();

        [Tooltip("Whoever comes onto a pan (west, east) when there is too little left there to weigh with.")]
        [SerializeField] GuardPost[] _more = Array.Empty<GuardPost>();
        [SerializeField] float _moreAfter = 3f;

        [Tooltip("Shut while the pans aren't level: there is a gap to them then.")]
        [SerializeField] GameObject[] _shut = Array.Empty<GameObject>();

        [Tooltip("The bridge that comes down between the pans once both knots are cut.")]
        [SerializeField] PanBridge _bridge;

        [Tooltip("As long as somebody is this near to them, the scales are in play (m).")]
        [SerializeField] float _inPlay = 30f;

        [Tooltip("Echo/KeeperLight, and the two hearts behind the pans.")]
        [SerializeField] Material _shine;
        [SerializeField] Transform[] _hearts = Array.Empty<Transform>();

        [Serializable]
        public sealed class Rope
        {
            public Transform Model;
            public int Pan;
            [Tooltip("Where it holds the pan, from the pan's middle.")]
            public Vector3 Hold;
            [Tooltip("How long the model is (m).")]
            public float Length = 10f;
        }

        readonly List<Enemy> _guests = new List<Enemy>();
        readonly float[] _weight = new float[Scales.Pans];
        readonly float[] _guestWeight = new float[Scales.Pans];
        readonly int[] _players = new int[Scales.Pans];
        Vector3[] _rest;
        float _sinceLook, _light;
        readonly Vector3[] _over = new Vector3[4];
        LightWay _lifts;
        bool _done, _shown;

        /// <summary>
        /// The knot that the lights lead to: they climb from the other pan over the beam and down to it, because weight over there lifts one
        /// here. -1 while they don't run.
        /// </summary>
        public int Leads { get; private set; } = -1;

        Scales _rules;
        public Scales Rules => _rules ??= new Scales(_config);
        public CapitalConfig Config => _config;
        public float Weight(int pan) => _weight[pan];

        bool Alone => _joinManager.Players.Count < 2;

        /// <summary>A pan has to rise less for one alone, and for three: there one lifts two.</summary>
        bool IsEasier => Alone || HandPlaces.Standing(_joinManager.Players) == 3;

        /// <summary>Three or four stand: a strand gives only to another hand than the last one.</summary>
        public bool TakesTurns => HandPlaces.Standing(_joinManager.Players) > 2;

        public bool Reaches(int pan) => Rules.Reaches(pan, IsEasier);

        /// <summary>The cloak of whoever snapped the last strand there.</summary>
        public Color? LastAt(int pan)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.PlayerIndex == Rules.LastHand(pan))
                {
                    return player.Color;
                }
            }

            return null;
        }

        public bool Cut(int pan, int hand = Scales.Nobody)
        {
            bool cut = Rules.Cut(pan, IsEasier, hand, TakesTurns);
            if (cut && Rules.IsFree && !_done)
            {
                _done = true;
                _isle.LoosenNext();
            }

            return cut;
        }

        public int Done => _done ? 1 : 0;

        public void SetDone(int done)
        {
            _done = _shown = true;
            Rules.Finish();
            Present();
            if (_bridge != null)
            {
                _bridge.Lie();
            }
        }

        public bool IsSolved => _done;
        public Vector3 Place => (_pans[0].position + _pans[1].position) / 2f;

        /// <summary>Both knots snap at once. Then it goes on as always: the pans come level with whoever rides them, and the bridge comes down.</summary>
        public void Solve()
        {
            if (_done)
            {
                return;
            }

            _done = true;
            Rules.CutAll();
            foreach (Transform heart in _hearts)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: heart.position);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, heart.position, Vector3.up, KeeperLight.Pale, KeeperLight.Warm, 22, 6f, 0.2f);
            }

            _isle.LoosenNext();
        }

        /// <summary>The pan somebody stands on; -1 for neither.</summary>
        public int PanOf(Vector3 at)
        {
            for (int i = 0; i < _pans.Length; i++)
            {
                Vector3 off = at - _pans[i].position;
                if (off.x * off.x + off.z * off.z < _radius * _radius && off.y > -RideBelow && off.y < RideAbove)
                {
                    return i;
                }
            }

            return -1;
        }

        void Awake()
        {
            _rest = Array.ConvertAll(_pans, pan => pan.position);
            _lifts = LightWay.Create(transform, "What Lifts It", _shine, 3.2f, 6f, 1.2f);
            Present();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _sinceLook -= Time.deltaTime;
            if (_sinceLook <= 0f)
            {
                _sinceLook = 0.3f;
                _guests.Clear();
                _guests.AddRange(FindObjectsByType<Enemy>(FindObjectsSortMode.None));
            }

            Weigh();
            float was = Rules.Rise(0);
            Rules.Tick(Time.deltaTime, _weight[0], _weight[1], SomebodyLeaves());
            float by = Rules.Rise(0) - was;
            if (by != 0f)
            {
                Carry(0, by);
                Carry(1, -by);
                foreach (Rope rope in _ropes)
                {
                    Stretch(rope);
                }
            }

            Shut(Mathf.Abs(Rules.Rise(0)) > 0.12f);
            if (Rules.IsFree && Mathf.Abs(Rules.Rise(0)) < 0.02f && _bridge != null)
            {
                _bridge.Fall();
            }

            CallMore();
            Lead();
        }

        /// <summary>Somebody on a pan stands before one of its ways off and pushes against it. The walls there say which way is out: they look along it.</summary>
        bool SomebodyLeaves()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                int pan = player.IsDead || player.InputSource == null ? -1 : PanOf(at);
                if (pan < 0)
                {
                    continue;
                }

                // The camera always looks north here, so the stick's way is the way they walk.
                Vector2 push = player.InputSource.Move;
                foreach (GameObject wall in _shut)
                {
                    Vector3 off = wall.transform.position - at, way = wall.transform.position - _rest[pan];
                    off.y = way.y = 0f;
                    if (off.sqrMagnitude < AtWay * AtWay && Vector2.Dot(push, new Vector2(way.x, way.z).normalized) > Pushes)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>From the pan that has to sink to the knot that the risen one reaches. Once it is reached, its own heart says so.</summary>
        void Lead()
        {
            bool aboard = _players[0] + _players[1] > 0;
            if (aboard && !_shown && !Rules.IsFree)
            {
                // Once, when they come aboard: the picture opens toward both knots, up behind the pans. Their guests are there already, so it
                // never leaves the players.
                _shown = true;
                MechanismCameraFocus.Play(this, (_hearts[0].position + _hearts[1].position) * 0.5f, 3f, 1.6f);
            }

            int knot = Rules.Strands(0) == 0 ? 1 : Rules.Strands(1) == 0 ? 0 : Rules.Rise(1) > Rules.Rise(0) + 0.05f ? 1 : 0;
            Leads = aboard && !Rules.IsFree && !Reaches(knot) ? knot : -1;
            _lifts.Wanted = Leads < 0 ? 0f : 0.55f + 0.45f * Mathf.Clamp01(Rules.Rise(knot) / _config.KnotRise);
            if (Leads < 0)
            {
                return;
            }

            float beam = _ropes.Length > 0 ? _ropes[0].Model.position.y : _hearts[knot].position.y + 6f;
            Vector3 there = _pans[1 - knot].position, heart = _hearts[knot].position;
            _over[0] = there + Vector3.up * 1.2f;
            _over[1] = new Vector3(_hearts[1 - knot].position.x, beam, heart.z - 4.3f);
            _over[2] = new Vector3(heart.x, beam, heart.z - 4.3f);
            _over[3] = heart;
            _lifts.Lead(_over);
        }

        void Shut(bool shut)
        {
            foreach (GameObject wall in _shut)
            {
                wall.SetActive(shut);
            }
        }

        void Weigh()
        {
            for (int i = 0; i < Scales.Pans; i++)
            {
                _weight[i] = _guestWeight[i] = 0f;
                _players[i] = 0;
            }

            bool everybody = true;
            foreach (PlayerController player in _joinManager.Players)
            {
                int pan = player.IsDead ? -1 : PanOf(player.transform.position);
                everybody &= player.IsDead || pan >= 0;
                if (pan >= 0)
                {
                    _weight[pan] += _config.PlayerWeight;
                    _players[pan]++;
                }
            }

            foreach (Enemy guest in _guests)
            {
                int pan = guest == null || guest.IsDead || guest.IsPendingArrival ? -1 : PanOf(guest.transform.position);
                if (pan >= 0)
                {
                    float weight = Array.IndexOf(_heavy, guest.Config) >= 0 ? _config.HeavyWeight : _config.GuestWeight;
                    _weight[pan] += weight;
                    _guestWeight[pan] += weight;
                }
            }

            // They hang level until everybody has come aboard.
            if (!everybody)
            {
                _weight[0] = _weight[1] = 0f;
            }
        }

        void Carry(int pan, float by)
        {
            Vector3 step = Vector3.up * by;
            MovingPlatformPhysics.CarryLying(_joinManager.Players, at => Aboard(pan, at, by), step);
            if (by < 0f)
            {
                _pans[pan].position = Floor(pan);
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead && Aboard(pan, player.transform.position, by))
                {
                    player.Ride(step);
                }
            }

            foreach (Enemy guest in _guests)
            {
                if (guest != null && !guest.IsDead && Aboard(pan, guest.transform.position, by))
                {
                    guest.Ride(step);
                }
            }

            if (by > 0f)
            {
                _pans[pan].position = Floor(pan);
            }

            Physics.SyncTransforms();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead && player.IsGrounded && player.Velocity.y <= 0f && PanOf(player.transform.position) == pan)
                {
                    player.Ride(Vector3.down * Settle);
                }
            }

            // A lift alone leaves them in the air for the engine, and in the air they don't mind the edge.
            foreach (Enemy guest in _guests)
            {
                if (by > 0f && guest != null && !guest.IsDead && PanOf(guest.transform.position) == pan)
                {
                    guest.Ride(Vector3.down * Settle);
                }
            }
        }

        // The pan may already have moved.
        bool Aboard(int pan, Vector3 at, float by) => PanOf(at) == pan || PanOf(at + Vector3.up * by) == pan;

        Vector3 Floor(int pan) => _rest[pan] + Vector3.up * Rules.Rise(pan);

        /// <summary>One can only be lifted by somebody: too light a pan gets another guest, as long as its partner still has strands.</summary>
        void CallMore()
        {
            if (Rules.IsFree || _more.Length < Scales.Pans)
            {
                return;
            }

            bool near = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                near |= !player.IsDead && (player.transform.position - (_rest[0] + _rest[1]) / 2f).sqrMagnitude < _inPlay * _inPlay;
            }

            float needed = Alone ? _config.PlayerWeight + 1f : 2f;
            int light = -1;
            for (int pan = 0; pan < Scales.Pans && light < 0; pan++)
            {
                // The other pan's knot wants this one to be heavy.
                if (Rules.Strands(1 - pan) > 0 && _players[1 - pan] > 0 && _guestWeight[pan] < needed)
                {
                    light = pan;
                }
            }

            _light = near && light >= 0 && _guestWeight[0] + _guestWeight[1] < needed ? _light + Time.deltaTime : 0f;
            if (_light > _moreAfter)
            {
                _light = 0f;
                _more[light].CallAgain();
            }
        }

        void Present()
        {
            for (int i = 0; i < _pans.Length; i++)
            {
                _pans[i].position = Floor(i);
            }

            foreach (Rope rope in _ropes)
            {
                Stretch(rope);
            }
        }

        void Stretch(Rope rope)
        {
            Vector3 way = _pans[rope.Pan].position + rope.Hold - rope.Model.position;
            rope.Model.rotation = Quaternion.FromToRotation(Vector3.down, way.normalized);
            rope.Model.localScale = new Vector3(1f, way.magnitude / rope.Length, 1f);
        }
    }
}
