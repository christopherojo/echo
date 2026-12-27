using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// A simulated player against the double, through the same buttons as anybody. It sees what is on the screen: the pose, the open
    /// breast, and how much its last blows did. How often it answers right is its skill.
    /// </summary>
    sealed class DoubleSparring
    {
        internal enum Way
        {
            /// <summary>Answers, waits for openings, and uses whatever still gets through.</summary>
            Duel,

            /// <summary>Answers and waits as well, but mostly does the light combo and the plain heavy.</summary>
            Habit,

            /// <summary>Nothing but the jumping heavy.</summary>
            Smash,

            /// <summary>Nothing but light cuts.</summary>
            Mash,
        }

        /// <summary>Buttons held from and until (s) after a move began, and when it is over.</summary>
        static readonly Dictionary<GuardMove, ((Act act, float from, float to)[] holds, float over, float meets, float reach)> Hands = new Dictionary<GuardMove, ((Act, float, float)[], float, float, float)>
        {
            [GuardMove.LightCombo] = (new[] { (Act.Light, 0f, 0.06f), (Act.Light, 0.4f, 0.46f), (Act.Light, 0.78f, 0.84f) }, 1.5f, 0.25f, 1.7f),
            [GuardMove.Heavy] = (new[] { (Act.Heavy, 0f, 0.06f) }, 0.7f, 0.26f, 1.7f),
            [GuardMove.ChargedHeavy] = (new[] { (Act.Heavy, 0f, 0.55f) }, 1.1f, 0.8f, 1.7f),
            [GuardMove.JumpingHeavy] = (new[] { (Act.Jump, 0f, 0.08f), (Act.Heavy, 0.24f, 0.32f) }, 1.1f, 0.6f, 1.6f),
            [GuardMove.Aerial] = (new[] { (Act.Jump, 0f, 0.08f), (Act.Light, 0.14f, 0.22f) }, 0.9f, 0.35f, 1.7f),
            [GuardMove.DashSlash] = (new[] { (Act.Roll, 0f, 0.06f), (Act.Light, 0.12f, 0.2f) }, 0.95f, 0.4f, 3.4f),
            [GuardMove.RollingLunge] = (new[] { (Act.Roll, 0f, 0.06f), (Act.Heavy, 0.12f, 0.2f) }, 1.05f, 0.45f, 3.8f),
        };

        static readonly float[] Worth = { 34f, 15f, 30f, 18f, 26f, 14f, 14f };

        readonly DoubleFight _fight;
        readonly int _who;
        readonly System.Random _dice;
        readonly Dictionary<string, bool> _will = new Dictionary<string, bool>();
        GuardMove? _doing;
        float _since, _rollRest, _parryRest, _clock;

        public Way Fights = Way.Duel;
        public float Skill = 0.85f;
        public float React = 0.2f;

        public DoubleSparring(DoubleFight fight, int who, int seed)
        {
            _fight = fight;
            _who = who;
            _dice = new System.Random(seed * 31 + who);
        }

        public string Did { get; private set; } = "";

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        bool Will(string what, float chance)
        {
            if (!_will.TryGetValue(what, out bool will))
            {
                _will[what] = will = _dice.NextDouble() < chance;
            }

            return will;
        }

        public void Play(TestControls hands, PlayerController me, PlayerController partner)
        {
            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            DoubleBrain brain = _fight.Brain;
            float dt = Time.deltaTime;
            _rollRest -= dt;
            _parryRest -= dt;
            _clock += dt;
            if (me.IsDead || _fight.Stage != DoubleStage.Fighting)
            {
                _doing = null;
                return;
            }

            Vector2 at = Flat(me.transform.position), to = brain.Body.At - at;
            if (Fights == Way.Smash || Fights == Way.Mash)
            {
                Spam(hands, to);
                return;
            }

            if (me.IsStunned)
            {
                _doing = null;
                return;
            }

            if (Answer(hands, at, brain))
            {
                _doing = null;
                return;
            }

            if (_doing.HasValue)
            {
                Go(hands, to);
                return;
            }

            float open = brain.IsOpen ? brain.Body.Lasts - brain.Body.Time : 0f;
            if (partner != null && partner.IsDead && open < 0.8f)
            {
                Did = "help";
                Vector2 way = Flat(partner.transform.position) - at;
                hands.Stick = way.magnitude > 1.4f ? way.normalized : Vector2.zero;
                return;
            }

            if (brain.IsOpen && brain.Body.Time > React * 0.6f)
            {
                Did = "open";
                Choose(hands, to, open, brain);
                return;
            }

            // Behind it while it is busy with the other one.
            bool busy = brain.Body.Act == DoubleAct.Attack && brain.Body.Stroke.Target != _who && partner != null;
            if (busy && Will("back" + brain.Body.Stroke.GetHashCode(), Fights == Way.Duel ? 0.7f : 0.35f))
            {
                Did = "back";
                Vector2 behind = brain.Body.At - brain.Body.Forward * 1.3f - at;
                if (behind.magnitude > 0.5f)
                {
                    hands.Stick = behind.normalized;
                }
                else
                {
                    Start(hands, GuardMove.Heavy, to);
                }

                return;
            }

            Did = "wait";
            float near = to.magnitude;
            Vector2 round = new Vector2(to.y, -to.x).normalized * (_who == 0 ? 1f : -1f);
            hands.Stick = near > 5.5f ? to.normalized : near < 2.6f ? (-to.normalized + round).normalized : round * 0.4f;
        }

        // ---- Striking -------------------------------------------------------------------------------------------------------

        void Start(TestControls hands, GuardMove move, Vector2 to)
        {
            _doing = move;
            _since = 0f;
            Go(hands, to);
        }

        void Go(TestControls hands, Vector2 to)
        {
            ((Act act, float from, float till)[] holds, float over, _, _) = Hands[_doing.Value];
            hands.Stick = to.normalized * (to.magnitude > 1.5f ? 1f : 0.3f);
            foreach ((Act act, float from, float till) in holds)
            {
                hands.Held |= _since >= from && _since < till ? act : Act.None;
            }

            _since += Time.deltaTime;
            if (_since > over)
            {
                _doing = null;
            }
        }

        void Choose(TestControls hands, Vector2 to, float open, DoubleBrain brain)
        {
            float far = to.magnitude, best = 0f;
            GuardMove? move = null;
            for (int i = 0; i < MoveLedger.Attacks; i++)
            {
                var one = (GuardMove)i;
                (_, _, float meets, float reach) = Hands[one];
                float comes = Mathf.Max(0f, far - reach) / 7f + meets;
                if (comes > open || far > reach + 0.4f)
                {
                    continue;
                }

                bool favourite = one == GuardMove.LightCombo || one == GuardMove.Heavy;
                float liking = Fights == Way.Duel ? brain.Memory.Through(_who, one) * (0.6f + 0.8f * (float)_dice.NextDouble())
                    : favourite ? 0.7f + (float)_dice.NextDouble() : 0.9f * (float)_dice.NextDouble();
                float worth = Worth[i] * (one == GuardMove.LightCombo && open < 1f ? 0.5f : 1f) * liking;
                if (worth > best)
                {
                    (best, move) = (worth, one);
                }
            }

            if (move.HasValue)
            {
                Start(hands, move.Value, to);
            }
            else
            {
                hands.Stick = far > 1.5f ? to.normalized : Vector2.zero;
            }
        }

        void Spam(TestControls hands, Vector2 to)
        {
            Did = "spam";
            hands.Stick = to.normalized * (to.magnitude > 1.7f ? 1f : 0.3f);
            if (to.magnitude > 3f)
            {
                return;
            }

            float t = Mathf.Repeat(_clock, Fights == Way.Smash ? 1.05f : 0.4f);
            hands.Held = Fights == Way.Mash ? t < 0.07f ? Act.Light : Act.None : t < 0.1f ? Act.Jump : t > 0.24f && t < 0.34f ? Act.Heavy : Act.None;
        }

        // ---- Answering ------------------------------------------------------------------------------------------------------

        bool Answer(TestControls hands, Vector2 at, DoubleBrain brain)
        {
            foreach (DoubleFighter who in new[] { brain.Body, brain.Twin }.Concat(brain.Playing))
            {
                if (who.Act == DoubleAct.Riposte || who.Act == DoubleAct.Snap)
                {
                    float left = (who.Act == DoubleAct.Riposte ? _fight.Config.RiposteTime : _fight.Config.SnapTime) - who.Time;
                    if (left > 0f && left < 0.1f && (who.At - at).magnitude < 3f && Will("quick" + who.Act + Mathf.RoundToInt((Time.time - who.Time) * 10f), Skill * 0.7f))
                    {
                        Parry(hands);
                        return true;
                    }

                    continue;
                }

                if (who.Act == DoubleAct.Attack && Answer(hands, at, who, who.Stroke))
                {
                    return true;
                }
            }

            return false;
        }

        bool Answer(TestControls hands, Vector2 at, DoubleFighter who, DoubleStroke stroke)
        {
            int next = stroke.Next;
            DoubleBlow blow = stroke.AllBlows[next];
            float left = blow.At - stroke.Time;
            Vector2 off = at - who.At;
            float far = off.magnitude;
            bool mine = stroke.Target == _who;
            string key = stroke.GetHashCode() + "." + next;
            if (left < -0.02f || stroke.Time < React || far > (mine ? 7.5f : blow.Reach + 1.6f) || !Will("see" + key, Skill))
            {
                return false;
            }

            Vector2 away = far > 0.05f ? off / far : -who.Forward, aside = new Vector2(who.Forward.y, -who.Forward.x);
            aside = Vector2.Dot(off, aside) >= 0f ? aside : -aside;
            Did = "answers " + stroke.Move;
            switch (stroke.Move)
            {
                case GuardMove.ChargedHeavy:
                    float late = stroke.Flash(1) - stroke.Time;
                    if (who.IsBody && far < 2.6f && late > 0.3f && Will("break" + key, 0.55f))
                    {
                        hands.Stick = -away;
                        hands.Held = _since > 0.15f ? Act.Heavy : Act.None;
                        _since = _since > 0.2f ? 0f : _since + Time.deltaTime;
                        return true;
                    }

                    hands.Stick = (away + aside).normalized;
                    Roll(hands, left < 0.25f && far < blow.Reach + 0.5f);
                    return true;
                case GuardMove.JumpingHeavy:
                    // Out from under it, behind.
                    if (left > 0.55f)
                    {
                        return false;
                    }

                    hands.Stick = far > 0.4f ? away : -who.Forward;
                    return true;
                case GuardMove.LightCombo when Will("off" + stroke.GetHashCode(), 0.25f) && next > 0:
                    hands.Stick = away;
                    return true;
                case GuardMove.Heavy when Will("aside" + key, 0.5f):
                case GuardMove.RollingLunge when Will("aside" + key, 0.6f):
                case GuardMove.Aerial when Will("aside" + key, 0.3f):
                    if (left > 0.36f)
                    {
                        return false;
                    }

                    hands.Stick = Flee(at, aside);
                    Roll(hands, left < 0.2f && far < blow.Reach && Mathf.Abs(Vector2.Dot(off, aside)) < 0.9f);
                    return true;
                default:
                    if (left > (stroke.ComesFromBehind ? 0.45f : 0.3f))
                    {
                        return false;
                    }

                    // A parry has to face the blow.
                    hands.Stick = far > 0.8f ? -away * 0.3f : Vector2.zero;
                    if (left < 0.1f && far < blow.Reach + 0.8f)
                    {
                        Parry(hands);
                    }

                    return true;
            }
        }

        /// <summary>Not into the wall.</summary>
        Vector2 Flee(Vector2 at, Vector2 way) => (at + way * 2.5f - Flat(_fight.transform.position)).magnitude > _fight.Radius - 0.6f ? -way : way;

        void Roll(TestControls hands, bool now)
        {
            if (now && _rollRest <= 0f)
            {
                hands.Held = Act.Roll;
                _rollRest = 0.7f;
            }
        }

        void Parry(TestControls hands)
        {
            if (_parryRest <= 0f)
            {
                hands.Held = Act.Parry;
                _parryRest = 0.35f;
            }
        }
    }
}
