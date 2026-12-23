using System.Collections.Generic;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows the Clockhorn Ram's court as it is: walls that stand, lie broken or stand up again stone by stone, and the
    /// avalanche, a front of tumbling snow that parts round every wall still standing.
    /// </summary>
    public sealed class RamStones : MonoBehaviour
    {
        [SerializeField] ClockhornRam _ram;

        [Tooltip("In the order of the Ram's walls: the wall, and what is left of it.")]
        [SerializeField] GameObject[] _walls = new GameObject[0];
        [SerializeField] GameObject[] _rubble = new GameObject[0];

        [Tooltip("One lump of the avalanche, about 2 m wide.")]
        [SerializeField] GameObject _lump;
        [SerializeField] Material _debrisMaterial;

        const float LumpEvery = 1.35f, RiseTime = 0.9f;

        static readonly Color Stone = new Color(0.55f, 0.52f, 0.6f);
        static readonly Color StoneLit = new Color(0.8f, 0.78f, 0.88f);
        static readonly Color Violet = new Color(0.66f, 0.42f, 1f);

        readonly List<Transform[]> _fronts = new List<Transform[]>();
        float[] _risen;

        void Awake()
        {
            _risen = new float[_walls.Length];
            _lump.SetActive(false);
        }

        void OnEnable()
        {
            _ram.Happened += Show;
            _ram.Restored += Restore;
        }

        void OnDisable()
        {
            _ram.Happened -= Show;
            _ram.Restored -= Restore;
        }

        void Start() => Restore();

        void Restore()
        {
            for (int i = 0; i < _walls.Length; i++)
            {
                Set(i, true);
                _risen[i] = 1f;
                Stand(i);
            }
        }

        void Set(int wall, bool stands)
        {
            _walls[wall].SetActive(stands);
            _rubble[wall].SetActive(!stands);
        }

        void Show(RamEvent one)
        {
            if (one.Kind == RamEventKind.WallBroken)
            {
                Set(one.Index, false);
                Vector3 at = _walls[one.Index].transform.position;
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 along = _walls[one.Index].transform.right * (i * 1.1f);
                    ShardBurst.Spawn(_debrisMaterial, at + along + Vector3.up * 0.9f, Vector3.up + Random.insideUnitSphere * 0.5f, Stone, StoneLit, 7, 6.5f, 0.34f);
                }

                _ram.Dust.Ring(at, 3f, 30, 0.7f);
            }
            else if (one.Kind == RamEventKind.WallsRaised)
            {
                for (int i = 0; i < _walls.Length; i++)
                {
                    if (!_walls[i].activeSelf)
                    {
                        Set(i, true);
                        _risen[i] = 0f;
                        ShardBurst.Spawn(_debrisMaterial, _walls[i].transform.position + Vector3.up * 0.3f, Vector3.up, Violet, Color.white, 16, 4f, 0.2f);
                    }
                }
            }
        }

        /// <summary>A wall that is standing up again comes out of its own rubble.</summary>
        void Stand(int wall)
        {
            float up = Mathf.SmoothStep(0f, 1f, _risen[wall]);
            Transform stones = _walls[wall].transform;
            stones.localScale = new Vector3(1f, Mathf.Max(0.02f, up), 1f);
            if (_risen[wall] < 1f)
            {
                stones.position = new Vector3(stones.position.x, _ram.Floor + 0.05f * Mathf.Sin(Time.time * 60f) * (1f - up), stones.position.z);
            }
        }

        void LateUpdate()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            for (int i = 0; i < _walls.Length; i++)
            {
                if (_risen[i] < 1f)
                {
                    _risen[i] = Mathf.MoveTowards(_risen[i], 1f, Time.deltaTime / RiseTime);
                    Stand(i);
                }
            }

            Warn();
            SnowSlides slides = _ram.Brain.Slides;
            while (_fronts.Count < slides.Count)
            {
                _fronts.Add(Front());
            }

            for (int i = 0; i < _fronts.Count; i++)
            {
                Roll(_fronts[i], i < slides.Count ? slides.Front(i) : float.NaN);
            }
        }

        /// <summary>While the Ram stands on the slope, snow already streams across the court the way the avalanche will come.</summary>
        void Warn()
        {
            if (_ram.Brain.Phase != RamPhase.Above)
            {
                return;
            }

            RamCourt court = _ram.Court;
            for (int i = 0; i < 2; i++)
            {
                var from = new Vector3(court.Middle.x + Random.Range(-1f, 1f) * court.Radius, _ram.Floor + Random.Range(0.1f, 0.5f), court.Middle.y - court.Radius * Random.Range(0.6f, 1f));
                _ram.Dust.Throw(from, from + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.3f), Random.Range(4f, 9f)), 0.3f, 1f);
            }
        }

        Transform[] Front()
        {
            int count = Mathf.CeilToInt(2f * _ram.Court.Radius / LumpEvery) + 4;
            var lumps = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                lumps[i] = Instantiate(_lump, transform).transform;
                lumps[i].name = "Snow";
            }

            return lumps;
        }

        /// <summary>One lump beside the other along the front; behind a standing wall there is none.</summary>
        void Roll(Transform[] lumps, float front)
        {
            RamCourt court = _ram.Court;
            float past = front - (court.Middle.y + court.Radius);
            for (int i = 0; i < lumps.Length; i++)
            {
                bool there = !float.IsNaN(front);
                float x = court.Middle.x + (i - (lumps.Length - 1) * 0.5f) * LumpEvery;
                float ragged = 0.55f * Mathf.Sin(i * 2.3f) + 0.35f * Mathf.Sin(i * 1.1f + front * 0.7f);
                float z = front - 1.3f + ragged;
                if (there)
                {
                    there = court.Shelter(new Vector2(x, front - 0.6f), _ram.Config.LeeDepth, 0.4f) < 0;
                }

                if (lumps[i].gameObject.activeSelf != there)
                {
                    lumps[i].gameObject.SetActive(there);
                }

                if (!there)
                {
                    continue;
                }

                // It comes up out of the cloud, crosses the floor and climbs the slope behind.
                float below = Mathf.Max(0f, court.Middle.y - court.Radius - front) * 1.6f;
                float climbs = Mathf.Max(0f, past - 1f) * 0.75f;
                float size = 1f + 0.22f * Mathf.Sin(i * 3.7f);
                float tumble = Mathf.Repeat(front * 0.9f + i * 0.37f, 1f);
                lumps[i].SetPositionAndRotation(new Vector3(x, _ram.Floor - below + climbs + 0.18f * Mathf.Abs(Mathf.Sin(tumble * Mathf.PI)), z), Quaternion.Euler(14f * Mathf.Sin(tumble * 6.28f), 12f * Mathf.Sin(i * 5f), 9f * Mathf.Sin(tumble * 6.28f + i)));
                lumps[i].localScale = Vector3.one * size;
                if (Random.value < Time.deltaTime * 9f)
                {
                    Vector3 at = lumps[i].position + Vector3.up * Random.Range(0.4f, 1.8f);
                    _ram.Dust.Throw(at, at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 1f), Random.Range(1.5f, 3.5f)), 0.6f, 0.7f);
                }
            }
        }
    }
}
