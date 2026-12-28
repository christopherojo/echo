using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    public enum DoubleAct
    {
        /// <summary>Not here, or not here any more.</summary>
        Away,

        /// <summary>Its entrance: it is still part of a memory.</summary>
        Story,

        /// <summary>On its feet, on the way to where its next attack begins.</summary>
        Stalk,

        /// <summary>It turns its sword over, and the other one's light runs along the blade.</summary>
        TurnOver,
        Attack,

        /// <summary>Its sword hangs and its breast lies bare.</summary>
        Open,

        /// <summary>Sword across its breast in both hands: whoever strikes it from the front gets it back.</summary>
        Stance,
        Riposte,

        /// <summary>It leans, and rolls away.</summary>
        Slip,

        /// <summary>It answers a blow that it expected, and strikes the air.</summary>
        Snap,

        /// <summary>Its sword points at one of them, and an echo steps out of it that will hunt them.</summary>
        Send,

        /// <summary>Only the echo that hunted: it goes back into the double.</summary>
        Home,

        /// <summary>A piece of its health is gone, and so is a piece of it.</summary>
        Break,
        Down,
    }

    /// <summary>A player as the double sees them.</summary>
    public readonly struct DoubleFoe
    {
        /// <summary>The player's index, and so whose style and whose list.</summary>
        public readonly int Id;
        public readonly Vector2 At;

        /// <summary>Feet over the floor (m).</summary>
        public readonly float Height;
        public readonly bool Alive;

        /// <summary>The attack whose blade sets off right now, if one does.</summary>
        public readonly GuardMove? Strikes;

        public DoubleFoe(int id, Vector2 at, bool alive = true, float height = 0f, GuardMove? strikes = null)
        {
            Id = id;
            At = at;
            Alive = alive;
            Height = height;
            Strikes = strikes;
        }
    }

    /// <summary>The double itself, or an echo of it: where it is and what it does. The brain writes, everybody else reads.</summary>
    public sealed class DoubleFighter
    {
        /// <summary>The one that can be hurt. The others are echoes.</summary>
        public readonly bool IsBody;

        public Vector2 At;
        public float Heading;
        public float Height;

        /// <summary>How it moved in this tick (m/s).</summary>
        public Vector2 Velocity;
        public DoubleAct Act;

        /// <summary>Since this act began (s).</summary>
        public float Time;

        /// <summary>So long this act lasts, where that isn't always the same (s).</summary>
        public float Lasts;

        /// <summary>Whose moves and light it has: a player's index.</summary>
        public int Style;
        public int Target;
        public DoubleStroke Stroke;

        /// <summary>Where a roll out of the way ends; it leans there first.</summary>
        public Vector2 SlipsTo;

        // What it means to do next, and what holds it back.
        internal GuardMove Plan;
        internal DoubleRhythm Rhythm;
        internal float Breath;
        internal float Waited;
        internal int Left;
        internal float Side = 1f;
        internal bool Ready;
        internal bool Struck;

        /// <summary>It is open because something knocked it back.</summary>
        internal bool Knocked;
        internal Vector2 BlowFrom;
        internal int BlowSeen = -1;

        public DoubleFighter(bool isBody) => IsBody = isBody;

        public Vector2 Forward => DoubleStroke.Forward(Heading);
        public Vector2 Right => new Vector2(Forward.y, -Forward.x);

        internal void Enter(DoubleAct act, float lasts = 0f)
        {
            Act = act;
            Time = 0f;
            Lasts = lasts;
            Struck = Knocked = false;
            if (act != DoubleAct.Attack)
            {
                Stroke = null;
                Height = 0f;
            }
        }
    }

    /// <summary>An echo that waits for its turn: it stands faintly where the stroke began, and plays it once more.</summary>
    public sealed class DoublePlanted
    {
        public DoubleStroke Of;
        public int Style;
        public float Scale;

        /// <summary>Until it plays (s), and how long that was from the start.</summary>
        public float In;
        public float Whole;

        /// <summary>It repeats nothing: it strikes with another of its moves, from another side, at wherever they are by then.</summary>
        public bool Aims;
        public Vector2 At;
        public float Heading;
    }

    /// <summary>A blow of the double that met a player.</summary>
    public readonly struct DoubleHit
    {
        public readonly int Id;
        public readonly float Damage;
        public readonly Vector2 Push;
        public readonly bool Parryable;
        public readonly DoubleFighter By;
        public readonly DoubleAct Act;
        public readonly DoubleStroke Stroke;
        public readonly int Blow;

        public DoubleHit(int id, float damage, Vector2 push, bool parryable, DoubleFighter by, int blow)
        {
            Id = id;
            Damage = damage;
            Push = push;
            Parryable = parryable;
            By = by;
            Act = by.Act;
            Stroke = by.Stroke;
            Blow = blow;
        }
    }

    public enum DoubleEventKind
    {
        /// <summary>The memory became solid: it begins.</summary>
        Woke,
        TurnedOver,
        Began,
        Flashed,

        /// <summary>Its blade goes.</summary>
        Swung,

        /// <summary>A leap came down.</summary>
        Landed,
        Rolled,
        Parried,

        /// <summary>A heavy blow broke its charge.</summary>
        ChargeBroken,
        Opened,
        TookStance,
        Answered,
        Baited,

        /// <summary>Something broke out of it: a blow it didn't know, or simply enough of them.</summary>
        PieceLost,

        /// <summary>Its sword was knocked aside.</summary>
        GuardBroken,

        /// <summary>A blade met one of its echoes, and it is gone.</summary>
        EchoBurst,
        PartBegan,
        EchoPlanted,
        EchoPlays,
        Split,
        Joined,

        /// <summary>It begins to send an echo after somebody; that sets off; it goes back; and it was parried, so that this strikes the double.</summary>
        Sends,
        Hunts,
        GoesHome,
        StruckByItsEcho,
        Fell,
    }

    public readonly struct DoubleEvent
    {
        public readonly DoubleEventKind Kind;
        public readonly DoubleFighter Who;
        public readonly Vector2 At;

        public DoubleEvent(DoubleEventKind kind, DoubleFighter who, Vector2 at)
        {
            Kind = kind;
            Who = who;
            At = at;
        }
    }

    /// <summary>What a player's blow did to it.</summary>
    public enum DoubleTaken
    {
        /// <summary>There was nothing there to be hit.</summary>
        Missed,

        /// <summary>It was in its stance, and the answer is on its way.</summary>
        Answered,

        /// <summary>Its sword was in the way: only a little went through.</summary>
        Guarded,

        /// <summary>Its sword was in the way once too often.</summary>
        BrokeGuard,

        /// <summary>Into its back, or into its bare breast.</summary>
        Cut,

        /// <summary>It ended its charge as well.</summary>
        BrokeCharge,
    }

    public readonly struct DoubleWound
    {
        public readonly DoubleTaken Taken;
        public readonly BlowRead Read;
        public readonly float Damage;

        public DoubleWound(DoubleTaken taken, BlowRead read, float damage)
        {
            Taken = taken;
            Read = read;
            Damage = damage;
        }
    }
}
