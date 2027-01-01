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
    /// lingers at her back. A partner whom she doesn't face cuts freely, a parry of her lunge or of her second swing opens her, and an echo, which she can't read, throws her out of her guard or her wind-up.
    /// The splinters that echoes leave in her do it once more. Whoever drinks near her has her at them.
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

            /// <summary>How long none of her attacks has been for them, while she fought (s).</summary>
            public float LeftAlone;
            public bool Drinks;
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

        /// <summary>Whom she goes for because they drink; -1 for nobody.</summary>
        int _thirsty = -1;

        /// <summary>How many of them really stand there now. The bells ask for two people: that goes by this, not by <see cref="Together"/>.</summary>
        public int Living { get; private set; }

        /// <summary>Blows her shaft has caught, and openings an echo has given.</summary>
        public int Caught { get; private set; }
        public int EchoOpenings { get; private set; }

        /// <summary>The shaft is up between her and whoever she faces.</summary>
        public bool OnGuard => Phase == LordPhase.Stalk;

        /// <summary>She holds this lunge back for so long at its coil (s).</summary>
        public float Hold => Phase == LordPhase.Lunge ? _hold : 0f;

        /// <summary>How far ahead of her feet she and the hook reach while she dashes (m).</summary>
        float BeforeHer => 1.1f * _config.Size;

        /// <summary>The second swing follows this one.</summary>
        bool SwingsAgain => Phase == LordPhase.Reap && (Stage > 0 || Together);

        /// <summary>Nothing more belongs to the move she is making: no second swing, no way back, no ward.</summary>
        bool EndsWithIt => !_goingHome && !SwingsAgain && !(Phase == LordPhase.Dash && Together && Living > 1);

        /// <summary>Out of breath after several attacks in a row: she answers nobody, and it takes more to drive her off.</summary>
        bool Winded => Recovering && !Chain.GoesOn && Chain.OpenShare > 1f;

        /// <summary>A parry of this throws her open: the long stab, and the second swing, for which she has nothing left (N305).</summary>
        public static bool ParryOpens(LordPhase kind) => kind == LordPhase.Lunge || kind == LordPhase.ReapBack;

        /// <summary>All of her comes along with it: no blade stops that, it has to be dodged (N306).</summary>
        public static bool IsTooHeavy(LordPhase kind) => kind == LordPhase.Dash || kind == LordPhase.DashBack || kind == LordPhase.Leap;

        /// <summary>Seconds until her lunge or the butt of her shaft lands; 0 when neither is coming. For her swings: <see cref="TimeToReap"/>.</summary>
        public float TimeToParry => Phase == LordPhase.Lunge || Phase == LordPhase.Heel || Phase == LordPhase.Butt ? Mathf.Max(0f, Move.HitFrom - PhaseTime) : 0f;

        /// <summary>The usual length of the wind-up that is running now (s); 0 when none is. That of the second swing begins as the first is through.</summary>
        public float Tell => !TryMove(out LordMove move) ? 0f
            : Phase == LordPhase.ReapBack && PhaseTime < move.HitFrom || SwingsAgain && PhaseTime > move.HitTo ? _config.ReapAgainAt - _config.Reap.HitTo + _config.ReapBack.HitFrom
            : PhaseTime < move.HitFrom ? move.HitFrom : 0f;

        /// <summary>
        /// Seconds until the hook, on its way round, comes to the first one it will catch; 0 when it catches nobody any more. As soon as the
        /// first swing is past them it is the time until the second, if there is one: that one alone would be too short to see.
        /// </summary>
        public float TimeToReap(IReadOnlyList<BossTarget> players)
        {
            if (Phase == LordPhase.ReapBack)
            {
                return Passes(players, _config.ReapBack, _config.ReapBackAngles, 0f);
            }

            float first = Phase == LordPhase.Reap ? Passes(players, _config.Reap, _config.ReapAngles, 0f) : 0f;
            return first > 0f || !SwingsAgain ? first : Passes(players, _config.ReapBack, _config.ReapBackAngles, _config.ReapAgainAt);
        }

        /// <param name="begins">This much into the phase the swing begins (s): 0 for the one she is in.</param>
        float Passes(IReadOnlyList<BossTarget> players, in LordMove move, float[] angles, float begins)
        {
            float soonest = 0f;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                if (!player.Alive || offset.magnitude > _config.ReapReach + move.Distance || begins <= 0f && _struckThisAttack.Contains(player.Id))
                {
                    continue;
                }

                // Until she is committed she still turns to the one she is after.
                float angle = -Vector2.SignedAngle(Facing, offset);
                angle = player.Id == _targetId ? Mathf.MoveTowards(angle, 0f, move.TurnSpeed * Mathf.Max(0f, begins + move.Lock - PhaseTime)) : angle;
                for (int i = 0; i < angles.Length - 1; i++)
                {
                    if (angle > Mathf.Max(angles[i], angles[i + 1]) || angle < Mathf.Min(angles[i], angles[i + 1]))
                    {
                        continue;
                    }

                    float left = begins + move.HitFrom + (i + Mathf.InverseLerp(angles[i], angles[i + 1], angle)) / GuardLordConfig.Rate - PhaseTime;
                    soonest = left > 0f && (soonest <= 0f || left < soonest) ? left : soonest;
                    break;
                }
            }

            return soonest;
        }

        /// <summary>Seconds until she comes down from a leap, or reaches the first one in the way of her dash; 0 when nobody has to get out of her way.</summary>
        public float TimeToHeavy(IReadOnlyList<BossTarget> players)
        {
            LordMove move = Move;
            if (Phase == LordPhase.Leap)
            {
                return Mathf.Max(0f, move.HitFrom - PhaseTime);
            }

            float speed = Dashing ? _travel / (move.MoveTo - move.MoveFrom) : 0f;
            if (speed <= 0.01f || PhaseTime > move.HitTo)
            {
                return 0f;
            }

            float soonest = 0f, goes = _travel * (1f - Covered(move, PhaseTime));
            foreach (BossTarget player in players)
            {
                Vector2 at = Local(player.Position, Position);
                if (!player.Alive || _struckThisAttack.Contains(player.Id) || at.x < -_config.DashLeft || at.x > _config.DashRight || at.y < 0f || at.y > goes + BeforeHer)
                {
                    continue;
                }

                float left = Mathf.Max(0f, move.HitFrom - PhaseTime) + Mathf.Max(0f, at.y - BeforeHer) / speed;
                soonest = left > 0f && (soonest <= 0f || left < soonest) ? left : soonest;
            }

            return soonest;
        }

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

                GiveWay(_config.EchoOpenTime);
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

        /// <summary>
        /// Echoes have worn her down (N427): she stands open as after a parry. False while she can't: in the middle of a blow or in the air, behind
        /// her ward or on her way to raise it, and after any other opening until she has struck back once.
        /// </summary>
        public bool StrainOpens()
        {
            if (!Shaken || _stoodOpen)
            {
                return false;
            }

            GiveWay(_config.ParryOpenTime);
            return true;
        }

        /// <summary>Echoes throw her open. The next one can't do it at once again.</summary>
        void GiveWay(float seconds)
        {
            EchoOpenings++;
            _echoRest = _config.EchoRest;
            Expose(seconds);
            _roomShare = _config.EchoRoom;
        }

        /// <summary>While the bells feed her ward her resolve grows back: whoever leaves them alone fights her for longer.</summary>
        /// <param name="feeding">As much as so many of two bells give.</param>
        /// <returns>What is left of it now (0 to 1).</returns>
        public float Regain(float feeding, float deltaTime)
        {
            float most = Mathf.Max(ResolveLeft, _config.Stages[Mathf.Clamp(_warded - 1, 0, _config.Stages.Length - 1)] + _config.RegainMost);
            return Phase == LordPhase.Ward ? Mathf.Min(most, ResolveLeft + _config.RegainRate * feeding * deltaTime) : ResolveLeft;
        }

        /// <summary>An attack of hers is over, she stands on the ground, and no second one follows it.</summary>
        public bool Recovering => TryMove(out LordMove move) && EndsWithIt && PhaseTime > move.HitTo + 0.05f && Phase != LordPhase.Heel && Phase != LordPhase.Butt;

        /// <summary>
        /// An echo's blow throws her now: on guard, while she still winds up, or after a blow of hers. Not in the air, not in the middle of one, and
        /// not once her next ward waits.
        /// </summary>
        bool Shaken => _warded >= Stage && (OnGuard || Recovering || Phase != LordPhase.Leap && TryMove(out LordMove move) && PhaseTime < move.Lock);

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
            _answerTo = _thirsty = -1;
            _heelRest = _echoRest = _hold = 0f;
            _roomShare = 1f;
        }

        /// <summary>Who stands still, who stands behind her, who drinks, and how long ago each of them struck.</summary>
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
                Notice(player, foe, offset.magnitude);
                if (!player.Alive)
                {
                    foe.Still = foe.Behind = foe.LeftAlone = 0f;
                    continue;
                }

                foe.LeftAlone = Attacking && player.Id == _targetId ? 0f : foe.LeftAlone + (OnGuard || Attacking ? deltaTime : 0f);

                Living++;
                bool stays = (at - foe.At).magnitude <= _config.StillRadius;
                foe.Still = stays ? foe.Still + deltaTime : 0f;
                foe.At = stays ? foe.At : at;
                bool behind = offset.magnitude <= _config.HeelReach && Vector2.Angle(Facing, offset) >= _config.HeelFrom;
                foe.Behind = behind && Phase != LordPhase.Open ? foe.Behind + deltaTime : 0f;
            }
        }

        /// <summary>Somebody begins to drink: every other time she goes for them as soon as she is on guard, if they still drink then.</summary>
        void Notice(in BossTarget player, Foe foe, float distance)
        {
            bool drinks = player.Alive && player.Drinking;
            if (drinks && !foe.Drinks && Dueling && distance <= _config.DrinkReach && _dice.NextDouble() < _config.DrinkAnswer)
            {
                _thirsty = player.Id;
            }
            else if (!drinks && _thirsty == player.Id)
            {
                _thirsty = -1;
            }

            foe.Drinks = drinks;
        }

        static float Later(float since, float deltaTime) => since < Never ? since + deltaTime : Never;

        /// <summary>The butt of the shaft: forward at whoever struck on at her guard, backward at whoever stands behind her. True if she does it now.</summary>
        bool Answer(IReadOnlyList<BossTarget> players)
        {
            if (!OnGuard && !Recovering || _warded < Stage || Winded)
            {
                return false;
            }

            int behind = -1;
            foreach (BossTarget player in players)
            {
                if (_heelRest <= 0f && player.Alive && FoeOf(player.Id).Behind >= _config.HeelNotice && (behind < 0 || LeftLonger(player.Id, behind)))
                {
                    behind = player.Id;
                }
            }

            if (behind >= 0)
            {
                Strike(LordPhase.Heel, behind);
                return true;
            }

            if (_answerTo < 0 || !Find(players, _answerTo, out Vector2 to) || to.magnitude > _config.ButtReach + _config.Size)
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
            _stoodOpen = false;
            _heelRest = BossNumbers.Rest(_config.HeelRest);
            _after = OnGuard ? _targetId : -1;
            _targetId = at;
            _attacks[(int)kind]++;
            if (Chain.GoesOn)
            {
                Chain.Attack((float)_dice.NextDouble()); // it goes on with a row, but begins none
            }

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

        /// <summary>Against three or four she goes by who has had the least of her; one of two is simply the other one.</summary>
        bool LeftLonger(int id, int than) => Living > 2 && FoeOf(id).LeftAlone > FoeOf(than).LeftAlone;

        /// <summary>Whom of three or four she has left alone longest: their place in the list, or -1.</summary>
        /// <param name="fighting">Only among those who have struck her lately.</param>
        int LeftLongest(IReadOnlyList<BossTarget> players, bool fighting)
        {
            int longest = -1;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Alive && (!fighting || FoeOf(players[i].Id).SinceStruck <= _config.IdleAfter) && (longest < 0 || LeftLonger(players[i].Id, players[longest].Id)))
                {
                    longest = i;
                }
            }

            return longest;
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
