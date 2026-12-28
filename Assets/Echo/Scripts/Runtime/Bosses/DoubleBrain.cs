using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The players' own double, engine-free (docs/design/enemies/old-capital.md). It fights with their attacks: at one of them with the
    /// other's, a few at a time, then it turns its sword over and changes. From two thirds on it plants echoes of what it just did, from
    /// one third on its echo fights beside it, and each goes at one of them with their own moves. Every blow that meets it costs it something:
    /// little while its sword is in front of it, more from behind, all of it while it stands open after an attack. Enough blows on the
    /// sword knock it aside, and that opens it as well. All places are on the floor (x, z).
    /// </summary>
    public sealed partial class DoubleBrain
    {
        readonly DoubleConfig _config;
        readonly DoubleGround _ground;
        readonly System.Random _random;

        /// <summary>For everything but the choice of its attacks.</summary>
        readonly System.Random _dice;
        readonly DoubleHand[] _hands;
        readonly List<DoubleHit> _hits = new List<DoubleHit>();
        readonly List<DoubleEvent> _events = new List<DoubleEvent>();

        /// <summary>So many of them were there at the end of the last tick. What a blow or a parry brings about later is told with the next.</summary>
        int _seen;
        readonly List<DoublePlanted> _planted = new List<DoublePlanted>();
        readonly List<DoubleFighter> _playing = new List<DoubleFighter>();
        readonly DoubleFoe[] _foes = new DoubleFoe[MoveLedger.Players];
        readonly bool[] _here = new bool[MoveLedger.Players];
        readonly Vector2[] _runs = new Vector2[MoveLedger.Players];
        readonly float[] _quiet = new float[MoveLedger.Players];
        float _frozen;
        float _rolls;
        float _baits;
        float _guards;
        float _counters;
        bool _counter;
        float _strain;
        float _rested;
        float _twinStrain;
        Vector2 _recoil;
        int _lessons;
        int _worn;
        int _attacks;
        int _over = -1;
        bool _second;
        bool _split;
        bool _echoedLast;
        bool _stood;
        bool? _pair;
        float _whole;

        /// <param name="shares">For each player what the <see cref="MoveLedger"/> says of them.</param>
        public DoubleBrain(DoubleConfig config, DoubleGround ground, float[][] shares, int seed = 17)
        {
            _config = config;
            _ground = ground;
            _random = new System.Random(seed);
            _dice = new System.Random(seed * 7 + 3);
            // A hand for each who can play; whoever nobody has told it about is taken for one of the others.
            var all = new float[MoveLedger.Players][];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = shares[i % shares.Length];
            }

            _hands = Array.ConvertAll(all, one => new DoubleHand(config, one, _random));
            Memory = new DoubleMemory(config, all);
            Reset();
        }

        public DoubleMemory Memory { get; }

        /// <summary>How many attacks it strings together (N351). Without <see cref="BossChain.Set()"/> each one stands alone.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>
        /// How often it does what isn't simply an attack, against its config's chances: it parries a heavy blow, waits in its stance for
        /// anybody, holds a blow back after a roll, leaves several echoes, sends one after somebody. 0: never.
        /// </summary>
        public float Tricks { get; set; }

        /// <summary>Alone it doesn't hold back either while an echo of it strikes.</summary>
        public bool Relentless { get; set; }
        public DoubleFighter Body { get; } = new DoubleFighter(isBody: true);

        /// <summary>Its echo in the last part; <see cref="DoubleAct.Away"/> while there is none.</summary>
        public DoubleFighter Twin { get; } = new DoubleFighter(isBody: false);

        /// <summary>Echoes that wait, and those that play.</summary>
        public IReadOnlyList<DoublePlanted> Planted => _planted;
        public IReadOnlyList<DoubleFighter> Playing => _playing;

        /// <summary>What happened in the last tick.</summary>
        public IReadOnlyList<DoubleEvent> Events => _events;
        public float Health { get; private set; }
        public float MaxHealth => _whole > 0f ? _whole : Together ? _config.HealthTogether : _config.HealthAlone;

        /// <summary>Another health than its config's, for more fighters than two (<see cref="BossNumbers.Health"/>). 0: the usual one. Set before <see cref="Begin"/>.</summary>
        public float Whole { set => _whole = value; }

        /// <summary>1 to 3.</summary>
        public int Part { get; private set; }

        /// <summary>It is as strong and as quick as against two. Set before <see cref="Begin"/>.</summary>
        public bool Together { get; set; }

        /// <summary>
        /// Two or more are really there. Only then it fights at one of them with the other's attacks, and spares whoever has to help the other up.
        /// Without being told it goes by <see cref="Together"/>.
        /// </summary>
        public bool Pair
        {
            get => _pair ?? Together;
            set => _pair = value;
        }

        /// <summary>How long the wind-up that runs now takes (s), 0 if there is none: a faster clock must not make it too short to see.</summary>
        public float WindUp
        {
            get
            {
                switch (Body.Act)
                {
                    case DoubleAct.Attack:
                        DoubleBlow[] blows = Body.Stroke.AllBlows;
                        int next = Body.Stroke.Next;
                        if (next == 0 && Body.Stroke.ComesFromBehind && Body.Stroke.Time <= blows[0].At)
                        {
                            // As much time as the sign needs, on the fastest clock as well.
                            return BossNumbers.ShortestTell;
                        }

                        return Body.Stroke.Time > blows[next].At ? 0f : blows[next].At - (next > 0 ? blows[next - 1].At : 0f);
                    case DoubleAct.Riposte when Body.Time < Body.Lasts:
                        return Body.Lasts;
                    case DoubleAct.Snap when Body.Time < _config.SnapTime:
                        return _config.SnapTime;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Blows that broke something out of it.</summary>
        public int PiecesLost { get; private set; }

        /// <summary>The fallen player it stands over, or -1.</summary>
        public int StandsOver => Body.Act == DoubleAct.Stance ? _over : -1;
        public bool IsDown => Body.Act == DoubleAct.Down;

        /// <summary>Its breast lies bare: a blow does all it can, wherever it comes from. Also while it kneels between two parts.</summary>
        public bool IsOpen => Body.Act == DoubleAct.Open || Body.Act == DoubleAct.Break;

        /// <summary>How far its sword is from being knocked aside (0: firm, 1: gone).</summary>
        public float Strain => _strain / (Together ? _config.SwordHoldsTogether : _config.SwordHoldsAlone);

        /// <summary>The same for its echo in the last part, before it bursts.</summary>
        public float TwinStrain => _twinStrain / _config.TwinHolds;
        public bool IsFighting => Body.Act != DoubleAct.Away && Body.Act != DoubleAct.Story && Body.Act != DoubleAct.Down;

        public DoubleHand Hand(int player) => _hands[player];

        /// <summary>Everything as it was before the fight.</summary>
        public void Reset()
        {
            Memory.Reset();
            Body.Enter(DoubleAct.Away);
            Twin.Enter(DoubleAct.Away);
            Body.Velocity = Twin.Velocity = Vector2.zero;
            _planted.Clear();
            _playing.Clear();
            _events.Clear();
            _seen = 0;
            _hits.Clear();
            Array.Clear(_quiet, 0, _quiet.Length);
            Health = MaxHealth;
            Part = 1;
            PiecesLost = 0;
            _frozen = _rolls = _baits = _guards = _counters = 0f;
            _strain = _rested = _twinStrain = 0f;
            _recoil = Vector2.zero;
            _counter = false;
            Chain.End();
            Hunter.Enter(DoubleAct.Away);
            Hunter.Velocity = Vector2.zero;
            _hunts = 0f;
            _lessons = Lessons;
            _attacks = _worn = 0;
            _over = -1;
            _second = _split = _echoedLast = _stood = false;
        }

        /// <summary>It stands there as part of a memory and can do nothing yet.</summary>
        public void Stand(Vector2 at, float heading)
        {
            Reset();
            Body.At = at;
            Body.Heading = heading;
            Body.Enter(DoubleAct.Story);
        }

        /// <summary>It becomes solid, and the fight begins.</summary>
        /// <param name="left">What is left of its health (0 to 1): the testing switch lets a lost fight go on.</param>
        public void Begin(float left = 1f)
        {
            Health = MaxHealth * left;
            Part = PartNow;
            for (_worn = Mathf.FloorToInt((1f - left) * _config.WornPieces); PiecesLost < _worn; PiecesLost++)
            {
                Tell(DoubleEventKind.PieceLost, Body);
            }

            Body.Style = Pair ? 1 : 0;
            Body.Target = 0;
            Tell(DoubleEventKind.Woke, Body);
            Body.Left = _random.Next(_config.RoundLeast, _config.RoundMost + 1);
            Go(Body, _config.AgainTime);
        }

        /// <summary>Goes on by one tick, and returns the players it hit.</summary>
        public IReadOnlyList<DoubleHit> Tick(float deltaTime, IReadOnlyList<DoubleFoe> foes)
        {
            _hits.Clear();
            _events.RemoveRange(0, _seen);
            GoOn(deltaTime, foes);
            _seen = _events.Count;
            return _hits;
        }

        void GoOn(float deltaTime, IReadOnlyList<DoubleFoe> foes)
        {
            See(foes, deltaTime);
            if (Body.Act == DoubleAct.Away || Body.Act == DoubleAct.Story || Body.Act == DoubleAct.Down)
            {
                Body.Time += deltaTime;
                Body.Velocity = Vector2.zero;
                return;
            }

            for (int i = 0; i < _quiet.Length; i++)
            {
                _quiet[i] = Alive(i) ? _quiet[i] + deltaTime : 0f;
            }

            _rolls = Mathf.Max(0f, _rolls - deltaTime);
            _baits = Mathf.Max(0f, _baits - deltaTime);
            _guards = Mathf.Max(0f, _guards - deltaTime);
            _counters = Mathf.Max(0f, _counters - deltaTime);
            if (Living == 0)
            {
                // Nobody left to strike at: it stands where it is until somebody resets the fight.
                Body.Velocity = Twin.Velocity = Hunter.Velocity = Vector2.zero;
                return;
            }

            _rested += deltaTime;
            if (_rested > _config.SwordRestsAfter)
            {
                _strain = Mathf.MoveTowards(_strain, 0f, _config.SwordRestsBy * deltaTime);
            }

            Recoil(deltaTime);
            float held = Mathf.Min(_frozen, deltaTime);
            _frozen -= held;
            Act(Body, deltaTime - held);
            if (Twin.Act != DoubleAct.Away)
            {
                Act(Twin, deltaTime);
            }

            TickEchoes(deltaTime);
            Hunt(deltaTime);
        }

        /// <summary>A blow on its sword drives it back a little, unless it is in the middle of something.</summary>
        void Recoil(float dt)
        {
            if (Body.Act != DoubleAct.Stalk && Body.Act != DoubleAct.TurnOver)
            {
                _recoil = Vector2.zero;
                return;
            }

            Vector2 step = _recoil * Mathf.Min(1f, dt / RecoilTime);
            _recoil -= step;
            Body.At = _ground.Inside(Body.At + step);
        }

        void See(IReadOnlyList<DoubleFoe> foes, float dt)
        {
            Array.Clear(_here, 0, _here.Length);
            foreach (DoubleFoe foe in foes)
            {
                // How they run, a little smoothed; a jump from one place to another is no run.
                Vector2 run = dt > 0f ? (foe.At - _foes[foe.Id].At) / dt : Vector2.zero;
                _runs[foe.Id] = Vector2.Lerp(_runs[foe.Id], run.sqrMagnitude < 200f ? run : Vector2.zero, 0.2f);
                _foes[foe.Id] = foe;
                _here[foe.Id] = true;
            }
        }

        bool Alive(int id) => id >= 0 && id < _here.Length && _here[id] && _foes[id].Alive;

        int Living
        {
            get
            {
                int living = 0;
                for (int i = 0; i < _here.Length; i++)
                {
                    living += Alive(i) ? 1 : 0;
                }

                return living;
            }
        }

        /// <summary>Somebody who lies there while the other one still stands, or -1.</summary>
        int Fallen
        {
            get
            {
                for (int i = 0; i < _here.Length; i++)
                {
                    if (_here[i] && !_foes[i].Alive && Living > 0)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        /// <summary>
        /// Their partner: of two the other one, of more whoever comes after them and stands. If nobody else does, somebody who lies there.
        /// </summary>
        int Other(int id)
        {
            int lies = -1;
            for (int i = 1; i < _here.Length; i++)
            {
                int one = (id + i) % _here.Length;
                if (Alive(one))
                {
                    return one;
                }

                lies = lies < 0 && _here[one] ? one : lies;
            }

            return lies >= 0 ? lies : id == 0 ? 1 : 0;
        }

        /// <summary>The first who stands, or 0.</summary>
        int First
        {
            get
            {
                for (int i = 0; i < _here.Length; i++)
                {
                    if (Alive(i))
                    {
                        return i;
                    }
                }

                return 0;
            }
        }

        /// <summary>More than one stands.</summary>
        bool Several => Living > 1;

        float Chance() => (float)_random.NextDouble();

        float Roll() => (float)_dice.NextDouble();

        void Tell(DoubleEventKind kind, DoubleFighter who) => _events.Add(new DoubleEvent(kind, who, who.At));

        // ---- Blows it takes -------------------------------------------------------------------------------------------------

        const float RecoilTime = 0.09f;

        /// <summary>So many openings are longer, unless somebody makes use of one before.</summary>
        const int Lessons = 3;

        /// <summary>A player's blade reached it. It learns from each one, and each one costs it something.</summary>
        /// <param name="step">Which cut of a light combo, from 0.</param>
        /// <param name="from">Where the one who struck stands.</param>
        /// <param name="heavy">A blow that can break a charge.</param>
        /// <param name="still">Hit stop (s).</param>
        /// <param name="now">Any clock that goes on (s).</param>
        /// <param name="echo">A player's planted echo struck: it does the same, but it teaches nothing new.</param>
        public DoubleWound Strike(int player, GuardMove move, int step, float damage, Vector2 from, bool heavy, float still, float now, bool echo = false)
        {
            if (!CanBeReached)
            {
                return new DoubleWound(DoubleTaken.Missed, BlowRead.Ordinary, 0f);
            }

            bool fresh = !echo && Memory.Learn(player, move, step, now);
            BlowRead read = Memory.Read(player, move);
            Vector2 off = from - Body.At;
            bool front = off.sqrMagnitude < 0.01f || Vector2.Angle(off, Body.Forward) < _config.FrontAngle;
            float whole = damage * Memory.Through(player, move);
            if (front && Body.Act == DoubleAct.Stance)
            {
                float chip = whole * _config.GuardShare;
                Hurt(chip);
                if (Body.Act == DoubleAct.Stance)
                {
                    Answer(player, off);
                }

                return new DoubleWound(DoubleTaken.Answered, read, chip);
            }

            if (front && heavy && !echo && Counters(move))
            {
                // Its sword was there after all, and its own blow follows at once: a split second to parry that one (N352).
                float chip = whole * _config.GuardShare;
                Hurt(chip);
                if (Body.Act == DoubleAct.Stalk || Body.Act == DoubleAct.TurnOver)
                {
                    _counters = _config.CounterEvery;
                    Answer(player, off, counter: true);
                }

                return new DoubleWound(DoubleTaken.Answered, read, chip);
            }

            bool breaks = heavy && Body.Act == DoubleAct.Attack && Body.Stroke.CanBeBroken;
            if (front && !IsOpen && !breaks)
            {
                return OnTheSword(whole, off, heavy, read);
            }

            float dealt = whole * (IsOpen || breaks ? 1f : _config.BackShare);
            _lessons = IsOpen ? 0 : _lessons;
            _frozen = Mathf.Max(_frozen, still);
            if (breaks)
            {
                Tell(DoubleEventKind.ChargeBroken, Body);
                Open(Body, _config.BrokenOpen, knocked: true);
            }

            Hurt(dealt);
            if (fresh && read == BlowRead.Unknown && !IsDown)
            {
                PiecesLost++;
                Tell(DoubleEventKind.PieceLost, Body);
            }

            // Whoever rolls out of everything has taught it to slip away before the last blow of a combo. Not while it stands open: open is open.
            if (!echo && !IsOpen && move == GuardMove.LightCombo && step == 1 && CanBeReached && _hands[Body.Style].Habit == GuardMove.Roll && _rolls <= 0f)
            {
                Slip(off);
            }

            return new DoubleWound(breaks ? DoubleTaken.BrokeCharge : DoubleTaken.Cut, read, dealt);
        }

        /// <summary>Whether it parries this one. Only blows after which one can parry again in time.</summary>
        bool Counters(GuardMove move) => _counters <= 0f && (Body.Act == DoubleAct.Stalk || Body.Act == DoubleAct.TurnOver)
            && (move == GuardMove.Heavy || move == GuardMove.ChargedHeavy) && Roll() < _config.CounterChance * Tricks;

        /// <summary>Its sword is in the way: a little goes through, it is driven back, and at last the sword is knocked aside.</summary>
        DoubleWound OnTheSword(float whole, Vector2 off, bool heavy, BlowRead read)
        {
            float dealt = whole * _config.GuardShare;
            _recoil = off.sqrMagnitude > 0.01f ? -off.normalized * (_config.Recoil * (heavy ? 1.5f : 1f)) : Vector2.zero;
            _strain += whole * (heavy ? _config.HeavyStrain : 1f);
            _rested = 0f;
            Hurt(dealt);
            if (Strain < 1f || !IsFighting || IsOpen)
            {
                return new DoubleWound(DoubleTaken.Guarded, read, dealt);
            }

            _strain = 0f;
            _second = false;
            Tell(DoubleEventKind.GuardBroken, Body);
            Open(Body, _config.KnockedOpen, knocked: true);
            return new DoubleWound(DoubleTaken.BrokeGuard, read, dealt);
        }

        /// <summary>
        /// A player's blade reached one of its echoes. One that only repeats a stroke bursts. The one that fights beside it is a part of it:
        /// the blow costs it health, and after enough of them that echo bursts too and leaves it open.
        /// </summary>
        public DoubleWound StrikeEcho(DoubleFighter who, int player, GuardMove move, int step, float damage, float now, bool echo = false)
        {
            if (who == Hunter)
            {
                return PushHunter(player, move != GuardMove.LightCombo);
            }

            if (who != Twin && _playing.Remove(who))
            {
                Tell(DoubleEventKind.EchoBurst, who);
                return new DoubleWound(DoubleTaken.Cut, BlowRead.Ordinary, 0f);
            }

            if (who != Twin || Twin.Act == DoubleAct.Away || !IsFighting)
            {
                return new DoubleWound(DoubleTaken.Missed, BlowRead.Ordinary, 0f);
            }

            if (!echo)
            {
                Memory.Learn(player, move, step, now);
            }

            BlowRead read = Memory.Read(player, move);
            float whole = damage * Memory.Through(player, move), dealt = whole * _config.TwinShare;
            _twinStrain += whole;
            bool bursts = TwinStrain >= 1f;
            Hurt(dealt);
            if (bursts && !IsDown)
            {
                Tell(DoubleEventKind.EchoBurst, Twin);
                Twin.Enter(DoubleAct.Away);
                _split = _second = false;
                Open(Body, _config.TwinBurstOpen, knocked: true);
            }

            return new DoubleWound(DoubleTaken.Cut, read, dealt);
        }

        /// <summary>False while it is in the air, rolls away or isn't there at all.</summary>
        public bool CanBeReached => IsFighting && Body.Height < 1.3f && !(Body.Act == DoubleAct.Slip && Body.Time > _config.LeanTime);

        void Hurt(float damage)
        {
            Health = Mathf.Max(0f, Health - BossNumbers.Taken(damage));
            if (Health <= 0f)
            {
                Fall();
                return;
            }

            // It wears down where one can see it: at each of these steps something breaks off.
            for (int gone = Mathf.FloorToInt((1f - Health / MaxHealth) * _config.WornPieces); _worn < gone; _worn++)
            {
                PiecesLost++;
                Tell(DoubleEventKind.PieceLost, Body);
            }

            int part = PartNow;
            if (part > Part)
            {
                Part = part;
                _planted.Clear();
                Join();
                Recall();
                Chain.End();
                _strain = 0f;
                _second = _split = false;
                Body.Enter(DoubleAct.Break, _config.BreakTime);
                Tell(DoubleEventKind.PartBegan, Body);
            }
        }

        /// <summary>Exactly at the mark the next part has begun, whatever the rounding (it may start there again: <see cref="Begin"/>).</summary>
        int PartNow => Health > MaxHealth * _config.SecondPart + 0.01f ? 1 : Health > MaxHealth * _config.ThirdPart + 0.01f ? 2 : 3;

        void Fall()
        {
            _planted.Clear();
            _playing.Clear();
            Join();
            Recall();
            Chain.End();
            Body.Enter(DoubleAct.Down);
            Body.Velocity = Vector2.zero;
            Tell(DoubleEventKind.Fell, Body);
        }

        // ---- Its blows ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// A player caught one of its blows on the blade. Only the third cut, the heavy, the lunge and the blow after a parry of its own open
        /// it. The echo that hunts goes home with any.
        /// </summary>
        public void Parried(in DoubleHit hit)
        {
            Tell(DoubleEventKind.Parried, hit.By);
            if (hit.By == Hunter)
            {
                if (Hunter.Act == DoubleAct.Attack)
                {
                    SendHome(caught: true);
                }

                return;
            }

            if (hit.Act == DoubleAct.Riposte && _counter && Body.Act == DoubleAct.Riposte)
            {
                Open(Body, _config.CounterOpen, knocked: true);
                return;
            }

            bool opens = hit.Stroke != null && hit.Stroke.AllBlows[hit.Blow].Opens;
            if (!opens)
            {
                // That one blow did nothing, and it goes on: with the next cut, the next attack, or it opens by itself.
                return;
            }

            if (hit.By != Body)
            {
                // An echo can only be brought to an end.
                if (hit.By == Twin && Twin.Stroke == hit.Stroke)
                {
                    Twin.Left = 0;
                    Rest(Twin);
                }

                return;
            }

            if (Body.Act == DoubleAct.Attack && Body.Stroke == hit.Stroke)
            {
                _second = false;
                Open(Body, hit.Stroke.Move == GuardMove.LightCombo ? _config.ThirdParriedOpen : _config.For(hit.Stroke.Move).Open + _config.ParriedMore);
            }
        }

        /// <summary>
        /// Seconds until a blow that can be parried reaches somebody at <paramref name="at"/>, or 0: for the glint on its blade.
        /// </summary>
        public float TimeToBlow(DoubleFighter who, Vector2 at)
        {
            Vector2 off = at - who.At;
            switch (who.Act)
            {
                case DoubleAct.Attack:
                    DoubleBlow blow = who.Stroke.AllBlows[who.Stroke.Next];
                    float reach = blow.Reach + (who.Stroke.Move == GuardMove.LightCombo ? 1.2f : 0.6f);
                    return blow.Parryable && off.magnitude < reach ? Mathf.Max(0f, blow.At - who.Stroke.Time) : 0f;
                case DoubleAct.Riposte:
                    return off.magnitude < _config.RiposteReach + 0.3f ? Mathf.Max(0f, who.Lasts - who.Time) : 0f;
                case DoubleAct.Snap:
                    return off.magnitude < _config.SnapReach + 0.3f ? Mathf.Max(0f, _config.SnapTime - who.Time) : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// The same for a blow that no parry holds: the charged heavy and the leap. Wherever it can still carry itself to is near enough.
        /// Of these two only one is ever more than 0.
        /// </summary>
        public float TimeToHeavy(DoubleFighter who, Vector2 at)
        {
            if (who.Act != DoubleAct.Attack)
            {
                return 0f;
            }

            DoubleBlow blow = who.Stroke.AllBlows[who.Stroke.Next];
            return !blow.Parryable && (at - who.At).magnitude < blow.Reach + _config.For(who.Stroke.Move).Travel ? Mathf.Max(0f, blow.At - who.Stroke.Time) : 0f;
        }
    }
}
