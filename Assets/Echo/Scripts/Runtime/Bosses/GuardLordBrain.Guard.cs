using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What became of a blow at the Guard-lord.</summary>
    public enum GuardedBlow
    {
        Through,

        /// <summary>The shaft was in its way: most of it is lost.</summary>
        Caught,

        /// <summary>An echo struck the shaft aside, from whatever side it came: she stands open.</summary>
        Opened,
    }

    /// <summary>
    /// Why one blade alone gets little out of her (N231). Between her attacks she holds the shaft across whoever she faces, and she reads
    /// anybody who does the same again and again. Whoever strikes on at her guard gets the butt of the shaft, and so does whoever
    /// lingers at her back. A partner whom she doesn't face cuts freely, a parry opens her, and an echo, which she can't read, throws her out of her guard or her wind-up.
    /// </summary>
    public sealed partial class GuardLordBrain
    {
        /// <summary>What she knows about one of them.</summary>
        sealed class Foe
        {
            public Vector2 At;
            public float Still;
            public float Behind;
            public float SinceStruck = Never;
            public GuardMove Move;
            public int Times;
            public float SinceMove = Never;
        }

        readonly Dictionary<int, Foe> _foes = new Dictionary<int, Foe>();
        int _caught;
        float _sinceCaught;
        int _answerTo;
        int _after = -1;
        float _heelRest;
        float _echoRest;
        float _hold;
        int _lunges;
        int _lungesParried;
        int _overlooked;
        float _roomShare;

        /// <summary>How many of them really stand there now. The bells ask for two people: that goes by this, not by <see cref="Together"/>.</summary>
        public int Living { get; private set; }

        /// <summary>Blows her shaft has caught, and openings an echo has given.</summary>
        public int Caught { get; private set; }
        public int EchoOpenings { get; private set; }

        /// <summary>The shaft is up between her and whoever she faces.</summary>
        public bool OnGuard => Phase == LordPhase.Stalk;

        /// <summary>She holds this lunge back for so long at its coil (s).</summary>
        public float Hold => Phase == LordPhase.Lunge ? _hold : 0f;

        /// <summary>Seconds until a blow of hers that can be parried lands; 0 when none is coming.</summary>
        public float TimeToParry => Phase == LordPhase.Lunge || Phase == LordPhase.Heel || Phase == LordPhase.Butt ? Mathf.Max(0f, Move.HitFrom - PhaseTime) : 0f;

        /// <summary>The usual length of the wind-up that is running now (s); 0 when none is.</summary>
        public float Tell => TryMove(out LordMove move) && PhaseTime < move.HitFrom ? move.HitFrom : 0f;

        /// <summary>Somebody strikes at her. Says what becomes of it, and remembers who does what.</summary>
        /// <param name="by">Whose blow it is; -1 for nobody's, which is never caught.</param>
        /// <param name="first">It isn't just the next cut of the same combo.</param>
        /// <param name="way">Which way the blow travels (x, z).</param>
        public GuardedBlow Meet(int by, GuardMove move, bool first, Vector2 way, bool echo)
        {
            if (by < 0 || Phase == LordPhase.Open)
            {
                return GuardedBlow.Through;
            }

            bool inFront = way.sqrMagnitude < 1e-6f || Vector2.Angle(Facing, -way) <= _config.GuardAngle;
            if (echo)
            {
                if (_echoRest > 0f || !Shaken)
                {
                    return GuardedBlow.Through;
                }

                EchoOpenings++;
                _echoRest = _config.EchoRest;
                Expose(_config.EchoOpenTime);
                _roomShare = _config.EchoRoom;
                return GuardedBlow.Opened;
            }

            Foe foe = FoeOf(by);
            foe.SinceStruck = 0f;
            if (move != foe.Move || foe.SinceMove > _config.ReadMemory)
            {
                foe.Times = 0;
                first = true;
            }

            foe.Move = move;
            foe.SinceMove = 0f;
            foe.Times += first ? 1 : 0;
            bool read = foe.Times >= _config.ReadAfter;
            if (!(OnGuard && inFront) && !(read && (OnGuard || Recovering)))
            {
                return GuardedBlow.Through;
            }

            Caught++;
            _caught = _sinceCaught <= _config.ReadMemory ? _caught + 1 : 1;
            _sinceCaught = 0f;
            if (_caught >= _config.AnswerAfter)
            {
                _answerTo = by;
            }

            return GuardedBlow.Caught;
        }

        /// <summary>While the bells feed her ward her resolve grows back: whoever leaves them alone fights her for longer.</summary>
        /// <param name="feeding">How many bells feed it now.</param>
        /// <returns>What is left of it now (0 to 1).</returns>
        public float Regain(int feeding, float deltaTime)
        {
            float most = Mathf.Max(ResolveLeft, _config.Stages[Mathf.Clamp(_warded - 1, 0, _config.Stages.Length - 1)] + _config.RegainMost);
            return Phase == LordPhase.Ward ? Mathf.Min(most, ResolveLeft + _config.RegainRate * feeding * deltaTime) : ResolveLeft;
        }

        /// <summary>An attack of hers is over, she stands on the ground, and no second one follows it.</summary>
        public bool Recovering => TryMove(out LordMove move) && !_goingHome && PhaseTime > move.HitTo + 0.05f && Phase != LordPhase.Heel && Phase != LordPhase.Butt
            && !(Phase == LordPhase.Reap && (Stage > 0 || Together)) && !(Phase == LordPhase.Dash && Together && Living > 1);

        /// <summary>An echo's blow throws her now: on guard, while she still winds up, or after a blow of hers. Not in the air, and not in the middle of one.</summary>
        bool Shaken => OnGuard && _warded >= Stage || Recovering || Phase != LordPhase.Leap && TryMove(out LordMove move) && PhaseTime < move.Lock;

        Foe FoeOf(int id)
        {
            if (!_foes.TryGetValue(id, out Foe foe))
            {
                _foes[id] = foe = new Foe();
            }

            return foe;
        }

        void ResetGuard()
        {
            _foes.Clear();
            Living = Caught = EchoOpenings = 0;
            _caught = _lunges = _lungesParried = _overlooked = 0;
            _sinceCaught = Never;
            _answerTo = -1;
            _heelRest = _echoRest = _hold = 0f;
            _roomShare = 1f;
        }

        /// <summary>Who stands still, who stands behind her, and how long ago each of them struck.</summary>
        void Watch(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _heelRest = Mathf.Max(0f, _heelRest - deltaTime);
            _echoRest = Mathf.Max(0f, _echoRest - deltaTime);
            _sinceCaught = Later(_sinceCaught, deltaTime);
            Living = 0;
            foreach (BossTarget player in players)
            {
                Foe foe = FoeOf(player.Id);
                foe.SinceStruck = Later(foe.SinceStruck, deltaTime);
                foe.SinceMove = Later(foe.SinceMove, deltaTime);
                Vector2 at = Flat(player.Position), offset = at - Position;
                if (!player.Alive)
                {
                    foe.Still = foe.Behind = 0f;
                    continue;
                }

                Living++;
                bool stays = (at - foe.At).magnitude <= _config.StillRadius;
                foe.Still = stays ? foe.Still + deltaTime : 0f;
                foe.At = stays ? foe.At : at;
                bool behind = offset.magnitude <= _config.HeelReach && Vector2.Angle(Facing, offset) >= _config.HeelFrom;
                foe.Behind = behind && Phase != LordPhase.Open ? foe.Behind + deltaTime : 0f;
            }
        }

        static float Later(float since, float deltaTime) => since < Never ? since + deltaTime : Never;

        /// <summary>The butt of the shaft: forward at whoever struck on at her guard, backward at whoever stands behind her. True if she does it now.</summary>
        bool Answer(IReadOnlyList<BossTarget> players)
        {
            if (!OnGuard && !Recovering || _warded < Stage)
            {
                return false;
            }

            if (_heelRest <= 0f)
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && FoeOf(player.Id).Behind >= _config.HeelNotice)
                    {
                        Strike(LordPhase.Heel, player.Id);
                        return true;
                    }
                }
            }

            if (_answerTo < 0 || !Find(players, _answerTo, out Vector2 to) || to.magnitude > _config.ButtReach + 1f)
            {
                _answerTo = -1;
                return false;
            }

            // She may have to turn to them first.
            if (Vector2.Angle(Facing, to) > 40f)
            {
                _targetId = _answerTo;
                return false;
            }

            Strike(LordPhase.Butt, _answerTo);
            return true;
        }

        void Strike(LordPhase kind, int at)
        {
            _answerTo = -1;
            _caught = 0;
            _heelRest = BossNumbers.Rest(_config.HeelRest);
            _after = OnGuard ? _targetId : -1;
            _targetId = at;
            _attacks[(int)kind]++;
            _struckThisAttack.Clear();
            _travel = 0f;
            _from = _to = Position;
            Enter(kind);
        }

        /// <summary>
        /// Whether she holds the coming lunge back. She begins with it once she is hurt or one has been parried, and more often the more of
        /// them are: who presses at the same moment every time presses too soon.
        /// </summary>
        void MeasureLunge()
        {
            _lunges++;
            int every = _lungesParried > 1 ? 2 : 3;
            _hold = (Stage > 0 || _lungesParried > 0) && _lunges % every == 0 ? _config.LungeHold : 0f;
        }

        static LordMove Held(LordMove move, float seconds)
        {
            move.Lock += seconds;
            move.MoveFrom += seconds;
            move.MoveTo += seconds;
            move.HitFrom += seconds;
            move.HitTo += seconds;
            move.Length += seconds;
            return move;
        }

        /// <summary>Whether the butt of her shaft reaches someone here, the way she strikes with it now.</summary>
        public bool InButt(Vector3 position)
        {
            Vector2 at = Local(position, Position);
            float ahead = Phase == LordPhase.Heel ? -at.y : at.y;
            return ahead >= 0f && ahead <= (Phase == LordPhase.Heel ? _config.HeelReach : _config.ButtReach) && Mathf.Abs(at.x) <= _config.ButtHalfWidth;
        }

        /// <summary>
        /// Whom she can leave alone for once: somebody who hasn't struck her for long while another one has. Every fourth time she goes for them all the same.
        /// </summary>
        bool Overlooks(int id, IReadOnlyList<BossTarget> players)
        {
            if (FoeOf(id).SinceStruck <= _config.IdleAfter)
            {
                return false;
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Id != id && FoeOf(player.Id).SinceStruck <= _config.IdleAfter)
                {
                    return ++_overlooked % 4 != 0;
                }
            }

            return false;
        }
    }
}
