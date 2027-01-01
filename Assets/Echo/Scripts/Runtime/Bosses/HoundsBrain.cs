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

        /// <summary>One drives its prey, and the other leaps at where they get to.</summary>
        Drive,

        /// <summary>One comes, but only pretends to, and the other comes instead.</summary>
        Feint,

        /// <summary>One holds its prey's eyes, the other comes from the side.</summary>
        Hunt,

        /// <summary>What an attack leaves behind: one is open, and the other comes for whoever strikes it.</summary>
        After,

        /// <summary>One is down and the other gets it up again.</summary>
        Watch,
        Howl,

        /// <summary>Both were down at once. They go home.</summary>
        Won,

        /// <summary>One has gone for a planted echo and is held by it, and the other is alone for a moment.</summary>
        Bait,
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

        /// <summary>One of a chain of quick bites.</summary>
        Snap,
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

        /// <summary>A parry turned one blow of a chain aside. The next one still comes.</summary>
        TurnedAside,
        Fell,
        Woke,
        Howled,

        /// <summary>The light begins to turn.</summary>
        LightTurned,
        TookHold,
        LetGo,

        /// <summary>It bends over the fallen one: its light begins to flow across.</summary>
        Rescues,

        /// <summary>That was broken off by blows.</summary>
        Broken,

        /// <summary>Both were down at once.</summary>
        Won,

        /// <summary>Both lie under the tree.</summary>
        Home,

        /// <summary>It has seen a planted echo there and goes for it; and then its teeth are in it.</summary>
        Lured,
        Fooled,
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
    /// The timing, movement and decisions of the two Hounds, engine-free. They fight as a pair: after an attack at most one is open while
    /// the other comes from behind for whoever strikes it, and only an open one can be hurt. When one goes down the other gets it up
    /// again, so both have to be down at once. Twice they howl, and for a while only one of them is solid in each light.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        public const int Dawn = 0, Dusk = 1;

        /// <summary>So far a fallen one wakes while the other is kept away from it.</summary>
        const float AlmostAwake = 0.9f;

        readonly HoundsConfig _config;
        readonly Vector2 _middle;
        readonly float _radius;
        readonly Hound[] _dogs;
        readonly List<HoundHit> _hits = new List<HoundHit>();
        readonly List<HoundEvent> _events = new List<HoundEvent>();

        // What a blade brought about since the last step: told with the next one, or nobody would ever hear of it.
        readonly List<HoundEvent> _waiting = new List<HoundEvent>();
        bool _steps;
        readonly Dictionary<int, Vector2> _lastSeen = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> _going = new Dictionary<int, Vector2>();

        // Who drinks, and whom one of them springs at for that; -1 for nobody.
        readonly HashSet<int> _drinking = new HashSet<int>();
        int _thirsty = -1;

        readonly int[] _done = new int[System.Enum.GetValues(typeof(HoundsFigure)).Length];
        IReadOnlyList<BossTarget> _players = System.Array.Empty<BossTarget>();
        HoundsConfig.Turn[] _turns = System.Array.Empty<HoundsConfig.Turn>();
        int _turn;
        float _turnLeft;
        int _howls;
        int _wakes;
        int _breaks;

        /// <summary>It was broken off: it drives whoever is near away before it bends down again.</summary>
        bool _drives;

        /// <param name="seed">How long their rows are.</param>
        public HoundsBrain(HoundsConfig config, Vector2 middle, float radius, int seed = 1)
        {
            _config = config;
            _dice = new System.Random(seed);
            _middle = middle;
            _radius = radius;
            _dogs = new[] { new Hound(config, Dawn), new Hound(config, Dusk) };
            Reset(there: false);
        }

        public HoundsFigure Figure { get; private set; }
        public float FigureTime { get; private set; }
        public Hound Dog(int index) => _dogs[index];
        public IReadOnlyList<HoundEvent> Events => _events;

        /// <summary>They are as strong and as quick as against two.</summary>
        public bool Together { get; set; }

        /// <summary>There is only one player, whatever they are made for: what takes a second pair of hands is left as it is for one.</summary>
        public bool Alone { get; set; }
        bool Pair => Together && !Alone;

        /// <summary>What each of them can take; 0: as the config says.</summary>
        public float FullStrength { get; set; }

        /// <summary>The share of the usual pause between two attacks.</summary>
        public float Rest { get; set; } = 1f;

        /// <summary>The fight was won long ago, and both lie at home under their tree.</summary>
        public void RestAtHome()
        {
            Reset(there: false);
            Enter(HoundsFigure.Won);
            foreach (Hound dog in _dogs)
            {
                LieDownAtHome(dog);
            }

            IsHome = true;
        }

        /// <summary>Dusk lies across Dawn's neck: its place is measured from hers.</summary>
        void LieDownAtHome(Hound dog)
        {
            Vector2 ahead = Hound.Way2(HomeHeading), right = new Vector2(ahead.y, -ahead.x);
            dog.Do(HoundAct.Rest);
            dog.Position = dog.Index == Dawn ? Home : Home + (right * 0.6f - ahead * 0.06f) * _config.Size;
            dog.Heading = HomeHeading;
        }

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

        /// <summary>The one that is just giving the fallen one of its light, or null. It can be broken off.</summary>
        public Hound Rescuer
        {
            get
            {
                Hound fallen = Fallen;
                Hound other = fallen != null && !IsWon ? Other(fallen) : null;
                return other != null && other.Act == HoundAct.Nudge && (other.Position - fallen.Position).magnitude < NudgeFar * _config.Size + 1f ? other : null;
            }
        }

        /// <summary>How often one got the other up again, and how often that was broken off.</summary>
        public int Wakes => _wakes;
        public int Breaks => _breaks;
        public Hound Other(Hound dog) => _dogs[1 - dog.Index];

        // The first time against one player too: what everybody sees shouldn't take long.
        float WakeTime => Pair || _wakes == 0 ? _config.WakeTime : _config.WakeTimeAlone;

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
            _waiting.Clear();
            _lastSeen.Clear();
            _going.Clear();
            _drinking.Clear();
            _thirsty = -1;
            _bumped.Clear();
            System.Array.Clear(_done, 0, _done.Length);
            _howls = _turn = _next = _wakes = _breaks = 0;
            StartRows();
            _drives = false;
            _charges = _springs = 0;
            _spent[0] = _spent[1] = false;
            _bait.Reset();
            Planted = null;
            System.Array.Clear(_moves, 0, _moves.Length);
            _turns = System.Array.Empty<HoundsConfig.Turn>();
            Light = HoundLight.Both;
            Night = Morning = 0f;
            Held = -1;
            Shakes = 0;
            IsHome = false;
            TargetId = -1;
            _hunted.Clear();
            _hunts = 0;
            foreach (Hound dog in _dogs)
            {
                dog.Do(there ? HoundAct.Lie : HoundAct.Away);
                dog.Position = _middle + new Vector2(dog.Index == Dawn ? -2.2f : 2.2f, 3f);
                dog.Heading = 180f;
                dog.Speed = 0f;
                dog.Low = false;
                dog.Solid = true;
                dog.Strength = dog.Health = FullStrength > 0f ? FullStrength : _config.Strength(Together);
                dog.Still = dog.OpenTaken = 0f;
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

        /// <summary>The fight begins with so much of both together: in the light that this calls for, and not in those before it.</summary>
        public void GoOnFrom(float left)
        {
            foreach (Hound dog in _dogs)
            {
                dog.Health = dog.Strength * left;
            }

            int passed = 0;
            foreach (float howl in _config.Howls)
            {
                passed += left <= howl ? 1 : 0;
            }

            _howls = Mathf.Max(0, passed - 1);
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        /// <summary>One step. The players it returns are caught.</summary>
        public IReadOnlyList<HoundHit> Tick(float dt, IReadOnlyList<BossTarget> players)
        {
            _hits.Clear();
            _events.Clear();
            _events.AddRange(_waiting);
            _waiting.Clear();
            _players = players;
            if (Figure == HoundsFigure.Away || dt <= 0f)
            {
                return _hits;
            }

            if (HowlIsDue)
            {
                // Something new begins: nothing more follows the figure under way.
                Chain.End();
            }

            _steps = true;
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
            MindTheEcho(dt);
            TickFigure(dt);
            KeepApart(dt);
            _steps = false;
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
                if (!player.Alive || !player.Drinking)
                {
                    _drinking.Remove(player.Id);
                    _thirsty = _thirsty == player.Id ? -1 : _thirsty;
                }
                else if (_drinking.Add(player.Id) && _dice.NextDouble() < _config.DrinkAnswer)
                {
                    _thirsty = player.Id;
                }
            }
        }

        /// <summary>The share of its strength it wakes with: less each time.</summary>
        public float WakesWith(Hound dog) => Mathf.Max(_config.WakeLeast, _config.WakeStrength - _config.WakeLess * (dog.Falls - 1));

        /// <summary>The fallen one wakes, faster while the other gives it of its light.</summary>
        void TickFallen(float dt)
        {
            Hound fallen = Fallen;
            if (fallen == null || IsWon)
            {
                return;
            }

            bool helped = Rescuer != null;
            fallen.Woken += dt * (helped ? 1f : _config.UnwatchedPace);
            if (!helped)
            {
                // It never gets up by itself.
                fallen.Woken = Mathf.Min(fallen.Woken, WakeTime * AlmostAwake);
            }

            if (fallen.Woken >= WakeTime && fallen.Time > Hound.DownTime)
            {
                fallen.Health = fallen.Strength * WakesWith(fallen);
                fallen.Do(HoundAct.Wake);
                _wakes++;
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
                Say(HoundEventKind.LightTurned, next == HoundLight.Morning ? Dawn : Dusk, _middle);
            }
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        /// <summary>The share of a blow's damage that gets through: none unless it is open.</summary>
        /// <param name="blow">The way the blade goes (x, z).</param>
        /// <param name="fromAbove">A plunging smash. It never reaches the ribs, unless the dog lies on its side.</param>
        public float ShareOf(int index, Vector2 blow, bool fromAbove)
        {
            Hound dog = _dogs[index];
            if (IsWon)
            {
                return 0f;
            }

            if (dog.IsDown)
            {
                return 1f;
            }

            if (!dog.IsOpen)
            {
                return 0f;
            }

            bool aside = blow.sqrMagnitude > 1e-6f && Mathf.Abs(Vector2.Dot(blow.normalized, dog.Right)) >= Mathf.Cos(_config.RibsAngle * Mathf.Deg2Rad);
            return fromAbove ? _config.AboveShare : aside ? _config.OpenShare : _config.ElsewhereShare;
        }

        /// <summary>A blade got through. <paramref name="damage"/> is what is left of it, and so much its strength goes down, if that isn't the same.</summary>
        public void Hurt(int index, float damage, float? takes = null)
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

            // Nobody beats both before one has got the other up again once.
            bool spared = Fallen != null && _wakes == 0;
            float least = spared ? Mathf.Min(dog.Health, dog.Strength * _config.RescueShare) : 0f;
            bool open = dog.IsOpen;
            dog.Health = Mathf.Max(least, dog.Health - (takes ?? damage));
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
            else if (dog.Act == HoundAct.Nudge)
            {
                if (dog.Stung >= _config.Break(Pair) * ManySwords)
                {
                    BreakOff(dog);
                }
            }
            else if (open)
            {
                dog.OpenTaken += damage;
                if (dog.OpenTaken >= _config.Limit(Pair) * Longer * ManySwords)
                {
                    // Enough: it springs up and is off.
                    dog.Do(HoundAct.Go);
                }
            }
        }

        /// <summary>Struck hard enough while it bent over the fallen one: it is thrown back, and its light with it.</summary>
        void BreakOff(Hound dog)
        {
            Hound fallen = Fallen;
            if (fallen != null)
            {
                fallen.Woken = Mathf.Max(0f, fallen.Woken - _config.BreakBack);
            }

            _breaks++;
            _drives = true;
            Say(HoundEventKind.Broken, dog);
            Reel(dog, _config.StopOpen);
        }

        /// <summary>Its next blow already follows: a parry turns this one aside, and only the last one's throws it back.</summary>
        public bool IsMidChain(int index)
        {
            Hound dog = _dogs[index];
            bool more = _chains[index] || dog.Act switch
            {
                HoundAct.Snap => dog.Snaps > 0,
                HoundAct.Pounce => dog.GoesOn,
                HoundAct.Charge => dog.RunsOn,
                HoundAct.Bite => dog.RunsOn,
                _ => false,
            };
            return Hard && more;
        }

        /// <summary>A player parried it.</summary>
        public void Parried(int index)
        {
            if (IsMidChain(index))
            {
                Say(HoundEventKind.TurnedAside, _dogs[index]);
            }
            else if (!_dogs[index].IsDown && !IsWon)
            {
                Reel(_dogs[index], Together ? _config.ReelOpenTogether : _config.ReelOpen);
            }
        }

        /// <summary>
        /// Echoes have worn this one down (N427): it is thrown back as by a parry, out of the middle of a chain too, and away from the fallen
        /// one if it bends over that. False while it can't be: open, down or getting up, in the air, only a memory, and while they come or howl.
        /// </summary>
        public bool StrainOpens(int index)
        {
            Hound dog = _dogs[index];
            if (!dog.Solid || Figure == HoundsFigure.Arrive || Figure == HoundsFigure.Howl || IsWon)
            {
                return false;
            }

            if (dog.Act == HoundAct.Nudge)
            {
                BreakOff(dog);
                return true;
            }

            bool can = !dog.IsOpen && (dog.IsFree || dog.Act switch
            {
                HoundAct.Charge => true,
                HoundAct.Bite => true,
                HoundAct.Snap => true,
                HoundAct.Back => true,
                HoundAct.Grab => true,
                HoundAct.Flatten => true,
                HoundAct.Flat => true,
                HoundAct.Pounce => dog.Time < Hound.PounceUp || dog.Time > Hound.PounceAt + Late,
                _ => false,
            });
            if (can)
            {
                Reel(dog, Together ? _config.ReelOpenTogether : _config.ReelOpen);
            }

            return can;
        }

        void Reel(Hound dog, float open)
        {
            Chain.End();
            _chains[dog.Index] = _returns[dog.Index] = false;
            dog.Do(HoundAct.Reel, open);
            dog.Speed = Mathf.Min(dog.Speed, 4f);
            dog.Way = dog.Forward;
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
                Say(HoundEventKind.Won, dog);
                Enter(HoundsFigure.Won);
            }
            else
            {
                // Whatever the other was in the middle of: it tears itself loose.
                Hound other = Other(dog);
                Release();
                if (other.Act == HoundAct.Flat || other.Act == HoundAct.Flatten)
                {
                    other.Do(HoundAct.GetUp);
                }
                else if (other.IsOpen)
                {
                    other.Do(HoundAct.Go);
                }

                Enter(HoundsFigure.Watch);
            }
        }

        // ---- What it knows --------------------------------------------------------------------------------------------------

        void Say(HoundEventKind kind, Hound dog) => Say(kind, dog.Index, dog.Position);
        void Say(HoundEventKind kind, int dog, Vector2 at) => (_steps ? _events : _waiting).Add(new HoundEvent(kind, dog, at));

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

        /// <summary>Three or four strike at once: an opening bears so much more, or it would be over before the last of them is there.</summary>
        float ManySwords => _players != null && _players.Count > 2 ? _config.ManySwords : 1f;

        /// <summary>
        /// Whoever comes next: of two the other one. Of three and four whoever has been left alone for longest, so that nobody can count on
        /// being the one they forget.
        /// </summary>
        bool NextPrey(Vector2 from, out BossTarget next, int but = -1, int alsoBut = -1)
        {
            if (_players.Count < 3)
            {
                return Nearest(from, out next, but);
            }

            next = default;
            float least = float.MaxValue;
            foreach (BossTarget player in _players)
            {
                float last = _hunted.TryGetValue(player.Id, out int turn) ? turn : 0f;
                float cost = last * 100f + (Flat(player) - from).magnitude;
                if (player.Alive && player.Id != but && player.Id != alsoBut && cost < least)
                {
                    least = cost;
                    next = player;
                }
            }

            return least < float.MaxValue;
        }

        void Hunted(int id) => _hunted[id] = ++_hunts;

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

        /// <summary>Where they will be so much later (s), as they are going now.</summary>
        Vector2 Ahead(in BossTarget player, float time) =>
            Inside(Flat(player) + Vector2.ClampMagnitude(Going(player.Id) * (_config.Lead * Mathf.Max(0f, time)), _config.LeadMost), 0.6f);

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
            float room = 1.6f * _config.Size;
            Hound a = _dogs[Dawn], b = _dogs[Dusk];
            Vector2 off = b.Position - a.Position;
            float far = off.magnitude;
            bool each = Figure == HoundsFigure.Prowl || Figure == HoundsFigure.After || Figure == HoundsFigure.Cross || Figure == HoundsFigure.Tug || Figure == HoundsFigure.Hunt || Figure == HoundsFigure.Howl || Figure == HoundsFigure.Drive || Figure == HoundsFigure.Feint || Figure == HoundsFigure.Bait;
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
