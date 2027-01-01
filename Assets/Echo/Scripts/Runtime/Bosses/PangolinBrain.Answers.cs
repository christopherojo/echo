using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Kiln Pangolin makes of how it is fought: it holds a paw back, ends its claws in two ways, learns to which side somebody
    /// always goes, answers a drink and whoever keeps far off, grows wild when it is bare, and tears itself loose from an opening that
    /// costs it too much. The echoes of the players, though, wear it down until it gives way.
    /// </summary>
    public sealed partial class PangolinBrain
    {
        /// <summary>From its claws it goes straight into its tail at this moment of their clip (s).</summary>
        const float LashAt = 49 / 30f;

        /// <summary>Faster sideways than this somebody gets out of its way (m/s).</summary>
        const float Aside = 3f;

        /// <summary>The end of its clips in which it gets up: from its back, and from sitting (s).</summary>
        const float RollsOver = 0.75f, GetsUp = 0.4f;

        readonly HashSet<int> _drinks = new HashSet<int>();

        /// <summary>To which side each of them went, and how often running: above 0 its right.</summary>
        readonly Dictionary<int, int> _sides = new Dictionary<int, int>();

        /// <summary>Where the clip of its claws is, how long a paw is still held back and which, how many more blows of the left one come, and whether it is being pulled back for one.</summary>
        float _claw, _hold;
        int _heldPaw, _more;
        bool _pulls;

        /// <summary>Its tail comes straight out of its claws.</summary>
        bool _lashes;

        /// <summary>Who drinks and is to have an answer; -1 for nobody.</summary>
        int _thirsty = -1;

        /// <summary>It rolls up only to leap at once; so long until it may again (s).</summary>
        bool _pounces;
        float _pounceRest;

        /// <summary>So much health it lost in this opening; that was too much; it is getting up because of it; it is about to answer.</summary>
        float _opened;
        bool _tears, _torn, _angry;

        /// <summary>It has gone for somebody since it grew wild.</summary>
        bool _raged;

        /// <summary>
        /// Set by the owner as the fight begins: how much it does beyond its plain attacks (<see cref="Session.Difficulty.BossTricks"/>). At 0 it
        /// has no echoes and no answers.
        /// </summary>
        public float Tricks { get; set; }
        bool Clever => Tricks > 0f;

        /// <summary>So many of its blades are broken that it is like a hurt animal: faster, with hardly a rest, and its claws come once more.</summary>
        public bool IsWild => Clever && _blades.Broken >= ToBare * _config.WildFrom;
        float Fury => IsWild ? _config.WildFaster : 1f;

        /// <summary>Just grown wild it goes for the next of them with its claws, whatever its turn, and before it thinks of its blades.</summary>
        bool Rages()
        {
            bool rages = IsWild && !_raged;
            _raged = IsWild;
            return rages;
        }

        /// <summary>On its feet, or just rolling up: something could fell it.</summary>
        bool IsOnItsFeet => Phase == PangolinPhase.Stalk || Phase == PangolinPhase.Rake || Phase == PangolinPhase.Whip || Phase == PangolinPhase.Throw || Phase == PangolinPhase.Regrow
            || Phase == PangolinPhase.Curl;

        void ForgetClaws()
        {
            _claw = _hold = 0f;
            _heldPaw = -1;
            _more = 0;
            _pulls = _lashes = false;
        }

        void ForgetAnswers()
        {
            _drinks.Clear();
            _sides.Clear();
            _thirsty = -1;
            _pounceRest = _opened = 0f;
            _pounces = _tears = _torn = _angry = _raged = false;
        }

        static bool IsUp(IReadOnlyList<BossTarget> players, int id)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    return true;
                }
            }

            return false;
        }

        float Of(float[] shares) => shares.Length == 0 ? 0f : shares[Mathf.Min(Stage, shares.Length - 1)];

        /// <summary>It wakes and notices them: once it is half up its whole body turns to the nearest, softly, and at the end it looks at them.</summary>
        void TurnToFirst(float dt, IReadOnlyList<BossTarget> players)
        {
            float since = PhaseTime - RiseTime / 3f, left = RiseTime - PhaseTime, nearest = float.PositiveInfinity;
            Vector2 way = Vector2.zero;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                if (player.Alive && off.magnitude < nearest)
                {
                    nearest = off.magnitude;
                    way = off;
                }
            }

            if (since > 0f && way.sqrMagnitude > 0.01f)
            {
                Heading += Mathf.DeltaAngle(Heading, Toward(way)) * (left <= dt ? 1f : Mathf.Min(1f, 1.7f * Mathf.Clamp01(since / 0.6f) * dt / left));
            }
        }

        // ---- An opening has an end --------------------------------------------------------------------------------------------------

        /// <summary>
        /// How much of a blow really counts: its health stops at the mark of its next stage until that has begun, and one opening costs it only so
        /// much of the whole. Then it tears itself loose.
        /// </summary>
        /// <param name="taken">What the blow would take.</param>
        public float Takes(float taken, float health, float whole)
        {
            // A touch below the mark, so that the stage really begins.
            float mark = _stage < _config.Stages.Length ? (_config.Stages[_stage] - 0.0002f) * whole : 0f;

            // At the mark nothing more counts until then. Far below it somebody else has set its health, and the mark is behind it.
            float above = health - mark, may = above < -0.0001f * whole ? health : Mathf.Max(0f, above);
            if (IsOpen)
            {
                float most = Mathf.Max(0f, _config.OpeningMost * whole - _opened);

                // It isn't left with next to nothing.
                may = health - most < 0.04f * whole ? may : Mathf.Min(may, most);
            }

            float counts = Mathf.Min(taken, may);
            if (IsOpen)
            {
                _opened += counts;
                _tears |= counts < taken;
            }

            return counts;
        }

        /// <summary>It gets up early, and isn't open while it does.</summary>
        void TearLoose()
        {
            _tears = false;
            if (!IsOpen)
            {
                return;
            }

            bool back = Phase == PangolinPhase.Back;
            PhaseTime = Mathf.Max(PhaseTime, back ? LiesFor - RollsOver : SitsFor - GetsUp);
            _torn = _angry = true;
            _events.Add(new PangolinEvent(PangolinEventKind.TornLoose, Position));
        }

        /// <summary>
        /// Echoes of the players have worn it down (N427): on its feet it falls back on its haunches, as a rolling ball it bursts. Returns whether
        /// it does: not while it wakes, turns on the spot, is in the air, brings forth echoes, or is open or about to be.
        /// </summary>
        public bool GiveWay()
        {
            if (_splits || IsOpen)
            {
                return false;
            }

            if (Phase == PangolinPhase.Roll && !Digs && !IsInAir && !_settles)
            {
                Burst(_between);
                return true;
            }

            if (!IsOnItsFeet)
            {
                return false;
            }

            if (Phase == PangolinPhase.Regrow)
            {
                StopGrowing();
            }

            Chain.End();
            SitBack(_config.ReelOpen);
            return true;
        }

        // ---- What they do too often -------------------------------------------------------------------------------------------------

        /// <summary>Who has just put a flask to their lips. About every other time it means to do something about it.</summary>
        void Notice(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_tears)
            {
                TearLoose();
            }

            _pounceRest = Mathf.Max(0f, _pounceRest - dt);
            if (!Clever)
            {
                return;
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Drinking)
                {
                    if (_drinks.Add(player.Id) && _thirsty < 0 && _mix.NextDouble() < _config.DrinkAnswer)
                    {
                        _thirsty = player.Id;
                    }
                }
                else if (_drinks.Remove(player.Id) && _thirsty == player.Id)
                {
                    _thirsty = -1;
                }
            }
        }

        /// <summary>With whatever reaches them from here, and with its whole warning. Who drinks far away from it gets away with it.</summary>
        bool AnswersDrink(IReadOnlyList<BossTarget> players)
        {
            if (_thirsty < 0 || !IsUp(players, _thirsty))
            {
                return false;
            }

            _targetId = _thirsty;
            _thirsty = -1;
            Vector2 off = _lastSeen[_targetId] - Position;
            if (IsBeforeIt(off))
            {
                Rake();
                return true;
            }

            if (off.magnitude < _config.TailReach && !_whipped)
            {
                Whip();
                return true;
            }

            return off.magnitude < _config.DrinkReach && Reaches(off.magnitude);
        }

        /// <summary>Somebody is far away: it leaps at them from where it is, once it has learned to, or throws. Returns whether it does.</summary>
        bool Reaches(float away)
        {
            if (Stage > 0 && _pounceRest <= 0f && away <= _config.PounceReach && !(Chain.IsRunning && _rolled))
            {
                _pounceRest = _config.PounceRest;
                Curl(pounces: true);
                return true;
            }

            if (_blades.Out > 0)
            {
                return false;
            }

            Throw();
            return true;
        }

        /// <summary>A paw comes down: to which side does its target go?</summary>
        void LearnSide()
        {
            if (!Clever || !_going.TryGetValue(_targetId, out Vector2 going))
            {
                return;
            }

            float aside = Vector2.Dot(going, new Vector2(Forward.y, -Forward.x));
            if (Mathf.Abs(aside) > Aside)
            {
                int way = aside > 0f ? 1 : -1;
                _sides.TryGetValue(_targetId, out int so);
                _sides[_targetId] = so * way > 0 ? so + way : way;
            }
        }

        /// <summary>
        /// Which of its claws is held back, and how they end: with the left paw once more, which a blade holds, or with its tail, which one has to
        /// jump. Whoever always goes to the same side has its tail coming.
        /// </summary>
        void PlanRake()
        {
            if (!Clever)
            {
                return;
            }

            float held = (float)_mix.NextDouble(), which = (float)_mix.NextDouble(), ends = (float)_mix.NextDouble(), how = (float)_mix.NextDouble();
            if (Stage > 0 && held < _config.HeldShare * Tricks)
            {
                _heldPaw = which < 0.5f ? 0 : 1;
                _hold = Mathf.Lerp(_config.HeldLeast, _config.HeldMost, which * 2f % 1f);
            }

            _more = IsWild ? 1 : 0;
            _sides.TryGetValue(_targetId, out int so);
            if (Mathf.Abs(so) >= _config.SideLearnt)
            {
                _sides[_targetId] = 0;
                _lashes = true;
            }
            else if (ends < Of(_config.RakeEnds))
            {
                _lashes = how < 0.5f;
                _more += _lashes ? 0 : 1;
            }
        }

        /// <summary>Its claws end in its tail: still the same attack.</summary>
        void Lash()
        {
            _did = Attack = PangolinAttack.Whip;
            _whipped = true;
            _attacks[(int)PangolinAttack.Whip]++;
            _beside.Clear();
            _speed = 0f;
            _struck.Clear();
            Enter(PangolinPhase.Whip);
        }

        // ---- The metal --------------------------------------------------------------------------------------------------------------

        /// <summary>The thread goes after the middle of the party.</summary>
        void FollowWithPour(float dt)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (BossTarget player in _party)
            {
                if (player.Alive)
                {
                    sum += Flat(player.Position);
                    count++;
                }
            }

            if (count > 0)
            {
                PourAt = Vector2.MoveTowards(PourAt, _court.Inside(sum / count, _config.PourRadius + 1.5f), _config.PourChase * dt);
            }
        }

        /// <summary>Burning, it comes down in a ring of drops.</summary>
        void Splash()
        {
            for (int i = 0; _alight > 0f && Clever && i < 5; i++)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.Trail, _court.Inside(Position + Way(Heading + 36f + 72f * i) * _config.LeapReach, 1f)));
            }
        }
    }
}
