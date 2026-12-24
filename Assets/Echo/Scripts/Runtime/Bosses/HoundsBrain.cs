using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the two do together.</summary>
    public enum HoundsFigure
    {
        /// <summary>Not here yet, or asleep until the party comes back.</summary>
        Away,

        /// <summary>They leap in, run once round the party and lie down before it.</summary>
        Arrive,

        /// <summary>They lie, and get up when somebody takes a step.</summary>
        Lie,

        /// <summary>Round the party, one on each side.</summary>
        Prowl,
        Cross,
        Herd,
        Vault,
        Tug,

        /// <summary>What an attack leaves behind: one is open, and the other comes for whoever strikes it.</summary>
        After,

        /// <summary>One is down and the other gets it up again.</summary>
        Watch,
        Howl,

        /// <summary>Both were down at once. They go home.</summary>
        Won,
    }

    public enum HoundBlow
    {
        /// <summary>Run over, in the ring.</summary>
        Ring,
        Bite,
        Landing,
        Pounce,
        Grab,
        Drag,
        Fling,
    }

    /// <summary>A player caught by one of them.</summary>
    public readonly struct HoundHit
    {
        public readonly int Id;
        public readonly int Dog;
        public readonly HoundBlow Blow;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        public HoundHit(int id, int dog, HoundBlow blow, Vector2 push)
        {
            Id = id;
            Dog = dog;
            Blow = blow;
            Push = push;
        }
    }

    public enum HoundEventKind
    {
        /// <summary>It came down on its feet, from the arch, off the other's back or out of a spring.</summary>
        Landed,

        /// <summary>It makes ready, so that it can be heard.</summary>
        Growled,
        Started,
        Snapped,
        Leapt,
        Skidded,
        Reeled,
        Fell,
        Woke,
        Howled,

        /// <summary>The light begins to turn.</summary>
        LightTurned,
        TookHold,
        LetGo,

        /// <summary>Both were down at once.</summary>
        Won,

        /// <summary>Both lie under the tree.</summary>
        Home,
    }

    public readonly struct HoundEvent
    {
        public readonly HoundEventKind Kind;
        public readonly int Dog;
        public readonly Vector2 At;

        public HoundEvent(HoundEventKind kind, int dog, Vector2 at)
        {
            Kind = kind;
            Dog = dog;
            At = at;
        }
    }

    /// <summary>Which of the two is solid.</summary>
    public enum HoundLight
    {
        /// <summary>The morning that never ends: both.</summary>
        Both,

        /// <summary>Dusk alone.</summary>
        Night,

        /// <summary>Dawn alone.</summary>
        Morning,
    }

    /// <summary>
    /// The timing, movement and decisions of the two Hounds, engine-free. They fight as a pair: each attack takes both of them, and
    /// after it at most one is open while the other comes from behind for whoever strikes it. When one goes down the other gets it up
    /// again, so both have to be down at once. Twice they howl, and for a while only one of them is solid in each light.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        public const int Dawn = 0, Dusk = 1;

        readonly HoundsConfig _config;
        readonly Vector2 _middle;
        readonly float _radius;
        readonly Hound[] _dogs;
        readonly List<HoundHit> _hits = new List<HoundHit>();
        readonly List<HoundEvent> _events = new List<HoundEvent>();
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();
        readonly int[] _done = new int[System.Enum.GetValues(typeof(HoundsFigure)).Length];
        IReadOnlyList<BossTarget> _players = System.Array.Empty<BossTarget>();
        HoundsConfig.Turn[] _turns = System.Array.Empty<HoundsConfig.Turn>();
        int _turn;
        float _turnLeft;
        int _howls;

        public HoundsBrain(HoundsConfig config, Vector2 middle, float radius)
        {
            _config = config;
            _middle = middle;
            _radius = radius;
            _dogs = new[] { new Hound(config, Dawn), new Hound(config, Dusk) };
            Reset(there: false);
        }

        public HoundsFigure Figure { get; private set; }
        public float FigureTime { get; private set; }
        public Hound Dog(int index) => _dogs[index];
        public IReadOnlyList<HoundEvent> Events => _events;
        public bool Together { get; set; }
        public bool IsWon => Figure == HoundsFigure.Won;

        /// <summary>Both lie under the tree.</summary>
        public bool IsHome { get; private set; }

        /// <summary>What the light turns to, or is.</summary>
        public HoundLight Light { get; private set; }

        /// <summary>How much night it is, and how much of the golden morning (0 to 1).</summary>
        public float Night { get; private set; }
        public float Morning { get; private set; }

        /// <summary>Whom they are after.</summary>
        public int TargetId { get; private set; } = -1;

        /// <summary>How often they have done it, for tests and tuning.</summary>
        public int Times(HoundsFigure figure) => _done[(int)figure];
        public int Howls => _howls;

        /// <summary>Whom one of them drags along, or -1.</summary>
        public int Held { get; private set; } = -1;
        public int Shakes { get; private set; }

        /// <summary>How far the fallen one has woken (0 to 1); 0 when none is down.</summary>
        public float Waking => Fallen == null ? 0f : Mathf.Clamp01(Fallen.Woken / WakeTime);

        public Hound Fallen => _dogs[Dawn].IsDown ? _dogs[Dawn] : _dogs[Dusk].IsDown ? _dogs[Dusk] : null;
        public Hound Other(Hound dog) => _dogs[1 - dog.Index];
        float WakeTime => Together ? _config.WakeTime : _config.WakeTimeAlone;

        /// <summary>What is left of both together (0 to 1).</summary>
        public float Share => (_dogs[Dawn].Health + _dogs[Dusk].Health) / (_dogs[Dawn].Strength + _dogs[Dusk].Strength);

        // ---- Beginning and end ----------------------------------------------------------------------------------------------

        /// <summary>From where they leap in: x, z, and how high.</summary>
        public Vector3[] Perches { get; set; } = { new Vector3(-6f, 16f, 5f), new Vector3(1f, 18f, 5f) };

        /// <summary>The place under the tree they go to in the end, and the way they lie there.</summary>
        public Vector2 Home { get; set; }
        public float HomeHeading { get; set; }

        /// <param name="there">They already lie in the court: the party has been here before.</param>
        public void Reset(bool there)
        {
            _hits.Clear();
            _events.Clear();
            _lastSeen.Clear();
            _going.Clear();
            _bumped.Clear();
            System.Array.Clear(_done, 0, _done.Length);
            _howls = _turn = _next = 0;
            _turns = System.Array.Empty<HoundsConfig.Turn>();
            Light = HoundLight.Both;
            Night = Morning = 0f;
            Held = -1;
            Shakes = 0;
            IsHome = false;
            TargetId = -1;
            foreach (Hound dog in _dogs)
            {
                dog.Do(there ? HoundAct.Lie : HoundAct.Away);
                dog.Position = _middle + new Vector2(dog.Index == Dawn ? -2.2f : 2.2f, 3f);
                dog.Heading = 180f;
                dog.Speed = 0f;
                dog.Low = false;
                dog.Solid = true;
                dog.Strength = dog.Health = _config.Strength(Together);
                dog.Steady = dog.Still = dog.OpenTaken = 0f;
                dog.Woken = dog.SetBack = 0f;
                dog.Falls = 0;
            }

            Enter(HoundsFigure.Away);
        }

        /// <summary>The party has come. The second time they are already there and get up at once.</summary>
        public void Begin(bool again)
        {
            Reset(there: again);
            if (again)
            {
                foreach (Hound dog in _dogs)
                {
                    dog.Do(HoundAct.Rise);
                }
            }

            Enter(again ? HoundsFigure.Prowl : HoundsFigure.Arrive);
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>One step. The players it returns are caught.</summary>
        public IReadOnlyList<HoundHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _players = players;
            if (Figure == HoundsFigure.Away || dt <= 0f)
            {
                return _hits;
            }

            See(dt);
            FigureTime += dt;
            foreach (Hound dog in _dogs)
            {
                float held = Mathf.Min(dog.Still, dt);
                dog.Still -= held;
                dog.Age(dt - held);
                TickAct(dog, dt - held);
            }

            TickFallen(dt);
            TickLight(dt);
            TickFigure(dt);
            KeepApart(dt);
            return _hits;
        }

        void See(float dt)
        {
            foreach (BossTarget player in _players)
            {
                Vector2 at = Flat(player);
                Vector2 speed = _lastSeen.TryGetValue(player.Id, out Vector2 last) ? Vector2.ClampMagnitude((at - last) / dt, 9f) : Vector2.zero;
                _going[player.Id] = _going.TryGetValue(player.Id, out Vector2 before) ? Vector2.Lerp(before, speed, 1f - Mathf.Exp(-10f * dt)) : Vector2.zero;
                _lastSeen[player.Id] = at;
            }
        }

        /// <summary>The share of its strength it wakes with: less each time.</summary>
        public float WakesWith(Hound dog) => Mathf.Max(_config.WakeLeast, _config.WakeStrength - _config.WakeLess * (dog.Falls - 1));

        /// <summary>The fallen one wakes, faster with the other beside it.</summary>
        void TickFallen(float dt)
        {
            Hound fallen = Fallen;
            if (fallen == null || IsWon)
            {
                return;
            }

            Hound other = Other(fallen);
            bool watched = (other.Act == HoundAct.Nudge || other.Act == HoundAct.Guard) && (other.Position - fallen.Position).magnitude < 3f;
            fallen.Woken += dt * (watched ? 1f : _config.UnwatchedPace);
            if (fallen.Woken >= WakeTime && fallen.Time > Hound.DownTime)
            {
                fallen.Health = fallen.Strength * WakesWith(fallen);
                fallen.Do(HoundAct.Wake);
                Say(HoundEventKind.Woke, fallen);
            }
        }

        void TickLight(float dt)
        {
            Night = Mathf.MoveTowards(Night, Light == HoundLight.Night ? 1f : 0f, dt / _config.TurnTime);
            Morning = Mathf.MoveTowards(Morning, Light == HoundLight.Morning ? 1f : 0f, dt / _config.TurnTime);
            _dogs[Dawn].Solid = Night < 0.5f;
            _dogs[Dusk].Solid = Morning < 0.5f;
            if (_turn < _turns.Length && Figure != HoundsFigure.Howl)
            {
                _turnLeft -= dt;
            }
        }

        /// <summary>Between two attacks only, so that nobody turns solid in the middle of one.</summary>
        void MindTheLight()
        {
            if (_turn < _turns.Length && _turnLeft <= 0f)
            {
                _turn++;
                TurnTheLight();
            }
        }

        void TurnTheLight()
        {
            bool more = _turn < _turns.Length;
            HoundLight next = !more ? HoundLight.Both : _turns[_turn].Night ? HoundLight.Night : HoundLight.Morning;
            _turnLeft = more ? _turns[_turn].Time : 0f;
            if (next != Light)
            {
                Light = next;
                _events.Add(new HoundEvent(HoundEventKind.LightTurned, next == HoundLight.Morning ? Dawn : Dusk, _middle));
            }
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        /// <summary>The share of a blow's damage that gets through to the light in its ribs.</summary>
        /// <param name="blow">The way the blade goes (x, z).</param>
        /// <param name="fromAbove">A plunging smash. It meets the blades on its back, unless it lies on its side.</param>
        public float ShareOf(int index, Vector2 blow, bool fromAbove)
        {
            Hound dog = _dogs[index];
            if (!dog.IsLit || IsWon)
            {
                return 0f;
            }

            if (dog.IsDown)
            {
                return 1f;
            }

            bool aside = blow.sqrMagnitude > 1e-6f && Mathf.Abs(Vector2.Dot(blow.normalized, dog.Right)) >= Mathf.Cos(_config.RibsAngle * Mathf.Deg2Rad);
            return fromAbove || !aside ? 0f : dog.IsOpen ? _config.OpenShare : _config.RibsShare;
        }

        /// <summary>A blade got through. <paramref name="damage"/> is what is left of it.</summary>
        public void Hurt(int index, float damage)
        {
            Hound dog = _dogs[index];
            if (IsWon || damage <= 0f)
            {
                return;
            }

            if (dog.IsDown)
            {
                float back = Mathf.Min(_config.SetBack * damage / 10f, _config.SetBackMost - dog.SetBack);
                back = Mathf.Min(back, dog.Woken);
                dog.SetBack += back;
                dog.Woken -= back;
                return;
            }

            bool open = dog.IsOpen;
            dog.Health = Mathf.Max(0f, dog.Health - damage);
            dog.Stung += damage;
            if (dog.Health <= 0f)
            {
                Fall(dog);
            }
            else if (dog.Act == HoundAct.Tug)
            {
                // Struck in the flank it opens its jaws.
                Release();
                Reel(dog, _config.StopOpen);
            }
            else if (open)
            {
                dog.OpenTaken += damage;
                if (dog.OpenTaken >= _config.OpenLimit)
                {
                    // Enough: it springs up and is off.
                    dog.Do(HoundAct.Go);
                    dog.Steady = _config.SteadyTime;
                }
            }
            else if (dog.Stung >= _config.StopDamage && dog.Steady <= 0f && CanBeStopped(dog.Act))
            {
                Reel(dog, _config.StopOpen);
            }
        }

        static bool CanBeStopped(HoundAct act) =>
            act == HoundAct.Stare || act == HoundAct.Creep || act == HoundAct.Nudge || act == HoundAct.Guard || act == HoundAct.Flat || act == HoundAct.Flatten;

        /// <summary>A player parried it.</summary>
        public void Parried(int index)
        {
            if (!_dogs[index].IsDown && !IsWon)
            {
                Reel(_dogs[index], _config.ReelOpen);
            }
        }

        void Reel(Hound dog, float open)
        {
            dog.Do(HoundAct.Reel, open);
            dog.Speed = Mathf.Min(dog.Speed, 4f);
            dog.Way = dog.Forward;
            dog.Steady = open + _config.SteadyTime;
            Say(HoundEventKind.Reeled, dog);
        }

        void Fall(Hound dog)
        {
            if (dog.Act == HoundAct.Tug)
            {
                Release();
            }

            dog.Do(HoundAct.Down);
            dog.Way = dog.Forward;
            dog.Woken = dog.SetBack = 0f;
            dog.Falls++;
            Say(HoundEventKind.Fell, dog);

            // Whichever is left is called back out of its memory.
            _turns = System.Array.Empty<HoundsConfig.Turn>();
            _turn = 0;
            TurnTheLight();
            if (Other(dog).IsDown)
            {
                _events.Add(new HoundEvent(HoundEventKind.Won, dog.Index, dog.Position));
                Enter(HoundsFigure.Won);
            }
            else
            {
                Enter(HoundsFigure.Watch);
            }
        }

        // ---- What it knows --------------------------------------------------------------------------------------------------

        void Say(HoundEventKind kind, Hound dog) => _events.Add(new HoundEvent(kind, dog.Index, dog.Position));

        static Vector2 Flat(in BossTarget player) => new Vector2(player.Position.x, player.Position.z);

        bool Find(int id, out BossTarget found)
        {
            foreach (BossTarget player in _players)
            {
                if (player.Id == id && player.Alive)
                {
                    found = player;
                    return true;
                }
            }

            found = default;
            return false;
        }

        bool Nearest(Vector2 to, out BossTarget nearest, int but = -1)
        {
            nearest = default;
            float least = float.MaxValue;
            foreach (BossTarget player in _players)
            {
                float far = (Flat(player) - to).sqrMagnitude;
                if (player.Alive && player.Id != but && far < least)
                {
                    least = far;
                    nearest = player;
                }
            }

            return least < float.MaxValue;
        }

        /// <summary>The middle of all who live.</summary>
        Vector2 Party()
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (BossTarget player in _players)
            {
                if (player.Alive)
                {
                    sum += Flat(player);
                    count++;
                }
            }

            return count > 0 ? sum / count : _middle;
        }

        Vector2 Going(int id) => _going.TryGetValue(id, out Vector2 speed) ? speed : Vector2.zero;
        Vector2 Inside(Vector2 at, float fromEdge = 1.3f) => _middle + Vector2.ClampMagnitude(at - _middle, _radius - fromEdge);
        float Room(Vector2 at) => _radius - (at - _middle).magnitude;

        /// <summary>The next stop on a way that goes round something.</summary>
        static Vector2 Round(Vector2 from, Vector2 goal, Vector2 past, float least)
        {
            Vector2 way = goal - from;
            float far = way.magnitude;
            if (far < 0.01f)
            {
                return goal;
            }

            way /= far;
            float along = Vector2.Dot(past - from, way);
            Vector2 off = from + way * Mathf.Clamp(along, 0f, far) - past;
            if (along <= 0f || off.magnitude >= least)
            {
                return goal;
            }

            var side = new Vector2(way.y, -way.x);
            return past + (Vector2.Dot(off, side) >= 0f ? side : -side) * (least * 1.25f);
        }

        /// <summary>Two dogs on their feet don't stand in each other, and neither leaves the court.</summary>
        void KeepApart(float dt)
        {
            const float room = 1.7f;
            Hound a = _dogs[Dawn], b = _dogs[Dusk];
            Vector2 off = b.Position - a.Position;
            float far = off.magnitude;
            bool each = Figure == HoundsFigure.Prowl || Figure == HoundsFigure.After || Figure == HoundsFigure.Cross || Figure == HoundsFigure.Tug || Figure == HoundsFigure.Howl;
            if (each && a.Solid && b.Solid && far < room && a.Height + b.Height < 0.1f && (a.IsFree || b.IsFree))
            {
                Vector2 way = far > 0.01f ? off / far : a.Right;
                float step = Mathf.Min(room - far, 3f * dt) * (a.IsFree && b.IsFree ? 0.5f : 1f);
                a.Position -= a.IsFree ? way * step : Vector2.zero;
                b.Position += b.IsFree ? way * step : Vector2.zero;
            }

            foreach (Hound dog in _dogs)
            {
                if (dog.Act != HoundAct.Arrive && dog.Act != HoundAct.Away && !IsWon)
                {
                    dog.Position = Inside(dog.Position, 0.9f);
                }
            }
        }
    }
}
