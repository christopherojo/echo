using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Shows the rows of the Drum Captain's lost company (<see cref="DrumRank"/>): they stand up out of the snow, march, and fall back into it.</summary>
    public sealed class DrumCompany : MonoBehaviour
    {
        [Tooltip("One of them, switched off.")]
        [SerializeField] DrumGhost _one;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("So many of them come to the end of the fight.")]
        [Min(0)] [SerializeField] int _all = 16;

        [Tooltip("From her last stroke: when the first of them stands up, and when the first of them lets go (s).")]
        [SerializeField] Vector2 _farewell = new Vector2(0.8f, 7.4f);

        /// <summary>One after the other (s).</summary>
        const float RisesAfter = 0.09f, LetsGoAfter = 0.2f, RiseTime = 1.1f;

        static readonly Color Snow = new Color(0.93f, 0.96f, 1f), Shade = new Color(0.62f, 0.72f, 0.9f);

        readonly Dictionary<DrumRank, DrumGhost[]> _rows = new Dictionary<DrumRank, DrumGhost[]>();
        readonly Stack<DrumGhost> _idle = new Stack<DrumGhost>();
        readonly List<DrumRank> _gone = new List<DrumRank>();
        DrumGhost[] _last = new DrumGhost[0];
        bool[] _went = new bool[0];

        /// <summary>The last of them has let go.</summary>
        public bool AllAtRest { get; private set; }

        /// <summary>How many of them are to be seen.</summary>
        public int Shown { get; private set; }

        void Awake() => _one.Hide();

        public void Show(DrumCaptainBrain brain, float floor, float rise, float stride, DustCloud dust, System.Action<DrumRank, int, HitInfo> struck, float deltaTime)
        {
            Shown = 0;
            foreach (DrumRank rank in brain.Ranks)
            {
                if (!_rows.TryGetValue(rank, out DrumGhost[] row))
                {
                    row = new DrumGhost[rank.Count];
                    for (int i = 0; i < row.Length; i++)
                    {
                        int index = i;
                        row[i] = _idle.Count > 0 ? _idle.Pop() : Instantiate(_one, transform);
                        row[i].Show(hit => struck(rank, index, hit));
                    }

                    _rows.Add(rank, row);
                }

                float up = 1f - Mathf.Clamp01((float)(rank.First - brain.Clock.Beats) / Mathf.Max(0.1f, rise));
                var way = new Vector3(rank.Way.x, 0f, rank.Way.y);
                for (int i = 0; i < row.Length; i++)
                {
                    if (row[i] == null)
                    {
                        continue;
                    }

                    Vector3 at = Place(rank, i, floor);
                    if (!rank.Stands(i))
                    {
                        Burst(row[i], at, way, dust);
                        row[i] = null;
                        continue;
                    }

                    Shown++;
                    row[i].Pose(at, way, up, rank.Steps ? Mathf.Repeat(rank.Gone / stride, 1f) : -1f, deltaTime);
                    if (up < 1f && Random.value < deltaTime * 14f || rank.Steps && Random.value < deltaTime * 9f)
                    {
                        dust.Scuff(at, 0.4f, 1, 0.34f);
                    }
                }
            }

            _gone.Clear();
            foreach (DrumRank rank in _rows.Keys)
            {
                bool there = false;
                foreach (DrumRank one in brain.Ranks)
                {
                    there |= one == rank;
                }

                if (!there)
                {
                    _gone.Add(rank);
                }
            }

            foreach (DrumRank rank in _gone)
            {
                for (int i = 0; i < rank.Count; i++)
                {
                    if (_rows[rank][i] != null)
                    {
                        Burst(_rows[rank][i], Place(rank, i, floor), Vector3.zero, dust);
                    }
                }

                _rows.Remove(rank);
            }
        }

        /// <summary>The end: they stand round her ground and look at her, and when her drum is still they are snow again, one after the other.</summary>
        /// <param name="since">Her last stroke (s).</param>
        public void Farewell(Vector3 middle, float radius, Vector3 her, float since, DustCloud dust, float deltaTime)
        {
            if (AllAtRest)
            {
                return;
            }

            if (_last.Length == 0)
            {
                _last = new DrumGhost[_all];
                _went = new bool[_all];
            }

            bool any = false;
            for (int i = 0; i < _all; i++)
            {
                // From the middle outwards, left and right in turn; the pass between the two first ones stays free.
                float side = i % 2 == 0 ? 1f : -1f, angle = side * (22f + i / 2 * (92f / Mathf.Max(1, _all / 2 - 1)));
                Vector3 at = middle + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (radius - 1f);
                float up = (since - _farewell.x - i * RisesAfter) / RiseTime;
                any |= !_went[i];
                if (_went[i] || up <= 0f)
                {
                    continue;
                }

                if (_last[i] == null)
                {
                    _last[i] = _idle.Count > 0 ? _idle.Pop() : Instantiate(_one, transform);
                    _last[i].Show(null);
                    dust.Scuff(at, 0.5f, 5, 0.4f);
                }

                Vector3 way = her - at;
                way.y = 0f;
                if (since > _farewell.y + i * LetsGoAfter)
                {
                    _went[i] = true;
                    Burst(_last[i], at, Vector3.zero, dust);
                    _last[i] = null;
                    continue;
                }

                _last[i].Pose(at, way.normalized, Mathf.Clamp01(up), -1f, deltaTime);
            }

            AllAtRest = !any;
        }

        static Vector3 Place(DrumRank rank, int index, float floor)
        {
            Vector2 at = rank.At(index);
            return new Vector3(at.x, floor, at.y);
        }

        /// <summary>It is snow again.</summary>
        void Burst(DrumGhost ghost, Vector3 at, Vector3 way, DustCloud dust)
        {
            ghost.Hide();
            _idle.Push(ghost);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.1f, (Vector3.up + way * 0.6f).normalized, Snow, Shade, 12, 4.5f, 0.2f);
            dust.Scuff(at + Vector3.up * 0.8f, 0.5f, 4, 0.55f);
        }
    }
}
