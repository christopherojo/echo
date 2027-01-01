using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum BladeState
    {
        /// <summary>Back on its back, or in pieces.</summary>
        Gone,
        Flies,
        Stands,

        /// <summary>About to leave.</summary>
        Rattles,
        Homes,
    }

    public readonly struct BladeHit
    {
        public readonly int Id;
        public readonly int Blade;
        public readonly Vector2 Push;

        public BladeHit(int id, int blade, Vector2 push)
        {
            Id = id;
            Blade = blade;
            Push = push;
        }
    }

    /// <summary>
    /// The blades the Kiln Pangolin throws, engine-free and seen from above (x, z): they fly out in a fan, stand in the floor for
    /// a while, rattle, and fly home to wherever it is by then, through whoever is in between. A broken one doesn't come home; it has to grow again.
    /// </summary>
    public sealed class PangolinBlades
    {
        /// <summary>For the first part of its way a blade is still overhead (share).</summary>
        const float Overhead = 0.3f;

        /// <summary>One leaves so much later than the one before it (s); quicker when there are more than for two, so that the last leaves no later.</summary>
        const float OneByOne = 0.09f;

        const float Nearest = 3.5f, FromEdge = 0.9f, HomeAt = 1f;
        static readonly float[] Farther = { 0f, 3f, -2f, 1.4f, 4.6f };

        sealed class Blade
        {
            public BladeState State;
            public float Time, Wait, Damage;
            public Vector2 From, To, At, Way;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly PangolinConfig _config;
        readonly RamCourt _court;
        readonly List<Blade> _blades = new List<Blade>();
        readonly List<BladeHit> _hits = new List<BladeHit>();
        readonly List<int> _landed = new List<int>();

        public PangolinBlades(PangolinConfig config, RamCourt court)
        {
            _config = config;
            _court = court;
        }

        public int Count => _blades.Count;
        public BladeState State(int index) => _blades[index].State;
        public Vector2 At(int index) => _blades[index].At;

        /// <summary>Which way it points.</summary>
        public Vector2 Way(int index) => _blades[index].Way;

        /// <summary>Seconds in its state.</summary>
        public float Time(int index) => _blades[index].Time;

        /// <summary>How much of its flight out is behind it.</summary>
        public float Share(int index)
        {
            Blade blade = _blades[index];
            float whole = (blade.To - blade.From).magnitude;
            return whole > 0.01f ? Mathf.Clamp01((blade.At - blade.From).magnitude / whole) : 1f;
        }

        /// <summary>Which came down since the last call of <see cref="Tick"/>.</summary>
        public IReadOnlyList<int> Landed => _landed;

        /// <summary>How many are in pieces and have not grown again.</summary>
        public int Broken { get; private set; }

        /// <summary>One has grown again.</summary>
        public void Regrow() => Broken = Mathf.Max(0, Broken - 1);

        /// <summary>How many are neither home nor broken.</summary>
        public int Out
        {
            get
            {
                int count = 0;
                foreach (Blade blade in _blades)
                {
                    count += blade.State != BladeState.Gone ? 1 : 0;
                }

                return count;
            }
        }

        public void Clear()
        {
            foreach (Blade blade in _blades)
            {
                blade.State = BladeState.Gone;
            }

            Broken = 0;
        }

        /// <summary>A fan of blades for each of these places.</summary>
        public void Throw(Vector2 from, IReadOnlyList<Vector2> aims, int count)
        {
            float apart = OneByOne * Mathf.Min(1f, (float)_config.Blades / count);
            for (int i = 0; i < count; i++)
            {
                int aim = i % aims.Count, each = (count + aims.Count - 1 - aim) / aims.Count, place = i / aims.Count;
                Vector2 off = aims[aim] - from;
                float turn = each > 1 ? Mathf.Lerp(-_config.BladeSpread, _config.BladeSpread, place / (each - 1f)) : 0f;

                // Whoever stands still is hit by the one in the middle; the others lie where one would run to.
                Vector2 way = off.sqrMagnitude > 0.01f ? off.normalized : Vector2.up;
                way = Turned(way, turn);
                float far = Mathf.Max(Nearest, off.magnitude + Farther[(place + 2 * aim + each / 2 * 4) % Farther.Length]);
                if (Mathf.Abs(turn) < 1f)
                {
                    far = Mathf.Max(Nearest, off.magnitude + 0.6f);
                }

                Send(from, from + way * Mathf.Min(far, _court.ToEdge(from, way, FromEdge)), apart);
            }
        }

        /// <summary>Blades that stand there all at once and are about to leave: those its echoes threw.</summary>
        public void Stand(IReadOnlyList<Vector2> spots, Vector2 home)
        {
            foreach (Vector2 spot in spots)
            {
                Send(home, spot, 0f);
                Blade blade = _blades.FindLast(one => one.State == BladeState.Flies);
                blade.At = spot;
                Enter(blade, BladeState.Rattles);
            }
        }

        static Vector2 Turned(Vector2 way, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(way.x * c + way.y * s, way.y * c - way.x * s);
        }

        void Send(Vector2 from, Vector2 to, float apart)
        {
            Blade blade = _blades.Find(one => one.State == BladeState.Gone);
            if (blade == null)
            {
                blade = new Blade();
                _blades.Add(blade);
            }

            blade.State = BladeState.Flies;
            blade.Time = 0f;
            blade.Wait = apart * Out;
            blade.Damage = _config.BladeHealth;
            blade.From = blade.At = from;
            blade.To = to;
            blade.Way = (to - from).sqrMagnitude > 0.0001f ? (to - from).normalized : Vector2.up;
            blade.Struck.Clear();
        }

        /// <summary>A sword struck one. Returns whether it broke.</summary>
        public bool Strike(int index, float damage)
        {
            Blade blade = _blades[index];
            blade.Damage -= damage;
            return blade.State != BladeState.Gone && blade.Damage <= 0f && Break(index);
        }

        public bool Break(int index)
        {
            bool was = _blades[index].State != BladeState.Gone;
            _blades[index].State = BladeState.Gone;
            Broken += was ? 1 : 0;
            return was;
        }

        /// <param name="home">Where the pangolin is now.</param>
        public IReadOnlyList<BladeHit> Tick(float dt, Vector2 home, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _landed.Clear();
            for (int i = 0; i < _blades.Count; i++)
            {
                Blade blade = _blades[i];
                blade.Time += dt;
                switch (blade.State)
                {
                    case BladeState.Flies:
                        Vector2 rest = blade.To - blade.At;
                        float step = _config.BladeSpeed * dt;
                        Vector2 next = rest.magnitude <= step ? blade.To : blade.At + blade.Way * step;
                        if (Share(i) > Overhead)
                        {
                            Catch(i, blade.At, next, 2.2f, players);
                        }

                        blade.At = next;
                        if (next == blade.To)
                        {
                            Enter(blade, BladeState.Stands);
                            _landed.Add(i);
                        }

                        break;
                    case BladeState.Stands when blade.Time >= _config.BladeStands + blade.Wait:
                        Enter(blade, BladeState.Rattles);
                        break;
                    case BladeState.Rattles when blade.Time >= _config.BladeRattles:
                        Enter(blade, BladeState.Homes);
                        blade.Struck.Clear();
                        break;
                    case BladeState.Homes:
                        Vector2 way = home - blade.At;
                        float go = _config.BladeHomeSpeed * dt;
                        if (way.magnitude <= HomeAt + go)
                        {
                            blade.State = BladeState.Gone;
                            break;
                        }

                        blade.Way = way.normalized;
                        Catch(i, blade.At, blade.At + blade.Way * go, _config.BladeHeight, players);
                        blade.At += blade.Way * go;
                        break;
                }
            }

            return _hits;
        }

        static void Enter(Blade blade, BladeState state)
        {
            blade.State = state;
            blade.Time = 0f;
        }

        void Catch(int index, Vector2 from, Vector2 to, float height, IReadOnlyList<BossTarget> players)
        {
            Blade blade = _blades[index];
            foreach (BossTarget player in players)
            {
                var at = new Vector2(player.Position.x, player.Position.z);
                float along = Mathf.Clamp(Vector2.Dot(at - from, blade.Way), 0f, (to - from).magnitude);
                if (player.Alive && player.Position.y < Floor + height && (at - from - blade.Way * along).magnitude < _config.BladeHalfWidth && blade.Struck.Add(player.Id))
                {
                    _hits.Add(new BladeHit(player.Id, index, blade.Way));
                }
            }
        }

        /// <summary>The height of the court's floor, set by the owner.</summary>
        public float Floor { get; set; }
    }
}
