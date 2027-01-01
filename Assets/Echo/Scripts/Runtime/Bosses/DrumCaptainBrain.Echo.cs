using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain's echo, from the second stage on: it strikes her last blows once more, from the places where she struck them, and
    /// keeps the counter-beat: it waits for a beat she leaves free, so that the two never fall together and make one rhythm. In a duet it
    /// goes round behind the one she fights and gives each of her blows back from there. A parry breaks it, and so does an echo of a player.
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        /// <summary>Two blows nearer together than this fall together (beats).</summary>
        const double AtOnce = 0.45d;

        /// <summary>How long it stays after its last blow, and how long it takes to step out of her (beats).</summary>
        const double EchoLingers = 0.7d, StepsOutIn = 2d;

        /// <summary>It stands this far beside her when it has stepped out of her (m).</summary>
        const float EchoBeside = 2.6f;

        /// <summary>So far from the player it goes round them in a duet (m).</summary>
        const float DuetApart = 1.5f;

        /// <summary>An about-face takes the last part of its beat.</summary>
        const float ComesRound = 0.35f;

        static readonly DrumCue NoCue = new DrumCue(DrumTake.Stroke, Never, Never);

        struct Recalled
        {
            public DrumCue Cue;
            public Vector2 From, Facing;

            /// <summary>For the duet: not from where she stood, but from behind this player. -1 for all others.</summary>
            public int Behind;
            public double Forgotten;
        }

        readonly List<Recalled> _recalled = new List<Recalled>();
        readonly HashSet<int> _echoStruck = new HashSet<int>();
        bool _echoDue, _echoOwed, _echoTakes, _echoWinds, _duetNext;
        float _echoActive;
        double _sinceEcho, _echoGoes, _echoOut = Never;
        DrumCue _echoLast = NoCue;

        /// <summary>It can be seen.</summary>
        public bool EchoIsThere { get; private set; }

        /// <summary>It winds up for a blow, or has just struck it: this one. Otherwise it marks time.</summary>
        public bool EchoActs => _echoWinds || EchoIsThere && Clock.Beats < _echoLast.Land + EchoLingers;
        public DrumCue EchoCue => _echoWinds ? _recalled[0].Cue : _echoLast;
        public Vector2 EchoPosition { get; private set; }
        public Vector2 EchoFacing { get; private set; } = Vector2.up;

        bool EchoIsBusy => EchoIsThere || _recalled.Count > 0;

        /// <summary>Her company has been there since: first it is her echo's turn again, or the one would never let the other come.</summary>
        bool EchoIsOwed => _echoOwed && !Plain && Stage >= _config.EchoFrom;

        /// <summary>After blows from where she stood it is a duet's turn; if no place suits one for long, blows again.</summary>
        bool DuetIsNext => _duetNext && _sinceEcho < At(_config.EchoPauses) + _config.DuetWaits;

        /// <summary>How long until its blow lands: one a blade can hold, and one it can't, for somebody there (s); 0 and -1 for none.</summary>
        public float EchoTimeToParry => _echoWinds && EchoCue.CanBeParried ? Mathf.Max(0f, Clock.Until(EchoCue.Land)) : 0f;
        public float EchoTimeToHeavy(BossTarget player) => _echoWinds && EchoCue.Take == DrumTake.Broadside && player.Alive && InBlast(Flat(player), EchoPosition, EchoFacing, out _) ? Mathf.Max(0.01f, Clock.Until(EchoCue.Land)) : -1f;

        /// <summary>Somebody has parried it, or one of their echoes has struck it: it is gone, with all it still had to strike.</summary>
        public void BreakEcho()
        {
            if (!EchoIsBusy)
            {
                return;
            }

            StopEcho();
            _echoDue = false;
            _sinceEcho = 0d;
            _between.Add(DrumEvent.EchoBroken);
        }

        /// <summary>It is gone. If she still owes one it comes later.</summary>
        void StopEcho()
        {
            _recalled.Clear();
            _echoTakes = _echoWinds = EchoIsThere = false;
            _echoActive = 0f;
            _echoOut = Never;
            _echoLast = NoCue;
        }

        /// <summary>A new stage: it steps out of her while she stamps, for all to see, and then has to have something to strike.</summary>
        void BringEcho()
        {
            if (Plain || Stage < _config.EchoFrom)
            {
                return;
            }

            _echoDue = EchoIsThere = true;
            _echoOut = Clock.Beats;
            EchoPosition = Position;
            EchoFacing = Facing;
            _events.Add(DrumEvent.EchoComes);
        }

        static bool CanBeRecalled(DrumMove move) => move == DrumMove.Strokes || move == DrumMove.Downbeat || move == DrumMove.Broadside || move == DrumMove.AboutTurn;

        /// <summary>A move of hers begins: whether her echo will strike it again.</summary>
        void Remember(DrumMove move)
        {
            _doneAt[(int)move] = ++_moves;
            bool free = !EchoIsBusy && !CallIsDue && !DuetIsNext && _sinceEcho >= At(_config.EchoPauses);
            _echoTakes = !Plain && Stage >= _config.EchoFrom && CanBeRecalled(move) && !CompanyIsOut && (_echoDue || free);
        }

        /// <summary>A blow of hers has landed: her echo keeps it.</summary>
        void Recall(DrumCue cue)
        {
            if (!_echoTakes || IsDouble(cue) || cue.Take != DrumTake.Stroke && cue.Take != DrumTake.Downbeat && cue.Take != DrumTake.Broadside && cue.Take != DrumTake.AboutTurn)
            {
                return;
            }

            // It has as long for it as she had, and doesn't begin while she still stands there.
            double takes = cue.IsHeld ? 1d : Math.Round(cue.Land - cue.Start), lands = Math.Round(cue.Land) + Math.Max(_config.EchoAfter, takes + 1d);
            _recalled.Add(new Recalled { Cue = new DrumCue(cue.Take, lands - takes, lands, cue.Left), From = Position, Facing = Facing, Behind = -1, Forgotten = lands + _config.EchoWaits });
            if (!EchoIsThere)
            {
                EchoIsThere = true;
                EchoPosition = Position;
                EchoFacing = Facing;
                _events.Add(DrumEvent.EchoComes);
            }

            _echoDue = _echoOwed = false;
            _duetNext = true;
        }

        /// <summary>The two of them go for one player: she from here, it from behind them, blow for blow.</summary>
        void StartDuet(int beat)
        {
            bool left = Side(TargetAt) < 0f;
            for (int i = 0; i < 2; i++)
            {
                double lands = beat + 1 + 2 * i;
                _cues.Add(new DrumCue(DrumTake.Stroke, lands - 1d, lands, left));
                _recalled.Add(new Recalled { Cue = new DrumCue(DrumTake.Stroke, lands, lands + 1d, left), Behind = _target, Forgotten = lands + 3d });
                left = !left;
            }

            _end = beat + 5;
            _echoDue = _echoOwed = _echoTakes = _duetNext = false;
            EchoIsThere = true;
            EchoPosition = Position;
            EchoFacing = Facing;
            _events.Add(DrumEvent.EchoComes);
        }

        void RunEcho(double now, float deltaTime)
        {
            if (!EchoIsThere)
            {
                return;
            }

            LingerEcho(deltaTime);
            if (_recalled.Count == 0)
            {
                if (_echoDue)
                {
                    StandBy(now, deltaTime);
                }
                else if (now >= _echoGoes)
                {
                    EchoIsThere = false;
                    _sinceEcho = 0d;
                }

                return;
            }

            Recalled next = _recalled[0];
            StepTo(next, now, deltaTime);
            if (_echoWinds)
            {
                if (now >= next.Cue.Land)
                {
                    _echoWinds = false;
                    _echoLast = next.Cue;
                    _recalled.RemoveAt(0);
                    _echoGoes = now + EchoLingers;
                    _echoActive = _config.Active;
                    _echoStruck.Clear();
                    _events.Add(DrumEvent.EchoStrikes);
                    EchoHits();
                }

                return;
            }

            if (now < next.Cue.Start)
            {
                return;
            }

            if (StrikesAt(next.Cue.Land))
            {
                // That beat is hers: one later.
                PutOff(1d);
            }

            // What it had to wait for too long nobody would know again.
            while (_recalled.Count > 0 && _recalled[0].Cue.Land > _recalled[0].Forgotten)
            {
                _recalled.RemoveAt(0);
                _echoGoes = now;
            }

            _echoWinds = _recalled.Count > 0 && now >= _recalled[0].Cue.Start;
        }

        void PutOff(double beats)
        {
            for (int i = 0; i < _recalled.Count; i++)
            {
                Recalled one = _recalled[i];
                one.Cue = new DrumCue(one.Cue.Take, one.Cue.Start + beats, one.Cue.Land + beats, one.Cue.Left);
                _recalled[i] = one;
            }
        }

        /// <summary>A blow of hers falls on that beat, or so near to it that the two would be one.</summary>
        bool StrikesAt(double beat)
        {
            if (Phase != DrumPhase.Moving)
            {
                return false;
            }

            foreach (DrumCue cue in _cues)
            {
                double from = cue.Take == DrumTake.Rush ? cue.Land - 1d : cue.Land;
                if (IsHurtful(cue.Take) && beat > from - AtOnce && beat < cue.Land + AtOnce)
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsHurtful(DrumTake take) => take == DrumTake.Stroke || take == DrumTake.Downbeat || take == DrumTake.Broadside || take == DrumTake.AboutTurn || take == DrumTake.Slam || take == DrumTake.Rush
            || take == DrumTake.Leap || take == DrumTake.Find;

        /// <summary>If she began that move now, one of its blows would fall together with the one her echo is winding up for.</summary>
        bool MeetsEcho(DrumMove move, int beat)
        {
            double lands = _echoWinds ? _recalled[0].Cue.Land - beat : 0d;
            if (lands < AtOnce)
            {
                return false;
            }

            return move switch
            {
                // One of a row falls on each stroke of the drum.
                DrumMove.Strokes => Clock.IsStroke(_recalled[0].Cue.Land),
                DrumMove.AboutTurn => lands < 1d + AtOnce,
                DrumMove.Downbeat or DrumMove.Broadside => lands > 2d - AtOnce,
                DrumMove.Rush => true,
                _ => false,
            };
        }

        /// <summary>From where she struck it; or, in the duet, from behind the one she fights, as fast as it can get there.</summary>
        void StepTo(Recalled next, double now, float deltaTime)
        {
            if (next.Behind < 0)
            {
                EchoPosition = Vector2.MoveTowards(EchoPosition, next.From, _config.DuetSpeed * deltaTime);

                // An about-face it begins with its back to them, and comes round as she did.
                float before = next.Cue.Take == DrumTake.AboutTurn ? Mathf.Clamp01((float)(next.Cue.Land - now) / ComesRound) : 0f;
                EchoFacing = Rotate(next.Facing, before * (next.Cue.Left ? -180f : 180f));
                return;
            }

            if (next.Behind >= _targets.Count || next.Cue.Land - now < _config.Lock)
            {
                return;
            }

            Vector2 at = Flat(_targets[next.Behind]), off = at - Position, way = off.sqrMagnitude > 0.01f ? off.normalized : Facing;
            Vector2 to = _middle + Vector2.ClampMagnitude(at + way * _config.DuetBehind - _middle, _radius - _config.Edge);

            float step = _config.DuetSpeed * deltaTime;
            Vector2 on = Vector2.MoveTowards(EchoPosition, to, step), from = EchoPosition - at;
            if (Vector2.Distance(on, at) < DuetApart && on != to)
            {
                // Round them, not through them.
                on = at + Rotate(from.sqrMagnitude > 0.01f ? from.normalized : -way, step / DuetApart * Mathf.Rad2Deg) * DuetApart;
            }

            EchoPosition = on;
            EchoFacing = (at - EchoPosition).sqrMagnitude > 0.01f ? (at - EchoPosition).normalized : EchoFacing;
        }

        /// <summary>It has stepped out of her and waits beside her for something to strike.</summary>
        void StandBy(double now, float deltaTime)
        {
            Vector2 to = Position + (RightOf(Facing) - Facing * 0.4f).normalized * EchoBeside;
            float speed = now - _echoOut < StepsOutIn ? EchoBeside / (float)(StepsOutIn * Clock.BeatLength) : _config.DuetSpeed * 0.3f;
            EchoPosition = Vector2.MoveTowards(EchoPosition, _middle + Vector2.ClampMagnitude(to - _middle, _radius - _config.Edge), speed * deltaTime);
            EchoFacing = Facing;
        }

        /// <summary>Its beater is out there for a moment longer than the stroke, like hers.</summary>
        void LingerEcho(float deltaTime)
        {
            if (_echoActive > 0f)
            {
                EchoHits();
                _echoActive -= deltaTime;
            }
        }

        void EchoHits()
        {
            foreach (BossTarget target in _targets)
            {
                if (Reaches(_echoLast, EchoPosition, EchoFacing, target, out DrumBlow blow, out Vector2 way) && _echoStruck.Add(target.Id))
                {
                    _strikes.Add(new DrumStrike(target.Id, blow, way, EchoPosition, byEcho: true));
                }
            }
        }
    }
}
