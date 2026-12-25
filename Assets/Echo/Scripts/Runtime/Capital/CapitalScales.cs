using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>The first root's job (<see cref="Scales"/>): the two pans, whoever stands on them, and the ropes they hang on.</summary>
    public sealed class CapitalScales : MonoBehaviour
    {
        // Feet this far below or above a pan's floor still ride it; riders are pressed onto it after each move, or they would report
        // leaving the ground (m).
        const float RideBelow = 0.6f, RideAbove = 3f, Settle = 0.05f;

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

        [Tooltip("As long as somebody is this near to them, the scales are in play (m).")]
        [SerializeField] float _inPlay = 30f;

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
        bool _done;

        Scales _rules;
        public Scales Rules => _rules ??= new Scales(_config);
        public CapitalConfig Config => _config;
        public float Weight(int pan) => _weight[pan];

        bool Alone => _joinManager.Players.Count < 2;

        public bool Reaches(int pan) => Rules.Reaches(pan, Alone);

        public bool Cut(int pan)
        {
            bool cut = Rules.Cut(pan, Alone);
            if (cut && Rules.IsFree && !_done)
            {
                _done = true;
                _isle.LoosenNext();
            }

            return cut;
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
            Rules.Tick(Time.deltaTime, _weight[0], _weight[1]);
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
            CallMore();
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
