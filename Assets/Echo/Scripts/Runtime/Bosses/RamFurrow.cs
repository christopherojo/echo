using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The snow the Clockhorn Ram throws up to both sides as it runs, in the last part of its fight, engine-free. It flies out from
    /// the line behind it and comes to rest: whoever stands close beside that line has to jump it, be further off, or have a wall in between.
    /// </summary>
    public sealed class RamFurrow
    {
        /// <summary>It slows down as fast as the puffs that show it (1/s).</summary>
        public const float Drag = 6f;

        /// <summary>So long after it was thrown it has come to rest (s), and so thick is its front (m).</summary>
        const float Lasts = 0.5f, Thick = 0.4f, Ahead = 0.15f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly HashSet<int> _struck = new HashSet<int>();
        Vector2 _from;
        Vector2 _way;
        float _length;
        float _over;
        bool _grows;

        public RamFurrow(RamConfig config, RamCourt court)
        {
            _config = config;
            _court = court;
        }

        /// <summary>Snow is on its way.</summary>
        public bool Flies { get; private set; }

        public void Clear() => Flies = _grows = false;

        /// <summary>A run begins here.</summary>
        public void Begin(Vector2 from, Vector2 way)
        {
            _from = from;
            _way = way;
            _length = _over = 0f;
            _struck.Clear();
            Flies = _grows = true;
        }

        /// <summary>It has run so much further.</summary>
        public void Grow(float by) => _length += _grows ? by : 0f;

        /// <summary>The run is over; what is in the air still flies on.</summary>
        public void End() => _grows = false;

        /// <summary>How far from the line the front has got, so long after the ram went by (m).</summary>
        public float Front(float since) => Mathf.Lerp(_config.RunHalfWidth, _config.FurrowWide, 1f - Mathf.Exp(-Drag * since));

        /// <param name="spared">Whom its horns have caught in this run already.</param>
        public void Tick(float dt, float floor, IReadOnlyList<BossTarget> players, HashSet<int> spared, List<RamHit> hits)
        {
            if (!Flies)
            {
                return;
            }

            _over += _grows ? 0f : dt;
            Flies = _over < Lasts;
            var right = new Vector2(_way.y, -_way.x);
            foreach (BossTarget player in players)
            {
                var at = new Vector2(player.Position.x, player.Position.z);
                Vector2 off = at - _from;
                float along = Vector2.Dot(off, _way), aside = Vector2.Dot(off, right), away = Mathf.Abs(aside);
                float since = (_length - along) / _config.RunSpeed + _over;
                if (!player.Alive || along < 0f || along > _length || since > Lasts || player.Position.y - floor > _config.FurrowHeight || spared.Contains(player.Id))
                {
                    continue;
                }

                float front = Front(since);
                if (away > _config.RunHalfWidth && away > front - Thick && away < front + Ahead && !_court.Between(_from + _way * along, at) && _struck.Add(player.Id))
                {
                    hits.Add(new RamHit(player.Id, RamBlow.Furrow, (_way * 0.3f + right * Mathf.Sign(aside)).normalized));
                }
            }
        }
    }
}
