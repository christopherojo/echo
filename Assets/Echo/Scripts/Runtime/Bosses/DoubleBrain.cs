using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The players' own double, engine-free (docs/design/enemies/old-capital.md). It fights with their attacks: at one of them with the
    /// other's, a few at a time, then it turns its sword over and changes. From two thirds on it plants echoes of what it just did, from
    /// one third on its echo fights beside it, and each goes at one of them with their own moves. Its sword meets what comes from the front;
    /// it lies open after each attack, and to blows it doesn't know. All places are on the floor (x, z).
    /// </summary>
    public sealed partial class DoubleBrain
    {
        readonly DoubleConfig _config;
        readonly DoubleGround _ground;
        readonly System.Random _random;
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
        int _attacks;
        int _over = -1;
        bool _second;
        bool _split;
        bool _echoedLast;
        bool _stood;

        /// <param name="shares">For each player what the <see cref="MoveLedger"/> says of them.</param>
        public DoubleBrain(DoubleConfig config, DoubleGround ground, float[][] shares, int seed = 17)
        {
            _config = config;
            _ground = ground;
            _random = new System.Random(seed);
            _hands = Array.ConvertAll(shares, one => new DoubleHand(config, one, _random));
            Memory = new DoubleMemory(config, shares);
            Reset();
        }

        public DoubleMemory Memory { get; }
        public DoubleFighter Body { get; } = new DoubleFighter(isBody: true);

        /// <summary>Its echo in the last part; <see cref="DoubleAct.Away"/> while there is none.</summary>
        public DoubleFighter Twin { get; } = new DoubleFighter(isBody: false);

        /// <summary>Echoes that wait, and those that play.</summary>
        public IReadOnlyList<DoublePlanted> Planted => _planted;
        public IReadOnlyList<DoubleFighter> Playing => _playing;

        /// <summary>What happened in the last tick.</summary>
        public IReadOnlyList<DoubleEvent> Events => _events;
        public float Health { get; private set; }
        public float MaxHealth => Together ? _config.HealthTogether : _config.HealthAlone;

        /// <summary>1 to 3.</summary>
        public int Part { get; private set; }

        /// <summary>Two came. Set before <see cref="Begin"/>.</summary>
        public bool Together { get; set; }

        /// <summary>Blows that broke something out of it.</summary>
        public int PiecesLost { get; private set; }

        /// <summary>The fallen player it stands over, or -1.</summary>
        public int StandsOver => Body.Act == DoubleAct.Stance ? _over : -1;
        public bool IsDown => Body.Act == DoubleAct.Down;

        /// <summary>It can be struck wherever a blade comes from.</summary>
        public bool IsOpen => Body.Act == DoubleAct.Open;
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
            _frozen = _rolls = _baits = _guards = 0f;
            _attacks = 0;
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
        public void Begin()
        {
            Health = MaxHealth;
            Body.Style = Together ? 1 : 0;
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
            if (Living == 0)
            {
                // Nobody left to strike at: it stands where it is until somebody resets the fight.
                Body.Velocity = Twin.Velocity = Vector2.zero;
                return;
            }

            float held = Mathf.Min(_frozen, deltaTime);
            _frozen -= held;
            Act(Body, deltaTime - held);
            if (Twin.Act != DoubleAct.Away)
            {
                Act(Twin, deltaTime);
            }

            TickEchoes(deltaTime);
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

        int Other(int id) => MoveLedger.Players - 1 - id;

        float Chance() => (float)_random.NextDouble();

        void Tell(DoubleEventKind kind, DoubleFighter who) => _events.Add(new DoubleEvent(kind, who, who.At));

        // ---- Blows it takes -------------------------------------------------------------------------------------------------

        /// <summary>A player's blade reached it. It learns from each one, whether it did anything or not.</summary>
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
            if (front && Body.Act == DoubleAct.Stance)
            {
                Answer(player, off);
                return new DoubleWound(DoubleTaken.Answered, read, 0f);
            }

            bool breaks = heavy && Body.Act == DoubleAct.Attack && Body.Stroke.CanBeBroken;
            if (front && !IsOpen && !breaks)
            {
                return new DoubleWound(DoubleTaken.Rang, read, 0f);
            }

            float dealt = damage * Memory.Through(player, move) * (IsOpen || breaks ? 1f : _config.BackShare);
            _frozen = Mathf.Max(_frozen, still);
            if (breaks)
            {
                Tell(DoubleEventKind.ChargeBroken, Body);
                Open(Body, _config.BrokenOpen);
            }

            Hurt(dealt);
            if (fresh && read == BlowRead.Unknown && !IsDown)
            {
                PiecesLost++;
                Tell(DoubleEventKind.PieceLost, Body);
            }

            // Whoever rolls out of everything has taught it to slip away before the last blow of a combo.
            if (!echo && move == GuardMove.LightCombo && step == 1 && CanBeReached && _hands[Body.Style].Habit == GuardMove.Roll && _rolls <= 0f)
            {
                Slip(off);
            }

            return new DoubleWound(breaks ? DoubleTaken.BrokeCharge : DoubleTaken.Cut, read, dealt);
        }

        /// <summary>False while it is in the air, rolls away or isn't there at all.</summary>
        public bool CanBeReached => IsFighting && Body.Act != DoubleAct.Break && Body.Height < 1.3f && !(Body.Act == DoubleAct.Slip && Body.Time > _config.LeanTime);

        void Hurt(float damage)
        {
            Health = Mathf.Max(0f, Health - damage);
            if (Health <= 0f)
            {
                Fall();
                return;
            }

            int part = Health > MaxHealth * _config.SecondPart ? 1 : Health > MaxHealth * _config.ThirdPart ? 2 : 3;
            if (part > Part)
            {
                Part = part;
                _planted.Clear();
                Join();
                Body.Enter(DoubleAct.Break, _config.BreakTime);
                Tell(DoubleEventKind.PartBegan, Body);
            }
        }

        void Fall()
        {
            _planted.Clear();
            _playing.Clear();
            Join();
            Body.Enter(DoubleAct.Down);
            Body.Velocity = Vector2.zero;
            Tell(DoubleEventKind.Fell, Body);
        }

        // ---- Its blows ------------------------------------------------------------------------------------------------------

        /// <summary>A player caught one of its blows on the blade.</summary>
        public void Parried(in DoubleHit hit)
        {
            Tell(DoubleEventKind.Parried, hit.By);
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

            switch (hit.Act)
            {
                case DoubleAct.Attack when Body.Stroke == hit.Stroke && hit.Blow == hit.Stroke.AllBlows.Length - 1:
                    _second = false;
                    Open(Body, hit.Stroke.Move == GuardMove.LightCombo ? _config.ThirdParriedOpen : _config.For(hit.Stroke.Move).Open + _config.ParriedMore);
                    break;
                case DoubleAct.Riposte when Body.Act == DoubleAct.Riposte:
                    Open(Body, _config.StanceOpen + _config.ParriedMore);
                    break;
                case DoubleAct.Snap when Body.Act == DoubleAct.Snap:
                    Open(Body, _config.BaitOpen);
                    break;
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
                    return off.magnitude < _config.RiposteReach + 0.3f ? Mathf.Max(0f, _config.RiposteTime - who.Time) : 0f;
                case DoubleAct.Snap:
                    return off.magnitude < _config.SnapReach + 0.3f ? Mathf.Max(0f, _config.SnapTime - who.Time) : 0f;
                default:
                    return 0f;
            }
        }
    }
}
