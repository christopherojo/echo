using System.Collections.Generic;
using Echo.CameraRig;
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

        const float LumpEvery = 1.35f, DropTime = 0.72f, DropHeight = 20f;

        static readonly Color Stone = new Color(0.55f, 0.52f, 0.6f);
        static readonly Color StoneLit = new Color(0.8f, 0.78f, 0.88f);
        static readonly Color Violet = new Color(0.66f, 0.42f, 1f);

        readonly List<Transform[]> _fronts = new List<Transform[]>();
        float[] _dropped;
        bool[] _landed;

        void Awake()
        {
            _dropped = new float[_walls.Length];
            _landed = new bool[_walls.Length];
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
                _dropped[i] = 1f;
                _landed[i] = true;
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
                // Always drop a fresh volley of cover boulders visibly from the sky before the downhill avalanche sweeps.
                for (int i = 0; i < _walls.Length; i++)
                {
                    Set(i, true);
                    _dropped[i] = -i * 0.14f; // stagger boulders falling from the sky
                    _landed[i] = false;
                    Stand(i);
                    ShardBurst.Spawn(_debrisMaterial, _walls[i].transform.position + Vector3.up * 0.3f, Vector3.up, Violet, Color.white, 12, 4f, 0.18f);
                }
            }
        }

        /// <summary>A cover boulder drops visibly from the sky onto the arena with impact debris on landing.</summary>
        void Stand(int wall)
        {
            float clamped = Mathf.Clamp01(_dropped[wall]);
            float fall = 1f - clamped * clamped;
            Transform stones = _walls[wall].transform;
            stones.localScale = Vector3.one;
            stones.position = new Vector3(stones.position.x, _ram.Floor + DropHeight * fall, stones.position.z);
            if (!_landed[wall] && clamped >= 1f)
            {
                _landed[wall] = true;
                CameraShake.Add(0.32f);
                ShardBurst.Spawn(_debrisMaterial, stones.position + Vector3.up * 0.5f, Vector3.up, Stone, StoneLit, 16, 6f, 0.28f);
                _ram.Dust.Ring(stones.position, 2.8f, 22, 0.55f);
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
                if (!_landed[i])
                {
                    _dropped[i] += Time.deltaTime / DropTime;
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

        /// <summary>While the Ram stomps on the north perch, snow streams downhill (north to south) across the court.</summary>
        void Warn()
        {
            if (_ram.Brain.Phase != RamPhase.Above)
            {
                return;
            }

            RamCourt court = _ram.Court;
            for (int i = 0; i < 2; i++)
            {
                var from = new Vector3(court.Middle.x + Random.Range(-1f, 1f) * court.Radius, _ram.Floor + Random.Range(0.2f, 0.9f), court.Middle.y + court.Radius * Random.Range(0.65f, 1f));
                _ram.Dust.Throw(from, from + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.2f), Random.Range(-9f, -4f)), 0.32f, 1f);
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

        /// <summary>One lump beside the other along the front, tumbling downhill from north to south; sheltered on the south side of a boulder.</summary>
        void Roll(Transform[] lumps, float front)
        {
            RamCourt court = _ram.Court;
            float northEdge = court.Middle.y + court.Radius;
            float southEdge = court.Middle.y - court.Radius;
            for (int i = 0; i < lumps.Length; i++)
            {
                bool there = !float.IsNaN(front);
                float x = court.Middle.x + (i - (lumps.Length - 1) * 0.5f) * LumpEvery;
                float ragged = 0.55f * Mathf.Sin(i * 2.3f) + 0.35f * Mathf.Sin(i * 1.1f + front * 0.7f);
                float z = front + 1.3f + ragged;
                if (there)
                {
                    there = court.Shelter(new Vector2(x, front + 0.6f), _ram.Config.LeeDepth, 0.4f, fromNorth: true) < 0;
                }

                if (lumps[i].gameObject.activeSelf != there)
                {
                    lumps[i].gameObject.SetActive(there);
                }

                if (!there)
                {
                    continue;
                }

                // Tumbles down the north mountain slope, sweeps across the floor, and drops off the south edge.
                float climbs = Mathf.Max(0f, front - northEdge + 1f) * 0.75f;
                float below = Mathf.Max(0f, southEdge - front) * 1.5f;
                float size = 1f + 0.22f * Mathf.Sin(i * 3.7f);
                float tumble = Mathf.Repeat(front * 0.9f + i * 0.37f, 1f);
                lumps[i].SetPositionAndRotation(new Vector3(x, _ram.Floor + climbs - below + 0.18f * Mathf.Abs(Mathf.Sin(tumble * Mathf.PI)), z), Quaternion.Euler(-14f * Mathf.Sin(tumble * 6.28f), 12f * Mathf.Sin(i * 5f), 9f * Mathf.Sin(tumble * 6.28f + i)));
                lumps[i].localScale = Vector3.one * size;
                if (Random.value < Time.deltaTime * 9f)
                {
                    Vector3 at = lumps[i].position + Vector3.up * Random.Range(0.4f, 1.8f);
                    _ram.Dust.Throw(at, at + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 1f), Random.Range(-3.5f, -1.5f)), 0.6f, 0.7f);
                }
            }
        }
    }
}
