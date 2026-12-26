using System;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Which way now: lights run from where one is to the next job, and from a root that has let go along the way that it held shut. Once
    /// the camera has seen the isle come down its step, it looks along that way as well.
    /// </summary>
    public sealed class CapitalWays : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalIsle _isle;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("Before the first root has let go, after it, after the second and after the third.")]
        [SerializeField] Way[] _ways = Array.Empty<Way>();

        [Tooltip("Whoever is this near to the end of a way has found it (m): its lights grow weak.")]
        [SerializeField] float _found = 12f;

        [Tooltip("The camera looks along a way from so far away.")]
        [SerializeField] Vector3 _lookFrom = new Vector3(-1.5f, 12f, -16f);
        [Tooltip("With the glide there (s).")]
        [SerializeField] float _looksFor = 3.9f;

        [Serializable]
        public struct Way
        {
            public Vector3[] Path;

            [Tooltip("The camera looks here once it is free.")]
            public Vector3 Look;
        }

        // Its lights come back when everybody has gone this many times as far away again.
        const float Lost = 3.5f;

        LightWay[] _lights;
        bool[] _there;

        /// <summary>The way whose lights run now.</summary>
        public int Leads => Mathf.Min(_isle.Loose, _ways.Length - 1);

        public LightWay Light(int way) => _lights[way];

        void Awake()
        {
            _lights = new LightWay[_ways.Length];
            _there = new bool[_ways.Length];
            for (int i = 0; i < _ways.Length; i++)
            {
                _lights[i] = LightWay.Create(transform, $"Way {i}", _light, 7f, 6.5f, 1.15f);
                _lights[i].Lead(_ways[i].Path);
            }

            _isle.LetGo += Freed;
            _isle.FirstSeen += Begins;
        }

        void OnDestroy()
        {
            _isle.LetGo -= Freed;
            _isle.FirstSeen -= Begins;
        }

        void Begins() => Freed(0);

        void Freed(int loose)
        {
            if (loose < _ways.Length)
            {
                Vector3 look = _ways[loose].Look;
                _isle.Look.Then(look + _lookFrom, look, 44f, _looksFor);
            }
        }

        void Update()
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                bool last = i == _ways.Length - 1, now = i == Leads && (!last || _isle.IsDown);
                if (now)
                {
                    // Nobody comes back from the last one.
                    _there[i] = Near(_lights[i].End, _there[i] ? _found * Lost : _found) || last && _there[i];
                }

                _lights[i].Wanted = !now ? 0f : _there[i] ? 0.1f : 1f;
            }
        }

        bool Near(Vector3 end, float far)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead && (player.transform.position - end).sqrMagnitude < far * far)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
