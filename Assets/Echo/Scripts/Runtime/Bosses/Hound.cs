using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What one Hound does with its body. Named after its clips where one act is one clip.</summary>
    public enum HoundAct
    {
        /// <summary>Not here yet.</summary>
        Away,

        /// <summary>In the air, down from the arch.</summary>
        Arrive,

        /// <summary>On its feet: it stands, walks or runs as fast as it moves.</summary>
        Go,
        Lie,
        LieDown,
        Rise,
        Stare,

        /// <summary>Straight along its line, up to its bite.</summary>
        Charge,
        Bite,

        /// <summary>It missed: it slides, and stands and blows. Open.</summary>
        Skid,
        Flatten,
        Flat,
        GetUp,
        Vault,
        Pounce,
        Creep,
        Grab,
        Tug,
        LetGo,
        Howl,
        Reel,
        Down,
        Wake,
        Nudge,
        Guard,
        Rest,

        /// <summary>One quick bite of a chain, a step ahead with each.</summary>
        Snap,

        /// <summary>It gives way, snarling, to charge from there.</summary>
        Back,

        /// <summary>It bites into a planted echo and pulls, and its teeth stay in it. Open.</summary>
        Worry,
    }

    /// <summary>One of the two Hounds, engine-free and seen from above (x, z): where it is, what it does, and how it moves.</summary>
    public sealed class Hound
    {
        // From the clips of Art/Blender/Claude/ValleyHounds (30 frames a second).
        public const float RiseTime = 40 / 30f, FlattenTime = 24 / 30f, LetGoTime = 18 / 30f, HowlTime = 90 / 30f, HowlFrom = 36 / 30f, DownTime = 36 / 30f, WakeTime = 45 / 30f;
        public const float BiteAt = 16 / 30f, BiteTime = 36 / 30f, PounceUp = 8 / 30f, PounceAt = 19 / 30f, PounceTime = 1f, GrabAt = 11 / 30f, GrabTime = 20 / 30f;
        public const float VaultOn = 16 / 30f, VaultOff = 18 / 30f, VaultDown = 35 / 30f, VaultTime = 40 / 30f, GetUpTime = 0.5f, SkidAsDrawn = 0.4f;

        /// <summary>When a snap closes, as a share of its time: as in the clip of the grab, which it is.</summary>
        public const float SnapShare = GrabAt / GrabTime;

        /// <summary>From here on in its crouch it can wait (s).</summary>
        float HoldsAt => Act == HoundAct.Pounce ? 0.2f : 0.08f;

        const float Brake = 40f, SlideTime = 0.42f, Arrived = 0.12f;

        readonly HoundsConfig _config;

        public readonly int Index;
        public Vector2 Position;
        public float Heading;
        public float Speed;
        public float Height;

        /// <summary>It runs with its head down.</summary>
        public bool Low;

        /// <summary>False: only a memory of it, which can neither hurt nor be hurt.</summary>
        public bool Solid = true;
        public float Strength = 1f;
        public float Health = 1f;

        /// <summary>The line it goes along, and how far it still has to go to whoever it is after.</summary>
        public Vector2 Way;
        public float Left;
        public bool BitesLeft;

        /// <summary>Where a leap began, touched the other's back and comes down.</summary>
        public Vector2 From, Over, To;

        /// <summary>Its charge ends on the other's back, and not in a bite.</summary>
        public bool Vaults;

        /// <summary>It doesn't skid after a bite into the air, because it comes back at once.</summary>
        public bool RunsOn;

        /// <summary>It isn't done yet: the next blow follows at once, and until then there is no opening.</summary>
        public bool GoesOn;

        /// <summary>This snap goes upwards, at whoever jumped; this leap goes high, and comes down with its whole weight: no blade turns that.</summary>
        public bool High;

        /// <summary>So long it stays down before it springs, or has still to (s).</summary>
        public float Holds;

        /// <summary>It steps over to the side it bites to only at the last moment.</summary>
        public bool Jinks;

        /// <summary>What it did last caught somebody.</summary>
        public bool Caught;

        /// <summary>How long it stays open in this act.</summary>
        public float OpenTime;

        /// <summary>Lying flat, it is open from here on.</summary>
        public bool Exposed;

        /// <summary>What it has taken since it began this act, and since it has been open.</summary>
        public float Stung, OpenTaken;

        /// <summary>It holds still for so long because a blade bit.</summary>
        public float Still;

        /// <summary>How long it has been waking, and how often it has been down.</summary>
        public float Woken, SetBack;
        public int Falls;

        /// <summary>The snaps still to come after this one.</summary>
        public int Snaps;

        public Hound(HoundsConfig config, int index)
        {
            _config = config;
            Index = index;
        }

        public HoundAct Act { get; private set; }
        public float Time { get; private set; }

        /// <summary>It is down and waits for its prey's next step.</summary>
        public bool IsWaiting => Holds > 0f && Time >= HoldsAt;

        /// <summary>It turns on the spot, this fast (degrees a second).</summary>
        public float Turning { get; private set; }
        public Vector2 Forward => Way2(Heading);
        public Vector2 Right => new Vector2(Forward.y, -Forward.x);

        /// <summary>How far its paws or teeth are before its middle when they catch.</summary>
        public float PounceAhead => 0.94f * _config.Size;
        public float GrabAhead => 1.43f * _config.Size;
        public bool IsDown => Act == HoundAct.Down;

        /// <summary>It does nothing that has to be finished first.</summary>
        public bool IsFree => Act == HoundAct.Go || Act == HoundAct.Stare || Act == HoundAct.Creep || Act == HoundAct.Nudge || Act == HoundAct.Guard;

        /// <summary>It is in the middle of a blow that can still catch somebody.</summary>
        public bool IsDangerous => Solid && Act switch
        {
            HoundAct.Charge => true,
            HoundAct.Bite => true,
            HoundAct.Back => true,
            HoundAct.Snap => true,
            HoundAct.Pounce => GoesOn || Time <= PounceAt + 0.08f,
            HoundAct.Grab => Time <= GrabAt + 0.08f,
            HoundAct.Vault => Time <= VaultDown,
            _ => false,
        };

        /// <summary>
        /// It missed, was parried or broken off, has somebody or an echo in its teeth, or bends over the fallen one: light pours out of it, and only now
        /// a blade counts.
        /// </summary>
        public bool IsOpen => Solid && Act switch
        {
            HoundAct.Skid => true,
            HoundAct.Reel => true,
            HoundAct.Tug => true,
            HoundAct.LetGo => true,
            HoundAct.Nudge => true,
            HoundAct.Flat => Exposed,
            HoundAct.Pounce => !Caught && !GoesOn && Time > PounceAt + 0.05f,
            HoundAct.Grab => !Caught && Time > GrabAt + 0.05f,
            HoundAct.Worry => Time > GrabAt + 0.05f,
            _ => false,
        };

        public static Vector2 Way2(float heading)
        {
            float angle = heading * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }

        public static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        public void Do(HoundAct act, float openTime = 0f)
        {
            Act = act;
            Time = 0f;
            OpenTime = openTime;
            Exposed = GoesOn = High = Jinks = false;
            Stung = Holds = 0f;
            if (act == HoundAct.Charge)
            {
                Vaults = RunsOn = false;
            }

            Turning = 0f;
            if (act != HoundAct.Bite)
            {
                Caught = false;
            }

            if (act != HoundAct.Vault && act != HoundAct.Arrive)
            {
                Height = 0f;
            }

            if (!IsOpen)
            {
                OpenTaken = 0f;
            }
        }

        /// <summary>It has already gone its way in this step.</summary>
        bool _moved;

        public void Age(float dt)
        {
            if (Holds > 0f && Time >= HoldsAt)
            {
                Holds -= dt;
            }
            else
            {
                Time += dt;
            }

            _moved = false;
            Turning = 0f;
        }

        // ---- On its feet ----------------------------------------------------------------------------------------------------

        /// <summary>Runs or walks there, turning as it goes: no faster than it can still take the bend. True once it is there.</summary>
        public bool GoTo(Vector2 goal, float speed, float dt)
        {
            Vector2 to = goal - Position;
            float far = to.magnitude;
            if (_moved)
            {
                return false;
            }

            if (far < Arrived)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, Brake * dt);
                return true;
            }

            float off = Mathf.DeltaAngle(Heading, HeadingOf(to));
            float turn = Mathf.Lerp(_config.WalkTurn, _config.RunTurn, Speed / _config.RunSpeed);
            float bend = turn * Mathf.Deg2Rad * far / (2f * Mathf.Max(0.05f, Mathf.Sin(Mathf.Min(Mathf.Abs(off), 90f) * Mathf.Deg2Rad)));
            float wanted = Mathf.Min(speed, Mathf.Min(Mathf.Sqrt(2f * 0.7f * Brake * far), Mathf.Max(far < 1f ? 0.4f : 1.2f, bend)));
            if (Mathf.Abs(off) > 110f)
            {
                wanted = Mathf.Min(wanted, 2.4f);
            }

            Speed = Mathf.MoveTowards(Speed, wanted, (wanted > Speed ? _config.SpeedUp : Brake) * dt);
            Heading += Mathf.Clamp(off, -turn * dt, turn * dt);
            Position += Forward * Mathf.Min(Speed * dt, far);
            return false;
        }

        /// <summary>Stands and turns to something. True once it looks at it.</summary>
        public bool Face(Vector2 at, float dt) => FaceWay(at - Position, dt);

        public bool FaceWay(Vector2 way, float dt)
        {
            if (_moved)
            {
                return false;
            }

            Speed = Mathf.MoveTowards(Speed, 0f, Brake * dt);
            Position += Forward * (Speed * dt);
            if (way.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            float off = Mathf.DeltaAngle(Heading, HeadingOf(way));
            float step = Mathf.Clamp(off, -_config.WalkTurn * dt, _config.WalkTurn * dt);
            Heading += step;
            Turning = dt > 0f && Mathf.Abs(off) > 4f ? Mathf.Abs(step) / dt : 0f;
            return Mathf.Abs(off) < 4f;
        }

        /// <summary>Straight along its line.</summary>
        public void Dash(float speed, float dt)
        {
            Speed = Mathf.MoveTowards(Speed, speed, _config.SpeedUp * 1.3f * dt);
            float off = Mathf.DeltaAngle(Heading, HeadingOf(Way));
            Heading += Mathf.Clamp(off, -720f * dt, 720f * dt);
            Position += Way * (Speed * dt);
            Left -= Speed * dt;
            _moved = true;
        }

        /// <summary>Gives way without turning its back.</summary>
        public void GiveWay(float speed, float dt)
        {
            Speed = 0f;
            Position -= Forward * (speed * dt);
            _moved = true;
        }

        /// <summary>Slides on until it stands.</summary>
        public void Slide(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, 0f, _config.RunSpeed / SlideTime * dt);
            Position += Way * (Speed * dt);
            _moved = true;
        }

        // ---- Off its feet ---------------------------------------------------------------------------------------------------

        // The height curve of LeapOff, frame by frame, as its maker measured it.
        static readonly float[] Heights =
        {
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.194f, 0.358f, 0.491f, 0.594f, 0.666f, 0.708f, 0.72f, 0.72f, 0.72f, 0.91f, 1.071f, 1.203f, 1.306f, 1.38f, 1.425f, 1.441f,
            1.428f, 1.385f, 1.314f, 1.213f, 1.084f, 0.925f, 0.737f, 0.521f, 0.275f, 0f, 0f, 0f, 0f, 0f, 0f,
        };

        public float LeapHeight(float time)
        {
            float frame = Mathf.Clamp(time * 30f, 0f, Heights.Length - 1);
            int first = Mathf.Min((int)frame, Heights.Length - 2);
            return Mathf.Lerp(Heights[first], Heights[first + 1], frame - first) * _config.Size;
        }

        /// <summary>Up onto the other's back and off it again.</summary>
        public void Vault()
        {
            Height = LeapHeight(Time);
            if (Time < VaultOn)
            {
                Position = Vector2.Lerp(From, Over, Time / VaultOn);
            }
            else if (Time < VaultOff)
            {
                Position = Over;
            }
            else
            {
                Position = Vector2.LerpUnclamped(Over, To, Mathf.Min(1f, (Time - VaultOff) / (VaultDown - VaultOff)));
                Heading = HeadingOf(To - Over);
            }
        }

        /// <summary>How high a high leap is, from when it is off the ground until it comes down.</summary>
        public void Soar()
        {
            float u = Mathf.Clamp01((Time - PounceUp) / (PounceAt - PounceUp));
            Height = High ? 4f * _config.HighLeap * u * (1f - u) : 0f;
        }

        public float Share => Mathf.Clamp01(Health / Mathf.Max(1f, Strength));
    }
}
