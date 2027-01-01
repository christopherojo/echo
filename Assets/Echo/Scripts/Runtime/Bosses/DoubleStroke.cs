using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How its light combo ends. One sees which by its body, after the second cut.</summary>
    public enum DoubleEnding
    {
        /// <summary>A quick cut all round it. Whoever parries that opens it.</summary>
        Round,

        /// <summary>Drawn back over its shoulder, straight down: no blade holds it. Out of its way.</summary>
        Heavy,

        /// <summary>The cut all round isn't the last: a fourth follows, and only that one opens it.</summary>
        Fourth,
    }

    /// <summary>One blow of a <see cref="DoubleStroke"/>.</summary>
    public readonly struct DoubleBlow
    {
        /// <summary>From the beginning of the stroke (s).</summary>
        public readonly float At;
        public readonly float Damage;
        public readonly float Reach;

        /// <summary>Degrees to each side, or metres to each side of a straight line.</summary>
        public readonly float Half;
        public readonly bool Straight;
        public readonly bool Parryable;

        /// <summary>A parry opens it. One that doesn't is only stopped, and it goes on with whatever it does (N305).</summary>
        public readonly bool Opens;

        public DoubleBlow(float at, float damage, float reach, float half, bool straight = false, bool parryable = true, bool opens = false)
        {
            At = at;
            Damage = damage;
            Reach = reach;
            Half = half;
            Straight = straight;
            Parryable = parryable;
            Opens = opens;
        }

        /// <summary>True if somebody at <paramref name="off"/> from it is in the way.</summary>
        public bool Reaches(Vector2 off, Vector2 forward)
        {
            if (Straight)
            {
                float along = Vector2.Dot(off, forward);
                return along > -0.2f && along <= Reach && Mathf.Abs(off.x * forward.y - off.y * forward.x) <= Half;
            }

            // Whoever stands almost inside it is hit on every side.
            return off.magnitude <= Reach && (Half >= 180f || off.magnitude < 0.5f || Vector2.Angle(off, forward) <= Half);
        }
    }

    /// <summary>The round floor it fights on.</summary>
    public readonly struct DoubleGround
    {
        public readonly Vector2 Middle;
        public readonly float Radius;

        public DoubleGround(Vector2 middle, float radius)
        {
            Middle = middle;
            Radius = radius;
        }

        public Vector2 Inside(Vector2 at) => Middle + Vector2.ClampMagnitude(at - Middle, Radius);
    }

    /// <summary>
    /// One of the players' attacks as the double does it, engine-free: when it moves, turns, rises and strikes. It aims until shortly before
    /// each blow; from then on its way and its direction are fixed, and can be repeated exactly by an echo.
    /// </summary>
    public sealed class DoubleStroke
    {
        /// <summary>What is left of its movement after the last blow, before it is open (s).</summary>
        const float Tail = 0.14f;

        /// <summary>How fast it whips round out of a roll (degrees per second).</summary>
        const float WhipTurn = 1600f;

        /// <summary>The step into a cut out of a roll ends this near to them (m), and sets off this long before the blow (s).</summary>
        const float StepsTo = 1.25f, StepsFrom = 0.14f;

        readonly DoubleConfig _config;
        readonly DoubleConfig.Attack _attack;
        readonly DoubleBlow[] _blows;
        readonly Vector2[] _to;
        readonly float[] _headings;
        readonly float _windup;
        readonly bool _repeats;
        Vector2 _from;
        Vector2 _origin;
        int _step;
        float _side = 1f;
        float _stride;

        /// <param name="scale">Of the damage; less for an echo's.</param>
        /// <param name="haste">Of the wind-up; the second of two in a row comes sooner.</param>
        /// <param name="rolled">It has just rolled past somebody: there is always a moment to turn round in (N316), but not a long one (N350).</param>
        /// <param name="late">It holds its blow back for longer.</param>
        /// <param name="ending">Of a light combo.</param>
        /// <param name="help">What an echo has just done for it: its own wind-up is over then.</param>
        public DoubleStroke(DoubleConfig config, GuardMove move, DoubleRhythm rhythm, int style, int target, float scale = 1f, float haste = 1f, bool rolled = false, bool late = false,
            DoubleEnding ending = DoubleEnding.Round, DoubleHelp help = DoubleHelp.None)
        {
            _config = config;
            _attack = config.For(move);
            Move = move;
            Rhythm = rhythm;
            Style = style;
            Target = target;
            Scale = scale;
            // The dash slash rolls past them itself.
            ComesFromBehind = rolled || move == GuardMove.DashSlash;
            float least = (!ComesFromBehind ? 0f : late ? config.AfterRollLate : config.AfterRoll) + (move == GuardMove.DashSlash ? config.DashRollTime : 0f);
            Ending = move == GuardMove.LightCombo ? ending : DoubleEnding.Round;
            Help = help;
            float held = _attack.Windup * haste * (rhythm == DoubleRhythm.Held ? config.HeldWindup : 1f) + (late && !ComesFromBehind ? config.HeldBack : 0f);
            _windup = help == DoubleHelp.Struck ? config.StruckWindup : help == DoubleHelp.Thrown ? config.ThrownWindup : Mathf.Max(least, held);
            Travel = help == DoubleHelp.Struck ? config.StruckTravel : help == DoubleHelp.Thrown ? config.ThrownTravel : _attack.Travel;
            _blows = Blows();
            _to = new Vector2[_blows.Length];
            _headings = new float[_blows.Length];
            HitBy = new int[_blows.Length];
        }

        /// <summary>The same once more, from the same spot in the same way.</summary>
        public DoubleStroke(DoubleStroke of, int style, float scale)
            : this(of._config, of.Move, of.Rhythm, style, of.Target, scale, of._windup / (of._attack.Windup * (of.Rhythm == DoubleRhythm.Held ? of._config.HeldWindup : 1f)),
                ending: of.Ending, help: of.Help)
        {
            _repeats = true;
            ComesFromBehind = of.ComesFromBehind;
            _stride = of._stride;
            _from = _origin = of._from;
            of._to.CopyTo(_to, 0);
            of._headings.CopyTo(_headings, 0);
        }

        public GuardMove Move { get; }
        public DoubleRhythm Rhythm { get; }
        public int Style { get; }
        public int Target { get; }
        public float Scale { get; }

        public DoubleEnding Ending { get; }
        public DoubleHelp Help { get; }

        /// <summary>The furthest it carries itself while winding up (m).</summary>
        public float Travel { get; }

        /// <summary>Blades stand in front of this charge: whoever strikes it from there is answered.</summary>
        public bool IsGuarded { get; internal set; }

        /// <summary>It rolls past somebody before its first blow, or has just done so.</summary>
        public bool ComesFromBehind { get; }

        /// <summary>From its first pose (s).</summary>
        public float Time { get; private set; }

        /// <summary>From its first pose to the first blow (s).</summary>
        public float Windup => _blows[0].At;
        public Vector2 From => _from;
        public DoubleBlow[] AllBlows => _blows;

        /// <summary>For each blow the players it has already met, as bits.</summary>
        public int[] HitBy { get; }

        public float Length => _blows[_blows.Length - 1].At + Tail;
        public bool IsOver => Time >= Length;

        /// <summary>The number of the blow that comes next or is under way.</summary>
        public int Next
        {
            get
            {
                int next = 0;
                while (next < _blows.Length - 1 && Time > _blows[next].At + _config.BlowTime)
                {
                    next++;
                }

                return next;
            }
        }

        /// <summary>A charge can be broken until its second flash.</summary>
        public bool CanBeBroken => Move == GuardMove.ChargedHeavy && Help == DoubleHelp.None && Time < Flash(1);

        /// <summary>When its blade flashes for the first or the second time.</summary>
        public float Flash(int which) => (which == 0 ? _config.FirstFlash : _config.SecondFlash) * _windup / _attack.Windup;

        DoubleBlow[] Blows()
        {
            switch (Move)
            {
                case GuardMove.LightCombo:
                    float second = _windup + _config.SecondCut, third = second + _config.ThirdCut;
                    var cuts = new List<DoubleBlow>
                    {
                        new DoubleBlow(_windup, _attack.Damage, _attack.Reach, _attack.Half),
                        new DoubleBlow(second, _attack.Damage, _attack.Reach, _attack.Half),
                    };
                    if (Ending == DoubleEnding.Heavy)
                    {
                        cuts.Add(new DoubleBlow(second + _config.HeavyEnd, _config.HeavyEndDamage, _config.HeavyEndReach, _config.HeavyEndHalf, straight: true, parryable: false));
                        return cuts.ToArray();
                    }

                    cuts.Add(new DoubleBlow(third, _config.ThirdDamage, _config.ThirdReach, 180f, opens: Ending == DoubleEnding.Round));
                    if (Ending == DoubleEnding.Fourth)
                    {
                        cuts.Add(new DoubleBlow(third + _config.FourthCut, _attack.Damage, _attack.Reach, _attack.Half, opens: true));
                    }

                    return cuts.ToArray();
                case GuardMove.JumpingHeavy:
                    return new[] { new DoubleBlow(_windup + _config.DiveTime, _attack.Damage, _attack.Reach, 180f, parryable: false) };
                case GuardMove.ChargedHeavy:
                    return new[] { new DoubleBlow(_windup, _attack.Damage, _attack.Reach, _attack.Half, parryable: false) };
                case GuardMove.Heavy:
                case GuardMove.RollingLunge:
                    // The first of two is only stopped: the second one comes.
                    return new[] { new DoubleBlow(_windup, _attack.Damage, _attack.Reach, _attack.Half, straight: true, opens: Rhythm != DoubleRhythm.Twice) };
                default:
                    return new[] { new DoubleBlow(_windup, _attack.Damage, _attack.Reach, _attack.Half) };
            }
        }

        // ---- Its way --------------------------------------------------------------------------------------------------------

        /// <summary>When it sets out towards the place of a blow, when it gets there, and from when on nothing changes any more.</summary>
        void Way(int blow, out float sets, out float there, out float locks)
        {
            float at = _blows[blow].At;
            switch (Move)
            {
                case GuardMove.LightCombo:
                    sets = blow == 0 ? at * 0.35f : _blows[blow - 1].At + 0.1f;
                    there = at - 0.05f;
                    locks = at - (blow == 2 ? Ending == DoubleEnding.Heavy ? 0.2f : 0.16f : 0.12f);
                    break;
                case GuardMove.Heavy:
                    (sets, there, locks) = (at * 0.4f, at - 0.1f, at - 0.18f);
                    break;
                case GuardMove.ChargedHeavy when Help == DoubleHelp.Struck:
                    // Its way is fixed as soon as the echo has struck the blade, and then it comes in one go.
                    (sets, there, locks) = (0.03f, at - 0.04f, 0.1f);
                    break;
                case GuardMove.ChargedHeavy:
                    (sets, there, locks) = (0.12f, at - 0.12f, at - 0.2f);
                    break;
                case GuardMove.JumpingHeavy:
                    // Held in the air it drifts after you for longer, and stands still for just as long before it dives.
                    there = locks = Mathf.Max(_config.RiseTime, _windup - (_attack.Windup - _config.RiseTime));
                    sets = 0.02f;
                    break;
                case GuardMove.RollingLunge:
                    (sets, there, locks) = (0.04f, _attack.Windup - 0.12f, at - 0.13f);
                    break;
                case GuardMove.DashSlash:
                    (sets, there, locks) = (0.04f, _config.DashRollTime, at - StepsFrom);
                    break;
                default:
                    (sets, there, locks) = (0.02f, at - 0.04f, at - 0.14f);
                    break;
            }
        }

        /// <summary>Where a blow should be struck from.</summary>
        Vector2 Spot(Vector2 from, Vector2 target)
        {
            Vector2 off = target - from;
            float distance = off.magnitude;
            Vector2 way = distance > 0.01f ? off / distance : Vector2.up;
            switch (Move)
            {
                case GuardMove.JumpingHeavy:
                    return from + way * Mathf.Min(distance, Travel);
                case GuardMove.DashSlash:
                    // Past them, close by their side, and round behind.
                    return from + Vector2.ClampMagnitude(off + way * 1.35f + new Vector2(way.y, -way.x) * (0.45f * _side), _attack.Travel);
                case GuardMove.RollingLunge:
                    // To where the thrust begins, and that is backwards from somebody who stands close.
                    return from + way * Mathf.Clamp(distance - 2.8f, -2f, _attack.Travel);
                default:
                    return from + way * Mathf.Clamp(distance - 1.25f, 0f, Travel);
            }
        }

        /// <summary>0 to 1: how much of a stretch is behind it.</summary>
        static float Gone(float t, float sets, float there) => Mathf.SmoothStep(0f, 1f, (t - sets) / Mathf.Max(0.02f, there - sets));

        public void Begin(Vector2 at, float heading, float side)
        {
            _side = side;
            if (_repeats)
            {
                return;
            }

            _from = _origin = at;
            for (int i = 0; i < _to.Length; i++)
            {
                _to[i] = at;
                _headings[i] = heading;
            }
        }

        /// <summary>Goes on by one tick and moves its body along.</summary>
        /// <param name="target">Where the one it strikes at stands; an echo doesn't look.</param>
        public void Tick(float dt, Vector2 target, ref Vector2 at, ref float heading, DoubleGround ground)
        {
            float before = Time;
            Time += dt;
            int step = Step(before);
            if (step != _step)
            {
                _step = step;
                _origin = at;
            }

            Way(_step, out float sets, out float there, out float locks);
            bool past = Move == GuardMove.DashSlash;
            if (!_repeats && before < locks)
            {
                bool rolls = past && before < there;
                _to[_step] = past && !rolls ? _to[_step] : ground.Inside(Spot(_origin, target));
                Vector2 off = target - (rolls ? _to[_step] : at);
                _stride = past ? Mathf.Clamp(off.magnitude - StepsTo, 0f, _config.DashStep) : 0f;
                if (off.sqrMagnitude > 0.04f)
                {
                    float wanted = Heading(off);
                    _headings[_step] = past ? wanted : Mathf.MoveTowardsAngle(heading, wanted, _config.AimTurn * dt);
                }
            }

            if (past && Time < there)
            {
                // Out of the roll it whips round, and the blade goes flat through where it came from.
                Vector2 way = _to[_step] - at;
                heading = way.sqrMagnitude > 0.04f ? Mathf.MoveTowardsAngle(heading, Heading(way), WhipTurn * dt) : heading;
            }
            else
            {
                heading = past ? Mathf.MoveTowardsAngle(heading, _headings[_step], WhipTurn * dt)
                    : _repeats ? Mathf.MoveTowardsAngle(heading, _headings[_step], _config.AimTurn * dt) : _headings[_step];
            }

            float left = 1f - Gone(before, sets, there);
            if (left > 0.0001f)
            {
                at += (_to[_step] - at) * ((Gone(Time, sets, there) - Gone(before, sets, there)) / left);
            }

            if (past)
            {
                // A step into the cut: backing off isn't enough.
                float begins = _windup - StepsFrom, takes = StepsFrom - 0.02f;
                float stepped = Mathf.Clamp01((Time - begins) / takes) - Mathf.Clamp01((before - begins) / takes);
                at = ground.Inside(at + Forward(heading) * (_stride * stepped));
            }
            else if (Move == GuardMove.RollingLunge)
            {
                // The thrust carries it on, along the line that is fixed by then.
                float thrust = Mathf.Clamp01((Time - _windup) / 0.1f) - Mathf.Clamp01((before - _windup) / 0.1f);
                at = ground.Inside(at + Forward(heading) * (1.5f * thrust));
            }
        }

        /// <summary>The blow it is on its way to at a time.</summary>
        int Step(float time)
        {
            int step = 0;
            while (step < _blows.Length - 1 && time > _blows[step].At + 0.06f)
            {
                step++;
            }

            return step;
        }

        /// <summary>Its feet over the floor.</summary>
        public float Height(float time)
        {
            if (Move == GuardMove.JumpingHeavy)
            {
                float up = Mathf.Sin(Mathf.Clamp01(time / _config.RiseTime) * Mathf.PI * 0.5f);
                float down = Mathf.Clamp01((time - _windup) / _config.DiveTime);
                return _config.HangHeight * up * (1f - down * down);
            }

            if (Move == GuardMove.Aerial)
            {
                float land = _windup + 0.2f, rise = Mathf.Clamp01(time / (_attack.Windup * 0.6f));
                float fall = Mathf.Clamp01((time - _windup) / (land - _windup));
                return 0.95f * Mathf.Sin(rise * Mathf.PI * 0.5f) * (1f - fall * fall);
            }

            return 0f;
        }

        public static Vector2 Forward(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));

        /// <summary>North is 0, east 90, as the world turns.</summary>
        public static float Heading(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
    }
}
