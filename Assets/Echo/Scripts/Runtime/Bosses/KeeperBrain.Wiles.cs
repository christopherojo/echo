using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What keeps skilled players awake: a blow held back at the top of its wind-up, strings that end in another way than the last time, an answer
    /// for whoever drinks or only runs. All of it with the full warning; none of it while a test has asked for one attack or attacks stand
    /// alone. And the other way round: their echoes wear him down until he can't hold himself.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        readonly Dictionary<int, float> _keepsAway = new Dictionary<int, float>();
        readonly HashSet<int> _drinks = new HashSet<int>();
        int _drinker = -1;
        float _hold;
        float _holdAt;
        int _breaksAfter = -1;
        bool _links;

        bool HasWiles => HasRows && Wanted == null;

        /// <summary>From here on he holds blows back: they have seen each of them often enough.</summary>
        bool KnowsThem => Part != KeeperPart.Pole || Spent >= 0.5f;

        /// <summary>He stands there with his weapon raised and lets them wait.</summary>
        public bool IsHolding => _hold > 0f && Time >= _holdAt - 0.0001f;

        /// <summary>Of its own dice: with the same seed everything else stays as it is.</summary>
        float Luck() => (float)_rowDice.NextDouble();

        /// <summary>The weight of something that belongs only to a real fight, or to a test that has asked for it.</summary>
        float Wile(KeeperAct act, float weight) => Wanted == act ? Mathf.Max(weight, 1f) : HasRows ? weight : 0f;

        void ClearWiles()
        {
            _keepsAway.Clear();
            _drinks.Clear();
            _drinker = -1;
            _hold = 0f;
            _breaksAfter = -1;
            _links = false;
        }

        // ---- Held back ------------------------------------------------------------------------------------------------------

        /// <summary>How far an act gets in so much of its time: while he holds a blow back none of it passes.</summary>
        float Goes(float time)
        {
            float until = Mathf.Max(0f, _holdAt - Time);
            if (_hold <= 0f || time <= until)
            {
                return time;
            }

            float held = Mathf.Min(_hold, time - until);
            _hold -= held;
            return time - held;
        }

        /// <summary>A blow so long away in the act's own time comes later if he holds it back before.</summary>
        float Held(float left) => left > 0f && _hold > 0f && Time + left > _holdAt ? left + _hold : left;

        /// <summary>As an attack begins it is settled how it ends, and whether he holds its great blow back. He never does both.</summary>
        void ChoosesItsEnd(KeeperAct act)
        {
            if (!HasWiles)
            {
                return;
            }

            if (act == KeeperAct.Dance && Luck() < _config.DanceSnatches)
            {
                _breaksAfter = 1;
                return;
            }

            if (act == KeeperAct.Flail && Luck() < _config.FlailBreaks)
            {
                _breaksAfter = Luck() < 0.5f ? 1 : 2;
                return;
            }

            float before = act switch
            {
                KeeperAct.Swing => KeeperMoves.ActTime(act, KeeperMoves.PoleFrames(act).x / 30f, _config.SwingPace) - 0.42f,
                KeeperAct.Drop => KeeperMoves.DropFrom - 0.42f,
                KeeperAct.Dance => KeeperMoves.Dance[2].x - 0.45f,
                KeeperAct.Flail => KeeperMoves.Flail[3] - 0.5f,
                KeeperAct.Stamp => KeeperMoves.StampAt - 0.5f,
                _ => 0f,
            };
            if (before > 0f && KnowsThem && Luck() < _config.HoldsBack)
            {
                _holdAt = before;
                _hold = Mathf.Lerp(_config.HoldsFor.x, _config.HoldsFor.y, Luck()) * _pace;
            }
        }

        /// <summary>The string goes on with something else at once. It is still the same attack of its row.</summary>
        void LinksTo(KeeperAct act)
        {
            _links = true;
            Attack(act);
            _links = false;
        }

        // ---- Whoever runs, and whoever drinks -------------------------------------------------------------------------------

        void Minds(in BossTarget player, float dt)
        {
            bool away = player.Alive && (Flat(player) - Position).magnitude > _config.RunsFar;
            _keepsAway[player.Id] = away ? (_keepsAway.TryGetValue(player.Id, out float before) ? before : 0f) + dt : 0f;
            if (!player.Drinking || !player.Alive)
            {
                _drinks.Remove(player.Id);
                _drinker = _drinker == player.Id ? -1 : _drinker;
            }
            else if (_drinks.Add(player.Id) && HasWiles && Luck() < _config.AnswersDrink)
            {
                _drinker = player.Id;
            }
        }

        /// <summary>They have kept out of his reach for a while: that is a job for something he can throw.</summary>
        bool Runs(in BossTarget player) => _keepsAway.TryGetValue(player.Id, out float time) && time >= _config.RunsFor;

        /// <summary>Somebody drinks where one of his attacks reaches them anyway: that one comes now. Who drinks far off, or behind him, is left alone.</summary>
        bool AnswersWhoeverDrinks()
        {
            if (_drinker < 0 || !HasWiles || IsWeary || !TryFind(_drinker, out BossTarget who) || !who.Alive)
            {
                return false;
            }

            Vector2 off = Flat(who) - Position;
            float far = off.magnitude;
            if (Vector2.Angle(Forward, off) > 110f)
            {
                return false;
            }

            KeeperAct? act = Part switch
            {
                KeeperPart.Pole => IsForCasting(far) ? KeeperAct.Cast : far > 1f && far < 3.8f ? KeeperAct.Drop : (KeeperAct?)null,
                KeeperPart.Hooks => IsForFetching(far) ? KeeperAct.Fetch : far < DanceNear ? KeeperAct.Dance : (KeeperAct?)null,
                KeeperPart.Crown => far <= _config.PounceFar ? KeeperAct.Pounce : (KeeperAct?)null,
                _ => _pasts.Count > 0 ? null : _leapRest <= 0f && (Flat(who) - EchoMiddle).magnitude < _config.LeapFar ? KeeperAct.Leap : far < _config.Palm.Reach - 1f ? KeeperAct.Palm : (KeeperAct?)null,
            };
            if (act == null)
            {
                return false;
            }

            TargetId = _drinker;
            _drinker = -1;
            _leftArc = false;
            if (Part == KeeperPart.Hooks)
            {
                StartHooks(act.Value);
            }
            else if (Part == KeeperPart.Echo)
            {
                BeginAsEcho(act.Value);
            }
            else
            {
                Attack(act.Value);
            }

            return true;
        }

        // ---- Their echoes wear him down -------------------------------------------------------------------------------------

        /// <summary>He could stand open now: he is neither open already, nor becoming somebody else, nor in the air or outside.</summary>
        public bool CanBeStrained => CanBeStruck && Lift <= 0f && !IsDark && !IsChanging && Act != KeeperAct.Rally && Act != KeeperAct.Rouse && !IsWeary;

        /// <summary>The splinters their echoes have left in him all strike in: he stands open, as after a parry. False if he can't now.</summary>
        public bool OpensByStrain()
        {
            if (!CanBeStrained)
            {
                return false;
            }

            OpenUp(KeeperOpening.Strained);
            return true;
        }
    }
}
