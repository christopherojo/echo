using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows the Clockhorn Ram's court as it is: walls that stand or lie broken, boulders and rocks on their way down, each over
    /// its own shade, and the avalanche, a front of tumbling snow that parts round everything still standing.
    /// </summary>
    public sealed class RamStones : MonoBehaviour
    {
        [SerializeField] ClockhornRam _ram;

        [Tooltip("In the order of the Ram's walls: the wall, and what is left of it.")]
        [SerializeField] GameObject[] _walls = new GameObject[0];
        [SerializeField] GameObject[] _rubble = new GameObject[0];

        [Tooltip("Inside each wall: the masonry it starts as, and the boulder that lies there later.")]
        [SerializeField] GameObject[] _masonry = new GameObject[0];
        [SerializeField] GameObject[] _boulders = new GameObject[0];

        [Tooltip("One lump of the avalanche, about 2 m wide.")]
        [SerializeField] GameObject _lump;

        [Tooltip("A small falling rock, about 2 m wide.")]
        [SerializeField] GameObject _rock;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("The see-through dark under what falls.")]
        [SerializeField] Material _shade;

        const float LumpEvery = 1.35f, DropHeight = 24f;

        /// <summary>A wall is a thin thing, a boulder is not (m).</summary>
        const float WallDepth = 0.9f, BoulderDepth = 2.2f;

        static readonly Color Stone = new Color(0.55f, 0.52f, 0.6f);
        static readonly Color StoneLit = new Color(0.8f, 0.78f, 0.88f);

        /// <summary>A small rock and its shade.</summary>
        sealed class Falling
        {
            public Transform Body;
            public Vector3 Spin;
        }

        readonly List<Transform[]> _fronts = new List<Transform[]>();
        readonly List<Falling> _rocks = new List<Falling>();
        readonly List<FallShade> _shades = new List<FallShade>();
        BoxCollider[] _solid;

        void Awake()
        {
            _solid = System.Array.ConvertAll(_walls, wall => wall.GetComponent<BoxCollider>());
            _lump.SetActive(false);
            if (_rock != null)
            {
                _rock.SetActive(false);
            }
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

        void OnDestroy()
        {
            foreach (FallShade shade in _shades)
            {
                shade.Remove();
            }
        }

        void Start() => Restore();

        void Restore()
        {
            for (int i = 0; i < _walls.Length; i++)
            {
                Set(i, _ram.Court.IsStanding(i));
                _rubble[i].SetActive(false); // where none has stood yet nothing lies either
            }
        }

        /// <summary>Puts a wall, a boulder or what is left of either where the court says it is.</summary>
        void Set(int wall, bool stands)
        {
            Vector2 at = _ram.Court.Centre(wall);
            var place = new Vector3(at.x, _ram.Floor, at.y);
            Quaternion turn = Quaternion.Euler(0f, _ram.Court.Yaw(wall), 0f);
            _walls[wall].transform.SetPositionAndRotation(place, turn);
            _rubble[wall].transform.SetPositionAndRotation(place, turn);
            Become(wall, _ram.Court.IsBoulder(wall));
            _solid[wall].enabled = stands;
            _walls[wall].SetActive(stands);
            _rubble[wall].SetActive(!stands);
        }

        void Become(int wall, bool boulder)
        {
            if (wall < _boulders.Length && wall < _masonry.Length)
            {
                _boulders[wall].SetActive(boulder);
                _masonry[wall].SetActive(!boulder);
            }

            Vector3 size = _solid[wall].size;
            _solid[wall].size = new Vector3(size.x, size.y, boulder ? BoulderDepth : WallDepth);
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

                BossSounds.Do(lib => lib.RamCrash, at, 0.9f, 1.1f);
                _ram.Dust.Ring(at, 3f, 30, 0.7f);
            }
            else if (one.Kind == RamEventKind.PerchStomp)
            {
                Trickle(_ram.StompWeight(one.Index));
            }
            else if (one.Kind == RamEventKind.RockLoose)
            {
                Vector3 above = Ground(one.At) + Vector3.up * 8f;
                SoundPlayer.PlayCue(lib => lib.AirDrop, volume: one.Index >= 0 ? 0.75f : 0.4f, pitchJitter: 0.12f, cooldown: 0.12f, worldPos: above);
            }
            else if (one.Kind == RamEventKind.RockDown && one.Index >= 0)
            {
                Set(one.Index, true);
                Vector3 at = Ground(one.At);
                CameraShake.Add(0.45f);
                BossSounds.Do(lib => lib.RamHooves, at, 0.95f, 0.75f);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.5f, Vector3.up, Stone, StoneLit, 18, 6f, 0.28f);
                _ram.Dust.Ring(at, 3.6f, 34, 0.7f);
            }
            else if (one.Kind == RamEventKind.RockDown)
            {
                Vector3 at = Ground(one.At);
                CameraShake.Add(0.2f);
                SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.6f, pitchJitter: 0.1f, cooldown: 0.05f, worldPos: at);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Stone, StoneLit, 14, 6f, 0.26f);
                _ram.Dust.Ring(at, _ram.Config.RockRadius, 18, 0.5f);
            }
        }

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _ram.Floor, at.y);

        void LateUpdate()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Fall();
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

        // ---- What falls -------------------------------------------------------------------------------------------------------

        void Fall()
        {
            IReadOnlyList<RockFall.Rock> falling = _ram.Brain.Rocks.Falling;
            int small = 0, shades = 0;
            foreach (RockFall.Rock rock in falling)
            {
                if (rock.Fallen <= 0f)
                {
                    continue;
                }

                // Faster and faster, and its shade closes in and sharpens under it.
                float u = rock.Share;
                float height = DropHeight * (1f - u * u);
                Vector3 at = Ground(rock.At);
                if (rock.IsBoulder)
                {
                    Transform stones = _walls[rock.Wall].transform;
                    _walls[rock.Wall].SetActive(true);
                    _rubble[rock.Wall].SetActive(false);
                    _solid[rock.Wall].enabled = false;
                    Become(rock.Wall, true);
                    stones.SetPositionAndRotation(at + Vector3.up * height, Quaternion.Euler(24f * (1f - u), rock.Yaw, 16f * (1f - u)));
                }
                else if (_rock != null)
                {
                    if (small == _rocks.Count)
                    {
                        _rocks.Add(new Falling { Body = Instantiate(_rock, transform).transform, Spin = Random.onUnitSphere * 260f });
                    }

                    Falling one = _rocks[small++];
                    one.Body.gameObject.SetActive(true);
                    one.Body.position = at + Vector3.up * (height + 0.5f);
                    one.Body.rotation = Quaternion.Euler(one.Spin * rock.Fallen);
                }

                if (_shade != null)
                {
                    if (shades == _shades.Count)
                    {
                        _shades.Add(new FallShade(_shade, "Rock Shade"));
                    }

                    _shades[shades++].Lay(at + Vector3.up * 0.6f, 2f, rock.Radius * Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(u)));
                }
            }

            for (int i = small; i < _rocks.Count; i++)
            {
                _rocks[i].Body.gameObject.SetActive(false);
            }

            for (int i = shades; i < _shades.Count; i++)
            {
                _shades[i].Hide();
            }

            // One that was still in the air as the fight ended: what lay there lies there again.
            for (int i = 0; i < _walls.Length; i++)
            {
                if (!_ram.Court.IsStanding(i) && _walls[i].activeSelf && !_ram.Brain.Rocks.Replaces(i))
                {
                    Set(i, false);
                }
            }
        }

        // ---- The avalanche ------------------------------------------------------------------------------------------------------

        /// <summary>With every stomp little stones and lumps of snow come down over the north edge, more each time.</summary>
        void Trickle(float weight)
        {
            RamCourt court = _ram.Court;
            int places = Mathf.RoundToInt(Mathf.Lerp(3f, 9f, weight));
            for (int i = 0; i < places; i++)
            {
                float turn = Random.Range(-55f, 55f) * Mathf.Deg2Rad;
                Vector3 edge = Ground(court.Middle + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * court.Radius) + Vector3.up * Random.Range(0.8f, 2f);
                ShardBurst.Spawn(_debrisMaterial, edge, Vector3.back + Vector3.up * 0.3f, Stone, StoneLit, Mathf.RoundToInt(Mathf.Lerp(3f, 8f, weight)), Mathf.Lerp(3f, 6f, weight), 0.2f);
                _ram.Dust.Throw(edge, edge + new Vector3(Random.Range(-0.6f, 0.6f), -0.8f, -Random.Range(2f, 4f) * (1f + weight)), Mathf.Lerp(0.6f, 1.1f, weight), 0.9f);
            }
        }

        /// <summary>While the Ram stomps up on its perch, snow already streams downhill, thicker and thicker, and parts round whatever will give shelter.</summary>
        void Warn()
        {
            if (_ram.Brain.Phase != RamPhase.Above)
            {
                return;
            }

            RamCourt court = _ram.Court;
            int streams = Mathf.RoundToInt(Mathf.Lerp(1f, 7f, _ram.Brain.PhaseTime / _ram.Brain.SlideAt(0)));
            for (int i = 0; i < streams; i++)
            {
                float x = court.Middle.x + Random.Range(-1f, 1f) * court.Radius;
                float z = court.Middle.y + court.Radius * Random.Range(-0.8f, 1f);
                var at = new Vector2(x, z);
                if (Sheltered(at))
                {
                    continue; // still air in the lee
                }

                float run = Random.Range(2.5f, 5f);
                for (int tries = 0; tries < 4 && Sheltered(at + Vector2.down * run); tries++)
                {
                    run *= 0.6f;
                }

                var from = new Vector3(x, _ram.Floor + Random.Range(0.15f, 0.9f), z);
                _ram.Dust.Throw(from, from + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.1f, 0.2f), -run), 0.3f, 0.8f);
            }
        }

        bool Sheltered(Vector2 at) => _ram.Court.Shelter(at, _ram.Config.LeeDepth + 0.6f, 0f, fromNorth: true) >= 0;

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
